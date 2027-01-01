namespace ALib.CAN.UdsUpgrade
{
    partial class FrmUdsTarget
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
            grpEdit = new GroupBox();
            lblTip = new Label();
            txtMinSendIntervalMs = new TextBox();
            lblMinSendIntervalMs = new Label();
            txtEraseUnit = new TextBox();
            lblEraseUnit = new Label();
            txtAppMax = new TextBox();
            lblAppMax = new Label();
            txtAppAddr = new TextBox();
            lblAppAddr = new Label();
            txtResponseId = new TextBox();
            lblResponseId = new Label();
            txtRequestId = new TextBox();
            lblRequestId = new Label();
            cmbBitrate = new ComboBox();
            lblBitrate = new Label();
            txtHint = new TextBox();
            lblHint = new Label();
            txtName = new TextBox();
            lblName = new Label();
            btnSave = new Button();
            btnCancel = new Button();
            btSaveJson = new Button();
            btImportJson = new Button();
            grpEdit.SuspendLayout();
            SuspendLayout();
            // 
            // grpEdit
            // 
            grpEdit.Controls.Add(lblTip);
            grpEdit.Controls.Add(txtMinSendIntervalMs);
            grpEdit.Controls.Add(lblMinSendIntervalMs);
            grpEdit.Controls.Add(txtEraseUnit);
            grpEdit.Controls.Add(lblEraseUnit);
            grpEdit.Controls.Add(txtAppMax);
            grpEdit.Controls.Add(lblAppMax);
            grpEdit.Controls.Add(txtAppAddr);
            grpEdit.Controls.Add(lblAppAddr);
            grpEdit.Controls.Add(txtResponseId);
            grpEdit.Controls.Add(lblResponseId);
            grpEdit.Controls.Add(txtRequestId);
            grpEdit.Controls.Add(lblRequestId);
            grpEdit.Controls.Add(cmbBitrate);
            grpEdit.Controls.Add(lblBitrate);
            grpEdit.Controls.Add(txtHint);
            grpEdit.Controls.Add(lblHint);
            grpEdit.Controls.Add(txtName);
            grpEdit.Controls.Add(lblName);
            grpEdit.Location = new Point(12, 12);
            grpEdit.Name = "grpEdit";
            grpEdit.Size = new Size(516, 363);
            grpEdit.TabIndex = 0;
            grpEdit.TabStop = false;
            grpEdit.Text = "目标参数";
            // 
            // lblTip
            // 
            lblTip.AutoSize = true;
            lblTip.ForeColor = SystemColors.GrayText;
            lblTip.Location = new Point(16, 331);
            lblTip.Name = "lblTip";
            lblTip.Size = new Size(352, 17);
            lblTip.TabIndex = 18;
            lblTip.Text = "地址/ID/长度支持 0x 前缀十六进制；波特率与帧间隔按十进制。";
            // 
            // txtMinSendIntervalMs
            // 
            txtMinSendIntervalMs.Location = new Point(132, 301);
            txtMinSendIntervalMs.Name = "txtMinSendIntervalMs";
            txtMinSendIntervalMs.Size = new Size(180, 23);
            txtMinSendIntervalMs.TabIndex = 17;
            // 
            // lblMinSendIntervalMs
            // 
            lblMinSendIntervalMs.AutoSize = true;
            lblMinSendIntervalMs.Location = new Point(16, 304);
            lblMinSendIntervalMs.Name = "lblMinSendIntervalMs";
            lblMinSendIntervalMs.Size = new Size(117, 17);
            lblMinSendIntervalMs.TabIndex = 16;
            lblMinSendIntervalMs.Text = "连续帧最小间隔(ms)";
            // 
            // txtEraseUnit
            // 
            txtEraseUnit.Location = new Point(132, 268);
            txtEraseUnit.Name = "txtEraseUnit";
            txtEraseUnit.Size = new Size(180, 23);
            txtEraseUnit.TabIndex = 15;
            // 
            // lblEraseUnit
            // 
            lblEraseUnit.AutoSize = true;
            lblEraseUnit.Location = new Point(16, 271);
            lblEraseUnit.Name = "lblEraseUnit";
            lblEraseUnit.Size = new Size(88, 17);
            lblEraseUnit.TabIndex = 14;
            lblEraseUnit.Text = "擦除单元(字节)";
            // 
            // txtAppMax
            // 
            txtAppMax.Location = new Point(132, 235);
            txtAppMax.Name = "txtAppMax";
            txtAppMax.Size = new Size(180, 23);
            txtAppMax.TabIndex = 13;
            // 
            // lblAppMax
            // 
            lblAppMax.AutoSize = true;
            lblAppMax.Location = new Point(16, 238);
            lblAppMax.Name = "lblAppMax";
            lblAppMax.Size = new Size(82, 17);
            lblAppMax.TabIndex = 12;
            lblAppMax.Text = "APP 分区上限";
            // 
            // txtAppAddr
            // 
            txtAppAddr.Location = new Point(132, 202);
            txtAppAddr.Name = "txtAppAddr";
            txtAppAddr.Size = new Size(180, 23);
            txtAppAddr.TabIndex = 11;
            // 
            // lblAppAddr
            // 
            lblAppAddr.AutoSize = true;
            lblAppAddr.Location = new Point(16, 205);
            lblAppAddr.Name = "lblAppAddr";
            lblAppAddr.Size = new Size(82, 17);
            lblAppAddr.TabIndex = 10;
            lblAppAddr.Text = "APP 起始地址";
            // 
            // txtResponseId
            // 
            txtResponseId.Location = new Point(132, 169);
            txtResponseId.Name = "txtResponseId";
            txtResponseId.Size = new Size(180, 23);
            txtResponseId.TabIndex = 9;
            // 
            // lblResponseId
            // 
            lblResponseId.AutoSize = true;
            lblResponseId.Location = new Point(16, 172);
            lblResponseId.Name = "lblResponseId";
            lblResponseId.Size = new Size(79, 17);
            lblResponseId.TabIndex = 8;
            lblResponseId.Text = "响应 CAN ID";
            // 
            // txtRequestId
            // 
            txtRequestId.Location = new Point(132, 136);
            txtRequestId.Name = "txtRequestId";
            txtRequestId.Size = new Size(180, 23);
            txtRequestId.TabIndex = 7;
            // 
            // lblRequestId
            // 
            lblRequestId.AutoSize = true;
            lblRequestId.Location = new Point(16, 139);
            lblRequestId.Name = "lblRequestId";
            lblRequestId.Size = new Size(79, 17);
            lblRequestId.TabIndex = 6;
            lblRequestId.Text = "请求 CAN ID";
            // 
            // cmbBitrate
            // 
            cmbBitrate.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbBitrate.FormattingEnabled = true;
            cmbBitrate.Location = new Point(132, 103);
            cmbBitrate.Name = "cmbBitrate";
            cmbBitrate.Size = new Size(180, 25);
            cmbBitrate.TabIndex = 5;
            // 
            // lblBitrate
            // 
            lblBitrate.AutoSize = true;
            lblBitrate.Location = new Point(16, 106);
            lblBitrate.Name = "lblBitrate";
            lblBitrate.Size = new Size(74, 17);
            lblBitrate.TabIndex = 4;
            lblBitrate.Text = "波特率(bps)";
            // 
            // txtHint
            // 
            txtHint.Location = new Point(132, 66);
            txtHint.Name = "txtHint";
            txtHint.Size = new Size(360, 23);
            txtHint.TabIndex = 3;
            // 
            // lblHint
            // 
            lblHint.AutoSize = true;
            lblHint.Location = new Point(16, 69);
            lblHint.Name = "lblHint";
            lblHint.Size = new Size(56, 17);
            lblHint.TabIndex = 2;
            lblHint.Text = "连接提示";
            // 
            // txtName
            // 
            txtName.Location = new Point(132, 33);
            txtName.Name = "txtName";
            txtName.Size = new Size(300, 23);
            txtName.TabIndex = 1;
            // 
            // lblName
            // 
            lblName.AutoSize = true;
            lblName.Location = new Point(16, 36);
            lblName.Name = "lblName";
            lblName.Size = new Size(56, 17);
            lblName.TabIndex = 0;
            lblName.Text = "设备名称";
            // 
            // btnSave
            // 
            btnSave.Location = new Point(362, 381);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(80, 30);
            btnSave.TabIndex = 2;
            btnSave.Text = "保存";
            btnSave.UseVisualStyleBackColor = true;
            btnSave.Click += BtnSave_Click;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(448, 381);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(80, 30);
            btnCancel.TabIndex = 3;
            btnCancel.Text = "取消";
            btnCancel.UseVisualStyleBackColor = true;
            btnCancel.Click += BtnCancel_Click;
            // 
            // btSaveJson
            // 
            btSaveJson.Location = new Point(166, 381);
            btSaveJson.Name = "btSaveJson";
            btSaveJson.Size = new Size(97, 30);
            btSaveJson.TabIndex = 4;
            btSaveJson.Text = "另存为 JSON";
            btSaveJson.UseVisualStyleBackColor = true;
            btSaveJson.Click += BtSaveJson_Click;
            // 
            // btImportJson
            // 
            btImportJson.Location = new Point(63, 381);
            btImportJson.Name = "btImportJson";
            btImportJson.Size = new Size(97, 30);
            btImportJson.TabIndex = 5;
            btImportJson.Text = "从 JSON 导入";
            btImportJson.UseVisualStyleBackColor = true;
            btImportJson.Click += BtImportJson_Click;
            // 
            // FrmUdsTarget
            // 
            AcceptButton = btnSave;
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            CancelButton = btnCancel;
            ClientSize = new Size(540, 423);
            Controls.Add(btImportJson);
            Controls.Add(btSaveJson);
            Controls.Add(btnSave);
            Controls.Add(btnCancel);
            Controls.Add(grpEdit);
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FrmUdsTarget";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "升级目标编辑";
            grpEdit.ResumeLayout(false);
            grpEdit.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.GroupBox grpEdit;
        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label lblHint;
        private System.Windows.Forms.TextBox txtHint;
        private System.Windows.Forms.Label lblBitrate;
        private System.Windows.Forms.ComboBox cmbBitrate;
        private System.Windows.Forms.Label lblRequestId;
        private System.Windows.Forms.TextBox txtRequestId;
        private System.Windows.Forms.Label lblResponseId;
        private System.Windows.Forms.TextBox txtResponseId;
        private System.Windows.Forms.Label lblAppAddr;
        private System.Windows.Forms.TextBox txtAppAddr;
        private System.Windows.Forms.Label lblAppMax;
        private System.Windows.Forms.TextBox txtAppMax;
        private System.Windows.Forms.Label lblEraseUnit;
        private System.Windows.Forms.TextBox txtEraseUnit;
        private System.Windows.Forms.Label lblMinSendIntervalMs;
        private System.Windows.Forms.TextBox txtMinSendIntervalMs;
        private System.Windows.Forms.Label lblTip;
        private System.Windows.Forms.Button btnSave;
        private System.Windows.Forms.Button btnCancel;
        private Button btSaveJson;
        private Button btImportJson;
    }
}
