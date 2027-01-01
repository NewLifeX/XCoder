# XCoder 版本更新记录

## v8.2.2027.0102 (2027-01-02)

### 发布与分发
- **GitHub Release 渠道**：桌面客户端停止发布 NuGet 包，改由 GitHub Releases 统一发布；本版本提供 XCoder.App 六个 RID（win-x64、win-arm64、linux-x64、linux-arm64、osx-x64、osx-arm64）与 CrazyCoder win-x64，共 7 个自包含客户端资产，并附 SHA256SUMS.txt 校验文件
- **统一版本注入**：两个客户端共享 8.2.2027.0102 版本，发布标签 v8.2.2027.0102 驱动 CI 解析版本，资产名与程序集信息保持一致
- **打包与发布自动化**：Windows/Linux/macOS 打包脚本支持按标签版本注入产物名与程序信息；CI 在标签触发后构建 6+1 客户端、汇总产物并创建或更新 GitHub Release
- **文档入口**：README 的 NuGet 徽章切换为 GitHub Release 下载入口，安装说明同步指向 Releases

### XCoder.App 跨平台桌面客户端
- **统一工作台**：基于 Avalonia 12 重构的跨平台桌面客户端，提供可折叠侧栏、工作区顶栏收起、专注模式、响应式工具页、标签页右键菜单、首页卡片密度调节与最近使用记录
- **主题与系统集成**：标题栏与强调色跟随系统主题，适配高对比度模式，支持系统标题栏换色、托盘图标单击/双击唤回、单实例命名管道唤醒、全局热键、浮动窗口几何记忆与托盘常驻等行为偏好
- **多语言与字体**：接入 NewLife.Core 多语言词表，覆盖 11 种语言；按界面语言切换 CJK 字体与等宽字体回退链，补齐动态状态与工具卡片说明翻译
- **凭据与设置**：新增本地凭据存储（AES-256 本机绑定加密，Windows 优先 DPAPI），设置中心管理主题、语言、热键与凭据；支持在线更新检查与下载后直接运行安装包
- **日志视图**：新增结构化彩色日志视图，统一代码与日志的等宽字体回退链，保持深浅主题下的可读性
- **磁盘星图**：文件夹统计升级为磁盘墙与可下钻树图，支持并行扫描、按卷持久缓存、统计中/缓存复核状态、目录与文件类型着色、删除到回收站或永久删除、可清理项（回收站、临时目录、NuGet 缓存、Linux 日志归档）、CSV 导出与最大文件入口
- **加密与编码**：加密解密工具扩展为 30 个命令的纵向流水线工作区，支持密码格式、格式感知互换与结构化结果；新增加密解密、正则表达式、文件编码等原生工具，正则工具支持匹配结果按行高亮、分组与捕获联动
- **网络与远程**：API 发现支持设备完整信息解析、网段/CIDR 与指定目标点对点探测；网络调试统一报文构建与 HEX 容错解析，并带真实 TCP 回环测试；SSH 支持 user@host 与私钥登录，并补齐真实主机回环测试
- **工业与物联网**：新增 Modbus TCP 主站与从站模拟、Modbus RTU、CAN DBC 查看器、SocketCAN 通道（AF_CAN 原始套接字）、Linux SocketCAN 探测、GPS NMEA 解析/HEX 双向转换/轨迹里程、平台诊断页（USB/声卡/网卡枚举与网卡配置计划）
- **效率工具**：新增 MD5 计算与在线反查、图标水印目录批量处理、手机备份（adb 设备检测与整机备份）、语音助手（音色选择、跨平台命令执行与音频导出）、梅尔频谱纯托管实现、SQL 工作台（XCode DAL 连接执行、架构浏览、结果导出）、Redis 管理器真实读写与原始命令执行
- **兼容与裁剪**：工具视图改用工厂委托打开并移除反射构造，地图服务商改为显式工厂表；语音识别改用 System.Speech 托管实现；清理 A1Lib 裁剪与 AOT 警告，发布启用 ReadyToRun

### CrazyCoder 与旧版工程
- **CAN/UDS 能力合入**：合并 origin/master 上游改动，新增 UDS 升级工具（目标配置、固件打包、刷写），加入广成 CAN 集成、CAN 报文发送、配置编辑器与配套打包工具
- **固件配置**：支持固件打包与配置 JSON 导入导出，CAN 端口可由外部传入，相关编译警告清理
- **旧版 WPF/GTK# 工程**：仍在解决方案中的 CrazyCoder（WPF）与 XCoderLinux 同步升级 NewLife 依赖，保持可编译

### 依赖更新
- 升级 NewLife.Core 至 12.2.2027.101、NewLife.Net 至 4.5.2027.101、NewLife.Remoting 至 4.2.2027.101、NewLife.Stardust 至 3.12.2027.101、NewLife.XCode 至 12.5.2027.101、NewLife.MQTT 至 4.2.2027.101、NewLife.Redis 至 7.0.2027.101、NewLife.Audio 至 1.5.2027.101、NewLife.IoT 至 3.3.2027.101，以上均为当前 NuGet 最新正式版
- NewLife.Map 保持 2.8.2026.1024、NewLife.ModbusRTU 保持 2.1.2026.1024（两者仍为当前最新正式版），已冻结的 NewLife.Security 保持 11.19.2026.926；无 beta/rc/preview 引用
- System.Management 由 10.0.15 升至 10.0.16，满足 NewLife.Core 12.2 的传递依赖要求并消除 NU1605 降级错误

### 兼容性修复
- 适配 NewLife.Core 12.2 本地化生成器：`L` 快捷入口改由程序集自身命名空间生成，对命名空间不一致的工程改为显式限定或直接调用 `Localization.Translate`
- 清理已失效的 `Unsupported tool type: {0}` 词条（源码引用已在旧提交中移除），多语言词表校验恢复通过
- **macOS 打包脚本**：修复 `tools/pack-macos.sh` 中 `$ARCHIVE（` 紧邻全角标点导致 macOS 自带 bash 3.2 将后续字节并入变量名的问题，统一改用 `${ARCHIVE}`；同时审计并修正打包与诊断脚本中的同类变量写法

### 测试与质量
- 解决方案 Release 构建与 XCoder-CLI 四个目标框架（net6.0/net8.0/net9.0/net10.0）构建通过
- 自动化测试 750 项通过（XCoder.Tests 16、XCoder.App.Tests 668、XCoder.App.UiTests 66），0 失败、0 跳过
- 多语言词表校验、README 语种切换校验通过；本地真实完成 XCoder.App win-x64 与 CrazyCoder win-x64 自包含发布与打包

---

> 本文件自 v8.2.2027.0102 起建立；更早的 WinForm 版本记录保留在 [XCoder/UpdateInfo.txt](XCoder/UpdateInfo.txt) 与历史提交中，未作改动。
