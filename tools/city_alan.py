"""Yanlama alanı: şerit şerit dökülmüş eski asfalt, silik park çizgileri, kenar eşyası ve projektör direkleri.

city.py çağırır; `C` onun kendisidir (yükseklik H, yama, şerit, yüzey yardımcıları).
Yerel eksen: orta nokta alanın merkezi, x doğu, z kuzey. Ortadaki daire (R_BOS) her zaman boş kalır.
"""
import math
import random

import numpy as np
from shapely import affinity
from shapely.geometry import Polygon, box

from geo import cyl, rbox, revolve, tube

ACI = 1.5        # alanın dünyaya göre dönüşü (derece)
R_BOS = 27.0     # yanlama dairesi 21 m, üstüne kayma payı
YARI = 37.0      # kenar eşyasının durduğu çizgi


class Alan:
    def __init__(s, C):
        s.C = C
        s.R = random.Random(53)
        s.o = np.array(C.LOT.centroid.coords[0])
        s.zemin, s.cizgi, s.esya = [], [], []
        s.cols, s.props, s.isik = [], [], []

    def yer(s, x, z):
        a = math.radians(ACI)
        return s.o + np.array([x * math.cos(a) - z * math.sin(a), x * math.sin(a) + z * math.cos(a)])

    def y(s, c):
        return float(s.C.H(*c))

    def koy(s, parcalar, x, z, don=0.0):
        """Yerel eksende kurulmuş parçaları zemine oturtur."""
        c = s.yer(x, z)
        s.esya += [m.rot('y', don - ACI).move(c[0], s.y(c), c[1]) for m in parcalar]
        return c

    def engel(s, x, z, sx, sy, sz, don=0.0):
        c = s.yer(x, z)
        s.cols.append(dict(x=float(c[0]), y=s.y(c) + sy / 2, z=float(c[1]), ry=don - ACI, sx=sx, sy=sy, sz=sz))

    def esyakoy(s, ad, x, z, don=0.0, tur='s', dy=0.0):
        c = s.yer(x, z)
        s.props.append(dict(p=ad, x=float(c[0]), y=s.y(c) + dy, z=float(c[1]), ry=float(don - ACI), k=tur, s=1.0))

    # ---- zemin
    def asfalt(s, sinir):
        """6 m'lik şeritler, her biri ayrı günde dökülmüş gibi: ton, çatlak yönü ve ek yeri değişir."""
        z = -42.0
        while z < 42:
            en = s.R.uniform(5.4, 6.6)
            x = -44.0 - s.R.uniform(0, 12)
            while x < 44:
                boy = s.R.uniform(13, 27)
                kose = [s.yer(*p) for p in ((x, z), (x + boy, z), (x + boy, z + en), (x, z + en))]
                p = Polygon(kose).intersection(sinir)
                if p.area > .5:
                    ton = s.R.choices(['alan_a', 'alan_b', 'alan_c'], [5, 3, 2])[0]
                    m = s.C.surf(p, 0, ton, 9.0)
                    a = math.radians(s.R.choice([0, 90, 180, 270]) + s.R.uniform(-7, 7))
                    d = np.array([[math.cos(a), -math.sin(a)], [math.sin(a), math.cos(a)]])
                    m.uv = m.uv @ d + np.array([s.R.uniform(0, 9), s.R.uniform(0, 9)])
                    s.zemin.append(m)
                    s.derz(p, kose[0], kose[3])
                    s.derz(p, kose[0], kose[1])
                x += boy
            z += en

    def derz(s, p, a, b):
        """İki döküm arasındaki ziftli ek, yer yer kopuk."""
        a, b = np.array(a), np.array(b)
        n = max(1, int(np.linalg.norm(b - a) / 3))
        for i in range(n):
            if s.R.random() < .28:
                continue
            u, v = a + (b - a) * i / n, a + (b - a) * (i + 1) / n
            if p.buffer(.1).contains(box(*np.minimum(u, v), *np.maximum(u, v))):
                s.cizgi.append(s.C.ribbon(np.array([u, v]), s.R.uniform(.025, .06), .004, 'derz'))

    def cizgiler(s):
        """Eskiden otoparkmış: iki kenar sırası ve üç çift orta sıra, üçte biri tamamen silinmiş."""
        def cizgi(x, z, w, l):
            c = s.yer(x, z)
            s.cizgi.append(s.C.patch(c[0], c[1], -ACI, w, l, .010, 'cizgi_eski', (w * .6, l * .6)))
        for z, boy in ((-34, 5.0), (34, 5.0), (-19, 9.6), (0, 9.6), (19, 9.6)):
            for i in range(24):
                if s.R.random() > .33:
                    cizgi(-34.5 + i * 3, z, .11, boy)
            if boy > 6:
                for i in range(12):
                    if s.R.random() > .4:
                        cizgi(-31.5 + i * 6, z, 5.6, .11)

    def yama_ve_iz(s):
        for _ in range(26):
            c = s.yer(s.R.uniform(-35, 35), s.R.uniform(-35, 35))
            w, l = s.R.uniform(.9, 2.6), s.R.uniform(1.4, 6.5)
            s.cizgi.append(s.C.patch(c[0], c[1], s.R.choice([0, 90]) + s.R.uniform(-4, 4), w, l, .006, 'yama_eski', (w / 3, l / 3)))
        for _ in range(22):
            c = s.yer(s.R.uniform(-35, 35), s.R.uniform(-35, 35))
            w = s.R.uniform(1.2, 4.5)
            s.cizgi.append(s.C.patch(c[0], c[1], s.R.uniform(0, 360), w, w * s.R.uniform(.7, 1.3), .008, 'leke'))
        # başkalarının eski lastik izleri
        for _ in range(9):
            r, a0, ac = s.R.uniform(7, 22), s.R.uniform(0, 6.3), s.R.uniform(1.2, 4.2)
            mx, mz = s.R.uniform(-9, 9), s.R.uniform(-9, 9)
            for d in (0, 1.45):
                t = np.linspace(a0, a0 + ac, int(r * ac) + 4)
                hat = np.array([s.yer(mx + (r + d) * math.cos(q), mz + (r + d) * math.sin(q)) for q in t])
                s.cizgi.append(s.C.ribbon(hat, .24, .012, 'iz_eski', 1 / .24))

    # ---- kenar eşyası
    def lastik(s, renk):
        return revolve([(0, .19), (0, .28), (.025, .31), (.165, .31), (.19, .28), (.19, .19)], 14, 'y', renk)

    def yigin(s, x, z, n):
        boya = s.R.choice(['alan_beyaz', 'alan_kirmizi', 'lastikk', 'lastikk'])
        p = []
        for i in range(n):
            renk = boya if i % 2 == 0 else 'lastikk'
            p.append(s.lastik(renk).move(s.R.uniform(-.03, .03), i * .19, s.R.uniform(-.03, .03)))
        s.koy(p, x, z)

    def lastik_duvari(s, x, z, adet, don):
        a = math.radians(don)
        for i in range(adet):
            k = (i - (adet - 1) / 2) * .64
            s.yigin(x + k * math.cos(a), z + k * math.sin(a), s.R.choice([3, 4, 4, 5]))
        s.engel(x, z, adet * .64, .85, .62, -don)

    def konteyner(s, x, z, don, renk):
        p = [rbox(5.94, 2.35, 2.32, .01, 1, renk).move(0, 1.38, 0)]
        for sx in (-1, 1):
            for sz in (-1, 1):
                p.append(rbox(.16, 2.59, .16, .01, 1, renk + 'k').move(sx * 2.95, 1.295, sz * 1.14))
            for h in (.09, 2.50):
                p.append(rbox(.14, .16, 2.2, .01, 1, renk + 'k').move(sx * 2.95, h, 0))
        for sz in (-1, 1):
            for h in (.09, 2.50):
                p.append(rbox(5.8, .16, .12, .01, 1, renk + 'k').move(0, h, sz * 1.16))
            # oluklu sac: dik nervürler
            for i in range(20):
                p.append(rbox(.13, 2.24, .05, .012, 1, renk).move(-2.66 + i * .28, 1.30, sz * 1.18))
        for k in (-.72, -.28, .28, .72):
            p.append(cyl(.018, 2.3, 6, 'y', 'lambadirek').move(3.02, 1.30, k))
        s.koy(p, x, z, don)
        s.engel(x, z, 6.06, 2.6, 2.44, don)

    def cop(s, x, z, don):
        p = [rbox(1.32, .82, .98, .03, 1, 'copyesil').move(0, .68, 0),
             rbox(1.38, .06, 1.04, .02, 1, 'copyesil').move(0, 1.12, 0),
             rbox(1.30, .12, .80, .05, 1, 'copyesil').move(0, 1.18, 0)]
        p += [cyl(.09, .05, 10, 'x', 'lastikk').move(sx * .52, .10, sz * .38) for sx in (-1, 1) for sz in (-1, 1)]
        s.koy(p, x, z, don)
        s.engel(x, z, 1.4, 1.25, 1.05, don)

    def kenar(s):
        # köşelerde konteyner, iki girişin (batı z -14..0, doğu z -8..8) önü açık
        s.konteyner(-33.2, 33.8, 4, 'konteyner_m')
        s.konteyner(-26.4, 34.6, -2, 'konteyner_k')
        s.konteyner(33.8, -31.5, 86, 'konteyner_k')
        for x, z, n, d in ((-10, YARI, 9, 0), (14, YARI, 7, 2), (-16, -YARI, 8, 0), (12, -YARI, 10, -1),
                           (-YARI, 17, 8, 90), (-YARI, -25, 6, 90), (YARI, 22, 9, 90), (YARI, -18, 6, 90)):
            s.lastik_duvari(x, z, n, d)
        for x, z, d in ((-YARI, 9, 90), (-YARI, 25.5, 92), (YARI, 13, 88), (YARI, 31, 90), (YARI, -12, 91),
                        (24, YARI, 0), (2, -YARI, 1), (24, -YARI, -2)):
            s.esyakoy('concrete_road_barrier_02', x, z, d)
        s.cop(-30.5, -35.6, 3)
        s.cop(-28.8, -35.4, -5)
        s.esyakoy('trashbag', -27.4, -35.2, 40, 'd')
        for x, z in ((-20.5, 36), (-21.3, 35.4), (29.6, 35.6), (30.5, 36.2), (30.1, 35.0), (-35.4, -31)):
            s.esyakoy('old_tyre', x, z, s.R.uniform(0, 360), 'd')
        for x, z in ((-23.5, 36.4), (-22.9, 36.9)):
            s.esyakoy('wooden_crate_01', x, z, s.R.uniform(0, 90), 'd')
        # dubalar: girişlerin iki yanı ve bariyer uçları, çarpınca devrilir
        for x, z in ((-35.8, 2.2), (-35.4, 4.0), (-35.8, -16.4), (-35.3, -18.0), (35.8, 9.6), (35.2, 11.0), (35.6, -9.8),
                     (20.4, 35.6), (-4.4, 35.4), (-9.6, -35.5), (5.2, -35.3), (28.4, -35.0)):
            s.esyakoy('duba', x + s.R.uniform(-.2, .2), z + s.R.uniform(-.2, .2), s.R.uniform(0, 360), 'd')

    def projektorler(s):
        """Dört köşede 11 m direk, ikişer başlık. Işık ortaya bakar."""
        for x, z in ((-37.4, 28.5), (36.9, 35.5), (37.2, -36.6), (-36.8, -36.6)):
            c = s.yer(x, z)
            don = math.degrees(math.atan2(-x, -z))
            p = [rbox(.7, .5, .7, .03, 1, 'betondirek').move(0, .2, 0),
                 revolve([(0, .11), (5.5, .085), (11, .06)], 10, 'y', 'lambadirek').move(0, .4, 0),
                 tube([(-.75, 11.2, 0), (.75, 11.2, 0)], .04, 8, 'lambadirek')]
            for k in (-.52, .52):
                p += [rbox(.62, .46, .16, .02, 1, 'lambadirek').rot('x', 24).move(k, 11.1, .12),
                      rbox(.54, .38, .02, .005, 1, 'lambacam').rot('x', 24).move(k, 11.065, .205)]
            s.koy(p, x, z, don)
            s.engel(x, z, .7, 6, .7)
            h = s.y(c) + 11.0
            hedef = s.yer(x * .12, z * .12)
            s.isik.append(dict(x=float(c[0]), y=h, z=float(c[1]), hx=float(hedef[0]), hy=s.y(hedef), hz=float(hedef[1])))


def duba():
    """Devrilen trafik dubası (taban y=0)."""
    return [rbox(.36, .035, .36, .02, 1, 'lastikk').move(0, .018, 0),
            revolve([(.03, .135), (.24, .098)], 14, 'y', 'duba'),
            revolve([(.24, .099), (.38, .074)], 14, 'y', 'alan_beyaz'),
            revolve([(.38, .074), (.62, .030), (.64, 1e-4)], 14, 'y', 'duba')]


def kur(C, zemin):
    s = Alan(C)
    s.asfalt(zemin)
    s.cizgiler()
    s.yama_ve_iz()
    s.kenar()
    s.projektorler()
    for e in s.cols + s.props:
        d = math.hypot(e['x'] - s.o[0], e['z'] - s.o[1])
        assert d > R_BOS, ('ortada eşya', e)
    print('yanlama alanı: eşya', len(s.props), 'engel', len(s.cols), 'projektör', len(s.isik))
    return s
