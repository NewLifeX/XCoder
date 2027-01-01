using ALib.CAN;
using NewLife.Log;
using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Forms;

namespace ALib.CAN.UdsUpgrade
{
    /// <summary>
    /// 单个 <see cref="UpgradeTarget"/> 编辑窗体。传入目标编辑已有配置，传入 null 则从头配置；
    /// 点「保存」校验通过后触发 <see cref="Saved"/> 并把结果交给调用方，窗体本身不读写配置文件。
    /// </summary>
    public partial class FrmUdsTarget : Form
    {
        /// <summary>调用方传入的目标对象；为 null 时表示新建，保存时构造新对象</summary>
        readonly UpgradeTarget _origin;

        /// <summary>点击保存且校验通过时触发，携带编辑后的目标</summary>
        [Browsable(false)]
        public event EventHandler<UpgradeTarget> Saved;

        /// <summary>当前编辑的目标（保存后为最终结果）</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public UpgradeTarget Target { get; private set; }

        /// <summary>无参构造（设计器需要），等价于从头配置一个新目标</summary>
        public FrmUdsTarget() : this(null) { }

        /// <summary>
        /// 构造函数。传入已有目标时在其副本上编辑，取消不改动原对象、保存时写回原对象；
        /// 传入 null 时从头配置一个新目标。
        /// </summary>
        /// <param name="target">待编辑的目标，null 表示新建</param>
        public FrmUdsTarget(UpgradeTarget target)
        {
            InitializeComponent();

            // 波特率下拉绑定枚举（顺序与 ICanPort.Baudrate_e 一致）
            cmbBitrate.Items.AddRange(new Object[]
            {
                ICanPort.Baudrate_e.B1000K,
                ICanPort.Baudrate_e.B500K,
                ICanPort.Baudrate_e.B250K,
                ICanPort.Baudrate_e.B200K,
                ICanPort.Baudrate_e.B125K,
                ICanPort.Baudrate_e.B100K,
            });

            _origin = target;
            Target = target == null
                ? new UpgradeTarget { Bitrate = ICanPort.Baudrate_e.B250K, MinSendIntervalMs = 5 }
                : Clone(target);
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime) LoadToUI(Target);
        }

        #region 显示

        /// <summary>把目标显示到编辑区</summary>
        void LoadToUI(UpgradeTarget target)
        {
            txtName.Text = target.Name ?? "";
            txtHint.Text = target.Hint ?? "";
            cmbBitrate.SelectedItem = target.Bitrate;
            txtRequestId.Text = $"0x{target.RequestId:X8}";
            txtResponseId.Text = $"0x{target.ResponseId:X8}";
            txtAppAddr.Text = $"0x{target.AppAddr:X8}";
            txtAppMax.Text = $"0x{target.AppMax:X}";
            txtEraseUnit.Text = $"0x{target.EraseUnit:X}";
            txtMinSendIntervalMs.Text = target.MinSendIntervalMs.ToString(CultureInfo.InvariantCulture);
        }

        static UpgradeTarget Clone(UpgradeTarget target) => new UpgradeTarget
        {
            Name = target.Name,
            Hint = target.Hint,
            Bitrate = target.Bitrate,
            RequestId = target.RequestId,
            ResponseId = target.ResponseId,
            AppAddr = target.AppAddr,
            AppMax = target.AppMax,
            EraseUnit = target.EraseUnit,
            MinSendIntervalMs = target.MinSendIntervalMs,
        };

        /// <summary>把 src 的字段拷贝到 dst</summary>
        static void CopyTo(UpgradeTarget src, UpgradeTarget dst)
        {
            dst.Name = src.Name;
            dst.Hint = src.Hint;
            dst.Bitrate = src.Bitrate;
            dst.RequestId = src.RequestId;
            dst.ResponseId = src.ResponseId;
            dst.AppAddr = src.AppAddr;
            dst.AppMax = src.AppMax;
            dst.EraseUnit = src.EraseUnit;
            dst.MinSendIntervalMs = src.MinSendIntervalMs;
        }

        #endregion

        #region 校验

        /// <summary>把编辑区当前值提交到 <see cref="Target"/></summary>
        /// <param name="error">校验失败原因</param>
        /// <param name="focus">出错控件</param>
        Boolean TryCommit(out String error, out Control focus)
        {
            error = null;
            focus = null;
            var target = Target;

            var name = txtName.Text.Trim();
            if (name.Length == 0) return Fail("设备名称不能为空。", txtName, out error, out focus);
            target.Name = name;
            target.Hint = txtHint.Text.Trim();

            if (cmbBitrate.SelectedItem is not ICanPort.Baudrate_e bitrate)
                return Fail("请选择 CAN 波特率。", cmbBitrate, out error, out focus);
            target.Bitrate = bitrate;

            if (!TryParseValue(txtRequestId.Text, out var requestId) || requestId > UInt32.MaxValue)
                return Fail("请求 CAN ID 需在 0x00000000 ~ 0xFFFFFFFF 之间。", txtRequestId, out error, out focus);
            target.RequestId = (UInt32)requestId;

            if (!TryParseValue(txtResponseId.Text, out var responseId) || responseId > UInt32.MaxValue)
                return Fail("响应 CAN ID 需在 0x00000000 ~ 0xFFFFFFFF 之间。", txtResponseId, out error, out focus);
            target.ResponseId = (UInt32)responseId;

            if (!TryParseValue(txtAppAddr.Text, out var appAddr) || appAddr > UInt32.MaxValue)
                return Fail("APP 起始地址需在 0x00000000 ~ 0xFFFFFFFF 之间。", txtAppAddr, out error, out focus);
            target.AppAddr = (UInt32)appAddr;

            if (!TryParseValue(txtAppMax.Text, out var appMax) || appMax == 0 || appMax > UInt32.MaxValue)
                return Fail("APP 分区上限需为大于 0 的字节数。", txtAppMax, out error, out focus);
            target.AppMax = (UInt32)appMax;

            if (!TryParseValue(txtEraseUnit.Text, out var eraseUnit) || eraseUnit == 0 || eraseUnit > Int32.MaxValue)
                return Fail("擦除单元需为大于 0 的字节数。", txtEraseUnit, out error, out focus);
            target.EraseUnit = (Int32)eraseUnit;

            if (!TryParseValue(txtMinSendIntervalMs.Text, out var interval) || interval > Int32.MaxValue)
                return Fail("连续帧最小间隔需为非负整数（毫秒）。", txtMinSendIntervalMs, out error, out focus);
            target.MinSendIntervalMs = (Int32)interval;

            return true;
        }

        static Boolean Fail(String message, Control focus, out String error, out Control target)
        {
            error = message;
            target = focus;
            return false;
        }

        /// <summary>解析十进制或十六进制数值；带 0x 前缀、或含 A~F 时按十六进制，纯数字按十进制</summary>
        static Boolean TryParseValue(String text, out UInt64 value)
        {
            value = 0;
            var s = (text ?? "").Trim().Replace(" ", "").Replace("_", "");
            if (s.Length == 0) return false;

            var hex = s.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
            if (hex) s = s.Substring(2);
            if (s.Length == 0) return false;

            if (!hex && s.All(Char.IsDigit))
                return UInt64.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value);

            return UInt64.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
        }

        void ShowError(String error, Control focus)
        {
            WriteLog("{0}", error);
            MessageBox.Show(this, error, "参数有误", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            focus?.Focus();
        }

        #endregion

        #region 事件

        void BtnSave_Click(Object sender, EventArgs e)
        {
            if (!TryCommit(out var error, out var focus))
            {
                ShowError(error, focus);
                return;
            }

            // 传入已有目标时写回原对象，否则返回新建对象
            var result = _origin ?? new UpgradeTarget();
            CopyTo(Target, result);
            Target = result;

            Saved?.Invoke(this, result);
            DialogResult = DialogResult.OK;
            Close();
        }

        void BtnCancel_Click(Object sender, EventArgs e) => Close();

        /// <summary>把当前编辑内容导出为 JSON 文件，路径由用户选择，自动确保 .json 后缀</summary>
        void BtSaveJson_Click(Object sender, EventArgs e)
        {
            if (!TryCommit(out var error, out var focus))
            {
                ShowError(error, focus);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Title = "另存升级目标为 JSON",
                Filter = "JSON 文件 (*.json)|*.json|所有文件 (*.*)|*.*",
                DefaultExt = ".json",
                AddExtension = true,
                FileName = SafeFileName(Target.Name),
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            var path = dialog.FileName;
            if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                path += ".json";

            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Converters = { new JsonStringEnumConverter() },
                };
                // 导出不含设备名称与连接提示，仅保留 CAN 寻址与 APP 分区参数
                var data = new
                {
                    Target.Bitrate,
                    Target.RequestId,
                    Target.ResponseId,
                    Target.AppAddr,
                    Target.AppMax,
                    Target.EraseUnit,
                    Target.MinSendIntervalMs,
                };
                var json = JsonSerializer.Serialize(data, options);
                File.WriteAllText(path, json, new UTF8Encoding(false));
                WriteLog("已导出 JSON：{0}", path);
            }
            catch (Exception ex)
            {
                WriteLog("{0}", ex);
                MessageBox.Show(this, "保存 JSON 失败：" + ex.Message, "另存为 JSON", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>从 JSON 文件导入升级目标参数并填充到编辑区；设备名称附加时间尾缀</summary>
        void BtImportJson_Click(Object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "从 JSON 导入升级目标",
                Filter = "JSON 文件 (*.json)|*.json|所有文件 (*.*)|*.*",
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                var json = File.ReadAllText(dialog.FileName);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    Converters = { new JsonStringEnumConverter() },
                };
                var imported = JsonSerializer.Deserialize<UpgradeTarget>(json, options)
                    ?? throw new InvalidOperationException("JSON 内容为空");

                var prefix = Path.GetFileNameWithoutExtension(dialog.FileName);
                if (String.IsNullOrWhiteSpace(prefix)) prefix = "导入";
                imported.Name = $"{prefix}_{DateTime.Now:yyyyMMdd_HHmmss}";
                imported.Hint = "";

                Target = imported;
                LoadToUI(Target);
                WriteLog("已导入 JSON：{0}，设备名称：{1}", dialog.FileName, Target.Name);
            }
            catch (Exception ex)
            {
                WriteLog("{0}", ex);
                MessageBox.Show(this, "导入 JSON 失败：" + ex.Message, "从 JSON 导入",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>过滤文件名中的非法字符，用作默认文件名</summary>
        static String SafeFileName(String name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var chars = (name ?? "").Select(c => invalid.Contains(c) ? '_' : c).ToArray();
            return new String(chars);
        }

        #endregion

        #region 日志

        /// <summary>日志对象，绑定到 rtbLog 并由 XTrace 写入 Log 目录</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ILog Log { get; set; } = Logger.Null;

        /// <summary>写日志。rtbLog 由 XTrace.UseWinFormControl 绑定，无需另行 AppendText</summary>
        public void WriteLog(String format, params Object[] args) => Log?.Info(format, args);

        #endregion
    }

}
