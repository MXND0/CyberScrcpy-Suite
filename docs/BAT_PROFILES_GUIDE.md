# Custom `.bat` Profiles Guide / Guía para crear perfiles `.bat`

Create your own one-click launcher scripts next to `scrcpy.exe` using any plain-text editor (save with `.bat` extension).

> **Important:** Do **not** hardcode a vendor-specific encoder unless you know every target phone uses it. Leave `--video-encoder` omitted for universal hardware auto-selection across Snapdragon, MediaTek, Exynos, Google Tensor, Kirin, and Unisoc.

---

## Quick Template (Windows)

```bat
@echo off
cd /d "%~dp0"
start "" /B /WAIT /ABOVENORMAL scrcpy.exe -d ^
  --max-size=1600 ^
  --video-codec=h264 ^
  --video-bit-rate=12M ^
  --max-fps=60 ^
  --hwdec=auto ^
  --render-fit=ambient ^
  --audio-buffer=50 ^
  --print-fps ^
  --disable-screensaver ^
  --pause-on-exit=if-error
```

---

## Ready-to-Use Recipes / Recetas listas para usar

### 1. Gaming — 60 FPS, Screen Off, Lowest Latency (USB)
```bat
@echo off
cd /d "%~dp0"
start "" /B /WAIT /ABOVENORMAL scrcpy.exe -d --max-size=1600 --video-codec=h264 --video-bit-rate=12M --max-fps=60 --turn-screen-off --stay-awake --power-off-on-close --no-mouse-hover --hwdec=auto --render-fit=stretched --audio-buffer=50 --print-fps --disable-screensaver --pause-on-exit=if-error
```

### 2. Daily Use — 60 FPS, Ambilight Sidebars, Screen On (USB)
```bat
@echo off
cd /d "%~dp0"
start "" /B /WAIT /ABOVENORMAL scrcpy.exe -d --max-size=1280 --video-codec=h264 --video-bit-rate=10M --max-fps=60 --hwdec=auto --render-fit=ambient --audio-buffer=50 --print-fps --disable-screensaver --pause-on-exit=if-error
```

### 3. Wireless Wi-Fi — 60 FPS, Balanced Bitrate (No USB Cable)
```bat
@echo off
cd /d "%~dp0"
set /p PHONE_IP=Phone IP (leave empty for active Wi-Fi session): 
if "%PHONE_IP%"=="" (
  set TARGET=-e
) else (
  set TARGET=--tcpip=%PHONE_IP%:5555
)
start "" /B /WAIT /ABOVENORMAL scrcpy.exe %TARGET% --max-size=1280 --video-codec=h264 --video-bit-rate=8M --max-fps=60 --hwdec=auto --render-fit=ambient --audio-buffer=50 --print-fps --disable-screensaver --pause-on-exit=if-error
```

### 4. Desktop Virtual Display 16:9 (PC Style)
```bat
@echo off
cd /d "%~dp0"
start "" /B /WAIT /ABOVENORMAL scrcpy.exe -d --new-display=1920x1080/180 --video-codec=h264 --video-bit-rate=12M --max-fps=60 --keyboard=uhid --display-ime-policy=hide --no-vd-destroy-content --hwdec=auto --render-fit=letterbox --audio-buffer=50 --disable-screensaver --pause-on-exit=if-error
```

### 5. Phone Camera as PC Webcam (720p 30 FPS)
```bat
@echo off
cd /d "%~dp0"
start "" /B /WAIT /ABOVENORMAL scrcpy.exe -d --video-source=camera --camera-id=0 --camera-size=1280x720 --camera-fps=30 --video-codec=h264 --video-bit-rate=8M --no-audio --window-borderless --always-on-top --disable-screensaver --pause-on-exit=if-error
```

### 6. Native Mouse/Keyboard/Gamepad Gaming (UHID)
```bat
@echo off
cd /d "%~dp0"
start "" /B /WAIT /ABOVENORMAL scrcpy.exe -d --mouse=uhid --keyboard=uhid --gamepad=uhid --max-size=1600 --video-codec=h264 --video-bit-rate=12M --max-fps=60 --turn-screen-off --stay-awake --hwdec=auto --render-fit=stretched --audio-buffer=50 --disable-screensaver --pause-on-exit=if-error
```

---

## Key Flags Reference / Referencia rápida de opciones

| Flag | What it does / Qué hace | Suggested values |
| :--- | :--- | :--- |
| `-d` / `-e` / `-s <serial>` | Select USB, TCP/IP, or exact device serial | `-d`, `-e`, `-s ABC123` |
| `--max-size=N` | Max width/height (lower = faster & cooler phone) | `1080`, `1280`, `1600`, `1920`, `2400` |
| `--video-bit-rate=NM` | Stream bitrate (higher = sharper, more bandwidth) | `6M–8M` (Wi-Fi), `10M–16M` (USB) |
| `--max-fps=N` | Frame rate cap | `30`, `45`, `60`, `90`, `120` |
| `--video-codec=C` | Video codec (`h264` = lowest latency; `h265` = sharper) | `h264`, `h265` |
| `--video-encoder=NAME` | Optional hardware encoder from `scrcpy --list-encoders` | Omit for Auto (best compatibility) |
| `--hwdec=MODE` | PC hardware video decoding | `auto`, `d3d11va`, `disabled` |
| `--render-fit=MODE` | Window maximize/fullscreen scaling (fork feature) | `ambient`, `stretched`, `letterbox`, `unscaled` |
| `--turn-screen-off` | Turns off physical phone display while mirroring | Recommended for long gaming sessions |
| `--audio-buffer=MS` | Audio buffer in ms | `25`, `50`, `80`, `120` |
| `--print-fps` | Prints live FPS in console | Helpful for tuning |
| `--record=file.mp4` | Records session while mirroring | `mp4`, `mkv` |

---

## Finding Your Phone's Best Hardware Encoder
Run this in Command Prompt while your phone is connected via USB:
```bat
scrcpy.exe -d --list-encoders
```
Example vendor prefixes (only add `--video-encoder=...` if you see it in that output!):
- **MediaTek:** `c2.mtk.avc.encoder` / `c2.mtk.hevc.encoder`
- **Qualcomm Snapdragon:** `c2.qti.avc.encoder` / `c2.qti.hevc.encoder`
- **Samsung Exynos:** `c2.exynos.h264.encoder` / `c2.exynos.hevc.encoder`
- **Google Tensor:** `c2.exynos.*` or `OMX.Exynos.*` / `c2.google.*`
- **Software fallback (slow, avoid for 60 FPS):** `c2.android.avc.encoder`

## Troubleshooting Tip
If a `.bat` fails to open, run it from a terminal (`cmd.exe`) or keep `--pause-on-exit=if-error` at the end so you can read the exact message.
