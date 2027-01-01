# 码神工具 UI 冒烟脚本：逐个打开工具窗口，校验主窗口标题是否切换到对应工具
#
# 用法：
#   pwsh -File tools/smoke-tools.ps1                     # 全量冒烟
#   pwsh -File tools/smoke-tools.ps1 -Keys sql,can       # 只冒烟部分工具
#   pwsh -File tools/smoke-tools.ps1 -Exe "C:\X\NewLife.XCoder\Bin\XCoder\XCoder.exe"
#
# 退出码：0 全部通过；1 存在失败项。CI 与本地回归均可用。

param(
    [string]$Exe = "",
    [string[]]$Keys = @(),
    [int]$TimeoutSeconds = 12
)

$ErrorActionPreference = "Stop"

# 默认图标与 key 列表：与 XCoder.App/Shell/ToolRegistry.cs 的注册顺序保持一致
$allKeys = @(
    "modeling", "sync", "sql", "api", "discover", "redis", "regex", "crypto", "symmetric", "md5", "filecode",
    "network", "message", "mqtt", "ssh", "modbustcp", "modbusrtu", "serial", "voicecast",
    "can", "dbc", "mbmaster", "mbslave", "io", "usb", "audio", "ip",
    "icon", "folder", "coord", "gps", "map", "backup", "speech", "mel",
    "settings", "platform"
)

# -File 方式传参时逗号列表会被当成单个字符串，这里兼容 "sql,can" 写法
if ($Keys.Count -eq 1 -and $Keys[0] -like "*,*") { $Keys = $Keys[0].Split(",") }

if ($Keys.Count -gt 0) { $allKeys = $Keys }

if ([string]::IsNullOrWhiteSpace($Exe)) {
    $root = Split-Path -Parent $PSScriptRoot
    $Exe = Join-Path $root "Bin/XCoder/XCoder.exe"
}

if (-not (Test-Path $Exe)) {
    Write-Error "找不到可执行文件：${Exe}（请先 dotnet build）"
    exit 1
}

$results = @()

foreach ($key in $allKeys) {
    Get-Process XCoder -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 400

    Start-Process -FilePath $Exe -ArgumentList "--open=$key" | Out-Null

    $title = ""
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 500
        $proc = Get-Process XCoder -ErrorAction SilentlyContinue | Select-Object -First 1
        if ($proc) {
            $title = $proc.MainWindowTitle
            if ($title -and $title -ne "码神工具") { break }
        }
    }

    $ok = $title -and $title -ne "码神工具"
    $results += [pscustomobject]@{ Key = $key; Ok = $ok; Title = $title }
    $flag = if ($ok) { "PASS" } else { "FAIL" }
    Write-Host ("[{0}] {1,-12} {2}" -f $flag, $key, $title)
}

Get-Process XCoder -ErrorAction SilentlyContinue | Stop-Process -Force

$failed = $results | Where-Object { -not $_.Ok }
Write-Host ""
Write-Host ("冒烟完成：通过 {0}/{1}" -f ($results.Count - $failed.Count), $results.Count)

if ($failed) {
    Write-Host "失败项："
    $failed | ForEach-Object { Write-Host ("  - {0}（标题：{1}）" -f $_.Key, $_.Title) }
    exit 1
}

exit 0
