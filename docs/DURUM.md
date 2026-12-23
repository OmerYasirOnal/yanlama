# Kaldığımız yer (24 Aralık 2026)

Geliştirmeye ara verildi. Bu sayfa kaldığı yerden devam edecek kişi için.

## Dallar

- `main`: arabalar, mahalle, fizik, hasar, efekt ve ses kodu.
- `garaj-arayuz`: bunların üstüne oyun akışı, kameralar, garaj, arayüz, kayıt ve otomatik deneme. Taslak PR olarak açık.

## Devam ederken ilk adımlar

`garaj-arayuz` dalında, Unity düzenleyicisi açıkken:

```bash
tools/u.sh r
tools/u.sh e 'return Yanlama.EditorTools.GameScene.Setup();' 200
tools/u.sh e 'return Yanlama.EditorTools.GameScene.Assemble();' 200
tools/u.sh e 'return Yanlama.EditorTools.GameScene.Player();' 600
```

Sırasıyla derler, HDRP ve uygulama ayarlarını yapar, garajı ve oyunu sahneye ekler, Mac uygulamasını `Builds/` içine derler. **Son üçü hiç çalıştırılmadı**, hata çıkması beklenir. `u.sh` için [Unity CLI](https://unity.com) ve macOS'un zsh'ı gerekir.

Uygulama derlenince kendi kendine sürüp ekran görüntüsü alan sessiz deneme (o da çalıştırılmadı). Son sözcük `hepsi`, `garaj`, `sur`, `drift` ya da `carp` olabilir:

```bash
Builds/Yanlama.app/Contents/MacOS/Yanlama -otodeneme /tmp/yanlama-deneme hepsi
```

## Bilinen eksikler

- Devrilebilir eşyaların `Prop` betiği prefab'lara bağlanmadı: sahnede 257 nesnede "missing script" var, devrilen eşya yerine dönmez. Çözümü [#11](https://github.com/OmerYasirOnal/yanlama/issues/11) içinde.
- `Mahalle.unity` son ışık ayarlarıyla (gün batımı pozlaması, drift alanı asfaltı) yeniden kurulmadı.
- Simülasyon düzeyi (yardımsız) hiç denenmedi.
- Dengeli düzeyde fabrika haliyle arabalar, sert el freninden sonra spin atıyor. Modifiyeli olanlar 30 derece civarında 5-6 saniye yanlıyor.
- Lodos'un kaputu ve Poyraz'ın farı düzeltildi ama düzeltme sonrası görüntüsüne bakılmadı.
- 8 (devrilebilir eşya, kopan parça) ve 9 (araba) numaralı katmanlar kullanılıyor, Unity'de adları verilmedi.
- Derleme listesinde hâlâ şablon sahnesi var. `GameScene.Assemble()` bunu düzeltir.
- `Assets/OutdoorsScene.unity`, `Readme.asset` ve `TutorialInfo` şablondan kaldı, oyun kullanmıyor.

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
