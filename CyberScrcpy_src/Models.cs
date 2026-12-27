using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CyberScrcpy
{
    public class CyberTheme
    {
        public string Name { get; set; }
        public string Tagline { get; set; }
        public string BgMain { get; set; }
        public string BgPanel { get; set; }
        public string BgCard { get; set; }
        public string BgInput { get; set; }
        public string BorderNeon { get; set; }
        public string AccentPrimary { get; set; }
        public string AccentSecondary { get; set; }
        public string AccentAlert { get; set; }
        public string TextPrimary { get; set; }
        public string TextMuted { get; set; }

        public static List<CyberTheme> GetPresets()
        {
            var list = new List<CyberTheme>();
            list.Add(new CyberTheme
            {
                Name = "Night City Neon",
                Tagline = "Amarillo electrico + Cian",
                BgMain = "#080B12",
                BgPanel = "#0E1320",
                BgCard = "#131A2B",
                BgInput = "#0A0E17",
                BorderNeon = "#273452",
                AccentPrimary = "#FCEE09",
                AccentSecondary = "#00F0FF",
                AccentAlert = "#FF2A6D",
                TextPrimary = "#EAF2FF",
                TextMuted = "#8C9BB8"
            });
            list.Add(new CyberTheme
            {
                Name = "Edgerunners Cyan",
                Tagline = "Cian neon + Magenta",
                BgMain = "#0B0616",
                BgPanel = "#130B24",
                BgCard = "#1B1033",
                BgInput = "#0E071B",
                BorderNeon = "#382263",
                AccentPrimary = "#05D9E8",
                AccentSecondary = "#FF2A85",
                AccentAlert = "#FCEE09",
                TextPrimary = "#F4EDFF",
                TextMuted = "#9D8EC2"
            });
            list.Add(new CyberTheme
            {
                Name = "Arasaka Crimson",
                Tagline = "Rojo laser + Titanio",
                BgMain = "#09090B",
                BgPanel = "#121216",
                BgCard = "#1A1A21",
                BgInput = "#0D0D10",
                BorderNeon = "#3B1822",
                AccentPrimary = "#FF003C",
                AccentSecondary = "#E2E8F0",
                AccentAlert = "#F59E0B",
                TextPrimary = "#F8FAFC",
                TextMuted = "#94A3B8"
            });
            list.Add(new CyberTheme
            {
                Name = "Netrunner Matrix",
                Tagline = "Verde fosforo + Terminal",
                BgMain = "#040A06",
                BgPanel = "#08140C",
                BgCard = "#0D2014",
                BgInput = "#050E08",
                BorderNeon = "#18472B",
                AccentPrimary = "#00FF9C",
                AccentSecondary = "#00C8FF",
                AccentAlert = "#FF3366",
                TextPrimary = "#E2FFF0",
                TextMuted = "#73AD8B"
            });
            list.Add(new CyberTheme
            {
                Name = "Synthwave Sunset",
                Tagline = "Naranja solar + Violeta",
                BgMain = "#100720",
                BgPanel = "#190C30",
                BgCard = "#241242",
                BgInput = "#120824",
                BorderNeon = "#472178",
                AccentPrimary = "#FF7B00",
                AccentSecondary = "#BD00FF",
                AccentAlert = "#00F0FF",
                TextPrimary = "#FFF0F6",
                TextMuted = "#B096CC"
            });
            return list;
        }
    }

    public class LaunchOptions
    {
        // Connection
        public string LinkMode { get; set; } // "usb", "wifi", "tcpip_setup"
        public string WifiIp { get; set; }
        public string TargetSerial { get; set; } // "" = auto

        // Video
        public string VideoCodec { get; set; } // "h264", "h265"
        public string VideoEncoder { get; set; } // "" = Auto (universal)
        public string DisplayMode { get; set; } // "mirror", "virtual"
        public string ResolutionMode { get; set; } // mirror: "2400","1920","1600","1280","1080","native" | virtual: "v1920","v1366","v1280"
        public int VirtualDpi { get; set; }
        public int BitrateMbps { get; set; }
        public int MaxFps { get; set; } // 0 = sin limite
        public string RenderDriver { get; set; } // "", "opengl", "direct3d"
        public string HwdecMode { get; set; } // "auto", "d3d11va", "disabled"
        public string RenderFit { get; set; } // "letterbox", "unscaled", "stretched"
        public int VideoBufferMs { get; set; }
        public string CpuPriority { get; set; } // "Normal", "AboveNormal", "High"

        // Audio
        public bool AudioEnabled { get; set; }
        public string AudioSource { get; set; } // "output", "playback", "mic"
        public bool AudioDup { get; set; }
        public int AudioBufferMs { get; set; }
        public bool NoAudioPlayback { get; set; }

        // Controls
        public string MouseMode { get; set; } // "sdk", "uhid", "disabled"
        public string KeyboardMode { get; set; } // "sdk", "uhid", "disabled"
        public string GamepadMode { get; set; } // "disabled", "uhid"
        public bool NoMouseHover { get; set; }
        public string ImePolicy { get; set; } // "hide", "local", "fallback"

        // Window / Power
        public bool TurnScreenOff { get; set; }
        public bool StayAwake { get; set; }
        public bool PowerOffOnClose { get; set; }
        public bool NoPowerOn { get; set; }
        public bool Fullscreen { get; set; }
        public bool Borderless { get; set; }
        public bool AlwaysOnTop { get; set; }
        public bool PrintFps { get; set; }
        public bool AutoMinimize { get; set; }
        public bool DisablePcScreensaver { get; set; }
        public bool TempDesktopTaskbar { get; set; }
        public bool KeepActive { get; set; }
        public bool FlexDisplay { get; set; }
        public bool NoVdDestroyContent { get; set; }
        public bool NoVdSystemDecorations { get; set; }

        // Extras: Record & App Launch & Camera
        public bool RecordEnabled { get; set; }
        public string RecordFormat { get; set; } // "mp4", "mkv"
        public string StartAppPackage { get; set; }
        public bool CameraMode { get; set; }
        public string CameraId { get; set; } // "0", "1"
        public string CameraSize { get; set; } // "1280x720", "1920x1080", "native"
        public int CameraFps { get; set; }
        public int CaptureOrientation { get; set; } // 0, 90, 180, 270
        public bool KeymapperEnabled { get; set; }
        public string KeymapperProfile { get; set; }

        public LaunchOptions()
        {
            LinkMode = "usb";
            WifiIp = "";
            TargetSerial = "";
            VideoCodec = "h264";
            VideoEncoder = "";
            DisplayMode = "mirror";
            ResolutionMode = "1600";
            VirtualDpi = 160;
            BitrateMbps = 12;
            MaxFps = 60;
            RenderDriver = "";
            HwdecMode = "auto";
            RenderFit = "ambient";
            VideoBufferMs = 0;
            CpuPriority = "AboveNormal";

            AudioEnabled = true;
            AudioSource = "output";
            AudioDup = false;
            AudioBufferMs = 50;
            NoAudioPlayback = false;

            MouseMode = "sdk";
            KeyboardMode = "sdk";
            GamepadMode = "disabled";
            NoMouseHover = true;
            ImePolicy = "hide";

            TurnScreenOff = true;
            StayAwake = true;
            PowerOffOnClose = true;
            NoPowerOn = false;
            Fullscreen = false;
            Borderless = false;
            AlwaysOnTop = false;
            PrintFps = true;
            AutoMinimize = false;
            DisablePcScreensaver = true;
            TempDesktopTaskbar = true;
            KeepActive = false;
            FlexDisplay = false;
            NoVdDestroyContent = true;
            NoVdSystemDecorations = false;

            RecordEnabled = false;
            RecordFormat = "mp4";
            StartAppPackage = "";
            CameraMode = false;
            CameraId = "0";
            CameraSize = "1280x720";
            CameraFps = 30;
            CaptureOrientation = 0;
            KeymapperEnabled = false;
            KeymapperProfile = "Default_FPS.ini";
        }

        public LaunchOptions Clone()
        {
            return (LaunchOptions)MemberwiseClone();
        }

        public bool IsVirtualDisplayMode()
        {
            if (DisplayMode == "virtual") return true;
            if (DisplayMode == "mirror") return false;
            return (ResolutionMode == "v1920" || ResolutionMode == "v1280" || ResolutionMode == "v1366");
        }

        public string BuildArguments(string baseDir, int timeLimitSeconds, out string recordFilePath)
        {
            return BuildArguments(baseDir, timeLimitSeconds, null, null, out recordFilePath);
        }

        public string BuildArguments(string baseDir, int timeLimitSeconds, string deviceDisplayName, out string recordFilePath)
        {
            return BuildArguments(baseDir, timeLimitSeconds, deviceDisplayName, null, out recordFilePath);
        }

        public string BuildArguments(string baseDir, int timeLimitSeconds, string deviceDisplayName, HashSet<string> supportedFlags, out string recordFilePath)
        {
            recordFilePath = null;
            var args = new List<string>();
            bool hasMap = (supportedFlags != null && supportedFlags.Count > 0);

            // Device selection (explicit serial supports multi-device PCs)
            if (!string.IsNullOrEmpty(TargetSerial) && TargetSerial.Trim().Length > 0)
            {
                args.Add("-s \"" + TargetSerial.Trim() + "\"");
            }
            else if (LinkMode == "wifi")
            {
                if (!string.IsNullOrEmpty(WifiIp) && WifiIp.Trim().Length > 0)
                {
                    string target = WifiIp.Trim();
                    if (!target.Contains(":")) target = target + ":5555";
                    args.Add("--tcpip=" + target);
                }
                else
                {
                    args.Add("-e");
                }
            }
            else if (LinkMode == "tcpip_setup")
            {
                args.Add("--tcpip");
            }
            else
            {
                args.Add("-d");
            }

            // Video source: camera vs display
            if (CameraMode)
            {
                args.Add("--video-source=camera");
                args.Add("--camera-id=" + (string.IsNullOrEmpty(CameraId) ? "0" : CameraId));
                if (!string.IsNullOrEmpty(CameraSize) && CameraSize != "native")
                {
                    args.Add("--camera-size=" + CameraSize);
                }
                if (CameraFps > 0)
                {
                    args.Add("--camera-fps=" + CameraFps);
                }
            }
            else
            {
                if (IsVirtualDisplayMode())
                {
                    string dims = (ResolutionMode == "v1920" || ResolutionMode == "1920" || ResolutionMode == "2400") ? "1920x1080" : ((ResolutionMode == "v1366") ? "1366x768" : "1280x720");
                    int dpi = VirtualDpi < 120 ? 180 : VirtualDpi;
                    args.Add("--new-display=" + dims + "/" + dpi);
                    if (!string.IsNullOrEmpty(ImePolicy) && (!hasMap || supportedFlags.Contains("--display-ime-policy")))
                    {
                        args.Add("--display-ime-policy=" + ImePolicy);
                    }
                    if (FlexDisplay && (!hasMap || supportedFlags.Contains("--flex-display"))) args.Add("--flex-display");
                    if (NoVdDestroyContent && (!hasMap || supportedFlags.Contains("--no-vd-destroy-content"))) args.Add("--no-vd-destroy-content");
                    if (NoVdSystemDecorations && (!hasMap || supportedFlags.Contains("--no-vd-system-decorations"))) args.Add("--no-vd-system-decorations");
                }
                else if (ResolutionMode == "2400" || ResolutionMode == "1920" || ResolutionMode == "1600" || ResolutionMode == "1280" || ResolutionMode == "1080")
                {
                    args.Add("--max-size=" + ResolutionMode);
                }
                else if (ResolutionMode == "v1920")
                {
                    args.Add("--max-size=1920");
                }
                else if (ResolutionMode == "v1366" || ResolutionMode == "v1280")
                {
                    args.Add("--max-size=1280");
                }
            }

            // Codec & universal encoder (empty = Android selects best hardware encoder automatically)
            if (VideoCodec == "h265")
            {
                args.Add("--video-codec=h265");
            }
            else
            {
                args.Add("--video-codec=h264");
            }
            if (!string.IsNullOrEmpty(VideoEncoder) && VideoEncoder.Trim().Length > 0)
            {
                args.Add("--video-encoder=" + VideoEncoder.Trim());
            }

            args.Add("--video-bit-rate=" + BitrateMbps + "M");

            if (!CameraMode && MaxFps > 0)
            {
                args.Add("--max-fps=" + MaxFps);
            }

            if (CaptureOrientation != 0)
            {
                args.Add("--capture-orientation=" + CaptureOrientation);
            }

            if (VideoBufferMs > 0)
            {
                args.Add("--video-buffer=" + VideoBufferMs);
            }

            if (!string.IsNullOrEmpty(HwdecMode) && (!hasMap || supportedFlags.Contains("--hwdec")))
            {
                args.Add("--hwdec=" + HwdecMode);
            }

            if (!string.IsNullOrEmpty(RenderDriver))
            {
                args.Add("--render-driver=" + RenderDriver);
            }

            if (!string.IsNullOrEmpty(RenderFit) && RenderFit != "letterbox" && !FlexDisplay)
            {
                if (!hasMap || supportedFlags.Contains("--render-fit"))
                {
                    if (RenderFit == "ambient" && hasMap && !supportedFlags.Contains("ambient-render-fit"))
                    {
                        // Stock scrcpy does not support --render-fit=ambient; fall back silently to letterbox
                    }
                    else
                    {
                        args.Add("--render-fit=" + RenderFit);
                    }
                }
            }

            // Audio (camera mode disables control/audio by default unless user wants mic, keep clean)
            if (!AudioEnabled || CameraMode)
            {
                args.Add("--no-audio");
            }
            else
            {
                if (AudioDup && (!hasMap || supportedFlags.Contains("--audio-dup")))
                {
                    args.Add("--audio-dup");
                }
                else if (!string.IsNullOrEmpty(AudioSource) && AudioSource != "output")
                {
                    args.Add("--audio-source=" + AudioSource);
                }
                args.Add("--audio-buffer=" + AudioBufferMs);
                if (NoAudioPlayback && (!hasMap || supportedFlags.Contains("--no-audio-playback")))
                {
                    args.Add("--no-audio-playback");
                }
            }

            // Controls (only valid when video-source=display)
            if (!CameraMode)
            {
                if (!string.IsNullOrEmpty(MouseMode) && MouseMode != "sdk")
                {
                    args.Add("--mouse=" + MouseMode);
                }
                if (!string.IsNullOrEmpty(KeyboardMode) && KeyboardMode != "sdk")
                {
                    args.Add("--keyboard=" + KeyboardMode);
                }
                if (!string.IsNullOrEmpty(GamepadMode) && GamepadMode != "disabled")
                {
                    args.Add("--gamepad=" + GamepadMode);
                }
                if (NoMouseHover && MouseMode == "sdk" && (!hasMap || supportedFlags.Contains("--no-mouse-hover")))
                {
                    args.Add("--no-mouse-hover");
                }

                // Power & Screen
                if (TurnScreenOff) args.Add("--turn-screen-off");
                if (StayAwake) args.Add("--stay-awake");
                if (PowerOffOnClose) args.Add("--power-off-on-close");
                if (NoPowerOn) args.Add("--no-power-on");
                if (KeepActive && (!hasMap || supportedFlags.Contains("--keep-active"))) args.Add("--keep-active");

                if (!string.IsNullOrEmpty(StartAppPackage) && StartAppPackage.Trim().Length > 0 && (!hasMap || supportedFlags.Contains("--start-app")))
                {
                    args.Add("--start-app=" + StartAppPackage.Trim());
                }

                if (KeymapperEnabled && (!hasMap || supportedFlags.Contains("--keymapper")))
                {
                    string kmDir = Path.Combine(baseDir, "Keymapper");
                    string prof = string.IsNullOrEmpty(KeymapperProfile) ? "Default_FPS.ini" : KeymapperProfile.Trim();
                    string kmPath = Path.IsPathRooted(prof) ? prof : Path.Combine(kmDir, prof);
                    args.Add("--keymapper=\"" + kmPath + "\"");
                }
            }

            // Window
            if (Fullscreen) args.Add("--fullscreen");
            if (Borderless) args.Add("--window-borderless");
            if (AlwaysOnTop) args.Add("--always-on-top");
            if (PrintFps) args.Add("--print-fps");
            if (DisablePcScreensaver) args.Add("--disable-screensaver");

            // Recording
            if (RecordEnabled)
            {
                string recDir = Path.Combine(baseDir, "Grabaciones");
                if (!Directory.Exists(recDir)) Directory.CreateDirectory(recDir);
                string ext = (RecordFormat == "mkv") ? "mkv" : "mp4";
                string fileName = "CyberScrcpy_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "." + ext;
                recordFilePath = Path.Combine(recDir, fileName);
                args.Add("--record=\"" + recordFilePath + "\"");
            }

            if (timeLimitSeconds > 0)
            {
                args.Add("--time-limit=" + timeLimitSeconds);
            }

            string titleName = !string.IsNullOrEmpty(deviceDisplayName) ? deviceDisplayName.Trim() : "Android Control Deck";
            args.Add("--window-title=\"CyberScrcpy // " + titleName.Replace("\"", "'") + "\"");

            return string.Join(" ", args.ToArray());
        }
    }

    public class ScrcpyProfile
    {
        public string Name { get; set; }
        public string Category { get; set; }
        public string Summary { get; set; }
        public bool IsBuiltIn { get; set; }
        public LaunchOptions Options { get; set; }

        public static List<ScrcpyProfile> GetBuiltInProfiles()
        {
            var list = new List<ScrcpyProfile>();

            // 1. Juegos (Max Fluidez)
            list.Add(new ScrcpyProfile
            {
                Name = "1. Juegos (Max Fluidez)",
                Category = "GAMING",
                Summary = "Espejo GPU • 60fps • Pantalla Off • Stretch 100%",
                IsBuiltIn = true,
                Options = new LaunchOptions
                {
                    LinkMode = "usb",
                    DisplayMode = "mirror",
                    VideoCodec = "h264",
                    ResolutionMode = "1600",
                    BitrateMbps = 12,
                    MaxFps = 60,
                    RenderDriver = "",
                    HwdecMode = "auto",
                    RenderFit = "stretched",
                    CpuPriority = "AboveNormal",
                    TurnScreenOff = true,
                    StayAwake = true,
                    PowerOffOnClose = true,
                    NoMouseHover = true
                }
            });

            // 2. Juegos Tactiles (Keymapper)
            list.Add(new ScrcpyProfile
            {
                Name = "2. Juegos Tactiles (Keymapper)",
                Category = "GAMING",
                Summary = "WASD + Raton FPS (F12) • 60fps • Stretch 100%",
                IsBuiltIn = true,
                Options = new LaunchOptions
                {
                    LinkMode = "usb",
                    DisplayMode = "mirror",
                    VideoCodec = "h264",
                    ResolutionMode = "1600",
                    BitrateMbps = 12,
                    MaxFps = 60,
                    RenderDriver = "",
                    HwdecMode = "auto",
                    RenderFit = "stretched",
                    CpuPriority = "AboveNormal",
                    KeymapperEnabled = true,
                    KeymapperProfile = "Default_FPS.ini",
                    TurnScreenOff = true,
                    StayAwake = true,
                    PowerOffOnClose = true,
                    NoMouseHover = true
                }
            });

            // 3. Juegos PC / Mando (UHID Nativo)
            list.Add(new ScrcpyProfile
            {
                Name = "3. Juegos PC / Mando (UHID)",
                Category = "GAMING",
                Summary = "Raton/Teclado/Mando UHID • Alt Izq libera cursor",
                IsBuiltIn = true,
                Options = new LaunchOptions
                {
                    LinkMode = "usb",
                    DisplayMode = "mirror",
                    VideoCodec = "h264",
                    ResolutionMode = "1600",
                    BitrateMbps = 12,
                    MaxFps = 60,
                    RenderDriver = "",
                    HwdecMode = "auto",
                    RenderFit = "stretched",
                    CpuPriority = "AboveNormal",
                    MouseMode = "uhid",
                    KeyboardMode = "uhid",
                    GamepadMode = "uhid",
                    NoMouseHover = false,
                    TurnScreenOff = true,
                    StayAwake = true,
                    PowerOffOnClose = true
                }
            });

            // 4. Uso Diario (Equilibrado + Franjas Difuminadas)
            list.Add(new ScrcpyProfile
            {
                Name = "4. Uso Diario (Equilibrado)",
                Category = "DIARIO",
                Summary = "60fps • Bordes Difuminados Ambilight • Pantalla ON",
                IsBuiltIn = true,
                Options = new LaunchOptions
                {
                    LinkMode = "usb",
                    DisplayMode = "mirror",
                    VideoCodec = "h264",
                    ResolutionMode = "1280",
                    BitrateMbps = 10,
                    MaxFps = 60,
                    RenderDriver = "",
                    HwdecMode = "auto",
                    RenderFit = "ambient",
                    CpuPriority = "AboveNormal",
                    TurnScreenOff = false,
                    StayAwake = false,
                    PowerOffOnClose = false,
                    NoMouseHover = false
                }
            });

            // 5. Escritorio PC 16:9
            list.Add(new ScrcpyProfile
            {
                Name = "5. Escritorio PC (16:9)",
                Category = "ESCRITORIO",
                Summary = "1920x1080/180 • Barra Temporal • Teclado UHID",
                IsBuiltIn = true,
                Options = new LaunchOptions
                {
                    LinkMode = "usb",
                    DisplayMode = "virtual",
                    VideoCodec = "h264",
                    ResolutionMode = "v1920",
                    VirtualDpi = 180,
                    BitrateMbps = 10,
                    MaxFps = 60,
                    RenderDriver = "",
                    HwdecMode = "auto",
                    RenderFit = "letterbox",
                    CpuPriority = "AboveNormal",
                    KeyboardMode = "uhid",
                    TurnScreenOff = false,
                    StayAwake = false,
                    PowerOffOnClose = false,
                    NoPowerOn = true,
                    NoMouseHover = false,
                    TempDesktopTaskbar = true,
                    NoVdDestroyContent = true,
                    ImePolicy = "hide"
                }
            });

            // 6. Webcam PC (Camara)
            list.Add(new ScrcpyProfile
            {
                Name = "6. Webcam PC (Camara)",
                Category = "CAMARA",
                Summary = "Cam Trasera 720p • 30fps • Ventana Sin Bordes",
                IsBuiltIn = true,
                Options = new LaunchOptions
                {
                    LinkMode = "usb",
                    CameraMode = true,
                    CameraId = "0",
                    CameraSize = "1280x720",
                    CameraFps = 30,
                    VideoCodec = "h264",
                    BitrateMbps = 8,
                    RenderDriver = "",
                    HwdecMode = "auto",
                    RenderFit = "letterbox",
                    AudioEnabled = false,
                    Borderless = true,
                    AlwaysOnTop = true
                }
            });

            // 7. Wi-Fi (Inalambrico)
            list.Add(new ScrcpyProfile
            {
                Name = "7. Wi-Fi (Inalambrico)",
                Category = "WI-FI",
                Summary = "Sin Cable • 1280p • 60fps • 8Mbps • Franjas Difuminadas",
                IsBuiltIn = true,
                Options = new LaunchOptions
                {
                    LinkMode = "wifi",
                    DisplayMode = "mirror",
                    VideoCodec = "h264",
                    ResolutionMode = "1280",
                    BitrateMbps = 8,
                    MaxFps = 60,
                    RenderDriver = "",
                    HwdecMode = "auto",
                    RenderFit = "ambient",
                    VideoBufferMs = 0,
                    CpuPriority = "AboveNormal",
                    AudioEnabled = true,
                    AudioSource = "output",
                    AudioBufferMs = 50,
                    MouseMode = "sdk",
                    KeyboardMode = "sdk",
                    GamepadMode = "disabled",
                    TurnScreenOff = false,
                    StayAwake = true,
                    PowerOffOnClose = false,
                    NoMouseHover = false,
                    PrintFps = true,
                    DisablePcScreensaver = true
                }
            });

            return list;
        }
    }

    public class DesktopSnapshot
    {
        public bool HasPendingRestore { get; set; }
        public string OrigForceDesktop { get; set; }
        public string OrigFreeform { get; set; }
        public string OrigNonResizable { get; set; }
    }

    public class AppConfig
    {
        public string ThemeName { get; set; }
        public string LastProfileName { get; set; }
        public bool LockLinkMode { get; set; }
        public LaunchOptions LastOptions { get; set; }
        public List<ScrcpyProfile> CustomProfiles { get; set; }
        public Dictionary<string, LaunchOptions> BuiltInOverrides { get; set; }
        public DesktopSnapshot PendingDesktopRestore { get; set; }
        public bool CompanionEnabled { get; set; }
        public int CompanionPort { get; set; }
        public string CompanionPin { get; set; }
        public string Language { get; set; } // "es" or "en"
        public bool MinimizeToTray { get; set; }
        public string GitHubRepo { get; set; } // e.g. "owner/CyberScrcpy"

        public AppConfig()
        {
            ThemeName = "Night City Neon";
            LastProfileName = "1. Juegos (Max Fluidez)";
            LockLinkMode = false;
            LastOptions = new LaunchOptions();
            CustomProfiles = new List<ScrcpyProfile>();
            BuiltInOverrides = new Dictionary<string, LaunchOptions>();
            PendingDesktopRestore = new DesktopSnapshot();
            CompanionEnabled = true;
            CompanionPort = 8765;
            CompanionPin = "";
            Language = "es";
            MinimizeToTray = true;
            GitHubRepo = "MXND0/CyberScrcpy-Suite";
        }
    }

    public class AdbDeviceInfo
    {
        public string Serial { get; set; }
        public string State { get; set; }
        public string Transport { get; set; } // "usb" or "tcpip"
        public string Model { get; set; }
    }

    public class DeviceTelemetry
    {
        public bool Connected { get; set; }
        public string MarketName { get; set; }
        public string AndroidVersion { get; set; }
        public string Resolution { get; set; }
        public string SocName { get; set; }
        public int RefreshHz { get; set; }
        public int BatteryLevel { get; set; }
        public double BatteryTempC { get; set; }
        public bool IsCharging { get; set; }
        public bool FreeformEnabled { get; set; }
    }

    public class AndroidAppItem
    {
        public string DisplayName { get; set; }
        public string PackageName { get; set; }

        public override string ToString()
        {
            if (string.IsNullOrEmpty(PackageName)) return DisplayName;
            return DisplayName + "  [" + PackageName + "]";
        }
    }
}
