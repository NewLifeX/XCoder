using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;
using NewLife.XCoder.Services;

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

        PatternBox.ContextMenu = CreateEditorMenu(PatternBox, "Pattern templates", RegexTemplateLibrary.PatternDirectory, true);
        InputBox.ContextMenu = CreateEditorMenu(InputBox, "Sample texts", RegexTemplateLibrary.SampleDirectory, false);
    }

    private RegexOptions Options
    {
        get
        {
            var options = RegexOptions.None;
            if (IgnoreCaseBox.IsChecked == true) options |= RegexOptions.IgnoreCase;
            if (MultilineBox.IsChecked == true) options |= RegexOptions.Multiline;
            if (SinglelineBox.IsChecked == true) options |= RegexOptions.Singleline;
            if (IgnorePatternWhitespaceBox.IsChecked == true) options |= RegexOptions.IgnorePatternWhitespace;

            return options;
        }
    }

    private void OnMatch(Object? sender, RoutedEventArgs e)
    {
        try
        {
            var input = InputBox.Text ?? "";
            var list = RegexService.Matches(input, PatternBox.Text ?? "", Options);
            var sb = new StringBuilder();
            for (var i = 0; i < list.Count; i++)
            {
                var item = list[i];
                sb.AppendLine($"#{i + 1}  L{LineOf(input, item.Index)}  [{item.Index},{item.Length}]  {item.Value}");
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

    private ContextMenu CreateEditorMenu(TextBox box, String title, String directory, Boolean isPattern)
    {
        var menu = new ContextMenu();

        void Rebuild()
        {
            var cut = new MenuItem { Header = LocalizationService.T("Cut") };
            cut.Click += (_, _) => box.Cut();
            var copy = new MenuItem { Header = LocalizationService.T("Copy") };
            copy.Click += (_, _) => box.Copy();
            var paste = new MenuItem { Header = LocalizationService.T("Paste") };
            paste.Click += (_, _) => box.Paste();
            var selectAll = new MenuItem { Header = LocalizationService.T("Select all") };
            selectAll.Click += (_, _) => box.SelectAll();

            var items = new List<Object> { cut, copy, paste, selectAll, new Separator() };

            var templates = new MenuItem { Header = LocalizationService.T(title) };
            FillTemplateItems(templates.Items, RegexTemplateLibrary.Load(directory), box, isPattern);
            if (templates.ItemCount > 0) items.Add(templates);

            menu.ItemsSource = items;
        }

        menu.Opening += (_, _) => Rebuild();
        Rebuild();

        return menu;
    }

    private void FillTemplateItems(ItemCollection items, IReadOnlyList<RegexTemplateNode> nodes, TextBox box, Boolean isPattern)
    {
        foreach (var node in nodes)
        {
            if (!node.IsFile)
            {
                var group = new MenuItem { Header = node.Name };
                FillTemplateItems(group.Items, node.Children, box, isPattern);
                items.Add(group);
                continue;
            }

            var item = new MenuItem { Header = node.Name };
            item.Click += (_, _) => InsertTemplate(box, node, isPattern);
            items.Add(item);
        }
    }

    private void InsertTemplate(TextBox box, RegexTemplateNode node, Boolean isPattern)
    {
        try
        {
            var content = RegexTemplateLibrary.Read(node);
            var result = RegexTemplateLibrary.Insert(box.Text, box.SelectionStart, box.SelectionEnd, content);
            box.Text = result.Text;
            box.CaretIndex = result.Caret;
            box.Focus();

            var note = LocalizationService.T(isPattern ? "Pattern templates" : "Sample texts");
            if (isPattern && IgnorePatternWhitespaceBox.IsChecked != true && RegexTemplateLibrary.NeedsIgnorePatternWhitespace(content))
            {
                IgnorePatternWhitespaceBox.IsChecked = true;
                note += " · " + LocalizationService.T("Ignore whitespace");
            }

            SetStatus($"已套用模板：{node.FullName}（{note}）", false);
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, true);
        }
    }

    private static Int32 LineOf(String text, Int32 index)
    {
        var line = 1;
        var end = Math.Min(index, text.Length);
        for (var i = 0; i < end; i++)
        {
            if (text[i] == '\n') line++;
        }

        return line;
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = NewLife.XCoder.Services.LocalizationService.Translate(text);
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
