using System;
using System.ComponentModel;
using NewLife.XCoder.Services;
using NewLife.XCoder.Tools.Map;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>地图接口 Key 的保存与打码</summary>
public class MapKeyStoreTests : IDisposable
{
    private const String Provider = "AMap";

    public MapKeyStoreTests() => Cleanup();

    public void Dispose() => Cleanup();

    private static void Cleanup() => CredentialStore.Instance.Remove(MapKeyStore.Prefix + Provider);

    [Fact]
    [DisplayName("没有用户配置时回落到内置默认 Key")]
    public void Get_FallsBackToBuiltIn()
    {
        var key = MapKeyStore.Get(Provider);

        Assert.Equal(MapKeyStore.DefaultKeys[Provider], key);
        Assert.True(MapKeyStore.IsBuiltIn(Provider));
    }

    [Fact]
    [DisplayName("用户配置优先于内置默认")]
    public void Get_UserKeyWins()
    {
        MapKeyStore.Set(Provider, "my-own-key-1234");

        Assert.Equal("my-own-key-1234", MapKeyStore.Get(Provider));
        Assert.False(MapKeyStore.IsBuiltIn(Provider));
    }

    [Fact]
    [DisplayName("清除后回到内置默认")]
    public void Set_Empty_RestoresDefault()
    {
        MapKeyStore.Set(Provider, "temp-key-5678");
        Assert.Equal("temp-key-5678", MapKeyStore.Get(Provider));

        MapKeyStore.Set(Provider, null);

        Assert.Equal(MapKeyStore.DefaultKeys[Provider], MapKeyStore.Get(Provider));
        Assert.True(MapKeyStore.IsBuiltIn(Provider));
    }

    [Fact]
    [DisplayName("未知服务商没有默认 Key")]
    public void Get_UnknownProvider_ReturnsNull()
    {
        Assert.Null(MapKeyStore.Get("NoSuchMap"));
        Assert.Null(MapKeyStore.Get(""));
        Assert.Null(MapKeyStore.Get(null));
        Assert.False(MapKeyStore.IsBuiltIn("NoSuchMap"));
    }

    [Fact]
    [DisplayName("设置时去空白，空服务商忽略")]
    public void Set_TrimsAndIgnores()
    {
        MapKeyStore.Set(Provider, "  spaced-key  ");
        Assert.Equal("spaced-key", MapKeyStore.Get(Provider));

        MapKeyStore.Set(null, "x");
        MapKeyStore.Set("   ", "x");
    }

    [Fact]
    [DisplayName("Key 打码保留首尾四位")]
    public void Mask_Works()
    {
        Assert.Equal("", MapKeyStore.Mask(null));
        Assert.Equal("", MapKeyStore.Mask(""));
        Assert.Equal("****", MapKeyStore.Mask("1234"));
        Assert.Equal("abcd****wxyz", MapKeyStore.Mask("abcdefghwxyz"));
    }

    [Fact]
    [DisplayName("保存的 Key 本机加密，不落明文")]
    public void Store_Encrypts()
    {
        const String key = "plain-secret-key-9ABC";
        MapKeyStore.Set(Provider, key);

        // 凭据文件里不应出现明文
        var file = System.IO.Path.Combine(AppPaths.ConfigDirectory, "credentials.dat");
        if (System.IO.File.Exists(file))
        {
            var content = System.IO.File.ReadAllText(file);
            Assert.DoesNotContain(key, content);
        }

        Assert.Equal(key, MapKeyStore.Get(Provider));
    }
}
