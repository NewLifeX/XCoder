namespace ALib.CAN.UdsUpgrade
{
    partial class FrmUdsConfig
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
            grpList = new GroupBox();
            lstTargets = new ListBox();
            btnAdd = new Button();
            btnEdit = new Button();
            btnDelete = new Button();
            btnUp = new Button();
            btnDown = new Button();
            btnSave = new Button();
            btnCancel = new Button();
            grpList.SuspendLayout();
            SuspendLayout();
            // 
            // grpList
            // 
            grpList.Controls.Add(lstTargets);
            grpList.Controls.Add(btnAdd);
            grpList.Controls.Add(btnEdit);
            grpList.Controls.Add(btnDelete);
            grpList.Controls.Add(btnUp);
            grpList.Controls.Add(btnDown);
            grpList.Location = new Point(12, 12);
            grpList.Name = "grpList";
            grpList.Size = new Size(516, 340);
            grpList.TabIndex = 0;
            grpList.TabStop = false;
            grpList.Text = "升级目标";
            // 
            // lstTargets
            // 
            lstTargets.FormattingEnabled = true;
            lstTargets.ItemHeight = 17;
            lstTargets.Location = new Point(16, 36);
            lstTargets.Name = "lstTargets";
            lstTargets.Size = new Size(300, 288);
            lstTargets.TabIndex = 0;
            lstTargets.SelectedIndexChanged += LstTargets_SelectedIndexChanged;
            // 
            // btnAdd
            // 
            btnAdd.Location = new Point(330, 40);
            btnAdd.Name = "btnAdd";
            btnAdd.Size = new Size(120, 28);
            btnAdd.TabIndex = 1;
            btnAdd.Text = "新增";
            btnAdd.UseVisualStyleBackColor = true;
            btnAdd.Click += BtnAdd_Click;
            // 
            // btnEdit
            // 
            btnEdit.Location = new Point(330, 76);
            btnEdit.Name = "btnEdit";
            btnEdit.Size = new Size(120, 28);
            btnEdit.TabIndex = 2;
            btnEdit.Text = "编辑";
            btnEdit.UseVisualStyleBackColor = true;
            btnEdit.Click += BtnEdit_Click;
            // 
            // btnDelete
            // 
            btnDelete.Location = new Point(330, 112);
            btnDelete.Name = "btnDelete";
            btnDelete.Size = new Size(120, 28);
            btnDelete.TabIndex = 3;
            btnDelete.Text = "删除";
            btnDelete.UseVisualStyleBackColor = true;
            btnDelete.Click += BtnDelete_Click;
            // 
            // btnUp
            // 
            btnUp.Location = new Point(330, 156);
            btnUp.Name = "btnUp";
            btnUp.Size = new Size(120, 28);
            btnUp.TabIndex = 4;
            btnUp.Text = "上移";
            btnUp.UseVisualStyleBackColor = true;
            btnUp.Visible = false;
            btnUp.Click += BtnUp_Click;
            // 
            // btnDown
            // 
            btnDown.Location = new Point(330, 192);
            btnDown.Name = "btnDown";
            btnDown.Size = new Size(120, 28);
            btnDown.TabIndex = 5;
            btnDown.Text = "下移";
            btnDown.UseVisualStyleBackColor = true;
            btnDown.Visible = false;
            btnDown.Click += BtnDown_Click;
            // 
            // btnSave
            // 
            btnSave.Location = new Point(360, 362);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(80, 30);
            btnSave.TabIndex = 1;
            btnSave.Text = "保存";
            btnSave.UseVisualStyleBackColor = true;
            btnSave.Click += BtnSave_Click;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(448, 362);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(80, 30);
            btnCancel.TabIndex = 2;
            btnCancel.Text = "取消";
            btnCancel.UseVisualStyleBackColor = true;
            btnCancel.Click += BtnCancel_Click;
            // 
            // FrmUdsConfig
            // 
            AcceptButton = btnSave;
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            CancelButton = btnCancel;
            ClientSize = new Size(540, 404);
            Controls.Add(btnSave);
            Controls.Add(btnCancel);
            Controls.Add(grpList);
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FrmUdsConfig";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "升级目标配置";
            grpList.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private GroupBox grpList;
        private ListBox lstTargets;
        private Button btnAdd;
        private Button btnEdit;
        private Button btnDelete;
        private Button btnUp;
        private Button btnDown;
        private Button btnSave;
        private Button btnCancel;
    }
}
