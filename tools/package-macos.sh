#!/bin/bash
# 码神工具 macOS 打包脚本：发布自包含 .app + DMG
# 用法：bash build/package-macos.sh [版本号]
set -euo pipefail

VERSION="${1:-0.5.0}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PROJ="$ROOT/XCoder.App/XCoder.App.csproj"
OUT="$ROOT/XCoder.App/obj/publish/osx-arm64"
APP="$ROOT/dist/XCoder.app"
ICON="$ROOT/XCoder.App/Assets/XCoder.icns"

if [ "$(uname -m)" != "arm64" ]; then
  echo "当前脚本仅支持 Apple Silicon（arm64）构建" >&2
  exit 1
fi

rm -rf "$OUT" "$APP" "$ROOT/dist/XCoder-arm64.dmg"
dotnet publish "$PROJ" -c Release -r osx-arm64 --self-contained true -p:UseAppHost=true -o "$OUT"

mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp -R "$OUT"/* "$APP/Contents/MacOS/"
mv "$APP/Contents/MacOS/XCoder.App" "$APP/Contents/MacOS/XCoder" 2>/dev/null || true
[ -f "$ICON" ] && cp "$ICON" "$APP/Contents/Resources/XCoder.icns"
rm -rf "$APP/Contents/MacOS/Config" "$APP/Contents/MacOS/Log" "$APP/Contents/MacOS/Data"

cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>XCoder</string>
  <key>CFBundleDisplayName</key><string>码神工具</string>
  <key>CFBundleIdentifier</key><string>com.newlifex.xcoder</string>
  <key>CFBundleExecutable</key><string>XCoder</string>
  <key>CFBundleIconFile</key><string>XCoder</string>
  <key>CFBundleShortVersionString</key><string>${VERSION}</string>
  <key>CFBundleVersion</key><string>1</string>
  <key>LSMinimumSystemVersion</key><string>13.0</string>
  <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
PLIST

codesign --force --deep --sign - "$APP"
hdiutil create -volname "XCoder" -srcfolder "$APP" -ov -format UDZO "$ROOT/dist/XCoder-arm64.dmg"
echo "完成：$ROOT/dist/XCoder-arm64.dmg"
