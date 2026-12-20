# Third-Party Notices

**CyberScrcpy** (also styled **CYBERxSCRCPY Fork**) is a derivative project and companion toolkit built around the official [`Genymobile/scrcpy`](https://github.com/Genymobile/scrcpy) project.

---

## 1. scrcpy
- **Authors:** Genymobile, Romain Vimont, and contributors
- **Repository:** https://github.com/Genymobile/scrcpy
- **License:** Apache License, Version 2.0 (see [`LICENSE`](LICENSE))
- **Modifications in this fork:** See [`patches/cyberscrcpy-scrcpy.patch`](patches/cyberscrcpy-scrcpy.patch), which includes:
  - Orientation-aware `--render-fit=ambient` (dynamic blurred Ambilight backdrop) and portrait guard for `--render-fit=stretched`.
  - Pure black default background (`0x000000`) and full-range SDL3 colorspace fix (`interop.c`).
  - Integrated touch keymapper (`keymapper.c` / `keymapper.h`) with F12 toggle, mouse side buttons, wheel support, and CLI integration.

---

## 2. Runtime Dependencies (when distributed via GitHub Releases)
These binaries are **not** stored inside the Git repository. When downloading or packaging a compiled Release bundle, retain the corresponding upstream license notices:

| Component | Purpose | Upstream / License |
| :--- | :--- | :--- |
| **FFmpeg** (`avcodec`, `avformat`, `avutil`, `swresample`) | Video/audio decoding & muxing | https://ffmpeg.org/ (LGPL v2.1+ / GPL depending on build flags) |
| **SDL3** | Rendering, windowing, audio & input | https://github.com/libsdl-org/SDL (zlib License) |
| **libusb** | USB communication | https://libusb.info/ (LGPL v2.1+) |
| **Android Platform-Tools (`adb`)** | USB/Wi-Fi debugging bridge | https://developer.android.com/tools/releases/platform-tools (Android SDK License) |
| **CyberScrcpy Desktop (`CyberScrcpy_src/`)** | Original WPF control deck & companion server | Apache License, Version 2.0 |
| **CyberLink Android (`CyberLink_android/`)** | Original Android companion APK | Apache License, Version 2.0 |

---

## Trademarks
`scrcpy` is a project by Genymobile. CyberScrcpy is an independent community fork and is not officially affiliated with or endorsed by Genymobile, Google, or any device manufacturer.
