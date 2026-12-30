using ALib.Can;
using ALib.CAN;
using NewLife.Log;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using static ALib.GC_CAN.ECanVciApi;

namespace ALib.GC_CAN
{
    /// <summary>
    /// 广成科技 USBCAN 端口，基于 ECanVci64.dll（兼容 ZLG 数据结构的早期接口）。
    /// 每个实例对应设备上的一个 CAN 通道。
    /// </summary>
    public class GcCanPort : ICanPort
    {
        /// <summary>构造，指定枚举名称</summary>
        /// <param name="name">枚举时候的名字</param>
        public GcCanPort(String name) : base(name) { }

        #region DLL管理

        /// <summary>32 位驱动未提供（资料中仅含 64 位 DLL），仅支持 64 位进程</summary>
        private static Boolean _dllReady;

        /// <summary>静态构造函数，确保 DLL 及其依赖可用</summary>
        static GcCanPort()
        {
            if (!Environment.Is64BitProcess)
            {
                XTrace.WriteLine("GC_CAN 驱动仅提供 64 位 DLL（ECanVci64.dll），当前为 32 位进程，跳过");
                return;
            }

            try
            {
                // 先释放并加载 USB 通信依赖，再加载主库（资源名见 A1Lib.csproj：ALib.GC_CAN.*.zip）
                if (!DllResourceManager.EnsureDllAvailable("ALib.GC_CAN", UsbDllName))
                {
                    XTrace.WriteLine($"GC_CAN 依赖库加载失败: {UsbDllName}");
                    return;
                }
                if (!DllResourceManager.EnsureDllAvailable("ALib.GC_CAN", DllName))
                {
                    XTrace.WriteLine($"GC_CAN 主库加载失败: {DllName}");
                    return;
                }
                _dllReady = true;
            }
            catch (Exception ex)
            {
                XTrace.WriteLine("GC_CAN DLL 准备失败: " + ex);
            }
        }

        #endregion

        #region 硬件相关

        /// <summary>接口卡类型，默认 USBCAN-II（双通道）</summary>
        public UInt32 DeviceType = USBCAN2;

        /// <summary>设备索引号（按 SN 从小到大分配，从 0 开始）</summary>
        public UInt32 DeviceIndex = 0;

        /// <summary>打开标记</summary>
        public bool Opened = false;

        /// <summary>接收缓冲（一次最多读取 1000 帧）</summary>
        private readonly CAN_OBJ[] _recobj = new CAN_OBJ[1000];

        #endregion

        #region 打开/关闭

        /// <summary>打开</summary>
        /// <returns></returns>
        public override bool Open()
        {
            if (Opened) return true;
            if (!_dllReady) return false;

            try
            {
                if (!_OpenDevice(DeviceType, DeviceIndex))
                {
                    WriteLog("打开设备失败");
                    return false;
                }

                var cfg = new INIT_CONFIG
                {
                    AccCode = 0,
                    AccMask = UInt32.MaxValue,
                    Filter = 0,   // 不使能硬件滤波，全收
                    Mode = 0,     // 正常模式
                };
                MapBaudrate(Baudrate, out cfg.Timing0, out cfg.Timing1);

                var canInd = (UInt32)PortId;
                if (InitCAN(DeviceType, DeviceIndex, canInd, ref cfg) != STATUS_OK)
                {
                    WriteLog("初始化 CAN 通道失败");
                    _CloseDevice(DeviceType, DeviceIndex);
                    return false;
                }
                if (StartCAN(DeviceType, DeviceIndex, canInd) != STATUS_OK)
                {
                    WriteLog("启动 CAN 通道失败");
                    _CloseDevice(DeviceType, DeviceIndex);
                    return false;
                }
            }
            catch (Exception ex)
            {
                WriteLog("打开异常: " + ex.Message);
                _CloseDevice(DeviceType, DeviceIndex);
                return false;
            }

            Opened = true;
            _ResumeReceive();
            _StartRx();
            return true;
        }

        /// <summary>关闭</summary>
        public override void Close()
        {
            _StopRx();

            // 等接收线程真正退出后再释放设备，避免线程仍在 Receive 中访问已关闭的设备
            var thr = _thrRx;
            if ((thr != null) && thr.IsAlive)
            {
                try { thr.Join(1000); } catch { }
            }

            if (Opened)
            {
                try { ResetCAN(DeviceType, DeviceIndex, (UInt32)PortId); } catch { }
                _CloseDevice(DeviceType, DeviceIndex);
            }

            Opened = false;
        }

        /// <summary>释放资源</summary>
        /// <param name="disposing"></param>
        protected override void Dispose(bool disposing)
        {
            // 仅显式释放时清理；终结器/进程退出阶段不触碰 _ctsRx（等待句柄）与原生 DLL，
            // 否则会导致进程崩溃（0xC0000409 STATUS_STACK_BUFFER_OVERRUN）
            if (disposing)
            {
                _ctsRx?.Dispose();
                _ctsRx = null;
            }

            base.Dispose(disposing);
        }

        /// <summary>波特率 -> BTR0/BTR1（广成手册 1.4.5 常用波特率表）</summary>
        private static void MapBaudrate(Baudrate_e baudrate, out byte timing0, out byte timing1)
        {
            switch (baudrate)
            {
                case Baudrate_e.B1000K: timing0 = 0x00; timing1 = 0x14; break;
                case Baudrate_e.B500K: timing0 = 0x00; timing1 = 0x1C; break;
                case Baudrate_e.B250K: timing0 = 0x01; timing1 = 0x1C; break;
                case Baudrate_e.B200K: timing0 = 0x81; timing1 = 0xFA; break;
                case Baudrate_e.B125K: timing0 = 0x03; timing1 = 0x1C; break;
                case Baudrate_e.B100K: timing0 = 0x04; timing1 = 0x1C; break;
                default: timing0 = 0x01; timing1 = 0x1C; break;
            }
        }

        #endregion

        #region 设备引用计数（一个 CAN 工具有多个 CAN 口，需所有口都关闭才能关闭设备）

        /// <summary>设备打开引用计数，key = (设备类型 &lt;&lt; 32) | 设备索引</summary>
        private static readonly Dictionary<UInt64, Int32> _devRefCount = new Dictionary<UInt64, Int32>();

        /// <summary>引用计数锁</summary>
        private static readonly Object _devLock = new Object();

        private static UInt64 _DevKey(UInt32 devtype, UInt32 devid) => ((UInt64)devtype << 32) | devid;

        /// <summary>打开设备（引用计数，仅首个 CAN 口真正调用 OpenDevice）</summary>
        private static bool _OpenDevice(UInt32 devtype, UInt32 devid)
        {
            lock (_devLock)
            {
                var key = _DevKey(devtype, devid);
                if (_devRefCount.TryGetValue(key, out var cnt) && cnt > 0)
                {
                    _devRefCount[key] = cnt + 1;
                    return true;
                }

                if (OpenDevice(devtype, devid, 0) != STATUS_OK) return false;
                _devRefCount[key] = 1;
                return true;
            }
        }

        /// <summary>关闭设备（引用计数，仅最后一个 CAN 口真正调用 CloseDevice）</summary>
        private static void _CloseDevice(UInt32 devtype, UInt32 devid)
        {
            lock (_devLock)
            {
                var key = _DevKey(devtype, devid);
                if (!_devRefCount.TryGetValue(key, out var cnt) || cnt <= 0) return;

                cnt--;
                if (cnt > 0)
                {
                    _devRefCount[key] = cnt;
                    return;
                }

                _devRefCount.Remove(key);
                try { CloseDevice(devtype, devid); } catch { }
            }
        }

        #endregion

        #region 设备枚举

        /// <summary>
        /// 枚举当前计算机上所有可用的广成 USBCAN 口（未打开，仅列出）。
        /// 驱动无 FindUsbDevice 枚举接口，采用 ReadBoardInfo 逐设备类型/索引试探。
        /// </summary>
        /// <returns>key = "GC-{设备类型}-{设备索引}-{通道号}"，value = 可配置的 ICanPort 实例</returns>
        public new static Dictionary<String, ICanPort> EnumDevices()
        {
            var dict = new Dictionary<String, ICanPort>();
            if (!_dllReady) return dict;

            // 同一物理设备可能被 USBCAN1/USBCAN2 两种类型识别，按序列号去重
            var seen = new HashSet<String>(StringComparer.OrdinalIgnoreCase);

            try
            {
                // 官网 C# 例程用 1，头文件/手册用 3(USBCAN-I)/4(USBCAN-II)，
                // 三种类型都试探，按序列号去重，避免不同驱动编号导致枚举不到设备
                foreach (var devtype in new UInt32[] { USBCAN, USBCAN1, USBCAN2 })
                {
                    for (UInt32 index = 0; index < MaxDeviceIndex; index++)
                    {
                        var info = new BOARD_INFO();
                        if (ReadBoardInfo(devtype, index, ref info) != STATUS_OK)
                        {
                            // 部分型号/固件要求先打开设备才能读板卡信息；试探打开后立即关闭
                            if (OpenDevice(devtype, index, 0) != STATUS_OK) continue;
                            try
                            {
                                if (ReadBoardInfo(devtype, index, ref info) != STATUS_OK) continue;
                            }
                            finally
                            {
                                try { CloseDevice(devtype, index); } catch { }
                            }
                        }

                        var serial = info.GetSerialNum();
                        if (!String.IsNullOrEmpty(serial) && !seen.Add(serial)) continue;

                        byte canNum = info.can_Num;
                        if (canNum == 0) canNum = 1;

                        for (byte ch = 0; ch < canNum; ch++)
                        {
                            var name = $"GC-{devtype}-{index}-{ch}";
                            var port = new GcCanPort(name)
                            {
                                DeviceType = devtype,
                                DeviceIndex = index,
                                PortId = ch,
                            };
                            dict[name] = port;
                        }
                    }
                }
                WriteStaticLog("GC_CAN 枚举完成: {0} 个通道", dict.Count);
            }
            catch (Exception ex)
            {
                WriteStaticLog("枚举GC_CAN设备失败: {0}", ex.ToString());
            }
            return dict;
        }

        /// <summary>单类型设备最大试探索引</summary>
        private const UInt32 MaxDeviceIndex = 16;

        #endregion

        #region 接收线程

        /// <summary>后台接收线程</summary>
        private Thread _thrRx;

        /// <summary>终止线程</summary>
        private CancellationTokenSource _ctsRx = new CancellationTokenSource();

        /// <summary>启动接收线程</summary>
        private void _StartRx()
        {
            if ((_thrRx != null) && (_thrRx.IsAlive))
            {
                _StopRx();
                _thrRx.Join(1000);
                _thrRx = null;
            }

            _ctsRx?.Dispose();
            _ctsRx = new CancellationTokenSource();
            _thrRx = new Thread(() => _RxThreadFunc());
            _thrRx.IsBackground = true;
            _thrRx.Start();
        }

        /// <summary>停止接收线程（只发出停止信号，不在调用线程上阻塞等待）</summary>
        private void _StopRx()
        {
            _StopReceive();
            if (_thrRx == null || _ctsRx == null) return;
            try { _ctsRx.Cancel(); } catch { }
        }

        /// <summary>接收线程函数</summary>
        private void _RxThreadFunc()
        {
            var cts = _ctsRx;
            while (true)
            {
                if (cts == null || cts.Token.IsCancellationRequested) break;
                if (RxStopped) break;

                try
                {
                    UInt32 res = Receive(DeviceType, DeviceIndex, (UInt32)PortId, ref _recobj[0], (UInt32)_recobj.Length, 100);
                    if (res == RECEIVE_ERR) res = 0;
                    if (res > (UInt32)_recobj.Length) res = (UInt32)_recobj.Length;

                    for (int i = 0; i < res; i++)
                    {
                        if (RxStopped) break;
                        ProcessReceived(_recobj[i].ToCanMsg());
                    }
                }
                catch { }

                if (RxStopped) break;
                Thread.Sleep(10);
            }
        }

        #endregion

        #region 发送

        /// <summary>发送数据</summary>
        /// <param name="id">CANID</param>
        /// <param name="data">数据</param>
        /// <param name="remote">远程帧</param>
        /// <param name="ext">扩展帧</param>
        public override void Send(UInt32 id, byte[] data, bool remote = false, bool ext = false)
        {
            if (!Opened)
            {
                WriteLog("发送失败，端口未打开");
                return;
            }

            var msg = new CAN_OBJ
            {
                ID = id,
                SendType = 0,
                RemoteFlag = (byte)(remote ? 1 : 0),
                ExternFlag = (byte)(ext ? 1 : 0),
            };
            var len = data?.Length ?? 0;
            if (len > 8) len = 8;
            msg.DataLen = (byte)len;

            unsafe
            {
                for (int i = 0; i < len; i++) msg.Data[i] = data[i];
            }

            WriteLog(MsgToString(msg) + " TX");
            if (Transmit(DeviceType, DeviceIndex, (UInt32)PortId, ref msg, 1) == 0)
            {
                WriteLog("GC_CAN 发送失败");
            }
        }

        #endregion

        #region 日志

        /// <summary>日志前缀</summary>
        protected override String LogPre => "GC ";

        /// <summary>格式化字符串</summary>
        private static String MsgToString(CAN_OBJ msg)
        {
            var sb = new StringBuilder();
            sb.Append(msg.ExternFlag > 0 ? msg.ID.ToString("X8") + " " : msg.ID.ToString("X3") + " ");
            sb.Append(msg.RemoteFlag > 0 ? "R " : "  ");
            sb.Append(msg.ExternFlag > 0 ? "E " : "  ");
            sb.Append("[" + msg.DataLen + "] ");
            foreach (var b in msg.GetData()) sb.Append(b.ToString("X2") + " ");
            return sb.ToString();
        }

        #endregion
    }
}
