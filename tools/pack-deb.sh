#!/usr/bin/env bash
# 用 dpkg-deb 从已发布产物生成 deb 包（不需要 fpm / 联网）
#
# 用法（Linux 上运行）：
#   bash tools/pack-deb.sh              # 打包 linux-x64 产物
#   bash tools/pack-deb.sh linux-arm64
#   SKIP_PUBLISH=1 VERSION=1.2.3 bash tools/pack-deb.sh   # 复用已有产物
#
# 产物：Bin/Release/xcoder_{版本}_{amd64|arm64}.deb
# 安装后：/opt/xcoder/XCoder，命令 xcoder，菜单项「码神工具」
set -euo pipefail

RID="${1:-linux-x64}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT="$ROOT/XCoder.App/XCoder.App.csproj"
PUBLISH_DIR="$ROOT/Bin/Release/$RID"
RELEASE_DIR="$ROOT/Bin/Release"

if ! command -v dpkg-deb >/dev/null 2>&1; then
    echo "未找到 dpkg-deb，请先安装：sudo apt-get install -y dpkg-dev" >&2
    exit 2
fi

case "$RID" in
    linux-x64) DEB_ARCH=amd64 ;;
    linux-arm64) DEB_ARCH=arm64 ;;
    linux-loongarch64) DEB_ARCH=loongarch64 ;;
    *) DEB_ARCH=amd64 ;;
esac

if [ -z "${VERSION:-}" ] && command -v dotnet >/dev/null 2>&1; then
    VERSION="$(dotnet msbuild "$PROJECT" -getProperty:Version | tr -d '[:space:]')"
fi
[ -z "${VERSION:-}" ] && VERSION="0.0.0.0"
echo "版本：$VERSION  RID：$RID  架构：$DEB_ARCH"

if [ -z "${SKIP_PUBLISH:-}" ]; then
    rm -rf "$PUBLISH_DIR"
    dotnet publish "$PROJECT" -c Release -r "$RID" --self-contained true \
        -p:DebugType=none -o "$PUBLISH_DIR"
else
    echo "已跳过发布，复用：$PUBLISH_DIR"
fi

if [ ! -f "$PUBLISH_DIR/XCoder" ]; then
    echo "发布产物缺少 XCoder：$PUBLISH_DIR" >&2
    exit 1
fi

STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT

mkdir -p "$STAGE/DEBIAN" \
         "$STAGE/opt/xcoder" \
         "$STAGE/usr/bin" \
         "$STAGE/usr/share/applications" \
         "$STAGE/usr/share/icons/hicolor/256x256/apps"

cp -a "$PUBLISH_DIR/." "$STAGE/opt/xcoder/"
chmod +x "$STAGE/opt/xcoder/XCoder"
ln -sf /opt/xcoder/XCoder "$STAGE/usr/bin/xcoder"
cp "$ROOT/tools/xcoder.desktop" "$STAGE/usr/share/applications/xcoder.desktop"
[ -f "$ROOT/XCoder.App/Assets/leaf.png" ] && \
    cp "$ROOT/XCoder.App/Assets/leaf.png" "$STAGE/usr/share/icons/hicolor/256x256/apps/xcoder.png"

SIZE_KB="$(du -sk "$STAGE/opt/xcoder" | cut -f1)"

cat > "$STAGE/DEBIAN/control" <<EOF
Package: xcoder
Version: $VERSION
Section: utils
Priority: optional
Architecture: $DEB_ARCH
Installed-Size: $SIZE_KB
Depends: libx11-6, libice6, libsm6, libfontconfig1
Maintainer: NewLife <nnhy@newlifex.com>
Homepage: https://github.com/NewLifeX/NewLife.XCoder
Description: 码神工具（XCoder）
 集数据建模、网络调试、工业总线、效率工具于一体的跨平台桌面工具箱。
 自包含 .NET 运行时，安装即可运行；串口功能需将用户加入 dialout 组。
EOF

mkdir -p "$RELEASE_DIR"
DEB="$RELEASE_DIR/xcoder_${VERSION}_${DEB_ARCH}.deb"
rm -f "$DEB"
dpkg-deb --build --root-owner-group "$STAGE" "$DEB" >/dev/null

echo "打包完成：${DEB}（$(du -h "$DEB" | cut -f1)）"
echo ""
echo "=== 结构校验 ==="
dpkg-deb --info "$DEB" | sed -n '1,12p'
echo "--- 关键文件 ---"
dpkg-deb --contents "$DEB" | grep -E "opt/xcoder/XCoder$|usr/bin/xcoder|\.desktop|\.png" | head -6
