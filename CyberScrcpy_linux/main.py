#!/usr/bin/env python3
from __future__ import annotations
from pathlib import Path
import sys


def main() -> int:
    try:
        import tkinter as tk
    except ImportError:
        print(
            "ERROR: tkinter is not installed.\n"
            "Install it with your distro package manager:\n"
            "  Ubuntu/Debian/Mint: sudo apt install python3-tk\n"
            "  Fedora:             sudo dnf install python3-tkinter\n"
            "  Arch/Manjaro:       sudo pacman -S tk\n"
            "  openSUSE:           sudo zypper install python3-tk",
            file=sys.stderr,
        )
        return 1

    base_dir = Path(__file__).resolve().parent
    sys.path.insert(0, str(base_dir))
    from cyberscrcpy.app import CyberScrcpyApp

    root = tk.Tk()
    CyberScrcpyApp(root, base_dir)
    root.mainloop()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
