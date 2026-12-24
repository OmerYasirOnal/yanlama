#!/bin/zsh
# kopya.sh          Yeni bir çalışma kopyasını (git worktree) kullanıma hazırlar: depoya girmeyen büyük dosyaları ana kopyadan klonlar.
# kopya.sh kaydet   Ana kopyada, Unity kapalıyken: Unity önbelleğinin temiz bir örneğini .ekip/Library-temiz içine alır.
# Klonlar APFS kopyasıdır: birkaç saniye sürer, değişene kadar diskte yer kaplamaz.
P=${0:A:h:h}
ANA=$(cd $P && cd "$(git rev-parse --git-common-dir)/.." && pwd)
TEMIZ=$ANA/.ekip/Library-temiz

if [[ $1 == kaydet ]]; then
  [[ $P == $ANA ]] || { echo "kaydet yalnız ana kopyada çalışır: $ANA"; exit 1; }
  $P/tools/unity.sh durum | grep -q " $ANA\$" && { echo "önce Unity'yi kapat: tools/unity.sh kapat"; exit 1; }
  rm -rf $TEMIZ.yeni
  cp -Rcp $ANA/Library $TEMIZ.yeni || exit 1
  rm -rf $TEMIZ && mv $TEMIZ.yeni $TEMIZ && echo "önbellek örneği alındı ($(du -sh $TEMIZ | cut -f1))"
  exit
fi

[[ $P == $ANA ]] && { echo "burası ana kopya, klona gerek yok"; exit 0; }
klon() {   # $1 kaynak, $2 hedef: hedef varsa dokunmaz
  [[ -e $2 ]] && { echo "var:    ${2#$P/}"; return; }
  [[ -e $1 ]] || { echo "YOK:    $1"; return 1; }
  mkdir -p ${2:h} && cp -Rcp $1 $2 && echo "klon:   ${2#$P/}"
}
[[ -d $TEMIZ ]] && klon $TEMIZ $P/Library || klon $ANA/Library $P/Library
klon $ANA/Assets/_Game/Art/Generated/city_bld.asset $P/Assets/_Game/Art/Generated/city_bld.asset
for d in tools/out tools/.venv raw; do klon $ANA/$d $P/$d; done
# git bütün dosyalara "şimdi" tarihi verir. İçeriği ana kopyayla aynı olanlara oradaki tarihi geri ver ki Unity hepsini yeniden okumasın.
python3 - $ANA $P <<'PY'
import os, subprocess, sys
ana, p = sys.argv[1:]
def git(d, *a): return subprocess.run(['git', '-C', d, '-c', 'core.quotepath=off', *a], capture_output=True, text=True).stdout.splitlines()
def liste(d): return {l.split('\t', 1)[1]: l.split()[1] for l in git(d, 'ls-files', '-s', 'Assets', 'ProjectSettings', 'Packages')}
degisen, a, b, n = set(git(ana, 'diff', '--name-only')), liste(ana), liste(p), 0
for f, h in b.items():
    if a.get(f) == h and f not in degisen and os.path.exists(f'{ana}/{f}') and os.path.exists(f'{p}/{f}'):
        t = os.stat(f'{ana}/{f}'); os.utime(f'{p}/{f}', ns=(t.st_atime_ns, t.st_mtime_ns)); n += 1
print(f'tarih:  {n}/{len(b)} dosya')
PY
echo "hazır: $P"
