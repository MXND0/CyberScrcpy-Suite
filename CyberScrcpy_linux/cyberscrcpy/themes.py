from __future__ import annotations
from dataclasses import dataclass
from typing import List


@dataclass
class CyberTheme:
    name: str
    tagline: str
    bg_main: str
    bg_panel: str
    bg_card: str
    bg_input: str
    border: str
    accent_primary: str
    accent_secondary: str
    accent_alert: str
    text_primary: str
    text_muted: str


def get_themes() -> List[CyberTheme]:
    return [
        CyberTheme(
            name="Night City Neon",
            tagline="Amarillo ciber + Cian",
            bg_main="#080B12",
            bg_panel="#0D1220",
            bg_card="#121829",
            bg_input="#090D16",
            border="#273452",
            accent_primary="#FCEE09",
            accent_secondary="#00F0FF",
            accent_alert="#FF2A6D",
            text_primary="#EAF2FF",
            text_muted="#8C9BB8",
        ),
        CyberTheme(
            name="Edgerunners Cyan",
            tagline="Cian electrico + Magenta",
            bg_main="#050A14",
            bg_panel="#091224",
            bg_card="#0E1B33",
            bg_input="#070D19",
            border="#1B3B66",
            accent_primary="#00F0FF",
            accent_secondary="#FF2A85",
            accent_alert="#FFE600",
            text_primary="#E6F9FF",
            text_muted="#7AA5C7",
        ),
        CyberTheme(
            name="Arasaka Red",
            tagline="Rojo corporativo + Plata",
            bg_main="#0D0708",
            bg_panel="#170C0E",
            bg_card="#221114",
            bg_input="#10080A",
            border="#4D1E26",
            accent_primary="#FF2E4C",
            accent_secondary="#D8E2EB",
            accent_alert="#FF9900",
            text_primary="#FFF0F2",
            text_muted="#A88086",
        ),
        CyberTheme(
            name="Netrunner Green",
            tagline="Verde matriz + Aqua",
            bg_main="#050E0A",
            bg_panel="#0A1912",
            bg_card="#0F241A",
            bg_input="#06120C",
            border="#1D4D36",
            accent_primary="#00FF9C",
            accent_secondary="#00C8FF",
            accent_alert="#FF3366",
            text_primary="#E2FFF0",
            text_muted="#73AD8B",
        ),
        CyberTheme(
            name="Synthwave Sunset",
            tagline="Naranja solar + Violeta",
            bg_main="#100720",
            bg_panel="#190C30",
            bg_card="#241242",
            bg_input="#120824",
            border="#472178",
            accent_primary="#FF7B00",
            accent_secondary="#BD00FF",
            accent_alert="#00F0FF",
            text_primary="#FFF0F6",
            text_muted="#B096CC",
        ),
    ]


def get_theme_by_name(name: str) -> CyberTheme:
    themes = get_themes()
    for th in themes:
        if th.name == name:
            return th
    return themes[0]
