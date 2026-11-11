using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using NewLife;

namespace NewLife.XCoder.Tools.Platform;

/// <summary>网卡地址配置计划</summary>
/// <param name="Adapter">网卡名</param>
/// <param name="Commands">需要执行的命令（按顺序）</param>
/// <param name="RequiresRoot">是否需要管理员/root 权限</param>
/// <param name="Notes">提示信息，例如 Linux 需 sudo</param>
public sealed record NetConfigPlan(String Adapter, IReadOnlyList<String> Commands, Boolean RequiresRoot, String Notes);

/// <summary>网卡地址配置：生成跨平台命令、按平台执行、失败给出可复制命令</summary>
/// <remarks>
/// 改网络有断网风险：先生成计划给用户确认，Windows 直接执行 netsh；
/// Linux/macOS 需要 sudo，本进程通常无免密权限，因此以「可复制命令」为主，执行失败不抛给界面。
/// </remarks>
public static class NetworkConfigService
{
    /// <summary>生成静态地址配置计划</summary>
    /// <param name="adapter">网卡名</param>
    /// <param name="ip">IPv4 地址</param>
    /// <param name="mask">子网掩码</param>
    /// <param name="gateway">网关，可为空</param>
    /// <returns>配置计划</returns>
    public static NetConfigPlan BuildStatic(String adapter, String ip, String mask, String? gateway)
    {
        var command = IpCommandBuilder.BuildSetStatic(PlatformCapabilities.IsWindows, PlatformCapabilities.IsMacOS, adapter, ip, mask, gateway);
        var commands = new List<String> { command };

        if (PlatformCapabilities.IsWindows) return new NetConfigPlan(adapter, commands, true, "需要以管理员身份运行；修改后可能短暂断网。");

        var root = LinuxSudoPrefix();
        if (root.Length > 0) commands[0] = root + commands[0];

        return new NetConfigPlan(adapter, commands, true, root.Length > 0 ? "需要 sudo 权限，可直接复制命令到终端执行。" : "需要 root 权限，可直接复制命令到终端执行。");
    }

    /// <summary>生成 DHCP 配置计划</summary>
    /// <param name="adapter">网卡名</param>
    /// <returns>配置计划</returns>
    public static NetConfigPlan BuildDhcp(String adapter)
    {
        var command = IpCommandBuilder.BuildSetDhcp(PlatformCapabilities.IsWindows, PlatformCapabilities.IsMacOS, adapter);
        var commands = new List<String> { command };

        if (!PlatformCapabilities.IsWindows)
        {
            var root = LinuxSudoPrefix();
            if (root.Length > 0) commands[0] = root + commands[0];
        }

        return new NetConfigPlan(adapter, commands, true, "恢复为自动获取地址；修改后可能短暂断网。");
    }

    /// <summary>把计划格式化为可直接复制的文本</summary>
    /// <param name="plan">配置计划</param>
    /// <returns>多行文本</returns>
    public static String Format(NetConfigPlan plan)
    {
        if (plan == null) throw new ArgumentNullException(nameof(plan));

        var sb = new StringBuilder();
        sb.AppendLine($"网卡：{plan.Adapter}");
        sb.AppendLine($"权限：{(plan.RequiresRoot ? "需要管理员/root" : "普通用户")}");
        if (!plan.Notes.IsNullOrEmpty()) sb.AppendLine($"说明：{plan.Notes}");
        sb.AppendLine("命令：");
        foreach (var command in plan.Commands)
        {
            sb.AppendLine("  " + command);
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>执行配置计划。仅 Windows 直接执行，其它平台返回提示文本由用户自行执行</summary>
    /// <param name="plan">配置计划</param>
    /// <returns>执行结果文本</returns>
    public static Task<String> ApplyAsync(NetConfigPlan plan)
    {
        if (plan == null) throw new ArgumentNullException(nameof(plan));

        if (!PlatformCapabilities.IsWindows) return Task.FromResult("当前平台需要管理员权限，请复制上方命令到终端执行。");

        return Task.Run(() =>
        {
            var sb = new StringBuilder();
            foreach (var command in plan.Commands)
            {
                var index = command.IndexOf(' ');
                var fileName = index > 0 ? command[..index] : command;
                var arguments = index > 0 ? command[(index + 1)..] : "";

                var code = fileName.Run(arguments, 15000, line => sb.AppendLine(line));
                sb.AppendLine($"退出码：{code}");
            }

            return sb.ToString().TrimEnd();
        });
    }

    private static String LinuxSudoPrefix()
    {
        if (PlatformCapabilities.IsWindows) return "";

        // Linux 用 sudo，macOS 的 networksetup 需要管理员但通常直接以 root 执行
        return PlatformCapabilities.IsLinux ? "sudo " : "";
    }
}
