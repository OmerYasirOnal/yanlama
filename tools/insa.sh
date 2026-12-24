#!/bin/zsh
# Oyunu koddan yeniden kurar. Bu kopyanın Unity'si açık olmalı (tools/unity.sh ac).
#   insa.sh sahne       ayar, mahalle, arabalar, efektler, garaj ve oyun (yaklaşık 20 sn)
#   insa.sh ayar | mahalle | arabalar | efekt | garaj     yalnız o adım
#   insa.sh uygulama    Builds/Yanlama.app
S=${0:A}; cd ${S:h} || exit 1
adim() {   # $1 ad, $2 C#, $3 en çok saniye
  local t0=$SECONDS o; o=$(./u.sh e "$2" $3)
  echo "[$1] $o ($((SECONDS-t0)) sn)"
  [[ $o == *HATA* || $o == *Failed* || $o == *Exception* || -z $o ]] && { echo "DURDU: $1"; exit 1; }
  return 0
}
E=Yanlama.EditorTools
ayar()     { adim ayar     "return $E.GameScene.Setup();" 200; }
mahalle()  { adim mahalle  "return $E.CityScene.Build();" 280; }
arabalar() { adim arabalar "return $E.CarPrefab.Build();" 200; }
efekt()    { adim efekt    "return $E.FxMats.Build();" 100; }
garaj()    { adim garaj    "return $E.GameScene.Assemble();" 200; }
# Ana kopyanın uygulamasını bütün ekip kullanır: biri denerken altından değiştirilmesin, denemeyle aynı kilit beklenir.
paylasilan() {
  [[ "$(cd "$(git rev-parse --git-dir)" && pwd)" == "$(cd "$(git rev-parse --git-common-dir)" && pwd)" ]] || return 0
  K=$(cd "$(git rev-parse --git-common-dir)" && pwd)/yanlama-kilit/oyun; mkdir -p ${K:h}
  local o
  while ! mkdir $K 2>/dev/null; do
    o=$(cat $K/pid 2>/dev/null)
    if [[ -n $o ]] && ! kill -0 $o 2>/dev/null; then rm -r $K; continue; fi
    sleep 1
  done
  echo $$ > $K/pid
  trap 'rm -rf $K' EXIT INT TERM
}
case $1 in
  sahne) ayar; mahalle; arabalar; efekt; garaj ;;
  ayar|mahalle|arabalar|efekt|garaj) $1 ;;
  uygulama) paylasilan; adim uygulama "return $E.GameScene.Player();" 1500 ;;
  *) sed -n '2,5p' $S | sed 's/^# //'; exit 1 ;;
esac
