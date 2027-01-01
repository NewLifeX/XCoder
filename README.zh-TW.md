# NewLife.XCoder - 碼神工具集

[![GitHub License](https://img.shields.io/github/license/NewLifeX/XCoder?logo=github)](LICENSE)
[![GitHub Release](https://img.shields.io/github/v/release/NewLifeX/XCoder?logo=github&label=release)](https://github.com/NewLifeX/XCoder/releases/latest)
[![GitHub Downloads](https://img.shields.io/github/downloads/NewLifeX/XCoder/total?logo=github&label=downloads)](https://github.com/NewLifeX/XCoder/releases)
[![test](https://github.com/NewLifeX/XCoder/actions/workflows/test.yml/badge.svg?branch=master)](https://github.com/NewLifeX/XCoder/actions/workflows/test.yml)
[![locales](https://img.shields.io/badge/locales-11-2ea44f?logo=dotnet)](Doc/多语言本地化.md)
![platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-blue)
![arch](https://img.shields.io/badge/arch-x64%20%7C%20arm64-orange)
[![contributors](https://img.shields.io/github/contributors/NewLifeX/XCoder?logo=github)](https://github.com/NewLifeX/XCoder/graphs/contributors)

<!-- lang:start -->
🌐 [English](README.md) | [简体中文](README.zh-CN.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [한국어](README.ko.md) | [العربية](README.ar.md)
<!-- lang:end -->

> ⚠️ 本翻譯可能落後於[英文 README](README.md)，內容以英文版為準。

NewLife.XCoder（碼神）整合程式碼產生、網路偵錯、API 測試、序列埠、正規表示式、圖示與加解密等常用開發工具，並支援工業協定與 DBC 檢視。

## 安裝

桌面用戶端可從 [GitHub Releases](https://github.com/NewLifeX/XCoder/releases/latest) 下載。

目前版本：**v8.2.2027.0102**（2027-01-02）。

## 快速開始

```bash
dotnet run --project XCoder-CLI
```

## 核心特性

- 配套命令列、偵錯與視覺化工具
- 程式碼產生與強型別 API，減少樣板程式碼
- 跨平台支援 Windows、Linux、macOS 與 ARM64/LoongArch64

## 文件

> 📖 完整文件（中文）見 [儲存庫文件](Doc)

## 生態版圖

NewLife 生態按相依分層，各專案獨立版本、獨立發行。下面的版圖在所有 NewLife 儲存庫中逐字一致；每個專案連結到程式碼儲存庫與對應的 NuGet 套件。

| 專案 | 一句話定位 | 下載量 |
| --- | --- | --- |
| **基礎底座** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | NewLife 生態的基礎核心函式庫：統一提供日誌、設定、快取、網路、序列化、排程與 APM 追蹤，兼顧高效能與低記憶體配置。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | 高效能 .NET 資料中介層：以多層快取、自動分表分庫與強型別查詢支撐百億級單表，相容數十種資料庫。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | 高效能 .NET 網路通訊函式庫：支援 TCP/UDP 與 SRMP 協定，單機實測 177 萬 pps、400 萬個長連線。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | 統一的 .NET 遠端通訊框架：以 SRMP、HTTP 與 WebSocket 承載 RPC、串流推送、裝置指令下達與自動更新。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | 面向長期執行 .NET 應用程式的跨平台服務框架：將應用程式安裝為系統服務，統一提供啟動與停止、監控、重新啟動與自我修復。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | NewLife 專案的 dotnet new 範本集：涵蓋管理後台、WebApi、資料層、背景工作、系統常駐服務與網路服務。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **資料儲存與訊息** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | 高效能 .NET Redis 用戶端：微秒級延遲，內建連線集區與訊息佇列，並相容阿里雲、騰訊雲與華為雲的 Redis 服務。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | 純受控 .NET RocketMQ 用戶端：支援 Remoting 與 gRPC 雙協定連線，零第三方相依，相容 Apache RocketMQ 與多家雲端訊息佇列服務。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | 零第三方相依的 MQTT 協定實作：同一個套件提供用戶端與 Broker，涵蓋 3.1 至 5.0，內建叢集、橋接與規則引擎。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | 純 C# 混合式資料庫：內嵌與網路雙模運作，一套引擎融合關聯式、時序、訊息佇列與鍵值儲存，複製資料夾即可備份與遷移。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | 純 C#、零第三方相依的 MySQL ADO.NET 驅動程式：以管線化批次寫入與端到端非同步提升吞吐量，支援 XCode 與 EF。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | 純 C# TDengine ADO.NET 驅動程式：依位址自動選擇 REST、WebSocket 或原生 RPC，前兩者無須本機動態函式庫。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | 純 C#、零第三方相依的 ADO.NET 驅動程式：同一個套件相容 PrestoDB 與 Trino，優先支援 XCode，並支援唯讀 EF Core/EF6。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web 與分散式** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | 面向 .NET 的後台快速開發基礎設施：定義實體即可得到具備使用者權限與標準 API 的管理後台，內建 SSO、OAuth 伺服器與多租戶能力。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | 魔方 Vue 3 + Element Plus 前端外觀套件：後端定義控制器與欄位中繼資料後，即可得到可用的 CRUD 頁面，支援局部覆寫與微前端組裝。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | 魔方 React 19 + Ant Design 6 前端外觀套件：依後端欄位中繼資料產生清單與表單，與 NewLife.Cube 搭配並引用套件，即可獲得完整的管理後台。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | 把分散式應用的服務註冊與探索、設定、監控、發布與閘道集中在同一個平台，應用程式只要加入兩行程式碼，並在節點安裝一個代理程式即可接入。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | 純 .NET 的分散式任務排程與即時資料運算平台：將大型任務拆成可並行處理的分片，失敗時自動重試，業務端只需撰寫一個 Handler。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI、介面與視覺** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | 面向 .NET 的開源 AI 基礎函式庫：以統一的 IChatClient 介面接入 47 家模型服務供應商，提供函式呼叫、MCP、多模態與多智慧代理能力。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | 基於 NewLife.AI 的開源且標準化 Web 對話系統與 AI 閘道：提供多模型對話、技能與用量管理，可獨立部署或嵌入 ASP.NET Core。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | 純受控 .NET 影像基礎函式庫：無須系統圖形元件即可完成多格式編解碼、像素處理與 2D 渲染，並支援 NativeAOT。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | 面向工控 HMI、監控面板與資訊技術應用創新（信創）辦公的跨平台介面框架：純受控提供介面樹、版面配置、樣式與輸入路由，優先採用原生橋接，並以自繪作為備援。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | 面向 .NET 的視覺理解函式庫：將像素轉化為可檢索、可供決策的文字、條碼、物件目標與人臉辨識結果，且辨識引擎可替換。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | 面向 .NET 的表格與流水資料機器學習函式庫：透過取得資料、訓練、儲存、預測四步，將業務資料表變成可部署的模型，並透過 ONNX 重用外部訓練成果。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **工業與物聯網** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | 物聯網標準函式庫：定義統一的驅動程式介面、物模型與傳輸契約，讓 IoT 平台與硬體驅動程式解除耦合，並提供序列埠、TCP、HTTP 等通用驅動程式。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | 工業現場 Modbus 協定函式庫：主端與從端功能齊備，涵蓋 19 個功能碼與 TCP/UDP/RTU/ASCII 傳輸，支援合併連續位址以批次擷取資料。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | 西門子 S7 協定函式庫：純受控存取 S7-200 至 S7-1500 等系列，支援 DB 與輸入/輸出區的讀寫，內建 PLC 模擬器，並可作為 IoT 標準驅動程式。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | 歐姆龍 PLC 協定函式庫：以 FINS/TCP、FINS/UDP 與 HostLink 涵蓋網路與序列埠機型，零第三方相依即可讀寫儲存區並監控裝置。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | 三菱 PLC 通訊函式庫：以序列埠 FxLinks 與 MC、SLMP 乙太網路訊框涵蓋 FX、Q、iQ-R 等系列，純受控且不依賴商業授權函式庫。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | 施耐德 PLC 通訊驅動程式：以 Modbus TCP 解析 %MW、%M、%I、%QW 等原生位址，透過標籤式讀寫與自動型別轉換，免去處理協定細節。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC UA 與 OPC DA 協定驅動程式：將兩類 OPC 伺服器統一為 IoT 點位讀寫介面，傳回附帶品質碼與時間戳記的結果，適用於製程控制與製造業資料擷取。 | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP 樓宇自動化協定堆疊：純受控實作裝置探索、屬性讀寫、COV 變更訂閱與警報處理，同時具備用戶端與伺服器端，可作為 IoT 平台驅動程式。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN 網路與應用伺服器完整堆疊：以純 C# 實作，可連接 Semtech 閘道並完成 OTAA/ABP 加入網路、Class A/C 下行排程與資料保存。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | 輕量級物聯網平台與邊緣閘道：南向透過 NewLife.IoT 驅動程式擷取裝置資料，北向經 HTTP/MQTT 回報並下達控制指令，可作為自訂平台的開發起點。 | — |
| **車聯網** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 車輛定位與監控完整方案：涵蓋 2011/2013/2019 三版協定與 70+ 訊息體，並搭配 TCP 閘道、Web 管理與訊息消費服務。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 部標平台互連協定：提供上級與下級運輸監管平台的用戶端與伺服器端，支援鏈路加密，涵蓋 2011/2013/2019 三版業務訊息。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 車載視訊協定：解析 RTP 並轉封裝為 FLV/fMP4，提供 TCP/UDP 連線、HTTP/WebSocket 直播與錄影回放。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **領域元件** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | 面向 .NET 的開源辦公文件函式庫：以零外部相依統一讀寫 Excel、Word、PPT、PDF 等格式，並為 AI 編輯提供結構快照與錨點修補。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | 面向 .NET 的跨平台音訊處理函式庫：以純受控為優先，實作編解碼、DSP、語音前處理與容器讀寫，訊號鏈可自由組合。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | 面向物聯網監控與即時串流媒體的 .NET 視訊函式庫：以影格級 API 編排編解碼、容器與串流推送，涵蓋 ONVIF、GB/T 28181 等視訊場景。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | 以單一 IMap 介面統一百度、高德、騰訊、天地圖等地理服務，內建座標互轉與多 Key 熔斷，業務切換廠商時無須修改程式碼。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | 適用於伺服器端的 IPv4 歸屬地函式庫：離線時以記憶體映射二分搜尋避免載入整張表，也可啟用具快取的線上查詢，資料檔會自動更新。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | 面向出勤、排班與計費的離線中國假期函式庫：內建歷年放假與調休安排，可推算未來年份，並附農曆與二十四節氣。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **工具與產品** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | 面向開發者與維運人員的跨平台離線工具箱：整合程式碼產生、網路與工業裝置偵錯、加解密、正規表示式與文字處理等常用功能。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | xUnit 測試執行順序控制函式庫：可依原始碼順序執行，也能以 TestOrder 屬性指定優先順序，讓有先後相依的測試案例依預期執行。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | 代理伺服器宿主：在單一處理序中同時託管 NAT 連接埠轉送、HTTP 正向與反向代理，可安裝為系統服務，支援設定熱更新與 NativeAOT。 | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | 開箱即用的自架 Git 平台：支援公有、私有儲存庫與團隊、個人兩級權限，內建程式碼瀏覽、Blame 審閱與操作稽核。 | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | 可由舊版宿主啟動的 .NET 執行階段安裝程式：依作業系統自動選擇 LTS/STS 版本並進行無提示安裝，涵蓋老舊的 Windows 與 Linux。 | — |

> 徽章取自各專案的主要 NuGet 套件；OPC 並列展示 UA 與 DA 兩個套件，其他主題套件、擴充套件與衛星套件請見對應的 NuGet 頁面。未列於表中的其他元件（Office 擴充、各類協定驅動程式與外觀套件等）請見 [NewLifeX 組織](https://github.com/NewLifeX) 與 [newlifex.com](https://newlifex.com)。

## 新生命開發團隊

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

新生命團隊（NewLife）成立於 2002 年，二十餘年來專注於 .NET、物聯網與 AI 技術生態，主導開源專案近百個（生態版圖收錄 48 個主幹專案），以「學無先後，達者為師」為信條。

開源專案涵蓋電力、物流快遞、醫療健康、汽車電子、工業控制、教育、跨境電商、企業管理、網際網路、大數據與資訊技術應用創新（信創）等行業，為這些行業提供軟硬體一體化解決方案。

開源元件在 NuGet 累計下載 <!--nuget-total:start-->6.97M<!--nuget-total:end--> 次（全生態口徑，截至 2026-12）。

官網：https://newlifex.com · 開源組織：https://github.com/NewLifeX · NuGet：https://www.nuget.org/profiles/newlife

<details>
<summary>微信公眾號：智能大石头（掃碼關注）</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## 授權

MIT License © 2002-2027 新生命開發團隊

[GitHub](https://github.com/NewLifeX/XCoder) | [Website](https://newlifex.com)
