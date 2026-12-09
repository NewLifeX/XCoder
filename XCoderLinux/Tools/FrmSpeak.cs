using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using Gtk;
using NewLife;

namespace XCoder.Tools
{
    [DisplayName("语音助手")]
    public partial class FrmSpeak : Box, IXForm
    {
        public FrmSpeak(Orientation orientation = Orientation.Horizontal, Int32 spacing = 2) : base(orientation, spacing)
        {
            InitializeComponent();
        }

        private void btnSpeak_Click(Object sender, EventArgs e)
        {
            var txt = richTextBox1.Buffer.Text;
            if (txt.IsNullOrEmpty()) return;

            // SpeakAsync 经 Assembly.Load 动态加载语音引擎，标注了 RequiresUnreferencedCode；
            // 该工具只在 JIT 自包含发布中提供，GtkSharp 版不做 NativeAOT/裁剪，这里压掉对应警告
#pragma warning disable IL2026
            txt.SpeakAsync();
#pragma warning restore IL2026


        }
    }
}
