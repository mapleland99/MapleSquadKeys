#!/bin/bash
# 메랜99 단축키 (macOS) 빌드 — 맥에서 실행 (GitHub Actions 의 macos 러너도 이걸 씀)
#   결과: mac/build/메랜99 단축키.app , mac/build/Meran99Keys-<버전>.dmg
#   Xcode(또는 Command Line Tools)만 있으면 됨. 애플 개발자 서명 없이 임시 서명(ad-hoc)으로 만든다.
set -euo pipefail
cd "$(dirname "$0")"
VER=$(head -1 VERSION | tr -d '[:space:]')
APP="build/메랜99 단축키.app"
rm -rf build && mkdir -p build "$APP/Contents/MacOS" "$APP/Contents/Resources"

# 인텔·애플 실리콘 둘 다 (유니버설)
for arch in arm64 x86_64; do
  swiftc -O -target ${arch}-apple-macos11.0 Sources/*.swift -o build/MapleSquadKeys-$arch \
    -framework AppKit -framework AVFoundation -framework ApplicationServices
done
lipo -create -output "$APP/Contents/MacOS/MapleSquadKeys" build/MapleSquadKeys-arm64 build/MapleSquadKeys-x86_64

sed "s/__VERSION__/$VER/g" Info.plist > "$APP/Contents/Info.plist"

# 아이콘: mac/icon.png 가 있으면 그것, 없으면 저장소 맨 위 icon.ico(윈도우 판 아이콘)를 PNG 로 바꿔서 → AppIcon.icns
ICON=icon.png
if [ ! -f "$ICON" ]; then ICON=build/icon.png; sips -s format png ../icon.ico --out "$ICON" >/dev/null; fi
ICONSET=build/AppIcon.iconset; mkdir -p $ICONSET
for s in 16 32 128 256 512; do
  sips -z $s $s "$ICON" --out $ICONSET/icon_${s}x${s}.png >/dev/null
  sips -z $((s*2)) $((s*2)) "$ICON" --out $ICONSET/icon_${s}x${s}@2x.png >/dev/null
done
iconutil -c icns $ICONSET -o "$APP/Contents/Resources/AppIcon.icns"

# 임시 서명 (애플 실리콘은 서명 없는 실행 파일을 못 돌림)
codesign --force --deep --sign - "$APP"

# dmg: 앱 + ‘응용 프로그램’ 바로가기 (끌어다 놓아 설치)
STAGE=build/dmg; mkdir -p $STAGE
cp -R "$APP" $STAGE/
ln -s /Applications $STAGE/Applications
hdiutil create -volname "메랜99 단축키" -srcfolder $STAGE -ov -format UDZO "build/Meran99Keys-$VER.dmg"
echo "완료: build/Meran99Keys-$VER.dmg"
