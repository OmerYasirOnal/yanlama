# Kaldığımız yer (24 Aralık 2026)

Oyun 24 Aralık sabahı ilk kez hatasız çalıştı: garaj, sürüş, üç araba, hasar, kayıt ve dört ayrı saat uçtan uca deneniyor. Sıradaki hedef v0.1, ilk oynanabilir sürüm.

## Dallar

- `main`: arabalar, mahalle, fizik, hasar, efekt ve ses kodu.
- `garaj-arayuz`: bunların üstüne oyun akışı, kameralar, garaj, arayüz, kayıt ve otomatik deneme. Geliştirme burada sürüyor, taslak PR olarak açık.

## Kurmak ve denemek

Gerekenler: macOS, Unity 6000.3.29f1 ve [Unity CLI](https://unity.com).

```bash
tools/derle.sh              # Unity açmadan derleme denetimi, birkaç saniye
tools/unity.sh ac           # Unity'yi ekransız açar
tools/insa.sh sahne         # ayarları, mahalleyi, arabaları, garajı ve oyunu koddan yeniden kurar
tools/insa.sh uygulama      # Builds/Yanlama.app
tools/unity.sh kapat
```

Sahne, araba ve malzeme dosyaları koddan üretilir. Elle düzeltme, üreten betikte yapılır (`Assets/_Game/Editor/`), yoksa bir sonraki kurulumda kaybolur.

Kendi kendine süren sessiz deneme resimleri ve `rapor.txt` dosyasını verilen klasöre bırakır:

```bash
tools/dene.sh hepsi /tmp/yanlama-deneme             # ya da garaj, sur, drift, carp
tools/dene.sh tools/betik/mahalle.txt /tmp/mahalle  # betikle istenen araba, saat, yer ve açı
```

Betik komutları `Assets/_Game/Scripts/Game/TestBetik.cs` dosyasının başında yazılı, örnekler `tools/betik/` içinde.

## Bilinen eksikler

- Dengeli düzeyde yön ve gaz tuşu basılı tutulunca bütün arabalar 1,5 ile 2,5 saniyede spin atıyor: klavyeyle yanlama tutulamıyor.
- Gelişmiş parçalar bazı ölçülerde arabayı kötüleştiriyor (kaydıran arabada vites gidip geliyor, güçlü frende ABS geç bırakıyor).
- Boşaltma valfi, geri tepme ve egzoz alevi hiç tetiklenmiyor.
- Çarpınca sac katlanmıyor, yırtılmış gibi duruyor.
- İç mekân gündüz fazla karanlık, güneşlik görüşü kapatıyor.
- Öğle ışığı donuk, gün batımı soğuk. Sokaklar boş, bütün vitrinler aynı.
- 2560x1440'ta Dengeli kalitede sürüş ortalaması saniyede 48 kare (Apple M4 Pro). Hedef 60.
- Garaj kamerası arabayı arkadan ve panelin altında gösteriyor.

## Modelleri yeniden üretmek

Yalnız modelleri ya da mahalleyi değiştireceksen gerekir. Ara dosyalar (`raw/`, `tools/out/`) depoda yok, betikler yeniden üretir. Yazı içeren dokular macOS'un sistem yazı tiplerini kullanır. Bu zincir boş bir klasörden baştan sona denenmedi.

```bash
cd tools
python3.12 -m venv .venv
.venv/bin/python -m pip install -r requirements.txt
.venv/bin/python fetch_assets.py
```

| Betik | Ürettiği |
|---|---|
| `prep_textures.py`, `albedo.py`, `make_tex.py`, `city_tex.py`, `make_fx.py`, `sky.py` | dokular ve gökyüzü |
| `prep_models.py` | Poly Haven modelleri |
| `car_inside.py`, `wheels.py` | arabalar ve jantlar. `car_parts.py` tek başına çalıştırılırsa iç mekânı olmayan arabayı yazar, son çalışan `car_inside.py` olmalı |
| `trees.py`, `city.py` | ağaçlar ve mahalle |

Ardından Unity'de `CarPrefab.Build()`, `FxMats.Build()` ve `CityScene.Build()` çalıştırılır. `tools/shots.sh kur` mahalleyi kurup yedi açıdan görüntü alır.

## Fizik denemesi

`PhysTest.All(ids, full, level)` hızlanma, son hız, fren ve viraj değerlerini düzenleyicide ölçer. `level`: 0 Kolay, 1 Dengeli, 2 Simülasyon.
