using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using NewLife;

namespace NewLife.XCoder.Tools.Crypto;

/// <summary>加密解密工具</summary>
public partial class CryptoToolView : UserControl
{
    private sealed class CommandGroup
    {
        public TextBlock Header { get; init; } = null!;
        public WrapPanel Panel { get; init; } = null!;
        public List<(CryptoCommandInfo Info, Button Button)> Items { get; } = [];
    }

    private readonly List<CommandGroup> _groups = [];
    private readonly Dictionary<CryptoCommand, Button> _buttons = [];
    private CryptoCommandInfo _current = CryptoCommands.All[0];
    private CryptoCommand? _parameterCommand;
    private Boolean _multiLineResult;
    private Boolean _running;

    /// <summary>实例化</summary>
    public CryptoToolView()
    {
        InitializeComponent();

        BuildCommandList();
        SelectCommand(CryptoCommands.Find(CryptoCommand.Md5_32));

        RunButton.Click += (_, _) => Run();
        SwapButton.Click += (_, _) => Swap();
        ClearButton.Click += (_, _) => Clear();
        CopyButton.Click += (_, _) => _ = CopyAsync();
        CopyResultButton.Click += (_, _) => _ = CopyAsync();
        GenerateKeyButton.Click += OnGenerateKey;

        FilterBox.TextChanged += (_, _) => ApplyFilter();
        FilterBox.KeyDown += OnFilterKeyDown;

        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);

        SetStatus("等待执行", false);
    }

    #region 命令栏
    private void BuildCommandList()
    {
        foreach (var group in CryptoCommands.All.GroupBy(e => e.Group))
        {
            var header = new TextBlock { Text = group.Key };
            header.Classes.Add("sideLabel");

            var panel = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                ItemWidth = 110,
                ItemHeight = 26,
                ItemSpacing = 4,
                LineSpacing = 2,
            };
            var ui = new CommandGroup { Header = header, Panel = panel };
            foreach (var info in group)
            {
                var button = new Button
                {
                    Content = info.Title,
                    Tag = info.Command,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                };
                button.Classes.Add("cmd");
                ToolTip.SetTip(button, info.Description);
                button.Click += OnCommandClick;

                panel.Children.Add(button);
                ui.Items.Add((info, button));
                _buttons[info.Command] = button;
            }

            CommandPanel.Children.Add(header);
            CommandPanel.Children.Add(panel);
            _groups.Add(ui);
        }
    }

    private void ApplyFilter()
    {
        var key = FilterBox.Text?.Trim();
        var has = !key.IsNullOrEmpty();
        foreach (var group in _groups)
        {
            var any = false;
            foreach (var (info, button) in group.Items)
            {
                var visible = !has || Match(info, key!);
                button.IsVisible = visible;
                any |= visible;
            }

            group.Header.IsVisible = any;
            group.Panel.IsVisible = any;
        }
    }

    private static Boolean Match(CryptoCommandInfo info, String key) =>
        info.Title.Contains(key, StringComparison.OrdinalIgnoreCase) ||
        info.Description.Contains(key, StringComparison.OrdinalIgnoreCase) ||
        info.SearchKeys.Contains(key, StringComparison.OrdinalIgnoreCase) ||
        info.Group.Contains(key, StringComparison.OrdinalIgnoreCase);

    private void OnCommandClick(Object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: CryptoCommand command }) return;

        SelectCommand(CryptoCommands.Find(command));
        Run();
    }

    private void OnFilterKeyDown(Object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        foreach (var group in _groups)
        {
            foreach (var (info, button) in group.Items)
            {
                if (!button.IsVisible) continue;

                SelectCommand(info);
                Run();
                e.Handled = true;
                return;
            }
        }
    }

    private void SelectCommand(CryptoCommandInfo info)
    {
        var changed = _current.Command != info.Command;
        _current = info;
        TitleText.Text = info.Title;
        DescText.Text = info.Description;
        InputBox.PlaceholderText = info.InputPlaceholder;
        SetActiveButton(info.Command);

        if (changed)
        {
            OutputBox.Text = "";
            _multiLineResult = false;
        }

        ParamPanel.IsVisible = info.UsesRsaKey || info.UsesSignature || info.UsesParameter;
        RsaPanel.IsVisible = info.UsesRsaKey;
        SignaturePanel.IsVisible = info.UsesSignature;
        ParamRow.IsVisible = info.UsesParameter;
        if (info.UsesParameter)
        {
            ParamLabel.Text = info.ParameterTitle;
            ParamBox.PlaceholderText = info.ParameterPlaceholder;
            if (_parameterCommand != info.Command) ParamBox.Text = "";
            _parameterCommand = info.Command;
        }
        else
        {
            _parameterCommand = null;
        }

        InputPanel.IsVisible = info.UsesInput;
        SwapButton.IsEnabled = info.UsesInput;
        InputFormatPanel.IsVisible = info.UsesInputFormat;
        OutputFormatPanel.IsVisible = info.UsesOutputFormats;

        if (info.UsesInput)
        {
            Grid.SetColumn(OutputPanel, 1);
            Grid.SetColumnSpan(OutputPanel, 1);
        }
        else
        {
            Grid.SetColumn(OutputPanel, 0);
            Grid.SetColumnSpan(OutputPanel, 2);
        }

        if (info.UsesOutputFormats)
        {
            var (text, hex, base64) = info.Command switch
            {
                CryptoCommand.RsaEncrypt or CryptoCommand.RsaSign => (false, false, true),
                CryptoCommand.RsaDecrypt => (true, false, false),
                _ => (false, true, true),
            };
            OutputTextBox.IsChecked = text;
            OutputHexBox.IsChecked = hex;
            OutputBase64Box.IsChecked = base64;
        }

        if (info.UsesInputFormat)
        {
            var base64 = info.Command == CryptoCommand.RsaDecrypt;
            InputTextRadio.IsChecked = !base64;
            InputBase64Radio.IsChecked = base64;
            InputHexRadio.IsChecked = false;
        }
    }

    private void SetActiveButton(CryptoCommand command)
    {
        foreach (var item in _buttons)
        {
            item.Value.Classes.Set("active", item.Key == command);
        }
    }
    #endregion

    #region 执行
    private async void Run()
    {
        if (_running) return;

        var info = _current;
        var input = InputBox.Text ?? "";
        if (info.UsesInput && info.RequiresInput && input.Length == 0)
        {
            OutputBox.Text = "";
            _multiLineResult = false;
            SetStatus("请先输入待处理内容", true);
            InputBox.Focus();
            return;
        }

        if (info.UsesRsaKey)
        {
            try
            {
                EnsureRsaKey(info);
            }
            catch (Exception ex)
            {
                SetStatus("生成 RSA 密钥失败：" + ex.Message, true);
                return;
            }
        }

        var options = BuildOptions(info);
        if (info.UsesOutputFormats && !options.TextOutput && !options.HexOutput && !options.Base64Output)
        {
            SetStatus("请至少选择一种输出格式", true);
            return;
        }

        _running = true;
        RunButton.IsEnabled = false;
        SetStatus("执行中…", false);
        var sw = Stopwatch.StartNew();
        try
        {
            var result = await Task.Run(() => CryptoService.Execute(info.Command, input, options));
            sw.Stop();
            if (_current.Command != info.Command) return;

            OutputBox.Text = result.Text;
            _multiLineResult = info.UsesOutputFormats || info.Command is CryptoCommand.HexEncode or CryptoCommand.Base64Encode or CryptoCommand.UrlEncode;

            if (result.IsError)
                SetStatus(result.Text, true);
            else
                SetStatus($"完成 · {sw.ElapsedMilliseconds} ms · 输出 {result.Text.Length} 字符", false);
        }
        catch (Exception ex)
        {
            OutputBox.Text = "";
            SetStatus("执行失败：" + ex.Message, true);
        }
        finally
        {
            _running = false;
            RunButton.IsEnabled = true;
        }
    }

    private CryptoOptions BuildOptions(CryptoCommandInfo info) => new()
    {
        InputFormat = InputHexRadio.IsChecked == true
            ? CryptoInputFormat.Hex
            : InputBase64Radio.IsChecked == true ? CryptoInputFormat.Base64 : CryptoInputFormat.Text,
        TextOutput = OutputTextBox.IsChecked == true,
        HexOutput = OutputHexBox.IsChecked == true,
        Base64Output = OutputBase64Box.IsChecked == true,
        Key = ResolveRsaKey(info),
        Signature = SignatureBox.Text ?? "",
        Parameter = ParamBox.Text ?? "",
    };

    private String ResolveRsaKey(CryptoCommandInfo info)
    {
        var privateKey = PrivateKeyBox.Text?.Trim() ?? "";
        var publicKey = PublicKeyBox.Text?.Trim() ?? "";

        return info.Command is CryptoCommand.RsaDecrypt or CryptoCommand.RsaSign
            ? privateKey
            : publicKey.Length > 0 ? publicKey : privateKey;
    }

    private void EnsureRsaKey(CryptoCommandInfo info)
    {
        if (info.Command is not (CryptoCommand.RsaEncrypt or CryptoCommand.RsaSign)) return;
        if (ResolveRsaKey(info).Length > 0) return;

        var keys = CryptoService.GenerateRsaKeyPair();
        PrivateKeyBox.Text = keys.PrivateKey;
        PublicKeyBox.Text = keys.PublicKey;
    }

    private async void OnGenerateKey(Object? sender, RoutedEventArgs e)
    {
        GenerateKeyButton.IsEnabled = false;
        SetStatus("正在生成 2048 位 RSA 密钥对…", false);
        try
        {
            var keys = await Task.Run(() => CryptoService.GenerateRsaKeyPair());
            PrivateKeyBox.Text = keys.PrivateKey;
            PublicKeyBox.Text = keys.PublicKey;
            SetStatus("密钥对已生成：私钥用于解密/签名，公钥用于加密/验签", false);
        }
        catch (Exception ex)
        {
            SetStatus("生成失败：" + ex.Message, true);
        }
        finally
        {
            GenerateKeyButton.IsEnabled = true;
        }
    }

    private void OnPreviewKeyDown(Object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            Run();
            e.Handled = true;
        }
    }
    #endregion

    #region 辅助
    private void Swap()
    {
        var text = OutputBox.Text ?? "";
        if (text.Length == 0)
        {
            SetStatus("没有可交换的结果", true);
            return;
        }

        if (_multiLineResult)
        {
            foreach (var line in text.Split('\n'))
            {
                var item = line.TrimEnd('\r');
                if (item.Length > 0)
                {
                    text = item;
                    break;
                }
            }
        }

        var old = InputBox.Text ?? "";
        InputBox.Text = text;
        OutputBox.Text = old;
        SetStatus("已把结果转为输入", false);
    }

    private void Clear()
    {
        InputBox.Text = "";
        OutputBox.Text = "";
        SetStatus("已清空", false);
        if (InputPanel.IsVisible) InputBox.Focus();
    }

    private async Task CopyAsync()
    {
        var text = OutputBox.Text ?? "";
        if (text.Length == 0)
        {
            SetStatus("没有可复制的结果", true);
            return;
        }

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard == null)
        {
            SetStatus("当前环境无法访问剪贴板", true);
            return;
        }

        await clipboard.SetTextAsync(text);
        SetStatus("已复制到剪贴板", false);
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = text;
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error && (text.StartsWith("完成") || text.StartsWith("已复制") || text.StartsWith("已把") || text.StartsWith("验证通过") || text.StartsWith("密钥对已生成")));
    }
    #endregion
}