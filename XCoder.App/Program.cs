using System.Text;
using Avalonia;
using NewLife;
using NewLife.Log;
using NewLife.XCoder.Services;
using Stardust;

namespace NewLife.XCoder;

class Program
{
    /// <summary>单实例服务。首实例监听管道，后启动的实例唤醒首实例后退出</summary>
    private static SingleInstanceService? _single;

    /// <summary>单实例服务（供外壳订阅激活请求）</summary>
    internal static SingleInstanceService? Single => _single;

    public static void Main(String[] args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        // 单实例：已有实例在运行则唤醒它并退出，避免托盘里出现多个图标
        _single = new SingleInstanceService();
        if (!_single.IsFirst)
        {
            _single.NotifyExisting();
            _single.Dispose();
            return;
        }

        _single.StartServer();

        MachineInfo.RegisterAsync();

        StartClient();

        var set = XConfig.Current;
        StringHelper.EnableSpeechTip = set.SpeechTip;

        if (set.IsNew)
        {
            try { "学无先后达者为师，欢迎使用新生命码神工具！".SpeechTip(); } catch { }
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(FontOptions.Create())
            .WithInterFont()
            .LogToTrace();

    static StarClient? _Client;
    private static void StartClient()
    {
        var set = XConfig.Current;
        var server = set.Server;
        if (server.IsNullOrEmpty()) return;

        XTrace.WriteLine("初始化服务端地址：{0}", server);

        var client = new StarClient(server)
        {
            Code = set.Code,
            Secret = set.Secret,
            Log = XTrace.Log,
        };

        client.OnLogined += (s, e) =>
        {
            if (client.Logined && !client.Code.IsNullOrEmpty())
            {
                set.Code = client.Code;
                set.Secret = client.Secret;
                set.Save();
            }
        };

        client.Open();

        NewLife.Model.Host.RegisterExit(() => client.Logout("ApplicationExit"));

        _Client = client;
    }
}
