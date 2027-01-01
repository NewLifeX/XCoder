# XCoder v8.2.2027.0102 发布说明

- **版本**：8.2.2027.0102
- **发布日期**：2027-01-02
- **发布渠道**：GitHub Releases（NewLifeX/XCoder）
- **说明**：桌面客户端不再发布 NuGet 包，旧 `NewLife.XCoder` NuGet 包已退役

## 本次亮点

- **跨平台桌面客户端**：XCoder.App 基于 Avalonia 12，统一工作台整合代码生成、网络与 API 调试、串口/CAN/Modbus、加解密、正则、图标、地图等工具；自带 11 种语言与深浅主题
- **磁盘星图**：磁盘墙与可下钻树图、并行扫描与持久缓存、回收站删除、可清理项、CSV 导出
- **工业与车联网**：UDS 升级工具、广成 CAN 集成、CAN 发送、固件打包与 JSON 配置导入导出、J1939 TP、Modbus TCP/RTU、DBC 查看、GPS 轨迹
- **安全与效率**：本地凭据加密存储、SSH 私钥登录、加密解密流水线、MD5 在线反查、手机备份、语音助手、梅尔频谱、SQL 工作台
- **CrazyCoder**：Windows 自包含 WinForms 客户端，同步合入 CAN/UDS 升级与配置编辑器
- **macOS 打包修复**：修正打包脚本变量紧邻全角标点的解析问题，保障 macOS x64/arm64 应用包正常产出

## 下载资产

| 客户端 | RID | 文件 |
|---|---|---|
| XCoder.App | win-x64 | `XCoder-8.2.2027.0102-win-x64.zip` |
| XCoder.App | win-arm64 | `XCoder-8.2.2027.0102-win-arm64.zip` |
| XCoder.App | linux-x64 | `XCoder-8.2.2027.0102-linux-x64.tar.gz` |
| XCoder.App | linux-arm64 | `XCoder-8.2.2027.0102-linux-arm64.tar.gz` |
| XCoder.App | osx-x64 | `XCoder-8.2.2027.0102-osx-x64.app.zip` |
| XCoder.App | osx-arm64 | `XCoder-8.2.2027.0102-osx-arm64.app.zip` |
| CrazyCoder | win-x64 | `CrazyCoder-8.2.2027.0102-win-x64.zip` |
| 校验文件 | — | `SHA256SUMS.txt` |

所有客户端均为自包含发布，解压后直接运行，无需安装 .NET 运行时。校验和由发布工作流在汇总资产后生成，下载后可在同一目录执行 `sha256sum -c SHA256SUMS.txt`（Linux/macOS）核对。

## 依赖版本

| 包 | 版本 | 说明 |
|---|---|---|
| NewLife.Core | 12.2.2027.101 | 最新正式版 |
| NewLife.Net | 4.5.2027.101 | 最新正式版 |
| NewLife.Remoting | 4.2.2027.101 | 最新正式版 |
| NewLife.Stardust | 3.12.2027.101 | 最新正式版 |
| NewLife.XCode | 12.5.2027.101 | 最新正式版 |
| NewLife.MQTT | 4.2.2027.101 | 最新正式版 |
| NewLife.Redis | 7.0.2027.101 | 最新正式版 |
| NewLife.Audio | 1.5.2027.101 | 最新正式版 |
| NewLife.IoT | 3.3.2027.101 | 最新正式版 |
| NewLife.Map | 2.8.2026.1024 | 当前最新正式版 |
| NewLife.ModbusRTU | 2.1.2026.1024 | 当前最新正式版 |
| NewLife.Security | 11.19.2026.926 | 已冻结，保持正式版 |
| System.Management | 10.0.16 | Microsoft 包，满足 NewLife.Core 12.2 传递依赖 |

## 发布验证

- 发布由 `.github/workflows/publish.yml` 在推送标签 `v8.2.2027.0102` 时触发，构建 XCoder.App 六个 RID 与 CrazyCoder win-x64，随后生成 `SHA256SUMS.txt` 并创建 GitHub Release
- 本地验证：解决方案与 XCoder-CLI 四目标框架构建通过；自动化测试 750 项通过、0 失败、0 跳过；XCoder.App win-x64 与 CrazyCoder win-x64 自包含发布/打包完成
- 完整资产与校验值以 GitHub Release 页面为准；其他平台由 CI 矩阵构建，不在本地伪造
