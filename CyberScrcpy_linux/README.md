# CyberScrcpy for Linux (Universal Control Deck)

Ultra-lightweight **Python 3 + Tkinter** edition of **CyberScrcpy** (zero external `pip` dependencies, ~25 MB RAM — great for modest laptops and older PCs).  
Fully compatible with **`CyberLink.apk`** (same `HTTP 8765` + `UDP 8766` + PIN protocol), **instant ES/EN language switching**, **5 Cyberpunk themes**, **all 7 presets**, **multi-device `-s <serial>`**, **dynamic encoder scan**, **Wi-Fi QR pairing**, and **`VA-API`** GPU decoding!

---

## Prerequisites / Requisitos

Install `scrcpy`, `adb`, and `tkinter` using your distro's package manager:

- **Ubuntu / Debian / Linux Mint / Pop!_OS / Zorin:**
  ```bash
  sudo apt update && sudo apt install -y scrcpy adb python3 python3-tk
  ```
- **Fedora:**
  ```bash
  sudo dnf install -y scrcpy android-tools python3 python3-tkinter
  ```
- **Arch / Manjaro / EndeavourOS:**
  ```bash
  sudo pacman -S scrcpy android-tools python tk
  ```
- **openSUSE:**
  ```bash
  sudo zypper install scrcpy android-tools python3 python3-tk
  ```

---

## Install / Run Options (Most Common Formats)

1. **Debian / Ubuntu (`.deb`):**
   ```bash
   sudo dpkg -i cyberscrcpy_*_all.deb
   cyberscrcpy
   ```
2. **Portable `.tar.gz` (Any Linux distro):**
   ```bash
   tar -xzf cyberscrcpy-linux-portable-*.tar.gz
   cd cyberscrcpy-linux-*
   ./run.sh        # Run portable
   ./install.sh    # Optional: install menu shortcut (no root needed)
   ```
3. **AppImage (Any x86_64 Linux distro):**
   ```bash
   chmod +x CyberScrcpy-*-x86_64.AppImage
   ./CyberScrcpy-*-x86_64.AppImage
   ```
4. **From Source:**
   ```bash
   cd CyberScrcpy_linux
   ./run.sh
   ```

## Build Packages Locally
```bash
bash packaging/build_tarball.sh 1.0.1
bash packaging/build_deb.sh 1.0.1
bash packaging/build_appimage.sh 1.0.1
```

## Notes for Low-Spec Linux PCs
- Set **GPU Decoding** to `vaapi` (or `auto`) for low-CPU hardware video decoding on Intel/AMD GPUs.
- Use **H.264**, `1280` resolution, and **60 FPS** for the smoothest performance.
- Config is stored cleanly in `~/.config/cyberscrcpy/config.json`.
