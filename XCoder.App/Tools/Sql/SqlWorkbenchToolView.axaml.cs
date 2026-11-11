using System;
using System.Data;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace NewLife.XCoder.Tools.Sql;

/// <summary>SQL 工作台工具</summary>
public partial class SqlWorkbenchToolView : UserControl
{
    private const Int32 MaxDisplayRows = 500;

    /// <summary>实例化</summary>
    public SqlWorkbenchToolView()
    {
        InitializeComponent();

        RunButton.Click += (_, _) => _ = RunAsync();
        ClearButton.Click += (_, _) =>
        {
            ResultBox.Text = "";
            SetStatus("等待操作", false);
        };
        SampleButton.Click += (_, _) =>
        {
            ConnBox.Text = "Data Source=xcoder.db";
            SqlBox.Text = "select 1 as id, 'hello' as name";
        };
        SqlBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.Control)
            {
                _ = RunAsync();
                e.Handled = true;
            }
        };
    }

    private async Task RunAsync()
    {
        var conn = ConnBox.Text ?? "";
        var sql = SqlBox.Text ?? "";
        if (String.IsNullOrWhiteSpace(conn) || String.IsNullOrWhiteSpace(sql))
        {
            SetStatus("请填写连接串与 SQL", true);
            return;
        }

        RunButton.IsEnabled = false;
        SetStatus("执行中…", false);
        try
        {
            var result = await Task.Run(() => SqlWorkbenchService.Execute(conn, sql));

            if (result.IsQuery)
            {
                ResultBox.Text = Format(result.Table);
                var more = result.RowsAffected > MaxDisplayRows ? $"（仅显示前 {MaxDisplayRows} 行）" : "";
                SetStatus($"查询完成：{result.RowsAffected} 行 · {result.ElapsedMilliseconds} ms {more}", false);
            }
            else
            {
                ResultBox.Text = "";
                SetStatus($"执行完成：影响 {result.RowsAffected} 行 · {result.ElapsedMilliseconds} ms", false);
            }
        }
        catch (Exception ex)
        {
            ResultBox.Text = "";
            SetStatus("执行失败：" + ex.Message, true);
        }
        finally
        {
            RunButton.IsEnabled = true;
        }
    }

    private static String Format(DataTable? table)
    {
        if (table == null || table.Columns.Count == 0) return "";

        var sb = new StringBuilder();
        for (var i = 0; i < table.Columns.Count; i++)
        {
            if (i > 0) sb.Append('\t');
            sb.Append(table.Columns[i].ColumnName);
        }
        sb.AppendLine();

        var count = Math.Min(table.Rows.Count, MaxDisplayRows);
        for (var r = 0; r < count; r++)
        {
            var row = table.Rows[r];
            for (var i = 0; i < table.Columns.Count; i++)
            {
                if (i > 0) sb.Append('\t');
                var value = row[i];
                sb.Append(value is DBNull ? "NULL" : value?.ToString());
            }
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    private void SetStatus(String text, Boolean error)
    {
        StatusText.Text = text;
        StatusText.Classes.Set("error", error);
        StatusText.Classes.Set("ok", !error);
    }
}
