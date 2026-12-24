#!/bin/bash
# shoot.sh çıktı "seçenek" [aşama|sahneler ...] : sahneleri çeker. ONIZ=1 ise sahne başına birkaç kare
cd /d/Unity/Projects/_teaser; out=$1; opt=$2; shift 2; G="/c/Users/anili/OneDrive/Desktop/ma 3.5/build_unity/MysticAbyssIII/MysticAbyssIII.exe"; W=${WID:-1920}; H=${HEI:-1080}; i=0
for a in "$@"; do i=$((i+1)); timeout ${SURE:-100} "$G" -screen-fullscreen 0 -screen-width $W -screen-height $H -logFile "D:\\Unity\\Projects\\_teaser\\log_$i.txt" --stage=${a%%|*} --auto=trailer --shots=${a##*|} --fps=${FPS:-60} $opt --cfg=lines:540,view:6,tree:120,grassd:110,rt:3,hints:0,bright:1.25 "--out=D:\\Unity\\Projects\\_teaser\\$out" >/dev/null 2>&1 & done; wait
grep -ah "Exception" -A3 log_*.txt | head -12; grep -ah "test\] sahne" log_*.txt | tr '\n' ' '
