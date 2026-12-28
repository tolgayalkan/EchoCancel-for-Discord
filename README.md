<p align="right"><b>English</b> · <a href="README.tr.md">Türkçe</a></p>

<img src="docs/images/hero-en.png" alt="EchoCancel: speakers on, only your voice gets through. The app window shows a green ring while you talk." width="100%">

<p align="center">
  <br>
  <a href="../../releases/latest"><img alt="Download for Windows" src="https://img.shields.io/badge/Download_for_Windows-f0700c?style=for-the-badge"></a>
  &nbsp;
  <a href="../../releases/latest"><img alt="Latest version" src="https://img.shields.io/github/v/release/tolgayalkan/EchoCancel-for-Discord?style=for-the-badge&label=version&color=1a1a1c"></a>
  &nbsp;
  <a href="LICENSE"><img alt="MIT License" src="https://img.shields.io/badge/license-MIT-1a1a1c?style=for-the-badge"></a>
</p>

# EchoCancel for Discord

If you use **speakers instead of a headset**, your microphone picks up everything they play. Your friends hear your game, your videos and their own voices coming back.

EchoCancel knows exactly what your speakers are playing and subtracts it from your microphone, live. When you stop talking, Discord gets silence.

* **You can talk over a game or a video.** This is real echo cancellation (WebRTC AEC3, the engine in Chrome), not only a noise gate.
* **Your first word stays whole.** The voice gate looks ahead, so it opens before you start.
* **It fails safe.** If anything stops, Discord gets silence, never your raw microphone.
* **It stays on your PC.** No audio is uploaded or recorded. It needs about 0.5 % CPU and 25 MB of RAM, and no graphics card.

Discord's own Echo Cancellation only knows the sound Discord itself plays, and Krisp is made for background noise. Sound from games, browsers and music apps gets past both.

## Hear the difference

<img src="docs/images/difference-en.png" alt="Three waveforms: what the speakers play, what the microphone hears, and what Discord gets. Discord only gets your voice, and silence when only the speakers play." width="100%">

<sub>Real speech recordings played through a simulated room (62 seconds). A real room is harder; see <a href="#measured-performance">Measured performance</a>.</sub>

## The app

<img src="docs/images/app-en.png" alt="Three EchoCancel windows: ready with an orange ring, talking with a green ring plus level meters and stats, and the settings screen" width="100%">

The icon next to the clock shows the same state:

<img src="docs/images/states-en.png" alt="Tray icon colours: green talking, orange ready, yellow waiting, grey off" width="100%">

## Install

1. **[Download `EchoCancel-Setup`](../../releases/latest)**, run it and choose **Yes → Install → Finish**.
2. In **Discord → User Settings → Voice & Video**, set:

   | Discord setting | Choose |
   |---|---|
   | Input Device | **CABLE Output (VB-Audio Virtual Cable)** |
   | Output Device | your speakers |
   | Echo Cancellation | off |
   | Input Sensitivity | automatic off, slider almost all the way left |

3. Talk. The ring turns green when your voice goes out.

> [!NOTE]
> Windows may say **“Windows protected your PC”**, because the installer is not code-signed. Choose **More info → Run anyway**. All the source code is in this repository.

Setup also installs [VB-CABLE](https://vb-audio.com/Cable/), the free virtual microphone EchoCancel uses, if you don't have it. If Windows asks to install a driver, choose **Install**. If something is missing later, **Settings → Setup check** finds it and fixes it.

EchoCancel also works with Zoom, Teams, OBS and in-game chat: choose **CABLE Output** as their microphone.

## Updates

EchoCancel looks for a new version when you open **Settings**. If there is one, an **Update** button appears at the top. One click downloads it, checks its SHA-256, installs it and reopens the app. Your settings are kept, and Windows asks for permission once.

It only reads the public release information on GitHub. You can turn this off in **Settings → Check for updates**.

> [!IMPORTANT]
> Version 0.3.0 can't update itself. [Download the latest version](../../releases/latest) once and install it over the old one.

### What's new

| Version | Changes |
|---|---|
| **0.5.2** | Looks for updates when you open **Settings**, instead of once a week. The result is shown at the top. |
| 0.5.1 | Smaller window, about 45 % less screen area. New tray icon that is readable at any size. |
| 0.5.0 | New interface with a status ring. Optional CPU, RAM, delay and level meters under **Advanced**. |
| 0.4.2 | Sharper fox icon. |
| 0.4.1 | Status badge on the taskbar button. Update check once a week. |
| 0.4.0 | Your voice no longer goes out twice when you share your whole screen. Automatic updates. |
| 0.3.0 | First public release, in English and Turkish. |

## Settings

| Setting | What it does |
|---|---|
| **Protection** | How hard speaker sound is blocked. *Light* cuts your voice less, but a little speaker sound may leak. *Strict* lets nothing leak, but may cut your voice when you and the speakers talk at once. |
| **Voice gate** | Mutes Discord while you're silent. *High* lets quiet speech through, but typing may open it. |
| **Noise reduction** | Removes steady background noise. |
| **Word onset** | How far the gate looks ahead. It adds the same amount of delay. |
| **Auto gain** | Raises a microphone that is too quiet. |
| **Learn echo on start** | Stays silent for the first 2–3 seconds, so nothing leaks while it adapts. |
| **Screen-share protection** | Keeps your voice out of the stream sound when you share your whole screen. Turn it off only if another app must use CABLE Input at the same time. |
| **Advanced** | Shows CPU, RAM and delay, or level meters, on the main screen. Also lets you choose the cable. |

## How it works

<img src="docs/images/how-en.png" alt="Diagram: EchoCancel gets an exact copy of the speaker sound and the microphone signal with voice and echo, removes the echo and sends only the voice to Discord" width="100%">

1. It reads the speaker sound directly from Windows (WASAPI loopback).
2. It lines that up with the microphone, including the delay through the room and the small speed difference between the devices.
3. WebRTC AEC3 removes the echo, then noise reduction and the voice gate clean up the rest.
4. The result goes to VB-CABLE, which Discord sees as a microphone.

If you unplug the microphone or switch to headphones, EchoCancel sends silence and recovers by itself in 1–3 seconds.

## Good to know

* If your speakers reach the microphone as loudly as you do, the start of your words may be softened while both play. Turn the speakers down a little or move them away from the microphone.
* Only the selected speaker is removed. Sound from another output device still gets through.
* Loud keyboard clicks can open the voice gate for a moment.
* While EchoCancel is closed, Discord gets silence. To talk without it, set Discord's input back to your microphone.

## Measured performance

| | Result |
|---|---|
| Processor and memory | about 0.5 % CPU and 21–25 MB of RAM (Windows 11, Logitech Brio 100, Realtek speakers) |
| Added delay | about 70–100 ms in total |
| Echo removed, simulation | 48 dB after it adapts, with no speaker sound through the gate |
| Whole-screen share, measured on Windows | voice leaking into the stream: −15 dB before 0.4.0, none since |

The simulation uses real speech, a 45 ms echo path and 150 ppm clock drift. Full results: [`docs/simulation-results.txt`](docs/simulation-results.txt).

<details>
<summary><b>Build from source</b></summary>

You need the .NET 10 SDK, and NSIS 3 for the installer.

```powershell
dotnet publish src\EchoCancel.App -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -o dist\pub
copy LICENSE dist\pub\LICENSE.txt
copy THIRD-PARTY-NOTICES.txt dist\pub\
makensis -INPUTCHARSET UTF8 -DPAYLOAD=dist\pub -DVERSION=0.5.2 -DOUTFILE=dist\EchoCancel-Setup-0.5.2.exe installer\EchoCancel.nsi
```

| Folder | Contents |
|---|---|
| `src/EchoCancel.Core` | Audio processing: WebRTC APM, `EchoPipeline`, `VoiceGate`, `DriftBuffer`, `DelayEstimator` |
| `src/EchoCancel.App` | Windows app: WASAPI engine, interface, setup check, updater |
| `src/EchoCancel.Sim` | Offline tests: `selftest`, `bench`, `file`, `sim` |
| `installer/` | NSIS installer in English and Turkish |

Settings and the log are in `%AppData%\EchoCancel\`.

</details>

## License

EchoCancel is [MIT-licensed](LICENSE). It uses the WebRTC Audio Processing Module (BSD-3-Clause, through [SoundFlow](https://github.com/LSXPrime/SoundFlow)), [NAudio](https://github.com/naudio/NAudio) (MIT), the .NET runtime (MIT), and the Figtree and Outfit fonts (OFL). VB-CABLE is donationware by [VB-Audio](https://vb-audio.com/Cable/) and is downloaded from its maker during setup. Details: [`THIRD-PARTY-NOTICES.txt`](THIRD-PARTY-NOTICES.txt).

EchoCancel is not affiliated with Discord.
