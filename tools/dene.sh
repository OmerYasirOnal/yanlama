#!/bin/zsh
# Derlenmiş oyunu sessizce kendi kendine sürer, görüntü ve rapor bırakır: dene.sh <garaj|sur|drift|carp|hepsi> <klasör> [uygulama] [saniye]
# Aynı anda bütün kopyalardan tek oyun çalışır, yoksa kare hızı ölçümü yanıltır.
setopt NO_BG_NICE   # oyun düşük öncelikle çalışmasın, kare hızı ölçümü bozulur
P=${0:A:h:h}; L=$(cd $P && cd "$(git rev-parse --git-common-dir)" && pwd)/yanlama-kilit; mkdir -p $L; A=${3:-$P/Builds/Yanlama.app}; D=${2:A}; mkdir -p $D; rm -f $D/rapor.txt
[ -x $A/Contents/MacOS/Yanlama ] || { echo "uygulama yok: $A (önce tools/insa.sh uygulama)"; exit 1 }
t0=$SECONDS; while ! mkdir $L/oyun 2>/dev/null; do o=$(cat $L/oyun/pid 2>/dev/null); if [ -n "$o" ] && ! kill -0 $o 2>/dev/null; then rm -r $L/oyun; continue; fi; [ $((SECONDS-t0)) -gt 400 ] && { echo "SIRA DOLU"; exit 1 }; sleep 2; done
echo $$ > $L/oyun/pid; k=; bitir() { [ -n "$k" ] && kill $k 2>/dev/null; rm -rf $L/oyun }; trap bitir EXIT INT TERM
$A/Contents/MacOS/Yanlama -otodeneme $D $1 -screen-fullscreen 0 -screen-width ${GEN:-1600} -screen-height ${YUK:-900} -logFile $D/oyun.log >/dev/null 2>&1 & k=$!
for i in {1..$(( ${4:-110} * 2 ))}; do kill -0 $k 2>/dev/null || break; sleep .5; done; kill -0 $k 2>/dev/null && echo "SÜRE DOLDU, kapatıldı"; cat $D/rapor.txt 2>/dev/null; grep -E "Exception|NullReference|Shader error" $D/oyun.log | sort | uniq -c | head -8
