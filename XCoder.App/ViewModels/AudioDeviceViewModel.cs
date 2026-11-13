using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NewLife;
using NewLife.Audio;
using NewLife.Audio.Devices;
using NewLife.Audio.DSP;

namespace NewLife.XCoder.ViewModels;

/// <summary>声卡选择器 ViewModel</summary>
public partial class AudioDeviceViewModel : ObservableObject
{
    #region 属性
    /// <summary>设备列表</summary>
    public ObservableCollection<String> DeviceList { get; } = [];

    /// <summary>选中的设备</summary>
    [ObservableProperty]
    private Int32 _selectedDeviceIndex;

    /// <summary>设备详细信息</summary>
    [ObservableProperty]
    private String _deviceDetail = "";

    /// <summary>音量</summary>
    [ObservableProperty]
    private Double _volumeValue = 50;

    /// <summary>日志输出</summary>
    [ObservableProperty]
    private String _log = "";

    private readonly List<AudioDeviceInfo> _devices = [];
    private IAudioDriver? _driver;
    private Boolean _updatingVolume;
    #endregion

    #region 构造
    /// <summary>实例化声卡选择器 ViewModel</summary>
    public AudioDeviceViewModel()
    {
        try
        {
            RefreshDevices();
        }
        catch (Exception ex)
        {
            AppendLog($"初始化音频设备失败: {ex.Message}");
        }
    }
    #endregion

    #region 方法
    /// <summary>刷新设备列表</summary>
    [RelayCommand]
    private void RefreshDevices()
    {
        DeviceList.Clear();
        _devices.Clear();

        try
        {
            var driver = GetDriver();
            foreach (var dev in driver.EnumerateDevices())
            {
                _devices.Add(dev);
                DeviceList.Add($"{dev.Name}（{(dev.IsInput ? "录音" : "播放")}）");
            }

            if (DeviceList.Count > 0) SelectedDeviceIndex = 0;

            if (_devices.Count == 0)
                AppendLog(WasapiDriver.IsPlatformSupported
                    ? "未找到音频设备"
                    : "当前平台暂不支持音频设备枚举");
            else
                AppendLog($"刷新完成，找到 {_devices.Count} 个音频端点");
        }
        catch (Exception ex)
        {
            AppendLog($"刷新设备失败: {ex.Message}");
        }
    }

    partial void OnSelectedDeviceIndexChanged(Int32 value)
    {
        if (value < 0 || value >= _devices.Count) return;

        var dev = _devices[value];
        var sb = new StringBuilder();
        sb.AppendLine($"设备: {dev.Name}");
        sb.AppendLine($"接口: {dev.DeviceFriendlyName}");
        sb.AppendLine($"方向: {(dev.IsInput ? "录音" : "播放")}");
        sb.AppendLine($"默认设备: {(dev.IsDefault ? "是" : "否")}");
        var fmt = dev.MixFormat;
        if (fmt != null)
        {
            sb.AppendLine($"声道数: {fmt.Channels}");
            sb.AppendLine($"采样率: {fmt.SampleRate} Hz");
            sb.AppendLine($"位深: {fmt.BitsPerSample} 位{(fmt.IsFloat ? "（浮点）" : "")}");
        }
        sb.AppendLine($"设备 ID: {dev.Id}");

        DeviceDetail = sb.ToString();

        // 同步端点音量（仅 Windows WASAPI 支持）
        if (!AudioEndpointVolume.IsSupported) return;

        _updatingVolume = true;
        try
        {
            using var volume = AudioEndpointVolume.Open(dev.Id);
            VolumeValue = volume.Volume * 100;
        }
        catch (Exception ex)
        {
            AppendLog($"读取端点音量失败: {ex.Message}");
        }
        finally
        {
            _updatingVolume = false;
        }
    }

    partial void OnVolumeValueChanged(Double value)
    {
        if (_updatingVolume || !AudioEndpointVolume.IsSupported) return;
        if (SelectedDeviceIndex < 0 || SelectedDeviceIndex >= _devices.Count) return;

        var dev = _devices[SelectedDeviceIndex];
        try
        {
            using var volume = AudioEndpointVolume.Open(dev.Id);
            volume.Volume = (Single)(value / 100);
            volume.Mute = false;
        }
        catch (Exception ex)
        {
            AppendLog($"设置端点音量失败: {ex.Message}");
        }
    }

    /// <summary>测试播放</summary>
    [RelayCommand]
    private void TestPlayback()
    {
        if (SelectedDeviceIndex < 0 || SelectedDeviceIndex >= _devices.Count) return;

        var dev = _devices[SelectedDeviceIndex];
        if (dev.IsInput)
        {
            AppendLog("录音端点不能用于播放");
            return;
        }

        if (AudioEndpointVolume.IsSupported)
        {
            try
            {
                using var volume = AudioEndpointVolume.Open(dev.Id);
                volume.Volume = (Single)(VolumeValue / 100);
                volume.Mute = false;
            }
            catch (Exception ex)
            {
                AppendLog($"设置端点音量失败: {ex.Message}");
            }
        }

        var pcm = BuildTone();
        AppendLog($"开始播放测试音: {dev.Name}");

        // 播放阻塞到播完，放到后台线程避免卡界面
        Task.Run(() =>
        {
            try
            {
                using var player = new AudioPlayer(GetDriver(), dev.Id);
                player.Play(pcm);
                AppendLog("测试播放完成");
            }
            catch (Exception ex)
            {
                AppendLog($"测试播放失败: {ex.Message}");
            }
        });
    }

    /// <summary>生成 1 秒 440Hz 立体声 16 位 PCM 测试音</summary>
    private static AudioPcm BuildTone()
    {
        var format = new AudioFormat { SampleRate = 48000, Channels = 2, BitsPerSample = 16 };
        var frames = format.SampleRate;
        var data = new Byte[frames * format.Channels * 2];
        for (var i = 0; i < frames; i++)
        {
            var v = (Int16)(6000 * Math.Sin(2 * Math.PI * 440 * i / format.SampleRate));
            for (var c = 0; c < format.Channels; c++)
            {
                data[(i * format.Channels + c) * 2] = (Byte)(v & 0xFF);
                data[(i * format.Channels + c) * 2 + 1] = (Byte)((v >> 8) & 0xFF);
            }
        }

        return new AudioPcm { Format = format, Data = data };
    }

    /// <summary>获取驱动：Windows 用 WASAPI（端点 ID 与端点音量），其它平台交给驱动工厂</summary>
    private IAudioDriver GetDriver() => _driver ??= WasapiDriver.IsPlatformSupported ? new WasapiDriver() : AudioDriverFactory.Create();

    private void AppendLog(String msg)

    {

        msg = NewLife.XCoder.Services.LocalizationService.Translate(msg);
        Log += $"{msg}\r\n";
    }
    #endregion
}