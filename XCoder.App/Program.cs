using System.Text;
using System.Threading;
using Avalonia;
using NewLife;
using NewLife.Log;
using Stardust;

namespace NewLife.XCoder;

class Program
{
    /// <summary>单实例互斥体。进程退出时由系统回收，不需要手工释放</summary>
    private static Mutex? _mutex;

    public static void Main(String[] args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        // 单实例：已有实例在运行则直接退出，避免托盘里出现多个图标
        _mutex = new Mutex(true, "NewLife.XCoder.SingleInstance", out var createdNew);
        if (!createdNew) return;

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
