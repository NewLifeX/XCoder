using System;
using System.ComponentModel;
using System.Threading.Tasks;
using NewLife.XCoder.Tools.Md5;
using NewLife.XCoder.Tools.Platform;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>MD5 反查测试</summary>
public class Md5LookupTests
{
    [Fact]
    [DisplayName("常用弱口令可在本地字典命中")]
    public void LookupLocal_Hit()
    {
        var hash = Md5Lookup.Hash("123456");

        Assert.Equal("123456", Md5Lookup.LookupLocal(hash));
        Assert.Equal("123456", Md5Lookup.LookupLocal(hash.ToUpperInvariant()));
    }

    [Theory]
    [DisplayName("非法或未收录摘要本地查不到")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("d41d8cd98f00b204e9800998ecf8427e")]
    public void LookupLocal_Miss(String? hash)
    {
        Assert.Null(Md5Lookup.LookupLocal(hash));
    }

    [Fact]
    [DisplayName("Hash 生成 32 位小写摘要")]
    public void Hash_Format()
    {
        var hash = Md5Lookup.Hash("abc");

        Assert.Equal(32, hash.Length);
        Assert.Equal(hash.ToLowerInvariant(), hash);
        Assert.Equal("900150983cd24fb0d6963f7d28e17f72", hash);
    }

    [Theory]
    [DisplayName("在线页面解析出明文")]
    [InlineData("""<em class="long-content string">hello</em>""", "hello")]
    [InlineData("""<em class="long-content string" title="x">123456</em>""", "123456")]
    [InlineData("""<p>not found</p>""", null)]
    [InlineData(null, null)]
    public void ParseOnline_Works(String? html, String? expected)
    {
        Assert.Equal(expected, Md5Lookup.ParseOnline(html));
    }

    [Theory]
    [DisplayName("新版页面（class=String 链接）也能解析出明文")]
    [InlineData("""<p>The MD5 hash <a class="Hash" href="/?md5=5f4d">5f4d</a> was successfully reversed into the string <a class="String" href="/?string=password">password</a></p>""", "password")]
    [InlineData("""<a class="String" href="/?string=a%26b">a&amp;b</a>""", "a&b")]
    public void ParseOnline_NewFormat(String html, String expected)
    {
        Assert.Equal(expected, Md5Lookup.ParseOnline(html));
    }

    [Fact]
    [DisplayName("真实在线反查能拿到明文（需联网）")]
    public async Task LookupAsync_Online()
    {
        // 本地常用表里有的摘要走本地
        var local = await Md5Lookup.LookupAsync("e10adc3949ba59abbe56e057f20f883e", 10);
        Assert.Equal("123456", local.Plain);
        Assert.Equal("local", local.Source);

        // hello world 不在本地表，必须走在线接口；离线时跳过断言
        var online = await Md5Lookup.LookupAsync("5eb63bbbe01eeed093cb22bb8f5acdc3", 10);
        if (online.Source == "none") return;

        Assert.Equal("hello world", online.Plain);
        Assert.Equal("online", online.Source);
    }

    [Fact]
    [DisplayName("空摘要查询返回未命中")]
    public async Task LookupAsync_Empty()
    {
        var result = await Md5Lookup.LookupAsync("");

        Assert.False(result.Found);
        Assert.Equal("none", result.Source);
    }
}

/// <summary>Linux 串口权限探测测试</summary>
public class SerialPermissionProbeTests
{
    private const String GroupFile = """
        root:x:0:
        adm:x:4:syslog,stone
        dialout:x:20:stone,bob
        uucp:x:10:alice
        """;

    [Theory]
    [DisplayName("组成员解析正确")]
    [InlineData("stone", "dialout", true)]
    [InlineData("bob", "dialout", true)]
    [InlineData("alice", "dialout", false)]
    [InlineData("stone", "uucp", false)]
    [InlineData("alice", "uucp", true)]
    [InlineData("nobody", "dialout", false)]
    public void IsInGroup_Works(String user, String group, Boolean expected)
    {
        Assert.Equal(expected, SerialPermissionProbe.IsInGroup(GroupFile, user, group));
    }

    [Theory]
    [DisplayName("空内容或空参数不报错")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsInGroup_Empty(String? content)
    {
        Assert.False(SerialPermissionProbe.IsInGroup(content, "stone", "dialout"));
        Assert.False(SerialPermissionProbe.IsInGroup(GroupFile, "", "dialout"));
        Assert.False(SerialPermissionProbe.IsInGroup(GroupFile, "stone", ""));
    }

    [Fact]
    [DisplayName("当前平台权限检查给出可读原因")]
    public void Check_ReturnsReason()
    {
        var result = SerialPermissionProbe.Check();

        Assert.NotNull(result);
        Assert.False(String.IsNullOrWhiteSpace(result.Reason));
    }
}
