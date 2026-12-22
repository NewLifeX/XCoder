using System;
using ALib.CAN;

namespace ALib.CAN.UdsUpgrade
{
    /// <summary>升级目标设备的 CAN 寻址与 APP 分区布局（配置项，保存在 Config/UpgradeConfig.config）</summary>
    public class UpgradeTarget
    {
        /// <summary>设备名称</summary>
        public String Name { get; set; }

        /// <summary>连接提示（界面显示，可空）</summary>
        public String Hint { get; set; }

        /// <summary>CAN 波特率（bps），如 250000、500000</summary>
        public Int32 Bitrate { get; set; } = 250000;

        /// <summary>诊断地址（NormalFixed 29 位寻址）</summary>
        public Byte DiagAddr { get; set; }

        /// <summary>物理请求 CAN ID（工装 → 设备）</summary>
        public UInt32 RequestId { get; set; }

        /// <summary>物理响应 CAN ID（设备 → 工装）</summary>
        public UInt32 ResponseId { get; set; }

        /// <summary>APP 分区起始地址</summary>
        public UInt32 AppAddr { get; set; }

        /// <summary>APP 分区最大字节数</summary>
        public UInt32 AppMax { get; set; }

        /// <summary>擦除单元字节数（如 Flash 页 0x400、扇区 0x20000）</summary>
        public Int32 EraseUnit { get; set; }

        /// <summary>
        /// ISO-TP 连续帧最小发送间隔（毫秒）。对方流控 STmin 小于该值时以该值为准，
        /// 接收端重组慢导致丢帧时调大；0 表示完全遵循对方流控。
        /// </summary>
        public Int32 MinSendIntervalMs { get; set; } = 5;

        /// <summary>映射为 CAN 端口波特率枚举；不支持的取值回退 250K</summary>
        public ICanPort.Baudrate_e ToBaudrate()
        {
            switch (Bitrate)
            {
                case 1000000: return ICanPort.Baudrate_e.B1000K;
                case 500000: return ICanPort.Baudrate_e.B500K;
                case 250000: return ICanPort.Baudrate_e.B250K;
                case 200000: return ICanPort.Baudrate_e.B200K;
                case 125000: return ICanPort.Baudrate_e.B125K;
                case 100000: return ICanPort.Baudrate_e.B100K;
                default: return ICanPort.Baudrate_e.B250K;
            }
        }

        /// <summary>擦除长度：按擦除单元向上取整，且不超过分区上限</summary>
        public UInt32 EraseSize(Int32 downloadSize)
        {
            if (downloadSize <= 0) throw new ArgumentException("镜像长度必须大于零");
            if (EraseUnit <= 0) throw new InvalidOperationException("擦除单元未配置");

            var unit = (UInt32)EraseUnit;
            return Math.Min(AppMax, ((UInt32)downloadSize + unit - 1) / unit * unit);
        }
    }
}
