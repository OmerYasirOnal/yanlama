# Kaldığımız yer (24 Aralık 2026)

Oyun uçtan uca oynanıyor: garaj, sürüş, para, parça alma, hasar, tamir ve kayıt. Fizik `tools/surus.sh` tablosundaki bütün hedefleri geçiyor. v0.1 derlendi ve kendi kendine süren denemelerden geçti; yayımlanmadı, elle oynanmadı.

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

Sürüş, ağırlık ve parça hedefleri Unity açmadan ölçülür (yarım dakika):

```bash
tools/surus.sh              # kısa hâli: tools/surus.sh kisa
```

## Bilinen eksikler

- Sokakta hareketli araba ve insan yok. Park etmiş arabalar çarpınca kıpırdamaz, ezilmez.
- Atmaca'nın ön plakası 60 km/sa çarpmada yerinden kopuyor.
- Araba duvara sıkışınca takip kamerası balkonun altında kalıp görüşü kapatabiliyor.
- Dışarıdan bakınca sürücü koltuğu boş. Cam filmi tek başına gizlemiyor.
- Dengeli kalitede, 2560x1440'ta: ikindi cadde turu ortalama 78 kare/sn, en kötü %1 28 ms; gece yanlama alanı 65 kare/sn, 37 ms (hedef 60 ve 25). Bellek 2,5-2,6 GB (hedef 1,8). Ölçülürken bilgisayar yer yer yüklüydü.
- Oyun kolu sürüşte ve garajda yazıldı, gerçek kolla denenmedi.
- Kazanç ve fiyatlar hesapla ayarlandı, baştan sona oynanarak denenmedi. Sayılar `Ekonomi.cs` içinde.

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
| `car_park.py` | park etmiş sade arabalar, `car_inside.py` çıktısından |
| `trees.py`, `city.py` | ağaçlar ve mahalle |

Ardından Unity'de `CarPrefab.Build()`, `FxMats.Build()` ve `CityScene.Build()` çalıştırılır. `tools/shots.sh kur` mahalleyi kurup yedi açıdan görüntü alır.

## Fizik denemesi

`PhysTest.All(ids, full, level)` hızlanma, son hız, fren ve viraj değerlerini düzenleyicide ölçer. `level`: 0 Kolay, 1 Dengeli, 2 Simülasyon.
