from __future__ import annotations
from pathlib import Path
from typing import Dict, List, Optional
import json
import os
import random
import re
import shlex
import subprocess
import threading
import tkinter as tk
from tkinter import filedialog, messagebox, ttk
import urllib.request

from . import APP_VERSION, i18n
from .adb_service import AdbDeviceInfo, AdbService, DeviceTelemetry
from .companion_server import CompanionServer, get_local_lan_ip
from .models import (
    AppConfig,
    LaunchOptions,
    ScrcpyProfile,
    generate_pin6,
    get_builtin_profiles,
)
from .qr_code import encode_matrix
from .themes import CyberTheme, get_theme_by_name, get_themes


class CyberScrcpyApp:
    def __init__(self, root: tk.Tk, base_dir: Path):
        self.root = root
        self.base_dir = Path(base_dir)
        self.keymapper_dir = self.base_dir / "Keymapper"
        self.recordings_dir = self.base_dir / "Grabaciones"
        self.keymapper_dir.mkdir(parents=True, exist_ok=True)

        self.config = AppConfig.load()
        i18n.set_lang(self.config.language)
        self.theme: CyberTheme = get_theme_by_name(self.config.theme_name)
        self.themes = get_themes()

        self.adb = AdbService(self.base_dir)
        self.active_proc: Optional[subprocess.Popen] = None
        self.active_usb_serial: Optional[str] = None
        self.active_wifi_serial: Optional[str] = None
        self.active_device_name: str = "Android"
        self.last_telemetry: Optional[DeviceTelemetry] = None
        self.last_devices: List[AdbDeviceInfo] = []
        self.profiles: List[ScrcpyProfile] = []
        self.selected_profile: Optional[ScrcpyProfile] = None
        self.busy_adb = False
        self.log_buffer = ""
        self.active_tab_idx = 0
        self.encoder_choices: List[str] = ["Auto (Universal)"]

        self.companion = CompanionServer(
            get_pin=lambda: self.config.companion_pin,
            get_status=self._build_companion_status,
            handle_action=self._handle_companion_action,
            log=self.append_log_threadsafe,
        )

        self._setup_window()
        self._build_ui()
        self._refresh_profiles(self.config.last_profile_name)
        self._load_options_to_ui(self.config.last_options)
        self._update_preview()

        if self.config.companion_enabled:
            self.companion.start(self.config.companion_port)
            self._update_companion_label()

        self.root.protocol("WM_DELETE_WINDOW", self._on_close)
        self.root.after(200, self._poll_devices_loop)

    def _setup_window(self) -> None:
        self.root.title("CyberScrcpy // Android Control Deck (Linux)")
        sw = self.root.winfo_screenwidth()
        sh = self.root.winfo_screenheight()
        w = max(780, min(1080, sw - 40))
        h = max(520, min(680, sh - 70))
        self.root.geometry(f"{w}x{h}")
        self.root.minsize(760, 500)
        self.root.configure(bg=self.theme.bg_main)

    def _apply_ttk_theme(self) -> None:
        th = self.theme
        style = ttk.Style()
        try:
            style.theme_use("clam")
        except Exception:
            pass
        style.configure(".", background=th.bg_panel, foreground=th.text_primary, fieldbackground=th.bg_input)
        style.configure("TFrame", background=th.bg_panel)
        style.configure("Main.TFrame", background=th.bg_main)
        style.configure("Card.TFrame", background=th.bg_card, relief="solid", borderwidth=1)
        style.configure("TLabel", background=th.bg_panel, foreground=th.text_primary, font=("DejaVu Sans", 9))
        style.configure("Card.TLabel", background=th.bg_card, foreground=th.text_primary, font=("DejaVu Sans", 9))
        style.configure("Muted.TLabel", background=th.bg_card, foreground=th.text_muted, font=("DejaVu Sans", 8))
        style.configure("Accent.TLabel", background=th.bg_card, foreground=th.accent_secondary, font=("DejaVu Sans", 9, "bold"))
        style.configure("TNotebook", background=th.bg_main, borderwidth=0)
        style.configure("TNotebook.Tab", background=th.bg_card, foreground=th.text_muted, padding=(12, 6), font=("DejaVu Sans", 9, "bold"))
        style.map(
            "TNotebook.Tab",
            background=[("selected", th.bg_panel)],
            foreground=[("selected", th.accent_primary)],
        )
        style.configure("TCheckbutton", background=th.bg_card, foreground=th.text_primary, font=("DejaVu Sans", 9))
        style.map("TCheckbutton", background=[("active", th.bg_card)])
        style.configure("TCombobox", fieldbackground=th.bg_input, background=th.bg_card, foreground=th.text_primary, arrowcolor=th.accent_secondary)
        style.configure("Cyber.TButton", background=th.bg_input, foreground=th.text_primary, bordercolor=th.border, padding=(8, 4), font=("DejaVu Sans", 9, "bold"))
        style.map("Cyber.TButton", background=[("active", th.border)], foreground=[("active", th.accent_secondary)])
        style.configure("Primary.TButton", background=th.accent_primary, foreground="#080B12", padding=(16, 6), font=("DejaVu Sans", 10, "bold"))
        style.map("Primary.TButton", background=[("active", th.accent_secondary)])
        style.configure("Alert.TButton", background=th.bg_input, foreground=th.accent_alert, bordercolor=th.accent_alert, padding=(10, 5), font=("DejaVu Sans", 9, "bold"))

    def _clear_root(self) -> None:
        for child in self.root.winfo_children():
            child.destroy()

    def _rebuild_ui(self) -> None:
        opts = self._read_options_from_ui()
        prof_name = self.selected_profile.name if self.selected_profile else self.config.last_profile_name
        if hasattr(self, "notebook"):
            try:
                self.active_tab_idx = self.notebook.index(self.notebook.select())
            except Exception:
                pass
        if hasattr(self, "txt_log"):
            self.log_buffer = self.txt_log.get("1.0", tk.END).strip()
        self.theme = get_theme_by_name(self.config.theme_name)
        self.root.configure(bg=self.theme.bg_main)
        self._build_ui()
        self._refresh_profiles(prof_name)
        self._load_options_to_ui(opts)
        if hasattr(self, "notebook"):
            try:
                self.notebook.select(self.active_tab_idx)
            except Exception:
                pass
        if hasattr(self, "txt_log") and self.log_buffer:
            self.txt_log.insert(tk.END, self.log_buffer + "\n")
            self.txt_log.see(tk.END)
        self._update_companion_label()
        self._update_preview()
        self._refresh_devices_async()

    def _build_ui(self) -> None:
        self._clear_root()
        self._apply_ttk_theme()
        th = self.theme
        t = i18n.t

        # 1. Top Title Bar
        title_bar = tk.Frame(self.root, bg=th.bg_panel, highlightbackground=th.border, highlightthickness=1, padx=10, pady=6)
        title_bar.pack(fill=tk.X)

        badge = tk.Label(title_bar, text="CYBER // SCRCPY", bg=th.accent_primary, fg="#080B12", font=("DejaVu Sans", 10, "bold"), padx=8, pady=3)
        badge.pack(side=tk.LEFT)
        tk.Label(title_bar, text=f"  LINUX DECK v{APP_VERSION} • Universal", bg=th.bg_panel, fg=th.text_muted, font=("DejaVu Sans", 9)).pack(side=tk.LEFT)

        right_top = tk.Frame(title_bar, bg=th.bg_panel)
        right_top.pack(side=tk.RIGHT)

        self.var_lang = tk.StringVar(value="EN" if i18n.is_english() else "ES")
        cb_lang = ttk.Combobox(right_top, textvariable=self.var_lang, values=["ES", "EN"], width=4, state="readonly")
        cb_lang.pack(side=tk.LEFT, padx=4)
        cb_lang.bind("<<ComboboxSelected>>", self._on_lang_change)

        ttk.Button(right_top, text="UP", style="Cyber.TButton", command=self._check_updates_async).pack(side=tk.LEFT, padx=4)
        tk.Label(right_top, text=t("TEMA:", "THEME:"), bg=th.bg_panel, fg=th.accent_secondary, font=("DejaVu Sans", 8, "bold")).pack(side=tk.LEFT, padx=(6, 3))
        self.var_theme = tk.StringVar(value=self.theme.name)
        cb_theme = ttk.Combobox(right_top, textvariable=self.var_theme, values=[x.name for x in self.themes], width=17, state="readonly")
        cb_theme.pack(side=tk.LEFT)
        cb_theme.bind("<<ComboboxSelected>>", self._on_theme_change)

        # 2. Two-row HUD Bar
        hud = tk.Frame(self.root, bg=th.bg_card, highlightbackground=th.border, highlightthickness=1, padx=10, pady=6)
        hud.pack(fill=tk.X)

        hud_r1 = tk.Frame(hud, bg=th.bg_card)
        hud_r1.pack(fill=tk.X, pady=(0, 5))

        self.lbl_status = tk.Label(hud_r1, text=t("ESCANEANDO...", "SCANNING..."), bg=th.bg_input, fg=th.accent_secondary, font=("DejaVu Sans", 9, "bold"), padx=8, pady=2, highlightbackground=th.accent_secondary, highlightthickness=1)
        self.lbl_status.pack(side=tk.LEFT)

        self.lbl_telemetry = tk.Label(hud_r1, text=t("Buscando dispositivo Android...", "Searching for Android device..."), bg=th.bg_card, fg=th.text_primary, font=("DejaVu Sans", 9), anchor="w")
        self.lbl_telemetry.pack(side=tk.LEFT, fill=tk.X, expand=True, padx=10)

        tk.Label(hud_r1, text=t("EQUIPO:", "DEVICE:"), bg=th.bg_card, fg=th.text_muted, font=("DejaVu Sans", 8, "bold")).pack(side=tk.LEFT, padx=(0, 4))
        self.var_device = tk.StringVar(value=t("Auto (1 equipo)", "Auto (single)"))
        self.cb_device = ttk.Combobox(hud_r1, textvariable=self.var_device, values=[t("Auto (1 equipo)", "Auto (single)")], width=28, state="readonly")
        self.cb_device.pack(side=tk.LEFT)
        self.cb_device.bind("<<ComboboxSelected>>", lambda e: self._refresh_devices_async())

        hud_r2 = tk.Frame(hud, bg=th.bg_card)
        hud_r2.pack(fill=tk.X)

        tk.Label(hud_r2, text=t("ENLACE:", "LINK:"), bg=th.bg_card, fg=th.text_muted, font=("DejaVu Sans", 8, "bold")).pack(side=tk.LEFT, padx=(0, 4))
        self.var_link = tk.StringVar(value="USB (-d)")
        self.cb_link = ttk.Combobox(hud_r2, textvariable=self.var_link, values=["USB (-d)", "Wi-Fi (-e)", t("Activar Wi-Fi", "Enable Wi-Fi")], width=13, state="readonly")
        self.cb_link.pack(side=tk.LEFT, padx=(0, 5))
        self.cb_link.bind("<<ComboboxSelected>>", lambda e: self._update_preview())

        self.var_wifi_ip = tk.StringVar()
        self.ent_wifi_ip = tk.Entry(hud_r2, textvariable=self.var_wifi_ip, width=16, bg=th.bg_input, fg=th.text_primary, insertbackground=th.text_primary, relief="solid", bd=1)
        self.ent_wifi_ip.pack(side=tk.LEFT, padx=(0, 6))
        self.var_wifi_ip.trace_add("write", lambda *a: self._update_preview())

        self.var_lock_link = tk.BooleanVar(value=self.config.lock_link_mode)
        ttk.Checkbutton(hud_r2, text=t("Fijar", "Lock"), variable=self.var_lock_link, command=self._on_lock_link_toggle).pack(side=tk.LEFT, padx=(0, 8))

        ttk.Button(hud_r2, text=t("Auto-Perfilar", "Auto-Tune"), style="Cyber.TButton", command=self._auto_tune_async).pack(side=tk.LEFT, padx=2)
        ttk.Button(hud_r2, text=t("Actualizar", "Refresh"), style="Cyber.TButton", command=self._refresh_devices_async).pack(side=tk.LEFT, padx=2)
        ttk.Button(hud_r2, text=t("Limpiar ADB", "Clean ADB"), style="Cyber.TButton", command=self._clean_adb_async).pack(side=tk.LEFT, padx=2)
        ttk.Button(hud_r2, text=t("Reiniciar ADB", "Restart ADB"), style="Cyber.TButton", command=self._restart_adb_async).pack(side=tk.LEFT, padx=2)

        # 3. Main Body (Left profiles + Right tabs)
        body = tk.Frame(self.root, bg=th.bg_main, padx=8, pady=8)
        body.pack(fill=tk.BOTH, expand=True)

        # Left Panel
        left = tk.Frame(body, bg=th.bg_card, width=265, highlightbackground=th.border, highlightthickness=1, padx=8, pady=8)
        left.pack(side=tk.LEFT, fill=tk.Y, padx=(0, 8))
        left.pack_propagate(False)

        tk.Label(left, text=t("MODOS BASE (DOBLE CLIC = INICIAR)", "PRESETS (DOUBLE-CLICK = START)"), bg=th.bg_card, fg=th.accent_primary, font=("DejaVu Sans", 8, "bold"), anchor="w").pack(fill=tk.X, pady=(0, 6))

        self.lb_profiles = tk.Listbox(left, bg=th.bg_input, fg=th.text_primary, selectbackground=th.border, selectforeground=th.accent_primary, relief="flat", font=("DejaVu Sans", 9), activestyle="none")
        self.lb_profiles.pack(fill=tk.BOTH, expand=True)
        self.lb_profiles.bind("<<ListboxSelect>>", self._on_profile_selected)
        self.lb_profiles.bind("<Double-Button-1>", lambda e: self._launch_scrcpy(0))

        p_btns = tk.Frame(left, bg=th.bg_card)
        p_btns.pack(fill=tk.X, pady=(6, 4))
        ttk.Button(p_btns, text=t("Guardar aqui", "Save here"), style="Cyber.TButton", command=self._save_to_current_profile).pack(side=tk.LEFT, fill=tk.X, expand=True, padx=(0, 2))
        ttk.Button(p_btns, text=t("Restaurar", "Restore"), style="Cyber.TButton", command=self._restore_current_profile).pack(side=tk.LEFT, padx=2)
        self.btn_del_prof = ttk.Button(p_btns, text=t("De Fabrica", "Default"), style="Alert.TButton", command=self._delete_or_reset_profile)
        self.btn_del_prof.pack(side=tk.LEFT, padx=(2, 0))

        new_row = tk.Frame(left, bg=th.bg_card)
        new_row.pack(fill=tk.X, pady=(4, 0))
        self.var_new_prof = tk.StringVar()
        tk.Entry(new_row, textvariable=self.var_new_prof, bg=th.bg_input, fg=th.text_primary, insertbackground=th.text_primary, relief="solid", bd=1).pack(side=tk.LEFT, fill=tk.X, expand=True, padx=(0, 4))
        ttk.Button(new_row, text=t("+ Nuevo", "+ New"), style="Cyber.TButton", command=self._create_custom_profile).pack(side=tk.RIGHT)

        # Right Notebook Tabs
        self.notebook = ttk.Notebook(body)
        self.notebook.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)

        self.notebook.add(self._build_quick_tab(), text=t("INICIO RAPIDO", "QUICK START"))
        self.notebook.add(self._build_keymapper_tab(), text="KEYMAPPER")
        self.notebook.add(self._build_advanced_tab(), text=t("AVANZADO", "ADVANCED"))
        self.notebook.add(self._build_tools_tab(), text=t("CONEXION Y TERMINAL", "CONNECTION & TERMINAL"))

        # 4. Footer Bar
        footer = tk.Frame(self.root, bg=th.bg_panel, highlightbackground=th.border, highlightthickness=1, padx=12, pady=8)
        footer.pack(fill=tk.X)

        self.lbl_fps = tk.Label(footer, text=t("FPS EN VIVO: --", "LIVE FPS: --"), bg=th.bg_panel, fg=th.accent_primary, font=("DejaVu Sans", 9, "bold"))
        self.lbl_fps.pack(side=tk.LEFT, padx=(0, 12))
        self.lbl_summary = tk.Label(footer, text="", bg=th.bg_panel, fg=th.text_muted, font=("DejaVu Sans", 9))
        self.lbl_summary.pack(side=tk.LEFT)

        ttk.Button(footer, text=t("TRANSMITIR", "START"), style="Primary.TButton", command=lambda: self._launch_scrcpy(0)).pack(side=tk.RIGHT, padx=(6, 0))
        self.btn_stop = ttk.Button(footer, text=t("DETENER", "STOP"), style="Alert.TButton", command=self._stop_scrcpy)
        self.btn_stop.pack(side=tk.RIGHT, padx=4)
        self.btn_test5 = ttk.Button(footer, text=t("PROBAR 5s", "TEST 5s"), style="Cyber.TButton", command=lambda: self._launch_scrcpy(5))
        self.btn_test5.pack(side=tk.RIGHT, padx=4)

    def _make_card(self, parent: tk.Widget, title: str) -> tk.Frame:
        th = self.theme
        card = tk.Frame(parent, bg=th.bg_card, highlightbackground=th.border, highlightthickness=1, padx=12, pady=10)
        card.pack(fill=tk.X, pady=(0, 10))
        tk.Label(card, text=title, bg=th.bg_card, fg=th.accent_secondary, font=("DejaVu Sans", 9, "bold"), anchor="w").pack(fill=tk.X, pady=(0, 6))
        return card

    def _build_scrollable(self) -> tuple[tk.Frame, tk.Frame]:
        th = self.theme
        outer = tk.Frame(self.notebook, bg=th.bg_panel)
        canvas = tk.Canvas(outer, bg=th.bg_panel, highlightthickness=0)
        sb = ttk.Scrollbar(outer, orient=tk.VERTICAL, command=canvas.yview)
        inner = tk.Frame(canvas, bg=th.bg_panel, padx=10, pady=10)
        inner.bind("<Configure>", lambda e: canvas.configure(scrollregion=canvas.bbox("all")))
        win_id = canvas.create_window((0, 0), window=inner, anchor="nw")
        canvas.bind("<Configure>", lambda e: canvas.itemconfigure(win_id, width=e.width))
        canvas.configure(yscrollcommand=sb.set)
        canvas.pack(side=tk.LEFT, fill=tk.BOTH, expand=True)
        sb.pack(side=tk.RIGHT, fill=tk.Y)
        return outer, inner

    def _row(self, parent: tk.Widget, label: str, widget_factory):
        th = self.theme
        r = tk.Frame(parent, bg=th.bg_card)
        r.pack(fill=tk.X, pady=3)
        tk.Label(r, text=label, width=24, anchor="w", bg=th.bg_card, fg=th.text_primary, font=("DejaVu Sans", 9)).pack(side=tk.LEFT)
        w = widget_factory(r)
        w.pack(side=tk.LEFT, fill=tk.X, expand=True)
        return w

    def _build_quick_tab(self) -> tk.Frame:
        t = i18n.t
        outer, inner = self._build_scrollable()
        c1 = self._make_card(inner, t("PANTALLA, RESOLUCION Y FLUIDEZ", "DISPLAY, RESOLUTION & FLUIDITY"))

        self.var_display = tk.StringVar(value=t("Espejo del Telefono", "Phone Mirror"))
        cb_d = self._row(c1, t("Modo de Pantalla:", "Display Mode:"), lambda p: ttk.Combobox(p, textvariable=self.var_display, values=[t("Espejo del Telefono", "Phone Mirror"), t("Escritorio Virtual 16:9", "Virtual Desktop 16:9")], state="readonly"))
        cb_d.bind("<<ComboboxSelected>>", lambda e: self._update_preview())

        self.var_res = tk.StringVar(value="1600")
        cb_r = self._row(c1, t("Resolucion de Video:", "Video Resolution:"), lambda p: ttk.Combobox(p, textvariable=self.var_res, values=["2400", "1920", "1600", "1280", "1080", "native", "v1920", "v1366", "v1280"], state="readonly"))
        cb_r.bind("<<ComboboxSelected>>", lambda e: self._update_preview())

        self.var_fit = tk.StringVar(value="ambient")
        cb_f = self._row(c1, t("Ajuste y Franjas:", "Scaling & Bars:"), lambda p: ttk.Combobox(p, textvariable=self.var_fit, values=["stretched", "ambient", "letterbox", "unscaled"], state="readonly"))
        cb_f.bind("<<ComboboxSelected>>", lambda e: self._update_preview())

        self.var_fps = tk.StringVar(value="60")
        cb_fps = self._row(c1, t("Tasa de Cuadros (FPS):", "Frame Rate (FPS):"), lambda p: ttk.Combobox(p, textvariable=self.var_fps, values=["30", "45", "50", "60", "90", "120", "0"], state="readonly"))
        cb_fps.bind("<<ComboboxSelected>>", lambda e: self._update_preview())

        self.var_bitrate = tk.IntVar(value=12)
        br_row = tk.Frame(c1, bg=self.theme.bg_card)
        br_row.pack(fill=tk.X, pady=3)
        tk.Label(br_row, text=t("Calidad / Bitrate (Mbps):", "Bitrate (Mbps):"), width=24, anchor="w", bg=self.theme.bg_card, fg=self.theme.text_primary, font=("DejaVu Sans", 9)).pack(side=tk.LEFT)
        tk.Scale(br_row, from_=2, to=24, orient=tk.HORIZONTAL, variable=self.var_bitrate, bg=self.theme.bg_card, fg=self.theme.accent_primary, highlightthickness=0, troughcolor=self.theme.bg_input, command=lambda v: self._update_preview()).pack(side=tk.LEFT, fill=tk.X, expand=True)
        for v in (8, 12, 16):
            ttk.Button(br_row, text=f"{v}M", width=4, style="Cyber.TButton", command=lambda x=v: (self.var_bitrate.set(x), self._update_preview())).pack(side=tk.LEFT, padx=2)

        c2 = self._make_card(inner, t("4 INTERRUPTORES RAPIDOS", "4 QUICK SWITCHES"))
        grid = tk.Frame(c2, bg=self.theme.bg_card)
        grid.pack(fill=tk.X)
        self.var_screen_off = tk.BooleanVar(value=True)
        self.var_fullscreen = tk.BooleanVar(value=False)
        self.var_audio = tk.BooleanVar(value=True)
        self.var_km = tk.BooleanVar(value=False)

        ttk.Checkbutton(grid, text=t("Apagar pantalla del telefono", "Turn phone screen off"), variable=self.var_screen_off, command=self._update_preview).grid(row=0, column=0, sticky="w", padx=4, pady=3)
        ttk.Checkbutton(grid, text=t("Iniciar en Pantalla Completa", "Start in Fullscreen"), variable=self.var_fullscreen, command=self._update_preview).grid(row=0, column=1, sticky="w", padx=4, pady=3)
        ttk.Checkbutton(grid, text=t("Sonido del telefono en la PC", "Forward phone audio to PC"), variable=self.var_audio, command=self._update_preview).grid(row=1, column=0, sticky="w", padx=4, pady=3)
        ttk.Checkbutton(grid, text=t("Keymapper Tactil (WASD + F12)", "Touch Keymapper (WASD + F12)"), variable=self.var_km, command=self._update_preview).grid(row=1, column=1, sticky="w", padx=4, pady=3)
        return outer

    def _build_keymapper_tab(self) -> tk.Frame:
        t = i18n.t
        outer, inner = self._build_scrollable()
        c = self._make_card(inner, t("KEYMAPPER TACTIL (.ini | F12)", "TOUCH KEYMAPPER (.ini | F12)"))
        ttk.Checkbutton(c, text=t("Activar --keymapper (requiere scrcpy compilado con el parche Cyber)", "Enable --keymapper (requires patched scrcpy fork)"), variable=self.var_km, command=self._update_preview).pack(anchor="w", pady=(0, 6))

        self.var_km_prof = tk.StringVar(value="Default_FPS.ini")
        self._row(c, t("Archivo .ini:", ".ini File:"), lambda p: tk.Entry(p, textvariable=self.var_km_prof, bg=self.theme.bg_input, fg=self.theme.text_primary, insertbackground=self.theme.text_primary, relief="solid", bd=1))

        ttk.Button(c, text=t("Guardar Default_FPS.ini si no existe", "Create Default_FPS.ini if missing"), style="Cyber.TButton", command=self._ensure_default_keymapper).pack(anchor="w", pady=6)
        tk.Label(c, text=t("F12 alterna camara FPS / cursor; F9/F10 ajusta sensibilidad en vivo.", "F12 toggles FPS look / cursor; F9/F10 adjusts sensitivity live."), bg=self.theme.bg_card, fg=self.theme.text_muted, font=("DejaVu Sans", 8)).pack(anchor="w")
        return outer

    def _build_advanced_tab(self) -> tk.Frame:
        t = i18n.t
        outer, inner = self._build_scrollable()

        cv = self._make_card(inner, t("VIDEO AVANZADO Y RENDIMIENTO LINUX", "ADVANCED VIDEO & LINUX PERFORMANCE"))
        self.var_codec = tk.StringVar(value="h264")
        self._row(cv, t("Codec de Video:", "Video Codec:"), lambda p: ttk.Combobox(p, textvariable=self.var_codec, values=["h264", "h265"], state="readonly"))

        enc_row = tk.Frame(cv, bg=self.theme.bg_card)
        enc_row.pack(fill=tk.X, pady=3)
        tk.Label(enc_row, text=t("Encoder Hardware:", "Hardware Encoder:"), width=24, anchor="w", bg=self.theme.bg_card, fg=self.theme.text_primary, font=("DejaVu Sans", 9)).pack(side=tk.LEFT)
        self.var_encoder = tk.StringVar(value="Auto (Universal)")
        self.cb_encoder = ttk.Combobox(enc_row, textvariable=self.var_encoder, values=self.encoder_choices, state="readonly")
        self.cb_encoder.pack(side=tk.LEFT, fill=tk.X, expand=True, padx=(0, 6))
        ttk.Button(enc_row, text=t("Detectar", "Scan"), style="Cyber.TButton", command=self._scan_encoders_async).pack(side=tk.RIGHT)

        self.var_hwdec = tk.StringVar(value="auto")
        self._row(cv, t("Decodificacion GPU:", "GPU Decoding:"), lambda p: ttk.Combobox(p, textvariable=self.var_hwdec, values=["auto", "vaapi", "disabled"], state="readonly"))

        self.var_render = tk.StringVar(value="")
        self._row(cv, t("Renderizador:", "Renderer:"), lambda p: ttk.Combobox(p, textvariable=self.var_render, values=["", "opengl", "vulkan"], state="readonly"))

        self.var_vbuf = tk.StringVar(value="0")
        self._row(cv, t("Buffer Video (ms):", "Video Buffer (ms):"), lambda p: ttk.Combobox(p, textvariable=self.var_vbuf, values=["0", "15", "30", "50"], state="readonly"))

        self.var_dpi = tk.IntVar(value=180)
        self._row(cv, t("DPI Escritorio Virtual:", "Virtual Desktop DPI:"), lambda p: tk.Spinbox(p, from_=120, to=240, increment=10, textvariable=self.var_dpi, bg=self.theme.bg_input, fg=self.theme.text_primary, relief="solid", bd=1))

        self.var_orient = tk.StringVar(value="0")
        self._row(cv, t("Orientacion Captura:", "Capture Orientation:"), lambda p: ttk.Combobox(p, textvariable=self.var_orient, values=["0", "90", "180", "270"], state="readonly"))

        ca = self._make_card(inner, t("AUDIO, CONTROLES, ENERGIA Y WEBCAM", "AUDIO, CONTROLS, POWER & WEBCAM"))
        self.var_mouse = tk.StringVar(value="sdk")
        self._row(ca, t("Modo Raton:", "Mouse Mode:"), lambda p: ttk.Combobox(p, textvariable=self.var_mouse, values=["sdk", "uhid", "disabled"], state="readonly"))
        self.var_kb = tk.StringVar(value="sdk")
        self._row(ca, t("Modo Teclado:", "Keyboard Mode:"), lambda p: ttk.Combobox(p, textvariable=self.var_kb, values=["sdk", "uhid", "disabled"], state="readonly"))
        self.var_gp = tk.StringVar(value="disabled")
        self._row(ca, t("Modo Gamepad:", "Gamepad Mode:"), lambda p: ttk.Combobox(p, textvariable=self.var_gp, values=["disabled", "uhid"], state="readonly"))
        self.var_abuf = tk.StringVar(value="50")
        self._row(ca, t("Buffer Audio (ms):", "Audio Buffer (ms):"), lambda p: ttk.Combobox(p, textvariable=self.var_abuf, values=["25", "50", "80", "120"], state="readonly"))

        flags = tk.Frame(ca, bg=self.theme.bg_card)
        flags.pack(fill=tk.X, pady=6)
        self.var_stay_awake = tk.BooleanVar(value=True)
        self.var_power_off_close = tk.BooleanVar(value=False)
        self.var_no_power_on = tk.BooleanVar(value=False)
        self.var_borderless = tk.BooleanVar(value=False)
        self.var_top = tk.BooleanVar(value=False)
        self.var_printfps = tk.BooleanVar(value=True)
        self.var_temp_desk = tk.BooleanVar(value=True)
        self.var_record = tk.BooleanVar(value=False)
        self.var_cam = tk.BooleanVar(value=False)
        self.var_no_hover = tk.BooleanVar(value=False)

        items = [
            (t("Mantener despierto", "Stay awake"), self.var_stay_awake),
            (t("Apagar al cerrar", "Power off on close"), self.var_power_off_close),
            (t("No encender al iniciar", "No power on"), self.var_no_power_on),
            (t("Sin bordes", "Borderless"), self.var_borderless),
            (t("Siempre encima", "Always on top"), self.var_top),
            (t("Medir FPS", "Print FPS"), self.var_printfps),
            (t("Barra escritorio temporal", "Temp desktop taskbar"), self.var_temp_desk),
            (t("Grabar MP4", "Record MP4"), self.var_record),
            (t("Modo Webcam", "Webcam Mode"), self.var_cam),
            (t("Sin mouse-hover SDK", "No SDK hover"), self.var_no_hover),
        ]
        for idx, (label, var) in enumerate(items):
            ttk.Checkbutton(flags, text=label, variable=var, command=self._update_preview).grid(row=idx // 2, column=idx % 2, sticky="w", padx=6, pady=2)

        return outer

    def _build_tools_tab(self) -> tk.Frame:
        t = i18n.t
        outer, inner = self._build_scrollable()

        cc = self._make_card(inner, t("EMPAREJAMIENTO WI-FI Y QR (ANDROID 11+)", "WI-FI & QR PAIRING (ANDROID 11+)"))
        btns = tk.Frame(cc, bg=self.theme.bg_card)
        btns.pack(fill=tk.X, pady=(0, 6))
        ttk.Button(btns, text=t("Preparar Wi-Fi desde USB", "Prepare Wi-Fi from USB"), style="Cyber.TButton", command=self._prep_wifi_async).pack(side=tk.LEFT, padx=(0, 4))
        ttk.Button(btns, text=t("Conectar IP actual", "Connect IP"), style="Cyber.TButton", command=self._connect_wifi_async).pack(side=tk.LEFT, padx=4)
        ttk.Button(btns, text=t("Solo USB", "USB Only"), style="Cyber.TButton", command=self._only_usb_async).pack(side=tk.LEFT, padx=4)
        ttk.Button(btns, text=t("Emparejar con QR", "Pair via QR"), style="Cyber.TButton", command=self._show_qr_dialog).pack(side=tk.LEFT, padx=4)

        pair_row = tk.Frame(cc, bg=self.theme.bg_card)
        pair_row.pack(fill=tk.X, pady=2)
        tk.Label(pair_row, text=t("IP:Puerto / Codigo:", "IP:Port / Code:"), bg=self.theme.bg_card, fg=self.theme.text_muted, font=("DejaVu Sans", 8)).pack(side=tk.LEFT, padx=(0, 6))
        self.var_pair_ep = tk.StringVar()
        self.var_pair_code = tk.StringVar()
        tk.Entry(pair_row, textvariable=self.var_pair_ep, width=19, bg=self.theme.bg_input, fg=self.theme.text_primary, insertbackground=self.theme.text_primary, relief="solid", bd=1).pack(side=tk.LEFT, padx=(0, 4))
        tk.Entry(pair_row, textvariable=self.var_pair_code, width=9, bg=self.theme.bg_input, fg=self.theme.text_primary, insertbackground=self.theme.text_primary, relief="solid", bd=1).pack(side=tk.LEFT, padx=(0, 6))
        ttk.Button(pair_row, text="adb pair", style="Cyber.TButton", command=self._pair_code_async).pack(side=tk.LEFT)

        cl = self._make_card(inner, t("APP COMPANERA CYBERLINK (OPCIONAL)", "CYBERLINK COMPANION APP (OPTIONAL)"))
        self.var_comp_enabled = tk.BooleanVar(value=self.config.companion_enabled)
        ttk.Checkbutton(cl, text=t("Activar receptor TCP 8765 / UDP 8766 para CyberLink.apk", "Enable TCP 8765 / UDP 8766 receiver for CyberLink.apk"), variable=self.var_comp_enabled, command=self._toggle_companion).pack(anchor="w")
        th_bg = self.theme.bg_card
        self.lbl_comp = tk.Label(cl, text="--", bg=th_bg, fg=self.theme.accent_primary, font=("DejaVu Sans Mono", 9, "bold"))
        self.lbl_comp.pack(anchor="w", pady=4)
        cb_row = tk.Frame(cl, bg=th_bg)
        cb_row.pack(fill=tk.X)
        ttk.Button(cb_row, text=t("Nuevo PIN", "New PIN"), style="Cyber.TButton", command=self._regen_pin).pack(side=tk.LEFT, padx=(0, 4))
        ttk.Button(cb_row, text=t("Exportar script .sh", "Export .sh script"), style="Cyber.TButton", command=self._export_sh).pack(side=tk.LEFT, padx=4)
        ttk.Button(cb_row, text=t("Instalar CyberLink.apk", "Install CyberLink.apk"), style="Cyber.TButton", command=self._install_apk_async).pack(side=tk.LEFT, padx=4)

        ct = self._make_card(inner, t("TERMINAL Y COMANDO EN VIVO", "LIVE COMMAND & TERMINAL"))
        self.txt_log = tk.Text(ct, height=11, bg=self.theme.bg_input, fg=self.theme.text_primary, insertbackground=self.theme.text_primary, font=("DejaVu Sans Mono", 8), relief="flat")
        self.txt_log.pack(fill=tk.BOTH, expand=True)
        return outer

    # ---- Config & Profiles ----
    def _refresh_profiles(self, select_name: str) -> None:
        self.profiles = get_builtin_profiles()
        for bp in self.profiles:
            if bp.name in self.config.built_in_overrides:
                bp.options = self.config.built_in_overrides[bp.name].clone()
        self.profiles.extend(self.config.custom_profiles)
        self.lb_profiles.delete(0, tk.END)
        pick = 0
        for idx, p in enumerate(self.profiles):
            cat = i18n.display_category(p.category)
            ov = (" • EDITED" if i18n.is_english() else " • EDITADO") if (p.is_built_in and p.name in self.config.built_in_overrides) else ""
            self.lb_profiles.insert(tk.END, f"[{cat}{ov}] {i18n.display_profile_name(p.name)}")
            if p.name == select_name:
                pick = idx
        if self.profiles:
            self.lb_profiles.selection_set(pick)
            self.selected_profile = self.profiles[pick]
            self._update_profile_buttons()

    def _update_profile_buttons(self) -> None:
        p = self.selected_profile
        if not p:
            return
        if p.is_built_in:
            self.btn_del_prof.configure(text=i18n.t("De Fabrica", "Default"))
        else:
            self.btn_del_prof.configure(text=i18n.t("Borrar", "Delete"))

    def _on_profile_selected(self, event=None) -> None:
        sel = self.lb_profiles.curselection()
        if not sel:
            return
        p = self.profiles[sel[0]]
        self.selected_profile = p
        self.config.last_profile_name = p.name
        prev_link = self.var_link.get()
        prev_ip = self.var_wifi_ip.get()
        self._load_options_to_ui(p.options)
        if not self.var_wifi_ip.get().strip() and prev_ip.strip():
            self.var_wifi_ip.set(prev_ip.strip())
        if self.var_lock_link.get():
            self.var_link.set(prev_link)
        self._update_profile_buttons()
        self._update_preview()

    def _load_options_to_ui(self, o: LaunchOptions) -> None:
        self.var_link.set("Wi-Fi (-e)" if o.link_mode == "wifi" else (i18n.t("Activar Wi-Fi", "Enable Wi-Fi") if o.link_mode == "tcpip_setup" else "USB (-d)"))
        self.var_wifi_ip.set(o.wifi_ip or "")
        self.var_display.set(i18n.t("Escritorio Virtual 16:9", "Virtual Desktop 16:9") if o.is_virtual_display() else i18n.t("Espejo del Telefono", "Phone Mirror"))
        self.var_res.set(o.resolution_mode or "1600")
        self.var_fit.set(o.render_fit or "ambient")
        self.var_fps.set(str(o.max_fps))
        self.var_bitrate.set(max(2, min(24, o.bitrate_mbps or 12)))
        self.var_screen_off.set(o.turn_screen_off)
        self.var_fullscreen.set(o.fullscreen)
        self.var_audio.set(o.audio_enabled)
        self.var_km.set(o.keymapper_enabled)
        self.var_km_prof.set(o.keymapper_profile or "Default_FPS.ini")
        self.var_codec.set(o.video_codec or "h264")
        self.var_encoder.set(o.video_encoder if o.video_encoder else "Auto (Universal)")
        self.var_hwdec.set(o.hwdec_mode or "auto")
        self.var_render.set(o.render_driver or "")
        self.var_vbuf.set(str(o.video_buffer_ms))
        self.var_dpi.set(o.virtual_dpi or 180)
        self.var_orient.set(str(o.capture_orientation))
        self.var_mouse.set(o.mouse_mode or "sdk")
        self.var_kb.set(o.keyboard_mode or "sdk")
        self.var_gp.set(o.gamepad_mode or "disabled")
        self.var_abuf.set(str(o.audio_buffer_ms or 50))
        self.var_stay_awake.set(o.stay_awake)
        self.var_power_off_close.set(o.power_off_on_close)
        self.var_no_power_on.set(o.no_power_on)
        self.var_borderless.set(o.borderless)
        self.var_top.set(o.always_on_top)
        self.var_printfps.set(o.print_fps)
        self.var_temp_desk.set(o.temp_desktop_taskbar)
        self.var_record.set(o.record_enabled)
        self.var_cam.set(o.camera_mode)
        self.var_no_hover.set(o.no_mouse_hover)

    def _read_options_from_ui(self) -> LaunchOptions:
        lv = self.var_link.get()
        link = "wifi" if "Wi-Fi (-e)" in lv else ("tcpip_setup" if lv != "USB (-d)" else "usb")
        sel_dev = self._get_selected_device_serial() or ""
        enc = self.var_encoder.get()
        disp = "virtual" if ("16:9" in self.var_display.get()) else "mirror"
        return LaunchOptions(
            link_mode=link,
            wifi_ip=self.var_wifi_ip.get().strip(),
            target_serial=sel_dev,
            video_codec=self.var_codec.get(),
            video_encoder="" if enc.startswith("Auto") else enc,
            display_mode=disp,
            resolution_mode=self.var_res.get(),
            virtual_dpi=int(self.var_dpi.get() or 180),
            bitrate_mbps=int(self.var_bitrate.get() or 12),
            max_fps=int(self.var_fps.get() or 60),
            render_driver=self.var_render.get(),
            hwdec_mode=self.var_hwdec.get(),
            render_fit=self.var_fit.get(),
            video_buffer_ms=int(self.var_vbuf.get() or 0),
            capture_orientation=int(self.var_orient.get() or 0),
            audio_enabled=self.var_audio.get(),
            audio_buffer_ms=int(self.var_abuf.get() or 50),
            mouse_mode=self.var_mouse.get(),
            keyboard_mode=self.var_kb.get(),
            gamepad_mode=self.var_gp.get(),
            no_mouse_hover=self.var_no_hover.get(),
            turn_screen_off=self.var_screen_off.get(),
            stay_awake=self.var_stay_awake.get(),
            power_off_on_close=self.var_power_off_close.get(),
            no_power_on=self.var_no_power_on.get(),
            fullscreen=self.var_fullscreen.get(),
            borderless=self.var_borderless.get(),
            always_on_top=self.var_top.get(),
            print_fps=self.var_printfps.get(),
            temp_desktop_taskbar=self.var_temp_desk.get(),
            record_enabled=self.var_record.get(),
            camera_mode=self.var_cam.get(),
            keymapper_enabled=self.var_km.get(),
            keymapper_profile=self.var_km_prof.get().strip() or "Default_FPS.ini",
        )

    def _get_selected_device_serial(self) -> Optional[str]:
        val = self.var_device.get() if hasattr(self, "var_device") else ""
        if not val or val.startswith("Auto"):
            return None
        return val.split()[0].strip()

    def _get_target_serial(self) -> Optional[str]:
        return self._get_selected_device_serial() or self.active_usb_serial or self.active_wifi_serial

    def _update_preview(self) -> None:
        if not hasattr(self, "lbl_summary"):
            return
        o = self._read_options_from_ui()
        mode = i18n.t("ESCRITORIO", "DESKTOP") if o.is_virtual_display() else ("WEBCAM" if o.camera_mode else i18n.t("ESPEJO", "MIRROR"))
        fps = "Max" if o.max_fps == 0 else f"{o.max_fps}fps"
        self.lbl_summary.configure(text=f"{mode} • {o.video_codec.upper()} • {o.resolution_mode} • {o.bitrate_mbps}M • {fps} • {o.hwdec_mode.upper()} • {o.link_mode.upper()}")

    def _save_to_current_profile(self) -> None:
        if not self.selected_profile:
            return
        opt = self._read_options_from_ui()
        if self.selected_profile.is_built_in:
            self.config.built_in_overrides[self.selected_profile.name] = opt
        else:
            self.selected_profile.options = opt
        self.config.save()
        self._refresh_profiles(self.selected_profile.name)
        self.append_log(f"[PROFILE] Saved: {self.selected_profile.name}")

    def _restore_current_profile(self) -> None:
        if self.selected_profile:
            self._load_options_to_ui(self.selected_profile.options)
            self._update_preview()

    def _delete_or_reset_profile(self) -> None:
        p = self.selected_profile
        if not p:
            return
        if p.is_built_in:
            self.config.built_in_overrides.pop(p.name, None)
            self.config.save()
            self._refresh_profiles(p.name)
        else:
            self.config.custom_profiles = [x for x in self.config.custom_profiles if x.name != p.name]
            self.config.save()
            self._refresh_profiles("")

    def _create_custom_profile(self) -> None:
        name = self.var_new_prof.get().strip()
        if not name:
            return
        opt = self._read_options_from_ui()
        self.config.custom_profiles.append(ScrcpyProfile(name=name, category="CUSTOM", summary=f"{opt.resolution_mode} • {opt.max_fps}fps", options=opt, is_built_in=False))
        self.config.save()
        self.var_new_prof.set("")
        self._refresh_profiles(name)

    def _on_lang_change(self, event=None) -> None:
        new_lang = "en" if self.var_lang.get() == "EN" else "es"
        if new_lang != self.config.language:
            self.config.language = new_lang
            i18n.set_lang(new_lang)
            self.config.save()
            self.root.after(10, self._rebuild_ui)

    def _on_theme_change(self, event=None) -> None:
        name = self.var_theme.get()
        if name != self.config.theme_name:
            self.config.theme_name = name
            self.config.save()
            self.root.after(10, self._rebuild_ui)

    def _on_lock_link_toggle(self) -> None:
        self.config.lock_link_mode = self.var_lock_link.get()
        self.config.save()

    # ---- Logging ----
    def append_log(self, msg: str) -> None:
        if not hasattr(self, "txt_log"):
            return
        self.txt_log.insert(tk.END, msg + "\n")
        self.txt_log.see(tk.END)

    def append_log_threadsafe(self, msg: str) -> None:
        self.root.after(0, lambda: self.append_log(msg))

    # ---- Device polling ----
    def _poll_devices_loop(self) -> None:
        self._refresh_devices_async()
        self.root.after(5000, self._poll_devices_loop)

    def _refresh_devices_async(self) -> None:
        if self.busy_adb:
            return
        def worker():
            self.adb.refresh_binaries()
            if not self.adb.has_adb or not self.adb.has_scrcpy:
                self.root.after(0, self._show_missing_runtime)
                return
            devs = self.adb.get_devices()
            self.last_devices = devs
            usb_s, wifi_s, offline, unauth = None, None, False, False
            labels = [i18n.t("Auto (1 equipo)", "Auto (single)")]
            for d in devs:
                if d.state == "device":
                    if d.transport == "usb":
                        usb_s = d.serial
                    else:
                        wifi_s = d.serial
                    tag = "USB" if d.transport == "usb" else "WI-FI"
                    extra = f" • {d.model}" if d.model else ""
                    labels.append(f"{d.serial} [{tag}{extra}]")
                elif d.state == "offline":
                    offline = True
                elif d.state == "unauthorized":
                    unauth = True
            self.active_usb_serial = usb_s
            self.active_wifi_serial = wifi_s
            tel_serial = self._get_target_serial()
            tel = self.adb.get_telemetry(tel_serial) if tel_serial else None
            self.root.after(0, lambda: self._apply_device_status(labels, usb_s, wifi_s, offline, unauth, tel))

        threading.Thread(target=worker, daemon=True).start()

    def _show_missing_runtime(self) -> None:
        th = self.theme
        self.lbl_status.configure(text=i18n.t("FALTA SCRCPY", "MISSING SCRCPY"), fg=th.accent_alert, highlightbackground=th.accent_alert)
        self.lbl_telemetry.configure(text=i18n.t("Instala scrcpy y adb (ej. sudo apt install scrcpy adb / sudo pacman -S scrcpy android-tools).", "Install scrcpy and adb (e.g. sudo apt install scrcpy adb / sudo pacman -S scrcpy android-tools)."))

    def _apply_device_status(self, labels, usb_s, wifi_s, offline, unauth, tel: Optional[DeviceTelemetry]) -> None:
        th = self.theme
        cur = self.var_device.get()
        self.cb_device.configure(values=labels)
        if cur not in labels:
            self.var_device.set(labels[0])

        if usb_s and wifi_s:
            self.lbl_status.configure(text="USB + WI-FI", fg=th.accent_primary, highlightbackground=th.accent_primary)
        elif usb_s:
            self.lbl_status.configure(text="USB ONLINE", fg=th.accent_secondary, highlightbackground=th.accent_secondary)
        elif wifi_s:
            self.lbl_status.configure(text="WI-FI ONLINE", fg=th.accent_primary, highlightbackground=th.accent_primary)
        elif unauth:
            self.lbl_status.configure(text=i18n.t("AUTORIZAR USB", "AUTHORIZE USB"), fg=th.accent_alert, highlightbackground=th.accent_alert)
            self.lbl_telemetry.configure(text=i18n.t("Acepta depuracion USB en tu telefono.", "Accept USB debugging prompt on your phone."))
            return
        elif offline:
            self.lbl_status.configure(text="ADB OFFLINE", fg=th.accent_alert, highlightbackground=th.accent_alert)
            self.lbl_telemetry.configure(text=i18n.t("Pulsa 'Reiniciar ADB' o reconecta el cable.", "Click 'Restart ADB' or replug cable."))
            return
        else:
            self.lbl_status.configure(text=i18n.t("DESCONECTADO", "DISCONNECTED"), fg=th.accent_alert, highlightbackground=th.accent_alert)
            self.lbl_telemetry.configure(text=i18n.t("Conecta tu telefono por USB o activa Wi-Fi ADB.", "Connect your phone via USB or enable Wi-Fi ADB."))
            return

        if tel and tel.connected:
            self.last_telemetry = tel
            self.active_device_name = tel.market_name or "Android"
            hz = f" • {tel.refresh_hz}Hz" if tel.refresh_hz > 0 else ""
            soc = f" • {tel.soc_name}" if tel.soc_name else ""
            chg = i18n.t(" (Cargando)", " (Charging)") if tel.is_charging else ""
            self.lbl_telemetry.configure(text=f"{tel.market_name} • Android {tel.android_version} • {tel.resolution}{hz}{soc} • Bat {tel.battery_level}%{chg} • {tel.battery_temp_c:.1f} C")

    # ---- Actions ----
    def _launch_scrcpy(self, time_limit: int = 0) -> None:
        if self.active_proc and self.active_proc.poll() is None:
            self.append_log("[INFO] scrcpy is already running.")
            return
        self.adb.refresh_binaries()
        if not self.adb.has_adb or not self.adb.has_scrcpy:
            self._show_missing_runtime()
            return
        opt = self._read_options_from_ui()
        # Avoid scrcpy error when 2+ USB or Wi-Fi devices are attached simultaneously
        usb_list = [d.serial for d in self.last_devices if d.state == "device" and d.transport == "usb"]
        wifi_list = [d.serial for d in self.last_devices if d.state == "device" and d.transport != "usb"]
        if not opt.target_serial:
            if opt.link_mode == "usb" and len(usb_list) >= 2:
                opt.target_serial = usb_list[0]
                self.append_log(f"[MULTI] {len(usb_list)} USB devices found; using {opt.target_serial}")
            elif opt.link_mode == "wifi" and len(wifi_list) >= 2:
                opt.target_serial = wifi_list[0]
                self.append_log(f"[MULTI] {len(wifi_list)} Wi-Fi devices found; using {opt.target_serial}")

        target_serial = opt.target_serial or (self.active_wifi_serial if opt.link_mode == "wifi" else self.active_usb_serial)
        if not opt.camera_mode and opt.is_virtual_display() and opt.temp_desktop_taskbar and target_serial:
            if not self.config.pending_desktop_restore.has_pending_restore:
                self.config.pending_desktop_restore = self.adb.snapshot_desktop_settings(target_serial)
                self.config.save()
            self.adb.enable_clean_desktop_taskbar(target_serial)

        flags = self.adb.get_supported_scrcpy_flags()
        args, rec = opt.build_arguments(self.keymapper_dir, self.recordings_dir, time_limit, self.active_device_name, supported_flags=flags)
        self.append_log(">> scrcpy " + " ".join(shlex.quote(a) for a in args))
        if rec:
            self.append_log(f"[REC] Saving to {rec}")
        self.lbl_fps.configure(text=i18n.t("FPS EN VIVO: INICIANDO...", "LIVE FPS: STARTING..."))

        def on_line(line: str):
            self.append_log_threadsafe(line)
            m = re.search(r"INFO:\s*(\d+)\s*fps", line)
            if m:
                fps_val = m.group(1)
                self.root.after(0, lambda v=fps_val: self.lbl_fps.configure(text=f"FPS: {v}"))

        def on_exit(rc: int):
            self.active_proc = None
            if self.config.pending_desktop_restore.has_pending_restore and target_serial:
                self.adb.restore_desktop_settings(target_serial, self.config.pending_desktop_restore)
                self.config.pending_desktop_restore.has_pending_restore = False
                self.config.save()
            self.root.after(0, lambda: self.lbl_fps.configure(text=i18n.t("FPS EN VIVO: --", "LIVE FPS: --")))
            self.append_log_threadsafe(f"[INFO] scrcpy exited (code {rc})")

        self.active_proc = self.adb.start_scrcpy(args, on_line, on_exit)

    def _stop_scrcpy(self) -> None:
        if self.active_proc and self.active_proc.poll() is None:
            try:
                self.active_proc.terminate()
                self.active_proc.wait(timeout=2)
            except Exception:
                try:
                    self.active_proc.kill()
                except Exception:
                    pass
        self.active_proc = None
        self.lbl_fps.configure(text=i18n.t("FPS EN VIVO: --", "LIVE FPS: --"))

    def _clean_adb_async(self) -> None:
        self.busy_adb = True
        def work():
            try:
                self._stop_scrcpy()
                res = self.adb.clean_adb_session()
                self.append_log_threadsafe(f"[ADB] {res or 'Cleaned.'}")
            finally:
                self.busy_adb = False
                self.root.after(0, self._refresh_devices_async)
        threading.Thread(target=work, daemon=True).start()

    def _restart_adb_async(self) -> None:
        self.busy_adb = True
        def work():
            try:
                self._stop_scrcpy()
                res = self.adb.restart_adb()
                self.append_log_threadsafe(f"[ADB] {res or 'Restarted.'}")
            finally:
                self.busy_adb = False
                self.root.after(0, self._refresh_devices_async)
        threading.Thread(target=work, daemon=True).start()

    def _scan_encoders_async(self) -> None:
        serial = self._get_target_serial()
        codec = self.var_codec.get()
        def work():
            encs = self.adb.list_video_encoders(serial or "", codec)
            choices = ["Auto (Universal)"] + encs
            self.root.after(0, lambda: self._apply_encoders(choices, encs))
        threading.Thread(target=work, daemon=True).start()

    def _apply_encoders(self, choices: List[str], encs: List[str]) -> None:
        self.encoder_choices = choices
        self.cb_encoder.configure(values=choices)
        self.var_encoder.set("Auto (Universal)")
        self.append_log(f"[ENCODER] Found {len(encs)}: {', '.join(encs)}")

    def _auto_tune_async(self) -> None:
        serial = self._get_target_serial()
        if not serial:
            self.append_log("[AUTO-TUNE] Connect a phone first.")
            return
        def work():
            tel = self.adb.get_telemetry(serial)
            if not tel.connected:
                return
            m = re.search(r"(\d+)x(\d+)", tel.resolution or "")
            max_dim = 1600
            if m:
                longer = max(int(m.group(1)), int(m.group(2)))
                if 0 < longer <= 1600:
                    max_dim = 1280
            is_wifi = "Wi-Fi" in self.var_link.get()
            br = 8 if is_wifi else (12 if max_dim >= 1600 else 10)
            fps = 30 if (0 < tel.refresh_hz < 60) else 60
            def apply():
                self.var_codec.set("h264")
                self.var_encoder.set("Auto (Universal)")
                if "16:9" not in self.var_display.get():
                    self.var_res.set(str(max_dim))
                self.var_bitrate.set(br)
                self.var_fps.set(str(fps))
                self._update_preview()
                self.append_log(f"[AUTO-TUNE] {tel.market_name} ({tel.resolution}, {tel.refresh_hz}Hz) -> H.264 Auto, {max_dim}p, {br}Mbps, {fps}fps")
            self.root.after(0, apply)
        threading.Thread(target=work, daemon=True).start()

    def _prep_wifi_async(self) -> None:
        if not self.active_usb_serial:
            self.append_log("[WI-FI] Connect USB first (or use QR pairing).")
            return
        def work():
            res = self.adb.enable_tcpip_from_usb(self.active_usb_serial or "")
            self.append_log_threadsafe(f"[WI-FI] {res}")
            m = re.search(r"IP=(\d{1,3}(?:\.\d{1,3}){3}):5555", res)
            if m:
                ip = m.group(1)
                self.root.after(0, lambda: (self.var_wifi_ip.set(ip), self.var_link.set("Wi-Fi (-e)"), self._update_preview()))
        threading.Thread(target=work, daemon=True).start()

    def _connect_wifi_async(self) -> None:
        ip = self.var_wifi_ip.get().strip()
        threading.Thread(target=lambda: self.append_log_threadsafe(f"[WI-FI] {self.adb.connect_wifi(ip)}"), daemon=True).start()

    def _only_usb_async(self) -> None:
        def work():
            self.adb.disconnect_all()
            self.root.after(0, lambda: (self.var_link.set("USB (-d)"), self._update_preview()))
            self.append_log_threadsafe("[LINK] Disconnected Wi-Fi. USB mode active.")
        threading.Thread(target=work, daemon=True).start()

    def _pair_code_async(self) -> None:
        ep, code = self.var_pair_ep.get().strip(), self.var_pair_code.get().strip()
        threading.Thread(target=lambda: self.append_log_threadsafe(f"[PAIR] {self.adb.pair_wifi(ep, code)}"), daemon=True).start()

    def _show_qr_dialog(self) -> None:
        svc = f"CyberScrcpy-{random.randint(1000, 9999)}"
        alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"
        passwd = "".join(random.choice(alphabet) for _ in range(8))
        payload = f"WIFI:T:ADB;S:{svc};P:{passwd};;"
        matrix = encode_matrix(payload)

        dlg = tk.Toplevel(self.root)
        dlg.title(i18n.t("Emparejamiento Wi-Fi por QR (Android 11+)", "Wi-Fi QR Pairing (Android 11+)"))
        dlg.configure(bg=self.theme.bg_main)
        dlg.resizable(False, False)

        tk.Label(dlg, text=i18n.t("Escanea con Depuracion Inalambrica", "Scan with Wireless Debugging"), bg=self.theme.bg_main, fg=self.theme.accent_primary, font=("DejaVu Sans", 11, "bold")).pack(pady=(14, 4), padx=16)
        tk.Label(dlg, text=i18n.t("Opciones de desarrollador -> Depuracion inalambrica -> QR", "Developer options -> Wireless debugging -> Pair with QR"), bg=self.theme.bg_main, fg=self.theme.text_muted, font=("DejaVu Sans", 8)).pack(pady=(0, 10))

        scale, quiet = 6, 3
        n = len(matrix)
        side = (n + quiet * 2) * scale
        cv = tk.Canvas(dlg, width=side, height=side, bg="#FFFFFF", highlightthickness=0)
        cv.pack(padx=16, pady=4)
        for y in range(n):
            for x in range(n):
                if matrix[y][x]:
                    x0 = (x + quiet) * scale
                    y0 = (y + quiet) * scale
                    cv.create_rectangle(x0, y0, x0 + scale, y0 + scale, fill="#080B12", outline="")

        status = tk.Label(dlg, text=i18n.t("Esperando escaneo via mDNS...", "Waiting for scan via mDNS..."), bg=self.theme.bg_main, fg=self.theme.accent_secondary, font=("DejaVu Sans", 9))
        status.pack(pady=10)
        alive = [True]

        def poll():
            if not alive[0]:
                return
            def work():
                eps = self.adb.get_mdns_pairing_endpoints()
                if eps and alive[0]:
                    res = self.adb.pair_wifi(eps[0], passwd)
                    self.append_log_threadsafe(f"[QR PAIR] {res}")
                    if "successfully paired" in res.lower():
                        conn = self.adb.try_connect_mdns()
                        self.root.after(0, lambda: status.configure(text=i18n.t("Emparejado! ", "Paired! ") + conn))
                        self.root.after(1200, dlg.destroy)
                        return
                self.root.after(1500, poll)
            threading.Thread(target=work, daemon=True).start()

        dlg.protocol("WM_DELETE_WINDOW", lambda: (alive.__setitem__(0, False), dlg.destroy()))
        dlg.after(1000, poll)

    def _ensure_default_keymapper(self) -> None:
        ini = self.keymapper_dir / "Default_FPS.ini"
        if not ini.exists():
            ini.write_text("[aim]\nx=0.720\ny=0.500\nsens_x=0.00180\nsens_y=0.00180\nbox=0.160\n\n[joystick]\nx=0.160\ny=0.720\nradius=0.110\n\n[mouse]\nleft=0.860,0.720\nright=0.900,0.450\n\n[keys]\n", encoding="utf-8")
            self.append_log(f"[KEYMAPPER] Created {ini}")
        else:
            self.append_log(f"[KEYMAPPER] Exists: {ini}")

    def _toggle_companion(self) -> None:
        self.config.companion_enabled = self.var_comp_enabled.get()
        self.config.save()
        if self.config.companion_enabled:
            self.companion.start(self.config.companion_port)
        else:
            self.companion.stop()
        self._update_companion_label()

    def _regen_pin(self) -> None:
        self.config.companion_pin = generate_pin6()
        self.config.save()
        self._update_companion_label()

    def _update_companion_label(self) -> None:
        if not hasattr(self, "lbl_comp"):
            return
        if self.companion.is_running:
            self.lbl_comp.configure(text=f"IP: {get_local_lan_ip()}  •  PORT: {self.config.companion_port}  •  PIN: {self.config.companion_pin}")
        else:
            self.lbl_comp.configure(text=i18n.t("Receptor apagado", "Receiver stopped"))

    def _export_sh(self) -> None:
        path = filedialog.asksaveasfilename(defaultextension=".sh", filetypes=[("Shell script", "*.sh")])
        if not path:
            return
        opt = self._read_options_from_ui()
        args, _ = opt.build_arguments(self.keymapper_dir, self.recordings_dir, 0, self.active_device_name)
        body = "#!/usr/bin/env bash\nset -euo pipefail\nscrcpy " + " ".join(shlex.quote(a) for a in args) + "\n"
        p = Path(path)
        p.write_text(body, encoding="utf-8")
        os.chmod(p, 0o755)
        self.append_log(f"[EXPORT] Saved {p}")

    def _install_apk_async(self) -> None:
        serial = self._get_target_serial()
        apk = self.base_dir / "CyberLink.apk"
        if not serial:
            self.append_log("[CYBERLINK] Connect a phone first.")
            return
        if not apk.exists():
            self.append_log(f"[CYBERLINK] Missing {apk}")
            return
        threading.Thread(target=lambda: self.append_log_threadsafe(f"[CYBERLINK] {self.adb.install_apk(serial, apk)}"), daemon=True).start()

    def _check_updates_async(self) -> None:
        repo = self.config.github_repo.strip()
        if not repo:
            return
        def work():
            try:
                req = urllib.request.Request(f"https://api.github.com/repos/{repo}/releases/latest", headers={"User-Agent": f"CyberScrcpy-Linux/{APP_VERSION}"})
                with urllib.request.urlopen(req, timeout=8) as resp:
                    data = json.loads(resp.read().decode("utf-8"))
                latest = str(data.get("tag_name", "")).lstrip("vV")
                if latest == APP_VERSION:
                    self.append_log_threadsafe(f"[UPDATES] Up to date: v{APP_VERSION}")
                else:
                    self.append_log_threadsafe(f"[UPDATES] New release v{latest}: https://github.com/{repo}/releases/latest")
            except Exception as ex:
                self.append_log_threadsafe(f"[UPDATES] Error: {ex}")
        threading.Thread(target=work, daemon=True).start()

    # ---- Companion Server Callbacks ----
    def _build_companion_status(self) -> Dict:
        devs = self.adb.get_devices()
        usb_on, wifi_on, offline = False, False, False
        usb_s, wifi_s = None, None
        for d in devs:
            if d.state == "device":
                if d.transport == "usb":
                    usb_on, usb_s = True, d.serial
                else:
                    wifi_on, wifi_s = True, d.serial
            elif d.state == "offline":
                offline = True
        return {
            "host": os.uname().nodename if hasattr(os, "uname") else "Linux-PC",
            "lanIp": get_local_lan_ip(),
            "port": self.config.companion_port,
            "usbOnline": usb_on,
            "wifiOnline": wifi_on,
            "offline": offline,
            "usbSerial": usb_s,
            "wifiSerial": wifi_s,
            "streaming": bool(self.active_proc and self.active_proc.poll() is None),
            "activeProfile": self.selected_profile.name if self.selected_profile else "",
            "activeLinkMode": "wifi" if "Wi-Fi" in self.var_link.get() else "usb",
            "activeDevice": self.active_device_name,
            "language": i18n.get_lang(),
            "profiles": [p.name for p in self.profiles],
            "mdnsEndpoints": self.adb.get_mdns_connect_endpoints(),
            "conflictWarning": "",
        }

    def _handle_companion_action(self, req: Dict) -> str:
        act = str(req.get("action", "")).strip().lower()
        if act == "stop":
            self.root.after(0, self._stop_scrcpy)
            return "Stopped."
        if act == "clean_adb":
            return self.adb.clean_adb_session() or "Cleaned."
        if act == "restart_adb":
            return self.adb.restart_adb() or "Restarted."
        if act == "only_usb":
            self.adb.disconnect_all()
            self.root.after(0, lambda: (self.var_link.set("USB (-d)"), self._update_preview()))
            return "Switched to USB."
        if act == "pair":
            return self.adb.pair_wifi(str(req.get("ipPort", "")), str(req.get("code", "")))
        if act == "prepare_wifi":
            ep = self.adb.try_connect_mdns()
            if ep:
                self.root.after(0, lambda: (self.var_wifi_ip.set(ep), self.var_link.set("Wi-Fi (-e)"), self._update_preview()))
                return f"Connected mDNS: {ep}"
            if self.active_usb_serial:
                return self.adb.enable_tcpip_from_usb(self.active_usb_serial)
            pip = str(req.get("phoneIp", "")).strip()
            if pip:
                res = self.adb.connect_wifi(pip)
                self.root.after(0, lambda: (self.var_wifi_ip.set(pip), self.var_link.set("Wi-Fi (-e)"), self._update_preview()))
                return res
            return "ERROR: Enable Wireless Debugging or connect USB first."
        if act in ("launch", "set_link"):
            prof_name = str(req.get("profile", "")).strip()
            link = str(req.get("link", "")).strip().lower()
            phone_ip = str(req.get("phoneIp", "")).strip()

            def apply_and_go():
                if prof_name:
                    for idx, p in enumerate(self.profiles):
                        if p.name.lower() == prof_name.lower():
                            self.lb_profiles.selection_clear(0, tk.END)
                            self.lb_profiles.selection_set(idx)
                            self._on_profile_selected()
                            break
                if link == "wifi":
                    self.var_link.set("Wi-Fi (-e)")
                    if phone_ip:
                        cur = self.var_wifi_ip.get().strip()
                        if not cur or ":" not in cur or cur.endswith(":5555"):
                            self.var_wifi_ip.set(phone_ip)
                elif link == "usb":
                    self.var_link.set("USB (-d)")
                self._update_preview()
                if act == "launch":
                    self._launch_scrcpy(0)

            self.root.after(0, apply_and_go)
            return "Launching stream..." if act == "launch" else "Link updated."
        return "ERROR: Unknown action."

    def _on_close(self) -> None:
        self.companion.stop()
        self._stop_scrcpy()
        self.config.last_options = self._read_options_from_ui()
        self.config.save()
        self.root.destroy()
