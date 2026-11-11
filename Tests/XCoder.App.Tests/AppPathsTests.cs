using System;
using System.ComponentModel;
using System.IO;
using NewLife.XCoder.Services;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>配置与日志路径测试</summary>
public class AppPathsTests
{
    [Fact]
    [DisplayName("根目录按平台落在用户目录下")]
    public void ResolveRoot_UnderUserProfile()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var root = AppPaths.ResolveRoot();

        Assert.False(String.IsNullOrWhiteSpace(root));
        Assert.True(Path.IsPathRooted(root));
        Assert.Contains(AppPaths.AppName, root);

        if (!String.IsNullOrWhiteSpace(home))
        {
            if (AppPaths.IsLinux)
                Assert.StartsWith(Path.Combine(home, ".config"), root);
            else
                Assert.StartsWith(home, root);
        }
    }

    [Fact]
    [DisplayName("配置、日志、缓存目录互不重叠")]
    public void Directories_AreSeparated()
    {
        Assert.NotEqual(AppPaths.ConfigDirectory, AppPaths.LogDirectory);
        Assert.NotEqual(AppPaths.ConfigDirectory, AppPaths.CacheDirectory);
        Assert.NotEqual(AppPaths.LogDirectory, AppPaths.CacheDirectory);

        Assert.StartsWith(AppPaths.Root, AppPaths.ConfigDirectory);
        Assert.StartsWith(AppPaths.Root, AppPaths.LogDirectory);
        Assert.StartsWith(AppPaths.Root, AppPaths.CacheDirectory);
        Assert.EndsWith(".config", AppPaths.ConfigFile);
    }

    [Fact]
    [DisplayName("EnsureCreated 创建全部目录")]
    public void EnsureCreated_CreatesDirectories()
    {
        AppPaths.EnsureCreated();

        Assert.True(Directory.Exists(AppPaths.ConfigDirectory));
        Assert.True(Directory.Exists(AppPaths.LogDirectory));
        Assert.True(Directory.Exists(AppPaths.CacheDirectory));
    }

    [Theory]
    [DisplayName("敏感信息脱敏保留首尾字符")]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("abcd", "****")]
    [InlineData("abcdef", "ab****")]
    [InlineData("password123", "pa****23")]
    public void MaskSecret_Works(String? input, String expected)
    {
        Assert.Equal(expected, AppPaths.MaskSecret(input));
    }
}
