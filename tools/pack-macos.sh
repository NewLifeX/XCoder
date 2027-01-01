#!/usr/bin/env bash
# 码神工具 macOS 打包脚本：自包含发布 + .app 结构 + zip
#
# 用法（在 macOS 上运行）：
#   ./tools/pack-macos.sh                      # 默认 osx-arm64
#   ./tools/pack-macos.sh osx-x64
#   CODESIGN_ID="Developer ID Application: xxx" ./tools/pack-macos.sh
#
# 产物：Bin/Release/XCoder-{版本}-{RID}.app.zip
set -euo pipefail

RID="${1:-osx-arm64}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT="$ROOT/XCoder.App/XCoder.App.csproj"
APP_NAME="XCoder"
PUBLISH_DIR="$ROOT/Bin/Release/$RID"
RELEASE_DIR="$ROOT/Bin/Release"
APP_DIR="$PUBLISH_DIR/$APP_NAME.app"

if [ ! -f "$PROJECT" ]; then
  echo "找不到工程：$PROJECT" >&2
  exit 1
fi

if [ -z "${VERSION:-}" ] && command -v dotnet >/dev/null 2>&1; then
  VERSION="$(dotnet msbuild "$PROJECT" -getProperty:Version | tr -d '[:space:]')"
fi
[ -z "${VERSION:-}" ] && VERSION="0.0.0.0"
echo "版本：$VERSION  RID：$RID"

rm -rf "$PUBLISH_DIR"
dotnet publish "$PROJECT" -c Release -r "$RID" --self-contained true \
  -p:DebugType=none -p:Version="$VERSION" -o "$APP_DIR/Contents/MacOS"

if [ ! -f "$APP_DIR/Contents/MacOS/XCoder" ]; then
  echo "发布产物缺少可执行文件：$APP_DIR/Contents/MacOS" >&2
  exit 1
fi

chmod +x "$APP_DIR/Contents/MacOS/XCoder"

mkdir -p "$APP_DIR/Contents/Resources"
cat > "$APP_DIR/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>$APP_NAME</string>
  <key>CFBundleDisplayName</key><string>码神工具</string>
  <key>CFBundleIdentifier</key><string>com.newlifex.xcoder</string>
  <key>CFBundleVersion</key><string>$VERSION</string>
  <key>CFBundleShortVersionString</key><string>$VERSION</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleExecutable</key><string>XCoder</string>
  <key>NSHighResolutionCapable</key><true/>
  <key>LSMinimumSystemVersion</key><string>11.0</string>
</dict>
</plist>
EOF

if [ -n "${CODESIGN_ID:-}" ]; then
  echo "签名：$CODESIGN_ID"
  codesign --force --deep --options runtime --sign "$CODESIGN_ID" "$APP_DIR"
else
  echo "提示：未设置 CODESIGN_ID，跳过签名（本机自用可运行，分发前需签名并公证）。"
fi

mkdir -p "$RELEASE_DIR"
ARCHIVE="$RELEASE_DIR/XCoder-$VERSION-$RID.app.zip"
rm -f "$ARCHIVE"
ditto -c -k --sequesterRsrc --keepParent "$APP_DIR" "$ARCHIVE"
echo "打包完成：${ARCHIVE}（$(du -h "$ARCHIVE" | cut -f1)）"

if [ -n "${MAKE_DMG:-}" ]; then
  # DMG：hdiutil 系统自带；分发前还需 codesign + notarytool 公证
  DMG="$RELEASE_DIR/XCoder-$VERSION-$RID.dmg"
  rm -f "$DMG"
  echo "生成 DMG…"
  hdiutil create -volname "XCoder" -srcfolder "$APP_DIR" -ov -format UDZO "$DMG"
  echo "DMG 完成：${DMG}（$(du -h "$DMG" | cut -f1)）"

  if [ -n "${CODESIGN_ID:-}" ]; then
    codesign --force --sign "$CODESIGN_ID" "$DMG"
    echo "DMG 已签名；公证需执行：xcrun notarytool submit \"$DMG\" --keychain-profile <profile> --wait"
  fi
fi
