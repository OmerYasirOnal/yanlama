#!/bin/zsh
# Bu çalışma kopyasının Unity'sini açar ve kapatır. Bütün kopyalar birlikte en çok YANLAMA_UNITY (2) Unity açar; ilk gelen ilk girer.
#   unity.sh ac      açar, hazır olunca döner      unity.sh kapat   kapatır, sırayı bırakır      unity.sh durum   kim açık
P=${0:A:h:h}; L=$(cd $P && cd "$(git rev-parse --git-common-dir)" && pwd)/yanlama-kilit; N=${YANLAMA_UNITY:-2}; mkdir -p $L
V=$(sed -n 's/^m_EditorVersion: //p' $P/ProjectSettings/ProjectVersion.txt); U=/Applications/Unity/Hub/Editor/$V/Unity.app/Contents/MacOS/Unity
# Kilit klasörlerine aynı anda tek kopya dokunur: biri ölü kilidi silerken ötekinin yeni kilidi gitmesin.
zmodload zsh/system; : >> $L/kapi
gir() { zsystem flock -t 30 -f KAPI $L/kapi }
cik() { zsystem flock -u $KAPI }
canli() { [ -n "$1" ] && kill -0 $1 2>/dev/null }
temizle() {
  local d b p
  for d in $L/unity-*(N/); do p=$(cat $d/pid 2>/dev/null)
    if [ -n "$p" ]; then canli $p || rm -r $d; elif [ -n "$(find $d -maxdepth 0 -mmin +2)" ]; then rm -r $d; fi; done
  for b in $L/unity-bilet-*(N.); do canli "$(cat $b)" || rm -f $b; done
}
benim() { local d; for d in $L/unity-*(N/); do [ "$(cat $d/yer 2>/dev/null)" = "$P" ] && { echo $d; return 0 }; done; return 1 }
sil() { gir; [ "$(cat $1/yer 2>/dev/null) $(cat $1/pid 2>/dev/null)" = "$P $2" ] && rm -r $1; cik }   # yalnız kendi kilidini
case $1 in
 ac) gir; temizle; d=$(benim); cik; [ -n "$d" ] && { echo "zaten açık, pid $(cat $d/pid)"; exit 0 }
  t0=$SECONDS; B=$L/unity-bilet-$(date +%s)$(printf %06d $$); echo $$ > $B; trap 'rm -f $B' EXIT; trap 'exit 1' INT TERM
  while true; do gir; temizle; ilk=($L/unity-bilet-*(N.on))
    if [ "$ilk[1]" = "$B" ]; then for i in {1..$N}; do mkdir $L/unity-$i 2>/dev/null && { d=$L/unity-$i; break }; done; fi
    if [ -n "$d" ]; then echo $P > $d/yer; mkdir -p $P/Logs; nohup $U -batchmode -projectPath $P -logFile $P/Logs/editor.log >/dev/null 2>&1 & p=$!; echo $p > $d/pid; rm -f $B; cik; break; fi
    cik; [ $((SECONDS-t0)) -gt ${2:-540} ] && { echo "SIRA DOLU: önünde $((${ilk[(i)$B]}-1)) kopya var"; $0 durum; exit 1 }; sleep 2; done
  unity status --until-ready --project-path $P --timeout ${3:-400} --format json >/dev/null 2>&1; sleep 1
  if canli $p; then echo "açık, pid $p, $((SECONDS-t0)) sn"; else echo "AÇILMADI, bak: Logs/editor.log"; tail -5 $P/Logs/editor.log; sil $d $p; exit 1; fi ;;
 kapat) d=$(benim); p=$(cat $d/pid 2>/dev/null); p=${p:-$(pgrep -f -- "-projectPath $P -logFile" | head -1)}; [ -n "$p" ] || { echo "bu kopyanın Unity'si açık değil"; exit 0 }
  $P/tools/u.sh e 'UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.Exit(0); return 1;' 15 >/dev/null 2>&1
  for i in {1..40}; do canli $p || break; sleep .5; done; canli $p && kill $p; for i in {1..20}; do canli $p || break; sleep .5; done
  if canli $p; then echo "KAPANMADI pid $p"; exit 1; fi; [ -n "$d" ] && sil $d $p; echo "kapandı" ;;
 *) gir; temizle; cik; for d in $L/unity-*(N/); do echo "${d:t} pid $(cat $d/pid 2>/dev/null) $(cat $d/yer 2>/dev/null)"; done; echo "sınır $N, bekleyen $(ls $L/unity-bilet-*(N.) 2>/dev/null | grep -c .)" ;;
esac
