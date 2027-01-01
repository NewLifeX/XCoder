using ALib.Firmware;
using NewLife.Log;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Forms;

namespace ALib.CAN.UdsUpgrade
{
    /// <summary>
    /// 固件打包窗体：用 <see cref="FirmwareHelper.PatchFwInfo"/> 把 .bin 打包成带尾描述信息的镜像。
    /// 附加 UDS 配置（来自 UpgradeConfig 或 .json 文件）时输出 .nbin，否则输出 .bin。
    /// </summary>
    public partial class FrmUdsPatchFw : Form
    {
        /// <summary>当前附加的 UDS 配置 JSON（空表示无附加配置，输出 .bin）</summary>
        String _other = "";

        public FrmUdsPatchFw()
        {
            InitializeComponent();
        }

        #region 选择文件

        void BtnBrowseBin_Click(Object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "选择原始 BIN 固件",
                Filter = "固件镜像 (*.bin)|*.bin",
            };
            var current = txtBin.Text.Trim().Trim('"');
            if (File.Exists(current)) dialog.InitialDirectory = Path.GetDirectoryName(current);
            if (dialog.ShowDialog(this) == DialogResult.OK) txtBin.Text = dialog.FileName;
        }

        void TxtBin_TextChanged(Object sender, EventArgs e) => UpdateOutput();

        /// <summary>按输入 BIN 与是否附加 UDS 配置推导输出路径：无配置 → _patched.bin，有配置 → _patched.nbin</summary>
        void UpdateOutput()
        {
            var bin = txtBin.Text.Trim().Trim('"');
            if (bin.Length == 0)
            {
                txtOut.Text = "";
                return;
            }
            var dir = Path.GetDirectoryName(bin);
            var name = Path.GetFileNameWithoutExtension(bin);
            var ext = String.IsNullOrWhiteSpace(_other) ? ".bin" : ".nbin";
            txtOut.Text = Path.Combine(dir ?? "", name + "_patched" + ext);
        }

        #endregion

        #region 附加 UDS 配置

        /// <summary>从 UpgradeConfig.Current.Targets 选择一个升级目标作为附加 UDS 配置</summary>
        void BtLoadByConfig_Click(Object sender, EventArgs e)
        {
            var targets = UpgradeConfig.Current.Targets;
            if (targets == null || targets.Count == 0)
            {
                MessageBox.Show(this, "配置中没有升级目标，请先在「配置目标」中添加。", "从配置加载", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var target = PickTarget(targets);
            if (target == null) return;

            SetOther(SerializeTarget(target));
            lblStatus.Text = "已附加 UDS 配置：" + target.Name;
        }

        /// <summary>从 .json 文件加载附加 UDS 配置</summary>
        void BtLoadFromJson_Click(Object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "选择 UDS 配置 JSON",
                Filter = "JSON 文件 (*.json)|*.json|所有文件 (*.*)|*.*",
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                var json = File.ReadAllText(dialog.FileName);
                // 校验是合法 JSON 且能反序列化为 UpgradeTarget
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    Converters = { new JsonStringEnumConverter() },
                };
                var target = JsonSerializer.Deserialize<UpgradeTarget>(json, options);
                if (target == null) throw new InvalidOperationException("配置内容为空");

                SetOther(json);
                lblStatus.Text = "已附加 UDS 配置：" + Path.GetFileName(dialog.FileName);
            }
            catch (Exception ex)
            {
                WriteLog("{0}", ex);
                MessageBox.Show(this, "读取 UDS 配置 JSON 失败：" + ex.Message, "从json加载", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>设置附加配置并同步输出路径与信息展示</summary>
        void SetOther(String other)
        {
            _other = other ?? "";
            UpdateOutput();
            rtbInfo.Text = String.IsNullOrWhiteSpace(_other) ? "" : _other;
        }

        /// <summary>序列化升级目标为 UDS 配置 JSON（与 FrmUdsTarget 另存为 JSON 格式一致，不含 Name/Hint）</summary>
        static String SerializeTarget(UpgradeTarget target)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Converters = { new JsonStringEnumConverter() },
            };
            var data = new
            {
                target.Bitrate,
                target.RequestId,
                target.ResponseId,
                target.AppAddr,
                target.AppMax,
                target.EraseUnit,
                target.MinSendIntervalMs,
            };
            return JsonSerializer.Serialize(data, options);
        }

        /// <summary>多个升级目标时弹出选择框，单个则直接返回</summary>
        UpgradeTarget PickTarget(IList<UpgradeTarget> targets)
        {
            if (targets.Count == 1) return targets[0];

            using var form = new Form
            {
                Text = "选择升级目标",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(280, 110),
            };
            var combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(12, 12),
                Size = new Size(256, 25),
            };
            foreach (var t in targets) combo.Items.Add(t.Name);
            combo.SelectedIndex = 0;

            var ok = new Button
            {
                Text = "确定",
                DialogResult = DialogResult.OK,
                Location = new Point(122, 52),
                Size = new Size(70, 28),
            };
            var cancel = new Button
            {
                Text = "取消",
                DialogResult = DialogResult.Cancel,
                Location = new Point(198, 52),
                Size = new Size(70, 28),
            };
            form.Controls.Add(combo);
            form.Controls.Add(ok);
            form.Controls.Add(cancel);
            form.AcceptButton = ok;
            form.CancelButton = cancel;

            return form.ShowDialog(this) == DialogResult.OK ? targets[combo.SelectedIndex] : null;
        }

        #endregion

        #region 打包

        void BtnPatch_Click(Object sender, EventArgs e)
        {
            var bin = txtBin.Text.Trim().Trim('"');
            if (bin.Length == 0 || !File.Exists(bin))
            {
                MessageBox.Show(this, "请选择有效的 BIN 固件文件。", "打包", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var outname = txtOut.Text.Trim();
            try
            {
                FirmwareHelper.PatchFwInfo(new FileInfo(bin), outname, _other);
                lblStatus.Text = "打包完成：" + outname;
                rtbInfo.Text = FirmwareHelper.ShowFwInfo(new FileInfo(outname));
            }
            catch (Exception ex)
            {
                WriteLog("{0}", ex);
                lblStatus.Text = "打包失败：" + ex.Message;
                MessageBox.Show(this, "打包失败：" + ex.Message, "打包", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region 日志

        /// <summary>日志对象</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ILog Log { get; set; } = Logger.Null;

        /// <summary>写日志</summary>
        public void WriteLog(String format, params Object[] args) => Log?.Info(format, args);

        #endregion
    }
}
