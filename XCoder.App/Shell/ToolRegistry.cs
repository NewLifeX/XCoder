using System;
using System.Collections.Generic;
using NewLife;
using NewLife.XCoder.Tools.Can;
using NewLife.XCoder.Tools.Coord;
using NewLife.XCoder.Tools.Crypto;
using NewLife.XCoder.Tools.Dbc;
using NewLife.XCoder.Tools.FileEncoding;
using NewLife.XCoder.Tools.Folder;
using NewLife.XCoder.Tools.Md5;
using NewLife.XCoder.Tools.Modbus;
using NewLife.XCoder.Tools.Platform;
using NewLife.XCoder.Tools.Regex;
using NewLife.XCoder.Tools.Settings;
using NewLife.XCoder.Tools.Sql;
using NewLife.XCoder.Tools.Symmetric;
using NewLife.XCoder.Tools.Voice;
using NewLife.XCoder.Views;

namespace NewLife.XCoder.Shell;

/// <summary>工具注册表：显式登记全部工具，不用反射扫描</summary>
public static class ToolRegistry
{
    /// <summary>分类</summary>
    public static IReadOnlyList<ToolCategory> Categories { get; } =
    [
        new("dev", "开发与数据", "🗄"),
        new("net", "网络与通信", "🌐"),
        new("ind", "工业与设备", "⚙"),
        new("eff", "效率工具", "✦"),
        new("sys", "系统", "🛠"),
    ];

    /// <summary>全部工具（35 个）；ViewType 为空的表示尚未迁移</summary>
    public static IReadOnlyList<ToolDescriptor> Tools { get; } =
    [
        // 开发与数据
        new("modeling", "数据建模", "连接数据库或导入模型，生成实体代码与建表 SQL", "dev", "🗄", typeof(DataModelingWindow), ["数据库", "实体", "代码生成", "DDL"]),
        new("sync", "数据同步", "跨库结构与数据同步，支持差异预览与执行", "dev", "🔄", typeof(DataSyncWindow), ["同步", "迁移", "备份"]),
        new("sql", "SQL 工作台", "架构树浏览、SQL 编辑执行、结果表格与导出", "dev", "🖥", typeof(SqlWorkbenchToolView), ["SQL", "查询", "执行"]),
        new("api", "API 调试", "NewLife.Remoting RPC 连接、Action 调用与交互日志", "dev", "🔗", typeof(ApiDebugWindow), ["RPC", "接口", "远程"]),
        new("discover", "API 发现", "局域网 ApiServer 扫描与接口信息查看", "dev", "🔎", typeof(ApiDiscoverWindow), ["扫描", "服务"]),
        new("redis", "Redis 管理", "连接、键值浏览、值编辑与命令执行", "dev", "🧱", typeof(RedisManagerWindow), ["缓存", "键值"]),
        new("regex", "正则表达式", "匹配、替换、捕获组分析与批量文件替换", "dev", "🔍", typeof(RegexToolView), ["正则", "替换"]),
        new("crypto", "加密解密", "摘要、HMAC、Hex/Base64、URL、RSA 等 34 个安全命令", "dev", "🔒", typeof(CryptoToolView), ["AES", "RSA", "Base64", "摘要"]),
        new("symmetric", "对称加密", "AES/DES 等对称算法加解密与参数配置", "dev", "🔑", typeof(SymmetricToolView), ["AES", "DES"]),
        new("md5", "MD5 解密", "MD5 查询与在线解密，本地优先", "dev", "#️⃣", typeof(Md5ToolView), ["MD5", "哈希"]),
        new("filecode", "文件编码", "文件字符集探测、预览与批量转换", "dev", "📄", typeof(FileEncodingToolView), ["编码", "字符集", "GBK"]),

        // 网络与通信
        new("network", "网络调试", "TCP/UDP 客户端与服务端调试，收发日志", "net", "🌐", typeof(NetworkWindow), ["TCP", "UDP", "端口"]),
        new("message", "消息调试", "消息协议组装、收发与解析", "net", "💬", typeof(MessageDebugWindow), ["报文", "协议"]),
        new("mqtt", "MQTT 客户端", "Broker 连接、发布订阅、主题树与消息日志", "net", "📡", typeof(MqttWindow), ["MQTT", "Broker", "订阅"]),
        new("ssh", "SSH 工具", "远程终端与命令执行，密钥/密码认证", "net", "🖥", typeof(SshWindow), ["SSH", "终端"]),
        new("modbustcp", "Modbus TCP", "主站读写、寄存器表与周期轮询", "net", "🔀", typeof(ModbusTcpWindow), ["Modbus", "寄存器"]),
        new("modbusrtu", "Modbus RTU", "串口主站读写、CRC 校验与报文日志", "net", "🔀", typeof(ModbusRtuWindow), ["Modbus", "串口"]),
        new("serial", "串口调试", "串口枚举、参数配置、收发与 HEX 视图", "net", "🔌", typeof(SerialPortWindow), ["串口", "COM", "波特率"]),
        new("voicecast", "网络语音播报", "监听 UDP 播报报文，支持纯文本与 devnotify JSON", "net", "🔊", typeof(VoiceNotifyToolView), ["语音", "播报"]),

        // 工业与设备
        new("can", "CAN 调试", "CAN 报文收发与过滤，虚拟回环可离线联调，Linux 自动探测 SocketCAN", "ind", "🚌", typeof(CanToolView), ["CAN", "报文"]),
        new("settings", "设置中心", "主题、语言、配置与日志目录、外壳行为", "sys", "🛠", typeof(SettingsToolView), ["主题", "语言", "目录"]),
        new("platform", "平台诊断", "平台能力声明、USB/声卡/网卡枚举与网卡配置命令生成", "sys", "🧩", typeof(PlatformToolView), ["平台", "USB", "网卡", "诊断"]),        new("dbc", "CAN DBC 查看器", "DBC 解析、信号解码与 J1939 支持", "ind", "📄", typeof(DbcToolView), ["DBC", "J1939"]),
        new("mbmaster", "Modbus Master", "批量寄存器读写与设备模板", "ind", "🔧", typeof(ModbusMasterToolView), ["Modbus", "主站"]),
        new("mbslave", "Modbus Slave", "从站模拟，供上位机联调", "ind", "🔧", typeof(ModbusSlaveToolView), ["Modbus", "从站"]),
        new("io", "I/O 控制", "Modbus I/O 模块读写与状态监控", "ind", "⚡", typeof(IoControlWindow), ["IO", "继电器"]),
        new("usb", "USB 设备", "USB 设备与 HUB 拓扑枚举，VID/PID/速率", "ind", "🔌", typeof(UsbDeviceWindow), ["USB", "HUB"]),
        new("audio", "声卡测试", "音频设备枚举、录音与回放测试", "ind", "🎵", typeof(AudioDeviceWindow), ["声卡", "录音"]),
        new("ip", "IP 设置", "网卡状态查看与地址配置，变更可回滚", "ind", "🌍", typeof(IpConfigWindow), ["网卡", "地址", "网关"]),

        // 效率工具
        new("icon", "图标水印", "批量图标处理、水印、尺寸与格式转换", "eff", "🎨", typeof(IconToolWindow), ["图标", "水印", "ICO"]),
        new("folder", "文件夹统计", "目录大小、文件数量与类型分布导出", "eff", "📁", typeof(FolderStatToolView), ["目录", "统计", "大小"]),
        new("coord", "坐标转换", "WGS84/GCJ02/BD09 互转与批量转换", "eff", "🧭", typeof(CoordToolView), ["坐标", "转换"]),
        new("gps", "GPS 辅助", "定位数据解析、HEX 转浮点与轨迹查看", "eff", "📍", typeof(GpsWindow), ["GPS", "定位"]),
        new("map", "地图接口", "地理编码、逆编码与路径规划调试", "eff", "🗺", typeof(MapWindow), ["地图", "地理编码"]),
        new("backup", "手机备份", "通过 adb 备份与整理设备文件", "eff", "📱", typeof(BackupWindow), ["手机", "adb", "备份"]),
        new("speech", "语音助手", "文本转语音播报与音频导出", "eff", "🗣", typeof(SpeechWindow), ["语音", "合成", "TTS"]),
        new("mel", "梅尔频谱", "音频采集、梅尔频谱计算与可视化", "eff", "🎶", typeof(MelSpectrumWindow), ["频谱", "音频"]),
    ];

    /// <summary>按分类取工具</summary>
    /// <param name="category">分类标识</param>
    public static IReadOnlyList<ToolDescriptor> GetByCategory(String category)
    {
        var list = new List<ToolDescriptor>();
        foreach (var item in Tools)
        {
            if (item.Category == category) list.Add(item);
        }

        return list;
    }

    /// <summary>关键字匹配（名称 / 说明 / 关键字）</summary>
    /// <param name="tool">工具</param>
    /// <param name="keyword">关键字</param>
    public static Boolean Match(ToolDescriptor tool, String keyword)
    {
        if (keyword.IsNullOrEmpty()) return true;
        if (tool.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase)) return true;
        if (tool.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase)) return true;
        if (tool.Keywords != null)
        {
            foreach (var item in tool.Keywords)
            {
                if (item.Contains(keyword, StringComparison.OrdinalIgnoreCase)) return true;
            }
        }

        return false;
    }

    /// <summary>按标识取工具</summary>
    /// <param name="key">标识</param>
    public static ToolDescriptor? Find(String key)
    {
        foreach (var item in Tools)
        {
            if (item.Key == key) return item;
        }

        return null;
    }
}
