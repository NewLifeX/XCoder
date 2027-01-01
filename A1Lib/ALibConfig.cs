using NewLife.Configuration;
using System.ComponentModel;

namespace ALib
{
    /// <summary>A1Lib 运行配置</summary>
    [DisplayName("A1Lib 运行配置")]
    [Config("ALibConfig")]
    public class ALibConfig : Config<ALibConfig>
    {
        /// <summary>是否启用 ZLG（致远）CAN 硬件，默认不启用</summary>
        [DisplayName("启用 ZLG CAN")]
        [Description("是否启用 ZLG_CAN 硬件。默认不启用。")]
        public Boolean EnableZlgCan { get; set; } = false;

        /// <summary>是否启用 CX（USBCAN）CAN 硬件</summary>
        [DisplayName("启用 CX CAN")]
        [Description("是否启用 CX_CAN 硬件。")]
        public Boolean EnableCxCan { get; set; } = true;

        /// <summary>是否启用 PEAK（PCAN）CAN 硬件</summary>
        [DisplayName("启用 PEAK CAN")]
        [Description("是否启用 PCAN 硬件。")]
        public Boolean EnablePcan { get; set; } = true;

        /// <summary>是否启用广成（GC_CAN）USBCAN 硬件</summary>
        [DisplayName("启用 GC CAN")]
        [Description("是否启用广成科技 USBCAN 硬件（ECanVci64.dll，仅 64 位）。")]
        public Boolean EnableGcCan { get; set; } = false;
    }
}
