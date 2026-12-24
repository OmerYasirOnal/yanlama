#!/bin/zsh
# Bu çalışma kopyasının Unity'sini açar ve kapatır. Bütün kopyalar birlikte en çok YANLAMA_UNITY (2) Unity açar, sıra doluysa bekler.
#   unity.sh ac      açar, hazır olunca döner      unity.sh kapat   kapatır, sırayı bırakır      unity.sh durum   kim açık
P=${0:A:h:h}; L=$(cd $P && cd "$(git rev-parse --git-common-dir)" && pwd)/yanlama-kilit; N=${YANLAMA_UNITY:-2}; mkdir -p $L
V=$(sed -n 's/^m_EditorVersion: //p' $P/ProjectSettings/ProjectVersion.txt); U=/Applications/Unity/Hub/Editor/$V/Unity.app/Contents/MacOS/Unity
canli() { [ -n "$1" ] && kill -0 $1 2>/dev/null }
temizle() { for d in $L/unity-*(N/); do local p=$(cat $d/pid 2>/dev/null); if [ -n "$p" ]; then canli $p || rm -r $d; elif [ -n "$(find $d -maxdepth 0 -mmin +2)" ]; then rm -r $d; fi; done }
benim() { for d in $L/unity-*(N/); do [ "$(cat $d/yer 2>/dev/null)" = "$P" ] && { echo $d; return 0 }; done; return 1 }
case $1 in
 ac) temizle; if d=$(benim); then echo "zaten açık, pid $(cat $d/pid)"; exit 0; fi
  t0=$SECONDS; while true; do temizle; for i in {1..$N}; do if mkdir $L/unity-$i 2>/dev/null; then d=$L/unity-$i; break 2; fi; done
    [ $((SECONDS-t0)) -gt ${2:-540} ] && { echo "SIRA DOLU, sonra yeniden dene"; $0 durum; exit 1 }; sleep 3; done
  echo $P > $d/yer; mkdir -p $P/Logs; nohup $U -batchmode -projectPath $P -logFile $P/Logs/editor.log >/dev/null 2>&1 & echo $! > $d/pid
  unity status --until-ready --project-path $P --timeout ${3:-400} --format json >/dev/null 2>&1; sleep 1
  if canli $(cat $d/pid); then echo "açık, pid $(cat $d/pid), $((SECONDS-t0)) sn"; else echo "AÇILMADI, bak: Logs/editor.log"; tail -5 $P/Logs/editor.log; rm -r $d; exit 1; fi ;;
 kapat) d=$(benim) || { echo "bu kopyanın Unity'si açık değil"; exit 0 }; p=$(cat $d/pid); $P/tools/u.sh e 'UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.Exit(0); return 1;' 15 >/dev/null 2>&1
  for i in {1..40}; do canli $p || break; sleep .5; done; canli $p && kill $p; for i in {1..20}; do canli $p || break; sleep .5; done; canli $p && echo "KAPANMADI pid $p" || { rm -r $d; echo "kapandı"; } ;;
 *) temizle; for d in $L/unity-*(N/); do echo "${d:t} pid $(cat $d/pid 2>/dev/null) $(cat $d/yer 2>/dev/null)"; done; echo "sınır $N" ;;
esac
