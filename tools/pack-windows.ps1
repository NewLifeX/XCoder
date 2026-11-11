# 码神工具 Windows 打包脚本：自包含发布 + 压缩包
#
# 用法：
#   pwsh -File tools/pack-windows.ps1                    # 默认 win-x64
#   pwsh -File tools/pack-windows.ps1 -Runtime win-arm64
#   pwsh -File tools/pack-windows.ps1 -SkipPublish       # 复用已有产物，只打包
#
# 产物：Bin/Release/XCoder-{版本}-{RID}.zip

param(
    [string]$Runtime = "win-x64",
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "XCoder.App/XCoder.App.csproj"
$publishDir = Join-Path $root "Bin/Release/$Runtime"
$releaseDir = Join-Path $root "Bin/Release"

if (-not (Test-Path $project)) {
    Write-Error "找不到工程：$project"
    exit 1
}

# 版本号取自工程属性，保证与 exe 一致
$version = (& dotnet msbuild $project -getProperty:Version).Trim()
if ([string]::IsNullOrWhiteSpace($version)) { $version = "0.0.0.0" }
Write-Host "版本：$version  RID：$Runtime"

if (-not $SkipPublish) {
    if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }

    Write-Host "开始发布（自包含）…"
    & dotnet publish $project -c Release -r $Runtime --self-contained true `
        -p:PublishSingleFile=false -p:DebugType=none -o $publishDir

    if ($LASTEXITCODE -ne 0) {
        Write-Error "发布失败，退出码 $LASTEXITCODE"
        exit $LASTEXITCODE
    }
}

$exe = Join-Path $publishDir "XCoder.exe"
if (-not (Test-Path $exe)) {
    Write-Error "发布产物缺少 XCoder.exe：$publishDir"
    exit 1
}

# 附带说明文件，方便解压即用
$readme = Join-Path $publishDir "使用说明.txt"
@(
    "码神工具 $version（$Runtime）",
    "",
    "1. 双击 XCoder.exe 启动，无需安装 .NET 运行时。",
    "2. 配置与日志目录：%AppData%\NewLife\XCoder（可在设置中心打开）。",
    "3. 关闭窗口会收进托盘，从托盘菜单退出。",
    "4. 遇到界面异常，可删除配置目录下的 ui.theme 恢复默认主题。"
) | Set-Content -Path $readme -Encoding UTF8

New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null
$zip = Join-Path $releaseDir "XCoder-$version-$Runtime.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }

Write-Host "开始压缩…"
Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zip -CompressionLevel Optimal

$size = (Get-Item $zip).Length / 1MB
Write-Host ("打包完成：{0}（{1:N1} MB）" -f $zip, $size)
exit 0
