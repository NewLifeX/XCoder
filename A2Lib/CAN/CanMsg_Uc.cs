using NewLife;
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
    public partial class CanMsg_Uc : UserControl
    {
        public CanMsg_Uc()
        {
            InitializeComponent();
            tbID.KeyPress += (s, e) => HandleKeyPress(e, false);
            tbID.TextChanged += (s, e) => FilterText(tbID, false);
            tbData.KeyPress += (s, e) => HandleKeyPress(e, true);
            tbData.TextChanged += (s, e) => FilterText(tbData, true);
        }

        // 判断字符是否为允许的 HEX 字符；allowSeparator 为 true 时额外允许空格与制表符
        private static bool IsAllowedChar(char c, bool allowSeparator)
        {
            if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'F') || (c >= 'a' && c <= 'f'))
                return true;
            return allowSeparator && (c == ' ' || c == '\t');
        }

        // 拦截键入的非法字符，放行控制字符（退格等）以便编辑
        private static void HandleKeyPress(KeyPressEventArgs e, bool allowSeparator)
        {
            if (!char.IsControl(e.KeyChar) && !IsAllowedChar(e.KeyChar, allowSeparator))
                e.Handled = true;
        }

        // 过滤粘贴等非键入途径带入的非法字符，并保持光标位置
        private static void FilterText(TextBox box, bool allowSeparator)
        {
            string text = box.Text;
            int len = text.Length;
            var sb = new StringBuilder(len);
            for (int i = 0; i < len; i++)
            {
                if (IsAllowedChar(text[i], allowSeparator))
                    sb.Append(text[i]);
            }
            if (sb.Length == len) return;

            int selStart = box.SelectionStart;
            int newSel = 0;
            for (int i = 0; i < selStart && i < len; i++)
            {
                if (IsAllowedChar(text[i], allowSeparator))
                    newSel++;
            }
            box.Text = sb.ToString();
            box.SelectionStart = Math.Min(newSel, box.Text.Length);
        }

        public CanMsg ToMsg()
        {
            // 0x87654321 to int（大端 HEX 字符串按数值解析，空串为 0）
            var canid = Convert.ToInt32(tbID.Text, 16);
            var data = tbData.Text.ToHex();
            // 限制8字节
            if (data.Length > 8) data = data.ReadBytes(0, 8);
            
            if (!cbRemote.Checked)
            {
                if (data.Length < 0) return null;
            }
            return new CanMsg(canid, data, cbRemote.Checked, cbExt.Checked);
        }
    }
}
