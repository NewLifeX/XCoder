/* ==========================================================================
   码神工具 XCoder — 原型数据与公共脚本
   说明：本文件仅服务 HTML 设计稿（离线、无外链）。
   工具清单与 Doc/功能清单.md 保持一致（37 个）。
   ========================================================================== */
(function () {
  "use strict";

  /* ---------------- 图标（内联 sprite，24×24 线性图标） ---------------- */
  const ICONS = `
<symbol id="i-home" viewBox="0 0 24 24"><path d="M3.5 11.2 12 4l8.5 7.2"/><path d="M6 10v9.5h12V10"/></symbol>
<symbol id="i-grid" viewBox="0 0 24 24"><rect x="4" y="4" width="6.5" height="6.5" rx="1.6"/><rect x="13.5" y="4" width="6.5" height="6.5" rx="1.6"/><rect x="4" y="13.5" width="6.5" height="6.5" rx="1.6"/><rect x="13.5" y="13.5" width="6.5" height="6.5" rx="1.6"/></symbol>
<symbol id="i-search" viewBox="0 0 24 24"><circle cx="11" cy="11" r="6.4"/><path d="m16 16 4 4"/></symbol>
<symbol id="i-sun" viewBox="0 0 24 24"><circle cx="12" cy="12" r="4"/><path d="M12 3v2M12 19v2M3 12h2M19 12h2M5.6 5.6l1.4 1.4M17 17l1.4 1.4M18.4 5.6 17 7M7 17l-1.4 1.4"/></symbol>
<symbol id="i-moon" viewBox="0 0 24 24"><path d="M20 14.5A8.2 8.2 0 0 1 9.5 4 8.5 8.5 0 1 0 20 14.5Z"/></symbol>
<symbol id="i-plus" viewBox="0 0 24 24"><path d="M12 5v14M5 12h14"/></symbol>
<symbol id="i-x" viewBox="0 0 24 24"><path d="m6 6 12 12M18 6 6 18"/></symbol>
<symbol id="i-chevron-left" viewBox="0 0 24 24"><path d="m14.5 6-6 6 6 6"/></symbol>
<symbol id="i-chevron-right" viewBox="0 0 24 24"><path d="m9.5 6 6 6-6 6"/></symbol>
<symbol id="i-chevron-down" viewBox="0 0 24 24"><path d="m6 9.5 6 6 6-6"/></symbol>
<symbol id="i-settings" viewBox="0 0 24 24"><circle cx="12" cy="12" r="3.2"/><path d="M12 2.8v2.4M12 18.8v2.4M2.8 12h2.4M18.8 12h2.4M5.3 5.3l1.7 1.7M17 17l1.7 1.7M18.7 5.3 17 7M7 17l-1.7 1.7"/></symbol>
<symbol id="i-command" viewBox="0 0 24 24"><path d="M9 5.5a2.5 2.5 0 1 0-2.5 2.5H17a2.5 2.5 0 1 0-2.5-2.5v13A2.5 2.5 0 1 0 17 16H6.5A2.5 2.5 0 1 0 9 18.5Z"/></symbol>
<symbol id="i-focus" viewBox="0 0 24 24"><path d="M9 4H4v5"/><path d="M15 4h5v5"/><path d="M9 20H4v-5"/><path d="M15 20h5v-5"/></symbol>
<symbol id="i-pin" viewBox="0 0 24 24"><path d="M12 3v7M8.5 10h7l1.5 5h-10l1.5-5ZM12 15v5.5"/></symbol>
<symbol id="i-popout" viewBox="0 0 24 24"><path d="M14 4h6v6"/><path d="M20 4 11 13"/><path d="M18 14v5.2c0 .4-.3.8-.8.8H4.8c-.4 0-.8-.3-.8-.8V6.8c0-.4.3-.8.8-.8H10"/></symbol>
<symbol id="i-more" viewBox="0 0 24 24"><circle cx="6" cy="12" r="1.3" fill="currentColor" stroke="none"/><circle cx="12" cy="12" r="1.3" fill="currentColor" stroke="none"/><circle cx="18" cy="12" r="1.3" fill="currentColor" stroke="none"/></symbol>
<symbol id="i-db" viewBox="0 0 24 24"><ellipse cx="12" cy="6" rx="7.2" ry="2.8"/><path d="M4.8 6v12c0 1.5 3.2 2.8 7.2 2.8s7.2-1.3 7.2-2.8V6"/><path d="M4.8 12c0 1.5 3.2 2.8 7.2 2.8s7.2-1.3 7.2-2.8"/></symbol>
<symbol id="i-sync" viewBox="0 0 24 24"><path d="M4.5 9.5A7.6 7.6 0 0 1 18 7.5"/><path d="M18 3.8v3.9h-3.9"/><path d="M19.5 14.5A7.6 7.6 0 0 1 6 16.5"/><path d="M6 20.2v-3.9h3.9"/></symbol>
<symbol id="i-terminal" viewBox="0 0 24 24"><rect x="3" y="4.5" width="18" height="15" rx="2.4"/><path d="m7 10 2.6 2.4L7 14.8M12.4 15.2h4.4"/></symbol>
<symbol id="i-braces" viewBox="0 0 24 24"><path d="M9 4.5c-2 0-2.6 1.1-2.6 2.8v2.2c0 1.6-.7 2.5-2.4 2.5 1.7 0 2.4.9 2.4 2.5v2.2c0 1.7.6 2.8 2.6 2.8"/><path d="M15 4.5c2 0 2.6 1.1 2.6 2.8v2.2c0 1.6.7 2.5 2.4 2.5-1.7 0-2.4.9-2.4 2.5v2.2c0 1.7-.6 2.8-2.6 2.8"/></symbol>
<symbol id="i-radar" viewBox="0 0 24 24"><circle cx="12" cy="12" r="8.2"/><circle cx="12" cy="12" r="4.4"/><path d="M12 12 18 6"/><circle cx="12" cy="12" r="1" fill="currentColor" stroke="none"/></symbol>
<symbol id="i-layers" viewBox="0 0 24 24"><path d="m12 3.5 8.2 4.2L12 11.9 3.8 7.7 12 3.5Z"/><path d="m4.4 11.6 7.6 3.9 7.6-3.9"/><path d="m4.4 15.6 7.6 3.9 7.6-3.9"/></symbol>
<symbol id="i-regex" viewBox="0 0 24 24"><path d="M6 18V9M2.6 13.5 9.4 13.5M4.3 11.2l3.4 4.6M9.4 11.2l-3.4 4.6"/><circle cx="15" cy="17.5" r="1.2" fill="currentColor" stroke="none"/><path d="M13.2 7.5h3.6"/></symbol>
<symbol id="i-lock" viewBox="0 0 24 24"><rect x="4.8" y="10.5" width="14.4" height="9.5" rx="2.2"/><path d="M8.2 10.5V7.8a3.8 3.8 0 0 1 7.6 0v2.7"/></symbol>
<symbol id="i-key" viewBox="0 0 24 24"><circle cx="8" cy="15.8" r="3.4"/><path d="m10.5 13.3 7.7-7.7M16 8l2.2 2.2M18.4 5.6l2.2 2.2"/></symbol>
<symbol id="i-hash" viewBox="0 0 24 24"><path d="M9.4 3.8 7.6 20.2M16.4 3.8l-1.8 16.4M4.4 8.8h15.2M3.8 15.2h15.2"/></symbol>
<symbol id="i-file" viewBox="0 0 24 24"><path d="M6.5 3.5h7l4 4v13h-11v-17Z"/><path d="M13.5 3.5v4h4"/><path d="M9 13h6M9 16.5h4"/></symbol>
<symbol id="i-network" viewBox="0 0 24 24"><circle cx="12" cy="5.5" r="2.4"/><circle cx="5.5" cy="18" r="2.4"/><circle cx="18.5" cy="18" r="2.4"/><path d="M12 7.9v4.3M12 12.2 6.4 16M12 12.2 17.6 16"/></symbol>
<symbol id="i-message" viewBox="0 0 24 24"><path d="M4 5.5h16v10.2H9.5L4 19.8V5.5Z"/><path d="M8 9.6h8M8 12.4h5"/></symbol>
<symbol id="i-mqtt" viewBox="0 0 24 24"><circle cx="6" cy="17.5" r="1.6" fill="currentColor" stroke="none"/><path d="M6 11.5a6 6 0 0 1 6 6"/><path d="M6 6a11.5 11.5 0 0 1 11.5 11.5"/></symbol>
<symbol id="i-ssh" viewBox="0 0 24 24"><rect x="3" y="4.5" width="18" height="15" rx="2.4"/><path d="m7.5 9.5 2.5 2.4-2.5 2.4M13 14.5h4"/></symbol>
<symbol id="i-chip" viewBox="0 0 24 24"><rect x="6.5" y="6.5" width="11" height="11" rx="2"/><path d="M9.5 6.5V3.8M14.5 6.5V3.8M9.5 20.2v-2.7M14.5 20.2v-2.7M6.5 9.5H3.8M6.5 14.5H3.8M20.2 9.5h-2.7M20.2 14.5h-2.7"/></symbol>
<symbol id="i-plug" viewBox="0 0 24 24"><path d="M8.5 3.5v5M15.5 3.5v5"/><path d="M6 8.5h12v2.8a6 6 0 0 1-6 6 6 6 0 0 1-6-6V8.5Z"/><path d="M12 17.3v3.2"/></symbol>
<symbol id="i-bus" viewBox="0 0 24 24"><path d="M3.5 12h17"/><circle cx="7" cy="12" r="1.6" fill="currentColor" stroke="none"/><circle cx="12" cy="12" r="1.6" fill="currentColor" stroke="none"/><circle cx="17" cy="12" r="1.6" fill="currentColor" stroke="none"/><path d="M7 12V7.5M12 12v4.5M17 12V7.5"/></symbol>
<symbol id="i-io" viewBox="0 0 24 24"><rect x="3.5" y="6.5" width="17" height="11" rx="2.2"/><path d="M7 10.5h3.5M7 13.5h2M13.5 10.5h3.5M13.5 13.5h3.5"/></symbol>
<symbol id="i-usb" viewBox="0 0 24 24"><path d="M12 3.5v14"/><path d="m12 3.5 2.6 3h-5.2l2.6-3Z"/><path d="M12 13.5 7.8 10.8v-2.2M12 16l4.2-2.7v-2.2"/><circle cx="12" cy="19.2" r="1.7"/></symbol>
<symbol id="i-audio" viewBox="0 0 24 24"><path d="M4 10v4h3.2L12 18V6L7.2 10H4Z"/><path d="M15.5 9.4a3.6 3.6 0 0 1 0 5.2M18 7a7 7 0 0 1 0 10"/></symbol>
<symbol id="i-globe" viewBox="0 0 24 24"><circle cx="12" cy="12" r="8.4"/><path d="M3.8 12h16.4M12 3.6c2.4 2.4 3.4 5.2 3.4 8.4s-1 6-3.4 8.4c-2.4-2.4-3.4-5.2-3.4-8.4s1-6 3.4-8.4Z"/></symbol>
<symbol id="i-image" viewBox="0 0 24 24"><rect x="3.5" y="4.5" width="17" height="15" rx="2.4"/><circle cx="9" cy="10" r="1.8"/><path d="m5 17 4.6-4.4 3 2.8 2.6-2.5 3.8 4.1"/></symbol>
<symbol id="i-folder" viewBox="0 0 24 24"><path d="M3.5 7.2c0-1 .8-1.7 1.7-1.7h4l2 2.2h7.6c1 0 1.7.8 1.7 1.7v8.4c0 1-.8 1.7-1.7 1.7H5.2c-1 0-1.7-.8-1.7-1.7V7.2Z"/></symbol>
<symbol id="i-pin-map" viewBox="0 0 24 24"><path d="M12 21s6.2-5.6 6.2-10.1A6.2 6.2 0 0 0 5.8 10.9C5.8 15.4 12 21 12 21Z"/><circle cx="12" cy="10.5" r="2.2"/></symbol>
<symbol id="i-map" viewBox="0 0 24 24"><path d="m3.5 6.6 5.4-2 5.6 2.2 5.9-2.2v12.8l-5.9 2.2-5.6-2.2-5.4 2V6.6Z"/><path d="M8.9 4.6v12.6M14.5 6.8v12.6"/></symbol>
<symbol id="i-phone" viewBox="0 0 24 24"><rect x="6.5" y="3.2" width="11" height="17.6" rx="2.4"/><path d="M10.5 18.2h3"/></symbol>
<symbol id="i-mic" viewBox="0 0 24 24"><rect x="9" y="3.5" width="6" height="10" rx="3"/><path d="M5.8 11.5a6.2 6.2 0 0 0 12.4 0M12 17.7v2.8"/></symbol>
<symbol id="i-wave" viewBox="0 0 24 24"><path d="M3.5 12h2M7.5 8v8M11.5 5v14M15.5 8.6v6.8M19.5 10.5v3"/></symbol>
<symbol id="i-bolt" viewBox="0 0 24 24"><path d="M13.2 3 5.8 13.4h5l-1 7.6 7.4-10.4h-5l1-7.6Z"/></symbol>
<symbol id="i-check" viewBox="0 0 24 24"><path d="m5 12.5 4.5 4.5L19 7.5"/></symbol>
<symbol id="i-filter" viewBox="0 0 24 24"><path d="M4 6h16l-6.2 7.2v5.4L10.2 20v-6.8L4 6Z"/></symbol>
<symbol id="i-arrows" viewBox="0 0 24 24"><path d="M8 5.5v13M8 5.5 5 8.5M8 5.5l3 3M16 18.5v-13M16 18.5l3-3M16 18.5l-3-3"/></symbol>
`;

  /* ---------------- 分类 ---------------- */
  const CATS = [
    { id: "dev", name: "开发与数据", icon: "i-db" },
    { id: "net", name: "网络与通信", icon: "i-network" },
    { id: "ind", name: "工业与设备", icon: "i-chip" },
    { id: "eff", name: "效率工具", icon: "i-bolt" },
    { id: "sys", name: "系统", icon: "i-settings" },
  ];

  /* ---------------- 工具清单（37 个，与功能清单一致） ---------------- */
  const T = (key, title, cat, icon, desc, tags, page, tone) => ({ key, title, cat, icon, desc, tags: tags || [], page: page || "03", tone: tone || "" });

  const TOOLS = [
    // DEV 开发与数据（11）
    T("modeling", "数据建模", "dev", "i-db", "连接数据库或导入模型，生成实体代码与建表 SQL", ["高频"], "03"),
    T("sync", "数据同步", "dev", "i-sync", "跨库结构与数据同步，支持差异预览与执行", [], "03"),
    T("sql", "SQL 工作台", "dev", "i-terminal", "架构树浏览、SQL 编辑执行、结果表格与导出", ["高频"], "03"),
    T("api", "API 调试", "dev", "i-braces", "NewLife.Remoting RPC 连接、Action 调用与交互日志", ["高频"], "03"),
    T("discover", "API 发现", "dev", "i-radar", "局域网 ApiServer 扫描与接口信息查看", [], "03"),
    T("redis", "Redis 管理", "dev", "i-layers", "连接、键值浏览、值编辑与命令执行", ["高频"], "03"),
    T("regex", "正则表达式", "dev", "i-regex", "匹配、替换、捕获组分析与批量文件替换", [], "03"),
    T("crypto", "加密解密", "dev", "i-lock", "摘要、Hex/Base64、URL、RSA 等 30+ 安全命令", ["高频"], "03"),
    T("symmetric", "对称加密", "dev", "i-key", "AES/DES 等对称算法加解密与参数配置", [], "03"),
    T("md5", "MD5 解密", "dev", "i-hash", "MD5 查询与在线解密，本地优先", [], "03"),
    T("filecode", "文件编码", "dev", "i-file", "文件字符集探测、预览与批量转换", [], "03"),

    // NET 网络与通信（8）
    T("network", "网络调试", "net", "i-network", "TCP/UDP 客户端与服务端调试，收发日志", ["高频"], "04", "tone-green"),
    T("message", "消息调试", "net", "i-message", "消息协议组装、收发与解析", [], "04", "tone-green"),
    T("mqtt", "MQTT 客户端", "net", "i-mqtt", "Broker 连接、发布订阅、主题树与消息日志", ["高频"], "04", "tone-green"),
    T("ssh", "SSH 工具", "net", "i-ssh", "远程终端与命令执行，密钥/密码认证", [], "04", "tone-green"),
    T("modbustcp", "Modbus TCP", "net", "i-chip", "主站读写、寄存器表与周期轮询", [], "04", "tone-green"),
    T("modbusrtu", "Modbus RTU", "net", "i-plug", "串口主站读写、CRC 校验与报文日志", [], "04", "tone-green"),
    T("serial", "串口调试", "net", "i-plug", "串口枚举、参数配置、收发与 HEX 视图", ["高频"], "04", "tone-green"),
    T("voicecast", "网络语音播报", "net", "i-audio", "向指定终端下发语音播报消息", [], "04", "tone-green"),

    // IND 工业与设备（8）
    T("can", "CAN 调试", "ind", "i-bus", "CAN 报文收发、周期发送与过滤，需硬件通道", ["硬件"], "04", "tone-orange"),
    T("dbc", "CAN DBC 查看器", "ind", "i-file", "DBC 解析、信号解码与 J1939 支持", [], "03", "tone-orange"),
    T("mbmaster", "Modbus Master", "ind", "i-chip", "批量寄存器读写与设备模板", [], "03", "tone-orange"),
    T("mbslave", "Modbus Slave", "ind", "i-chip", "从站模拟，供上位机联调", [], "03", "tone-orange"),
    T("io", "I/O 控制", "ind", "i-io", "Modbus I/O 模块读写与状态监控", ["硬件"], "04", "tone-orange"),
    T("usb", "USB 设备", "ind", "i-usb", "USB 设备与 HUB 拓扑枚举，VID/PID/速率", [], "03", "tone-orange"),
    T("audio", "声卡测试", "ind", "i-audio", "音频设备枚举、录音与回放测试", ["硬件"], "03", "tone-orange"),
    T("ip", "IP 设置", "ind", "i-globe", "网卡状态查看与地址配置，变更可回滚", [], "03", "tone-orange"),

    // EFF 效率工具（8）
    T("icon", "图标水印", "eff", "i-image", "批量图标处理、水印、尺寸与格式转换", [], "03"),
    T("folder", "文件夹统计", "eff", "i-folder", "目录大小、文件数量与类型分布导出", ["高频"], "03"),
    T("coord", "坐标转换", "eff", "i-map", "WGS84/GCJ02/BD09 互转与批量转换", [], "03"),
    T("gps", "GPS 辅助", "eff", "i-pin-map", "定位数据解析、HEX 转浮点与轨迹查看", [], "03"),
    T("map", "地图接口", "eff", "i-map", "地理编码、逆编码与路径规划调试", [], "03"),
    T("backup", "手机备份", "eff", "i-phone", "通过 adb 备份与整理设备文件", [], "03"),
    T("speech", "语音助手", "eff", "i-mic", "文本转语音播报与音频导出", [], "03"),
    T("mel", "梅尔频谱", "eff", "i-wave", "音频采集、梅尔频谱计算与可视化", [], "03"),
    // SYS 系统（2）
    T("settings", "设置中心", "sys", "i-settings", "主题、语言、配置与日志目录、外壳行为", [], "08"),
    T("platform", "平台诊断", "sys", "i-chip", "平台能力声明、USB/声卡/网卡枚举与网卡配置命令生成", ["高频"], "10"),
  ];

  const byKey = Object.fromEntries(TOOLS.map((t) => [t.key, t]));
  const countOf = (cat) => TOOLS.filter((t) => t.cat === cat).length;

  /* ---------------- 基础渲染 ---------------- */
  const icon = (id, cls) => `<svg class="ico ${cls || ""}" aria-hidden="true"><use href="#${id}"></use></svg>`;

  function toolCard(t) {
    const tone = t.tone ? ` ${t.tone}` : "";
    const chips = t.tags.map((tag) => {
      const cls = tag === "硬件" ? "chip warn" : "chip accent";
      return `<span class="${cls}">${tag}</span>`;
    }).join("");
    return `<a class="tool-card" href="${t.page}-工具工作区-${t.page === "03" ? "数据建模" : "网络调试"}.html?tool=${t.key}">
      <div class="tool-icon${tone}">${icon(t.icon, "lg")}</div>
      <div class="tool-title">${t.title}</div>
      <div class="tool-desc">${t.desc}</div>
      <div class="tool-meta">${chips}<span class="chip">Win · Linux · macOS</span></div>
    </a>`;
  }

  function quickCard(t) {
    const tone = t.tone ? ` ${t.tone}` : "";
    return `<a class="quick-card" href="${t.page}-工具工作区-${t.page === "03" ? "数据建模" : "网络调试"}.html?tool=${t.key}">
      <div class="tool-icon${tone}">${icon(t.icon)}</div>
      <div class="grow">
        <div class="t">${t.title}</div>
        <div class="s">${t.cat === "dev" ? "开发与数据" : t.cat === "net" ? "网络与通信" : t.cat === "ind" ? "工业与设备" : "效率工具"}</div>
      </div>
    </a>`;
  }

  /* ---------------- 外壳（侧栏 + 顶栏 + 状态栏） ---------------- */
  const DEFAULT_OPEN = ["modeling", "network", "mqtt"];

  function chrome(opts) {
    const o = Object.assign({
      nav: "home",
      title: "工作台",
      sub: "全部工具 · " + TOOLS.length + " 个",
      searchPlaceholder: "搜索工具、功能或关键字…",
      open: DEFAULT_OPEN,
      active: null,
      workspace: false,
      statusName: "工作台",
      statusText: "就绪",
      statusDot: "ok",
      statusRight: "",
    }, opts || {});

    const side = document.getElementById("sidebar");
    const top = document.getElementById("topbar");
    const bar = document.getElementById("statusbar");

    const app = document.querySelector(".app");
    if (app) app.classList.toggle("is-workspace", !!o.workspace);

    if (side) {
      const cats = CATS.map((c) => `
        <a class="side-item ${o.nav === c.id ? "is-active" : ""}" href="02-全部工具.html?cat=${c.id}">
          ${icon(c.icon)}<span>${c.name}</span><span class="count">${countOf(c.id)}</span>
        </a>`).join("");

      const opened = (o.open || []).map((k) => {
        const t = byKey[k];
        if (!t) return "";
        return `<div class="open-item ${o.active === k ? "is-active" : ""}">
          ${icon(t.icon)}<span>${t.title}</span><span class="x">${icon("i-x", "sm")}</span>
        </div>`;
      }).join("");

      side.innerHTML = `
        <div class="brand">
          <div class="brand-mark"><img src="assets/leaf.png" alt="码神工具" /></div>
          <div class="brand-text">
            <div class="brand-name">码神工具</div>
            <div class="brand-sub">NewLife.XCoder</div>
          </div>
          <button class="sidebar-toggle" title="收起侧栏（Ctrl+B）">${icon("i-chevron-left", "sm")}</button>
          <button class="rail-expand" title="展开侧栏（Ctrl+B）">${icon("i-chevron-right", "sm")}</button>
        </div>
        <div class="side-scroll">
          <a class="side-item ${o.nav === "home" ? "is-active" : ""}" href="01-工作台首页.html">${icon("i-home")}<span>工作台</span></a>
          <a class="side-item ${o.nav === "all" ? "is-active" : ""}" href="02-全部工具.html">${icon("i-grid")}<span>全部工具</span><span class="count">${TOOLS.length}</span></a>
          <div class="side-label">工具分类</div>
          ${cats}
          <div class="side-label">已打开工具${o.open && o.open.length ? ` · ${o.open.length}` : ""}</div>
          <div class="open-list">${opened || `<div class="open-item" style="cursor:default;color:var(--text-tertiary)">暂无打开的工具</div>`}</div>
        </div>
        <div class="side-footer">版本 0.5 预览版<br/>Windows · Linux · macOS</div>`;

      // 侧栏开关在原型里只切换样式，便于查看两种形态
      const shellApp = document.querySelector(".app");
      const collapse = side.querySelector(".sidebar-toggle");
      if (collapse && shellApp) collapse.onclick = () => shellApp.classList.add("rail");
      const expand = side.querySelector(".rail-expand");
      if (expand && shellApp) expand.onclick = () => shellApp.classList.remove("rail");
    }

    if (top) {
      top.innerHTML = `
        <div class="topbar-title">
          <div class="t">${o.title}</div>
          <div class="s">${o.sub}</div>
        </div>
        <div class="searchbox" id="topSearch">
          ${icon("i-search", "sm")}
          <input type="text" placeholder="${o.searchPlaceholder}" />
          <span class="kbd">Ctrl K</span>
        </div>
        <button class="btn icon ghost" id="themeToggle" title="切换主题（跟随系统 / 浅色 / 深色）">${icon("i-moon")}</button>
        <button class="btn icon ghost" id="paletteBtn" title="命令面板（Ctrl+K）">${icon("i-command")}</button>
      `;
      const search = top.querySelector("input");
      if (search) {
        search.addEventListener("focus", () => { if (o.nav !== "all" && o.nav !== "home") location.href = "02-全部工具.html"; });
      }
      top.querySelector("#paletteBtn").addEventListener("click", () => { location.href = "05-命令面板.html"; });
    }

    if (bar) {
      bar.innerHTML = `
        <span class="dot ${o.statusDot}"></span>
        <span class="name">${o.statusName}</span>
        <span class="sep"></span>
        <span>${o.statusText}</span>
        <span class="right">${o.statusRight || ""}<span class="sep"></span><span>35 个工具</span><span class="sep"></span><span>本地离线</span></span>`;
    }

    initTheme();
    bindOpenItems(o);
  }

  function bindOpenItems(o) {
    document.querySelectorAll(".open-item").forEach((el) => {
      const key = (el.textContent || "").trim();
      const t = TOOLS.find((x) => key.startsWith(x.title));
      if (!t) return;
      el.addEventListener("click", (e) => {
        if (e.target.closest(".x")) return;
        location.href = `${t.page}-工具工作区-${t.page === "03" ? "数据建模" : "网络调试"}.html?tool=${t.key}`;
      });
    });
  }

  /* ---------------- 主题 ---------------- */
  const THEME_KEY = "xcoder-theme";
  const THEMES = ["auto", "light", "dark"];
  const THEME_LABEL = { auto: "跟随系统", light: "浅色", dark: "深色" };

  function currentTheme() {
    try { return localStorage.getItem(THEME_KEY) || "auto"; } catch (e) { return "auto"; }
  }

  function applyTheme(mode) {
    const dark = mode === "dark" || (mode === "auto" && window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches);
    document.documentElement.dataset.theme = dark ? "dark" : "light";
    document.documentElement.dataset.themeMode = mode;
    const id = mode === "auto" ? "i-settings" : dark ? "i-moon" : "i-sun";
    const btn = document.getElementById("themeToggle");
    if (btn) {
      btn.innerHTML = icon(id);
      btn.title = `主题：${THEME_LABEL[mode]}（点击切换）`;
    }
    // 工作区把主题入口挪到标签条右侧，图标与顶栏保持同步
    document.querySelectorAll(".js-theme").forEach((el) => {
      el.innerHTML = icon(id);
      el.title = `主题：${THEME_LABEL[mode]}（点击切换）`;
    });
    document.querySelectorAll("[data-theme-label]").forEach((el) => { el.textContent = THEME_LABEL[mode]; });
    document.querySelectorAll("[data-theme-choice]").forEach((el) => {
      el.classList.toggle("is-active", el.dataset.themeChoice === mode);
    });
  }

  function setTheme(mode) {
    try { localStorage.setItem(THEME_KEY, mode); } catch (e) { /* file:// 下可能不可用 */ }
    applyTheme(mode);
  }

  // 仅预览主题，不写入用户偏好（设计稿专用）
  function previewTheme(mode) { applyTheme(mode); }

  function cycleTheme() {
    const cur = currentTheme();
    setTheme(THEMES[(THEMES.indexOf(cur) + 1) % THEMES.length]);
  }

  function initTheme() {
    applyTheme(currentTheme());
    const btn = document.getElementById("themeToggle");
    if (btn) btn.onclick = cycleTheme;
    document.querySelectorAll(".js-theme").forEach((el) => { el.onclick = cycleTheme; });
    document.querySelectorAll("[data-theme-choice]").forEach((el) => {
      el.onclick = () => setTheme(el.dataset.themeChoice);
    });
    if (!window.__xcThemeBound && window.matchMedia) {
      window.__xcThemeBound = true;
      window.matchMedia("(prefers-color-scheme: dark)").addEventListener("change", () => {
        if (currentTheme() === "auto") applyTheme("auto");
      });
    }
  }

  /* ---------------- 缩放（仅原型工具条） ---------------- */
  function setZoom(scale) {
    document.documentElement.style.fontSize = `${(16 * scale).toFixed(2)}px`;
    document.querySelectorAll("[data-zoom]").forEach((el) => {
      el.classList.toggle("is-active", Number(el.dataset.zoom) === scale);
    });
  }

  function protoBar(container) {
    const host = container || document.body;
    const bar = document.createElement("div");
    bar.className = "proto-bar";
    bar.innerHTML = `
      <span>原型</span>
      <div class="segmented">
        ${[1, 1.25, 1.5, 2].map((s) => `<button data-zoom="${s}">${Math.round(s * 100)}%</button>`).join("")}
      </div>
      <span class="sep" style="height:.875rem;width:1px;background:var(--border-strong)"></span>
      <div class="segmented">
        ${["auto", "light", "dark"].map((m) => `<button data-theme-choice="${m}">${THEME_LABEL[m]}</button>`).join("")}
      </div>`;
    host.appendChild(bar);
    bar.querySelectorAll("[data-zoom]").forEach((el) => {
      el.onclick = () => setZoom(Number(el.dataset.zoom));
    });
    setZoom(1);
    initTheme();
  }

  /* ---------------- 命令面板 ---------------- */
  function paletteMarkup(keyword) {
    const kw = (keyword || "").toLowerCase();
    const recent = ["modeling", "network", "mqtt", "crypto"].map((k) => byKey[k]);
    const matched = TOOLS.filter((t) =>
      !kw || t.title.toLowerCase().includes(kw) || t.desc.toLowerCase().includes(kw) || t.key.includes(kw)
    );
    const showRecent = !kw;
    const list = (showRecent ? recent : matched.slice(0, 8));
    return `
      <div class="scrim" id="paletteScrim">
        <div class="palette">
          <div class="palette-input">
            ${icon("i-search")}
            <input id="paletteInput" placeholder="搜索工具或输入命令…" value="${keyword || ""}" autocomplete="off" />
            <span class="kbd">Esc</span>
          </div>
          <div class="palette-list" id="paletteList">
            <div class="palette-group">${showRecent ? "最近使用" : `匹配 “${keyword}” · ${matched.length} 个结果`}</div>
            ${list.map((t, i) => `
              <div class="palette-item ${i === 0 ? "is-active" : ""}" data-key="${t.key}">
                ${icon(t.icon)}
                <div class="grow">
                  <div class="tt">${t.title}</div>
                  <div class="ss">${t.desc}</div>
                </div>
                <span class="hint">${t.cat === "dev" ? "开发与数据" : t.cat === "net" ? "网络与通信" : t.cat === "ind" ? "工业与设备" : "效率工具"}</span>
              </div>`).join("")}
          </div>
          <div class="palette-foot">
            <span><span class="kbd">↑ ↓</span> 选择</span>
            <span><span class="kbd">Enter</span> 打开</span>
            <span><span class="kbd">Ctrl K</span> 唤起</span>
          </div>
        </div>
      </div>`;
  }

  function bindPalette(root) {
    const scrim = root.querySelector("#paletteScrim");
    if (!scrim) return;
    const input = root.querySelector("#paletteInput");
    const list = root.querySelector("#paletteList");
    const openKey = (key) => {
      const t = byKey[key];
      if (t) location.href = `${t.page}-工具工作区-${t.page === "03" ? "数据建模" : "网络调试"}.html?tool=${t.key}`;
    };
    input.addEventListener("input", () => {
      const kw = input.value.trim();
      const mm = TOOLS.filter((t) => !kw || t.title.includes(kw) || t.desc.includes(kw) || t.key.includes(kw.toLowerCase())).slice(0, 8);
      list.innerHTML = `<div class="palette-group">${kw ? `匹配 “${kw}” · ${mm.length} 个结果` : "最近使用"}</div>` +
        mm.map((t, i) => `
          <div class="palette-item ${i === 0 ? "is-active" : ""}" data-key="${t.key}">
            ${icon(t.icon)}
            <div class="grow"><div class="tt">${t.title}</div><div class="ss">${t.desc}</div></div>
            <span class="hint">${t.cat === "dev" ? "开发与数据" : t.cat === "net" ? "网络与通信" : t.cat === "ind" ? "工业与设备" : "效率工具"}</span>
          </div>`).join("");
      bindItems();
    });
    function bindItems() {
      list.querySelectorAll(".palette-item").forEach((el) => {
        el.onclick = () => openKey(el.dataset.key);
      });
    }
    bindItems();
    input.addEventListener("keydown", (e) => {
      if (e.key === "Enter") {
        const cur = list.querySelector(".palette-item.is-active") || list.querySelector(".palette-item");
        if (cur) openKey(cur.dataset.key);
      }
      if (e.key === "Escape") scrim.remove();
      if (e.key === "ArrowDown" || e.key === "ArrowUp") {
        const items = [...list.querySelectorAll(".palette-item")];
        const idx = items.findIndex((x) => x.classList.contains("is-active"));
        const next = e.key === "ArrowDown" ? Math.min(idx + 1, items.length - 1) : Math.max(idx - 1, 0);
        items.forEach((x, i) => x.classList.toggle("is-active", i === next));
        e.preventDefault();
      }
    });
    input.focus();
    scrim.addEventListener("click", (e) => { if (e.target === scrim) scrim.remove(); });
  }

  /* ---------------- 页面辅助 ---------------- */
  function currentToolKey() {
    const p = new URLSearchParams(location.search);
    return p.get("tool") || null;
  }

  function renderHome() {
    const host = document.getElementById("homeMount");
    if (!host) return;
    const quick = ["modeling", "network", "mqtt", "sql", "crypto", "redis", "serial", "folder"].map((k) => quickCard(byKey[k])).join("");
    const groups = CATS.map((c) => {
      const items = TOOLS.filter((t) => t.cat === c.id).slice(0, 8).map(toolCard).join("");
      return `
        <section class="section">
          <div class="section-head">
            <span class="section-title">${c.name}</span>
            <span class="section-sub">${countOf(c.id)} 个工具</span>
            <a class="link" href="02-全部工具.html?cat=${c.id}">查看全部 ${icon("i-chevron-right", "sm")}</a>
          </div>
          <div class="tool-grid">${items}</div>
        </section>`;
    }).join("");
    host.innerHTML = `
      <div class="home">
        <section class="hero">
          <div class="hero-main">
            <div class="hero-eyebrow">Developer Toolbox · 三平台统一</div>
            <h1>开发者工具，一个入口就够了</h1>
            <p>数据建模、网络协议、工业设备、文本与媒体小工具，35 个工具开箱即用。窗口清晰不打折，浅色深色随系统。</p>
            <div class="hero-actions">
              <a class="btn solid" href="02-全部工具.html">${icon("i-grid", "sm")} 浏览全部工具</a>
              <a class="btn" href="05-命令面板.html">${icon("i-command", "sm")} 命令面板 <span class="kbd">Ctrl K</span></a>
            </div>
          </div>
          <div class="hero-side">
            <div class="hero-stat"><div class="v">35</div><div class="k">工具</div></div>
            <div class="hero-stat"><div class="v">4</div><div class="k">分类</div></div>
            <div class="hero-stat"><div class="v">3</div><div class="k">平台</div></div>
            <div class="hero-stat"><div class="v">11</div><div class="k">语言</div></div>
          </div>
        </section>

        <section class="section">
          <div class="section-head">
            <span class="section-title">快捷入口</span>
            <span class="section-sub">可自定义，最多 8 个</span>
            <a class="link" href="07-快捷入口管理.html">管理快捷入口 ${icon("i-chevron-right", "sm")}</a>
          </div>
          <div class="quick-grid">${quick}</div>
        </section>

        ${groups}
      </div>`;
  }

  function renderAllTools() {
    const host = document.getElementById("allMount");
    if (!host) return;
    const p = new URLSearchParams(location.search);
    const cat = p.get("cat") || "all";
    const filters = [{ id: "all", name: "全部", icon: "i-grid" }, ...CATS].map((c) => `
      <a class="filter ${cat === c.id ? "is-active" : ""}" href="02-全部工具.html${c.id === "all" ? "" : "?cat=" + c.id}">
        ${icon(c.icon, "sm")} ${c.id === "all" ? "全部工具" : c.name}
        <span class="chip" style="background:transparent;padding:0;color:inherit;opacity:.7">${c.id === "all" ? TOOLS.length : countOf(c.id)}</span>
      </a>`).join("");
    const items = (cat === "all" ? TOOLS : TOOLS.filter((t) => t.cat === cat));
    host.innerHTML = `
      <div class="home">
        <div class="section-head" style="margin-bottom:0">
          <span class="section-title">全部工具</span>
          <span class="section-sub">${items.length} 个</span>
          <span class="spacer"></span>
          <a class="link" href="01-工作台首页.html">${icon("i-home", "sm")} 返回工作台</a>
        </div>
        <div class="filters">${filters}</div>
        <div class="tool-grid">${items.map(toolCard).join("")}</div>
        <div class="empty">
          ${icon("i-search")}
          <div class="t">没有找到需要的工具？</div>
          <div class="s">试试命令面板，输入关键字即可直达；也欢迎在反馈中告诉我们你还缺什么工具。</div>
          <a class="btn" href="05-命令面板.html">${icon("i-command", "sm")} 打开命令面板</a>
        </div>
      </div>`;
  }

  /* ---------------- 导出 ---------------- */
  window.XCoder = {
    ICONS, CATS, TOOLS, byKey, countOf,
    icon, toolCard, quickCard, chrome, paletteMarkup, bindPalette,
    initTheme, setTheme, previewTheme, applyTheme, currentTheme, THEME_LABEL,
    protoBar, setZoom, renderHome, renderAllTools, currentToolKey,
  };

  // 注入图标 sprite
  document.addEventListener("DOMContentLoaded", () => {
    if (!document.getElementById("xc-sprite")) {
      const holder = document.createElement("div");
      holder.id = "xc-sprite";
      holder.style.display = "none";
      holder.innerHTML = `<svg xmlns="http://www.w3.org/2000/svg" aria-hidden="true">${ICONS}</svg>`;
      document.body.prepend(holder);
    }
    if (document.body.dataset.autotheme !== "off") initTheme();
  });
})();
