using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace NewLife.XCoder.Services;

/// <summary>Windows DPAPI 加解密封装（CryptProtectData / CryptUnprotectData）</summary>
/// <remarks>
/// 用系统凭据管理器保护的密钥加密数据：<b>同一台机器、同一个用户</b>才能解密，
/// 比自建 AES 更符合系统惯例（密钥不经过本程序）。
/// 只做最小封装：没有 provider 描述、没有额外熵、禁止任何 UI 弹窗；
/// 非 Windows 或 API 调用失败时返回 null，由调用方回退到 AES。
/// </remarks>
public static class DpapiProtector
{
    private const UInt32 CRYPTPROTECT_UI_FORBIDDEN = 0x1;

    /// <summary>当前平台是否支持 DPAPI</summary>
    public static Boolean IsSupported => OperatingSystem.IsWindows();

    /// <summary>用当前用户凭据加密</summary>
    /// <param name="data">明文</param>
    /// <returns>密文；不支持或失败返回 null</returns>
    [SupportedOSPlatform("windows")]
    public static Byte[]? Protect(Byte[]? data)
    {
        if (!OperatingSystem.IsWindows() || data == null || data.Length == 0) return null;

        var input = default(DATA_BLOB);
        var output = default(DATA_BLOB);

        try
        {
            input.cbData = data.Length;
            input.pbData = Marshal.AllocHGlobal(data.Length);
            Marshal.Copy(data, 0, input.pbData, data.Length);

            if (!CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, out output)) return null;

            var result = new Byte[output.cbData];
            Marshal.Copy(output.pbData, result, 0, output.cbData);

            return result;
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            if (output.pbData != IntPtr.Zero) LocalFree(output.pbData);
            if (input.pbData != IntPtr.Zero) Marshal.FreeHGlobal(input.pbData);
        }
    }

    /// <summary>用当前用户凭据解密</summary>
    /// <param name="data">密文</param>
    /// <returns>明文；不支持、被篡改或换用户后返回 null</returns>
    [SupportedOSPlatform("windows")]
    public static Byte[]? Unprotect(Byte[]? data)
    {
        if (!OperatingSystem.IsWindows() || data == null || data.Length == 0) return null;

        var input = default(DATA_BLOB);
        var output = default(DATA_BLOB);

        try
        {
            input.cbData = data.Length;
            input.pbData = Marshal.AllocHGlobal(data.Length);
            Marshal.Copy(data, 0, input.pbData, data.Length);

            if (!CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, out output)) return null;

            var result = new Byte[output.cbData];
            Marshal.Copy(output.pbData, result, 0, output.cbData);

            return result;
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            if (output.pbData != IntPtr.Zero) LocalFree(output.pbData);
            if (input.pbData != IntPtr.Zero) Marshal.FreeHGlobal(input.pbData);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DATA_BLOB
    {
        public Int32 cbData;
        public IntPtr pbData;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern Boolean CryptProtectData(ref DATA_BLOB pDataIn, String? szDataDescr, IntPtr pOptionalEntropy, IntPtr pvReserved, IntPtr pPromptStruct, UInt32 dwFlags, out DATA_BLOB pDataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern Boolean CryptUnprotectData(ref DATA_BLOB pDataIn, IntPtr ppszDataDescr, IntPtr pOptionalEntropy, IntPtr pvReserved, IntPtr pPromptStruct, UInt32 dwFlags, out DATA_BLOB pDataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);
}
