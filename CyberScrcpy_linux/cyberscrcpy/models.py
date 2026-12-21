from __future__ import annotations
from dataclasses import asdict, dataclass, field
from datetime import datetime
from pathlib import Path
from typing import Dict, List, Optional, Tuple
import copy
import json
import os
import random


def get_config_path() -> Path:
    xdg = os.environ.get("XDG_CONFIG_HOME")
    base = Path(xdg) if xdg else Path.home() / ".config"
    cfg_dir = base / "cyberscrcpy"
    cfg_dir.mkdir(parents=True, exist_ok=True)
    return cfg_dir / "config.json"


def generate_pin6() -> str:
    return f"{random.randint(100000, 999999)}"


@dataclass
class LaunchOptions:
    link_mode: str = "usb"  # "usb", "wifi", "tcpip_setup"
    wifi_ip: str = ""
    target_serial: str = ""

    video_codec: str = "h264"
    video_encoder: str = ""  # "" = Auto (universal)
    display_mode: str = "mirror"  # "mirror", "virtual"
    resolution_mode: str = "1600"
    virtual_dpi: int = 180
    bitrate_mbps: int = 12
    max_fps: int = 60
    render_driver: str = ""  # "", "opengl", "vulkan"
    hwdec_mode: str = "auto"  # "auto", "vaapi", "disabled"
    render_fit: str = "ambient"  # "stretched", "ambient", "letterbox", "unscaled"
    video_buffer_ms: int = 0
    capture_orientation: int = 0

    audio_enabled: bool = True
    audio_source: str = "output"
    audio_dup: bool = False
    audio_buffer_ms: int = 50
    no_audio_playback: bool = False

    mouse_mode: str = "sdk"
    keyboard_mode: str = "sdk"
    gamepad_mode: str = "disabled"
    no_mouse_hover: bool = False
    ime_policy: str = "hide"

    turn_screen_off: bool = False
    stay_awake: bool = True
    power_off_on_close: bool = False
    no_power_on: bool = False
    fullscreen: bool = False
    borderless: bool = False
    always_on_top: bool = False
    print_fps: bool = True
    auto_minimize: bool = False
    disable_pc_screensaver: bool = True
    temp_desktop_taskbar: bool = True
    keep_active: bool = False
    flex_display: bool = False
    no_vd_destroy_content: bool = True
    no_vd_system_decorations: bool = False

    record_enabled: bool = False
    record_format: str = "mp4"
    start_app_package: str = ""
    camera_mode: bool = False
    camera_id: str = "0"
    camera_size: str = "1280x720"
    camera_fps: int = 30
    keymapper_enabled: bool = False
    keymapper_profile: str = "Default_FPS.ini"

    def is_virtual_display(self) -> bool:
        if self.camera_mode:
            return False
        if self.display_mode == "virtual":
            return True
        if self.display_mode == "mirror":
            return False
        return self.resolution_mode in ("v1920", "v1366", "v1280")

    def clone(self) -> "LaunchOptions":
        return copy.deepcopy(self)

    @classmethod
    def from_dict(cls, data: dict) -> "LaunchOptions":
        valid = {f.name: f.default for f in cls.__dataclass_fields__.values()}
        kwargs = {k: data[k] for k in data if k in valid}
        return cls(**kwargs)

    def build_arguments(
        self,
        keymapper_dir: Path,
        recordings_dir: Path,
        time_limit_seconds: int = 0,
        device_name: str = "Android Control Deck",
        supported_flags: Optional[set] = None,
    ) -> Tuple[List[str], Optional[Path]]:
        """Build argv list for scrcpy, gracefully skipping fork-only flags if stock scrcpy is used."""
        def flag_ok(flag: str) -> bool:
            if supported_flags is None:
                return True
            return flag in supported_flags

        args: List[str] = []
        rec_path: Optional[Path] = None

        if self.target_serial.strip():
            args.extend(["-s", self.target_serial.strip()])
        elif self.link_mode == "wifi":
            ip = self.wifi_ip.strip()
            if ip:
                if ":" not in ip:
                    ip = f"{ip}:5555"
                args.append(f"--tcpip={ip}")
            else:
                args.append("-e")
        elif self.link_mode == "tcpip_setup":
            args.append("--tcpip")
        else:
            args.append("-d")

        if self.camera_mode:
            args.extend([
                "--video-source=camera",
                f"--camera-id={self.camera_id or '0'}",
            ])
            if self.camera_size and self.camera_size != "native":
                args.append(f"--camera-size={self.camera_size}")
            if self.camera_fps > 0:
                args.append(f"--camera-fps={self.camera_fps}")
        elif self.is_virtual_display():
            dims = "1920x1080" if self.resolution_mode in ("v1920", "1920", "2400") else (
                "1366x768" if self.resolution_mode == "v1366" else "1280x720"
            )
            dpi = max(120, self.virtual_dpi or 180)
            args.append(f"--new-display={dims}/{dpi}")
            if self.ime_policy:
                args.append(f"--display-ime-policy={self.ime_policy}")
            if self.flex_display and flag_ok("--flex-display"):
                args.append("--flex-display")
            if self.no_vd_destroy_content:
                args.append("--no-vd-destroy-content")
            if self.no_vd_system_decorations:
                args.append("--no-vd-system-decorations")
        elif self.resolution_mode in ("2400", "1920", "1600", "1280", "1080"):
            args.append(f"--max-size={self.resolution_mode}")
        elif self.resolution_mode == "v1920":
            args.append("--max-size=1920")
        elif self.resolution_mode in ("v1366", "v1280"):
            args.append("--max-size=1280")

        args.append("--video-codec=h265" if self.video_codec == "h265" else "--video-codec=h264")
        if self.video_encoder.strip():
            args.append(f"--video-encoder={self.video_encoder.strip()}")

        args.append(f"--video-bit-rate={self.bitrate_mbps}M")
        if not self.camera_mode and self.max_fps > 0:
            args.append(f"--max-fps={self.max_fps}")
        if self.capture_orientation in (90, 180, 270):
            args.append(f"--capture-orientation={self.capture_orientation}")
        if self.video_buffer_ms > 0:
            args.append(f"--video-buffer={self.video_buffer_ms}")
        if self.hwdec_mode and flag_ok("--hwdec"):
            args.append(f"--hwdec={self.hwdec_mode}")
        if self.render_driver:
            args.append(f"--render-driver={self.render_driver}")
        if self.render_fit and self.render_fit != "letterbox" and not self.flex_display and flag_ok("--render-fit"):
            args.append(f"--render-fit={self.render_fit}")

        if not self.audio_enabled or self.camera_mode:
            args.append("--no-audio")
        else:
            if self.audio_dup:
                args.append("--audio-dup")
            elif self.audio_source and self.audio_source != "output":
                args.append(f"--audio-source={self.audio_source}")
            args.append(f"--audio-buffer={self.audio_buffer_ms}")
            if self.no_audio_playback:
                args.append("--no-audio-playback")

        if not self.camera_mode:
            if self.mouse_mode and self.mouse_mode != "sdk":
                args.append(f"--mouse={self.mouse_mode}")
            if self.keyboard_mode and self.keyboard_mode != "sdk":
                args.append(f"--keyboard={self.keyboard_mode}")
            if self.gamepad_mode and self.gamepad_mode != "disabled":
                args.append(f"--gamepad={self.gamepad_mode}")
            if self.no_mouse_hover and self.mouse_mode == "sdk":
                args.append("--no-mouse-hover")

            if self.turn_screen_off:
                args.append("--turn-screen-off")
            if self.stay_awake:
                args.append("--stay-awake")
            if self.power_off_on_close:
                args.append("--power-off-on-close")
            if self.no_power_on:
                args.append("--no-power-on")
            if self.keep_active and flag_ok("--keep-active"):
                args.append("--keep-active")
            if self.start_app_package.strip():
                args.append(f"--start-app={self.start_app_package.strip()}")
            if self.keymapper_enabled and flag_ok("--keymapper"):
                km_file = self.keymapper_profile.strip() or "Default_FPS.ini"
                km_path = Path(km_file) if os.path.isabs(km_file) else (keymapper_dir / km_file)
                args.append(f"--keymapper={km_path}")

        if self.fullscreen:
            args.append("--fullscreen")
        if self.borderless:
            args.append("--window-borderless")
        if self.always_on_top:
            args.append("--always-on-top")
        if self.print_fps:
            args.append("--print-fps")
        if self.disable_pc_screensaver:
            args.append("--disable-screensaver")

        if self.record_enabled:
            recordings_dir.mkdir(parents=True, exist_ok=True)
            ext = "mkv" if self.record_format == "mkv" else "mp4"
            rec_path = recordings_dir / f"CyberScrcpy_{datetime.now().strftime('%Y%m%d_%H%M%S')}.{ext}"
            args.append(f"--record={rec_path}")

        if time_limit_seconds > 0:
            args.append(f"--time-limit={time_limit_seconds}")

        safe_title = (device_name or "Android Control Deck").replace('"', "'")
        args.append(f"--window-title=CyberScrcpy // {safe_title}")
        return args, rec_path


@dataclass
class ScrcpyProfile:
    name: str
    category: str
    summary: str
    options: LaunchOptions
    is_built_in: bool = False


def get_builtin_profiles() -> List[ScrcpyProfile]:
    return [
        ScrcpyProfile(
            name="1. Juegos (Max Fluidez)",
            category="GAMING",
            summary="Espejo GPU • 60fps • Pantalla Off • Stretch 100%",
            is_built_in=True,
            options=LaunchOptions(
                link_mode="usb", display_mode="mirror", video_codec="h264",
                resolution_mode="1600", bitrate_mbps=12, max_fps=60,
                hwdec_mode="auto", render_fit="stretched",
                turn_screen_off=True, stay_awake=True, power_off_on_close=True,
                no_mouse_hover=True,
            ),
        ),
        ScrcpyProfile(
            name="2. Juegos Tactiles (Keymapper)",
            category="GAMING",
            summary="WASD + Raton FPS (F12) • 60fps • Stretch 100%",
            is_built_in=True,
            options=LaunchOptions(
                link_mode="usb", display_mode="mirror", video_codec="h264",
                resolution_mode="1600", bitrate_mbps=12, max_fps=60,
                hwdec_mode="auto", render_fit="stretched",
                keymapper_enabled=True, keymapper_profile="Default_FPS.ini",
                turn_screen_off=True, stay_awake=True, power_off_on_close=True,
                no_mouse_hover=True,
            ),
        ),
        ScrcpyProfile(
            name="3. Juegos PC / Mando (UHID)",
            category="GAMING",
            summary="Raton/Teclado/Mando UHID • Alt Izq libera cursor",
            is_built_in=True,
            options=LaunchOptions(
                link_mode="usb", display_mode="mirror", video_codec="h264",
                resolution_mode="1600", bitrate_mbps=12, max_fps=60,
                hwdec_mode="auto", render_fit="stretched",
                mouse_mode="uhid", keyboard_mode="uhid", gamepad_mode="uhid",
                turn_screen_off=True, stay_awake=True, power_off_on_close=True,
            ),
        ),
        ScrcpyProfile(
            name="4. Uso Diario (Equilibrado)",
            category="DIARIO",
            summary="60fps • Bordes Difuminados Ambilight • Pantalla ON",
            is_built_in=True,
            options=LaunchOptions(
                link_mode="usb", display_mode="mirror", video_codec="h264",
                resolution_mode="1280", bitrate_mbps=10, max_fps=60,
                hwdec_mode="auto", render_fit="ambient",
                turn_screen_off=False, stay_awake=False, power_off_on_close=False,
            ),
        ),
        ScrcpyProfile(
            name="5. Escritorio PC (16:9)",
            category="ESCRITORIO",
            summary="1920x1080/180 • Barra Temporal • Teclado UHID",
            is_built_in=True,
            options=LaunchOptions(
                link_mode="usb", display_mode="virtual", video_codec="h264",
                resolution_mode="v1920", virtual_dpi=180, bitrate_mbps=10, max_fps=60,
                hwdec_mode="auto", render_fit="letterbox",
                keyboard_mode="uhid", turn_screen_off=False, stay_awake=False,
                power_off_on_close=False, no_power_on=True,
                temp_desktop_taskbar=True, no_vd_destroy_content=True, ime_policy="hide",
            ),
        ),
        ScrcpyProfile(
            name="6. Webcam PC (Camara)",
            category="CAMARA",
            summary="Cam Trasera 720p • 30fps • Ventana Sin Bordes",
            is_built_in=True,
            options=LaunchOptions(
                link_mode="usb", camera_mode=True, camera_id="0",
                camera_size="1280x720", camera_fps=30, video_codec="h264",
                bitrate_mbps=8, hwdec_mode="auto", render_fit="letterbox",
                audio_enabled=False, borderless=True, always_on_top=True,
            ),
        ),
        ScrcpyProfile(
            name="7. Wi-Fi (Inalambrico)",
            category="WI-FI",
            summary="Sin Cable • 1280p • 60fps • 8Mbps • Franjas Difuminadas",
            is_built_in=True,
            options=LaunchOptions(
                link_mode="wifi", display_mode="mirror", video_codec="h264",
                resolution_mode="1280", bitrate_mbps=8, max_fps=60,
                hwdec_mode="auto", render_fit="ambient",
                audio_enabled=True, audio_buffer_ms=50,
                turn_screen_off=False, stay_awake=True, power_off_on_close=False,
                print_fps=True, disable_pc_screensaver=True,
            ),
        ),
    ]


@dataclass
class DesktopSnapshot:
    has_pending_restore: bool = False
    orig_force_desktop: Optional[str] = None
    orig_freeform: Optional[str] = None
    orig_non_resizable: Optional[str] = None


@dataclass
class AppConfig:
    theme_name: str = "Night City Neon"
    last_profile_name: str = "1. Juegos (Max Fluidez)"
    lock_link_mode: bool = False
    language: str = "es"
    companion_enabled: bool = True
    companion_port: int = 8765
    companion_pin: str = ""
    github_repo: str = "MXND0/CyberScrcpy-Suite"
    last_options: LaunchOptions = field(default_factory=LaunchOptions)
    custom_profiles: List[ScrcpyProfile] = field(default_factory=list)
    built_in_overrides: Dict[str, LaunchOptions] = field(default_factory=dict)
    pending_desktop_restore: DesktopSnapshot = field(default_factory=DesktopSnapshot)

    def save(self, path: Optional[Path] = None) -> None:
        cfg_path = path or get_config_path()
        data = {
            "theme_name": self.theme_name,
            "last_profile_name": self.last_profile_name,
            "lock_link_mode": self.lock_link_mode,
            "language": self.language,
            "companion_enabled": self.companion_enabled,
            "companion_port": self.companion_port,
            "companion_pin": self.companion_pin,
            "github_repo": self.github_repo,
            "last_options": asdict(self.last_options),
            "custom_profiles": [
                {
                    "name": p.name,
                    "category": p.category,
                    "summary": p.summary,
                    "options": asdict(p.options),
                }
                for p in self.custom_profiles
            ],
            "built_in_overrides": {k: asdict(v) for k, v in self.built_in_overrides.items()},
            "pending_desktop_restore": asdict(self.pending_desktop_restore),
        }
        cfg_path.write_text(json.dumps(data, indent=2), encoding="utf-8")

    @classmethod
    def load(cls, path: Optional[Path] = None) -> "AppConfig":
        cfg_path = path or get_config_path()
        cfg = cls()
        if cfg_path.exists():
            try:
                raw = json.loads(cfg_path.read_text(encoding="utf-8"))
                cfg.theme_name = raw.get("theme_name", cfg.theme_name)
                cfg.last_profile_name = raw.get("last_profile_name", cfg.last_profile_name)
                cfg.lock_link_mode = bool(raw.get("lock_link_mode", False))
                cfg.language = raw.get("language", "es")
                cfg.companion_enabled = bool(raw.get("companion_enabled", True))
                port = int(raw.get("companion_port", 8765))
                cfg.companion_port = port if 1024 < port < 65535 else 8765
                cfg.companion_pin = str(raw.get("companion_pin", ""))
                cfg.github_repo = raw.get("github_repo", "MXND0/CyberScrcpy-Suite")
                if isinstance(raw.get("last_options"), dict):
                    cfg.last_options = LaunchOptions.from_dict(raw["last_options"])
                for cp in raw.get("custom_profiles", []):
                    if isinstance(cp, dict) and cp.get("name"):
                        cfg.custom_profiles.append(
                            ScrcpyProfile(
                                name=cp["name"],
                                category=cp.get("category", "CUSTOM"),
                                summary=cp.get("summary", ""),
                                options=LaunchOptions.from_dict(cp.get("options", {})),
                                is_built_in=False,
                            )
                        )
                for k, v in raw.get("built_in_overrides", {}).items():
                    if isinstance(v, dict):
                        cfg.built_in_overrides[k] = LaunchOptions.from_dict(v)
                pdr = raw.get("pending_desktop_restore")
                if isinstance(pdr, dict):
                    cfg.pending_desktop_restore = DesktopSnapshot(
                        has_pending_restore=bool(pdr.get("has_pending_restore", False)),
                        orig_force_desktop=pdr.get("orig_force_desktop"),
                        orig_freeform=pdr.get("orig_freeform"),
                        orig_non_resizable=pdr.get("orig_non_resizable"),
                    )
            except Exception:
                pass
        if not cfg.companion_pin:
            cfg.companion_pin = generate_pin6()
            try:
                cfg.save(cfg_path)
            except Exception:
                pass
        return cfg
