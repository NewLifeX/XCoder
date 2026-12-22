using System;
using System.Collections.Generic;
using System.Threading;
using ALib.CAN;
using ALib.Can_Uds;

namespace ALib.CAN.UdsUpgrade
{
    /// <summary>刷写异常（对应 flasher.py FlashError），携带步骤名与否定响应码</summary>
    public class FlashException : Exception
    {
        /// <summary>失败步骤（如 erase / transfer_data）</summary>
        public String Step { get; }

        /// <summary>否定响应码，超时等无 NRC 场景为 null</summary>
        public Byte? Nrc { get; }

        /// <summary>附加细节（TIMEOUT / ECU_PROTOCOL 等）</summary>
        public String Detail { get; }

        public FlashException(String step, Byte? nrc = null, String detail = "") : base(Describe(step, nrc, detail))
        {
            Step = step;
            Nrc = nrc;
            Detail = detail ?? "";
        }

        static String Describe(String step, Byte? nrc, String detail)
        {
            var code = nrc.HasValue ? $"0x{nrc.Value:X2}" : detail;
            return $"FlashError({code}, step={step})";
        }
    }

    /// <summary>操作被取消（对应 flasher.py Cancelled）</summary>
    public class CancelledException : Exception
    {
        public CancelledException() : base("已取消") { }
    }

    /// <summary>刷写结果（对应 flasher.py FlashReport）</summary>
    public class FlashReport
    {
        /// <summary>目标设备名</summary>
        public String Target { get; init; }

        /// <summary>镜像总长度</summary>
        public Int32 ImageSize { get; init; }

        /// <summary>擦除长度（按擦除单元取整）</summary>
        public UInt32 EraseSize { get; init; }

        /// <summary>传输块数</summary>
        public Int32 Blocks { get; init; }
    }

    /// <summary>
    /// UDS 升级执行器（对应 09.PC_Python core/flasher.py）。
    /// 在 <see cref="UdsClient"/> 之上复刻 V2 刷写序列：
    /// 进入 BOOT 并解锁 → 擦除 → 34/36/37 下载 → 校验 → 复位。
    /// </summary>
    public class UdsFlasher
    {
        /// <summary>协商的最大 UDS 传输块（SID + BSC + 512 数据）</summary>
        public const Int32 MaxBlockLength = 514;

        /// <summary>单行日志最多预览的字节数，超出部分以 ... 省略</summary>
        const Int32 HexPreviewBytes = 16;


        const UInt16 EraseRid = 0xFF00;
        const UInt16 VerifyRid = 0xFF03;

        /// <summary>项目保留的四字节占位密钥（种子为四个零字节，仅校验长度）</summary>
        static readonly Byte[] UnlockKey = { 0x12, 0x34, 0x56, 0x78 };

        static readonly TimeSpan BootWaitTimeout = TimeSpan.FromSeconds(3);
        const Int32 TesterPresentPeriodMs = 500;


        /// <summary>
        /// ISO-TP 连续帧之间的最小间隔（毫秒）。接收端处理慢导致多帧丢帧时调大，
        /// 0 表示完全遵循对方流控 STmin。
        /// </summary>
        public Int32 FrameIntervalMs
        {
            get => _uds.Transport.MinSendIntervalMs;
            set => _uds.Transport.MinSendIntervalMs = Math.Max(0, value);
        }

        /// <summary>
        /// 每个 36 块实际携带的数据字节上限。设备协商的 514 字节块会拆成 70+ 帧，
        /// 接收端重组缓冲不足时缩小该值（如 128）更稳妥；不能超过协商值。
        /// </summary>
        public Int32 TransferPayloadMax { get; set; } = 256;

        readonly UdsClient _uds;


        readonly UpgradeTarget _target;
        readonly Action<String> _log;

        Thread _keepAlive;
        volatile Boolean _keepStop;
        volatile Boolean _inFlight;

        /// <summary>请求与保活互斥：保活必须排在请求之间，不能穿插多帧发送</summary>
        readonly Object _callLock = new Object();


        /// <summary>构造：port 为已枚举的 CAN 端口，调用方负责 Open/Close</summary>
        /// <param name="port">CAN 端口</param>
        /// <param name="target">升级目标</param>
        /// <param name="log">会话日志回调（每行一条）</param>
        public UdsFlasher(ICanPort port, UpgradeTarget target, Action<String> log = null)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
            _log = log;

            // UdsClient 用 GetOrAdd 复用端口上的 IsoTpChannel，切换升级目标时构造 lambda 不会执行；
            // 先注销旧通道（含其 MessageReceived 订阅），避免沿用上一次设备的请求/响应 ID
            if (port[IsoTpChannel.KeyItems] is IsoTpChannel oldTp) oldTp.Close();

            // NormalFixed 29 位物理寻址：请求/响应 ID 取自目标，禁用功能寻址
            _uds = new UdsClient(port, target.RequestId, target.ResponseId);
            _uds.Transport.RequestId = target.RequestId;
            _uds.Transport.ResponseId = target.ResponseId;
            _uds.Transport.ExternId = true;
            _uds.Transport.FunctionId = 0;

            // 主机侧等待上限放宽（规范允许与实机时序不同，基线工装同为 200ms）；
            // P2* 5s、挂起次数放宽以覆盖长擦除（Python 长任务不限次）
            // P2 放宽到 500ms：安全访问请求种子等步骤在扩展会话下响应可能超过 200ms
            _uds.Timing.P2Server = 500;
            _uds.Timing.P2StarServer = 5000;
            _uds.Timing.MaxResponsePending = 60;

            // 514 字节块拆成 70+ 个连续帧，接收端重组慢会丢帧；
            // 默认缩小到 256 字节块，连续帧间隔按设备配置（UpgradeTarget.MinSendIntervalMs）
            FrameIntervalMs = target.MinSendIntervalMs;


            // ISO-TP 层异常（流控超时、序号错等）默认不进会话日志，接过来便于定位
            _uds.Transport.Error += (_, message) => _log?.Invoke("[ISO-TP] " + message);
        }

        /// <summary>作业结束：停止保活并注销 UDS 客户端与 ISO-TP 通道，避免下次作业复用旧寻址与旧订阅</summary>
        public void Close()
        {
            StopKeepAlive();
            _uds.Close();
        }

        /// <summary>检查连接：3E 00，期待 7E 00</summary>
        public void Check(CancellationToken cancel = default)
            => Call("tester_present", new Byte[] { 0x3E, 0x00 }, UdsService_e.TesterPresent, cancel);

        /// <summary>
        /// 查询驻留位置：发 10 02。
        /// NRC 0x7F → APP；超时 → NO ECU；肯定 → BOOT。
        /// </summary>
        public String Where(CancellationToken cancel = default)
        {
            try
            {
                var res = Call("where", new Byte[] { 0x10, 0x02 }, UdsService_e.DiagnosticSessionControl, cancel, allowTimeout: true);
                return res != null ? "BOOT" : "NO ECU";
            }
            catch (FlashException ex) when (ex.Nrc == 0x7F)
            {
                return "APP";
            }
        }

        /// <summary>完整刷写流程（对应 Flasher.flash）</summary>
        /// <param name="image">固件镜像（镜像格式由使用方自行保证，本方法不做打包格式解析）</param>
        /// <param name="onStage">阶段回调（enter_boot/erase/download/transfer_exit/verify/reset）</param>
        /// <param name="progress">下载进度回调（已发字节 / 总字节）</param>
        /// <param name="cancel">取消令牌，块间检查</param>
        public FlashReport Flash(Byte[] image, Action<String> onStage = null, Action<Int64, Int64> progress = null, CancellationToken cancel = default)
        {
            if (image == null || image.Length == 0) throw new ArgumentException("镜像为空", nameof(image));
            if (image.Length > _target.AppMax)
                throw new ArgumentException($"镜像大小超过 {_target.Name} 分区上限（{_target.AppMax} 字节）", nameof(image));

            onStage?.Invoke("enter_boot");
            EnterBoot(cancel);

            StartKeepAlive();
            try
            {
                return Download(image, onStage, progress, cancel);
            }
            finally
            {
                StopKeepAlive();
            }
        }

        /// <summary>进入 BOOT 并解锁（对应 Flasher.enter_boot）</summary>
        public void EnterBoot(CancellationToken cancel = default)
        {
            // 首次 10 03 允许超时（设备复位/繁忙时不视为失败），超时则重试一次且必须成功
            var first = Call("extended_session", new Byte[] { 0x10, 0x03 }, UdsService_e.DiagnosticSessionControl, cancel, allowTimeout: true);
            if (first == null)
                Call("extended_session", new Byte[] { 0x10, 0x03 }, UdsService_e.DiagnosticSessionControl, cancel);

            Unlock(cancel);

            // APP 应答后置一次性 BOOT 标志并复位，应答可能在复位中丢失
            Call("app_programming", new Byte[] { 0x10, 0x02 }, UdsService_e.DiagnosticSessionControl, cancel, allowTimeout: true);

            // 轮询 3E 00 等待 BOOT 就绪
            var deadline = DateTime.UtcNow + BootWaitTimeout;
            var up = false;
            while (DateTime.UtcNow < deadline)
            {
                if (cancel.IsCancellationRequested) throw new CancelledException();
                var res = Call("wait_boot", new Byte[] { 0x3E, 0x00 }, UdsService_e.TesterPresent, cancel, allowTimeout: true);
                if (res != null) { up = true; break; }
                Thread.Sleep(100);
            }
            if (!up) throw new FlashException("wait_boot", null, "TIMEOUT");

            Call("boot_programming", new Byte[] { 0x10, 0x02 }, UdsService_e.DiagnosticSessionControl, cancel);
            Unlock(cancel);
        }

        /// <summary>安全解锁：27 01 → 校验 4 字节种子 → 27 02 + 固定密钥</summary>
        void Unlock(CancellationToken cancel)
        {
            var res = Call("request_seed", new Byte[] { 0x27, 0x01 }, UdsService_e.SecurityAccess, cancel);

            // 应答 67 01 <种子 4 字节>，剥掉 SID 与子功能回显
            var raw = res.Raw;
            if (raw == null || raw.Length < 2 + 4)
                throw new FlashException("request_seed", null, "ECU_PROTOCOL");
            var seed = new Byte[raw.Length - 2];
            Array.Copy(raw, 2, seed, 0, seed.Length);
            if (seed.Length != 4)
                throw new FlashException("request_seed", null, "ECU_PROTOCOL");

            var key = new Byte[] { 0x27, 0x02 };
            var req = new List<Byte>(key) { };
            req.AddRange(UnlockKey);
            Call("send_key", req.ToArray(), UdsService_e.SecurityAccess, cancel);
        }

        /// <summary>擦除 → 下载 → 校验 → 复位（对应 Flasher._download）</summary>
        FlashReport Download(Byte[] image, Action<String> onStage, Action<Int64, Int64> progress, CancellationToken cancel)
        {
            var address = _target.AppAddr;
            var total = (UInt32)image.Length;
            var eraseSize = _target.EraseSize((Int32)total);
            var area = ToBigEndian(address);
            var length = ToBigEndian(total);

            onStage?.Invoke("erase");
            Call("erase", RoutineRequest(EraseRid, area, ToBigEndian(eraseSize)), UdsService_e.RoutineControl, cancel);

            onStage?.Invoke("download");
            var dl = new List<Byte> { 0x34, 0x00, 0x44 };
            dl.AddRange(area);
            dl.AddRange(length);
            var res = Call("request_download", dl.ToArray(), UdsService_e.RequestDownload, cancel);

            // 应答 74 20 02 02：LFI=0x20、maxNumberOfBlockLength=514
            var d = res.Data;
            if (d == null || d.Length < 3 || d[0] != 0x20)
                throw new FlashException("request_download", null, "ECU_PROTOCOL");
            var maxBlock = (d[1] << 8) | d[2];
            if (maxBlock != MaxBlockLength)
                throw new FlashException("request_download", null, "ECU_PROTOCOL");

            // 设备给的是上限，不是必须用满；默认取 256 字节降低多帧突发压力
            var payloadMax = Math.Min(maxBlock - 2, TransferPayloadMax);
            if (payloadMax <= 0) payloadMax = maxBlock - 2;
            var blocks = 0;

            for (var offset = 0; offset < (Int32)total; offset += payloadMax)
            {
                if (cancel.IsCancellationRequested) throw new CancelledException();

                var len = Math.Min(payloadMax, (Int32)total - offset);
                blocks++;
                var seq = (Byte)(blocks & 0xFF);   // BSC 从 01 起，FF 后回绕到 00

                var chunk = new Byte[len + 2];
                chunk[0] = 0x36;
                chunk[1] = seq;
                Array.Copy(image, offset, chunk, 2, len);
                Call("transfer_data", chunk, UdsService_e.TransferData, cancel);

                progress?.Invoke(offset + len, total);
            }

            onStage?.Invoke("transfer_exit");
            Call("transfer_exit", new Byte[] { 0x37 }, UdsService_e.RequestTransferExit, cancel);

            onStage?.Invoke("verify");
            Call("verify", RoutineRequest(VerifyRid, area, length), UdsService_e.RoutineControl, cancel);

            onStage?.Invoke("reset");
            Call("reset", new Byte[] { 0x11, 0x01 }, UdsService_e.ECUReset, cancel);

            return new FlashReport
            {
                Target = _target.Name,
                ImageSize = (Int32)total,
                EraseSize = eraseSize,
                Blocks = blocks,
            };
        }

        #region 底层请求

        /// <summary>
        /// 发送请求并等待响应；超时返回 null（allowTimeout）或抛 <see cref="FlashException"/>；
        /// 否定响应抛 <see cref="FlashException"/>（含 NRC）。
        /// </summary>
        UdsResponse Call(String step, Byte[] request, UdsService_e sid, CancellationToken cancel, Boolean allowTimeout = false)
        {
            lock (_callLock)
            {
                if (cancel.IsCancellationRequested) throw new CancelledException();

                _inFlight = true;
                try
                {
                    _log?.Invoke("TX " + ToHex(request));
                    var res = _uds.Request(request, sid);
                    if (res == null)
                    {
                        _log?.Invoke("RX (timeout)");
                        if (allowTimeout) return null;
                        throw new FlashException(step, null, "TIMEOUT");
                    }

                    _log?.Invoke("RX " + ToHex(res.Raw));

                    if (res.IsNegative)
                    {
                        // Request 内部已消化 0x78 挂起；残留 0x78 视为超时
                        if (res.Nrc == UdsNrc_e.ResponsePending) throw new FlashException(step, null, "TIMEOUT");
                        throw new FlashException(step, (Byte)res.Nrc);
                    }
                    return res;
                }
                finally
                {
                    _inFlight = false;
                }
            }
        }


        /// <summary>构造 0x31 01 + RID + 参数</summary>
        static Byte[] RoutineRequest(UInt16 rid, params Byte[][] parts)
        {
            var list = new List<Byte> { 0x31, 0x01, (Byte)(rid >> 8), (Byte)rid };
            foreach (var part in parts) list.AddRange(part);
            return list.ToArray();
        }

        static Byte[] ToBigEndian(UInt32 value)
            => new[] { (Byte)(value >> 24), (Byte)(value >> 16), (Byte)(value >> 8), (Byte)value };

        /// <summary>十六进制日志：[总长] 前 16 字节（超出追加 ...），避免长帧刷屏</summary>
        static String ToHex(Byte[] data)
        {
            if (data == null || data.Length == 0) return "";
            var count = Math.Min(data.Length, HexPreviewBytes);
            var hex = BitConverter.ToString(data, 0, count).Replace("-", " ");
            var more = data.Length > count ? " ..." : "";
            return $"[{data.Length}] {hex}{more}";
        }


        #endregion

        #region 保活

        /// <summary>启动 3E 80 保活线程（对应 Flasher._keepalive）</summary>
        void StartKeepAlive()
        {
            _keepStop = false;
            _keepAlive = new Thread(() =>
            {
                while (!_keepStop)
                {
                    Thread.Sleep(TesterPresentPeriodMs);
                    if (_keepStop) break;

                    // 与请求排在同一个锁上，确保能插进块与块之间；
                    // 只靠 _inFlight 轮询在连续下载时几乎永远抢不到窗口
                    lock (_callLock)
                    {
                        if (_keepStop) break;
                        try
                        {
                            var raw = new Byte[] { 0x3E, 0x80 };
                            _log?.Invoke("TX " + ToHex(raw));
                            _uds.Transport.Send(raw);
                        }
                        catch (Exception ex)
                        {
                            _log?.Invoke("tester_present: " + ex.Message);
                            return;
                        }
                    }

                }
            })
            {
                IsBackground = true,
                Name = "uds-keepalive",
            };
            _keepAlive.Start();
        }

        /// <summary>停止保活线程</summary>
        void StopKeepAlive()
        {
            _keepStop = true;
            _keepAlive?.Join(TesterPresentPeriodMs + 500);
            _keepAlive = null;
        }

        #endregion
    }
}
