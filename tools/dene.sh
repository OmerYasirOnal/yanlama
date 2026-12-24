#!/bin/zsh
# Derlenmiş oyunu sessizce, odağı çalmadan kendi kendine sürer; görüntü ve rapor bırakır.
#   dene.sh <garaj|sur|drift|carp|hepsi> <klasör> [uygulama] [en çok saniye]
#   dene.sh <betik.txt> <klasör> ...     istediğin araba, saat, yer ve açı; komut listesi Scripts/Game/TestBetik.cs başında, örnekler tools/betik/
# GEN ve YUK ile pencere boyu değişir (1600 900). Bütün kopyalarda ortak sıra vardır (oyun_sirasi.sh): resim çeken iki deneme
# yan yana çalışabilir; içinde "olc" olan betik ve hazır planlar kare hızı ölçtüğü için tek başına çalışır.
P=${0:A:h:h}
source $P/tools/oyun_sirasi.sh
A=${${3:-$P/Builds/Yanlama.app}:A}
[[ -n $1 && -n $2 ]] || { sed -n '3,5p' ${0:A} | sed 's/^# *//'; exit 1; }
[[ -x $A/Contents/MacOS/Yanlama ]] || { echo "uygulama yok: $A (önce tools/insa.sh uygulama)"; exit 1; }
PLAN=$1; [[ -f $1 ]] && PLAN=${1:A}
D=${2:A}; mkdir -p $D; rm -f $D/rapor.txt $D/oyun.log

yer=1
[[ ! -f $1 ]] || grep -qE '^[[:space:]]*olc ' $1 && yer=2
trap sira_birak EXIT INT TERM
sira_al $yer || exit 1
k=
bitir() { [[ -n $k ]] && kill $k 2>/dev/null; sira_birak; }
trap bitir EXIT INT TERM

open -g -n $A --args -otodeneme $D $PLAN -screen-fullscreen 0 -screen-width ${GEN:-1600} -screen-height ${YUK:-900} -logFile $D/oyun.log
for i in {1..40}; do k=$(pgrep -f -- "-otodeneme $D " | head -1); [[ -n $k ]] && break; sleep .25; done
[[ -n $k ]] || { echo "oyun açılmadı"; exit 1; }
for i in {1..$(( ${4:-110} * 2 ))}; do kill -0 $k 2>/dev/null || { k=; break; }; sleep .5; done
[[ -n $k ]] && echo "SÜRE DOLDU, kapatıldı"
# "film" komutunun karelerini videoya çevirir
for i in $D/*_0001.jpg(N); do
  v=${i%_0001.jpg}
  ffmpeg -v error -y -framerate 30 -i ${v}_%04d.jpg -c:v libx264 -crf 23 -preset veryfast -pix_fmt yuv420p -movflags +faststart $v.mp4 && rm -f ${v}_[0-9][0-9][0-9][0-9].jpg
done
cat $D/rapor.txt 2>/dev/null || { echo "rapor yok"; tail -5 $D/oyun.log; }
grep -E "Exception|NullReference|Shader error" $D/oyun.log | sort | uniq -c | head -8
