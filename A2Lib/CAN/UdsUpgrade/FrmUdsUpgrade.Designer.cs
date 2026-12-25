namespace UdsUpgrade
{
    partial class FrmUdsUpgrade
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            lblTarget = new Label();
            cmbTarget = new ComboBox();
            lblChannel = new Label();
            cmbChannel = new ComboBox();
            btnScan = new Button();
            lblHint = new Label();
            lblImage = new Label();
            txtImage = new TextBox();
            btnBrowse = new Button();
            lblImageStatus = new Label();
            btnCheck = new Button();
            btnFlash = new Button();
            btnCancel = new Button();
            prgBar = new ProgressBar();
            lblStatus = new Label();
            rtbLog = new RichTextBox();
            lblInterval = new Label();
            cmbInterval = new ComboBox();
            btnConfig = new Button();
            cms_rtLog = new ContextMenuStrip(components);
            tsmiClearLog = new ToolStripMenuItem();
            cms_rtLog.SuspendLayout();
            SuspendLayout();
            // 
            // lblTarget
            // 
            lblTarget.AutoSize = true;
            lblTarget.Location = new Point(12, 19);
            lblTarget.Name = "lblTarget";
            lblTarget.Size = new Size(32, 17);
            lblTarget.TabIndex = 0;
            lblTarget.Text = "设备";
            // 
            // cmbTarget
            // 
            cmbTarget.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTarget.Location = new Point(103, 16);
            cmbTarget.Name = "cmbTarget";
            cmbTarget.Size = new Size(220, 25);
            cmbTarget.TabIndex = 1;
            // 
            // lblChannel
            // 
            lblChannel.AutoSize = true;
            lblChannel.Location = new Point(12, 55);
            lblChannel.Name = "lblChannel";
            lblChannel.Size = new Size(74, 17);
            lblChannel.TabIndex = 2;
            lblChannel.Text = "CAN 适配器";
            // 
            // cmbChannel
            // 
            cmbChannel.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbChannel.Location = new Point(103, 52);
            cmbChannel.Name = "cmbChannel";
            cmbChannel.Size = new Size(220, 25);
            cmbChannel.TabIndex = 3;
            // 
            // btnScan
            // 
            btnScan.Location = new Point(337, 50);
            btnScan.Name = "btnScan";
            btnScan.Size = new Size(90, 27);
            btnScan.TabIndex = 4;
            btnScan.Text = "刷新通道";
            btnScan.UseVisualStyleBackColor = true;
            btnScan.Click += BtnScan_Click;
            // 
            // lblHint
            // 
            lblHint.AutoSize = true;
            lblHint.ForeColor = SystemColors.GrayText;
            lblHint.Location = new Point(124, 82);
            lblHint.Name = "lblHint";
            lblHint.Size = new Size(0, 17);
            lblHint.TabIndex = 5;
            // 
            // lblImage
            // 
            lblImage.AutoSize = true;
            lblImage.Location = new Point(12, 118);
            lblImage.Name = "lblImage";
            lblImage.Size = new Size(56, 17);
            lblImage.TabIndex = 6;
            lblImage.Text = "固件镜像";
            // 
            // txtImage
            // 
            txtImage.Location = new Point(103, 115);
            txtImage.Name = "txtImage";
            txtImage.Size = new Size(428, 23);
            txtImage.TabIndex = 7;
            txtImage.TextChanged += TxtImage_TextChanged;
            // 
            // btnBrowse
            // 
            btnBrowse.Location = new Point(537, 113);
            btnBrowse.Name = "btnBrowse";
            btnBrowse.Size = new Size(80, 27);
            btnBrowse.TabIndex = 8;
            btnBrowse.Text = "浏览…";
            btnBrowse.UseVisualStyleBackColor = true;
            btnBrowse.Click += BtnBrowse_Click;
            // 
            // lblImageStatus
            // 
            lblImageStatus.AutoSize = true;
            lblImageStatus.Location = new Point(124, 148);
            lblImageStatus.Name = "lblImageStatus";
            lblImageStatus.Size = new Size(0, 17);
            lblImageStatus.TabIndex = 9;
            // 
            // btnCheck
            // 
            btnCheck.Location = new Point(103, 168);
            btnCheck.Name = "btnCheck";
            btnCheck.Size = new Size(100, 30);
            btnCheck.TabIndex = 10;
            btnCheck.Text = "检查连接";
            btnCheck.UseVisualStyleBackColor = true;
            btnCheck.Click += BtnCheck_Click;
            // 
            // btnFlash
            // 
            btnFlash.Location = new Point(215, 168);
            btnFlash.Name = "btnFlash";
            btnFlash.Size = new Size(100, 30);
            btnFlash.TabIndex = 11;
            btnFlash.Text = "开始刷写";
            btnFlash.UseVisualStyleBackColor = true;
            btnFlash.Click += BtnFlash_Click;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(327, 168);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(100, 30);
            btnCancel.TabIndex = 12;
            btnCancel.Text = "停止刷写";
            btnCancel.UseVisualStyleBackColor = true;
            btnCancel.Click += BtnCancel_Click;
            // 
            // prgBar
            // 
            prgBar.Location = new Point(12, 204);
            prgBar.Name = "prgBar";
            prgBar.Size = new Size(605, 23);
            prgBar.TabIndex = 13;
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(124, 230);
            lblStatus.MaximumSize = new Size(560, 0);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(0, 17);
            lblStatus.TabIndex = 14;
            // 
            // rtbLog
            // 
            rtbLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            rtbLog.ContextMenuStrip = cms_rtLog;
            rtbLog.Location = new Point(12, 250);
            rtbLog.Name = "rtbLog";
            rtbLog.Size = new Size(605, 133);
            rtbLog.TabIndex = 17;
            rtbLog.Text = "";
            // 
            // lblInterval
            // 
            lblInterval.AutoSize = true;
            lblInterval.Location = new Point(349, 19);
            lblInterval.Name = "lblInterval";
            lblInterval.Size = new Size(69, 17);
            lblInterval.TabIndex = 15;
            lblInterval.Text = "帧间隔(ms)";
            // 
            // cmbInterval
            // 
            cmbInterval.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbInterval.Location = new Point(424, 16);
            cmbInterval.Name = "cmbInterval";
            cmbInterval.Size = new Size(107, 25);
            cmbInterval.TabIndex = 16;
            // 
            // btnConfig
            // 
            btnConfig.Location = new Point(540, 15);
            btnConfig.Name = "btnConfig";
            btnConfig.Size = new Size(80, 27);
            btnConfig.TabIndex = 18;
            btnConfig.Text = "配置目标";
            btnConfig.UseVisualStyleBackColor = true;
            btnConfig.Click += BtnConfig_Click;
            // 
            // cms_rtLog
            // 
            cms_rtLog.Items.AddRange(new ToolStripItem[] { tsmiClearLog });
            cms_rtLog.Name = "cms_rtLog";
            cms_rtLog.Size = new Size(125, 26);
            // 
            // tsmiClearLog
            // 
            tsmiClearLog.Name = "tsmiClearLog";
            tsmiClearLog.Size = new Size(180, 22);
            tsmiClearLog.Text = "清空日志";
            tsmiClearLog.Click += tsmiClearLog_Click;
            // 
            // FrmUdsUpgrade
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(629, 395);
            Controls.Add(rtbLog);
            Controls.Add(lblTarget);
            Controls.Add(cmbTarget);
            Controls.Add(lblChannel);
            Controls.Add(cmbChannel);
            Controls.Add(btnScan);
            Controls.Add(lblHint);
            Controls.Add(lblImage);
            Controls.Add(txtImage);
            Controls.Add(btnBrowse);
            Controls.Add(lblImageStatus);
            Controls.Add(btnCheck);
            Controls.Add(btnFlash);
            Controls.Add(btnCancel);
            Controls.Add(prgBar);
            Controls.Add(lblStatus);
            Controls.Add(lblInterval);
            Controls.Add(cmbInterval);
            Controls.Add(btnConfig);
            Name = "FrmUdsUpgrade";
            Text = "UDS 升级上位机";
            cms_rtLog.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblTarget;
        private ComboBox cmbTarget;
        private Label lblChannel;
        private ComboBox cmbChannel;
        private Button btnScan;
        private Label lblHint;
        private Label lblImage;
        private TextBox txtImage;
        private Button btnBrowse;
        private Label lblImageStatus;
        private Button btnCheck;
        private Button btnFlash;
        private Button btnCancel;
        private ProgressBar prgBar;
        private Label lblStatus;
        private RichTextBox rtbLog;
        private Label lblInterval;
        private ComboBox cmbInterval;
        private Button btnConfig;
        private ContextMenuStrip cms_rtLog;
        private ToolStripMenuItem tsmiClearLog;
    }
}
