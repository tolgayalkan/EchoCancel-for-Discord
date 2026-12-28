<p align="center">
  <img src="docs/images/banner.png" alt="EchoCancel — keep your speakers on, send only your voice to Discord" width="100%">
</p>

<p align="center">
  <a href="../../releases/latest"><img alt="Download for Windows" src="https://img.shields.io/badge/Download-Windows%2010%20%2F%2011-2ea44f?style=for-the-badge&logo=windows&logoColor=white"></a>
  &nbsp;
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/license-MIT-blue?style=for-the-badge"></a>
  &nbsp;
  <a href="#türkçe"><img alt="Türkçe" src="https://img.shields.io/badge/dil-T%C3%BCrk%C3%A7e-e30a17?style=for-the-badge"></a>
</p>

# EchoCancel

> 🆕 **v0.4.x is out** — fixes your voice leaking into Discord **full-screen share** audio, adds **automatic updates** and a new icon. Using v0.3.0? [Download the latest version](../../releases/latest) once by hand — from now on EchoCancel updates itself. · [What's new](#updates)
>
> 🇹🇷 **v0.4.x çıktı** — tüm ekran paylaşımında sesinin yayına gitmesi düzeltildi, **otomatik güncelleme** ve yeni simge geldi. v0.3.0 kullanıyorsan [son sürümü](../../releases/latest) bir kez elle indir; bundan sonra EchoCancel kendini güncelliyor. · [Yenilikler](#güncellemeler)

**Use your speakers *and* your mic in Discord — without everyone hearing your game, your YouTube video, or themselves.**

If you play or chat with **speakers instead of a headset**, everything that comes out of them — game sounds, music, videos, your friends talking — goes straight back into your microphone. Your friends hear an echo of themselves and your game on top of your voice. Discord's own *Echo Cancellation* only knows about Discord's own sound, and *Krisp* is built for background noise, so game audio, music and videos from other apps still get through.

**EchoCancel fixes that.** It listens to *exactly* what your speakers are playing and subtracts it from your microphone in real time, using the same **WebRTC AEC3** echo canceller that powers Chrome and Google Meet. Then it mutes the output while you're silent, so Discord gets **only your voice** — and true silence the rest of the time.

* 🎧 **No headset needed** — keep using your speakers and webcam / desk mic
* 🗣️ **Talk over a video or game and still be heard** — it's real echo cancellation, not just a noise gate
* 🔇 **Silence when you're quiet** — a voice gate with look-ahead so your first word isn't cut
* 🛡️ **Fail-safe** — if anything stops, Discord gets silence, never your raw echo-filled mic
* ⚡ **Light** — ~0.5 % CPU, ~25 MB RAM, no GPU, 100 % local, nothing is uploaded anywhere
* 🖱️ **One-click install** — sets up the virtual microphone for you; English / Türkçe interface

## See the difference

<p align="center">
  <img src="docs/images/before-after.png" alt="Waveforms: what the speakers play, what the mic hears (voice plus echo), and what Discord receives with EchoCancel (only the voice)" width="100%">
</p>

Top: what your speakers play. Middle: what your microphone picks up — your voice **plus** the speaker echo. Bottom: what Discord gets from EchoCancel — **only your voice**, and silence whenever only the speakers are playing (even right after a device restart at 54 s).
<sub>Real audio from the project's offline simulation: real speech recordings played through a synthetic room. A real room is harder; see [Performance](#performance-measured).</sub>

## How it works

<p align="center">
  <img src="docs/images/how-it-works.png" alt="Diagram: speakers are copied via WASAPI loopback into EchoCancel, which removes the echo from the microphone and sends only your voice to Discord through VB-CABLE" width="100%">
</p>

* **Real echo cancellation, not just a gate** – EchoCancel knows exactly what your speakers play, so it can remove it even *while* you talk.
* **Delay and clock-drift compensation** – the mic, speakers and virtual cable run on different hardware clocks; EchoCancel keeps them aligned.
* **Recovers by itself** when you unplug or replug your mic or switch between speakers and headphones.

## The app

<p align="center">
  <img src="docs/images/general.png" width="270" alt="EchoCancel main window: a large orange ring with the fox icon and the word Ready">
  &nbsp;&nbsp;&nbsp;
<img src="docs/images/advanced.png" width="270" alt="EchoCancel while you talk: green ring, audio level bars, CPU, RAM and delay">
  <img src="docs/images/settings.png" width="270" alt="EchoCancel settings: language, start with Windows, updates, screen-share protection, voice gate">
</p>
<p align="center"><sub><b>Ready</b> (orange) · <b>on air</b> (green), here with the optional audio levels and CPU / RAM / delay line · <b>Settings</b></sub></p>

It lives in the tray next to the clock. The icon colour shows the state: **grey** off · **amber** starting / learning the echo · **orange** ready · **green** you're on air.

## Install (one click)

1. Download **`EchoCancel-Setup-x.y.z.exe`** from [Releases](../../releases/latest) and run it → **Yes → Install → Finish**.
   * The .NET runtime is included; nothing else to install.
   * If the free **VB-CABLE** virtual audio cable is missing, setup downloads it from the official site ([vb-audio.com](https://vb-audio.com/Cable/)) and installs it. If Windows asks to install a driver, click **Install**.
   * If VB-CABLE made itself the default Windows speaker/mic, setup puts your real devices back.
2. In **Discord → User Settings → Voice & Video**:
   * **Input Device:** `CABLE Output (VB-Audio Virtual Cable)`
   * **Output Device:** your speakers (same as in EchoCancel)
   * **Echo Cancellation:** off · **Input Sensitivity:** turn off automatic, slide almost all the way left
3. Click the fox icon next to the clock (orange = ready, green = you are talking) to open EchoCancel. Done.

## Updates

**EchoCancel updates itself (from v0.4.0 on).** Once a week (shortly after start, if a week has passed since the last check) it checks this repository's [latest release](../../releases/latest). When a new version is out:

1. A notification pops up next to the clock: *“EchoCancel vX.Y.Z is available”*. An **Update** button also appears in the app window and in the tray menu.
2. One click downloads the installer, checks its size and **SHA-256** against GitHub, and installs it silently. Windows asks for permission once (**Yes**).
3. EchoCancel closes, updates and **reopens by itself**. Your settings are kept.

Nothing is sent anywhere: the app only reads the public release information from GitHub. You can turn the check off in **Settings → Check for updates**, or check manually with the button below it.

> ⚠️ **Coming from v0.3.0 or older?** Those versions can't update themselves. Download the latest `EchoCancel-Setup-x.y.z.exe` from [Releases](../../releases/latest) once and install it over the old one (settings are kept). After that, updates are automatic.

### What's new

| Version | Date | Changes |
|---|---|---|
| **0.5.1** | Dec 2026 | 📐 Smaller window: about 45% less screen area. It grows only when you turn on performance info or audio levels. New tray icon: a filled circle in the state colour, readable at any size. |
| 0.5.0 | Dec 2026 | 🎨 **New interface:** a large status ring you click to turn EchoCancel on or off, a rounded window and calmer settings. New *Advanced* section with optional CPU / RAM / delay and audio levels. |
| 0.4.2 | Dec 2026 | 🦊 Refined fox icon (sharper at small sizes in the tray and taskbar). |
| 0.4.1 | Dec 2026 | 🦊 **New icon:** a fox made of sound bars (orange = ready, green = talking). A status badge on the taskbar button, also when the app is pinned. Fixed Windows showing the old icon after updating. Update check is now **once a week**. |
| 0.4.0 | Dec 2026 | 🖥️ **Full-screen share fix:** when you shared your whole screen in Discord, your voice went out twice (mic + stream audio). EchoCancel now writes to the cable in WASAPI exclusive mode, which Discord's screen-audio capture can't pick up (measured: −15 dB leak → none). Toggle: *Settings → Screen-share protection*. <br>⬆️ **Automatic updates** with one click. <br>🦊 **New fox icon**: tray & taskbar turn orange when ready, green while you talk. |
| 0.3.0 | Nov 2026 | English / Türkçe interface, General & Settings tabs, Uninstall button, renamed from YankıKes to EchoCancel, first public release. |

Full release notes: [Releases](../../releases).

> **Windows SmartScreen** may say “Windows protected your PC” because the installer is not code-signed. Click **More info → Run anyway**. The full source code is in this repository.

### Which device goes where

| Where | Setting | Select |
|---|---|---|
| EchoCancel → Microphone | your real mic | e.g. *Logitech BRIO* (or Automatic) |
| EchoCancel → Speakers | what you hear | your speakers (or Automatic) |
| EchoCancel → To Discord | virtual cable | *CABLE Input* (Automatic) |
| Discord → Input Device | microphone | **CABLE Output** |
| Discord → Output Device | speakers | the same speakers as in EchoCancel |
| Windows default output | — | your speakers (**not** CABLE Input) |

It works the same way for Zoom, Teams, OBS, games etc. — just pick **CABLE Output** as their microphone.

## Settings

| Setting | What it does |
|---|---|
| **Protection** (Light / Normal / Strict) | How aggressively speaker sound is blocked. *Light*: your voice is cut less, a little speaker sound may leak. *Strict*: no leaks, but your voice may cut when you and the speakers talk at the same time. |
| **Voice gate** (Off / Low / Medium / High) | Mutes Discord while you're silent. *High* lets quiet speech through (typing may open it). |
| **Noise** | WebRTC noise suppression level. |
| **Word onset** | Look-ahead so the first syllable isn't cut. Adds that much delay. |
| **Learn echo on start** | Keeps the output muted for ~2–3 s at start while the echo canceller adapts, so nothing leaks. |
| **Screen-share protection** | On by default. Writes to the cable in WASAPI *exclusive* mode, so when you share your **whole screen** in Discord your own (processed) voice doesn't also end up in the stream audio. Turn off only if another app must use CABLE Input at the same time. |
| **Check for updates** | Checks GitHub for a new release every few hours. When one is out, a notification appears; one click downloads it, verifies its SHA-256, installs silently and reopens the app. |
| **Advanced → Performance info** | Shows CPU, RAM and delay on the main screen. Off by default. |
| **Advanced → Audio levels** | Shows microphone, speaker and outgoing level bars on the main screen. Off by default. |
| **Setup check** | Shows what's missing (VB-CABLE, wrong default devices, Discord input) and fixes it with one click. |

## Testing it yourself

| Scenario | What to do | Expected |
|---|---|---|
| Only you talk | Count 1–20 with pauses | Natural voice, first words intact, silence between |
| Only speakers play | Play a talking video / game for a minute, stay silent | Your friends hear nothing (after the first ~2 s) |
| Both at once | Talk while a video plays | You are heard; the video is gone or very faint |
| Full-screen share | Share your whole screen in Discord, talk | Viewers hear you once (from the mic), not twice |
| Device change | Unplug/replug the mic, switch speakers ↔ headphones | Icon turns amber, Discord gets silence, recovers in 1–3 s |

Record **CABLE Output** in Audacity / Windows Sound Recorder, or ask a friend in a voice channel.

## Known limitations

* If your speakers are as loud in the mic as your own voice, the start of your words can be softened while both talk at once. Lower the speaker volume or move them away from the mic.
* Only the selected speaker device is used as the reference. Audio played on another device can't be removed.
* The voice gate is energy-based: loud keyboard clicks can open it briefly.
* While EchoCancel is closed, Discord receives silence. To talk without it, set Discord's input back to your mic.

## Performance (measured)

* Processing: ~95 µs per 10 ms audio frame on a 2.1 GHz Xeon VM (≈1 % of one core). Algorithmic latency ≈ 55 ms (+ buffers ≈ 70–100 ms total).
* On a Windows 11 PC (Logitech Brio 100, Realtek speakers): window opens in ~100 ms, ~0.5 % CPU, ~21–25 MB private RAM.
* Offline simulation with real speech and a synthetic room (45 ms delay, 150 ppm clock drift): 48 dB echo suppression after convergence, 0 s of speaker leakage through the gate, 100 % of near-end speech passed. Details: [`docs/simulation-results.txt`](docs/simulation-results.txt). A real room is harder than this simulation.

## Build from source

Requirements: .NET 10 SDK, and NSIS 3 for the installer.

```powershell
dotnet publish src\EchoCancel.App -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -o dist\pub
copy LICENSE dist\pub\LICENSE.txt & copy THIRD-PARTY-NOTICES.txt dist\pub\
makensis -INPUTCHARSET UTF8 -DPAYLOAD=dist\pub -DVERSION=0.5.0 -DOUTFILE=dist\EchoCancel-Setup-0.5.0.exe installer\EchoCancel.nsi
```

| Folder | Contents |
|---|---|
| `src/EchoCancel.Core` | Platform-independent DSP: WebRTC APM P/Invoke, `EchoPipeline`, `VoiceGate`, `DriftBuffer`, `DelayEstimator` |
| `src/EchoCancel.App` | Windows app: WASAPI engine with device cache and recovery, tray UI, setup checks, VB-CABLE installer |
| `src/EchoCancel.Sim` | Offline tests: `selftest`, `bench`, `file`, `sim` |
| `installer/` | NSIS one-click installer (English / Turkish) |

Settings and log: `%AppData%\EchoCancel\`.

## Credits & licenses

EchoCancel is MIT-licensed. It uses the **WebRTC Audio Processing Module** (BSD-3-Clause, via the [SoundFlow](https://github.com/LSXPrime/SoundFlow) native build, MIT), **[NAudio](https://github.com/naudio/NAudio)** (MIT) and the .NET runtime (MIT). **VB-CABLE** is donationware by [VB-Audio](https://vb-audio.com/Cable/); it is not bundled but downloaded from the vendor at install time. See [`THIRD-PARTY-NOTICES.txt`](THIRD-PARTY-NOTICES.txt).

---

## Türkçe

**EchoCancel, hoparlörün açıkken Discord'a yalnızca senin sesini gönderir.**

Kulaklık yerine hoparlör kullanıyorsan, hoparlörden çıkan her şey mikrofonuna geri girer: oyun sesi, müzik, YouTube videosu, hatta arkadaşlarının kendi sesleri. Karşı taraf hem oyununu hem de kendi yankısını duyar. Discord'un kendi Yankı Engelleme'si yalnızca Discord'un kendi sesini bilir, Krisp ise arka plan gürültüsü için yapılmıştır. Bu yüzden başka uygulamalardan gelen oyun ve video sesi yine geçer.

**EchoCancel bunu çözer.** Hoparlörün o an tam olarak ne çaldığını dinler (WASAPI loopback) ve Chrome'un da kullandığı WebRTC AEC3 yankı gidericiyle bunu mikrofon sesinden gerçek zamanlı olarak çıkarır. Sustuğunda çıkışı tamamen kapatır. Sonuç VB-CABLE sanal mikrofonu üzerinden Discord'a gider. Yukarıdaki dalga grafiğinde farkı görebilirsin: ortadaki mikrofon sesinde hoparlör yankısı var, en alttaki Discord'a giden seste yalnızca konuşma var.

* 🎧 Kulaklık gerekmez; hoparlör ve kamera/masa mikrofonuyla çalışır
* 🗣️ Video ya da oyun çalarken konuşsan da sesin gider; bu sadece bir ses kapısı değil, gerçek yankı giderme
* 🔇 Sustuğunda Discord'a tam sessizlik gider; kelime başları kesilmez
* 🛡️ Bir şey durursa Discord'a ham mikrofon sesi değil, sessizlik gider
* ⚡ ~%0,5 CPU, ~25 MB RAM, ekran kartı gerekmez; her şey bilgisayarında çalışır, hiçbir yere ses gönderilmez
* 🌐 Türkçe ve İngilizce arayüz
* 🖥️ Discord'da tüm ekranı paylaşınca sesin yayına ikinci kez gitmez (Ayarlar → Ekran paylaşımı koruması)
* ⬆️ Otomatik güncelleme: yeni sürüm çıkınca bildirim gelir, tek tıkla kurulur ve uygulama yeniden açılır
* 🦊 Tepsi simgesi hazırken turuncu, konuşurken yeşil

**Kurulum:**
1. [Releases](../../releases/latest) sayfasından **`EchoCancel-Setup-x.y.z.exe`** dosyasını indir, çalıştır: **Evet → Kur → Son**. VB-CABLE yoksa kurulum onu kendisi indirip kurar. Windows sürücü onayı sorarsa **Yükle**'ye bas.
2. Discord → Kullanıcı Ayarları → Ses ve Görüntü: **Giriş Aygıtı = CABLE Output**, **Yankı Engelleme = kapalı**.
3. Saatin yanındaki tilki simgesine tıkla. Arayüz Windows diline göre Türkçe ya da İngilizce açılır; Ayarlar sekmesinden değiştirebilirsin.

SmartScreen "Windows bilgisayarınızı korudu" derse: **Ek bilgi → Yine de çalıştır** (kurulum dosyası imzasız; kaynak kodun tamamı bu depoda).

### Güncellemeler

**EchoCancel kendini güncelliyor (v0.4.0 ve sonrası).** Haftada bir kez (son denetimden bir hafta geçtiyse açılıştan kısa süre sonra) bu deponun [son sürümüne](../../releases/latest) bakar. Yeni sürüm çıktığında:

1. Saatin yanında bir bildirim çıkar: *“EchoCancel vX.Y.Z hazır”*. Uygulama penceresinde ve tepsi menüsünde de **Güncelle** düğmesi belirir.
2. Tek tıkla kurulum dosyasını indirir, boyutunu ve **SHA-256** özetini GitHub'dakiyle karşılaştırır, sessizce kurar. Windows bir kez izin ister (**Evet**).
3. EchoCancel kapanır, güncellenir ve **kendiliğinden yeniden açılır**. Ayarların korunur.

Hiçbir yere bilgi gönderilmez; uygulama yalnızca GitHub'daki herkese açık sürüm bilgisini okur. Denetimi **Ayarlar → Güncellemeleri denetle** ile kapatabilir ya da altındaki düğmeyle elle denetleyebilirsin.

> ⚠️ **v0.3.0 ya da daha eskisini mi kullanıyorsun?** Bu sürümler kendini güncelleyemez. [Releases](../../releases/latest) sayfasından en son `EchoCancel-Setup-x.y.z.exe` dosyasını bir kez indirip eskisinin üzerine kur (ayarlar korunur). Bundan sonrası otomatik.

**Yenilikler**

| Sürüm | Tarih | Değişiklikler |
|---|---|---|
| **0.5.1** | Aralık 2026 | 📐 Daha küçük pencere: ekranda yaklaşık %45 daha az yer kaplar. Yalnızca performans bilgisi ya da ses seviyeleri açılınca uzar. Yeni tepsi simgesi: durum renginde dolu daire, küçükken de net okunur. |
| 0.5.0 | Aralık 2026 | 🎨 **Yeni arayüz:** tıklayınca EchoCancel'i açıp kapatan büyük durum halkası, yuvarlak köşeli pencere, sade ayarlar. Yeni *Gelişmiş* bölümünde isteğe bağlı işlemci / RAM / gecikme ve ses seviyeleri. |
| 0.4.2 | Aralık 2026 | 🦊 Tilki simgesi yenilendi (tepside ve görev çubuğunda küçük boyutta daha net). |
| 0.4.1 | Aralık 2026 | 🦊 **Yeni simge:** ses çubuklarından tilki (turuncu = hazır, yeşil = konuşuyor). Görev çubuğu düğmesinde durum rozeti, uygulama sabitlenmiş olsa da görünür. Güncellemeden sonra Windows'un eski simgeyi göstermesi düzeltildi. Güncelleme denetimi artık **haftada bir**. |
| 0.4.0 | Aralık 2026 | 🖥️ **Tüm ekran paylaşımı düzeltmesi:** Discord'da tüm ekranı paylaşınca sesin iki kez gidiyordu (mikrofon + yayın sesi). EchoCancel artık kabloya özel (exclusive) modda yazıyor, Discord'un ekran sesi bunu yakalayamıyor (ölçüm: −15 dB sızıntı → yok). Ayar: *Ayarlar → Ekran paylaşımı koruması*. <br>⬆️ Tek tıkla **otomatik güncelleme**. <br>🦊 **Yeni tilki simgesi**: tepsi ve görev çubuğunda hazırken turuncu, konuşurken yeşil. |
| 0.3.0 | Kasım 2026 | Türkçe / İngilizce arayüz, Genel ve Ayarlar sekmeleri, Kaldır düğmesi, YankıKes adı EchoCancel oldu, ilk herkese açık sürüm. |

Ayrıntılı Türkçe teknik notlar: [`docs/teknik-notlar-tr.md`](docs/teknik-notlar-tr.md).

---

<sub>Keywords: discord echo cancellation speakers, stop speaker audio leaking into microphone, remove game sound from mic, webcam mic echo, acoustic echo cancellation windows, AEC virtual microphone, Logitech Brio echo, Discord hears my speakers, yankı engelleme, hoparlör sesi mikrofona giriyor.</sub>
