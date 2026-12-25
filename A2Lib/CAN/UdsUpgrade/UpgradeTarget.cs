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

        /// <summary>CAN 波特率</summary>
        public ICanPort.Baudrate_e Bitrate { get; set; } = ICanPort.Baudrate_e.B250K;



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

        /// <summary>波特率枚举对应的 bps 数值（界面显示与日志用）；未知取值回退 250K</summary>
        public Int32 ToBps()
        {
            switch (Bitrate)
            {
                case ICanPort.Baudrate_e.B1000K: return 1000000;
                case ICanPort.Baudrate_e.B500K: return 500000;
                case ICanPort.Baudrate_e.B250K: return 250000;
                case ICanPort.Baudrate_e.B200K: return 200000;
                case ICanPort.Baudrate_e.B125K: return 125000;
                case ICanPort.Baudrate_e.B100K: return 100000;
                default: return 250000;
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
