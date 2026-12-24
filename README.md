# Yanlama

[![Kontrol](https://github.com/OmerYasirOnal/yanlama/actions/workflows/kontrol.yml/badge.svg)](https://github.com/OmerYasirOnal/yanlama/actions/workflows/kontrol.yml)

Bir Türk mahallesinde geçen, gerçekçi modifiye ve drift arabası oyunu. Unity 6 ve HDRP ile yapılıyor.

**Durum: yaklaşık %60. Henüz oynanamıyor.** Arabalar, mahalle ve sürüş fiziği hazır. Garaj, arayüz ve kameralar yazıldı ama hiç çalıştırılmadı. Geliştirmeye şimdilik ara verildi, devam edecek.

| | |
|---|---|
| ![Poyraz, gövde kitiyle](docs/img/poyraz.jpg) | ![Atmaca, arka kanatla](docs/img/atmaca.jpg) |
| ![Mahalle, gündüz](docs/img/mahalle-gunduz.jpg) | ![Mahalle, gece](docs/img/mahalle-gece.jpg) |
| ![Lodos'un motoru](docs/img/lodos-motor.jpg) | ![Sürücü koltuğu](docs/img/ic-mekan.jpg) |

Görüntüler Unity düzenleyicisinden alındı, oyun içi görüntü değil.

## Neredeyiz

Yüzdeler ölçüm değil, tahmindir.

| Bölüm | Tahmin | Durum |
|---|---|---|
| Üç araba, iç mekân, motor bölmesi, modifiye parçaları | %90 | Modellendi, düzenleyicide görüldü |
| Mahalle, yollar, dükkânlar, dört ayrı saat | %85 | Kuruldu. Son ışık ayarlarıyla yeniden kurulması gerekiyor |
| Sürüş fiziği (lastik, süspansiyon, turbo, vites, diferansiyel) | %80 | Kolay ve Dengeli düzeyler düzenleyicide ölçüldü. Simülasyon düzeyi denenmedi |
| Çarpma hasarı, duman, kıvılcım, lastik izi | %60 | Yazıldı, derleniyor. Çarpışmada denenmedi |
| Motor, turbo ve lastik sesi | %55 | Kodla üretiliyor. Dosyaya yazılıp izgesine bakıldı, kulakla ve oyunda denenmedi |
| Kameralar, garaj, modifiye ekranı, göstergeler, kayıt | %40 | Yazıldı, derleniyor. Hiç çalıştırılmadı (`garaj-arayuz` dalı) |
| Oynanabilir uygulama, akıcılık | %0 | Başlanmadı |

## Arabalar

Hepsi kurgu ve arkadan itiş. Değerler düzenleyicideki fizik denemesinden, fabrika haliyle:

| Araba | Güç | 0-100 | Son hız | 100-0 fren |
|---|---|---|---|---|
| Atmaca | 89 bg | 11,7 sn | 161 km/sa | 45 m |
| Poyraz | 243 bg | 7,5 sn | 242 km/sa | 42 m |
| Lodos | 205 bg | 7,6 sn | 222 km/sa | 45 m |

On parça üçer kademe geliştiriliyor, 21 ayar kaydırıcısı var (süspansiyon, turbo basıncı, kamber, diferansiyel, fren dengesi ve diğerleri).

## Kurulum

Gerekenler: [Unity 6000.3.29f1](https://unity.com/releases/editor/archive), Python 3, yaklaşık 6 GB boş yer. Yalnız macOS'ta (Apple M4 Pro) denendi.

```bash
git clone https://github.com/OmerYasirOnal/yanlama.git
cd yanlama
python3 tools/kur.py
```

`kur.py` 391 MB'lık bina modelini açar. **Unity'yi ilk kez açmadan önce çalıştır.** Sonra klasörü Unity Hub ile aç ve `Assets/_Game/Scenes/Mahalle.unity` sahnesine bak.

## Neyle yapıldı

- **Unity 6.3 ve HDRP 17.3**, Input System, UI Toolkit
- **Kendi araba fiziği** (`Assets/_Game/Scripts/Car/CarPhysics.cs`), saniyede 200 adım. Unity'nin hazır tekerlek bileşeni kullanılmıyor
- **Python ile üretilen modeller** (`tools/`): araba gövdeleri, binalar, jantlar ve ağaçlar koddan çıkıyor
- **Ses:** [OpenGameArt](https://opengameart.org) kayıtları (CC0), devire ve gaza göre karışımı `Assets/_Game/Scripts/Audio/` içinde
- **[Poly Haven](https://polyhaven.com)** dokuları, sokak eşyaları ve gökyüzü (CC0)

Kod Claude Code ile birlikte yazıldı.

## Yol haritası

Yapılacaklar [Issues](https://github.com/OmerYasirOnal/yanlama/issues) sayfasında. Sıradaki hedef **v0.1, ilk oynanabilir sürüm**:

1. Garaj ve arayüzü sahneye bağla, ilk kez çalıştır
2. Hasarı, sesi ve Simülasyon düzeyini oyunda dene
3. Akıcılığı ölç ve ayarla
4. Mac uygulamasını derle

Kaldığımız yer, komutlar ve bilinen eksikler: [docs/DURUM.md](docs/DURUM.md)

## Katkı

Issue açabilir ya da PR gönderebilirsin. Göndermeden önce `python3 tools/kontrol.py` çalıştır. Unity'de eklediğin her dosyanın `.meta` dosyasını da ekle.

## Lisans

Kod ve bu projede üretilen modeller [MIT](LICENSE). Hazır alınan içerik: [UCUNCU_TARAF.md](UCUNCU_TARAF.md).

## English

Yanlama ("drifting sideways") is a realistic street tuning and drift car game set in a Turkish neighbourhood, made with Unity 6.3 HDRP. It is about 60% done and **not playable yet**: cars, neighbourhood and driving physics exist, while the garage, UI and cameras are written but have never been run (branch `garaj-arayuz`). Development is paused and will continue.

To open it, clone the repo, run `python3 tools/kur.py` **before the first Unity launch**, then open the folder with Unity 6000.3.29f1. Code and models made here are MIT licensed. Third-party content is listed in [UCUNCU_TARAF.md](UCUNCU_TARAF.md).
