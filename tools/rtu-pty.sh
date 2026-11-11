#!/usr/bin/env bash
# 制造一对互连的虚拟串口，供 Modbus RTU / 串口工具做主从回环联调
# 用法：bash tools/rtu-pty.sh [主站端口] [从站端口]
# 依赖：socat（apt-get install -y socat）
set -u

MASTER=${1:-/tmp/ttyV0}
SLAVE=${2:-/tmp/ttyV1}

if ! command -v socat >/dev/null 2>&1; then
    echo "未安装 socat，请先执行：sudo apt-get install -y socat"
    exit 2
fi

pkill -f "socat.*${MASTER}" >/dev/null 2>&1 || true
rm -f "$MASTER" "$SLAVE"

nohup setsid socat -d -d "pty,raw,echo=0,link=$MASTER" "pty,raw,echo=0,link=$SLAVE" >/tmp/socat-rtu.log 2>&1 < /dev/null &

for _ in $(seq 1 25); do
    [ -e "$MASTER" ] && [ -e "$SLAVE" ] && break
    sleep 0.2
done

if [ -e "$MASTER" ] && [ -e "$SLAVE" ]; then
    echo "虚拟串口就绪：$MASTER <-> $SLAVE"
    echo "export XCODER_RTU_MASTER=$MASTER"
    echo "export XCODER_RTU_SLAVE=$SLAVE"
    exit 0
fi

echo "创建虚拟串口失败，socat 日志："
cat /tmp/socat-rtu.log
exit 1
