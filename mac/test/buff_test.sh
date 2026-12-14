#!/bin/bash
# 버프 키 시험 (GitHub Actions 맥): 버프 설정 넣고 → 손쉬운 사용 권한 주고 → 앱 켜고 → A 키 누르기 → 작은 창 화면 캡처
# GitHub 맥 러너는 SIP 가 꺼져 있어 TCC.db 에 권한을 직접 넣을 수 있음 (실제 사용자 맥에서는 사용자가 설정에서 켬)
set -x
APPDIR="/tmp/메랜99 단축키.app"
SUP="$HOME/Library/Application Support/MapleSquad"
mkdir -p "$SUP" shots
pkill -f MapleSquadKeys || true
cat > "$SUP/buffs.json" <<'J'
{"enabled":true,"gameOnly":false,"partyView":false,"opacity":95,"x":-1,"y":-1,
 "buffs":[{"name":"시험 버프","seconds":30,"key":"A","warn":10,"share":false,"icon":3121002,"cooldown":0,"mute":false},
          {"name":"쿨타임 버프","seconds":5,"key":"S","warn":0,"share":false,"icon":4221006,"cooldown":20,"mute":true}]}
J
swiftc -O mac/test/keypress.swift -o /tmp/keypress
DB="/Library/Application Support/com.apple.TCC/TCC.db"
for c in com.meran99.keys; do
  sudo sqlite3 "$DB" "INSERT OR REPLACE INTO access (service,client,client_type,auth_value,auth_reason,auth_version,flags) VALUES ('kTCCServiceAccessibility','$c',0,2,4,1,0);"
done
for p in /tmp/keypress; do
  for s in kTCCServiceAccessibility kTCCServicePostEvent; do
    sudo sqlite3 "$DB" "INSERT OR REPLACE INTO access (service,client,client_type,auth_value,auth_reason,auth_version,flags) VALUES ('$s','$p',1,2,4,1,0);"
  done
done
sudo killall tccd || true
sleep 2
open "$APPDIR"
sleep 8
pgrep -fl MapleSquadKeys
screencapture -x shots/3-before-key.png || true
/tmp/keypress 0                      # A → ‘시험 버프’ (30초)
sleep 0.4
/tmp/keypress 1                      # S → ‘쿨타임 버프’ (5초 + 쿨 20초)
sleep 1.5
screencapture -x shots/4-after-A.png || true
sleep 6
screencapture -x shots/5-after-6s.png || true
log show --last 1m --predicate 'process == "MapleSquadKeys"' --style compact | tail -30 || true
