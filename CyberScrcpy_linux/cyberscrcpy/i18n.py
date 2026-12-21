from __future__ import annotations

_CURRENT_LANG = "es"


def set_lang(lang: str) -> None:
    global _CURRENT_LANG
    _CURRENT_LANG = "en" if str(lang).lower().startswith("en") else "es"


def get_lang() -> str:
    return _CURRENT_LANG


def is_english() -> bool:
    return _CURRENT_LANG == "en"


def t(es: str, en: str) -> str:
    return en if is_english() else es


def display_category(cat: str) -> str:
    c = (cat or "CUSTOM").upper()
    if not is_english():
        return c
    return {"DIARIO": "DAILY", "ESCRITORIO": "DESKTOP", "CAMARA": "CAMERA"}.get(c, c)


def display_profile_name(internal_name: str) -> str:
    if not is_english():
        return internal_name
    mapping = {
        "1. Juegos (Max Fluidez)": "1. Gaming (Max Fluidity)",
        "2. Juegos Tactiles (Keymapper)": "2. Touch Gaming (Keymapper)",
        "3. Juegos PC / Mando (UHID)": "3. PC Games / Gamepad (UHID)",
        "4. Uso Diario (Equilibrado)": "4. Daily Use (Balanced)",
        "5. Escritorio PC (16:9)": "5. PC Desktop (16:9)",
        "6. Webcam PC (Camara)": "6. PC Webcam (Camera)",
        "7. Wi-Fi (Inalambrico)": "7. Wi-Fi (Wireless)",
    }
    return mapping.get(internal_name, internal_name)


def display_profile_summary(internal_name: str, default_summary: str) -> str:
    if not is_english():
        return default_summary
    mapping = {
        "1. Juegos (Max Fluidez)": "GPU Mirror • 60fps • Screen Off • Stretch 100%",
        "2. Juegos Tactiles (Keymapper)": "WASD + FPS Mouse (F12) • 60fps • Stretch 100%",
        "3. Juegos PC / Mando (UHID)": "UHID Mouse/KB/Gamepad • Left Alt releases cursor",
        "4. Uso Diario (Equilibrado)": "60fps • Ambilight Blurred Bars • Screen ON",
        "5. Escritorio PC (16:9)": "1920x1080/180 • Temp Taskbar • UHID Keyboard",
        "6. Webcam PC (Camara)": "Rear Cam 720p • 30fps • Borderless Window",
        "7. Wi-Fi (Inalambrico)": "Wireless • 1280p • 60fps • 8Mbps • Ambilight",
    }
    return mapping.get(internal_name, default_summary)
