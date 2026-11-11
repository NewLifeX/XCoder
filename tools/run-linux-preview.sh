#!/bin/bash
# 在 Linux 上验证「已发布的产物能否真正启动」
#
# 用法：
#   bash tools/run-linux-preview.sh                    # 默认检查 Bin/Release/linux-x64
#   bash tools/run-linux-preview.sh <产物目录>
#
# 说明：
#   - 有图形环境（DISPLAY 非空）时直接启动；否则尝试用 xvfb-run 起虚拟显示（仅验证可启动）
#   - 启动前先检查 Avalonia 依赖的系统库，缺库时给出 apt 安装命令并退出
#   - 5 秒后进程仍存活即视为启动成功（随后自动结束），失败时打印运行日志

set -u

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DIR="${1:-$ROOT/Bin/Release/linux-x64}"
EXE="$DIR/XCoder"

if [ ! -x "$EXE" ]; then
    echo "未找到可执行文件：$EXE" >&2
    echo "请先发布：dotnet publish XCoder.App/XCoder.App.csproj -c Release -r linux-x64 --self-contained -o $DIR" >&2
    exit 1
fi

echo "产物目录：$DIR"

# 依赖检查：Avalonia X11 后端需要 ICE/SM/X11/fontconfig
MISSING=""
for lib in libICE.so.6 libSM.so.6 libX11.so.6 libfontconfig.so.1; do
    if ! ldconfig -p 2>/dev/null | grep -q "$lib"; then
        MISSING="$MISSING $lib"
    fi
done

if [ -n "$MISSING" ]; then
    echo "缺少系统库：$MISSING" >&2
    echo "请安装：sudo apt-get install -y libice6 libsm6 libx11-6 libfontconfig1" >&2
    exit 2
fi

LOG="$(mktemp)"
runner=""
if [ -z "${DISPLAY:-}" ]; then
    if command -v xvfb-run >/dev/null 2>&1; then
        runner="xvfb-run -a"
        echo "未检测到 DISPLAY，改用 xvfb-run 虚拟显示验证"
    else
        echo "当前无图形环境，且未安装 xvfb：sudo apt-get install -y xvfb" >&2
        exit 3
    fi
fi

$runner "$EXE" >"$LOG" 2>&1 &
PID=$!
sleep 5

if kill -0 "$PID" 2>/dev/null; then
    echo "启动成功：进程 $PID 仍在运行（视为可通过）"
    kill "$PID" 2>/dev/null || true
    wait "$PID" 2>/dev/null || true
    echo "运行日志（前 10 行）："
    head -10 "$LOG"
    rm -f "$LOG"
    exit 0
fi

echo "启动失败，进程已退出。运行日志：" >&2
tail -30 "$LOG" >&2
rm -f "$LOG"
exit 4
