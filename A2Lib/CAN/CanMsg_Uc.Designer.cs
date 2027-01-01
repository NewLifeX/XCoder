namespace ALib.CAN
{
    partial class CanMsg_Uc
    {
        /// <summary> 
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary> 
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            tbID = new TextBox();
            tbData = new TextBox();
            cbExt = new CheckBox();
            cbRemote = new CheckBox();
            label1 = new Label();
            label2 = new Label();
            ttID = new ToolTip(components);
            ttData = new ToolTip(components);
            SuspendLayout();
            // 
            // tbID
            // 
            tbID.Location = new Point(56, 3);
            tbID.Name = "tbID";
            tbID.Size = new Size(118, 23);
            tbID.TabIndex = 0;
            ttID.SetToolTip(tbID, "HEX 87654321 大端");
            // 
            // tbData
            // 
            tbData.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            tbData.Location = new Point(56, 32);
            tbData.Name = "tbData";
            tbData.Size = new Size(279, 23);
            tbData.TabIndex = 1;
            ttData.SetToolTip(tbData, "16进制，小端 21 43 65 87 ...");
            // 
            // cbExt
            // 
            cbExt.AutoSize = true;
            cbExt.Location = new Point(180, 5);
            cbExt.Name = "cbExt";
            cbExt.Size = new Size(63, 21);
            cbExt.TabIndex = 3;
            cbExt.Text = "扩展帧";
            cbExt.UseVisualStyleBackColor = true;
            // 
            // cbRemote
            // 
            cbRemote.AutoSize = true;
            cbRemote.Location = new Point(249, 5);
            cbRemote.Name = "cbRemote";
            cbRemote.Size = new Size(63, 21);
            cbRemote.TabIndex = 4;
            cbRemote.Text = "远程帧";
            cbRemote.UseVisualStyleBackColor = true;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(3, 6);
            label1.Name = "label1";
            label1.Size = new Size(47, 17);
            label1.TabIndex = 5;
            label1.Text = "CANID";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(3, 35);
            label2.Name = "label2";
            label2.Size = new Size(32, 17);
            label2.TabIndex = 6;
            label2.Text = "数据";
            // 
            // CanMsg_Uc
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(cbRemote);
            Controls.Add(cbExt);
            Controls.Add(tbData);
            Controls.Add(tbID);
            Name = "CanMsg_Uc";
            Size = new Size(338, 59);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private Label label1;
        private Label label2;
        private ToolTip ttID;
        private ToolTip ttData;
        public TextBox tbID;
        public TextBox tbData;
        public CheckBox cbExt;
        public CheckBox cbRemote;
    }
}
