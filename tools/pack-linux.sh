#!/usr/bin/env bash
# 码神工具 Linux 打包脚本：自包含发布 + tar.gz（可扩展 AppImage / deb / rpm）
#
# 用法（在 Linux 上运行）：
#   ./tools/pack-linux.sh                 # 默认 linux-x64
#   ./tools/pack-linux.sh linux-arm64
#   ./tools/pack-linux.sh loongarch64     # 需自带 Loongnix .NET 运行时
#
# 产物：Bin/Release/XCoder-{版本}-{RID}.tar.gz
set -euo pipefail

RID="${1:-linux-x64}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT="$ROOT/XCoder.App/XCoder.App.csproj"
PUBLISH_DIR="$ROOT/Bin/Release/$RID"
RELEASE_DIR="$ROOT/Bin/Release"

if [ ! -f "$PROJECT" ]; then
  echo "找不到工程：$PROJECT" >&2
  exit 1
fi

VERSION="$(dotnet msbuild "$PROJECT" -getProperty:Version | tr -d '[:space:]')"
[ -z "$VERSION" ] && VERSION="0.0.0.0"
echo "版本：$VERSION  RID：$RID"

rm -rf "$PUBLISH_DIR"
dotnet publish "$PROJECT" -c Release -r "$RID" --self-contained true \
  -p:DebugType=none -o "$PUBLISH_DIR"

if [ ! -f "$PUBLISH_DIR/XCoder" ]; then
  echo "发布产物缺少 XCoder：$PUBLISH_DIR" >&2
  exit 1
fi

chmod +x "$PUBLISH_DIR/XCoder"

cat > "$PUBLISH_DIR/README.txt" <<'EOF'
码神工具（Linux 自包含版）

1. 运行 ./XCoder 启动，无需安装 .NET 运行时。
2. 串口需将用户加入 dialout 组：sudo usermod -aG dialout $USER（重新登录生效）。
3. 网卡配置依赖 NetworkManager（nmcli）；无 NetworkManager 时该功能只读。
4. CAN 需先启用 SocketCAN：sudo ip link set can0 type can bitrate 500000 up
5. 配置与日志：~/.config/XCoder（可在设置中心打开）。
EOF

mkdir -p "$RELEASE_DIR"
ARCHIVE="$RELEASE_DIR/XCoder-$VERSION-$RID.tar.gz"
rm -f "$ARCHIVE"
tar -czf "$ARCHIVE" -C "$PUBLISH_DIR" .
echo "打包完成：$ARCHIVE（$(du -h "$ARCHIVE" | cut -f1)）"

if [ -n "${MAKE_APPIMAGE:-}" ]; then
  # AppImage：依赖 linuxdeploy（https://github.com/linuxdeploy/linuxdeploy）
  if command -v linuxdeploy >/dev/null 2>&1; then
    echo "生成 AppImage…"
    linuxdeploy --appdir "$PUBLISH_DIR/AppDir" --executable "$PUBLISH_DIR/XCoder" \
      --desktop-file "$ROOT/tools/xcoder.desktop" --icon-file "$ROOT/XCoder.App/Assets/leaf.png" \
      --output appimage
    mv ./*.AppImage "$RELEASE_DIR/" 2>/dev/null || true
    echo "AppImage 完成：$(ls "$RELEASE_DIR"/*.AppImage 2>/dev/null || echo '未生成')"
  else
    echo "提示：未找到 linuxdeploy，跳过 AppImage。"
  fi
fi

if [ -n "${MAKE_PACKAGES:-}" ]; then
  # deb/rpm：依赖 fpm（gem install fpm）
  if command -v fpm >/dev/null 2>&1; then
    echo "生成 deb/rpm…"
    fpm -s dir -t deb -n xcoder -v "$VERSION" --prefix /opt/xcoder \
      -d libx11-6 -d libice6 -d libsm6 -d libfontconfig1 \
      --description "码神工具（NewLife.XCoder）" "$PUBLISH_DIR"
    fpm -s dir -t rpm -n xcoder -v "$VERSION" --prefix /opt/xcoder \
      --description "码神工具（NewLife.XCoder）" "$PUBLISH_DIR"
    mv ./*.deb ./*.rpm "$RELEASE_DIR/" 2>/dev/null || true
    echo "deb/rpm 完成：$(ls "$RELEASE_DIR"/*.deb "$RELEASE_DIR"/*.rpm 2>/dev/null | wc -l) 个文件"
  else
    echo "提示：未找到 fpm，跳过 deb/rpm。安装：gem install fpm"
  fi
fi

