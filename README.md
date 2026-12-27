<p align="center">
  <img src="assets/logo.png" alt="CYBERxSCRCPY Fork" width="180" />
</p>

<h1 align="center">CYBERxSCRCPY // CyberScrcpy-Suite</h1>

<p align="center">
  <strong>Modern Cyberpunk Control Deck (Windows) + Android Companion App for <a href="https://github.com/Genymobile/scrcpy">scrcpy</a></strong><br/>
  Universal compatibility across Android phones &amp; PCs • Wi-Fi QR Pairing • Ambilight Blurred Sidebars • Integrated Keymapper • ES / EN
</p>

<p align="center">
  <img src="https://img.shields.io/badge/License-Apache%202.0-00F0FF?style=for-the-badge" alt="License Apache 2.0" />
  <img src="https://img.shields.io/badge/Windows-.NET%20Framework%204.8-FCEE09?style=for-the-badge" alt="Windows .NET 4.8" />
  <img src="https://img.shields.io/badge/Android-API%2026%E2%80%9336-00FF9C?style=for-the-badge" alt="Android 8-16" />
  <img src="https://img.shields.io/badge/Based%20on-scrcpy%205.1-FF2A6D?style=for-the-badge" alt="Based on scrcpy 5.1" />
</p>

---

## Why CyberScrcpy-Suite? / ¿Por qué se desarrolló este proyecto?

### Español
`scrcpy` es extraordinario por su velocidad y baja latencia, pero usar todas sus funciones avanzadas (distintos perfiles para juegos, uso diario, escritorio virtual 16:9, webcam, audio, Wi-Fi ADB, emparejamiento sin cable, mapeo táctil y restauración de ajustes) normalmente requiere escribir y mantener comandos largos o decenas de archivos `.bat`.

**CyberScrcpy-Suite** nace para resolver eso bajo cuatro premisas claras:
1. **Cero fricción para el usuario:** convertir toda la potencia de `scrcpy` en un panel visual limpio, con modos listos para usar, botones de ayuda `?` en cada opción y perfiles editables que guardan tus cambios.
2. **Bajo consumo y máxima fluidez:** diseñado desde un inicio pensando en mantener **60 FPS estables incluso en laptops modestas**, evitando frameworks pesados (app WPF nativa sobre `.NET Framework 4.8` sin Chromium/Electron) y con app Android nativa ligera en Java (`~650 KB`).
3. **Respeto total al teléfono:** los modos de escritorio temporal restauran automáticamente los ajustes modificados al cerrar la transmisión, y el modo de pantalla apagada reduce calor y *thermal throttling* en juegos exigentes.
4. **Control universal sin atarse a una marca:** a diferencia del prototipo personal original, esta suite detecta automáticamente encoders (`Auto` / `--list-encoders`), soporta múltiples teléfonos (`-s <serial>`), funciona en Windows 10/11 y Android 8–16, y permite controlar USB vs Wi-Fi directamente desde el teléfono con **CyberLink**.

| Aspecto | `scrcpy` original | **CyberScrcpy-Suite** |
| :--- | :--- | :--- |
| Interfaz de control | Solo línea de comandos (CLI) | Panel gráfico Cyberpunk (`CyberScrcpy.exe`) + modos base editables + ayuda `?` |
| Cambio USB ↔ Wi-Fi | Comandos `adb tcpip` / `pair` manuales | Botón en PC + **Código QR Android 11+** + app **CyberLink** en el teléfono |
| Bordes al maximizar | Barras sólidas o estiramiento total | **Ambilight difuminado (`--render-fit=ambient`)** + protección *portrait* en `Stretch` |
| Controles para juegos táctiles | No incluido de serie | **Keymapper integrado** (WASD + cámara FPS con `F12`, botones laterales y rueda) |
| Múltiples equipos y encoders | Flags manuales (`-s`, `--video-encoder`) | Selector multidispositivo, escaneo de encoders y **Auto-Perfilar** |
| Escritorio virtual | Manual | Restauración automática de ajustes globales del teléfono al cerrar |

### English
`scrcpy` is unbeatable for raw speed and low latency, yet unlocking its full power (gaming profiles, daily use, virtual 16:9 desktop, webcam, wireless debugging, touch mapping, and safe setting restoration) typically requires memorizing long CLI commands or juggling dozens of `.bat` scripts.

**CyberScrcpy-Suite** was built on four core premises:
1. **Zero friction:** turn `scrcpy`'s power into a clean visual deck with editable presets, inline `?` explanations, and one-click launch/stop.
2. **Lightweight & fast:** native Windows WPF (`.NET Framework 4.8`, no Electron bloat) and a tiny native Android Java companion APK (`~650 KB`), built to keep **60 FPS smooth even on modest laptops**.
3. **Phone-safe by default:** temporary desktop tweaks restore automatically on exit, and physical screen-off mode cuts heat and throttling during heavy gaming.
4. **Universal across hardware:** auto-selects hardware encoders (`Auto` / `--list-encoders`), supports multiple connected devices (`-s <serial>`), adapts to Android 8–16 tablets/phones, and lets you pick USB vs Wi-Fi directly from your phone via **CyberLink**.

---

## Screenshots / Capturas

<table>
  <tr>
    <td align="center" width="72%">
      <img src="docs/screenshots/cyberscrcpy-pc.png" alt="CyberScrcpy Windows Control Deck" /><br/>
      <sub><strong>CyberScrcpy.exe</strong> — Windows Control Deck (Night City Neon Theme)</sub>
    </td>
    <td align="center" width="28%">
      <img src="docs/screenshots/cyberlink-android.png" alt="CyberLink Android Companion App" /><br/>
      <sub><strong>CyberLink.apk</strong> — Android Companion App</sub>
    </td>
  </tr>
</table>

---

## Highlights / Características principales

### Desktop Control Deck (`CyberScrcpy.exe`)
- **Universal Android support:** Hardware encoder defaults to **`Auto`** (works across Snapdragon, MediaTek, Exynos, Tensor, Kirin & Unisoc) plus a **Scan** button (`scrcpy --list-encoders`) to pick any encoder manually.
- **7 Built-in Modes + Editable Overrides:** Gaming (Max Fluidity), Touch Keymapper (WASD + FPS Mouse Look via `F12`), Native UHID Mouse/Keyboard/Gamepad, Daily Use (Ambilight), Virtual PC Desktop 16:9 (auto-restores phone settings on exit), PC Webcam, and **dedicated Wi-Fi Wireless profile**.
- **Auto-Tune (`Auto-Perfilar`):** Reads your device resolution, refresh rate (`Hz`), SoC, and suggests optimal resolution, bitrate, codec, and FPS.
- **Multi-device selector (`-s <serial>`):** Control multiple connected Android phones without conflicts.
- **Wi-Fi QR Pairing (Android 11+):** Built-in zero-dependency QR code generator (`WIFI:T:ADB;...`) + automatic mDNS `_adb-tls-pairing._tcp` detection.
- **System Tray + Companion Receiver:** Hide `CyberScrcpy.exe` to the Windows notification area while keeping the PIN-protected `CyberLink` server active (`UDP 8766` discovery + `HTTP 8765`).
- **Responsive UI & Themes:** Adapts to small laptops (`1366×768` / DPI scaling), multiple Cyberpunk themes, **ES / EN language selector**, and **GitHub Releases update checker**.

### Android Companion App (`CyberLink.apk`)
- **One-tap USB vs Wi-Fi switching:** Choose mode, pair wirelessly, select any profile (syncs live with PC profiles & custom overrides), and start/stop streaming remotely.
- **LAN Auto-Discovery + 6-digit PIN:** Finds your PC automatically over Wi-Fi (`CYBERLINK_DISCOVER`).
- **Adaptive Android 8–16 UI:** Handles Android 15/16 edge-to-edge `WindowInsets`, notches/cutouts, rotation, tablets, and split-screen cleanly.
- **Built-in ES / EN switcher** (defaults to device language).

### `scrcpy` Fork Enhancements ([`patches/cyberscrcpy-scrcpy.patch`](patches/cyberscrcpy-scrcpy.patch))
- **`--render-fit=ambient`:** Keeps exact phone proportions and fills empty borders with a lightweight dynamic blurred backdrop.
- **Orientation-aware `--render-fit=stretched`:** Stretches only when phone and window share the same orientation; automatically displays portrait screens with exact proportions + Ambilight when maximized/fullscreen on a landscape monitor.
- **Full-range SDL3 colorspace fix** (`interop.c`) and pure black default background (`0x000000`).
- **Touch keymapper (`keymapper.c` / `keymapper.h`)** with `F12` camera toggle, mouse side buttons, and scroll wheel support.

---

## Quick Start / Inicio rápido

### 1. Runtime Setup
- **Easiest (Recommended):** Download **`CyberScrcpy-Suite-Windows-x64-Portable.zip`** from [**GitHub Releases**](https://github.com/MXND0/CyberScrcpy-Suite/releases/latest), extract it anywhere, and run `CyberScrcpy.exe` — includes our patched `scrcpy.exe` (Ambilight borders, portrait-safe Stretch, Keymapper), `adb.exe`, DLLs, and licenses.
- **Using official `Genymobile/scrcpy`:** Place `CyberScrcpy.exe` inside your official [`Genymobile/scrcpy`](https://github.com/Genymobile/scrcpy/releases) Windows folder. Since `v1.1.0`, `CyberScrcpy.exe` auto-detects supported flags (`scrcpy --help`) and gracefully adapts fork-only options so it works with stock `scrcpy` too.

> **Note on binaries:** Compiled executables, DLLs, and `CyberLink.apk` are intentionally excluded from Git commits and should be downloaded from **GitHub Releases** or built locally.

### 2. Build from Source / Compilar desde el código
- **Windows Control Deck (`CyberScrcpy.exe`):** requires Windows with .NET Framework 4.x (`csc.exe`, preinstalled on Windows 10/11).
  ```bat
  CyberScrcpy_src\build.bat
  ```
- **Linux Control Deck (`CyberScrcpy_linux/`):** lightweight pure Python 3 + Tkinter edition (zero `pip` dependencies, supports `VA-API`, `.tar.gz` portable, `.deb`, `AppImage`, and `./install.sh`). See [`CyberScrcpy_linux/README.md`](CyberScrcpy_linux/README.md).
  ```bash
  cd CyberScrcpy_linux
  ./run.sh
  ```
- **Android Companion (`CyberLink.apk`):** requires JDK 17+ and Android SDK Command-Line Tools (`JAVA_HOME` / `ANDROID_HOME` auto-detected; generates a local `debug.keystore` automatically).
  ```bat
  CyberLink_android\build_apk.bat
  ```
- **Applying the `scrcpy` patch:**
  ```bash
  git clone https://github.com/Genymobile/scrcpy.git
  cd scrcpy
  git apply ../patches/cyberscrcpy-scrcpy.patch
  ```

### 3. Custom `.bat` Profiles Guide
Old vendor-specific `.bat` files were omitted from this public repo. To create your own optimized one-click scripts for any Android phone (Snapdragon, MediaTek, Exynos, Tensor, etc.), see:

👉 **[`docs/BAT_PROFILES_GUIDE.md`](docs/BAT_PROFILES_GUIDE.md)**

---

## FAQ & Clarifications / Aclaraciones frecuentes

### Español

**¿Es obligatorio instalar `CyberLink.apk` en el teléfono?**  
**No.** Puedes usar **`CyberScrcpy.exe`** completamente solo en tu PC con Windows (igual que `scrcpy`): únicamente necesitas activar *Depuración USB* (o *Depuración inalámbrica*) en tu Android. Si no deseas usar la app del teléfono, incluso puedes desactivar el receptor desde la pestaña *Conexión y Terminal*.

**¿Entonces por qué existe `CyberLink.apk`?**  
Se creó como un **control remoto opcional y ultraligero (`~650 KB`)** para hacer más cómodo el día a día, especialmente por Wi-Fi:
1. **Decidir USB vs Wi-Fi desde el propio teléfono:** elige cómo conectarte en un toque sin tener que recordar IPs ni acercarte a la laptop.
2. **Menos fricción ante cambios de IP (DHCP):** descubre automáticamente tu PC en la red local (`UDP 8766`), envía la IP actual del teléfono al preparar Wi-Fi y te lleva directo a *Depuración inalámbrica* o emparejamiento por código.
3. **Lanzar y detener perfiles a distancia (con PIN de 6 dígitos):** selecciona cualquiera de tus modos guardados en la PC (aplicando automáticamente los ajustes que ya configuraste en `CyberScrcpy.exe`), inicia/detiene la transmisión o reinicia ADB si se llega a trabar.

### English

**Is installing `CyberLink.apk` on the phone required?**  
**No.** **`CyberScrcpy.exe`** works 100% standalone on Windows (just like upstream `scrcpy`) — you only need *USB Debugging* (or *Wireless Debugging*) enabled on your Android device. You can even turn off the companion receiver under *Connection & Terminal* if you don't plan to use it.

**Then why was `CyberLink.apk` created?**  
It is an **optional, lightweight remote companion (`~650 KB`)** built to make everyday and wireless use effortless:
1. **Choose USB vs Wi-Fi right from your phone:** switch link modes in one tap without memorizing IPs or reaching for the laptop keyboard.
2. **Handles changing Wi-Fi IPs effortlessly:** auto-discovers your PC on LAN (`UDP 8766`), sends the phone's current IP when preparing wireless ADB, and opens *Wireless Debugging* / code pairing directly.
3. **PIN-protected remote profile control:** pick any profile saved on your PC (applying all settings configured in `CyberScrcpy.exe`), start/stop streaming, or restart ADB remotely if it ever gets stuck.

---

## License & Credits / Licencias y créditos

- **CyberScrcpy** and **CyberLink** are licensed under the **Apache License, Version 2.0** — see [`LICENSE`](LICENSE).
- Built as an independent derivative project around [`Genymobile/scrcpy`](https://github.com/Genymobile/scrcpy) (`Copyright (C) 2018 Genymobile`, `Copyright (C) 2018-2026 Romain Vimont`).
- See [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md) for upstream component licenses (FFmpeg, SDL3, libusb, Android Platform-Tools).

---

## Privacy & Security Notes
- `CyberScrcpy.config.json` (which stores your local companion PIN and preferences) and `*.keystore` signing keys are ignored by `.gitignore`.
- Never commit personal IP addresses, PINs, recordings, or signing keystores to a public repository.
