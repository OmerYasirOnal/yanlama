"""İlk kurulum: sıkıştırılmış bina modelini yerine açar. Unity'yi açmadan ÖNCE bir kez çalıştır: python3 tools/kur.py
Mahalle yeniden kurulduktan sonra (insa.sh mahalle) yeni bina modelini depoya sıkıştırmak için: python3 tools/kur.py --paketle"""
import hashlib, lzma, os, subprocess, sys
K = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(K, 'tools', 'icerik', 'city_bld.asset')
DST = os.path.join(K, 'Assets', '_Game', 'Art', 'Generated', 'city_bld.asset')
def ozet(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
    return h.hexdigest()
def paketle():
    tmp = SRC + '.xz.yeni~'
    with open(tmp, 'wb') as o: subprocess.run(['xz', '-T0', '-6', '-c', DST], stdout=o, check=True)
    os.replace(tmp, SRC + '.xz')
    with open(SRC + '.sha256', 'w') as f: f.write(ozet(DST) + '\n')
    print(f'paketlendi: {os.path.getsize(SRC + ".xz") / 1e6:.0f} MB'); return 0
def main():
    if '--paketle' in sys.argv: return paketle()
    want = open(SRC + '.sha256').read().strip()
    if os.path.exists(DST) and '--zorla' not in sys.argv: print('zaten kurulu:', os.path.relpath(DST, K)); return 0
    tmp = DST + '.yeni~'
    with lzma.open(SRC + '.xz') as i, open(tmp, 'wb') as o:
        for b in iter(lambda: i.read(1 << 20), b''): o.write(b)
    if ozet(tmp) != want: os.remove(tmp); print('HATA: dosya özeti tutmadı, depoyu yeniden indir'); return 1
    os.replace(tmp, DST)
    # Unity bu dosya yokken açıldıysa .meta'yı silmiştir; sahne bağları kopmasın diye geri al
    if not os.path.exists(DST + '.meta'): subprocess.run(['git', 'checkout', '--', DST + '.meta'], cwd=K, check=True)
    print('kuruldu:', os.path.relpath(DST, K)); return 0
if __name__ == '__main__': sys.exit(main())
