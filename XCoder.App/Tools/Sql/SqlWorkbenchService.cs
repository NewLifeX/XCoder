using System;
using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics;
using XCode.DataAccessLayer;

namespace NewLife.XCoder.Tools.Sql;

/// <summary>SQL 执行结果</summary>
/// <param name="IsQuery">是否查询</param>
/// <param name="RowsAffected">影响行数</param>
/// <param name="Table">查询结果</param>
/// <param name="ElapsedMilliseconds">耗时（毫秒）</param>
public sealed record SqlExecResult(Boolean IsQuery, Int32 RowsAffected, DataTable? Table, Int64 ElapsedMilliseconds);

/// <summary>SQL 工作台服务：基于 XCode DAL 执行查询与更新</summary>
public static class SqlWorkbenchService
{
    private static readonly ConcurrentDictionary<String, Byte> _registered = new();

    /// <summary>判断是否查询语句</summary>
    /// <param name="sql">SQL 文本</param>
    public static Boolean IsQuery(String sql)
    {
        var text = (sql ?? "").TrimStart();
        foreach (var prefix in new[] { "select", "with", "pragma", "explain", "show", "desc" })
        {
            if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
        }

        return false;
    }

    /// <summary>执行 SQL</summary>
    /// <param name="connectionString">连接串</param>
    /// <param name="sql">SQL 文本</param>
    public static SqlExecResult Execute(String connectionString, String sql)
    {
        if (String.IsNullOrWhiteSpace(connectionString)) throw new ArgumentException("请填写连接串", nameof(connectionString));
        if (String.IsNullOrWhiteSpace(sql)) throw new ArgumentException("请填写 SQL", nameof(sql));

        var dal = DAL.Create(Register(connectionString));
        var watch = Stopwatch.StartNew();

        if (IsQuery(sql))
        {
            var data = dal.Select(sql, CommandType.Text, Array.Empty<IDataParameter>());
            watch.Stop();

            var table = data != null && data.Tables.Count > 0 ? data.Tables[0] : null;
            return new SqlExecResult(true, table?.Rows.Count ?? 0, table, watch.ElapsedMilliseconds);
        }

        var affected = dal.Execute(sql, CommandType.Text, Array.Empty<IDataParameter>());
        watch.Stop();

        return new SqlExecResult(false, affected, null, watch.ElapsedMilliseconds);
    }

    /// <summary>把纯文件路径补全为 SQLite 连接串</summary>
    /// <param name="connectionString">连接串或文件路径</param>
    public static String Normalize(String connectionString)
    {
        var text = (connectionString ?? "").Trim();
        if (text.Length == 0) return text;
        if (text.Contains('=')) return text;

        return "Data Source=" + text;
    }

    /// <summary>根据连接串推断数据库类型</summary>
    /// <param name="connectionString">连接串</param>
    public static String? DetectDbType(String connectionString)
    {
        var text = connectionString ?? "";
        if (text.Contains("sqlite", StringComparison.OrdinalIgnoreCase)) return "SQLite";
        if (text.EndsWith(".db", StringComparison.OrdinalIgnoreCase) || text.Contains(".db;", StringComparison.OrdinalIgnoreCase)
            || text.Contains(".sqlite", StringComparison.OrdinalIgnoreCase)) return "SQLite";
        if (text.Contains("mysql", StringComparison.OrdinalIgnoreCase) || text.Contains("3306")) return "MySql";
        if (text.Contains("sqlserver", StringComparison.OrdinalIgnoreCase) || text.Contains("sql server", StringComparison.OrdinalIgnoreCase) || text.Contains("1433")) return "SqlServer";
        if (text.Contains("postgres", StringComparison.OrdinalIgnoreCase) || text.Contains("5432")) return "PostgreSQL";

        return null;
    }

    private static String Register(String connectionString)
    {
        var connStr = Normalize(connectionString);
        var name = "xcoder_" + (UInt32)connStr.GetHashCode();
        if (_registered.TryAdd(name, 0))
        {
            try
            {
                DAL.AddConnStr(name, connStr, null, DetectDbType(connStr));
            }
            catch
            {
                _registered.TryRemove(name, out _);
                throw;
            }
        }

        return name;
    }
}
