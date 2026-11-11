using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace NewLife.XCoder.Tools.Crypto;

/// <summary>加密解密工具</summary>
public partial class CryptoToolView : UserControl
{
    /// <summary>实例化</summary>
    public CryptoToolView()
    {
        InitializeComponent();

        RunButton.Click += OnRun;
        SwapButton.Click += (_, _) =>
        {
            InputBox.Text = OutputBox.Text ?? "";
            OutputBox.Text = "";
            SetStatus("已把结果转回输入", false);
        };
        ClearButton.Click += (_, _) =>
        {
            InputBox.Text = "";
            OutputBox.Text = "";
            SetStatus("等待操作", false);
        };
        InputBox.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter && e.KeyModifiers == Avalonia.Input.KeyModifiers.Control)
            {
                OnRun(null, new RoutedEventArgs());
                e.Handled = true;
            }
        };
    }

    private CryptoOperation Operation => (CryptoOperation)Math.Max(0, OperationBox.SelectedIndex);

    private void OnRun(Object? sender, RoutedEventArgs e)
    {
        try
        {
            OutputBox.Text = CryptoService.Run(InputBox.Text ?? "", Operation);
            SetStatus("完成", false);
        }
        catch (Exception ex)
        {
            OutputBox.Text = "";
            SetStatus("执行失败：" + ex.Message, true);
        }
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = text;
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
