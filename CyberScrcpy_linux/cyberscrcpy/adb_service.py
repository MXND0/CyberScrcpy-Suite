from __future__ import annotations
from dataclasses import dataclass
from pathlib import Path
from typing import Callable, List, Optional, Set
import os
import re
import shutil
import subprocess
import threading

from .models import DesktopSnapshot


@dataclass
class AdbDeviceInfo:
    serial: str
    state: str
    transport: str  # "usb" or "tcpip"
    model: str = ""


@dataclass
class DeviceTelemetry:
    connected: bool = False
    market_name: str = "Android"
    android_version: str = ""
    resolution: str = ""
    soc_name: str = ""
    refresh_hz: int = 0
    battery_level: int = 0
    battery_temp_c: float = 0.0
    is_charging: bool = False
    freeform_enabled: bool = False


class AdbService:
    def __init__(self, base_dir: Path):
        self.base_dir = Path(base_dir)
        self.adb_path = self._resolve_bin("adb")
        self.scrcpy_path = self._resolve_bin("scrcpy")
        self._supported_flags: Optional[Set[str]] = None

    def _resolve_bin(self, name: str) -> str:
        local = self.base_dir / name
        if local.exists() and os.access(local, os.X_OK):
            return str(local)
        found = shutil.which(name)
        return found if found else str(local)

    @property
    def has_adb(self) -> bool:
        return bool(self.adb_path and Path(self.adb_path).exists())

    @property
    def has_scrcpy(self) -> bool:
        return bool(self.scrcpy_path and Path(self.scrcpy_path).exists())

    def refresh_binaries(self) -> None:
        self.adb_path = self._resolve_bin("adb")
        self.scrcpy_path = self._resolve_bin("scrcpy")
        self._supported_flags = None

    def get_supported_scrcpy_flags(self) -> Set[str]:
        if self._supported_flags is not None:
            return self._supported_flags
        flags: Set[str] = set()
        if self.has_scrcpy:
            out = self.run_cmd(self.scrcpy_path, ["--help"], timeout=6)
            for m in re.finditer(r"(--[a-z0-9-]+)", out):
                flags.add(m.group(1))
        self._supported_flags = flags
        return flags

    def run_cmd(self, exe: str, args: List[str], timeout: float = 8.0) -> str:
        if not exe or not Path(exe).exists():
            return f"ERROR: Missing {Path(exe).name if exe else 'binary'}"
        try:
            res = subprocess.run(
                [exe] + args,
                cwd=str(self.base_dir),
                stdout=subprocess.PIPE,
                stderr=subprocess.PIPE,
                text=True,
                timeout=timeout,
                encoding="utf-8",
                errors="replace",
            )
            out = res.stdout or ""
            err = res.stderr or ""
            if err and not out:
                return err
            if err:
                return out + "\n" + err
            return out
        except subprocess.TimeoutExpired:
            return "TIMEOUT"
        except Exception as ex:
            return f"ERROR: {ex}"

    def get_devices(self) -> List[AdbDeviceInfo]:
        out = self.run_cmd(self.adb_path, ["devices", "-l"], timeout=6)
        devices: List[AdbDeviceInfo] = []
        if not out or out.startswith("ERROR:") or out == "TIMEOUT":
            return devices
        for raw in out.splitlines():
            line = raw.strip()
            if not line or line.startswith("List of devices") or line.startswith("* daemon"):
                continue
            parts = line.split()
            if len(parts) < 2:
                continue
            serial, state = parts[0], parts[1]
            transport = "tcpip" if (":" in serial or serial.startswith("adb-")) else "usb"
            m_model = re.search(r"model:(\S+)", line)
            model = m_model.group(1) if m_model else ""
            devices.append(AdbDeviceInfo(serial=serial, state=state, transport=transport, model=model))
        return devices

    def get_telemetry(self, serial: str) -> DeviceTelemetry:
        tel = DeviceTelemetry()
        if not serial:
            return tel
        sh = (
            "getprop ro.product.marketname; echo ---; "
            "getprop ro.product.model; echo ---; "
            "getprop ro.build.version.release; echo ---; "
            "wm size; echo ---; "
            "dumpsys battery | grep -E 'level|status|temperature'; echo ---; "
            "settings get global force_desktop_mode_on_external_displays; echo ---; "
            "getprop ro.soc.model; getprop ro.hardware; echo ---; "
            "dumpsys display | grep -E 'renderFrameRate' | head -n 1"
        )
        out = self.run_cmd(self.adb_path, ["-s", serial, "shell", sh], timeout=7)
        if not out or out == "TIMEOUT" or out.startswith("ERROR:"):
            return tel
        sections = out.split("---")
        if len(sections) < 6:
            return tel
        tel.connected = True
        tel.market_name = sections[0].strip() or sections[1].strip() or "Android"
        tel.android_version = sections[2].strip()
        m_size = re.search(r"(\d+x\d+)", sections[3])
        if m_size:
            tel.resolution = m_size.group(1)
        bat = sections[4]
        m_lvl = re.search(r"level:\s*(\d+)", bat)
        if m_lvl:
            tel.battery_level = int(m_lvl.group(1))
        m_tmp = re.search(r"temperature:\s*(\d+)", bat)
        if m_tmp:
            tel.battery_temp_c = int(m_tmp.group(1)) / 10.0
        m_st = re.search(r"status:\s*(\d+)", bat)
        if m_st:
            tel.is_charging = m_st.group(1) in ("2", "5")
        tel.freeform_enabled = sections[5].strip() == "1"
        if len(sections) >= 7:
            soc_lines = [s.strip() for s in sections[6].splitlines() if s.strip()]
            tel.soc_name = soc_lines[0] if soc_lines else ""
        if len(sections) >= 8:
            m_hz = re.search(r"renderFrameRate\s+(\d+(?:\.\d+)?)", sections[7])
            if m_hz:
                tel.refresh_hz = int(round(float(m_hz.group(1))))
        return tel

    def list_video_encoders(self, serial: str, codec_filter: str = "h264") -> List[str]:
        if not self.has_scrcpy:
            return []
        args = ["-s", serial, "--list-encoders"] if serial else ["--list-encoders"]
        out = self.run_cmd(self.scrcpy_path, args, timeout=8)
        want = "h265" if codec_filter == "h265" else "h264"
        res: List[str] = []
        for line in out.splitlines():
            m = re.search(r"--video-codec=(\w+)\s+--video-encoder=([^\s]+)", line)
            if m:
                c, enc = m.group(1).lower(), m.group(2).strip()
                if (not codec_filter or c == want) and enc not in res:
                    res.append(enc)
        return res

    def kill_orphan_scrcpy(self) -> int:
        try:
            r = subprocess.run(["pkill", "-x", "scrcpy"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            return 1 if r.returncode == 0 else 0
        except Exception:
            return 0

    def disconnect_all(self) -> str:
        return self.run_cmd(self.adb_path, ["disconnect"], timeout=5)

    def reconnect_offline(self) -> str:
        return self.run_cmd(self.adb_path, ["reconnect", "offline"], timeout=5)

    def clean_adb_session(self) -> str:
        self.kill_orphan_scrcpy()
        d = self.disconnect_all().strip()
        r = self.reconnect_offline().strip()
        return "\n".join(x for x in (d, r) if x)

    def restart_adb(self) -> str:
        self.kill_orphan_scrcpy()
        self.run_cmd(self.adb_path, ["kill-server"], timeout=4)
        s = self.run_cmd(self.adb_path, ["start-server"], timeout=10)
        return s.strip()

    def connect_wifi(self, ip_port: str) -> str:
        if not ip_port.strip():
            return "ERROR: Enter IP (e.g. 192.168.1.50 or 192.168.1.50:5555)"
        target = ip_port.strip()
        if ":" not in target:
            target = f"{target}:5555"
        return self.run_cmd(self.adb_path, ["connect", target], timeout=8).strip()

    def pair_wifi(self, ip_port: str, code: str) -> str:
        if not ip_port.strip() or not code.strip():
            return "ERROR: Provide IP:Port and 6-digit pairing code."
        return self.run_cmd(self.adb_path, ["pair", ip_port.strip(), code.strip()], timeout=12).strip()

    def get_phone_wifi_ip(self, serial: str) -> str:
        out = self.run_cmd(self.adb_path, ["-s", serial, "shell", "ip", "addr", "show", "wlan0"], timeout=5)
        m = re.search(r"inet\s+(\d{1,3}(?:\.\d{1,3}){3})/", out)
        return m.group(1) if m else ""

    def enable_tcpip_from_usb(self, usb_serial: str) -> str:
        if not usb_serial:
            return "ERROR: No USB device online."
        ip = self.get_phone_wifi_ip(usb_serial)
        self.disconnect_all()
        tcp_out = self.run_cmd(self.adb_path, ["-s", usb_serial, "tcpip", "5555"], timeout=7).strip()
        if not ip:
            return f"TCPIP 5555 sent ({tcp_out}), but no wlan0 IP detected."
        import time
        time.sleep(1.2)
        c_out = self.connect_wifi(f"{ip}:5555")
        return f"IP={ip}:5555 | {c_out}"

    def _get_mdns_endpoints(self, service: str) -> List[str]:
        out = self.run_cmd(self.adb_path, ["mdns", "services"], timeout=4)
        res: List[str] = []
        for line in out.splitlines():
            if service in line:
                m = re.search(r"(\d{1,3}(?:\.\d{1,3}){3}:\d+)", line)
                if m and m.group(1) not in res:
                    res.append(m.group(1))
        return res

    def get_mdns_connect_endpoints(self) -> List[str]:
        return self._get_mdns_endpoints("_adb-tls-connect._tcp")

    def get_mdns_pairing_endpoints(self) -> List[str]:
        return self._get_mdns_endpoints("_adb-tls-pairing._tcp")

    def try_connect_mdns(self) -> str:
        for ep in self.get_mdns_connect_endpoints():
            res = self.connect_wifi(ep)
            if "connected" in res.lower():
                return ep
        return ""

    def snapshot_desktop_settings(self, serial: str) -> DesktopSnapshot:
        sh = (
            "settings get global force_desktop_mode_on_external_displays; echo ---; "
            "settings get global enable_freeform_support; echo ---; "
            "settings get global enable_non_resizable_multi_window"
        )
        out = self.run_cmd(self.adb_path, ["-s", serial, "shell", sh], timeout=5)
        parts = out.split("---")
        snap = DesktopSnapshot(has_pending_restore=True)
        if len(parts) >= 3:
            snap.orig_force_desktop = parts[0].strip()
            snap.orig_freeform = parts[1].strip()
            snap.orig_non_resizable = parts[2].strip()
        return snap

    def enable_clean_desktop_taskbar(self, serial: str) -> str:
        sh = (
            "settings put global force_desktop_mode_on_external_displays 1; "
            "settings put global enable_freeform_support 1; "
            "settings put global enable_non_resizable_multi_window 1"
        )
        return self.run_cmd(self.adb_path, ["-s", serial, "shell", sh], timeout=5)

    def restore_desktop_settings(self, serial: str, snap: DesktopSnapshot) -> str:
        def cmd(key: str, val: Optional[str]) -> str:
            if not val or val == "null":
                return f"settings delete global {key}"
            return f"settings put global {key} {val}"

        sh = "; ".join([
            cmd("force_desktop_mode_on_external_displays", snap.orig_force_desktop),
            cmd("enable_freeform_support", snap.orig_freeform),
            cmd("enable_non_resizable_multi_window", snap.orig_non_resizable),
        ])
        return self.run_cmd(self.adb_path, ["-s", serial, "shell", sh], timeout=5)

    def install_apk(self, serial: str, apk_path: Path) -> str:
        return self.run_cmd(self.adb_path, ["-s", serial, "install", "-r", str(apk_path)], timeout=30).strip()

    def list_installed_apps(self, serial: str) -> List[str]:
        out = self.run_cmd(self.adb_path, ["-s", serial, "shell", "pm", "list", "packages", "-3"], timeout=8)
        pkgs: List[str] = []
        for line in out.splitlines():
            if line.startswith("package:"):
                pkgs.append(line.split("package:", 1)[1].strip())
        return sorted(pkgs)

    def start_scrcpy(
        self,
        args: List[str],
        on_line: Callable[[str], None],
        on_exit: Callable[[int], None],
    ) -> subprocess.Popen:
        proc = subprocess.Popen(
            [self.scrcpy_path] + args,
            cwd=str(self.base_dir),
            stdout=subprocess.PIPE,
            stderr=subprocess.STDOUT,
            text=True,
            encoding="utf-8",
            errors="replace",
            bufsize=1,
        )

        def reader() -> None:
            try:
                assert proc.stdout is not None
                for line in proc.stdout:
                    on_line(line.rstrip("\r\n"))
            finally:
                rc = proc.wait()
                on_exit(rc)

        threading.Thread(target=reader, daemon=True).start()
        return proc
