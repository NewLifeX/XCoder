namespace ALib.CAN
{
    partial class FrmCanMsgSend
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
            canMsg_Uc1 = new CanMsg_Uc();
            btSend = new Button();
            lbLastSend = new Label();
            SuspendLayout();
            // 
            // canMsg_Uc1
            // 
            canMsg_Uc1.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            canMsg_Uc1.Location = new Point(12, 12);
            canMsg_Uc1.Name = "canMsg_Uc1";
            canMsg_Uc1.Size = new Size(315, 60);
            canMsg_Uc1.TabIndex = 0;
            // 
            // btSend
            // 
            btSend.Anchor = AnchorStyles.Top;
            btSend.Location = new Point(125, 78);
            btSend.Name = "btSend";
            btSend.Size = new Size(75, 23);
            btSend.TabIndex = 1;
            btSend.Text = "发送";
            btSend.UseVisualStyleBackColor = true;
            btSend.Click += btSend_Click;
            // 
            // lbLastSend
            // 
            lbLastSend.AutoSize = true;
            lbLastSend.Location = new Point(14, 102);
            lbLastSend.Name = "lbLastSend";
            lbLastSend.Size = new Size(14, 17);
            lbLastSend.TabIndex = 2;
            lbLastSend.Text = "..";
            // 
            // FrmCanMsgSend
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(339, 129);
            Controls.Add(lbLastSend);
            Controls.Add(btSend);
            Controls.Add(canMsg_Uc1);
            Name = "FrmCanMsgSend";
            Text = "FrmCanMsgSend";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private CanMsg_Uc canMsg_Uc1;
        private Button btSend;
        private Label lbLastSend;
    }
}