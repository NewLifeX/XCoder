using System;
using System.Collections.Generic;
using NewLife;
using NewLife.XCoder.Services;

namespace NewLife.XCoder.Tools.Map;

/// <summary>地图服务商接口 Key 的读取与保存</summary>
/// <remarks>
/// 优先级：用户在界面配置的 Key（AES 加密保存在本机）高于内置默认 Key。
/// 内置默认 Key 只用于开箱即用，公开仓库里不应把生产 Key 写进源码；
/// 保留默认值是为了不破坏既有可用性，用户可在界面替换为自己的 Key。
/// </remarks>
public static class MapKeyStore
{
    /// <summary>凭据键前缀</summary>
    public const String Prefix = "map.";

    /// <summary>内置默认 Key（开箱即用）</summary>
    public static IReadOnlyDictionary<String, String> DefaultKeys { get; } = new Dictionary<String, String>(StringComparer.Ordinal)
    {
        ["BaiduMap"] = "C73357a276668f8b0563d3f936475007",
        ["AMap"] = "038a84bf20e8306fdd2203110739110c",
        ["WeMap"] = "YGEBZ-BDCCX-AJG4X-ZUH6W-MESMV-P2BFF",
    };

    /// <summary>取指定服务商的 Key：优先用户配置，其次内置默认</summary>
    /// <param name="provider">服务商类型名，如 BaiduMap / AMap / WeMap</param>
    /// <returns>Key；两者都没有返回 null</returns>
    public static String? Get(String? provider)
    {
        if (provider.IsNullOrWhiteSpace()) return null;

        var name = provider!.Trim();

        var custom = CredentialStore.Instance.Get(Prefix + name);
        if (!custom.IsNullOrEmpty()) return custom;

        return DefaultKeys.TryGetValue(name, out var value) ? value : null;
    }

    /// <summary>判断该服务商是否使用内置默认 Key</summary>
    /// <param name="provider">服务商类型名</param>
    /// <returns>没有用户配置且存在内置默认时返回 true</returns>
    public static Boolean IsBuiltIn(String? provider)
    {
        if (provider.IsNullOrWhiteSpace()) return false;

        var name = provider!.Trim();
        if (!CredentialStore.Instance.Get(Prefix + name).IsNullOrEmpty()) return false;

        return DefaultKeys.ContainsKey(name);
    }

    /// <summary>保存用户配置的 Key；传空表示清除，回到内置默认</summary>
    /// <param name="provider">服务商类型名</param>
    /// <param name="key">Key，空则删除</param>
    public static void Set(String? provider, String? key)
    {
        if (provider.IsNullOrWhiteSpace()) return;

        var name = Prefix + provider!.Trim();
        if (key.IsNullOrWhiteSpace())
            CredentialStore.Instance.Remove(name);
        else
            CredentialStore.Instance.Set(name, key!.Trim());
    }

    /// <summary>把 Key 打码显示，避免日志与界面泄漏</summary>
    /// <param name="key">原始 Key</param>
    /// <returns>形如 "C733****5007"</returns>
    public static String Mask(String? key)
    {
        if (key.IsNullOrEmpty()) return "";

        var text = key!;
        if (text.Length <= 8) return new String('*', text.Length);

        return text[..4] + new String('*', 4) + text[^4..];
    }
}
