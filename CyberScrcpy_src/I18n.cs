using System;

namespace CyberScrcpy
{
    public static class I18n
    {
        public static string CurrentLang = "es";

        public static bool IsEnglish
        {
            get { return string.Equals(CurrentLang, "en", StringComparison.OrdinalIgnoreCase); }
        }

        public static string T(string es, string en)
        {
            return IsEnglish ? en : es;
        }

        public static string DisplayCategory(string cat)
        {
            if (!IsEnglish) return string.IsNullOrEmpty(cat) ? "CUSTOM" : cat;
            if (cat == "DIARIO") return "DAILY";
            if (cat == "ESCRITORIO") return "DESKTOP";
            if (cat == "CAMARA") return "CAMERA";
            return string.IsNullOrEmpty(cat) ? "CUSTOM" : cat;
        }

        public static string DisplayProfileName(string internalName)
        {
            if (!IsEnglish || string.IsNullOrEmpty(internalName)) return internalName;
            switch (internalName)
            {
                case "1. Juegos (Max Fluidez)": return "1. Gaming (Max Fluidity)";
                case "2. Juegos Tactiles (Keymapper)": return "2. Touch Gaming (Keymapper)";
                case "3. Juegos PC / Mando (UHID)": return "3. PC Games / Gamepad (UHID)";
                case "4. Uso Diario (Equilibrado)": return "4. Daily Use (Balanced)";
                case "5. Escritorio PC (16:9)": return "5. PC Desktop (16:9)";
                case "6. Webcam PC (Camara)": return "6. PC Webcam (Camera)";
                case "7. Wi-Fi (Inalambrico)": return "7. Wi-Fi (Wireless)";
                default: return internalName;
            }
        }

        public static string DisplayProfileSummary(string internalName, string defaultSummary)
        {
            if (!IsEnglish) return defaultSummary;
            switch (internalName)
            {
                case "1. Juegos (Max Fluidez)": return "GPU Mirror • 60fps • Screen Off • Stretch 100%";
                case "2. Juegos Tactiles (Keymapper)": return "WASD + FPS Mouse (F12) • 60fps • Stretch 100%";
                case "3. Juegos PC / Mando (UHID)": return "UHID Mouse/KB/Gamepad • Left Alt releases cursor";
                case "4. Uso Diario (Equilibrado)": return "60fps • Ambilight Blurred Bars • Screen ON";
                case "5. Escritorio PC (16:9)": return "1920x1080/180 • Temp Taskbar • UHID Keyboard";
                case "6. Webcam PC (Camara)": return "Rear Cam 720p • 30fps • Borderless Window";
                case "7. Wi-Fi (Inalambrico)": return "Wireless • 1280p • 60fps • 8Mbps • Ambilight";
                default: return defaultSummary;
            }
        }
    }
}
