using System.Collections.Generic;
using System.ComponentModel;
using NewLife.Configuration;

namespace ALib.CAN.UdsUpgrade
{
    /// <summary>UDS 升级工具运行配置</summary>
    [DisplayName("CAN UDS 升级配置")]
    [Config("UdsUpgrade")]
    public class UpgradeConfig : Config<UpgradeConfig>
    {
        /// <summary>升级目标列表，每项包含设备名、CAN 寻址与 APP 分区信息</summary>
        [DisplayName("升级目标")]
        [Description("升级目标列表。每项包含 Name、Hint、Bitrate（CAN 波特率枚举 B1000K/B500K/B250K/B200K/B125K/B100K）、RequestId、ResponseId、AppAddr、AppMax、EraseUnit、MinSendIntervalMs（连续帧最小间隔 ms）。")]
        public List<UpgradeTarget> Targets { get; set; } = new List<UpgradeTarget>();
    }
}
