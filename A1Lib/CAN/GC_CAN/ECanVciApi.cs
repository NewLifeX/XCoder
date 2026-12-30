using ALib.Can;
using ALib.CAN;
using NewLife;
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace ALib.GC_CAN
{
    /// <summary>
    /// 广成科技 USBCAN 接口函数库（ECanVci64.dll / ECanVci.dll）P/Invoke 封装。
    /// 接口定义来自 ECanVci.h（V5.5），调用约定 __stdcall，兼容 ZLG 系列数据结构。
    /// </summary>
    public static class ECanVciApi
    {
        /// <summary>主 DLL 名称（按进程位数释放对应资源到应用目录）</summary>
        public const String DllName = "ECanVci64.dll";

        /// <summary>主 DLL 依赖的 USB 通信 DLL，须与主 DLL 同目录</summary>
        public const String UsbDllName = "CHUSBDLL64.dll";

        #region 常量

        /// <summary>接口卡设备类型：USBCAN（官网 C# 例程 ECanTest 使用 1，兼容老型号/特定固件）</summary>
        public const UInt32 USBCAN = 1;

        /// <summary>接口卡设备类型：USBCAN-I（单通道）</summary>
        public const UInt32 USBCAN1 = 3;

        /// <summary>接口卡设备类型：USBCAN-II（双通道）</summary>
        public const UInt32 USBCAN2 = 4;

        /// <summary>函数调用成功</summary>
        public const UInt32 STATUS_OK = 1;

        /// <summary>函数调用失败</summary>
        public const UInt32 STATUS_ERR = 0;

        /// <summary>Receive 读取失败的返回值</summary>
        public const UInt32 RECEIVE_ERR = 0xFFFFFFFF;

        #endregion

        #region 数据结构（与 ECanVci.h 完全一致，使用 unsafe fixed 避免额外封送开销）

        /// <summary>接口卡信息（BOARD_INFO）</summary>
        unsafe public struct BOARD_INFO
        {
            public UInt16 hw_Version;
            public UInt16 fw_Version;
            public UInt16 dr_Version;
            public UInt16 in_Version;
            public UInt16 irq_Num;
            public byte can_Num;
            public fixed byte str_Serial_Num[20];
            public fixed byte str_hw_Type[40];
            public fixed byte Reserved[8];   // USHORT Reserved[4]

            /// <summary>读取设备序列号（ASCII）</summary>
            public String GetSerialNum()
            {
                fixed (byte* p = str_Serial_Num) return _ReadFixed(p, 20);
            }

            /// <summary>读取硬件类型（ASCII）</summary>
            public String GetHwType()
            {
                fixed (byte* p = str_hw_Type) return _ReadFixed(p, 40);
            }

            private static unsafe String _ReadFixed(byte* p, Int32 max)
            {
                var sb = new StringBuilder(max);
                for (Int32 i = 0; i < max; i++)
                {
                    if (p[i] == 0) break;
                    sb.Append((Char)p[i]);
                }
                return sb.ToString().Trim();
            }
        }

        /// <summary>CAN 信息帧（CAN_OBJ）</summary>
        unsafe public struct CAN_OBJ
        {
            public UInt32 ID;
            public UInt32 TimeStamp;
            public byte TimeFlag;
            public byte SendType;
            public byte RemoteFlag;
            public byte ExternFlag;
            public byte DataLen;
            public fixed byte Data[8];
            public fixed byte Reserved[3];

            /// <summary>数据区转托管数组</summary>
            public byte[] GetData()
            {
                var len = DataLen > 8 ? 8 : (Int32)DataLen;
                var bs = new byte[len];
                unsafe
                {
                    for (Int32 i = 0; i < len; i++) bs[i] = Data[i];
                }
                return bs;
            }

            /// <summary>CAN_OBJ -> CanMsg</summary>
            public CanMsg ToCanMsg()
            {
                var pkt = new CanMsg((Int32)ID, GetData(), RemoteFlag > 0, ExternFlag > 0);
                // 广成手册：TimeStamp 单位微秒，TimeFlag=1 时有效
                if (TimeFlag > 0) pkt.TimeStamp = TimeSpan.FromMilliseconds(TimeStamp / 1000.0);
                return pkt;
            }
        }

        /// <summary>初始化配置（INIT_CONFIG）</summary>
        public struct INIT_CONFIG
        {
            public UInt32 AccCode;
            public UInt32 AccMask;
            public UInt32 Reserved;
            public byte Filter;    // 0=不使能滤波，1=使能
            public byte Timing0;   // BTR0
            public byte Timing1;   // BTR1
            public byte Mode;      // 0=正常，1=只听，2=自发自收
        }

        /// <summary>错误信息（ERR_INFO）</summary>
        public struct ERR_INFO
        {
            public UInt32 ErrCode;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)] public byte[] Passive_ErrData;
            public byte ArLost_ErrData;
        }

        /// <summary>CAN 控制器状态（CAN_STATUS）</summary>
        public struct CAN_STATUS
        {
            public byte ErrInterrupt;
            public byte regMode;
            public byte regStatus;
            public byte regALCapture;
            public byte regECCapture;
            public byte regEWLimit;
            public byte regRECounter;
            public byte regTECounter;
            public UInt32 Reserved;
        }

        /// <summary>滤波器记录（FILTER_RECORD）</summary>
        public struct FILTER_RECORD
        {
            public UInt32 ExtFrame;
            public UInt32 Start;
            public UInt32 End;
        }

        #endregion

        #region 接口函数（调用约定 __stdcall，ExactSpelling 精确匹配导出名大小写）

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 OpenDevice(UInt32 DeviceType, UInt32 DeviceInd, UInt32 Reserved);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 CloseDevice(UInt32 DeviceType, UInt32 DeviceInd);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 InitCAN(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd, ref INIT_CONFIG pInitConfig);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 ReadBoardInfo(UInt32 DeviceType, UInt32 DeviceInd, ref BOARD_INFO pInfo);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 ReadErrInfo(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd, ref ERR_INFO pErrInfo);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 ReadCANStatus(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd, ref CAN_STATUS pCANStatus);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 GetReference(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd, UInt32 RefType, IntPtr pData);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 SetReference(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd, UInt32 RefType, IntPtr pData);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 GetReceiveNum(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 ClearBuffer(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 StartCAN(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 ResetCAN(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 Transmit(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd, ref CAN_OBJ pSend, UInt32 Len);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, ExactSpelling = true)]
        public static extern UInt32 Receive(UInt32 DeviceType, UInt32 DeviceInd, UInt32 CANInd, ref CAN_OBJ pReceive, UInt32 Len, Int32 WaitTime);

        #endregion
    }
}
