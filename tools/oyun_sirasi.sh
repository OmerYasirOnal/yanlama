# Oyun denemesi ve uygulama derlemesi için ortak sıra. dene.sh ve insa.sh içinden "source" edilir.
#   sira_al 1    resim çekilecek: bellek boşsa aynı anda iki oyun çalışabilir (oyun yaklaşık 2,6 GB tutuyor)
#   sira_al 2    ölçüm ya da derleme: tek başına çalışır
#   sira_birak
# İlk gelen ilk girer. Kapanmış süreçlerden kalan kilit ve biletler kendiliğinden silinir.
SIRA=$(cd "$(git -C ${0:A:h} rev-parse --path-format=absolute --git-common-dir)" && pwd)/yanlama-kilit
SIRA_YER=(oyun oyun2)
SIRA_BILET=

sira_olu() { local o=$(cat $1 2>/dev/null); [[ -n $o ]] && ! kill -0 $o 2>/dev/null; }

sira_bellek() { (( $(memory_pressure | awk '/free percentage/ {print $NF+0}') >= 40 )); }

sira_al() {
  local gerek=$1 t0=$SECONDS b y ilk
  mkdir -p $SIRA/bilet
  SIRA_BILET=$SIRA/bilet/$(date +%s)$(printf %06d $$)
  echo $$ > $SIRA_BILET
  while true; do
    for b in $SIRA/bilet/*(N); do sira_olu $b && rm -f $b; done
    for y in $SIRA_YER; do sira_olu $SIRA/$y/pid && rm -rf $SIRA/$y; done
    ilk=($SIRA/bilet/*(Non))
    if [[ $ilk[1] == $SIRA_BILET ]]; then
      if (( gerek == 1 )); then
        for y in $SIRA_YER; do
          [[ $y == oyun2 ]] && ! sira_bellek && continue
          mkdir $SIRA/$y 2>/dev/null && { echo $$ > $SIRA/$y/pid; rm -f $SIRA_BILET; return 0; }
        done
      else
        # tek başına: boşalan yeri tutup ötekini bekler
        for y in $SIRA_YER; do mkdir $SIRA/$y 2>/dev/null && echo $$ > $SIRA/$y/pid; done
        [[ "$(cat $SIRA/oyun/pid 2>/dev/null) $(cat $SIRA/oyun2/pid 2>/dev/null)" == "$$ $$" ]] && { rm -f $SIRA_BILET; return 0; }
      fi
    fi
    (( SECONDS - t0 > ${SIRA_SN:-540} )) && { sira_birak; echo "SIRA DOLU: önünde $(( ${ilk[(i)$SIRA_BILET]} - 1 )) deneme var"; return 1; }
    sleep 1
  done
}

sira_birak() {
  local y
  rm -f $SIRA_BILET
  for y in $SIRA_YER; do [[ "$(cat $SIRA/$y/pid 2>/dev/null)" == $$ ]] && rm -rf $SIRA/$y; done
  return 0
}
