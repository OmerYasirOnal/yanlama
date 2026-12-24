#!/bin/zsh
# Derlenmiş oyunu sessizce, odağı çalmadan kendi kendine sürer; görüntü ve rapor bırakır.
#   dene.sh <garaj|sur|drift|carp|hepsi> <klasör> [uygulama] [en çok saniye]
#   dene.sh <betik.txt> <klasör> ...     istediğin araba, saat, yer ve açı; komut listesi Scripts/Game/TestBetik.cs başında, örnekler tools/betik/
# GEN ve YUK ile pencere boyu değişir (1600 900). Aynı anda bütün kopyalardan tek oyun çalışır, yoksa kare hızı ölçümü yanıltır.
P=${0:A:h:h}
L=$(cd $P && cd "$(git rev-parse --git-common-dir)" && pwd)/yanlama-kilit
A=${${3:-$P/Builds/Yanlama.app}:A}
[[ -n $1 && -n $2 ]] || { sed -n '3,5p' ${0:A} | sed 's/^# *//'; exit 1; }
[[ -x $A/Contents/MacOS/Yanlama ]] || { echo "uygulama yok: $A (önce tools/insa.sh uygulama)"; exit 1; }
PLAN=$1; [[ -f $1 ]] && PLAN=${1:A}
D=${2:A}; mkdir -p $L $D; rm -f $D/rapor.txt $D/oyun.log

t0=$SECONDS
while ! mkdir $L/oyun 2>/dev/null; do
  o=$(cat $L/oyun/pid 2>/dev/null)
  if [[ -n $o ]] && ! kill -0 $o 2>/dev/null; then rm -r $L/oyun; continue; fi
  (( SECONDS - t0 > 400 )) && { echo "SIRA DOLU"; exit 1; }
  sleep 2
done
echo $$ > $L/oyun/pid
k=
bitir() { [[ -n $k ]] && kill $k 2>/dev/null; rm -rf $L/oyun; }
trap bitir EXIT INT TERM

open -g -n $A --args -otodeneme $D $PLAN -screen-fullscreen 0 -screen-width ${GEN:-1600} -screen-height ${YUK:-900} -logFile $D/oyun.log
for i in {1..40}; do k=$(pgrep -f -- "-otodeneme $D " | head -1); [[ -n $k ]] && break; sleep .25; done
[[ -n $k ]] || { echo "oyun açılmadı"; exit 1; }
for i in {1..$(( ${4:-110} * 2 ))}; do kill -0 $k 2>/dev/null || { k=; break; }; sleep .5; done
[[ -n $k ]] && echo "SÜRE DOLDU, kapatıldı"
cat $D/rapor.txt 2>/dev/null || { echo "rapor yok"; tail -5 $D/oyun.log; }
grep -E "Exception|NullReference|Shader error" $D/oyun.log | sort | uniq -c | head -8
