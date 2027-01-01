# ECanVciApi 与官网 C# 例程核对说明

参考：`GC_CAN 资料\ECanTest\ECanTest\ECAN.cs`（ECANDLL）、`frmM.cs`、`ComProc.cs`，`二次开发DLL\ECanVci.h`，中英文使用手册 V5.5，以及 `ECanVci64.dll` 导出表实测。

## 一、结论

`ECanVciApi` 结构体布局、函数签名、调用约定与官网例程及头文件**一致，无实质错误**。若干处比官网例程更贴合头文件。唯一实质差异是 **DeviceType 编号来源不统一**，已在 `GcCanPort.EnumDevices()` 侧兼容（见第三节）。

## 二、逐项核对

| 项目 | 官网例程 ECANDLL | 头文件 / 手册 | 本实现 ECanVciApi | 结论 |
|---|---|---|---|---|
| DLL 名 | `ECANVCI64.dll` | `ECanVci.dll` / `ECanVci64.dll` | `ECanVci64.dll` | 一致（Windows 大小写不敏感，资源释放名匹配） |
| 调用约定 | 未指定（默认 Winapi=StdCall） | `__stdcall` | `CallingConvention.StdCall` | 一致，更明确 |
| 入口名 | `EntryPoint="OpenDevice"` 等 | 导出表实测无 A/W 后缀 | 函数名即入口 + `ExactSpelling=true` | 一致，导出表 17 个函数全部对得上 |
| `CAN_OBJ` | ID(4) TimeStamp(4) TimeFlag SendType RemoteFlag ExternFlag DataLen data[8] Reserved[3] | 同左 | 同左（字段名 `Data` 大小写不同，不影响布局） | 一致，24 字节 |
| `INIT_CONFIG` | AccCode AccMask Reserved Filter Timing0 Timing1 Mode | 同左 | 同左 | 一致，16 字节 |
| `BOARD_INFO` | 5×ushort + can_Num + Serial[20] + hw_Type[40] + Reserved[4] ushort | 同左 | 同左（Reserved 用 `fixed byte[8]`，等长） | 一致 |
| `ERR_INFO` | ErrCode + Passive_ErrData[3] + ArLost_ErrData | 同左 | 同左 | 一致 |
| `Transmit` | `CAN_OBJ[] Send, UInt16 length` → ECANStatus | `P_CAN_OBJ pSend, ULONG Len` → ULONG | `ref CAN_OBJ pSend, UInt32 Len` → UInt32 | 一致，`ref` 与数组首址等价；`UInt32` 更贴合 `ULONG` |
| `Receive` | `out CAN_OBJ, UInt32 length, UInt32 WaitTime` → ECANStatus | `P_CAN_OBJ, ULONG Len, INT WaitTime` → ULONG | `ref CAN_OBJ, UInt32 Len, Int32 WaitTime` → UInt32 | 一致，`Int32` 更贴合 `INT`（可为 -1 无限等待） |
| 返回语义 | 判 `== STATUS_OK`(1) 表示读到 1 帧 | 返回实际帧数，`0xFFFFFFFF` 为失败 | 按帧数处理，`RECEIVE_ERR=0xFFFFFFFF` | 一致（例程每次只收 1 帧，帧数 1 恰等于 STATUS_OK） |
| 其余函数 | 仅用 10 个 | 另有 ReadCANStatus/GetReference/SetReference/GetReceiveNum/ClearBuffer | 已按头文件全部补齐 | 更完整 |

### 时间戳单位

手册明确 `CAN_OBJ.TimeStamp` 单位为**微秒**（`TimeFlag=1` 时有效），`ToCanMsg()` 按 `TimeStamp / 1000.0` ms 换算。注意 `CX_CAN` 的注释写 0.1ms，那是 ZLG 创芯口径，广成以本手册为准。

## 三、发现并处理：DeviceType 编号不统一

| 来源 | DeviceType |
|---|---|
| `ECanVci.h` / 中英文手册 | `USBCAN1=3`、`USBCAN2=4` |
| 官网 C# 例程 `frmM.cs` / `ComProc.cs` | 全部硬编码 `1`（`OpenDevice(1,0,0)`、`InitCAN(1,0,0)`、`ReadBoardInfo(1,0)` …） |
| `linux64/test.c` 帮助 | `1-usbcan` |

三处编号不一致，若只按头文件扫 `{3,4}`，对例程所对应的设备/驱动会枚举不到。已处理：

- `ECanVciApi` 新增常量 `USBCAN = 1`；
- `GcCanPort.EnumDevices()` 扫描 `{ USBCAN(1), USBCAN1(3), USBCAN2(4) }`，按序列号去重，避免同一设备被多类型重复列出。

该差异无法离线确证哪一种对应现场硬件，需插卡联调时确认实际命中哪个编号。

## 四、波特率表复核

`MapBaudrate` 与官网 `frmM.cs`、手册 1.4.5 完全一致：

| 波特率 | Timing0 | Timing1 |
|---|---|---|
| 1000K | 0x00 | 0x14 |
| 500K | 0x00 | 0x1C |
| 250K | 0x01 | 0x1C |
| 200K | 0x81 | 0xFA |
| 125K | 0x03 | 0x1C |
| 100K | 0x04 | 0x1C |

## 五、其它调用顺序复核

官网 `frmM.cs` 流程 `OpenDevice → InitCAN → StartCAN → Transmit/Receive → ResetCAN → CloseDevice`，与 `GcCanPort` 一致；`InitCAN` 的 `AccMask=0xFFFFFF(Filter=0)` 与本机 `AccMask=0xFFFFFFFF(Filter=0)` 在「不使能滤波」下等价，全收。
