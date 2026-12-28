<p align="right"><a href="README.md">English</a> · <b>Türkçe</b></p>

<img src="docs/images/hero-tr.png" alt="EchoCancel: hoparlörün açık kalsın, yalnızca senin sesin gitsin. Uygulama penceresinde konuşurken yeşil olan halka görünüyor." width="100%">

<p align="center">
  <br>
  <a href="../../releases/latest"><img alt="Windows için indir" src="https://img.shields.io/badge/Windows_i%C3%A7in_indir-f0700c?style=for-the-badge"></a>
  &nbsp;
  <a href="../../releases/latest"><img alt="Son sürüm" src="https://img.shields.io/github/v/release/tolgayalkan/EchoCancel-for-Discord?style=for-the-badge&label=s%C3%BCr%C3%BCm&color=1a1a1c"></a>
  &nbsp;
  <a href="LICENSE"><img alt="MIT lisansı" src="https://img.shields.io/badge/lisans-MIT-1a1a1c?style=for-the-badge"></a>
</p>

# Discord için EchoCancel

**Kulaklık yerine hoparlör** kullanıyorsan mikrofonun hoparlörden çıkan her şeyi duyar. Arkadaşların oyununu, videolarını ve kendi seslerinin yankısını dinler.

EchoCancel hoparlörünün o an ne çaldığını birebir bilir ve bunu mikrofonundan canlı olarak çıkarır. Sustuğunda Discord'a sessizlik gider.

* **Oyun ya da video çalarken konuşabilirsin.** Bu yalnızca bir ses kapısı değil, gerçek yankı giderme (Chrome'un kullandığı WebRTC AEC3).
* **İlk hecen kesilmez.** Ses kapısı biraz önden bakar, sen başlamadan açılır.
* **Sorun olursa sessiz kalır.** Bir şey durursa Discord'a ham mikrofon sesin değil, sessizlik gider.
* **Her şey bilgisayarında kalır.** Sesin hiçbir yere gönderilmez, kaydedilmez. Yaklaşık %0,5 işlemci ve 25 MB RAM kullanır, ekran kartı istemez.

Discord'un kendi Yankı Engelleme'si yalnızca Discord'un çaldığı sesi bilir, Krisp ise arka plan gürültüsü içindir. Oyundan, tarayıcıdan ve müzikten gelen ses ikisinden de geçer.

## Farkı gör

<img src="docs/images/difference-tr.png" alt="Üç dalga: hoparlörün çaldığı, mikrofonun duyduğu ve Discord'a giden ses. Discord'a yalnızca senin sesin, yalnızca hoparlör çalarken de sessizlik gidiyor." width="100%">

<sub>Gerçek konuşma kayıtları, benzetilmiş bir odada (62 saniye). Gerçek oda daha zordur; <a href="#ölçülen-başarım">Ölçülen başarım</a> bölümüne bak.</sub>

## Uygulama

<img src="docs/images/app-tr.png" alt="Üç EchoCancel penceresi: turuncu halkayla hazır, yeşil halka, seviye çubukları ve bilgilerle konuşurken, bir de ayarlar ekranı" width="100%">

Saatin yanındaki simge de aynı durumu gösterir:

<img src="docs/images/states-tr.png" alt="Tepsi simgesinin renkleri: yeşil konuşuyorsun, turuncu hazır, sarı bekliyor, gri kapalı" width="100%">

## Kurulum

1. **[`EchoCancel-Setup` dosyasını indir](../../releases/latest)**, çalıştır ve **Evet → Kur → Son** de.
2. **Discord → Kullanıcı Ayarları → Ses ve Görüntü** bölümünde şunları seç:

   | Discord ayarı | Seç |
   |---|---|
   | Giriş Aygıtı | **CABLE Output (VB-Audio Virtual Cable)** |
   | Çıkış Aygıtı | hoparlörün |
   | Yankı Engelleme | kapalı |
   | Giriş Hassasiyeti | otomatik kapalı, çubuk neredeyse en solda |

3. Konuş. Sesin giderken halka yeşile döner.

> [!NOTE]
> Windows **“Windows bilgisayarınızı korudu”** diyebilir, çünkü kurulum dosyası imzalı değil. **Ek bilgi → Yine de çalıştır** de. Kaynak kodun tamamı bu depoda.

Kurulum, EchoCancel'in kullandığı ücretsiz sanal mikrofon [VB-CABLE](https://vb-audio.com/Cable/) yoksa onu da kurar. Windows sürücü için sorarsa **Yükle** de. Sonradan bir şey eksik kalırsa **Ayarlar → Kurulum kontrolü** bulur ve düzeltir.

EchoCancel Zoom, Teams, OBS ve oyun içi sohbetle de çalışır: mikrofon olarak **CABLE Output**'u seç.

## Güncellemeler

EchoCancel **Ayarlar**'ı açtığında yeni sürüm var mı diye bakar. Varsa en üstte güncelleme düğmesi çıkar. Tek tıkla indirir, SHA-256 özetini kontrol eder, kurar ve uygulamayı yeniden açar. Ayarların korunur, Windows bir kez izin ister.

Yalnızca GitHub'daki herkese açık sürüm bilgisini okur. **Ayarlar → Güncellemeleri denetle** ile kapatabilirsin.

> [!IMPORTANT]
> 0.3.0 kendini güncelleyemez. [Son sürümü](../../releases/latest) bir kez indirip eskisinin üzerine kur.

### Yenilikler

| Sürüm | Değişiklikler |
|---|---|
| **0.5.2** | Güncelleme denetimi haftada bir yerine **Ayarlar** açılınca yapılıyor, sonucu en üstte yazıyor. |
| 0.5.1 | Ekranda yaklaşık %45 daha az yer kaplayan pencere. Her boyutta okunan yeni tepsi simgesi. |
| 0.5.0 | Durum halkalı yeni arayüz. **Gelişmiş** bölümünde isteğe bağlı işlemci, RAM, gecikme ve seviye çubukları. |
| 0.4.2 | Daha net tilki simgesi. |
| 0.4.1 | Görev çubuğu düğmesinde durum rozeti. Haftada bir güncelleme denetimi. |
| 0.4.0 | Tüm ekranı paylaşınca sesin artık iki kez gitmiyor. Otomatik güncelleme. |
| 0.3.0 | Türkçe ve İngilizce ilk herkese açık sürüm. |

## Ayarlar

| Ayar | Ne yapar |
|---|---|
| **Koruma** | Hoparlör sesinin ne kadar sert engelleneceği. *Hafif* sesini daha az keser, ama biraz hoparlör sesi sızabilir. *Sıkı* hiç sızdırmaz, ama hoparlörle aynı anda konuşurken sesini kesebilir. |
| **Ses kapısı** | Sustuğunda Discord'u sessize alır. *Yüksek* kısık sesi de geçirir, ama klavye sesi açabilir. |
| **Gürültü azaltma** | Sürekli arka plan gürültüsünü siler. |
| **Kelime başı** | Kapının ne kadar önden baktığı. Aynı miktarda gecikme ekler. |
| **Otomatik kazanç** | Kısık gelen mikrofonu yükseltir. |
| **Açılışta yankıyı öğren** | İlk 2–3 saniye sessiz kalır, uyum sağlarken ses sızmaz. |
| **Ekran paylaşımı koruması** | Tüm ekranı paylaşınca sesinin yayın sesine karışmasını önler. Yalnızca başka bir uygulama aynı anda CABLE Input kullanacaksa kapat. |
| **Gelişmiş** | İşlemci, RAM ve gecikmeyi ya da seviye çubuklarını ana ekranda gösterir. Kabloyu da buradan seçersin. |

## Nasıl çalışır

<img src="docs/images/how-tr.png" alt="Şema: EchoCancel hoparlör sesinin birebir kopyasını ve mikrofondan gelen ses ile yankıyı alır, yankıyı siler, Discord'a yalnızca sesi gönderir" width="100%">

1. Hoparlör sesini doğrudan Windows'tan okur (WASAPI loopback).
2. Bunu mikrofonla hizalar; odadaki gecikmeyi ve aygıtların arasındaki küçük hız farkını da hesaba katar.
3. WebRTC AEC3 yankıyı siler, gürültü azaltma ve ses kapısı kalanı temizler.
4. Sonuç, Discord'un mikrofon olarak gördüğü VB-CABLE'a gider.

Mikrofonu çıkarırsan ya da kulaklığa geçersen EchoCancel sessizlik gönderir ve 1–3 saniyede kendini toparlar.

## Bilmende fayda var

* Hoparlör mikrofona senin kadar yüksek geliyorsa, ikisi aynı anda çalarken kelime başların yumuşayabilir. Hoparlörü biraz kıs ya da mikrofondan uzaklaştır.
* Yalnızca seçili hoparlörün sesi silinir. Başka bir çıkış aygıtından gelen ses geçer.
* Yüksek klavye sesi, ses kapısını bir anlığına açabilir.
* EchoCancel kapalıyken Discord'a sessizlik gider. Onsuz konuşmak için Discord'un giriş aygıtını yeniden mikrofonuna al.

## Ölçülen başarım

| | Sonuç |
|---|---|
| İşlemci ve bellek | yaklaşık %0,5 işlemci, 21–25 MB RAM (Windows 11, Logitech Brio 100, Realtek hoparlör) |
| Eklenen gecikme | toplam yaklaşık 70–100 ms |
| Silinen yankı, benzetim | uyum sağladıktan sonra 48 dB, kapıdan hiç hoparlör sesi geçmedi |
| Tüm ekran paylaşımı, Windows'ta ölçüldü | yayına sızan ses: 0.4.0'dan önce −15 dB, sonrasında yok |

Benzetimde gerçek konuşma, 45 ms yankı yolu ve 150 ppm saat kayması kullanıldı. Sonuçların tamamı: [`docs/simulation-results.txt`](docs/simulation-results.txt). Teknik notlar: [`docs/teknik-notlar-tr.md`](docs/teknik-notlar-tr.md).

Kaynaktan derleme adımları [İngilizce sayfada](README.md#measured-performance).

## Lisans

EchoCancel [MIT lisanslıdır](LICENSE). WebRTC Audio Processing Module (BSD-3-Clause, [SoundFlow](https://github.com/LSXPrime/SoundFlow) üzerinden), [NAudio](https://github.com/naudio/NAudio) (MIT), .NET (MIT) ve Figtree ile Outfit yazı tiplerini (OFL) kullanır. VB-CABLE, [VB-Audio](https://vb-audio.com/Cable/)'nun bağışla desteklenen yazılımıdır ve kurulum sırasında üreticisinden indirilir. Ayrıntılar: [`THIRD-PARTY-NOTICES.txt`](THIRD-PARTY-NOTICES.txt).

EchoCancel'in Discord ile bir bağlantısı yoktur.
