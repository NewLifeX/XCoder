using System;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace NewLife.XCoder.Tools.Regex;

/// <summary>正则表达式工具</summary>
public partial class RegexToolView : UserControl
{
    /// <summary>实例化</summary>
    public RegexToolView()
    {
        InitializeComponent();

        MatchButton.Click += OnMatch;
        ReplaceButton.Click += OnReplace;
    }

    private RegexOptions Options
    {
        get
        {
            var options = RegexOptions.None;
            if (IgnoreCaseBox.IsChecked == true) options |= RegexOptions.IgnoreCase;
            if (MultilineBox.IsChecked == true) options |= RegexOptions.Multiline;
            if (SinglelineBox.IsChecked == true) options |= RegexOptions.Singleline;

            return options;
        }
    }

    private void OnMatch(Object? sender, RoutedEventArgs e)
    {
        try
        {
            var list = RegexService.Matches(InputBox.Text ?? "", PatternBox.Text ?? "", Options);
            var sb = new StringBuilder();
            for (var i = 0; i < list.Count; i++)
            {
                var item = list[i];
                sb.AppendLine($"#{i + 1}  [{item.Index},{item.Length}]  {item.Value}");
                if (item.Groups.Count > 1)
                {
                    for (var g = 1; g < item.Groups.Count; g++) sb.AppendLine($"    ${g} = {item.Groups[g]}");
                }
            }

            OutputBox.Text = sb.ToString().TrimEnd();
            SetStatus($"共 {list.Count} 处匹配", false);
        }
        catch (Exception ex)
        {
            OutputBox.Text = "";
            SetStatus(ex.Message, true);
        }
    }

    private void OnReplace(Object? sender, RoutedEventArgs e)
    {
        try
        {
            OutputBox.Text = RegexService.Replace(InputBox.Text ?? "", PatternBox.Text ?? "", ReplacementBox.Text ?? "", Options);
            SetStatus("替换完成", false);
        }
        catch (Exception ex)
        {
            OutputBox.Text = "";
            SetStatus(ex.Message, true);
        }
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = NewLife.XCoder.Services.LocalizationService.Translate(text);
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
