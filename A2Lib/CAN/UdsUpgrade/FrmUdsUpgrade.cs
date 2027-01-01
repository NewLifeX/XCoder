using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using ALib.CAN;
using ALib.CAN.UdsUpgrade;
using ALib.Firmware;
using NewLife.Log;

namespace UdsUpgrade
{
    /// <summary>
    /// UDS 升级上位机主界面。流程：选设备与 CAN 通道 → 校验镜像 → 检查连接 / 开始刷写。
    /// 升级目标来自配置文件 Config/UpgradeConfig.config，镜像校验可由派生类扩展。
    /// </summary>
    public partial class FrmUdsUpgrade : Form
    {
        static readonly Dictionary<String, String> StageText = new()
        {
            ["enter_boot"] = "正在进入 BOOT 并解锁",
            ["erase"] = "正在擦除 APP 分区",
            ["download"] = "正在下载固件",
            ["transfer_exit"] = "正在结束下载",
            ["verify"] = "正在校验设备内的固件",
            ["reset"] = "正在请求设备复位",
        };

        static readonly Dictionary<String, String> StepText = new()
        {
            ["tester_present"] = "连接检查",
            ["extended_session"] = "进入扩展会话",
            ["request_seed"] = "请求安全种子",
            ["send_key"] = "安全解锁",
            ["app_programming"] = "APP 切换 BOOT",
            ["wait_boot"] = "等待 BOOT",
            ["boot_programming"] = "进入编程会话",
            ["erase"] = "擦除 APP",
            ["request_download"] = "请求下载",
            ["transfer_data"] = "传输固件",
            ["transfer_exit"] = "结束下载",
            ["verify"] = "校验固件",
            ["reset"] = "设备复位",
            ["where"] = "驻留查询",
        };

        readonly Dictionary<String, ICanPort> _channels = new();
        readonly List<UpgradeTarget> _targets = new();

        /// <summary>外部传入的已打开 CAN 口；为 null 时窗体自行枚举并管理通道</summary>
        readonly ICanPort _externalPort;

        CancellationTokenSource _cts;
        Boolean _busy;
        Boolean _flashActive;
        Boolean _imageValid;
        System.Windows.Forms.Timer _validateTimer;
        String _validatedPath;

        /// <summary>从 .nbin 尾部 other 解析出的内嵌升级目标；非空时覆盖下拉选择并锁定目标选择</summary>
        UpgradeTarget _embeddedTarget;

        public FrmUdsUpgrade() : this(null) { }

        /// <summary>
        /// 构造函数。<paramref name="externalPort"/> 非空时表示使用宿主已打开的 CAN 口：
        /// 不再枚举/选择通道，也不负责其 Open/Close/Dispose（生命周期由宿主管理）。
        /// </summary>
        /// <param name="externalPort">宿主已打开的 CAN 口，null 则使用窗体自管通道</param>
        public FrmUdsUpgrade(ICanPort externalPort)
        {
            _externalPort = externalPort;
            InitializeComponent();

            // 构造期 rtbLog 句柄尚未创建，TextControlLog 的 Control.BeginInvoke 会抛异常；
            // 等 Load（句柄已创建）后再把 XTrace 日志绑定到 rtbLog，同时自动写入 Log 文件夹
            Log = XTrace.Log;
            Load += (_, _) =>
            {
                XTrace.UseWinFormControl(rtbLog);
                Log = XTrace.Log;
            };

            // 派生类可在加载升级目标前初始化配置（写入默认 UpgradeTarget 并保存）
            InitializeConfig();

            // 升级目标来自配置（基类读 UpgradeConfig，派生类可覆盖）
            foreach (var item in LoadTargets())
            {
                _targets.Add(item);
                cmbTarget.Items.Add(item.Name);
            }
            if (cmbTarget.Items.Count > 0) cmbTarget.SelectedIndex = 0;

            // 帧间隔下拉：0~8 ms，切换设备时按配置初始化，之后由界面决定最终值
            for (var i = 0; i <= 8; i++) cmbInterval.Items.Add(i);

            _validateTimer = new System.Windows.Forms.Timer { Interval = 180 };
            _validateTimer.Tick += ValidateTimer_Tick;
            cmbTarget.SelectedIndexChanged += (_, _) =>
            {
                UpdateHint();
                SyncIntervalFromTarget();
            };
            SyncIntervalFromTarget();

            if (_externalPort != null)
            {
                // 外部已传入 CAN 口：隐藏通道选择区，直接使用该端口，不枚举/不关闭
                lblChannel.Visible = false;
                cmbChannel.Visible = false;
                btnScan.Visible = false;
                UpdateHint();
                ResetConnection();
            }
            else
            {
                Shown += (_, _) => ScanChannels();
            }

            FormClosing += (_, _) =>
            {
                _cts?.Cancel();
                DisposeChannels();
            };
        }

        /// <summary>
        /// 初始化配置。基类默认不处理；派生类可覆盖以写入默认升级目标等配置并保存。
        /// 该方法在 <see cref="LoadTargets"/> 之前调用。
        /// </summary>
        protected virtual void InitializeConfig() { }

        /// <summary>加载升级目标列表。基类读 Config/UpgradeConfig.config，派生类可换配置来源</summary>
        protected virtual List<UpgradeTarget> LoadTargets() => UpgradeConfig.Current.Targets ?? new List<UpgradeTarget>();

        UpgradeTarget CurrentTarget => _embeddedTarget ??
            (cmbTarget.SelectedIndex >= 0 && cmbTarget.SelectedIndex < _targets.Count
                ? _targets[cmbTarget.SelectedIndex]
                : null);

        /// <summary>是否处于 nbin 内嵌配置模式（此时不允许手动选择升级目标）</summary>
        Boolean EmbeddedMode => _embeddedTarget != null;

        /// <summary>是否有可用 CAN 口（外部传入或自枚举到）</summary>
        Boolean HasChannel => _externalPort != null || cmbChannel.Items.Count > 0;

        /// <summary>当前作业使用的 CAN 口：外部端口优先，否则取下拉框选中项</summary>
        ICanPort ActivePort => _externalPort ??
            (cmbChannel.SelectedItem is String name && _channels.TryGetValue(name, out var p) ? p : null);

        #region 通道枚举

        void ScanChannels()
        {
            // 外部端口由宿主管理，不枚举也不替换
            if (_externalPort != null) return;

            SetStatus("正在查找 CAN 通道");
            RunJob(() =>
            {
                DisposeChannels();
                var found = ICanPort.EnumDevices();
                var baud = CurrentTarget?.Bitrate ?? ICanPort.Baudrate_e.B250K;
                foreach (var kv in found) kv.Value.Baudrate = baud;
                return (Object)found;
            }, result =>
            {
                var found = (Dictionary<String, ICanPort>)result;
                foreach (var kv in found) _channels[kv.Key] = kv.Value;

                cmbChannel.Items.Clear();
                foreach (var name in _channels.Keys) cmbChannel.Items.Add(name);
                if (cmbChannel.Items.Count > 0) cmbChannel.SelectedIndex = 0;

                SetStatus(_channels.Count > 0
                    ? $"找到 {_channels.Count} 个 CAN 通道"
                    : "未发现 CAN 通道，请检查 USB 连接和驱动。");
                UpdateHint();
                ResetConnection();
            });
        }

        void DisposeChannels()
        {
            foreach (var port in _channels.Values)
            {
                try { port.Dispose(); } catch { }
            }
            _channels.Clear();
        }

        void UpdateHint()
        {
            var target = CurrentTarget;
            var prefix = _externalPort != null ? $"CAN 口：{_externalPort.Name} · " : "";
            if (target == null)
            {
                lblHint.Text = prefix + "请在配置文件（Config 目录）中添加升级目标";
                return;
            }
            lblHint.Text = prefix + (target.ToBps() / 1000) + " kbps" + (String.IsNullOrEmpty(target.Hint) ? "" : " · " + target.Hint);
        }

        void ResetConnection()
        {
            SetStatus("请检查当前连接。");
            prgBar.Style = ProgressBarStyle.Continuous;
            prgBar.Value = 0;
        }

        #endregion

        #region 镜像校验

        /// <summary>
        /// 校验镜像文件，返回（是否通过，状态文本）。基类仅做基本检查，
        /// 派生类可覆盖以扩展（如带尾 BIN 的 CRC 校验与信息展示）。
        /// </summary>
        /// <param name="path">镜像文件路径</param>
        /// <param name="target">升级目标</param>
        protected virtual (Boolean ok, String text) CheckImage(String path, UpgradeTarget target)
        {
            var fi = new FileInfo(path);
            if (!fi.Exists) return (false, "找不到所选文件。请重新选择固件。");
            if (fi.Length == 0) return (false, "镜像为空文件。");
            if (fi.Length > target.AppMax)
                return (false, $"{target.Name}分区上限为 {target.AppMax:N0} 字节，镜像过大。");
            return (true, $"镜像就绪   {fi.Length:N0} 字节");
        }

        void TxtImage_TextChanged(Object sender, EventArgs e)
        {
            _imageValid = false;
            _validatedPath = null;
            _validateTimer.Stop();
            _validateTimer.Start();
            UpdateControls();
        }

        void ValidateTimer_Tick(Object sender, EventArgs e)
        {
            _validateTimer.Stop();
            _imageValid = false;
            _validatedPath = null;

            var path = txtImage.Text.Trim().Trim('"');
            var target = CurrentTarget;
            if (path.Length == 0)
            {
                lblImageStatus.Text = "请选择固件镜像";
            }
            else if (target == null)
            {
                lblImageStatus.Text = "请先在配置文件中添加升级目标";
            }
            else
            {
                (Boolean ok, String text) = CheckImage(path, target);
                _imageValid = ok;
                if (ok) _validatedPath = path;
                lblImageStatus.Text = text;
            }
            UpdateControls();
        }

        void BtnBrowse_Click(Object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "选择部署镜像",
                Filter = "固件镜像 (*.bin;*.nbin)|*.bin;*.nbin",
            };
            var current = txtImage.Text.Trim().Trim('"');
            if (File.Exists(current)) dialog.InitialDirectory = Path.GetDirectoryName(current);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            var path = dialog.FileName;
            if (path.EndsWith(".nbin", StringComparison.OrdinalIgnoreCase))
            {
                // 从尾部 other 解析内嵌 UDS 配置，失败则拒绝该镜像并清空
                var target = TryParseEmbeddedTarget(path);
                if (target == null)
                {
                    _embeddedTarget = null;
                    txtImage.Text = "";
                    UpdateControls();
                    return;
                }
                _embeddedTarget = target;
                WriteLog("nbin 内嵌配置：{0} req=0x{1:X8} resp=0x{2:X8} bitrate={3}",
                    target.Name, target.RequestId, target.ResponseId, target.Bitrate);
                UpdateHint();
                SyncIntervalFromTarget();
            }
            else
            {
                _embeddedTarget = null;
            }
            txtImage.Text = path;
            UpdateControls();
        }

        /// <summary>从 .nbin 尾部 other 解析内嵌 UDS 配置（与 FrmUdsTarget 从 JSON 导入逻辑一致）</summary>
        /// <param name="path">.nbin 文件路径</param>
        /// <returns>解析成功返回 UpgradeTarget，否则返回 null</returns>
        UpgradeTarget TryParseEmbeddedTarget(String path)
        {
            var other = FirmwareHelper.GetOther(new FileInfo(path));
            if (String.IsNullOrWhiteSpace(other))
            {
                MessageBox.Show(this, "nbin 未包含内嵌 UDS 配置。", "选择固件", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            try
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    Converters = { new JsonStringEnumConverter() },
                };
                var target = JsonSerializer.Deserialize<UpgradeTarget>(other, options);
                if (target == null) throw new InvalidOperationException("配置为空");

                var prefix = Path.GetFileNameWithoutExtension(path);
                target.Name = String.IsNullOrWhiteSpace(prefix) ? "nbin目标" : prefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                target.Hint = "来自 nbin 内嵌配置";
                return target;
            }
            catch (Exception ex)
            {
                WriteLog("{0}", ex);
                MessageBox.Show(this, "解析 nbin 内嵌 UDS 配置失败：" + ex.Message, "选择固件", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        #endregion

        #region 操作

        void BtnScan_Click(Object sender, EventArgs e) => ScanChannels();

        /// <summary>打开升级目标配置窗体，完成增删改后重新加载目标列表</summary>
        void BtnConfig_Click(Object sender, EventArgs e)
        {
            if (FrmUdsConfig.ShowEdit(this) != DialogResult.OK) return;

            var selectedName = cmbTarget.SelectedItem as String;
            _targets.Clear();
            cmbTarget.Items.Clear();
            foreach (var item in LoadTargets())
            {
                _targets.Add(item);
                cmbTarget.Items.Add(item.Name);
            }
            var index = selectedName != null ? cmbTarget.Items.IndexOf(selectedName) : -1;
            cmbTarget.SelectedIndex = index >= 0 ? index : (cmbTarget.Items.Count > 0 ? 0 : -1);
            UpdateControls();
        }

        void BtnCheck_Click(Object sender, EventArgs e)
        {
            RunFlashJob("正在检查连接", flashing: false, (flasher, token) =>
            {
                flasher.Check(token);
                return "连接正常，设备已应答 TesterPresent。";
            });
        }

        void BtnFlash_Click(Object sender, EventArgs e)
        {
            if (!_imageValid || _validatedPath == null) return;
            var image = File.ReadAllBytes(_validatedPath);

            RunFlashJob("正在打开 CAN 通道", flashing: true, (flasher, token) =>
            {
                var report = flasher.Flash(image,
                    onStage: step => Post(() =>
                    {
                        if (_cts == null || !_cts.IsCancellationRequested)
                        {
                            SetStatus(StageText.TryGetValue(step, out var text) ? text : step);
                            StartWaiting();
                        }
                    }),
                    progress: (done, total) => Post(() =>
                    {
                        if (_cts == null || _cts.IsCancellationRequested) return;
                        var percent = total > 0 ? (Int32)(100 * done / total) : 0;
                        prgBar.Style = ProgressBarStyle.Continuous;
                        prgBar.Value = percent;
                        SetStatus($"正在下载固件   {done:N0} / {total:N0} 字节（{percent}%）");
                    }),
                    cancel: token);
                return $"写入及校验完成，设备已应答复位。{report.Blocks} 块，{report.ImageSize:N0} 字节。";
            });
        }

        void BtnCancel_Click(Object sender, EventArgs e)
        {
            _cts?.Cancel();
            SetStatus("正在停止刷写，等待当前请求结束。");
            UpdateControls();
        }

        #endregion

        #region 作业执行

        /// <summary>后台执行一次 CAN 会话作业（打开通道 → 执行 → 关闭），结果/错误回到 UI 线程</summary>
        void RunFlashJob(String busyText, Boolean flashing, Func<UdsFlasher, CancellationToken, String> body)
        {
            if (_busy) return;
            var target = CurrentTarget;
            if (target == null)
            {
                SetStatus("请先在配置文件中添加升级目标。");
                return;
            }
            var port = ActivePort;
            if (port == null)
            {
                SetStatus("未发现 CAN 通道，请检查 USB 连接和驱动。");
                return;
            }

            // 外部端口由宿主打开并设定波特率，升级窗体不改动；自管端口按目标配置下发
            var external = ReferenceEquals(port, _externalPort);

            // 下拉框当前值即本次会话最终使用的帧间隔，不回写配置
            var interval = cmbInterval.SelectedItem is Int32 value ? value : 5;

            _busy = true;
            _flashActive = flashing;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            SetStatus(busyText);
            StartWaiting();
            UpdateControls();

            Task.Run(() =>
            {
                String message;
                try
                {
                    WriteLog("channel={0} bitrate={1} target={2} req=0x{3:X8} resp=0x{4:X8} interval={5}ms", port.Name, target.Bitrate, target.Name, target.RequestId, target.ResponseId, interval);

                    if (!external) port.Baudrate = target.Bitrate;
                    var flasher = new UdsFlasher(port, target, line => WriteLog("{0}", line)) { FrameIntervalMs = interval };
                    try
                    {
                        // 外部端口已由宿主打开；自管端口 Open() 幂等（已打开直接返回 true）
                        if (!external && !port.Open())
                            throw new IOException("CAN 通道打开失败，请检查适配器占用与驱动。");

                        message = body(flasher, token) ?? "";
                    }
                    finally
                    {
                        // 注销本次 UDS 客户端与 ISO-TP 通道，切换目标后不会沿用上一次的 CANID
                        try { flasher.Close(); } catch { }
                        // 外部端口的关闭由宿主负责，此处不可关闭
                        if (!external) { try { port.Close(); } catch { } }
                    }
                }
                catch (OperationCanceledException)
                {
                    message = "操作已停止。如刷写已经开始，重新连接后请从头刷写。";
                }
                catch (Exception ex)
                {
                    message = DescribeError(ex, target);
                    WriteLog("{0}", ex);
                }

                Post(() =>
                {
                    SetStatus(message);
                    prgBar.Style = ProgressBarStyle.Continuous;
                    prgBar.Value = flashing ? 100 : 0;
                    _busy = false;
                    _flashActive = false;
                    _cts?.Dispose();
                    _cts = null;
                    UpdateControls();
                });
            });
        }

        /// <summary>后台轻量作业（无 UDS 会话），如通道枚举</summary>
        void RunJob(Func<Object> work, Action<Object> onDone)
        {
            if (_busy) return;
            _busy = true;
            UpdateControls();
            Task.Run(() =>
            {
                Object result = null;
                String error = null;
                try
                {
                    result = work();
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                Post(() =>
                {
                    _busy = false;
                    if (error != null) SetStatus(error);
                    else onDone(result);
                    UpdateControls();
                });
            });
        }

        void Post(Action action)
        {
            if (IsDisposed) return;
            try
            {
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch (ObjectDisposedException) { }
        }

        #endregion

        #region UI 状态

        /// <summary>切换设备时按配置初始化帧间隔下拉框；仅读配置，不回写</summary>
        void SyncIntervalFromTarget()
        {
            var value = CurrentTarget?.MinSendIntervalMs ?? 5;
            if (value < 0) value = 0;
            if (value > 8) value = 8;
            cmbInterval.SelectedItem = value;
        }

        void UpdateControls()
        {
            var busy = _busy;
            var hasTarget = CurrentTarget != null;
            var hasChannel = HasChannel;
            cmbTarget.Enabled = !busy && !EmbeddedMode;
            btnConfig.Enabled = !busy && !EmbeddedMode;
            cmbChannel.Enabled = !busy && _externalPort == null;
            cmbInterval.Enabled = !busy;
            btnScan.Enabled = !busy && _externalPort == null;
            txtImage.Enabled = !busy;
            btnBrowse.Enabled = !busy;
            btnCheck.Enabled = !busy && hasTarget && hasChannel;
            btnFlash.Enabled = !busy && hasTarget && _imageValid && hasChannel;
            btnCancel.Enabled = _flashActive && (_cts == null || !_cts.IsCancellationRequested);
        }

        void SetStatus(String text)
        {
            lblStatus.Text = text;
            WriteLog("{0}", text);
        }

        void StartWaiting()
        {
            prgBar.Style = ProgressBarStyle.Marquee;
        }

        static String DescribeError(Exception error, UpgradeTarget target)
        {
            switch (error)
            {
                case CancelledException:
                    return "操作已停止。如刷写已经开始，重新连接后请从头刷写。";
                case FlashException flash:
                    {
                        var step = StepText.TryGetValue(flash.Step, out var s) ? s : flash.Step;
                        if (flash.Detail == "TIMEOUT")
                        {
                            var name = target?.Name ?? "设备";
                            return $"{step}超时。请检查所选通道、{name} CAN 接线与供电。";
                        }
                        if (flash.Nrc.HasValue) return $"{step}被设备拒绝（NRC 0x{flash.Nrc.Value:X2}）。";
                        var detail = flash.Detail == "ECU_PROTOCOL" ? "应答格式异常" : flash.Detail;
                        return $"{step}失败：{detail}";
                    }
                case TimeoutException:
                    return error.Message;
                case IOException:
                    return error.Message;
                default:
                    return error.Message;
            }
        }

        #endregion

        #region 日志

        /// <summary>日志对象，绑定到 rtbLog 并由 XTrace 写入 Log 目录</summary>
        public ILog Log { get; set; } = Logger.Null;

        /// <summary>写日志。rtbLog 由 XTrace.UseWinFormControl 绑定，无需另行 AppendText</summary>
        public void WriteLog(String format, params Object[] args) => Log?.Info(format, args);

        #endregion

        private void tsmiClearLog_Click(object sender, EventArgs e)
        {
            rtbLog.Clear();
        }
    }
}
