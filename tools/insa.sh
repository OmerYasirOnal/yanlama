#!/bin/zsh
# Oyunu koddan yeniden kurar. Bu kopyanın Unity'si açık olmalı (tools/unity.sh ac).
#   insa.sh sahne       ayar, arabalar, efektler, mahalle, garaj ve oyun (yaklaşık 20 sn)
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
# Derleme ölçümü bozar, ana kopyanın uygulamasını da bütün ekip kullanır: denemelerle aynı sırada, tek başına çalışır.
paylasilan() {
  source ${S:h}/oyun_sirasi.sh
  trap sira_birak EXIT INT TERM
  SIRA_SN=1500 sira_al 2 || exit 1
}
case $1 in
  sahne) ayar; arabalar; efekt; mahalle; garaj ;;   # park etmiş arabalar sahneye girsin diye arabalar önce
  ayar|mahalle|arabalar|efekt|garaj) $1 ;;
  uygulama) paylasilan; adim uygulama "return $E.GameScene.Player();" 1500 ;;
  *) sed -n '2,5p' $S | sed 's/^# //'; exit 1 ;;
esac
