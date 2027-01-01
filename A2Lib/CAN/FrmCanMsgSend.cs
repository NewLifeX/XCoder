using NewLife.Log;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ALib.CAN
{
    public partial class FrmCanMsgSend : Form
    {
        public FrmCanMsgSend()
        {
            InitializeComponent();
        }

        private ICanPort _port = null;

        public ICanPort CanPort 
        {
            get { return _port; }
            set 
            {
                _port = value;
                if (_port != null) btSend.Enabled = true;
            }
        }

        private void btSend_Click(object sender, EventArgs e)
        {
            var msg = canMsg_Uc1.ToMsg();
            lbLastSend.Text = msg.ToString();

            WriteLog("Send " + lbLastSend.Text);

            _port?.Send(msg);
        }

        #region 日志

        /// <summary>日志</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ILog Log { get; set; } = Logger.Null;

        public void WriteLog(String format, params Object[] args) => Log?.Info(format, args);

        #endregion
    }
}
