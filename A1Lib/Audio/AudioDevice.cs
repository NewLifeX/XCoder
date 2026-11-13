using NewLife.Audio.Devices;
using NewLife.Collections;
using System;

namespace ALib.Audio
{
    public class AudioDevice
    {
        /// <summary>设备名称 ContainerId</summary>
        public string Name { get; set; }

        /// <summary>ContainerID</summary>
        public string ContainerId { get; set; }

        /// <summary>播放设备</summary>
        public AudioDeviceInfo PlaybackDevice;

        /// <summary>录音设备</summary>
        public AudioDeviceInfo RecordingDevice;


        #region

        /// <summary>创建录音器,wav</summary>
        /// <returns></returns>
        public AudioRecord CreateWavRecord()
        {
            if (RecordingDevice == null) return null;
            if (RecordingDevice.MixFormat != null && RecordingDevice.MixFormat.Channels < 1) return null;

            return new AudioRecord(this);
        }

        #endregion

        public override string ToString()
        {
            var sb = Pool.StringBuilder.Get();

            sb.AppendLine($"设备：{Name}");
            sb.AppendLine($"ContainerID：{ContainerId}");

            sb.Append("播放:");
            var play = PlaybackDevice?.MixFormat;
            if (play != null)
            {
                sb.Append($"  声道：{play.Channels}");
                sb.Append($"  采样率：{play.SampleRate}");
            }
            else
            {
                sb.Append(PlaybackDevice != null ? "有" : "无");
            }
            sb.AppendLine();

            sb.Append("录音:");
            var record = RecordingDevice?.MixFormat;
            if (record != null)
            {
                sb.Append($"  声道：{record.Channels}");
                sb.Append($"  采样率：{record.SampleRate}");
            }
            else
            {
                sb.Append(RecordingDevice != null ? "有" : "无");
            }
            sb.AppendLine();

            return sb.Return(true);
        }

        /// <summary>获取声卡名称</summary>
        /// <returns></returns>
        public string GetCardName()
        {
            if (PlaybackDevice != null) return PlaybackDevice.DeviceFriendlyName;
            if (RecordingDevice != null) return RecordingDevice.DeviceFriendlyName;
            return null;
        }
    }
}
