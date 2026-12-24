"""Park etmiş sade arabalar.

Oyuncu arabasının ince modeli (out/car_<ad>.ymesh) yandan, üstten, önden ve arkadan dokuya basılır;
aynı yüzeyden türeyen sade kabuk bu dokuyu giyer. Önce car_inside.py çalışmış olmalı.
Çıktı: out/park_<ad>.ymesh (yakin_0..3, uzak_0..3: dört plaka) ve Art/Textures/park_<ad>_{d,n,m}.png
"""
import json
import struct
import sys

import fast_simplification
import numpy as np
from numba import njit
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter
from scipy.spatial import ConvexHull

from car_body import SPECS, Body
from car_parts import DET
from geo import Mesh, clip, cyl, extrude, grad, merge, nrm, orient, polygonize, revolve, rbox, rmax, rmin, save
from make_tex import font

TEX = '../Assets/_Game/Art/Textures/'
S = 2048
PX = 2.42e-3            # bir doku noktasının metre karşılığı
PLAKA = ['34 SOKAK 12', '34 KOMSU 08', '34 VAPUR 45', '34 SIMIT 90']   # beş harfli: gerçek plaka olamaz
JANT = {'atmaca': 'rim_sac', 'poyraz': 'rim_yildiz', 'lodos': 'rim_alti'}

# malzeme: (sRGB renk, metal, pürüzsüzlük)
MAT = {
    'paint': ((255, 255, 255), .30, .76), 'glass': ((9, 11, 12), 0, .95), 'void': ((5, 5, 5), 0, .1),
    'under': ((10, 10, 10), 0, .15), 'underm': ((30, 28, 26), .3, .3), 'rubber': ((14, 14, 14), 0, .35),
    'black': ((16, 16, 17), 0, .35), 'blackplastic': ((25, 25, 26), 0, .38), 'blackgloss': ((10, 10, 11), 0, .8),
    'chrome': ((205, 206, 210), .9, .85), 'steel': ((107, 108, 112), .9, .5), 'rim': ((186, 188, 193), .85, .62),
    'rimlip': ((215, 216, 220), .9, .8), 'lampback': ((120, 122, 126), .6, .85), 'reflector': ((225, 226, 230), .7, .9),
    'bulb_head': ((250, 248, 240), 0, .9), 'bulb_head_l': ((250, 248, 240), 0, .9), 'tail_red': ((128, 8, 11), 0, .88),
    'tail_amber': ((200, 82, 12), 0, .88), 'tail_white': ((205, 206, 208), 0, .88), 'neonnut': ((90, 90, 92), .8, .6),
}
# atlastaki düz renk kareleri
KARE = {'boya': 'paint', 'siyah': 'blackplastic', 'karanlik': 'void', 'krom': 'chrome', 'lastik': 'rubber'}


def oku(ad):
    """ymesh: (düğüm adı, malzeme, üçgen köşeleri, köşe normalleri)"""
    b = open(f'out/{ad}.ymesh', 'rb').read()
    n0 = 8 + struct.unpack('<i', b[4:8])[0]
    for n in json.loads(b[8:n0])['nodes']:
        o = n0 + n['offset']
        v = np.frombuffer(b, '<f4', n['nv'] * 3, o).reshape(-1, 3) + np.array(n['pivot'])
        nn = np.frombuffer(b, '<f4', n['nv'] * 3, o + n['nv'] * 12).reshape(-1, 3)
        i = np.frombuffer(b, '<i4', n['ni'], o + n['nv'] * 32)
        for s in n['subs']:
            t = i[s['start']:s['start'] + s['count']].reshape(-1, 3)
            yield n['name'], s['mat'], v[t], nn[t]


@njit(cache=True)
def tara(P, D, N, M, W, H):
    """Üçgenleri derinlik sırasıyla çizer: malzeme, derinlik, normal."""
    z = np.full((H, W), -1e9)
    mat = np.full((H, W), -1)
    nor = np.zeros((H, W, 3), np.float32)
    for k in range(len(P)):
        ax, ay, bx, by, cx, cy = P[k, 0, 0], P[k, 0, 1], P[k, 1, 0], P[k, 1, 1], P[k, 2, 0], P[k, 2, 1]
        a = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay)
        if abs(a) < 1e-9:
            continue
        x0, x1 = max(int(np.floor(min(ax, bx, cx))), 0), min(int(np.ceil(max(ax, bx, cx))), W - 1)
        y0, y1 = max(int(np.floor(min(ay, by, cy))), 0), min(int(np.ceil(max(ay, by, cy))), H - 1)
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                px, py = x + .5, y + .5
                u = ((bx - px) * (cy - py) - (cx - px) * (by - py)) / a
                v = ((cx - px) * (ay - py) - (ax - px) * (cy - py)) / a
                w = 1 - u - v
                if u < -1e-6 or v < -1e-6 or w < -1e-6:
                    continue
                d = u * D[k, 0] + v * D[k, 1] + w * D[k, 2]
                if d > z[y, x]:
                    z[y, x] = d
                    mat[y, x] = M[k]
                    for q in range(3):
                        nor[y, x, q] = u * N[k, 0, q] + v * N[k, 1, q] + w * N[k, 2, q]
    return z, mat, nor


class Bakis:
    """Dik bir bakış ve atlastaki yeri. u, v: gövde eksenleri; d: bakılan eksen; sg: bakış yönü."""

    def __init__(s, ad, u, v, d, sg, u0, v0, w, h, x, y):
        s.ad, s.u, s.v, s.d, s.sg, s.u0, s.v0, s.w, s.h, s.x, s.y = ad, u, v, d, sg, u0, v0, w, h, x, y

    def nokta(s, p):
        """Metreden bakış noktasına (alttan yukarı)."""
        return np.stack([(p[..., s.u] - s.u0) / PX, (p[..., s.v] - s.v0) / PX], -1)

    def uv(s, p):
        q = s.nokta(p)
        return np.stack([(q[..., 0] + s.x) / S, 1 - (s.y + s.h - q[..., 1]) / S], -1)


def bakislar(b):
    z0 = float(b.p['rear'][3][1]) - .13
    return [Bakis('yan', 2, 1, 0, 1, z0, .10, 2040, 580, 4, 4),
            Bakis('ust', 2, 0, 1, 1, z0, -.02, 2040, 420, 4, 590),
            Bakis('on', 0, 1, 2, 1, -.02, .10, 420, 580, 4, 1016),
            Bakis('arka', 0, 1, 2, -1, -.02, .10, 420, 580, 432, 1016)]


TEKER = (1080, 1230, 208)      # atlasta teker yüzü: merkez x, y ve lastik yarıçapı
PLAKA_YER = (1310, 1016, 416, 92)


def kare_uv(ad):
    i = list(KARE).index(ad)
    return np.array([(1330 + i * 64) / S, 1 - 1450 / S])


def yuzey(k, b):
    """Dokunun basıldığı alan (gövde ve varsa öne çıkan tampon) ve yalnız tampon."""
    p = b.p
    if p['bumper'] == 'skin':
        return b, None
    y0, y1 = p['bumpY']

    def kiris(x, y, z):
        d = 9.
        for sg, cz in ((1, 1.62), (-1, -1.66)):
            q = rmax(b.lower(x, np.clip(y, .40, .52), z) - .050, np.abs(y - (y0 + y1) / 2) - (y1 - y0) / 2, .018)
            d = np.minimum(d, rmax(q, (cz - z) * sg, .02))
        return d
    return (lambda x, y, z: np.minimum(b(x, y, z), kiris(x, y, z))), kiris


def gurultu(sh, s, tohum):
    n = gaussian_filter(np.random.default_rng(tohum).normal(size=sh), s, mode='wrap')
    return n / n.std()


def doku(k, b, alan, B):
    """İnce modeli atlasa basar."""
    p = b.p
    T, N, M = [], [], []
    adlar = list(MAT)
    ay_z, ay_y = p['cowl'][0] - .235, p['cowl'][1] + .085
    for ad, mt, t, n in oku('car_' + k):
        if ad.startswith(('kit', 'interior', 'engine', 'hood/kit')) or mt in ('lens', 'plate', 'mirror'):
            continue
        c = t.mean(1)
        tut = c[:, 0] < .02
        if ad == 'door_fl':     # ayna dokuya girmez, sade modelde kendi parçası var
            tut &= ~((np.abs(c[:, 2] - ay_z) < .16) & (c[:, 1] > ay_y - .11)
                     & (-c[:, 0] > p['gb'] - p['tum'] * (c[:, 1] - .93) + .004))
        T.append(t[tut] * [-1, 1, 1])
        N.append(n[tut] * [-1, 1, 1])
        M.append(np.full(tut.sum(), adlar.index(mt) if mt in MAT else adlar.index('black')))
    T, N, M = np.vstack(T).astype(np.float64), np.vstack(N).astype(np.float64), np.concatenate(M)
    renk = np.array([MAT[a][0] for a in adlar], float)
    metal, puruz = np.array([MAT[a][1] for a in adlar]), np.array([MAT[a][2] for a in adlar])
    renk[adlar.index('chrome')] = (150, 150, 152)      # ince çıtalar gövde rengiyle çarpılır, koyu kalsın
    D = np.full((S, S, 3), 14.)
    NN = np.zeros((S, S, 3))
    NN[..., 2] = 1
    MS = np.zeros((S, S, 3))        # metal, kapanma, pürüzsüzlük
    MS[..., 1] = 1
    derin = {}
    for q in B:
        F = 2
        z, m, n = tara(q.nokta(T) * F, T[:, :, q.d] * q.sg, N, M, q.w * F, q.h * F)
        dolu = m >= 0
        kucult = lambda a: a.reshape(q.h, F, q.w, F, -1).mean((1, 3))
        agir = np.maximum(kucult(dolu[..., None].astype(float)), 1e-6)
        c = kucult(np.where(dolu[..., None], renk[m] ** 2.2, 0)) / agir
        c = c ** (1 / 2.2)
        me, sm = kucult(np.where(dolu, metal[m], 0)) / agir, kucult(np.where(dolu, puruz[m], 0)) / agir
        n = nrm(kucult(np.where(dolu[..., None], n, 0)))
        var = agir[..., 0] > .3
        zz = kucult(np.where(dolu, z, 0))[..., 0] / agir[..., 0]
        # yüzey noktası, sade kabuğun normali ve teğetleri
        yy, xx = np.mgrid[0:q.h, 0:q.w]
        P = np.zeros((q.h, q.w, 3))
        P[..., q.u], P[..., q.v], P[..., q.d] = (xx + .5) * PX + q.u0, (yy + .5) * PX + q.v0, zz * q.sg
        g = nrm(grad(alan, P[var]))
        eu, ev = np.eye(3)[q.u], np.eye(3)[q.v]
        t_ = nrm(eu - g * (g @ eu)[:, None])
        b_ = np.cross(g, t_)
        b_ *= np.sign(b_ @ ev)[:, None]
        nh = n[var]
        w = np.stack([(nh * t_).sum(1), (nh * b_).sum(1), np.maximum((nh * g).sum(1), .35)], -1)
        # iç köşeler koyulaşır
        dolgu = np.where(var, zz, np.median(zz[var]))
        ao = np.clip(1 - np.maximum(gaussian_filter(dolgu, 5) - dolgu, 0) * 22, .35, 1)
        # far ve stop çanağı: gökyüzü üstte, yer altta yansır
        far = np.isin(m[::F, ::F], [adlar.index('reflector'), adlar.index('lampback')])
        c[far] *= np.clip(.55 + .55 * n[far][:, 1:2], .25, 1)
        # sokak tozu: eteklerde ve tekerlek arkasında çamur, yatay yüzeylerde ince toz
        toz = np.zeros((q.h, q.w))
        lek = gurultu((q.h, q.w), 9, 3) * .6 + gurultu((q.h, q.w), 2.2, 4) * .4
        etek = np.clip((.52 - P[..., 1]) / .34, 0, 1) ** 1.6
        toz += np.clip(etek * (.85 + .35 * lek), 0, 1) * (q.ad != 'ust')
        if q.ad == 'ust':
            toz += np.clip(.26 + .13 * lek, 0, .6)
        else:
            toz += np.clip(.10 + .07 * lek, 0, .4)
        toz = np.clip(toz, 0, 1)[..., None]
        kir = np.array([196, 182, 162.]) / 255
        boyali = (c.mean(2, keepdims=True) > 100)
        c = np.where(boyali, c * (1 - .55 * toz * (1 - kir)), c + toz * (np.array([92, 84, 74.]) - c) * .38)
        sm = sm * (1 - .50 * toz)
        o = np.zeros((q.h, q.w, 3))
        o[..., 2] = 1
        o[var] = nrm(w)
        # boş noktalar en yakın dolu renkle dolsun ki kenarda iz kalmasın
        if (~var).any():
            from scipy.ndimage import distance_transform_edt
            i = distance_transform_edt(~var, return_distances=False, return_indices=True)
            c, me, sm, o, ao = c[tuple(i)], me[tuple(i)], sm[tuple(i)], o[tuple(i)], ao[tuple(i)]
        yer = (slice(q.y, q.y + q.h), slice(q.x, q.x + q.w))
        D[yer], NN[yer] = c[::-1], o[::-1]
        MS[yer] = np.dstack([me[..., 0], ao, sm[..., 0]])[::-1]
        derin[q.ad] = np.where(var, zz, -9)
    teker_doku(k, D, NN, MS, adlar, renk, metal, puruz)
    x, y, w, h = PLAKA_YER
    for i, yazi in enumerate(PLAKA):
        im = Image.new('RGB', (1040, 226), (232, 232, 229))
        d = ImageDraw.Draw(im)
        d.rounded_rectangle((4, 4, 1035, 221), 18, outline=(20, 20, 20), width=7)
        d.rounded_rectangle((8, 8, 100, 217), 12, fill=(18, 60, 150))
        d.text((54, 176), 'TR', font=font('Arial Bold.ttf', 44), fill='white', anchor='mm')
        d.text((572, 128), yazi, font=font('DIN Condensed Bold.ttf', 200), fill=(16, 16, 18), anchor='mm')
        D[y + i * 100:y + i * 100 + h, x:x + w] = np.asarray(im.resize((w, h), Image.LANCZOS))
        MS[y + i * 100:y + i * 100 + h, x:x + w] = (0, 1, .5)
    for ad, mt in KARE.items():
        u = kare_uv(ad) * S
        yer = (slice(int(S - u[1]) - 28, int(S - u[1]) + 28), slice(int(u[0]) - 28, int(u[0]) + 28))
        D[yer], MS[yer] = MAT[mt][0], (MAT[mt][1], 1, MAT[mt][2] * .85)
        NN[yer] = (0, 0, 1)
    D, NN = np.clip(D, 0, 255), NN * .5 + .5
    ms = Image.merge('RGBA', [Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)) for a in
                              (MS[..., 0], MS[..., 1], MS[..., 0] * 0, MS[..., 2])]).resize((S // 2, S // 2), Image.BOX)
    Image.fromarray(D.astype(np.uint8)).save(f'{TEX}park_{k}_d.png', optimize=True)
    Image.fromarray((NN * 255).astype(np.uint8)).save(f'{TEX}park_{k}_n.png', optimize=True)
    ms.save(f'{TEX}park_{k}_m.png', optimize=True)
    return derin


def teker_doku(k, D, NN, MS, adlar, renk, metal, puruz):
    """Jantın önden görünüşü ve lastik yanağı."""
    cx, cy, R = TEKER
    jr = R * .66
    T, N, M = [], [], []
    for ad, mt, t, n in oku('wheels'):
        if ad == JANT[k]:
            T.append(t)
            N.append(n)
            M.append(np.full(len(t), adlar.index(mt)))
    T, N, M = np.vstack(T).astype(np.float64), np.vstack(N).astype(np.float64), np.concatenate(M)
    F, w = 2, 2 * R + 8
    P = (np.stack([T[..., 2], T[..., 1]], -1) * jr + w / 2) * F
    z, m, n = tara(P, T[..., 0], N, M, w * F, w * F)
    yy, xx = np.mgrid[0:w * F, 0:w * F] / F + .25 - w / 2
    r = np.hypot(xx, yy) / R
    dolu = (m >= 0) & (r < .665)
    c = np.where(dolu[..., None], renk[m], 13.)
    isik = np.clip(.62 + .38 * n[..., 0:1], .3, 1)          # derin yerler koyu
    c = np.where(dolu[..., None], c * isik, c)
    me, sm = np.where(dolu, metal[m], 0), np.where(dolu, puruz[m] * .8, .28)
    yanak = r >= .665
    halka = 20 + 5 * (np.abs(r - .74) < .006) + 5 * (np.abs(r - .90) < .006)
    c = np.where(yanak[..., None], np.stack([halka, halka * .98, halka * .95], -1), c)
    toz = np.clip(.16 + .06 * gurultu(r.shape, 6, 5), 0, .4)[..., None]
    c = c + toz * (np.array([105, 96, 84.]) - c) * .6
    tn = np.where(dolu[..., None], np.stack([n[..., 2], n[..., 1], np.maximum(n[..., 0], .35)], -1), (0, 0, 1.))
    k2 = lambda a: a.reshape(w, F, w, F, -1).mean((1, 3))[::-1]
    yer = (slice(cy - w // 2, cy - w // 2 + w), slice(cx - w // 2, cx - w // 2 + w))
    D[yer], NN[yer] = k2(c), nrm(k2(tn))
    MS[yer] = np.dstack([k2(me), k2(np.ones_like(me)), k2(sm)])


def kes(m, poly, sg, z0):
    """Önden ya da arkadan görünen çokgeni keser: (iç, dış). Yalnız çokgene değen üçgenler bölünür."""
    q = np.array(poly, float)
    lo, hi = m.v[m.f].min(1), m.v[m.f].max(1)
    degen = ((lo[:, :2] < q.max(0)) & (hi[:, :2] > q.min(0))).all(1) & ((hi[:, 2] > z0) if sg > 0 else (lo[:, 2] < z0))
    dis = [Mesh(m.v, m.n, m.f[~degen], m.uv).compact()]
    m = Mesh(m.v, m.n, m.f[degen], m.uv).compact()
    for n, d in bolge(poly, sg, z0):
        s = m.v @ n + d
        if (s > 0).any():
            dis.append(clip(m, s, False))
            m = clip(m, s, True)
    return m, merge(dis)


def bolge(poly, sg, z0):
    """Önden (sg 1) ya da arkadan (sg -1) bakışta çokgenin ve z sınırının kesme çizgileri."""
    q = np.array(poly, float)
    q = q[ConvexHull(q).vertices]
    out = [(np.array([0, 0, -sg]), sg * z0)]
    for a, b in zip(q, np.roll(q, -1, 0)):
        t = b - a
        n = np.array([t[1], -t[0]]) / np.hypot(*t)
        out.append((np.array([n[0], n[1], 0]), -float(n @ a)))
    return out


def teker(b, seg, sade):
    """Dış yüzü +x, merkezi sıfırda."""
    p = b.p
    r, w, j = p['tyreR'], p['tyreW'], p['tyreR'] * .66
    if sade:
        yuz = [(.34 * w, 1e-4), (.46 * w, j), (.48 * w, .92 * r), (.38 * w, r)]
    else:
        yuz = [(.30 * w, 1e-4), (.27 * w, .55 * j), (.35 * w, .92 * j), (.47 * w, j), (.50 * w, .88 * r), (.46 * w, .96 * r), (.38 * w, r)]
    m = revolve(yuz[::-1], seg, 'x', 'park_parca', sharp=50)
    cx, cy, R = TEKER
    m.uv = np.c_[(cx + m.v[:, 2] / r * R) / S, 1 - (cy - m.v[:, 1] / r * R) / S]
    s = revolve([(.38 * w, r), (-.42 * w, r), (-.46 * w, .7 * r)], seg, 'x', 'park_parca', sharp=50)
    s.uv[:] = kare_uv('lastik')
    return merge([disa(m, (1, 0, 0)), disa(s, None)])


def disa(m, yon):
    """Normaller dışarı baksın."""
    ref = np.tile(np.array(yon, float), (len(m.v), 1)) if yon else m.v * [0, 1, 1]
    if (m.n * ref).sum() < 0:
        m.n = -m.n
    return orient(m)


def boya_uv(m, ad):
    m.uv = np.tile(kare_uv(ad), (len(m.v), 1))
    return m


def kabuk(b, alan, kiris, B, derin, hedef):
    """Sade gövde: seyreltilir, alana oturtulur, her üçgen en iyi gördüğü bakıştan doku alır."""
    p = b.p
    uzak = hedef < 2000
    h = .045 if uzak else .020
    m = polygonize(b, (0, .10, p['rear'][3][1] - .16), (1.05, 1.46, p['front'][3][1] + .16), h, half=True, relax=3)
    for c in (p['axF'], p['axR']):
        m = clip(m, np.where(m.v[:, 0] > .40, np.hypot(m.v[:, 2] - c, m.v[:, 1] - p['tyreR']) - p['archR'], 1.), False)
    m = seyrelt(m, b, hedef // 2)
    # farlar, sinyal, ızgara ve stop ayrı malzeme: gövde rengi onları boyamasın
    d, parca = DET[b.k], []
    c = m.v[m.f].mean(1)
    sar = p['bowF'] + .075
    zf, zr = p['front'][2][1] - sar, p['rear'][2][1] + sar
    bol = lambda sec: Mesh(m.v, m.n, m.f[sec], m.uv).compact()
    on, arka, kalan = bol(c[:, 2] > zf - .15), bol(c[:, 2] < zr + .15), bol((c[:, 2] <= zf - .15) & (c[:, 2] >= zr + .15))
    for poly in (d['head'], d['ind'], d['grille']):
        if poly:
            ic, on = kes(on, poly, 1, zf)
            parca.append(giydir(ic, 'park_parca', B[2:3], derin))
    ic, arka = kes(arka, d['tail'], -1, zr)
    parca.append(giydir(ic, 'park_parca', B[3:4], derin))
    out = [giydir(merge([on, arka, kalan]), 'park_boya', B, derin)] + parca
    if kiris:       # öne çıkan tampon da gövde renginde değil
        y0, y1 = p['bumpY']
        for i, (z0, z1) in enumerate(((1.55, 2.25), (-2.25, -1.60))):
            q = polygonize(kiris, (0, y0 - .03, z0), (1., y1 + .03, z1), .035 if uzak else .016, half=True)
            q = clip(q, b(q.v[:, 0], q.v[:, 1], q.v[:, 2]), False, -.006)
            q = seyrelt(q, kiris, 50 if uzak else 230)
            ust = np.abs(nrm(q.n[q.f].sum(1))[:, 1]) > .75
            out.append(boya_uv(Mesh(q.v, q.n, q.f[ust], q.uv, 'park_parca').compact(), 'siyah'))
            out.append(giydir(Mesh(q.v, q.n, q.f[~ust], q.uv).compact(), 'park_parca', [B[0], B[2 + i]], derin))
    return out


def seyrelt(m, alan, hedef):
    v, f = fast_simplification.simplify(m.v.astype(np.float32), m.f.astype(np.int32), target_count=hedef, agg=3)
    v = v.astype(float)
    v[np.abs(v[:, 0]) < 2e-3, 0] = 0
    return orient(Mesh(v, nrm(grad(alan, v)), f)).compact()


def giydir(m, ad, B, derin):
    """Üçgen başına bakış seçer, köşeleri bakış sınırında ayırır."""
    t, n = m.v[m.f], nrm(m.n[m.f].sum(1))
    c = t.mean(1)
    puan = []
    for q in B:
        s = n[:, q.d] * q.sg
        i = np.clip(q.nokta(c).astype(int), 0, [q.w - 1, q.h - 1])
        gizli = derin[q.ad][i[:, 1], i[:, 0]] - c[:, q.d] * q.sg
        puan.append(s - 2 * ((gizli > .035) | (gizli < -.3)) + (.12 if q.ad == 'yan' else 0))
    sec = np.argmax(puan, 0)
    out = []
    for i, q in enumerate(B):
        if (sec == i).any():
            a = Mesh(m.v, m.n, m.f[sec == i], m.uv).compact()
            a.uv = q.uv(a.v)
            out.append(a)
    r = merge(out, ad)
    alt = r.n[r.f].mean(1)[:, 1] < -.75       # taban karanlık
    if alt.any():
        a, r = Mesh(r.v, r.n, r.f[alt], r.uv).compact(), Mesh(r.v, r.n, r.f[~alt], r.uv).compact()
        r = merge([r, boya_uv(a, 'karanlik')], ad)
    r.mat = ad
    return r


def camurluk(b, seg):
    """Davlumbaz içi: tekerin arkasından gökyüzü görünmesin."""
    p, o = b.p, []
    for c in (p['axF'], p['axR']):
        a = np.radians(np.linspace(-28, 208, seg + 1))
        R = p['archR']
        y, z = p['tyreR'] + R * np.sin(a), c + R * np.cos(a)
        x1 = b.half(z, np.clip(y, .2, 1.)) - .004
        V = np.vstack([np.c_[np.full(seg + 1, .40), y, z], np.c_[x1, y, z], [[.40, p['tyreR'], c]]])
        i, k = np.arange(seg), seg + 1
        f = np.vstack([np.c_[i, i + k, i + k + 1], np.c_[i, i + k + 1, i + 1], np.c_[i, i + 1, np.full(seg, 2 * k)]])
        N = np.vstack([np.c_[0 * a, -np.sin(a), -np.cos(a)]] * 2 + [[[1, 0, 0]]])
        m = orient(Mesh(V, N, f, mat='park_parca'))
        o.append(boya_uv(m, 'karanlik'))
    return merge(o)


def ayna(b, sade):
    p = b.p
    z, y = p['cowl'][0] - .235, p['cowl'][1] + .085
    x = float(p['gb'] - p['tum'] * (y - .93))
    siyah = b.k == 'atmaca'
    kap = rbox(.196, .120, .100, .030, 0 if sade else 1, 'park_parca' if siyah else 'park_boya')
    o = [boya_uv(kap, 'siyah' if siyah else 'boya').rot('y', -10).move(x + .150, y + .005, z)]
    if not sade:
        cam = rbox(.170, .096, .004, .001, 0, 'park_parca').rot('y', -10)
        o.append(boya_uv(cam, 'krom').move(x + .150 + .0095, y + .005, z - .0505))
        o.append(boya_uv(rbox(.09, .03, .05, .004, 0, 'park_parca'), 'siyah').move(x + .035, y - .035, z + .02))
    return o


def plaka(k, no):
    """İnce modeldeki plakanın yerine, atlastaki dört plakadan biri."""
    x, y, w, h = PLAKA_YER
    y += no * 100
    o = []
    for ad, mt, t, n in oku('car_' + k):
        if mt != 'plate':
            continue
        v, nn = t.reshape(-1, 3), nrm(n.reshape(-1, 3).mean(0))
        lo, hi = v.min(0), v.max(0)
        sg = 1 if nn[2] > 0 else -1
        z_ = v[:, 2].mean() + sg * .003
        v = np.array([[lo[0], lo[1], z_], [hi[0], lo[1], z_], [hi[0], hi[1], z_], [lo[0], hi[1], z_]])
        u = np.array([0, 1, 1, 0]) if sg < 0 else np.array([1, 0, 0, 1])
        uv = np.c_[(x + u * w) / S, 1 - (y + np.array([1, 1, 0, 0]) * h) / S]
        o.append(orient(Mesh(v, np.tile([0, 0, sg], (4, 1)), [[0, 1, 2], [0, 2, 3]], uv, 'park_parca')))
    return o


def uret(k):
    b = Body(k)
    p = b.p
    alan, kiris = yuzey(k, b)
    B = bakislar(b)
    derin = doku(k, b, alan, B)
    dug, not_ = [], []
    for ad, hedef, seg in (('yakin', 4000, 24), ('uzak', 760, 10)):
        sade = ad == 'uzak'
        ms = kabuk(b, alan, kiris, B, derin, hedef) + [camurluk(b, 5 if sade else 14)] + ayna(b, sade)
        for c in (p['axF'], p['axR']):
            ms.append(teker(b, seg, sade).move(p['track'], p['tyreR'], c))
        tam = [q for m in ms for q in (m, m.mirror())]
        dar = lambda mt: merge([q for q in tam if q.mat == mt], mt)
        for no in range(4):
            dug.append((f'{ad}_{no}', (0, 0, 0), [dar('park_boya'), dar('park_parca')] + plaka(k, no)))
        not_.append((ad, sum(len(m.f) for m in dug[-1][2])))
    save(f'out/park_{k}.ymesh', dug, {'title': p['title']})
    return k, not_


if __name__ == '__main__':
    import multiprocessing as mp
    with mp.get_context('fork').Pool(3) as h:
        for r in h.imap_unordered(uret, sys.argv[1:] or list(SPECS)):
            print(r)
