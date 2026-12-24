# Yanlama

[![Kontrol](https://github.com/OmerYasirOnal/yanlama/actions/workflows/kontrol.yml/badge.svg)](https://github.com/OmerYasirOnal/yanlama/actions/workflows/kontrol.yml)

Bir Türk mahallesinde geçen, gerçekçi modifiye ve drift arabası oyunu. Unity 6 ve HDRP ile yapılıyor.

**Durum: oynanıyor, ama daha bitmedi.** Garajdan çıkıp mahallede ya da drift alanında yanlıyor, kazandığın parayla arabayı parça parça geliştiriyorsun. İndirilecek hazır sürüm henüz yok, denemek için Unity ile derlemek gerekiyor.

| | |
|---|---|
| ![Drift alanında yanlama](docs/img/yanlama.jpg) | ![Garaj](docs/img/garaj.jpg) |
| ![Çarşıdan geçiş](docs/img/carsi.jpg) | ![Drift alanı, gece](docs/img/gece.jpg) |
| ![Direğe çarpmış araba](docs/img/hasar.jpg) | ![Sürücü koltuğu](docs/img/ic-mekan.jpg) |

Görüntüler oyunun içinden.

## Neler var

- **Üç araba**, içi, motoru ve dışıyla. On parça üçer kademe geliştiriliyor; süspansiyon, turbo basıncı, kamber, diferansiyel ve fren dengesi dahil 21 ayar var.
- **Gerçekçi sürüş:** lastik, süspansiyon, turbo gecikmesi, vites ve diferansiyel ayrı ayrı hesaplanıyor. Üç düzey var: Kolay, Dengeli, Simülasyon.
- **Parça ağırlığı:** her parçanın kilosu ve yeri var. Öne takılan turbo burnu ağırlaştırıyor, arkadan çıkan koltuk kıçı daha kolay koparıyor. Garajda toplam kilo, ön ve arka denge, parça parça döküm var.
- **Çarpma hasarı:** sac hıza göre katlanıyor, tampon düşüyor, cam çatlıyor. Tamir garajda, parayla.
- **Mahalle:** dükkânlar, kaldırım kenarında park etmiş arabalar, ara sokaklar ve gece projektörle aydınlanan bir drift alanı; öğle, ikindi, gün batımı ve gece.

## Eksikler

- Sokakta hareketli araba ve insan yok.
- Oyun kolu sürüşte ve garajda çalışacak biçimde yazıldı ama gerçek kolla denenmedi.
- Apple M4 Pro'da, 2560x1440 ve Dengeli kalitede ortalama gündüz 78, gece drift alanında 65 kare/sn ölçüldü. Ara ara takılıyor, yaklaşık 2,6 GB bellek kullanıyor.
- Seslerin karışımı kulakla ayarlanmadı.

## Arabalar

Hepsi kurgu ve arkadan itiş. Değerler fizik denemesinden, içinde sürücüyle:

| Araba | Boş ağırlık | Güç | 0-100 | 400 m | 100-0 fren | Bütün parçalarla |
|---|---|---|---|---|---|---|
| Atmaca | 985 kg | 89 bg | 11,9 sn | 18,4 sn | 47 m | 280 bg, 0-100 5,1 sn |
| Poyraz | 1255 kg | 243 bg | 7,3 sn | 15,4 sn | 43 m | 484 bg, 0-100 4,8 sn |
| Lodos | 1400 kg | 205 bg | 7,7 sn | 15,5 sn | 43 m | 642 bg, 0-100 4,4 sn |

## Kurulum

Gerekenler: [Unity 6000.3.29f1](https://unity.com/releases/editor/archive), Python 3, yaklaşık 6 GB boş yer. Yalnız macOS'ta (Apple M4 Pro) denendi.

```bash
git clone https://github.com/OmerYasirOnal/yanlama.git
cd yanlama
python3 tools/kur.py
```

`kur.py` 391 MB'lık bina modelini açar. **Unity'yi ilk kez açmadan önce çalıştır.** Sonra klasörü Unity Hub ile açıp `Assets/_Game/Scenes/Mahalle.unity` sahnesini oynat, ya da uygulamayı derle:

```bash
tools/unity.sh ac && tools/insa.sh uygulama && tools/unity.sh kapat
open Builds/Yanlama.app
```

## Neyle yapıldı

- **Unity 6.3 ve HDRP 17.3**, Input System, UI Toolkit
- **Kendi araba fiziği** (`Assets/_Game/Scripts/Car/CarPhysics.cs`), saniyede 200 adım. Unity'nin hazır tekerlek bileşeni kullanılmıyor
- **Python ile üretilen modeller** (`tools/`): araba gövdeleri, binalar, jantlar ve ağaçlar koddan çıkıyor
- **Ses:** [OpenGameArt](https://opengameart.org) kayıtları (CC0), devire ve gaza göre karışımı `Assets/_Game/Scripts/Audio/` içinde
- **[Poly Haven](https://polyhaven.com)** dokuları, sokak eşyaları ve gökyüzü (CC0)

Kod Claude Code ile birlikte yazıldı.

## Yol haritası

Yapılacaklar [Issues](https://github.com/OmerYasirOnal/yanlama/issues) sayfasında. Sıradaki hedef **v0.1, indirilebilir ilk sürüm**:

1. Takılmaları ve bellek kullanımını azalt
2. Garaj ekranını yenile
3. Mac uygulamasını yayımla

Kaldığımız yer, komutlar ve bilinen eksikler: [docs/DURUM.md](docs/DURUM.md)

## Katkı

Issue açabilir ya da PR gönderebilirsin. Göndermeden önce `python3 tools/kontrol.py` çalıştır. Unity'de eklediğin her dosyanın `.meta` dosyasını da ekle.

## Lisans

Kod ve bu projede üretilen modeller [MIT](LICENSE). Hazır alınan içerik: [UCUNCU_TARAF.md](UCUNCU_TARAF.md).

## English

Yanlama ("drifting sideways") is a realistic street tuning and drift car game set in a Turkish neighbourhood, made with Unity 6.3 HDRP. It is **playable but unfinished**: you drift around the neighbourhood or a drift lot, earn money and upgrade the car part by part. There is no ready-made download yet, so you have to build it with Unity.

To open it, clone the repo, run `python3 tools/kur.py` **before the first Unity launch**, then open the folder with Unity 6000.3.29f1. Code and models made here are MIT licensed. Third-party content is listed in [UCUNCU_TARAF.md](UCUNCU_TARAF.md).
