"""Unity gerektirmeyen depo kontrolü (CI ve yerel): python3 tools/kontrol.py"""
import hashlib, json, lzma, os, re, subprocess, sys
K = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); os.chdir(K); hata = []
files = subprocess.run(['git', 'ls-files', '-z'], capture_output=True, check=True).stdout.decode().split('\0')[:-1]; S = set(files)
AYRI = {'Assets/_Game/Art/Generated/city_bld.asset'}  # sıkıştırılmış hali tools/icerik içinde
dirs = {os.path.dirname(f) for f in files if f.startswith('Assets/')}; dirs |= {'/'.join(d.split('/')[:i]) for d in dirs for i in range(2, d.count('/') + 2)}; dirs.discard('Assets')
for f in files:
    if f.startswith('Assets/') and not f.endswith('.meta') and f + '.meta' not in S: hata.append('meta yok: ' + f)
    if f.startswith('Assets/') and f.endswith('.meta') and f[:-5] not in S | dirs | AYRI: hata.append('sahipsiz meta: ' + f)
    if os.path.getsize(f) > 95 * 1024 * 1024: hata.append('GitHub sınırına yakın büyük dosya: ' + f)
    if f.endswith(('.json', '.shadergraph')) and f.endswith('.json'):
        try: json.load(open(f, encoding='utf-8'))
        except Exception as e: hata.append(f'bozuk json: {f}: {e}')
    if f.endswith(('.cs', '.py', '.sh', '.md', '.yml', '.json')) and re.search(r'/Users/[a-z]|C:\\Users\\', open(f, encoding='utf-8').read()) and f != 'tools/kontrol.py': hata.append('kişisel dosya yolu: ' + f)
    if f.endswith(('.cs', '.py', '.sh', '.md', '.uss')) and re.search(r'^(<{7}|>{7}) ', open(f, encoding='utf-8').read(), re.M): hata.append('birleştirme işareti kalmış: ' + f)
guid = {}
for f in files:
    if f.endswith('.meta'):
        m = re.search(r'^guid: (\w+)', open(f, encoding='utf-8').read(), re.M)
        if not m: hata.append('guid yok: ' + f)
        elif m[1] in guid: hata.append(f'aynı guid: {f} ve {guid[m[1]]}')
        else: guid[m[1]] = f
h = hashlib.sha256()
with lzma.open('tools/icerik/city_bld.asset.xz') as i:
    for b in iter(lambda: i.read(1 << 20), b''): h.update(b)
if h.hexdigest() != open('tools/icerik/city_bld.asset.sha256').read().strip(): hata.append('city_bld.asset.xz özeti tutmuyor')
for f in AYRI:
    if os.path.exists(f) and hashlib.sha256(open(f, 'rb').read()).hexdigest() != h.hexdigest(): print('UYARI: bina modeli depodakinden yeni, göndermeden önce: python3 tools/kur.py --paketle')
print(*hata, sep='\n'); print(f'{len(files)} dosya, {len(guid)} meta, {len(hata)} hata'); sys.exit(bool(hata))
