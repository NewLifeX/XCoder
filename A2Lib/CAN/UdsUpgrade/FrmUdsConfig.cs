using NewLife.Log;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

namespace ALib.CAN.UdsUpgrade
{
    /// <summary>
    /// 升级目标配置管理窗体：对 <see cref="UpgradeConfig.Targets"/> 做增删改与排序，
    /// 单项编辑复用 <see cref="FrmUdsTarget"/>；点「保存」写回 <see cref="UpgradeConfig.Current"/> 并持久化。
    /// </summary>
    public partial class FrmUdsConfig : Form
    {
        /// <summary>编辑中的目标副本，取消时不改动配置</summary>
        readonly List<UpgradeTarget> _targets = new();

        /// <summary>刷新列表期间抑制 SelectedIndexChanged</summary>
        Boolean _sync;

        public FrmUdsConfig()
        {
            InitializeComponent();
            LoadFromConfig();
        }

        /// <summary>打开配置管理窗体，返回是否保存</summary>
        public static DialogResult ShowEdit(IWin32Window owner = null)
        {
            using var form = new FrmUdsConfig();
            return form.ShowDialog(owner);
        }

        #region 加载与列表

        /// <summary>从配置深拷贝目标列表并填充界面</summary>
        void LoadFromConfig()
        {
            _targets.Clear();
            var source = UpgradeConfig.Current.Targets;
            if (source != null)
            {
                foreach (var item in source) _targets.Add(Clone(item));
            }
            RefreshList();
        }

        /// <summary>按 _targets 刷新列表并选中指定项</summary>
        void RefreshList(Int32 selectedIndex = -1)
        {
            _sync = true;
            try
            {
                lstTargets.Items.Clear();
                foreach (var item in _targets) lstTargets.Items.Add(item.Name);

                if (_targets.Count == 0) lstTargets.SelectedIndex = -1;
                else lstTargets.SelectedIndex = selectedIndex >= 0 && selectedIndex < _targets.Count ? selectedIndex : 0;
            }
            finally { _sync = false; }

            UpdateButtons();
        }

        void UpdateButtons()
        {
            var index = lstTargets.SelectedIndex;
            var has = index >= 0 && index < _targets.Count;
            btnEdit.Enabled = has;
            btnDelete.Enabled = has;
            btnUp.Enabled = has && index > 0;
            btnDown.Enabled = has && index < _targets.Count - 1;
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

        #endregion

        #region 事件

        void LstTargets_SelectedIndexChanged(Object sender, EventArgs e)
        {
            if (!_sync) UpdateButtons();
        }

        void BtnAdd_Click(Object sender, EventArgs e)
        {
            using var frm = new FrmUdsTarget();
            frm.Saved += (_, target) =>
            {
                _targets.Add(target);
                RefreshList(_targets.Count - 1);
            };
            frm.ShowDialog(this);
        }

        void BtnEdit_Click(Object sender, EventArgs e)
        {
            var index = lstTargets.SelectedIndex;
            if (index < 0 || index >= _targets.Count) return;

            using var frm = new FrmUdsTarget(Clone(_targets[index]));
            frm.Saved += (_, target) =>
            {
                _targets[index] = target;
                RefreshList(index);
            };
            frm.ShowDialog(this);
        }

        void BtnDelete_Click(Object sender, EventArgs e)
        {
            var index = lstTargets.SelectedIndex;
            if (index < 0 || index >= _targets.Count) return;

            var name = _targets[index].Name;
            if (MessageBox.Show(this, $"确定删除升级目标「{name}」？", "删除目标",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            _targets.RemoveAt(index);
            RefreshList(Math.Min(index, _targets.Count - 1));
        }

        void BtnUp_Click(Object sender, EventArgs e) => MoveTarget(-1);

        void BtnDown_Click(Object sender, EventArgs e) => MoveTarget(1);

        /// <summary>把当前目标上移或下移 delta 位</summary>
        void MoveTarget(Int32 delta)
        {
            var index = lstTargets.SelectedIndex;
            var next = index + delta;
            if (index < 0 || next < 0 || next >= _targets.Count) return;

            (_targets[index], _targets[next]) = (_targets[next], _targets[index]);
            RefreshList(next);
        }

        void BtnSave_Click(Object sender, EventArgs e)
        {
            var dup = _targets.GroupBy(t => t.Name).FirstOrDefault(g => g.Count() > 1);
            if (dup != null)
            {
                MessageBox.Show(this, $"升级目标名称「{dup.Key}」重复，请修改后再保存。", "保存配置",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var config = UpgradeConfig.Current;
            config.Targets = _targets.Select(Clone).ToList();
            config.Save();
            WriteLog("已保存 {0} 个升级目标", config.Targets.Count);

            DialogResult = DialogResult.OK;
            Close();
        }

        void BtnCancel_Click(Object sender, EventArgs e) => Close();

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
