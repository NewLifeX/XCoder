# 码神工具一键验证：确认环境就绪 → 编译 → 单元测试 → 全量 UI 冒烟
#
# 用法：
#   pwsh -File tools/verify.ps1                 # 完整验证
#   pwsh -File tools/verify.ps1 -SkipSmoke      # 跳过 UI 冒烟（较慢）
#
# 退出码：0 全部通过；1 有失败；2 环境未就绪（.NET 10 运行时缺失，通常是 VS 升级未完成）

param(
    [switch]$SkipSmoke,
    [string]$RuntimeVersion = "10."
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $root "码神工具.slnx"
$appProject = Join-Path $root "XCoder.App/XCoder.App.csproj"
$testProject = Join-Path $root "Tests/XCoder.App.Tests/XCoder.App.Tests.csproj"
$uiTestProject = Join-Path $root "Tests/XCoder.App.UiTests/XCoder.App.UiTests.csproj"

function Write-Section([string]$text) {
    Write-Host ""
    Write-Host ("=== " + $text + " ===") -ForegroundColor Cyan
}

# 1. 环境检查：.NET 10 运行时必须在位，否则 build/test 都会直接失败
Write-Section "环境检查"
$runtimes = & dotnet --list-runtimes 2>&1
$hasRuntime = $runtimes | Where-Object { $_ -match "Microsoft.NETCore.App $RuntimeVersion" }
if (-not $hasRuntime) {
    Write-Host "未检测到 Microsoft.NETCore.App $RuntimeVersion 运行时。" -ForegroundColor Yellow
    Write-Host "通常说明 Visual Studio 正在升级或刚被中断：请等升级完成（或重启）后重跑本脚本。" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "当前已安装："
    $runtimes | Where-Object { $_ -match "Microsoft.NETCore.App" } | ForEach-Object { Write-Host ("  " + $_) }
    exit 2
}
Write-Host ("运行时就绪：" + ($hasRuntime -join "; ")) -ForegroundColor Green

# 2. 编译
Write-Section "编译（Release）"
& dotnet build $appProject -c Release --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "编译失败" -ForegroundColor Red
    exit 1
}

# 3. 单元测试
Write-Section "单元测试"
& dotnet test $testProject -c Release --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "单元测试未通过" -ForegroundColor Red
    exit 1
}

# 3b. 无头 UI 测试（进程内构造全部工具视图与外壳，比冒烟更早暴露 XAML 问题）
Write-Section "无头 UI 测试"
& dotnet test $uiTestProject -c Release --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "无头 UI 测试未通过" -ForegroundColor Red
    exit 1
}

# 4. UI 冒烟（逐个工具打开窗口并校验标题）
if (-not $SkipSmoke) {
    Write-Section "UI 冒烟"
    & pwsh -NoProfile -File (Join-Path $root "tools/smoke-tools.ps1")
    if ($LASTEXITCODE -ne 0) {
        Write-Host "UI 冒烟未通过" -ForegroundColor Red
        exit 1
    }
}
else {
    Write-Host "已跳过 UI 冒烟" -ForegroundColor Yellow
}

# 5. 汇总
Write-Section "验证结果"
Write-Host "编译：通过" -ForegroundColor Green
Write-Host "单元测试：通过" -ForegroundColor Green
Write-Host "无头 UI 测试：通过" -ForegroundColor Green
if (-not $SkipSmoke) { Write-Host "UI 冒烟：通过" -ForegroundColor Green }
exit 0
