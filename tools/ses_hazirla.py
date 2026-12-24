"""Hazır CC0 kayıtlardan oyunun ses dosyalarını keser: Assets/_Game/Audio/Resources/Ses/*.ogg

Kullanım: Blender -b --factory-startup -noaudio --python tools/ses_hazirla.py -- <indirilen kayıtların klasörü>
OGG'yi Blender'ın kendi aud modülü yazar, okumak için ffmpeg gerekir. Kayıtların sayfaları UCUNCU_TARAF.md içinde. Hiçbir şey çalınmaz, yalnız dosya yazılır.
"""
import subprocess
import sys
from pathlib import Path

import aud
import numpy as np

SR = 48000
KAYNAK = Path(sys.argv[-1])
HEDEF = Path(__file__).resolve().parent.parent / "Assets/_Game/Audio/Resources/Ses"
rng = np.random.default_rng(7)

ARABA = "car-sound-effects-pack-low-quality/"
KIRIK = "75-cc0-breaking-falling-hit-sfx/bfh1_"
PATLA = "25-cc0-bang-firework-sfx/"
YUZ = "100-cc0-sfx-2/sfx100v2_"
ARAYUZ = "interface-sounds/Audio/"

# Motor kayıtlarının ateşleme sıklığı (Hz), tayftan ölçüldü: dört silindirde 1326 ve 2478 devir.
RELANTI = (ARABA + "Car_Engine_Loop_2.ogg", 44.2)
SURUS = (ARABA + "Car_Engine_Loop.ogg", 82.6)

# Katmanların ateşleme sıklığı. SesListesi.cs içindeki tabloyla aynı olmalı.
KATMAN = [(RELANTI, 33), (SURUS, 60), (SURUS, 103), (SURUS, 173), (SURUS, 264)]

# Araba karakteri: (sıklık, dB) noktaları, sertlik, altı silindir düzgünlüğü
KARAKTER = {
    "atmaca": ([(40, -3), (120, 0), (450, 3), (1500, 2), (5000, -4)], 1.2, 0),
    "poyraz": ([(40, 2), (110, 5), (300, 2), (1200, 0), (5000, -6)], 2.2, 0),
    "lodos": ([(40, 3), (150, 4), (400, 1), (1200, -3), (5000, -10)], 1.0, .8),
}


def oku(yol, kanal=1):
    ham = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(KAYNAK / yol), "-ac", str(kanal), "-ar", str(SR), "-f", "f32le", "-"],
        capture_output=True, check=True).stdout
    x = np.frombuffer(ham, np.float32).astype(float)
    return x if kanal == 1 else x.reshape(-1, kanal)


def yaz(ad, x, tepe=.9, kbit=112):
    x = x * (tepe / np.abs(x).max())
    HEDEF.mkdir(parents=True, exist_ok=True)
    x = x.reshape(len(x), -1).astype(np.float32)
    ses = aud.Sound.buffer(np.ascontiguousarray(x), SR)
    ses.write(str(HEDEF / (ad + ".ogg")), SR, x.shape[1], aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, kbit * 1000, 1024)


def hizlandir(x, oran):
    """Perdeyi ve hızı birlikte değiştirir; hızlanınca oluşacak katlanmayı önce süzer."""
    if oran > 1:
        x = suz(x, lambda f: 1 / np.sqrt(1 + (f / (.45 * SR / oran)) ** 16))
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)


def suz(x, kazanc):
    X = np.fft.rfft(x, axis=0)
    g = kazanc(np.fft.rfftfreq(len(x), 1 / SR))
    return np.fft.irfft(X * (g if x.ndim == 1 else g[:, None]), len(x), axis=0)


def egri(noktalar):
    lf = np.log([p[0] for p in noktalar])
    db = [p[1] for p in noktalar]
    return lambda f: 10 ** (np.interp(np.log(np.maximum(f, 1)), lf, db) / 20)


def zarf(x):
    """Sesin kaba tayf biçimi, bir oktav yumuşatılmış."""
    guc = np.abs(np.fft.rfft(x * np.hanning(len(x)))) ** 2
    f = np.fft.rfftfreq(len(x), 1 / SR)
    m = np.geomspace(30, 16000, 40)
    e = [np.sqrt(guc[(f > k / 1.41) & (f < k * 1.41)].mean() + 1e-12) for k in m]
    return lambda q: np.exp(np.interp(np.log(np.maximum(q, 1)), np.log(m), np.log(e)))


def dondur(x, sure, parca, gecis, donem=0):
    """Kısa kaydı rastgele parçalarla uzatır ve başı sonuna eklenen döngü yapar. donem verilirse vuruşlar üst üste gelir."""
    p, g = int(parca * SR), int(gecis * SR)
    n = int(sure * SR)
    if donem:
        n = int(round(round(n / donem) * donem))
    acik = np.sin(np.linspace(0, np.pi / 2, g)) if not donem else np.linspace(0, 1, g)
    kapali = acik[::-1]
    o = x[:p].copy()

    def ekle(o, bas):
        kuyruk = o[-g:]
        if donem:
            aday = np.arange(bas, bas + int(2 * donem) + 1, 4)
            aday = aday[aday + p < len(x)]
            bas = max(aday, key=lambda a: float(np.dot(kuyruk, x[a:a + g])))
        y = x[bas:bas + p]
        return np.concatenate([o[:-g], kuyruk * kapali + y[:g] * acik, y[g:]])

    while len(o) < n + g + 4 * int(donem or 1):
        o = ekle(o, int(rng.integers(0, max(1, len(x) - p - int(2 * donem) - 1))))
    if donem:  # sonla baş aynı vuruşa denk gelsin
        aday = range(n - int(donem), n + int(2 * donem))
        n = max(aday, key=lambda a: float(np.dot(o[a:a + g], o[:g])) if a + g <= len(o) else -1e9)
    d = o[:n].copy()
    d[:g] = o[n:n + g] * kapali + o[:g] * acik
    return d


def esitle(x, db):
    return x * 10 ** (db / 20) / np.sqrt((x ** 2).mean())


def motor():
    for ad, (ton, sertlik, duz) in KARAKTER.items():
        for i, ((dosya, f0), f) in enumerate(KATMAN):
            x = oku(dosya)[int(.12 * SR):]
            x = suz(x, lambda q: 1 / np.sqrt(1 + (22 / np.maximum(q, 1)) ** 8))
            asil = zarf(x)
            oran = f / f0
            y = hizlandir(x, oran)
            # Hızlanan kayıt oyuncak gibi incelmesin: tayf biçiminin yüzde 70'i yerine geri çekilir.
            y = suz(y, lambda q: np.clip((asil(q) / asil(q / oran)) ** .7, .1, 8))
            donem = SR / f
            if duz:  # altı silindir: ateşlemeler birbirine benzer, ara titreşim azalır
                k = int(round(donem))
                y = (y[k:] + duz * y[:-k]) / (1 + duz)
            y = suz(y, egri(ton))
            y = np.tanh(esitle(y, -14) * sertlik * (1 + .25 * i)) if sertlik > 1 else esitle(y, -14)
            parca = min(.8 * len(y) / SR, .9)
            d = dondur(y, 2.4, parca, min(.12, parca / 3), 4 * donem)
            d = esitle(d, -12)
            yaz(f"motor_{ad}_{i + 1}", d, min(.95, np.abs(d).max()))


def kes(dosya, bas=0, sure=None, oran=1, son=.03, baslangic=.0):
    x = oku(dosya)
    esik = np.abs(x).max() * .02
    b = max(0, int(np.argmax(np.abs(x) > esik)) - 48) if bas is None else int(bas * SR)
    x = x[b:]
    if sure:
        x = x[:int(sure * SR)]
    if oran != 1:
        x = hizlandir(x, oran)
    k = min(int(son * SR), len(x))
    x[-k:] *= np.linspace(1, 0, k) ** 2
    if baslangic:
        k = int(baslangic * SR)
        x[:k] *= np.linspace(0, 1, k)
    return x


def tekler():
    for i, no in enumerate((1, 3, 5)):
        yaz(f"bosaltma_{i + 1}", kes(f"steam-release-sounds/steam hisses - Marker #{no}.wav", None, .7, .55, .15), .8)
    for i, ad in enumerate(("shot_01", "shot_03", "bang_03")):
        yaz(f"patlama_{i + 1}", kes(PATLA + ad + ".ogg", None, .4, .85, .15))
    for i, ad in enumerate(("hit_07", "metal_hit_05", "hit_02")):
        yaz(f"carpma_hafif_{i + 1}", kes(KIRIK + ad + ".ogg", None))
    yaz("carpma_sert_1", kes(KIRIK + "metal_falling_02.ogg", None, None, .8))
    yaz("carpma_sert_2", kes(KIRIK + "metal_hit_02.ogg", None, None, .75))
    yaz("carpma_sert_3", kes(YUZ + "metal_hit_01.ogg", None, None, .85))
    yaz("cam_1", kes("glass-break/glass_breaking.wav", None))
    yaz("cam_2", kes(KIRIK + "glass_breaking_06.ogg", None))
    yaz("cam_3", kes(KIRIK + "glass_breaking_04.ogg", None))
    yaz("mars", kes("car-engine-start-01/generic_car_startengine.wav", None, None, 1, .3))
    yaz("tik", kes(ARAYUZ + "select_001.ogg", None), .6)
    yaz("onay", kes(ARAYUZ + "confirmation_001.ogg", None), .6)


def donguler():
    x = oku("supertuxkart-sound-effects/sfx_kart_game_0.mp3")[int(16.06 * SR):int(16.54 * SR)]
    yaz("lastik", dondur(suz(x, lambda f: 1 / np.sqrt(1 + (350 / np.maximum(f, 1)) ** 6)), 3, .3, .1), .8)
    x = oku(YUZ + "loop_ambient_02.ogg")
    yaz("yol", dondur(suz(x, lambda f: 1 / np.sqrt(1 + (f / 500) ** 3)), 5, 1.5, .4), .8)
    x = oku("wind-whoosh-loop/wind_woosh_loop.ogg")
    yaz("ruzgar", dondur(x, 8, 3, .6), .8)


def sokak():
    n, g = 28 * SR, 3 * SR
    kapali = np.cos(np.linspace(0, np.pi / 2, g))[:, None]

    def al(dosya, bas):
        x = oku(dosya, 2)
        x = np.tile(x, (int(np.ceil((bas * SR + n + g) / len(x))), 1))[int(bas * SR):][:n + g]
        d = x[:n].copy()
        d[:g] = x[n:] * kapali + d[:g] * kapali[::-1]
        return d / np.sqrt((d ** 2).mean())

    trafik = al("high-traffic-road-sounds/gatve_Varniu_2.ogg", 8)
    kus = al("ambient-bird-sounds/birds-isaiah658_0.ogg", 0)
    bocek = al("crickets-ambient-noise-loopable/crickets_1.mp3", 0)
    uzak = suz(trafik, lambda f: 1 / np.sqrt(1 + (f / 350) ** 4))
    yaz("sokak_gunduz", trafik + .5 * kus, .8, 96)
    yaz("sokak_gece", bocek + .6 * uzak, .8, 96)


motor()
tekler()
donguler()
sokak()
print(sum(p.stat().st_size for p in HEDEF.glob("*.ogg")) // 1024, "KB,", len(list(HEDEF.glob("*.ogg"))), "dosya")
