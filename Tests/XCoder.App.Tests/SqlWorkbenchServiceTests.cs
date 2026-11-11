using System;
using System.ComponentModel;
using System.Data;
using System.IO;
using NewLife.XCoder.Tools.Sql;

namespace XCoder.App.Tests;

/// <summary>SQL 工作台测试（SQLite 临时库）</summary>
public class SqlWorkbenchServiceTests
{
    static SqlWorkbenchServiceTests() => System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

    [Fact]
    [DisplayName("建表、插入、查询可串联执行")]
    public void Execute_CreateInsertSelect()
    {
        var path = Path.Combine(Path.GetTempPath(), "xcoder-sql-" + Guid.NewGuid().ToString("N") + ".db");
        var conn = "Data Source=" + path;
        try
        {
            var create = SqlWorkbenchService.Execute(conn, "Create Table Members(ID Integer Primary Key AutoIncrement, Name Text)");
            Assert.False(create.IsQuery);

            var insert = SqlWorkbenchService.Execute(conn, "Insert Into Members(Name) Values('张三')");
            Assert.Equal(1, insert.RowsAffected);

            var select = SqlWorkbenchService.Execute(conn, "Select * From Members");
            Assert.True(select.IsQuery);
            Assert.Equal(1, select.Table!.Rows.Count);
            Assert.Equal("张三", select.Table.Rows[0]["Name"]?.ToString());
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    [DisplayName("纯文件路径自动补全为连接串")]
    public void Normalize_Path()
    {
        Assert.Equal("Data Source=a.db", SqlWorkbenchService.Normalize("a.db"));
        Assert.Equal("Data Source=a.db", SqlWorkbenchService.Normalize("Data Source=a.db"));
    }

    [Theory]
    [DisplayName("查询语句识别")]
    [InlineData("select 1", true)]
    [InlineData("  WITH t AS (Select 1) Select * From t", true)]
    [InlineData("pragma table_info(x)", true)]
    [InlineData("insert into t values(1)", false)]
    [InlineData("update t set a=1", false)]
    public void IsQuery_Works(String sql, Boolean expected)
        => Assert.Equal(expected, SqlWorkbenchService.IsQuery(sql));

    [Fact]
    [DisplayName("空连接串抛 ArgumentException")]
    public void Empty_Connection_Throws()
        => Assert.Throws<ArgumentException>(() => SqlWorkbenchService.Execute("  ", "select 1"));

    [Fact]
    [DisplayName("空 SQL 抛 ArgumentException")]
    public void Empty_Sql_Throws()
        => Assert.Throws<ArgumentException>(() => SqlWorkbenchService.Execute("Data Source=:memory:", "  "));
}
