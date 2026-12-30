namespace ALib.CAN.UdsUpgrade
{
    partial class FrmUdsPatchFw
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            lblBin = new Label();
            txtBin = new TextBox();
            btnBrowseBin = new Button();
            lblJson = new Label();
            lblOut = new Label();
            txtOut = new TextBox();
            btnPatch = new Button();
            lblStatus = new Label();
            rtbInfo = new RichTextBox();
            btLoadByConfig = new Button();
            btLoadFromJson = new Button();
            SuspendLayout();
            // 
            // lblBin
            // 
            lblBin.AutoSize = true;
            lblBin.Location = new Point(12, 24);
            lblBin.Name = "lblBin";
            lblBin.Size = new Size(85, 17);
            lblBin.TabIndex = 0;
            lblBin.Text = "输入固件(.bin)";
            // 
            // txtBin
            // 
            txtBin.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtBin.Location = new Point(100, 21);
            txtBin.Name = "txtBin";
            txtBin.Size = new Size(305, 23);
            txtBin.TabIndex = 1;
            txtBin.TextChanged += TxtBin_TextChanged;
            // 
            // btnBrowseBin
            // 
            btnBrowseBin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseBin.Location = new Point(411, 19);
            btnBrowseBin.Name = "btnBrowseBin";
            btnBrowseBin.Size = new Size(75, 27);
            btnBrowseBin.TabIndex = 2;
            btnBrowseBin.Text = "浏览…";
            btnBrowseBin.UseVisualStyleBackColor = true;
            btnBrowseBin.Click += BtnBrowseBin_Click;
            // 
            // lblJson
            // 
            lblJson.AutoSize = true;
            lblJson.Location = new Point(12, 62);
            lblJson.Name = "lblJson";
            lblJson.Size = new Size(81, 17);
            lblJson.TabIndex = 3;
            lblJson.Text = "附加UDS配置";
            // 
            // lblOut
            // 
            lblOut.AutoSize = true;
            lblOut.Location = new Point(12, 94);
            lblOut.Name = "lblOut";
            lblOut.Size = new Size(56, 17);
            lblOut.TabIndex = 6;
            lblOut.Text = "输出文件";
            // 
            // txtOut
            // 
            txtOut.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtOut.BackColor = SystemColors.Control;
            txtOut.Location = new Point(100, 91);
            txtOut.Name = "txtOut";
            txtOut.ReadOnly = true;
            txtOut.Size = new Size(386, 23);
            txtOut.TabIndex = 7;
            // 
            // btnPatch
            // 
            btnPatch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnPatch.Location = new Point(386, 125);
            btnPatch.Name = "btnPatch";
            btnPatch.Size = new Size(100, 30);
            btnPatch.TabIndex = 8;
            btnPatch.Text = "打包";
            btnPatch.UseVisualStyleBackColor = true;
            btnPatch.Click += BtnPatch_Click;
            // 
            // lblStatus
            // 
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(100, 132);
            lblStatus.MaximumSize = new Size(500, 0);
            lblStatus.Name = "lblStatus";
            lblStatus.Size = new Size(0, 17);
            lblStatus.TabIndex = 9;
            // 
            // rtbInfo
            // 
            rtbInfo.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            rtbInfo.Location = new Point(12, 161);
            rtbInfo.Name = "rtbInfo";
            rtbInfo.ReadOnly = true;
            rtbInfo.ScrollBars = RichTextBoxScrollBars.Vertical;
            rtbInfo.Size = new Size(478, 118);
            rtbInfo.TabIndex = 10;
            rtbInfo.Text = "";
            // 
            // btLoadByConfig
            // 
            btLoadByConfig.Location = new Point(100, 55);
            btLoadByConfig.Name = "btLoadByConfig";
            btLoadByConfig.Size = new Size(115, 30);
            btLoadByConfig.TabIndex = 11;
            btLoadByConfig.Text = "从配置加载";
            btLoadByConfig.UseVisualStyleBackColor = true;
            btLoadByConfig.Click += BtLoadByConfig_Click;
            // 
            // btLoadFromJson
            // 
            btLoadFromJson.Location = new Point(221, 55);
            btLoadFromJson.Name = "btLoadFromJson";
            btLoadFromJson.Size = new Size(115, 30);
            btLoadFromJson.TabIndex = 12;
            btLoadFromJson.Text = "从json加载";
            btLoadFromJson.UseVisualStyleBackColor = true;
            btLoadFromJson.Click += BtLoadFromJson_Click;
            // 
            // FrmUdsPatchFw
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(502, 291);
            Controls.Add(btLoadFromJson);
            Controls.Add(btLoadByConfig);
            Controls.Add(rtbInfo);
            Controls.Add(lblStatus);
            Controls.Add(btnPatch);
            Controls.Add(lblOut);
            Controls.Add(txtOut);
            Controls.Add(lblJson);
            Controls.Add(btnBrowseBin);
            Controls.Add(lblBin);
            Controls.Add(txtBin);
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FrmUdsPatchFw";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "固件打包（BIN → NBIN）";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblBin;
        private TextBox txtBin;
        private Button btnBrowseBin;
        private Label lblJson;
        private Label lblOut;
        private TextBox txtOut;
        private Button btnPatch;
        private Label lblStatus;
        private RichTextBox rtbInfo;
        private Button btLoadByConfig;
        private Button btLoadFromJson;
    }
}
