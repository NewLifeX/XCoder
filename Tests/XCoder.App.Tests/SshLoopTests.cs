using System.ComponentModel;
using NewLife.XCoder.ViewModels;
using Xunit;

namespace XCoder.App.Tests;

/// <summary>SSH 工具真实主机回环测试（NET-4）</summary>
/// <remarks>
/// 需要本机可连的 SSH 服务；未就绪时自动跳过。准备方式（WSL 举例）：
/// <code>
/// apt-get install -y openssh-server
/// mkdir -p /run/sshd &amp;&amp; /usr/sbin/sshd -p 2222 -o PermitRootLogin=prohibit-password
/// ssh-keygen -t ed25519 -f /tmp/xcoder_ssh -N "" &amp;&amp; cat /tmp/xcoder_ssh.pub > /root/.ssh/authorized_keys
/// cp /tmp/xcoder_ssh "$TEMP/xcoder_ssh"          # Windows 侧副本，供测试读取私钥
/// </code>
/// 可用环境变量覆盖：XCODER_SSH_TARGET（默认 127.0.0.1:2222）、XCODER_SSH_USER（默认 root）、XCODER_SSH_KEY（默认 %TEMP%/xcoder_ssh）。
/// </remarks>
public class SshLoopTests
{
    private static String Target => Environment.GetEnvironmentVariable("XCODER_SSH_TARGET") ?? "127.0.0.1:2222";

    private static String UserName => Environment.GetEnvironmentVariable("XCODER_SSH_USER") ?? "root";

    private static String KeyPath => Environment.GetEnvironmentVariable("XCODER_SSH_KEY")
        ?? Path.Combine(Path.GetTempPath(), "xcoder_ssh");

    private static Boolean Ready() => File.Exists(KeyPath) && Reachable(Target);

    private static Boolean Reachable(String target)
    {
        var parts = target.Split(':');
        if (parts.Length != 2 || !Int32.TryParse(parts[1], out var port)) return false;

        try
        {
            using var client = new System.Net.Sockets.TcpClient();
            return client.ConnectAsync(parts[0], port).Wait(1000) && client.Connected;
        }
        catch
        {
            return false;
        }
    }

    private static SshViewModel CreateViewModel() => new()
    {
        RemoteAddress = Target,
        UserName = UserName,
        PrivateKeyPath = KeyPath,
    };

    [Fact]
    [DisplayName("私钥登录真实主机成功并执行命令拿到输出")]
    public void ConnectWithKey_RunsCommand()
    {
        if (!Ready()) return;

        var vm = CreateViewModel();
        vm.ToggleConnectCommand.Execute(null);

        Assert.True(vm.IsConnected, vm.ReceiveLog);
        Assert.Contains("已连接到", vm.ReceiveLog);

        try
        {
            vm.SendText = "echo xcoder-ssh-ok";
            vm.SendCommand.Execute(null);

            Assert.Contains("xcoder-ssh-ok", vm.ReceiveLog);
            Assert.Contains("> echo xcoder-ssh-ok", vm.ReceiveLog);
        }
        finally
        {
            vm.ToggleConnectCommand.Execute(null);
        }
    }

    [Fact]
    [DisplayName("远端命令失败时把 stderr 记进日志")]
    public void RunCommand_StderrIsLogged()
    {
        if (!Ready()) return;

        var vm = CreateViewModel();
        vm.ToggleConnectCommand.Execute(null);
        if (!vm.IsConnected) return;

        try
        {
            vm.SendText = "ls /no-such-dir-xcoder";
            vm.SendCommand.Execute(null);

            Assert.Contains("错误:", vm.ReceiveLog);
        }
        finally
        {
            vm.ToggleConnectCommand.Execute(null);
        }
    }

    [Fact]
    [DisplayName("断开后发送命令提示未连接")]
    public void SendAfterDisconnect_ReportsTip()
    {
        if (!Ready()) return;

        var vm = CreateViewModel();
        vm.ToggleConnectCommand.Execute(null);
        Assert.True(vm.IsConnected, vm.ReceiveLog);

        vm.ToggleConnectCommand.Execute(null);
        Assert.False(vm.IsConnected);
        Assert.Contains("已断开连接", vm.ReceiveLog);

        var before = vm.ReceiveLog.Length;
        vm.SendText = "echo hi";
        vm.SendCommand.Execute(null);

        Assert.Contains("未连接到服务器", vm.ReceiveLog[before..]);
    }

    [Fact]
    [DisplayName("私钥文件不存在时给出明确原因而不是崩溃")]
    public void Connect_MissingKeyFile_ReportsReason()
    {
        var vm = new SshViewModel
        {
            RemoteAddress = Target,
            UserName = UserName,
            PrivateKeyPath = Path.Combine(Path.GetTempPath(), "no-such-key-" + Guid.NewGuid().ToString("N")),
        };

        vm.ToggleConnectCommand.Execute(null);

        Assert.False(vm.IsConnected);
        Assert.Contains("私钥文件不存在", vm.ReceiveLog);
    }

    [Fact]
    [DisplayName("地址为空或非法时给出提示")]
    public void Connect_InvalidAddress_ReportsTip()
    {
        var vm = new SshViewModel { RemoteAddress = "" };
        vm.ToggleConnectCommand.Execute(null);
        Assert.Contains("请输入地址", vm.ReceiveLog);

        var vm2 = new SshViewModel { RemoteAddress = "::not-a-host::", Port = 65536 };
        vm2.ToggleConnectCommand.Execute(null);
        Assert.Contains("地址无效", vm2.ReceiveLog);
    }
}
