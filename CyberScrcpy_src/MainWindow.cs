using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CyberScrcpy
{
    public class MainWindow : Window
    {
        private const uint ES_CONTINUOUS = 0x80000000;
        private const uint ES_SYSTEM_REQUIRED = 0x00000001;
        private const uint ES_DISPLAY_REQUIRED = 0x00000002;

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern uint SetThreadExecutionState(uint esFlags);

        private readonly string _baseDir;
        private readonly string _configPath;
        private readonly AdbService _adb;
        private readonly JavaScriptSerializer _json;
        private AppConfig _config;
        private List<CyberTheme> _themes;
        private List<ScrcpyProfile> _allProfiles;
        private List<AndroidAppItem> _loadedApps;
        private bool _isLoadingUi;
        private bool _isBusyAdb;
        private bool _isPollingAdb;
        private Process _activeScrcpy;
        private string _activeUsbSerial;
        private string _activeWifiSerial;
        private DispatcherTimer _pollTimer;
        private Popup _activeHelpPopup;

        // Top HUD
        private ComboBox _cbTheme;
        private ComboBox _cbLang;
        private TextBlock _txtStatusBadge;
        private Border _bdStatusBadge;
        private TextBlock _txtTelemetry;
        private ComboBox _cbTargetDevice;
        private ComboBox _cbLinkMode;
        private TextBox _txtWifiIp;
        private CheckBox _chkLockLink;
        private Button _btnHudRefresh;
        private Button _btnHudClean;
        private Button _btnHudRestart;

        // Tray & Multi-device state
        private const string APP_VERSION = "1.1.0";
        private TabControl _mainTabs;
        private System.Windows.Forms.NotifyIcon _trayIcon;
        private string _activeDeviceName = "Android";
        private DeviceTelemetry _lastTelemetry;
        private List<AdbDeviceInfo> _lastDevices = new List<AdbDeviceInfo>();

        // Left Profiles
        private ListBox _lbProfiles;
        private TextBox _txtNewProfileName;
        private Button _btnDeleteProfile;
        private Button _btnResetProfile;
        private ScrcpyProfile _selectedProfileObj;

        // Video Tab
        private ComboBox _cbCodec;
        private ComboBox _cbEncoder;
        private ComboBox _cbDisplayMode;
        private ComboBox _cbResolution;
        private TextBlock _txtModeHint;
        private Slider _slDpi;
        private TextBlock _txtDpiVal;
        private Slider _slBitrate;
        private TextBlock _txtBitrateVal;
        private ComboBox _cbFps;
        private ComboBox _cbHwdec;
        private ComboBox _cbRender;
        private ComboBox _cbRenderFit;
        private ComboBox _cbVideoBuffer;
        private ComboBox _cbCpuPriority;
        private ComboBox _cbOrientation;

        // Audio & Controls Tab
        private CheckBox _chkAudio;
        private ComboBox _cbAudioSource;
        private CheckBox _chkAudioDup;
        private ComboBox _cbAudioBuffer;
        private CheckBox _chkNoAudioPlayback;
        private ComboBox _cbMouseMode;
        private CheckBox _chkNoMouseHover;
        private ComboBox _cbKeyboardMode;
        private ComboBox _cbGamepadMode;
        private ComboBox _cbImePolicy;

        // Window, Recording & Apps Tab
        private CheckBox _chkTurnScreenOff;
        private CheckBox _chkStayAwake;
        private CheckBox _chkPowerOffClose;
        private CheckBox _chkNoPowerOn;
        private CheckBox _chkFullscreen;
        private CheckBox _chkBorderless;
        private CheckBox _chkAlwaysOnTop;
        private CheckBox _chkAutoMinimize;
        private CheckBox _chkDisablePcScreensaver;
        private CheckBox _chkTempDesktopTaskbar;
        private CheckBox _chkKeepActive;
        private CheckBox _chkFlexDisplay;
        private CheckBox _chkNoVdDestroyContent;
        private CheckBox _chkNoVdSystemDecorations;
        private CheckBox _chkPrintFps;
        private CheckBox _chkRecord;
        private ComboBox _cbRecordFormat;
        private TextBox _txtAppFilter;
        private ComboBox _cbStartApp;
        private Button _btnLoadApps;

        // Camera Tab
        private CheckBox _chkCameraMode;
        private ComboBox _cbCameraId;
        private ComboBox _cbCameraSize;
        private ComboBox _cbCameraFps;

        // Keymapper Tab
        private CheckBox _chkKeymapperEnabled;
        private CheckBox _chkKmTabToggle;
        private ComboBox _cbKmProfile;
        private TextBox _txtKmNewName;
        private ComboBox _cbKmTarget;
        private TextBox _txtKmAddKey;
        private Slider _slKmSens;
        private TextBlock _txtKmSensVal;
        private Slider _slKmRadius;
        private TextBlock _txtKmRadiusVal;
        private Canvas _kmCanvas;
        private Image _kmBgImage;
        private float _kmAimX = 0.72f, _kmAimY = 0.50f, _kmSens = 0.0018f;
        private float _kmJoyX = 0.16f, _kmJoyY = 0.72f, _kmRadius = 0.11f;
        private float _kmFireX = 0.86f, _kmFireY = 0.72f, _kmScopeX = 0.90f, _kmScopeY = 0.45f;
        private bool _kmHasX1, _kmHasX2, _kmHasWheelUp, _kmHasWheelDown;
        private float _kmX1X = 0.80f, _kmX1Y = 0.60f;
        private float _kmX2X = 0.80f, _kmX2Y = 0.50f;
        private float _kmWheelUpX = 0.70f, _kmWheelUpY = 0.25f;
        private float _kmWheelDownX = 0.70f, _kmWheelDownY = 0.35f;
        private Dictionary<string, Point> _kmKeys = new Dictionary<string, Point>(StringComparer.OrdinalIgnoreCase);

        // Tools & Terminal Tab
        private CompanionServer _companion;
        private CheckBox _chkCompanionEnabled;
        private TextBlock _txtCompanionInfo;
        private TextBox _txtPairIpPort;
        private TextBox _txtPairCode;
        private TextBox _txtCmdPreview;
        private TextBox _txtTerminalLog;

        // Bottom Action Bar
        private TextBlock _txtLiveFps;
        private TextBlock _txtBottomSummary;
        private Button _btnLaunch;
        private Button _btnTest5s;
        private Button _btnStop;

        public MainWindow()
        {
            _baseDir = Path.GetDirectoryName(typeof(MainWindow).Assembly.Location);
            if (string.IsNullOrEmpty(_baseDir)) _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _configPath = Path.Combine(_baseDir, "CyberScrcpy.config.json");
            _adb = new AdbService(_baseDir);
            _json = new JavaScriptSerializer();
            _themes = CyberTheme.GetPresets();
            _loadedApps = new List<AndroidAppItem>();

            LoadConfig();
            BuildWindowChromeAndLayout();
            ApplySelectedTheme(_config.ThemeName);
            string prevProfName = _config.LastProfileName;
            RefreshProfilesList(prevProfName);
            bool foundSavedProf = false;
            if (_allProfiles != null && !string.IsNullOrEmpty(prevProfName))
            {
                for (int i = 0; i < _allProfiles.Count; i++)
                {
                    if (_allProfiles[i].Name == prevProfName) { foundSavedProf = true; break; }
                }
            }
            if (!foundSavedProf && _selectedProfileObj != null)
            {
                _config.LastProfileName = _selectedProfileObj.Name;
                var migrated = _selectedProfileObj.Options.Clone();
                if (_config.LockLinkMode && _config.LastOptions != null)
                {
                    migrated.LinkMode = _config.LastOptions.LinkMode;
                    migrated.WifiIp = _config.LastOptions.WifiIp;
                }
                LoadOptionsToUi(migrated);
            }
            else
            {
                LoadOptionsToUi(_config.LastOptions);
            }
            UpdateCommandPreview();

            Loaded += delegate
            {
                int orphans = _adb.KillOrphanScrcpy();
                if (orphans > 0) AppendLog("[INICIO] Procesos scrcpy huérfanos cerrados: " + orphans);
                string extConflict = _adb.GetExternalAdbConflictNotice();
                if (!string.IsNullOrEmpty(extConflict))
                {
                    AppendLog("[ADVERTENCIA ADB] Se detectaron otros programas/ADB compitiendo en esta PC: " + extConflict);
                    AppendLog("[ADVERTENCIA ADB] Si usan distinta version de adb.exe (ej. 37.0.1 vs 37.0.4), pueden cortar el USB y dejar el telefono 'offline'.");
                }
                RefreshDeviceStatusAsync();
                _pollTimer = new DispatcherTimer();
                _pollTimer.Interval = TimeSpan.FromSeconds(5);
                _pollTimer.Tick += delegate { RefreshDeviceStatusAsync(); };
                _pollTimer.Start();

                InitAndStartCompanionServer();
                InitSystemTray();
            };

            Closing += delegate
            {
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                    _trayIcon = null;
                }
                if (_companion != null) _companion.Stop();
                StopActiveScrcpy();
                SetPcDisplayKeepAwake(false);
                RestorePendingDesktopSync();
                SaveConfig();
                if (_pollTimer != null) _pollTimer.Stop();
            };
        }

        private void LoadConfig()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    string raw = File.ReadAllText(_configPath, Encoding.UTF8);
                    var loaded = _json.Deserialize<AppConfig>(raw);
                    if (loaded != null)
                    {
                        _config = loaded;
                        if (_config.LastOptions == null) _config.LastOptions = new LaunchOptions();
                        if (_config.CustomProfiles == null) _config.CustomProfiles = new List<ScrcpyProfile>();
                        if (_config.BuiltInOverrides == null) _config.BuiltInOverrides = new Dictionary<string, LaunchOptions>();
                        if (_config.PendingDesktopRestore == null) _config.PendingDesktopRestore = new DesktopSnapshot();
                        bool needsPinSave = false;
                        if (string.IsNullOrEmpty(_config.Language)) { _config.Language = "es"; needsPinSave = true; }
                        I18n.CurrentLang = _config.Language;
                        if (_config.CompanionPort <= 1024 || _config.CompanionPort >= 65535) { _config.CompanionPort = 8765; needsPinSave = true; }
                        if (string.IsNullOrEmpty(_config.CompanionPin)) { _config.CompanionPin = GeneratePin6(); needsPinSave = true; }
                        if (needsPinSave)
                        {
                            try { File.WriteAllText(_configPath, _json.Serialize(_config), Encoding.UTF8); } catch { }
                        }
                        return;
                    }
                }
            }
            catch { }
            _config = new AppConfig();
            _config.CompanionPin = GeneratePin6();
            try { File.WriteAllText(_configPath, _json.Serialize(_config), Encoding.UTF8); } catch { }
        }

        private static string GeneratePin6()
        {
            return new Random().Next(100000, 999999).ToString();
        }

        private void InitAndStartCompanionServer()
        {
            if (_companion == null)
            {
                _companion = new CompanionServer(
                    delegate { return _config != null ? _config.CompanionPin : ""; },
                    BuildCompanionStatusAsync,
                    HandleCompanionActionAsync,
                    delegate(string line) { Dispatcher.BeginInvoke(new Action(delegate { AppendLog(line); })); }
                );
            }
            if (_config != null && _config.CompanionEnabled)
            {
                _companion.Start(_config.CompanionPort);
            }
            UpdateCompanionInfoText();
        }

        private void UpdateCompanionInfoText()
        {
            if (_txtCompanionInfo == null || _config == null) return;
            string ip = CompanionServer.GetLocalLanIp();
            string state = (_companion != null && _companion.IsRunning) ? "ACTIVO" : "DETENIDO";
            _txtCompanionInfo.Text = string.Format("Estado: {0}  •  IP PC: {1}:{2}  •  PIN: {3}",
                state, ip, _config.CompanionPort, _config.CompanionPin);
        }

        private async Task<CompanionStatusSnapshot> BuildCompanionStatusAsync()
        {
            var snap = new CompanionStatusSnapshot();
            snap.host = Environment.MachineName;
            snap.lanIp = CompanionServer.GetLocalLanIp();
            snap.port = _config.CompanionPort;

            var devs = await _adb.GetDevicesAsync();
            for (int i = 0; i < devs.Count; i++)
            {
                if (devs[i].State == "device")
                {
                    if (devs[i].Transport == "usb") { snap.usbOnline = true; snap.usbSerial = devs[i].Serial; }
                    else { snap.wifiOnline = true; snap.wifiSerial = devs[i].Serial; }
                }
                else if (devs[i].State == "offline") snap.offline = true;
            }
            snap.mdnsEndpoints = await _adb.GetMdnsConnectEndpointsAsync();
            snap.conflictWarning = _adb.GetExternalAdbConflictNotice();

            await Dispatcher.InvokeAsync(delegate
            {
                snap.streaming = (_activeScrcpy != null && !_activeScrcpy.HasExited);
                snap.activeProfile = _selectedProfileObj != null ? _selectedProfileObj.Name : "";
                snap.activeLinkMode = _cbLinkMode.SelectedIndex == 1 ? "wifi" : (_cbLinkMode.SelectedIndex == 2 ? "tcpip_setup" : "usb");
                snap.activeDevice = _activeDeviceName;
                snap.language = I18n.CurrentLang;
                snap.profiles = new List<string>();
                if (_allProfiles != null)
                {
                    for (int i = 0; i < _allProfiles.Count; i++) snap.profiles.Add(_allProfiles[i].Name);
                }
            });
            return snap;
        }

        private async Task<string> HandleCompanionActionAsync(CompanionActionRequest req)
        {
            string act = (req.action ?? "").Trim().ToLowerInvariant();
            if (act == "stop")
            {
                await Dispatcher.InvokeAsync(delegate { StopActiveScrcpy(); });
                return "Transmision detenida.";
            }
            if (act == "clean_adb")
            {
                await Dispatcher.InvokeAsync(async delegate { await CleanAdbFromUiAsync(); });
                return "Limpieza ADB ejecutada.";
            }
            if (act == "restart_adb")
            {
                await Dispatcher.InvokeAsync(async delegate { await RestartAdbFromUiAsync(); });
                return "Servidor ADB reiniciado.";
            }
            if (act == "only_usb")
            {
                await _adb.DisconnectAllAsync();
                await Dispatcher.InvokeAsync(delegate { _cbLinkMode.SelectedIndex = 0; UpdateCommandPreview(); RefreshDeviceStatusAsync(); });
                return "Cambiado a Solo USB (-d).";
            }
            if (act == "pair")
            {
                string pr = await _adb.PairWifiAsync(req.ipPort, req.code);
                await Dispatcher.InvokeAsync(delegate { AppendLog("[CYBERLINK PAIR] " + pr); RefreshDeviceStatusAsync(); });
                return pr;
            }
            if (act == "prepare_wifi")
            {
                string ep = await _adb.TryConnectMdnsAsync();
                if (!string.IsNullOrEmpty(ep))
                {
                    await Dispatcher.InvokeAsync(delegate { _cbLinkMode.SelectedIndex = 1; _txtWifiIp.Text = ep; UpdateCommandPreview(); RefreshDeviceStatusAsync(); });
                    return "Conectado por mDNS Wi-Fi: " + ep;
                }
                if (!string.IsNullOrEmpty(_activeUsbSerial))
                {
                    string tcpRes = await _adb.EnableTcpipFromUsbAsync(_activeUsbSerial);
                    Match mIp = Regex.Match(tcpRes, @"IP=(\d{1,3}(?:\.\d{1,3}){3}):5555");
                    if (mIp.Success)
                    {
                        await Dispatcher.InvokeAsync(delegate { _cbLinkMode.SelectedIndex = 1; _txtWifiIp.Text = mIp.Groups[1].Value; UpdateCommandPreview(); RefreshDeviceStatusAsync(); });
                    }
                    return tcpRes;
                }
                if (!string.IsNullOrEmpty(req.phoneIp))
                {
                    string cRes = await _adb.ConnectWifiAsync(req.phoneIp);
                    await Dispatcher.InvokeAsync(delegate { _cbLinkMode.SelectedIndex = 1; _txtWifiIp.Text = req.phoneIp; UpdateCommandPreview(); RefreshDeviceStatusAsync(); });
                    return cRes;
                }
                return "ERROR: Activa Depuracion Inalambrica en el telefono o conecta USB primero.";
            }
            if (act == "launch" || act == "set_link")
            {
                await Dispatcher.InvokeAsync(delegate
                {
                    if (!string.IsNullOrEmpty(req.profile) && _allProfiles != null)
                    {
                        for (int i = 0; i < _allProfiles.Count; i++)
                        {
                            if (_allProfiles[i].Name.Equals(req.profile, StringComparison.OrdinalIgnoreCase))
                            {
                                _lbProfiles.SelectedIndex = i;
                                break;
                            }
                        }
                    }
                    if (!string.IsNullOrEmpty(req.link))
                    {
                        if (req.link.Equals("wifi", StringComparison.OrdinalIgnoreCase))
                        {
                            _cbLinkMode.SelectedIndex = 1;
                            if (!string.IsNullOrEmpty(req.phoneIp))
                            {
                                string curIp = _txtWifiIp.Text.Trim();
                                if (string.IsNullOrEmpty(curIp) || curIp.IndexOf(':') < 0 || curIp.EndsWith(":5555"))
                                {
                                    _txtWifiIp.Text = req.phoneIp.Trim();
                                }
                            }
                        }
                        else
                        {
                            _cbLinkMode.SelectedIndex = 0;
                        }
                    }
                    UpdateCommandPreview();
                    if (act == "launch") LaunchScrcpyAsync(0);
                });
                return act == "launch" ? "Iniciando transmision en PC..." : "Modo de enlace actualizado.";
            }
            return "ERROR: Accion desconocida.";
        }

        private void SaveConfig()
        {
            try
            {
                _config.LastOptions = ReadOptionsFromUi();
                string raw = _json.Serialize(_config);
                File.WriteAllText(_configPath, raw, Encoding.UTF8);
            }
            catch { }
        }

        private void BuildWindowChromeAndLayout()
        {
            Title = "CyberScrcpy // Android Control Deck";
            double waW = SystemParameters.WorkArea.Width;
            double waH = SystemParameters.WorkArea.Height;
            Width = Math.Max(760, Math.Min(1060, waW - 24));
            Height = Math.Max(500, Math.Min(660, waH - 24));
            MinWidth = Math.Min(760, waW - 16);
            MinHeight = Math.Min(500, waH - 16);
            MaxWidth = waW;
            MaxHeight = waH;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            AllowsTransparency = false;
            AllowDrop = true;
            SetResourceReference(BackgroundProperty, "BgMainBrush");

            string iconPath = Path.Combine(_baseDir, "icon.png");
            if (File.Exists(iconPath))
            {
                try { Icon = new BitmapImage(new Uri(iconPath, UriKind.Absolute)); } catch { }
            }

            Drop += OnWindowFileDrop;

            var outerBorder = new Border
            {
                BorderThickness = new Thickness(1.5)
            };
            outerBorder.SetResourceReference(Border.BorderBrushProperty, "BorderGradBrush");
            outerBorder.SetResourceReference(Border.BackgroundProperty, "BgMainGradBrush");

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) }); // Titlebar
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // HUD (2 responsive rows)
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Body
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) }); // Footer

            // 1. Custom Cyberpunk Titlebar
            var titleBar = BuildTitleBar();
            Grid.SetRow(titleBar, 0);
            rootGrid.Children.Add(titleBar);

            // 2. Device Telemetry & ADB Connection Bar
            var hudBar = BuildHudBar();
            Grid.SetRow(hudBar, 1);
            rootGrid.Children.Add(hudBar);

            // 3. Body (Left Profiles + Right Tabs)
            var bodyGrid = new Grid { Margin = new Thickness(10, 8, 10, 8) };
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(270) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            bodyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var leftPanel = BuildLeftProfilesPanel();
            Grid.SetColumn(leftPanel, 0);
            bodyGrid.Children.Add(leftPanel);

            var rightTabs = BuildRightTabs();
            Grid.SetColumn(rightTabs, 2);
            bodyGrid.Children.Add(rightTabs);

            Grid.SetRow(bodyGrid, 2);
            rootGrid.Children.Add(bodyGrid);

            // 4. Footer Launch Bar
            var footerBar = BuildFooterBar();
            Grid.SetRow(footerBar, 3);
            rootGrid.Children.Add(footerBar);

            outerBorder.Child = rootGrid;
            Content = outerBorder;
        }

        private UIElement BuildTitleBar()
        {
            var bd = new Border
            {
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 0, 8, 0)
            };
            bd.SetResourceReference(Border.BackgroundProperty, "BgHeaderGradBrush");
            bd.SetResourceReference(Border.BorderBrushProperty, "BorderGradBrush");
            bd.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2) ToggleMaximize();
                else DragMove();
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var logoTag = new Border
            {
                Padding = new Thickness(8, 3, 8, 3),
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(0, 0, 10, 0)
            };
            logoTag.SetResourceReference(Border.BackgroundProperty, "PrimaryGradBrush");
            var logoTxt = new TextBlock
            {
                Text = "CYBER // SCRCPY",
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#080A0F"))
            };
            logoTag.Child = logoTxt;
            left.Children.Add(logoTag);

            var subTitle = new TextBlock
            {
                Text = "CONTROL DECK v" + APP_VERSION + "  •  Universal",
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            subTitle.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            left.Children.Add(subTitle);

            Grid.SetColumn(left, 0);
            grid.Children.Add(left);

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _cbLang = new ComboBox { Width = 54, Height = 28, FontSize = 11, Margin = new Thickness(0, 0, 8, 0), ToolTip = I18n.T("Cambiar idioma (ES / EN)", "Switch language (ES / EN)") };
            _cbLang.Items.Add("ES");
            _cbLang.Items.Add("EN");
            _cbLang.SelectedIndex = I18n.IsEnglish ? 1 : 0;
            _cbLang.SelectionChanged += delegate
            {
                if (_isLoadingUi || _cbLang.SelectedIndex < 0) return;
                string newLang = _cbLang.SelectedIndex == 1 ? "en" : "es";
                if (_config != null && _config.Language != newLang)
                {
                    _config.Language = newLang;
                    I18n.CurrentLang = newLang;
                    SaveConfig();
                    Dispatcher.BeginInvoke(new Action(RebuildUiForLanguage));
                }
            };
            right.Children.Add(_cbLang);

            var btnUpd = MakeWindowBtn("UP", async delegate { await CheckGitHubUpdatesAsync(); });
            btnUpd.ToolTip = I18n.T("Buscar actualizaciones en GitHub", "Check GitHub Releases for updates");
            right.Children.Add(btnUpd);

            var themeLbl = new TextBlock
            {
                Text = I18n.T("TEMA:", "THEME:"),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 6, 0)
            };
            themeLbl.SetResourceReference(TextBlock.ForegroundProperty, "AccentSecondaryBrush");
            right.Children.Add(themeLbl);

            _cbTheme = new ComboBox { Width = 158, Height = 28, FontSize = 11.5, Margin = new Thickness(0, 0, 8, 0) };
            for (int i = 0; i < _themes.Count; i++)
            {
                _cbTheme.Items.Add(_themes[i].Name);
            }
            _cbTheme.SelectionChanged += delegate
            {
                if (_cbTheme.SelectedItem != null)
                {
                    string name = _cbTheme.SelectedItem.ToString();
                    _config.ThemeName = name;
                    ApplySelectedTheme(name);
                }
            };
            right.Children.Add(_cbTheme);

            var btnTray = MakeWindowBtn("v", delegate { HideToTray(); });
            btnTray.ToolTip = I18n.T("Ocultar en bandeja del sistema (CyberLink sigue activo)", "Hide to system tray (keeps CyberLink active)");
            var btnMin = MakeWindowBtn("_", delegate { WindowState = WindowState.Minimized; });
            var btnMax = MakeWindowBtn("[]", delegate { ToggleMaximize(); });
            var btnClose = MakeWindowBtn("X", delegate { Close(); });
            btnClose.SetResourceReference(Button.ForegroundProperty, "AccentAlertBrush");

            right.Children.Add(btnTray);
            right.Children.Add(btnMin);
            right.Children.Add(btnMax);
            right.Children.Add(btnClose);

            Grid.SetColumn(right, 1);
            grid.Children.Add(right);

            bd.Child = grid;
            return bd;
        }

        private Button MakeWindowBtn(string text, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = text,
                Width = 30,
                Height = 26,
                Margin = new Thickness(2, 0, 2, 0),
                Padding = new Thickness(0),
                FontSize = 11
            };
            btn.Style = (Style)Application.Current.Resources["CyberButton"];
            btn.Click += onClick;
            return btn;
        }

        private void RebuildUiForLanguage()
        {
            var savedOpt = ReadOptionsFromUi();
            string savedProf = _selectedProfileObj != null ? _selectedProfileObj.Name : _config.LastProfileName;
            int savedTab = _mainTabs != null ? _mainTabs.SelectedIndex : 0;
            string savedLog = _txtTerminalLog != null ? _txtTerminalLog.Text : "";
            string savedTheme = _config != null ? _config.ThemeName : _themes[0].Name;
            bool isStreaming = (_activeScrcpy != null && !_activeScrcpy.HasExited);

            _isLoadingUi = true;
            BuildWindowChromeAndLayout();
            ApplySelectedTheme(savedTheme);
            RefreshProfilesList(savedProf);
            LoadOptionsToUi(savedOpt);
            if (_mainTabs != null && savedTab >= 0 && savedTab < _mainTabs.Items.Count) _mainTabs.SelectedIndex = savedTab;
            if (_txtTerminalLog != null && !string.IsNullOrEmpty(savedLog)) { _txtTerminalLog.Text = savedLog; _txtTerminalLog.ScrollToEnd(); }
            if (_btnLaunch != null) _btnLaunch.IsEnabled = !isStreaming;
            if (_btnTest5s != null) _btnTest5s.IsEnabled = !isStreaming;
            if (_btnStop != null) _btnStop.IsEnabled = isStreaming;
            UpdateCompanionInfoText();
            UpdateCommandPreview();
            _isLoadingUi = false;
            RefreshDeviceStatusAsync();
        }

        private void ToggleMaximize()
        {
            if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
            else WindowState = WindowState.Maximized;
        }

        private UIElement BuildHudBar()
        {
            var bd = new Border
            {
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 5, 12, 6)
            };
            bd.SetResourceReference(Border.BackgroundProperty, "BgCardBrush");
            bd.SetResourceReference(Border.BorderBrushProperty, "BorderNeonBrush");

            var outer = new StackPanel { Orientation = Orientation.Vertical };

            // Row 1: Status badge + Full readable Telemetry + Multi-Device selector
            var row1 = new Grid { Margin = new Thickness(0, 0, 0, 5) };
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _bdStatusBadge = new Border
            {
                Padding = new Thickness(8, 3, 8, 3),
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _bdStatusBadge.SetResourceReference(Border.BorderBrushProperty, "AccentSecondaryBrush");
            _bdStatusBadge.SetResourceReference(Border.BackgroundProperty, "BgInputBrush");
            _txtStatusBadge = new TextBlock { Text = I18n.T("ESCANEANDO...", "SCANNING..."), FontSize = 11, FontWeight = FontWeights.Bold };
            _txtStatusBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentSecondaryBrush");
            _bdStatusBadge.Child = _txtStatusBadge;
            Grid.SetColumn(_bdStatusBadge, 0);
            row1.Children.Add(_bdStatusBadge);

            _txtTelemetry = new TextBlock
            {
                Text = I18n.T("Buscando dispositivo Android por ADB...", "Searching for Android device via ADB..."),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 10, 0)
            };
            Grid.SetColumn(_txtTelemetry, 1);
            row1.Children.Add(_txtTelemetry);

            var devWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var devLbl = new TextBlock
            {
                Text = I18n.T("EQUIPO:", "DEVICE:"),
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            };
            devLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            devWrap.Children.Add(devLbl);

            _cbTargetDevice = new ComboBox { Width = 240, Height = 26, FontSize = 10.5, ToolTip = I18n.T("Dispositivo objetivo (util si conectas 2+ telefonos)", "Target device (useful when 2+ phones are connected)") };
            _cbTargetDevice.Items.Add(I18n.T("Auto (1 equipo)", "Auto (single)"));
            _cbTargetDevice.SelectedIndex = 0;
            _cbTargetDevice.SelectionChanged += delegate { OnAnyOptionChanged(); RefreshDeviceStatusAsync(); };
            devWrap.Children.Add(_cbTargetDevice);
            Grid.SetColumn(devWrap, 2);
            row1.Children.Add(devWrap);
            outer.Children.Add(row1);

            // Row 2: Link mode + IP + Lock + Quick action buttons
            var row2 = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var linkLbl = new TextBlock
            {
                Text = I18n.T("ENLACE:", "LINK:"),
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            linkLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            row2.Children.Add(linkLbl);

            _cbLinkMode = new ComboBox { Width = 132, Height = 28, FontSize = 11, Margin = new Thickness(0, 0, 6, 0) };
            _cbLinkMode.Items.Add("USB (-d)");
            _cbLinkMode.Items.Add("Wi-Fi (-e)");
            _cbLinkMode.Items.Add(I18n.T("Activar Wi-Fi", "Enable Wi-Fi"));
            _cbLinkMode.SelectionChanged += delegate
            {
                if (_txtWifiIp != null)
                {
                    _txtWifiIp.IsEnabled = (_cbLinkMode.SelectedIndex == 1);
                }
                OnAnyOptionChanged();
            };
            row2.Children.Add(_cbLinkMode);

            _txtWifiIp = new TextBox
            {
                Width = 118,
                Height = 28,
                FontSize = 11,
                ToolTip = I18n.T("IP opcional (ej. 192.168.1.50). Dejar vacio para usar Wi-Fi ya conectado.", "Optional IP (e.g. 192.168.1.50). Leave empty to use active Wi-Fi."),
                Margin = new Thickness(0, 0, 6, 0)
            };
            _txtWifiIp.TextChanged += delegate { OnAnyOptionChanged(); };
            row2.Children.Add(_txtWifiIp);

            _chkLockLink = new CheckBox
            {
                Content = I18n.T("Fijar", "Lock"),
                FontSize = 11,
                IsChecked = (_config != null && _config.LockLinkMode),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0),
                ToolTip = I18n.T("Mantiene USB o Wi-Fi aunque cambies entre perfiles", "Keep USB or Wi-Fi when switching profiles")
            };
            _chkLockLink.Checked += delegate { if (_config != null) _config.LockLinkMode = true; };
            _chkLockLink.Unchecked += delegate { if (_config != null) _config.LockLinkMode = false; };
            row2.Children.Add(_chkLockLink);
            row2.Children.Add(MakeHelpBtn(I18n.T("Enlace de Conexion (USB / Wi-Fi)", "Connection Link (USB / Wi-Fi)"), I18n.T("Elige como conectar el telefono:\n• USB (-d): Maximo rendimiento y cero retraso por cable.\n• Wi-Fi (-e): Sin cable tras activar TCP/IP o emparejar IP.\n• Fijar: Mantiene USB o Wi-Fi aunque cambies de perfil.", "Choose how to connect your phone:\n• USB (-d): Best performance and zero cable lag.\n• Wi-Fi (-e): Wireless after TCP/IP or pairing.\n• Lock: Keeps USB or Wi-Fi across profile switches.")));

            _btnHudRefresh = MakeSmallBtn(I18n.T("Actualizar", "Refresh"), delegate { RefreshDeviceStatusAsync(); });
            _btnHudClean = MakeSmallBtn(I18n.T("Limpiar ADB", "Clean ADB"), async delegate { await CleanAdbFromUiAsync(); });
            _btnHudRestart = MakeSmallBtn(I18n.T("Reiniciar ADB", "Restart ADB"), async delegate { await RestartAdbFromUiAsync(); });
            var btnAutoProf = MakeSmallBtn(I18n.T("Auto-Perfilar", "Auto-Tune"), async delegate { await AutoProfileDeviceAsync(); });
            btnAutoProf.ToolTip = I18n.T("Detecta resolucion, Hz, SoC y encoders del telefono y sugiere ajustes optimos", "Detects device resolution, Hz, SoC & encoders and suggests optimal settings");

            row2.Children.Add(btnAutoProf);
            row2.Children.Add(_btnHudRefresh);
            row2.Children.Add(_btnHudClean);
            row2.Children.Add(_btnHudRestart);
            outer.Children.Add(row2);

            bd.Child = outer;
            return bd;
        }

        private Button MakeSmallBtn(string text, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = text,
                Height = 28,
                Padding = new Thickness(8, 2, 8, 2),
                FontSize = 11,
                Margin = new Thickness(2, 0, 2, 0)
            };
            btn.Style = (Style)Application.Current.Resources["CyberButton"];
            btn.Click += onClick;
            return btn;
        }

        private UIElement BuildLeftProfilesPanel()
        {
            var bd = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10)
            };
            bd.SetResourceReference(Border.BackgroundProperty, "BgCardGradBrush");
            bd.SetResourceReference(Border.BorderBrushProperty, "BorderGradBrush");

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var headerRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 0, 0, 6) };
            var header = new TextBlock
            {
                Text = I18n.T("MODOS BASE (DOBLE CLIC = TRANSMITIR)", "PRESETS (DOUBLE-CLICK = START)"),
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            header.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
            headerRow.Children.Add(header);
            headerRow.Children.Add(MakeHelpBtn(I18n.T("Modos Base y Perfiles", "Presets & Profiles"), I18n.T("Elige un modo base limpio y ajustalo con los controles de la derecha.\n• Restaurar: vuelve al perfil original si tocaste de mas.\n• + Nuevo: guarda tu combinacion como perfil propio.", "Pick a clean preset and fine-tune it on the right.\n• Restore: reverts unsaved edits.\n• + New: saves your setup as a custom profile.")));
            Grid.SetRow(headerRow, 0);
            grid.Children.Add(headerRow);

            _lbProfiles = new ListBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            ScrollViewer.SetHorizontalScrollBarVisibility(_lbProfiles, ScrollBarVisibility.Disabled);
            _lbProfiles.SelectionChanged += OnProfileSelected;
            _lbProfiles.MouseDoubleClick += delegate { LaunchScrcpyAsync(0); };
            Grid.SetRow(_lbProfiles, 1);
            grid.Children.Add(_lbProfiles);

            var saveBox = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };

            var curHdr = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            var lblCur = new TextBlock
            {
                Text = I18n.T("EDITAR PERFIL SELECCIONADO:", "EDIT SELECTED PROFILE:"),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            lblCur.SetResourceReference(TextBlock.ForegroundProperty, "AccentSecondaryBrush");
            curHdr.Children.Add(lblCur);
            curHdr.Children.Add(MakeHelpBtn(I18n.T("Editar Perfil Base o Propio", "Edit Built-In or Custom Profile"),
                I18n.T("Guarda tus cambios (Video, Franjas, Keymapper o Avanzado) directo en el perfil seleccionado:\n• Guardar aqui: actualiza el Modo Base o perfil propio actual.\n• Restaurar: deshace cambios recientes sin guardar.\n• De Fabrica / Borrar: devuelve un Modo Base editado a sus valores originales o borra un perfil propio.",
                "Save your tweaks directly into the selected profile:\n• Save here: updates the current preset or custom profile.\n• Restore: discards unsaved changes.\n• Default / Delete: resets an edited preset or deletes a custom profile.")));
            saveBox.Children.Add(curHdr);

            var curRow = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            curRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            curRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            curRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            curRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            curRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var btnSaveSelected = new Button
            {
                Content = I18n.T("Guardar aqui", "Save here"),
                Height = 28,
                Padding = new Thickness(6, 2, 6, 2),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                ToolTip = I18n.T("Guarda todos tus cambios actuales dentro del perfil seleccionado (incluso los Modos Base)", "Save current changes into the selected profile")
            };
            btnSaveSelected.Style = (Style)Application.Current.Resources["CyberButton"];
            btnSaveSelected.Click += OnSaveToCurrentProfile;
            Grid.SetColumn(btnSaveSelected, 0);
            curRow.Children.Add(btnSaveSelected);

            _btnResetProfile = new Button { Content = I18n.T("Restaurar", "Restore"), Height = 28, Padding = new Thickness(6, 2, 6, 2), FontSize = 11, ToolTip = I18n.T("Descarta cambios sin guardar del perfil seleccionado", "Discard unsaved changes") };
            _btnResetProfile.Style = (Style)Application.Current.Resources["CyberButton"];
            _btnResetProfile.Click += delegate
            {
                if (_selectedProfileObj != null)
                {
                    ApplyProfileWithLinkLock(_selectedProfileObj);
                    AppendLog("[PERFIL] " + _selectedProfileObj.Name);
                }
            };
            Grid.SetColumn(_btnResetProfile, 2);
            curRow.Children.Add(_btnResetProfile);

            _btnDeleteProfile = new Button { Content = I18n.T("De Fabrica", "Default"), Height = 28, Padding = new Thickness(6, 2, 6, 2), FontSize = 11, IsEnabled = false };
            _btnDeleteProfile.Style = (Style)Application.Current.Resources["CyberAlertButton"];
            _btnDeleteProfile.Click += OnDeleteOrResetFactoryProfile;
            Grid.SetColumn(_btnDeleteProfile, 4);
            curRow.Children.Add(_btnDeleteProfile);
            saveBox.Children.Add(curRow);

            var lblNew = new TextBlock
            {
                Text = I18n.T("O CREAR PERFIL NUEVO:", "OR CREATE NEW PROFILE:"),
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 3)
            };
            lblNew.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            saveBox.Children.Add(lblNew);

            var newRow = new Grid();
            newRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            newRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            newRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _txtNewProfileName = new TextBox { Height = 27, FontSize = 11, ToolTip = I18n.T("Escribe un nombre para duplicar como perfil propio", "Type a name to save as custom profile") };
            Grid.SetColumn(_txtNewProfileName, 0);
            newRow.Children.Add(_txtNewProfileName);

            var btnNew = new Button { Content = I18n.T("+ Nuevo", "+ New"), Height = 27, Padding = new Thickness(8, 2, 8, 2), FontSize = 11 };
            btnNew.Style = (Style)Application.Current.Resources["CyberButton"];
            btnNew.Click += OnSaveCustomProfile;
            Grid.SetColumn(btnNew, 2);
            newRow.Children.Add(btnNew);
            saveBox.Children.Add(newRow);
            Grid.SetRow(saveBox, 2);
            grid.Children.Add(saveBox);

            bd.Child = grid;
            return bd;
        }

        private UIElement BuildRightTabs()
        {
            _mainTabs = new TabControl();

            _mainTabs.Items.Add(MakeTab(I18n.T("INICIO RAPIDO", "QUICK START"), BuildQuickStartTab()));
            _mainTabs.Items.Add(MakeTab("KEYMAPPER", BuildKeymapperTab()));
            _mainTabs.Items.Add(MakeTab(I18n.T("AVANZADO", "ADVANCED"), BuildAdvancedTab()));
            _mainTabs.Items.Add(MakeTab(I18n.T("CONEXION Y TERMINAL", "CONNECTION & TERMINAL"), BuildToolsTerminalTab()));

            return _mainTabs;
        }

        private TabItem MakeTab(string header, UIElement content)
        {
            var bd = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(0, 6, 6, 6),
                Padding = new Thickness(14)
            };
            bd.SetResourceReference(Border.BackgroundProperty, "BgPanelBrush");
            bd.SetResourceReference(Border.BorderBrushProperty, "BorderGradBrush");

            var sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = content
            };
            bd.Child = sv;
            return new TabItem { Header = header, Content = bd };
        }

        private UIElement MakeSectionCard(string title, UIElement inner)
        {
            return MakeSectionCard(title, inner, null, null);
        }

        private UIElement MakeSectionCard(string title, UIElement inner, string helpTitle, string helpBody)
        {
            var bd = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            bd.SetResourceReference(Border.BackgroundProperty, "BgCardGradBrush");
            bd.SetResourceReference(Border.BorderBrushProperty, "BorderGradBrush");

            var sp = new StackPanel();
            var hdr = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
            var tb = new TextBlock
            {
                Text = title,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "AccentSecondaryBrush");
            hdr.Children.Add(tb);
            if (!string.IsNullOrEmpty(helpBody))
            {
                hdr.Children.Add(MakeHelpBtn(string.IsNullOrEmpty(helpTitle) ? title : helpTitle, helpBody));
            }
            sp.Children.Add(hdr);
            sp.Children.Add(inner);
            bd.Child = sp;
            return bd;
        }

        private Button MakeHelpBtn(string title, string body)
        {
            var btn = new Button
            {
                ToolTip = "Clic para ver que hace esta opcion"
            };
            btn.Style = (Style)Application.Current.Resources["CyberHelpButton"];
            btn.Click += delegate
            {
                ShowHelpPopup(btn, title, body);
            };
            return btn;
        }

        private void ShowHelpPopup(UIElement target, string title, string body)
        {
            if (_activeHelpPopup != null)
            {
                _activeHelpPopup.IsOpen = false;
                _activeHelpPopup = null;
            }

            var card = new Border
            {
                MaxWidth = 330,
                Padding = new Thickness(13),
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1.5)
            };
            card.SetResourceReference(Border.BackgroundProperty, "PopupGradBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "AccentSecondaryBrush");

            var sp = new StackPanel();
            var hdr = new TextBlock
            {
                Text = title,
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            };
            hdr.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
            sp.Children.Add(hdr);

            var txt = new TextBlock
            {
                Text = body,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 17
            };
            txt.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            sp.Children.Add(txt);

            var foot = new TextBlock
            {
                Text = "Haz clic en otro lado para cerrar",
                FontSize = 9.5,
                Margin = new Thickness(0, 8, 0, 0)
            };
            foot.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            sp.Children.Add(foot);

            card.Child = sp;

            var pop = new Popup
            {
                Child = card,
                PlacementTarget = target,
                Placement = PlacementMode.Bottom,
                StaysOpen = false,
                AllowsTransparency = true
            };
            pop.Closed += delegate
            {
                if (_activeHelpPopup == pop) _activeHelpPopup = null;
            };
            _activeHelpPopup = pop;
            pop.IsOpen = true;
        }

        private Grid MakeTwoColRow(string labelText, UIElement control, string helpTitle, string helpBody)
        {
            var g = new Grid { Margin = new Thickness(0, 0, 0, 9) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(195) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var lbl = new TextBlock
            {
                Text = labelText,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(lbl, 0);
            g.Children.Add(lbl);

            Grid.SetColumn(control, 1);
            g.Children.Add(control);

            if (!string.IsNullOrEmpty(helpBody))
            {
                var hb = MakeHelpBtn(string.IsNullOrEmpty(helpTitle) ? labelText.TrimEnd(':') : helpTitle, helpBody);
                Grid.SetColumn(hb, 2);
                g.Children.Add(hb);
            }
            return g;
        }

        private CheckBox MakeCheck(string text, Panel parent, string helpTitle, string helpBody)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Width = 325, Margin = new Thickness(0, 3, 10, 3), VerticalAlignment = VerticalAlignment.Center };
            var chk = new CheckBox { Content = text, Margin = new Thickness(0) };
            chk.Checked += delegate { OnAnyOptionChanged(); UpdateContextUiStates(); };
            chk.Unchecked += delegate { OnAnyOptionChanged(); UpdateContextUiStates(); };
            row.Children.Add(chk);
            if (!string.IsNullOrEmpty(helpBody))
            {
                row.Children.Add(MakeHelpBtn(string.IsNullOrEmpty(helpTitle) ? text : helpTitle, helpBody));
            }
            parent.Children.Add(row);
            return chk;
        }

        private UIElement BuildQuickStartTab()
        {
            var root = new StackPanel();

            // Card 1: Pantalla, Resolucion y Fluidez
            var sp1 = new StackPanel();

            _cbDisplayMode = new ComboBox { Height = 30 };
            _cbDisplayMode.Items.Add(I18n.T("Espejo del Telefono (Juegos / Pantalla Real)", "Phone Mirror (Games / Real Display)"));
            _cbDisplayMode.Items.Add(I18n.T("Escritorio Virtual 16:9 (PC / Multiventana)", "Virtual Desktop 16:9 (PC / Multi-Window)"));
            _cbDisplayMode.SelectionChanged += delegate
            {
                if (_isLoadingUi) return;
                bool isVirt = (_cbDisplayMode.SelectedIndex == 1);
                string curTag = GetSelectedResolutionTag();
                string nextTag;
                if (isVirt)
                {
                    nextTag = (curTag == "2400" || curTag == "1920" || curTag == "native" || curTag == "v1920") ? "v1920" : (curTag == "v1366" ? "v1366" : "v1280");
                }
                else
                {
                    nextTag = (curTag == "v1920") ? "2400" : ((curTag == "v1366" || curTag == "v1280") ? "1600" : curTag);
                }
                bool prev = _isLoadingUi;
                _isLoadingUi = true;
                PopulateResolutionChoices(isVirt, nextTag);
                _isLoadingUi = prev;
                UpdateContextUiStates();
                OnAnyOptionChanged();
            };
            sp1.Children.Add(MakeTwoColRow(I18n.T("Modo de Pantalla:", "Display Mode:"), _cbDisplayMode,
                I18n.T("Modo de Pantalla", "Display Mode"),
                I18n.T("Define como se proyecta Android en tu PC:\n• Espejo: Muestra la misma pantalla del telefono (ideal para juegos, Keymapper y apagar pantalla fisica).\n• Escritorio Virtual 16:9: Crea un monitor virtual independiente estilo PC sin afectar la pantalla del celular.",
                "Defines how Android displays on your PC:\n• Mirror: Shows the phone screen directly.\n• Virtual Desktop 16:9: Opens an independent PC-style desktop window.")));

            _cbResolution = new ComboBox { Height = 30 };
            PopulateResolutionChoices(false, "1600");
            _cbResolution.SelectionChanged += delegate { OnAnyOptionChanged(); };
            sp1.Children.Add(MakeTwoColRow(I18n.T("Resolucion de Video:", "Video Resolution:"), _cbResolution,
                I18n.T("Resolucion de Video", "Video Resolution"),
                I18n.T("Controla la nitidez de transmision.\n• En Espejo 720p (1600): Maximo equilibrio entre nitidez y 60 FPS sin tirones.\n• En Espejo 1080p (2400): Maximo detalle Full HD.\n• En Escritorio 16:9: 1920x1080 da mas espacio para apps y ventanas.",
                "Controls stream sharpness.\n• 1600: Best balance between clarity and smooth 60 FPS.\n• 2400: Full HD detail.\n• Virtual 1920x1080: More workspace for windows.")));

            _cbRenderFit = new ComboBox { Height = 30 };
            _cbRenderFit.Items.Add(I18n.T("Llenar 100% pantalla (Stretch - Sin franjas en juegos)", "Fill 100% screen (Stretch - Landscape games)"));
            _cbRenderFit.Items.Add(I18n.T("Proporcion Real + Franjas Difuminadas (Ambilight)", "Keep Aspect Ratio + Blurred Bars (Ambilight)"));
            _cbRenderFit.Items.Add(I18n.T("Proporcion Real + Bordes Negros (Letterbox)", "Keep Aspect Ratio + Black Bars (Letterbox)"));
            _cbRenderFit.Items.Add(I18n.T("Tamano 1:1 Sin Escalar (Unscaled)", "1:1 Unscaled"));
            _cbRenderFit.SelectionChanged += delegate { OnAnyOptionChanged(); };
            sp1.Children.Add(MakeTwoColRow(I18n.T("Ajuste y Franjas:", "Scaling & Bars:"), _cbRenderFit,
                I18n.T("Ajuste de Pantalla y Franjas", "Scaling & Borders"),
                I18n.T("Elige que pasa al maximizar o pulsar Alt+F (Pantalla Completa):\n• Llenar 100% (Stretch): Estira suavemente solo en juegos/contenido horizontal; en pantalla vertical mantiene proporcion con Ambilight para no ensanchar.\n• Franjas Difuminadas (Ambilight): Mantiene proporcion exacta y rellena las franjas con un desenfoque dinamico del contenido (ideal en vertical / Uso Diario / Wi-Fi).\n• Bordes Negros: Franjas negras clasicas.\n• 1:1 Unscaled: No reescala la imagen.",
                "Controls maximize / Alt+F fullscreen behavior:\n• Stretch: Fills screen only for landscape content; portrait stays proportioned with Ambilight.\n• Ambilight: Exact aspect ratio with dynamic blurred sidebars.\n• Letterbox: Classic black bars.\n• Unscaled: 1:1 native pixels.")));

            _cbFps = new ComboBox { Height = 30 };
            _cbFps.Items.Add(I18n.T("30 FPS (Ahorro / Wi-Fi lento)", "30 FPS (Power save / Slow Wi-Fi)"));
            _cbFps.Items.Add(I18n.T("45 FPS (Intermedio Wi-Fi)", "45 FPS (Balanced Wi-Fi)"));
            _cbFps.Items.Add("50 FPS");
            _cbFps.Items.Add(I18n.T("60 FPS (Recomendado Monitor 60Hz)", "60 FPS (Recommended 60Hz)"));
            _cbFps.Items.Add("90 FPS");
            _cbFps.Items.Add("120 FPS");
            _cbFps.Items.Add(I18n.T("Sin limite", "Unlimited"));
            _cbFps.SelectionChanged += delegate { OnAnyOptionChanged(); };
            sp1.Children.Add(MakeTwoColRow(I18n.T("Tasa de Cuadros (FPS):", "Frame Rate (FPS):"), _cbFps,
                I18n.T("Tasa de Cuadros (FPS)", "Frame Rate (FPS)"),
                I18n.T("Limita los cuadros por segundo enviados desde el telefono.\n• 60 FPS coincide con el monitor de tu laptop.\n• 45 FPS o 30 FPS reduce carga y retraso si el Wi-Fi esta saturado.",
                "Caps frames per second sent by the phone.\n• 60 FPS matches standard 60Hz monitors.\n• 45 or 30 FPS eases Wi-Fi load.")));

            var brGrid = new Grid();
            brGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            brGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
            brGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _slBitrate = new Slider { Minimum = 2, Maximum = 24, TickFrequency = 1, Value = 12 };
            _txtBitrateVal = new TextBlock { Text = "12 Mbps", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.Bold };
            _txtBitrateVal.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
            _slBitrate.ValueChanged += delegate
            {
                _txtBitrateVal.Text = ((int)_slBitrate.Value) + " Mbps";
                OnAnyOptionChanged();
            };

            var quickBr = new StackPanel { Orientation = Orientation.Horizontal };
            quickBr.Children.Add(MakeSmallBtn("8M", delegate { _slBitrate.Value = 8; }));
            quickBr.Children.Add(MakeSmallBtn("12M", delegate { _slBitrate.Value = 12; }));
            quickBr.Children.Add(MakeSmallBtn("16M", delegate { _slBitrate.Value = 16; }));

            Grid.SetColumn(_slBitrate, 0);
            Grid.SetColumn(_txtBitrateVal, 1);
            Grid.SetColumn(quickBr, 2);
            brGrid.Children.Add(_slBitrate);
            brGrid.Children.Add(_txtBitrateVal);
            brGrid.Children.Add(quickBr);
            sp1.Children.Add(MakeTwoColRow(I18n.T("Calidad / Bitrate:", "Quality / Bitrate:"), brGrid,
                I18n.T("Calidad / Bitrate de Video", "Video Bitrate"),
                I18n.T("Cantidad de datos de video por segundo (en Mbps).\n• 8M: Ligero para Wi-Fi o escenas tranquilas.\n• 12M: Ideal para juegos 60 FPS por cable sin pixelarse.\n• 16M+: Maxima nitidez en 1080p.",
                "Video data rate per second (Mbps).\n• 8M: Light for Wi-Fi.\n• 12M: Ideal for sharp USB 60 FPS gaming.\n• 16M+: Max sharpness at 1080p.")));

            root.Children.Add(MakeSectionCard(I18n.T("PANTALLA, RESOLUCION Y FLUIDEZ", "DISPLAY, RESOLUTION & FLUIDITY"), sp1));

            // Card 2: 4 Interruptores Rapidos
            var spQuick = new StackPanel();
            var quickGrid = new Grid();
            quickGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            quickGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            quickGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            quickGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var p00 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 8, 6) };
            _chkTurnScreenOff = new CheckBox { Content = I18n.T("Apagar pantalla del telefono", "Turn phone screen off"), Margin = new Thickness(0) };
            _chkTurnScreenOff.Checked += delegate { OnAnyOptionChanged(); };
            _chkTurnScreenOff.Unchecked += delegate { OnAnyOptionChanged(); };
            p00.Children.Add(_chkTurnScreenOff);
            p00.Children.Add(MakeHelpBtn(I18n.T("Apagar Pantalla Fisica", "Turn Phone Screen Off"), I18n.T("Apaga la pantalla fisica del telefono mientras sigues viendo y controlando todo en la PC (--turn-screen-off). Reduce calor, bateria y desgaste OLED.", "Turns off the physical phone screen while mirroring and controlling it on PC (--turn-screen-off). Reduces heat, battery drain, and OLED wear.")));
            Grid.SetRow(p00, 0); Grid.SetColumn(p00, 0); quickGrid.Children.Add(p00);

            var p01 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 6) };
            _chkFullscreen = new CheckBox { Content = I18n.T("Iniciar en Pantalla Completa", "Start in Fullscreen"), Margin = new Thickness(0) };
            _chkFullscreen.Checked += delegate { OnAnyOptionChanged(); };
            _chkFullscreen.Unchecked += delegate { OnAnyOptionChanged(); };
            p01.Children.Add(_chkFullscreen);
            p01.Children.Add(MakeHelpBtn(I18n.T("Iniciar en Pantalla Completa", "Start in Fullscreen"), I18n.T("Si esta apagado abre en ventana normal y puedes maximizar o pulsar Alt+F cuando quieras.\nSi esta activo entra directo en Pantalla Completa desde el inicio.", "Opens in a normal window when unchecked (press Alt+F anytime). Starts directly in fullscreen when checked.")));
            Grid.SetRow(p01, 0); Grid.SetColumn(p01, 1); quickGrid.Children.Add(p01);

            var p10 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 8, 4) };
            _chkAudio = new CheckBox { Content = I18n.T("Sonido del telefono en la PC", "Forward phone audio to PC"), Margin = new Thickness(0) };
            _chkAudio.Checked += delegate { OnAnyOptionChanged(); UpdateContextUiStates(); };
            _chkAudio.Unchecked += delegate { OnAnyOptionChanged(); UpdateContextUiStates(); };
            p10.Children.Add(_chkAudio);
            p10.Children.Add(MakeHelpBtn(I18n.T("Audio en la PC", "PC Audio Forwarding"), I18n.T("Transmite el audio del juego/apps a los altavoces o audifonos de tu laptop. Desactivarlo libera algo de CPU si juegas sin sonido o con audifonos en el celular.", "Streams Android audio to your PC speakers/headphones. Turning it off saves a bit of CPU.")));
            Grid.SetRow(p10, 1); Grid.SetColumn(p10, 0); quickGrid.Children.Add(p10);

            var p11 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
            _chkKeymapperEnabled = new CheckBox { Content = I18n.T("Keymapper Tactil (WASD + F12)", "Touch Keymapper (WASD + F12)"), Margin = new Thickness(0) };
            _chkKeymapperEnabled.Checked += delegate
            {
                if (_isLoadingUi) return;
                if (_chkKmTabToggle != null) { _isLoadingUi = true; _chkKmTabToggle.IsChecked = true; _isLoadingUi = false; }
                OnAnyOptionChanged();
            };
            _chkKeymapperEnabled.Unchecked += delegate
            {
                if (_isLoadingUi) return;
                if (_chkKmTabToggle != null) { _isLoadingUi = true; _chkKmTabToggle.IsChecked = false; _isLoadingUi = false; }
                OnAnyOptionChanged();
            };
            p11.Children.Add(_chkKeymapperEnabled);
            p11.Children.Add(MakeHelpBtn("Keymapper Tactil Nativo", "Convierte teclado (WASD/teclas) y movimiento del raton en controles tactiles nativos para juegos Android que no soportan mando/raton.\nPulsa F12 en scrcpy para capturar o soltar el raton."));
            Grid.SetRow(p11, 1); Grid.SetColumn(p11, 1); quickGrid.Children.Add(p11);

            spQuick.Children.Add(quickGrid);

            _txtModeHint = new TextBlock
            {
                Text = "Modo Espejo activo: en ventana normal o al pulsar Alt+F se aplicara tu ajuste de pantalla seleccionado.",
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0)
            };
            _txtModeHint.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            spQuick.Children.Add(_txtModeHint);

            root.Children.Add(MakeSectionCard(I18n.T("4 INTERRUPTORES RAPIDOS", "4 QUICK SWITCHES"), spQuick));
            return root;
        }

        private UIElement BuildAdvancedTab()
        {
            var root = new StackPanel();

            // Card 1: Video Avanzado y Hardware
            var spVid = new StackPanel();
            _cbCodec = new ComboBox { Height = 30 };
            _cbCodec.Items.Add(I18n.T("H.264 (Universal - Recomendado 60fps)", "H.264 (Universal - Recommended 60fps)"));
            _cbCodec.Items.Add(I18n.T("H.265 HEVC (Mas nitidez, mas exigente)", "H.265 HEVC (Sharper, heavier decode)"));
            _cbCodec.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spVid.Children.Add(MakeTwoColRow(I18n.T("Codec de Video:", "Video Codec:"), _cbCodec,
                I18n.T("Codec de Video (H.264 vs H.265)", "Video Codec (H.264 vs H.265)"),
                I18n.T("• H.264: Compatible con casi todos los telefonos Android y PCs, menor latencia.\n• H.265: Comprime mejor (mas nitidez al mismo bitrate), ideal para lectura o Wi-Fi en equipos modernos.", "• H.264: Supported on nearly all Android phones & PCs with lowest latency.\n• H.265: Better compression at the same bitrate for modern devices.")));

            var encRow = new Grid();
            encRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            encRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });
            _cbEncoder = new ComboBox { Height = 30, Margin = new Thickness(0, 0, 6, 0) };
            _cbEncoder.Items.Add("Auto (Universal)");
            _cbEncoder.SelectedIndex = 0;
            _cbEncoder.SelectionChanged += delegate { OnAnyOptionChanged(); };
            var btnScanEnc = MakeSmallBtn(I18n.T("Detectar", "Scan"), async delegate { await LoadDeviceEncodersAsync(); });
            Grid.SetColumn(_cbEncoder, 0); Grid.SetColumn(btnScanEnc, 1);
            encRow.Children.Add(_cbEncoder); encRow.Children.Add(btnScanEnc);
            spVid.Children.Add(MakeTwoColRow(I18n.T("Encoder Hardware:", "Hardware Encoder:"), encRow,
                I18n.T("Encoder de Hardware Android", "Android Hardware Encoder"),
                I18n.T("En 'Auto' Android elige el mejor encoder disponible (funciona en Snapdragon, MediaTek, Exynos, Tensor, Kirin y Unisoc). Pulsa 'Detectar' para listar los encoders reales de tu telefono.", "In 'Auto' mode Android picks the best available encoder (Snapdragon, MediaTek, Exynos, Tensor, Kirin, Unisoc). Click 'Scan' to list your phone's real encoders.")));

            var dpiRow = new Grid();
            dpiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dpiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
            _slDpi = new Slider { Minimum = 120, Maximum = 240, TickFrequency = 10, Value = 160 };
            _txtDpiVal = new TextBlock { Text = "160 dpi", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, FontWeight = FontWeights.Bold };
            _txtDpiVal.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
            _slDpi.ValueChanged += delegate
            {
                _txtDpiVal.Text = ((int)_slDpi.Value) + " dpi";
                OnAnyOptionChanged();
            };
            Grid.SetColumn(_slDpi, 0); Grid.SetColumn(_txtDpiVal, 1);
            dpiRow.Children.Add(_slDpi); dpiRow.Children.Add(_txtDpiVal);
            spVid.Children.Add(MakeTwoColRow(I18n.T("DPI Escritorio Virtual:", "Virtual Desktop DPI:"), dpiRow,
                I18n.T("DPI del Escritorio Virtual", "Virtual Desktop DPI"),
                I18n.T("Controla el tamano de iconos, botones y textos solo en Modo Escritorio Virtual 16:9.", "Controls icon and text scale in Virtual Desktop 16:9 mode.")));

            _cbHwdec = new ComboBox { Height = 30 };
            _cbHwdec.Items.Add(I18n.T("Auto (GPU D3D11VA si soporta - Recomendado)", "Auto (D3D11VA GPU if supported - Recommended)"));
            _cbHwdec.Items.Add(I18n.T("Forzar GPU Windows (D3D11VA)", "Force Windows GPU (D3D11VA)"));
            _cbHwdec.Items.Add(I18n.T("Software (Solo CPU)", "Software (CPU only)"));
            _cbHwdec.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spVid.Children.Add(MakeTwoColRow(I18n.T("Decodificacion Hardware:", "Hardware Decoding:"), _cbHwdec,
                I18n.T("Decodificacion Hardware", "Hardware Decoding"),
                I18n.T("Usa la GPU de tu PC (D3D11VA) para decodificar el video en lugar de cargar el CPU. Dejalo en Auto salvo para diagnostico.", "Uses your PC GPU (D3D11VA) to decode video instead of CPU.")));

            _cbRender = new ComboBox { Height = 30 };
            _cbRender.Items.Add(I18n.T("Auto (Direct3D 11 + GPU D3D11VA - Recomendado)", "Auto (Direct3D 11 + D3D11VA - Recommended)"));
            _cbRender.Items.Add(I18n.T("OpenGL (Sin D3D11VA)", "OpenGL (No D3D11VA)"));
            _cbRender.Items.Add("Direct3D 9 (Legacy)");
            _cbRender.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spVid.Children.Add(MakeTwoColRow(I18n.T("Renderizador Grafico:", "Graphics Renderer:"), _cbRender,
                I18n.T("Renderizador Grafico (SDL3)", "Graphics Renderer (SDL3)"),
                I18n.T("Motor que dibuja la ventana en Windows.", "Rendering backend used to draw the scrcpy window.")));

            _cbVideoBuffer = new ComboBox { Height = 30 };
            _cbVideoBuffer.Items.Add(I18n.T("0 ms (Latencia minima)", "0 ms (Lowest latency)"));
            _cbVideoBuffer.Items.Add(I18n.T("15 ms (Suavizado ligero)", "15 ms (Light smoothing)"));
            _cbVideoBuffer.Items.Add(I18n.T("30 ms (Anti-tirones Wi-Fi)", "30 ms (Wi-Fi jitter buffer)"));
            _cbVideoBuffer.Items.Add(I18n.T("50 ms (Maximo suavizado)", "50 ms (Max smoothing)"));
            _cbVideoBuffer.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spVid.Children.Add(MakeTwoColRow(I18n.T("Buffer de Video:", "Video Buffer:"), _cbVideoBuffer,
                I18n.T("Buffer de Video", "Video Buffer"),
                I18n.T("Retraso artificial en ms para estabilizar frames en Wi-Fi inestable.", "Extra buffering in ms to smooth unstable Wi-Fi streams.")));

            _cbCpuPriority = new ComboBox { Height = 30 };
            _cbCpuPriority.Items.Add("Normal");
            _cbCpuPriority.Items.Add(I18n.T("Arriba de lo normal (Recomendada)", "Above Normal (Recommended)"));
            _cbCpuPriority.Items.Add(I18n.T("Alta (Max fluidez)", "High (Max smoothness)"));
            _cbCpuPriority.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spVid.Children.Add(MakeTwoColRow(I18n.T("Prioridad CPU en Windows:", "Windows CPU Priority:"), _cbCpuPriority,
                I18n.T("Prioridad de Proceso en Windows", "Windows Process Priority"),
                I18n.T("Indica a Windows que priorice scrcpy.exe sobre tareas secundarias para evitar caidas de FPS en tu PC.", "Tells Windows to prioritize scrcpy.exe over background apps to help avoid FPS drops.")));

            _cbOrientation = new ComboBox { Height = 30 };
            _cbOrientation.Items.Add(I18n.T("Automatica (0)", "Auto (0)"));
            _cbOrientation.Items.Add(I18n.T("Rotar 90 grados", "Rotate 90 deg"));
            _cbOrientation.Items.Add(I18n.T("Rotar 180 grados", "Rotate 180 deg"));
            _cbOrientation.Items.Add(I18n.T("Rotar 270 grados", "Rotate 270 deg"));
            _cbOrientation.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spVid.Children.Add(MakeTwoColRow(I18n.T("Orientacion de Captura:", "Capture Orientation:"), _cbOrientation,
                "Orientacion Inicial de Captura",
                "Fuerza la rotacion de la pantalla transmitida (0, 90, 180 o 270 grados) util si un juego o app no gira automaticamente."));

            root.Children.Add(MakeSectionCard(I18n.T("VIDEO AVANZADO Y RENDIMIENTO PC", "ADVANCED VIDEO & PC PERFORMANCE"), spVid));

            // Card 2: Audio y Controles UHID / SDK
            var spCtrl = new StackPanel();
            _cbAudioSource = new ComboBox { Height = 30 };
            _cbAudioSource.Items.Add("Salida general (silencia bocina del telefono)");
            _cbAudioSource.Items.Add("Playback (mantiene audio en ambos si soporta)");
            _cbAudioSource.Items.Add("Microfono del telefono");
            _cbAudioSource.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spCtrl.Children.Add(MakeTwoColRow("Fuente de Audio:", _cbAudioSource,
                "Fuente de Audio",
                "Elige que sonido envia Android a la PC: salida multimedia general, playback compartido o microfono."));

            _cbAudioBuffer = new ComboBox { Height = 30 };
            _cbAudioBuffer.Items.Add("25 ms (Ultra bajo)");
            _cbAudioBuffer.Items.Add("50 ms (Equilibrado - Default)");
            _cbAudioBuffer.Items.Add("80 ms (Estable Wi-Fi)");
            _cbAudioBuffer.Items.Add("120 ms (Maximo buffer)");
            _cbAudioBuffer.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spCtrl.Children.Add(MakeTwoColRow("Buffer de Audio:", _cbAudioBuffer,
                "Buffer de Audio",
                "A mayor buffer, menos chasquidos en Wi-Fi; a menor buffer (25–50 ms), mayor sincronizacion en juegos por USB."));

            var wrapAudioFlags = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
            _chkAudioDup = MakeCheck("Duplicar audio PC + telefono (--audio-dup)", wrapAudioFlags,
                "Duplicar Audio (--audio-dup)",
                "En Android 13+, intenta reproducir el sonido al mismo tiempo en tu celular y en la PC sin silenciar el telefono.");
            _chkNoAudioPlayback = MakeCheck("No reproducir audio en PC", wrapAudioFlags,
                "Silenciar Audio en PC (--no-audio-playback)",
                "Captura el audio solo para grabacion sin reproducirlo por los altavoces de la laptop.");
            spCtrl.Children.Add(wrapAudioFlags);

            _cbMouseMode = new ComboBox { Height = 30 };
            _cbMouseMode.Items.Add("Normal SDK (Puntero tactil directo)");
            _cbMouseMode.Items.Add("Capturado UHID (Raton fisico FPS - Alt Izq libera)");
            _cbMouseMode.Items.Add("Desactivado");
            _cbMouseMode.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spCtrl.Children.Add(MakeTwoColRow("Modo de Raton:", _cbMouseMode,
                "Modo de Raton (SDK vs UHID)",
                "• Normal SDK: Toques y clics directos como raton en pantalla.\n• Capturado UHID: Simula un raton USB fisico real dentro de Android (ideal para juegos con soporte nativo o camara libre; Alt Izquierdo libera el cursor)."));

            _cbKeyboardMode = new ComboBox { Height = 30 };
            _cbKeyboardMode.Items.Add("Normal SDK");
            _cbKeyboardMode.Items.Add("Teclado Fisico UHID (Atajos y layout real)");
            _cbKeyboardMode.Items.Add("Desactivado");
            _cbKeyboardMode.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spCtrl.Children.Add(MakeTwoColRow("Modo de Teclado:", _cbKeyboardMode,
                "Modo de Teclado (SDK vs UHID)",
                "• Normal SDK: Envia texto por sistema.\n• UHID: Simula un teclado USB fisico real (necesario para juegos PC Port, combinacion Alt+Tab o atajos en Escritorio)."));

            _cbGamepadMode = new ComboBox { Height = 30 };
            _cbGamepadMode.Items.Add("Desactivado");
            _cbGamepadMode.Items.Add("Gamepad UHID (Mando conectado a la PC)");
            _cbGamepadMode.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spCtrl.Children.Add(MakeTwoColRow("Mando / Control PC:", _cbGamepadMode,
                "Gamepad UHID",
                "Reenvia un control de Xbox/PlayStation conectado a tu PC directamente hacia juegos de Android."));

            _cbImePolicy = new ComboBox { Height = 30 };
            _cbImePolicy.Items.Add("Ocultar teclado tactil (hide - Recomendado)");
            _cbImePolicy.Items.Add("Mostrar en pantalla virtual (local)");
            _cbImePolicy.Items.Add("Fallback");
            _cbImePolicy.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spCtrl.Children.Add(MakeTwoColRow("Teclado tactil (Escritorio):", _cbImePolicy,
                "Politica de Teclado Virtual (IME)",
                "Evita que el teclado tactil gigante de Android tape media ventana cuando escribes con tu teclado fisico en Modo Escritorio."));

            var kbRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            _chkNoMouseHover = MakeCheck("Evitar mouse-hover en SDK", kbRow,
                "Sin Mouse-Hover (--no-mouse-hover)",
                "Reduce trafico extra al mover el raton sobre la ventana cuando no haces clic. Recomendado en juegos SDK/Keymapper.");
            kbRow.Children.Add(MakeSmallBtn("Ajustes Teclado Android", async delegate
            {
                string target = GetTargetSerialForAdb();
                if (string.IsNullOrEmpty(target)) { AppendLog("[ADB] Conecta un dispositivo primero."); return; }
                AppendLog("[ADB] Abriendo configuracion de teclado fisico en el telefono...");
                await _adb.OpenPhysicalKeyboardSettingsAsync(target);
            }));
            kbRow.Children.Add(MakeHelpBtn("Ajustes de Teclado Fisico", "Abre en tu telefono la configuracion de distribucion Espanol/Latinoamerica para el modo Teclado UHID."));
            spCtrl.Children.Add(kbRow);

            root.Children.Add(MakeSectionCard(I18n.T("AUDIO DETALLADO Y CONTROLES (UHID / SDK)", "DETAILED AUDIO & CONTROLS (UHID / SDK)"), spCtrl));

            // Card 3: Energia, Ventana y Escritorio
            var wrapPow = new WrapPanel();
            _chkStayAwake = MakeCheck("Mantener despierto (--stay-awake)", wrapPow,
                "Mantener Despierto", "Evita que el telefono entre en suspension mientras esta conectado por cable USB.");
            _chkPowerOffClose = MakeCheck("Apagar pantalla al cerrar", wrapPow,
                "Apagar al Cerrar (--power-off-on-close)", "Bloquea/apaga automaticamente el telefono cuando cierras scrcpy.");
            _chkNoPowerOn = MakeCheck("No encender pantalla al iniciar", wrapPow,
                "No Encender al Iniciar (--no-power-on)", "Inicia scrcpy (ideal en Escritorio 16:9) sin despertar la pantalla fisica del telefono.");
            _chkBorderless = MakeCheck("Ventana sin bordes", wrapPow,
                "Ventana sin Bordes", "Oculta la barra de titulo y bordes de Windows en la ventana de scrcpy.");
            _chkAlwaysOnTop = MakeCheck("Siempre encima", wrapPow,
                "Siempre Encima (--always-on-top)", "Mantiene la ventana de scrcpy flotando sobre todas las demas ventanas de Windows.");
            _chkPrintFps = MakeCheck("Medir FPS en vivo (--print-fps)", wrapPow,
                "Medir FPS en Vivo", "Muestra los FPS reales decodificados cada segundo en la barra inferior y terminal.");
            _chkAutoMinimize = MakeCheck("Auto-minimizar CyberScrcpy", wrapPow,
                "Auto-Minimizar Control Deck", "Minimiza automaticamente esta ventana al comenzar a transmitir y la restaura al cerrar.");
            _chkDisablePcScreensaver = MakeCheck("Evitar suspender/atenuar PC", wrapPow,
                "Evitar Atenuar Pantalla de PC", "Impide que Windows apague o baje el brillo de la pantalla de la laptop mientras transmites.");
            _chkTempDesktopTaskbar = MakeCheck("Barra escritorio temporal (auto-restaura)", wrapPow,
                "Barra de Escritorio Segura", "Activa temporalmente la barra inferior estilo PC en Escritorio Virtual y restaura todos los ajustes del telefono al cerrar.");
            _chkKeepActive = MakeCheck("Mantener activo por software", wrapPow,
                "Keep Active (--keep-active)", "Mantiene despierta la sesion cuando usas Android sin cable Wi-Fi prolongado.");
            _chkFlexDisplay = MakeCheck("Escritorio adaptable (--flex-display)", wrapPow,
                "Flex Display", "Adapta la resolucion interna del Escritorio Virtual al cambiar el tamano de ventana en tiempo real.");
            _chkNoVdDestroyContent = MakeCheck("No cerrar apps al salir del Escritorio", wrapPow,
                "Conservar Apps al Salir", "Mantiene abiertas tus apps en segundo plano al cerrar el Escritorio Virtual.");
            _chkNoVdSystemDecorations = MakeCheck("Ocultar decoraciones del Escritorio", wrapPow,
                "Sin Decoraciones de Sistema", "Oculta botones de titulo de ventanas Android en pantalla virtual.");
            root.Children.Add(MakeSectionCard(I18n.T("ENERGIA, VENTANA Y ESCRITORIO VIRTUAL", "POWER, WINDOW & VIRTUAL DESKTOP"), wrapPow));

            // Card 4: Camara / Webcam, Grabacion y Lanzador de Apps
            var spExtras = new StackPanel();
            var camRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            _chkCameraMode = new CheckBox { Content = I18n.T("Activar Modo Camara Webcam", "Enable Webcam Camera Mode"), FontWeight = FontWeights.Bold, Margin = new Thickness(0) };
            _chkCameraMode.Checked += delegate { OnAnyOptionChanged(); UpdateContextUiStates(); };
            _chkCameraMode.Unchecked += delegate { OnAnyOptionChanged(); UpdateContextUiStates(); };
            camRow.Children.Add(_chkCameraMode);
            camRow.Children.Add(MakeHelpBtn(I18n.T("Modo Webcam PC", "PC Webcam Mode"), I18n.T("Transmite la camara trasera o frontal de tu telefono Android directo a una ventana lista para OBS o videollamadas (desactiva audio/control de pantalla).", "Streams your Android phone's rear or front camera directly into a window ready for OBS or video calls.")));
            spExtras.Children.Add(camRow);

            _cbCameraId = new ComboBox { Height = 30 };
            _cbCameraId.Items.Add("0 - Camara Trasera");
            _cbCameraId.Items.Add("1 - Camara Frontal");
            _cbCameraId.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spExtras.Children.Add(MakeTwoColRow("Camara a usar:", _cbCameraId, "Lente de Camara", "Elige entre camara trasera principal (0) o selfie frontal (1)."));

            _cbCameraSize = new ComboBox { Height = 30 };
            _cbCameraSize.Items.Add("1280x720 (720p - Recomendado)");
            _cbCameraSize.Items.Add("1920x1080 (Full HD - Mas CPU)");
            _cbCameraSize.Items.Add("Nativa del sensor");
            _cbCameraSize.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spExtras.Children.Add(MakeTwoColRow("Resolucion de Camara:", _cbCameraSize, "Resolucion de Camara", "720p es fluida en videollamadas; 1080p exige mas ancho de banda y CPU."));

            _cbCameraFps = new ComboBox { Height = 30 };
            _cbCameraFps.Items.Add("30 FPS");
            _cbCameraFps.Items.Add("24 FPS");
            _cbCameraFps.Items.Add("15 FPS");
            _cbCameraFps.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spExtras.Children.Add(MakeTwoColRow("FPS de Camara:", _cbCameraFps, "FPS de Camara", "Velocidad de captura de la webcam (30 FPS recomendado con buena luz)."));

            var recRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 8) };
            _chkRecord = new CheckBox { Content = "Grabar sesion sin perdida de FPS", Margin = new Thickness(0, 0, 8, 0) };
            _chkRecord.Checked += delegate { OnAnyOptionChanged(); };
            _chkRecord.Unchecked += delegate { OnAnyOptionChanged(); };
            recRow.Children.Add(_chkRecord);
            _cbRecordFormat = new ComboBox { Width = 80, Height = 28 };
            _cbRecordFormat.Items.Add("mp4");
            _cbRecordFormat.Items.Add("mkv");
            _cbRecordFormat.SelectionChanged += delegate { OnAnyOptionChanged(); };
            recRow.Children.Add(_cbRecordFormat);
            recRow.Children.Add(MakeHelpBtn("Grabacion Directa (--record)", "Guarda el video tal cual llega del telefono a disco en la carpeta Grabaciones sin recomprimir (cero perdida de FPS)."));
            var btnOpenRec = MakeSmallBtn("Abrir Grabaciones", delegate
            {
                string dir = Path.Combine(_baseDir, "Grabaciones");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", dir);
            });
            btnOpenRec.Margin = new Thickness(8, 0, 0, 0);
            recRow.Children.Add(btnOpenRec);
            spExtras.Children.Add(recRow);

            var appTop = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 6) };
            _btnLoadApps = MakeSmallBtn("Cargar Apps del Telefono", async delegate { await LoadInstalledAppsAsync(); });
            appTop.Children.Add(_btnLoadApps);
            appTop.Children.Add(new TextBlock { Text = "Buscar:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 5, 0) });
            _txtAppFilter = new TextBox { Width = 175, Height = 28 };
            _txtAppFilter.TextChanged += delegate { FilterAppsCombo(); };
            appTop.Children.Add(_txtAppFilter);
            appTop.Children.Add(MakeHelpBtn("Lanzador Directo de Apps", "Carga las apps instaladas en tu telefono y selecciona una para abrirla automaticamente al iniciar scrcpy."));
            spExtras.Children.Add(appTop);

            _cbStartApp = new ComboBox { Height = 30 };
            _cbStartApp.Items.Add(new AndroidAppItem { DisplayName = "(Ninguna - Abrir pantalla normal)", PackageName = "" });
            _cbStartApp.SelectedIndex = 0;
            _cbStartApp.SelectionChanged += delegate { OnAnyOptionChanged(); };
            spExtras.Children.Add(MakeTwoColRow("Abrir App al Iniciar:", _cbStartApp, "App de Arranque (--start-app)", "Lanza automaticamente la app o juego elegido nada mas conectar."));

            root.Children.Add(MakeSectionCard("CAMARA WEBCAM, GRABACION Y APPS", spExtras));
            return root;
        }

        private UIElement BuildKeymapperTab()
        {
            var root = new StackPanel();

            var spTop = new StackPanel();
            var kmToggleRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            _chkKmTabToggle = new CheckBox
            {
                Content = I18n.T("Activar Keymapper Tactil nativo (--keymapper | F12 alterna juego/cursor)", "Enable native Touch Keymapper (--keymapper | F12 toggles aim/cursor)"),
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0)
            };
            _chkKmTabToggle.Checked += delegate
            {
                if (_isLoadingUi) return;
                if (_chkKeymapperEnabled != null) { _isLoadingUi = true; _chkKeymapperEnabled.IsChecked = true; _isLoadingUi = false; }
                OnAnyOptionChanged();
            };
            _chkKmTabToggle.Unchecked += delegate
            {
                if (_isLoadingUi) return;
                if (_chkKeymapperEnabled != null) { _isLoadingUi = true; _chkKeymapperEnabled.IsChecked = false; _isLoadingUi = false; }
                OnAnyOptionChanged();
            };
            kmToggleRow.Children.Add(_chkKmTabToggle);
            kmToggleRow.Children.Add(MakeHelpBtn("Keymapper Tactil", "Activa el mapeo nativo en C de teclado/raton hacia toques tactiles. F12 alterna captura de camara FPS y cursor; F9/F10 ajusta sensibilidad en vivo."));
            spTop.Children.Add(kmToggleRow);

            var profRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            profRow.Children.Add(new TextBlock { Text = "Perfil (.ini):", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            _cbKmProfile = new ComboBox { Width = 165, Height = 28, Margin = new Thickness(0, 0, 8, 0) };
            _cbKmProfile.SelectionChanged += delegate
            {
                if (!_isLoadingUi && _cbKmProfile.SelectedItem != null)
                {
                    LoadKeymapperIni(_cbKmProfile.SelectedItem.ToString());
                    OnAnyOptionChanged();
                }
            };
            profRow.Children.Add(_cbKmProfile);

            _txtKmNewName = new TextBox { Width = 130, Height = 28, Margin = new Thickness(0, 0, 6, 0), ToolTip = "Nombre nuevo (ej. FreeFire.ini)" };
            profRow.Children.Add(_txtKmNewName);
            profRow.Children.Add(MakeSmallBtn("Guardar .ini", delegate { SaveKeymapperIni(); }));
            profRow.Children.Add(MakeSmallBtn("Recargar", delegate { RefreshKeymapperProfilesList(_cbKmProfile.SelectedItem != null ? _cbKmProfile.SelectedItem.ToString() : "Default_FPS.ini"); }));
            profRow.Children.Add(MakeHelpBtn("Perfiles .ini de Keymapper", "Cada juego puede tener su propio archivo .ini en la carpeta Keymapper con la posicion exacta de botones en pantalla."));
            spTop.Children.Add(profRow);

            var sensGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            sensGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(175) });
            sensGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            sensGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(66) });
            sensGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            sensGrid.Children.Add(new TextBlock { Text = "Sensibilidad Camara:", VerticalAlignment = VerticalAlignment.Center });
            _slKmSens = new Slider { Minimum = 5, Maximum = 50, TickFrequency = 1, Value = 18 };
            _txtKmSensVal = new TextBlock { Text = "0.0018", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, FontWeight = FontWeights.Bold };
            _txtKmSensVal.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
            _slKmSens.ValueChanged += delegate
            {
                _kmSens = (float)(_slKmSens.Value / 10000.0);
                _txtKmSensVal.Text = _kmSens.ToString("0.0000", CultureInfo.InvariantCulture);
            };
            var hSens = MakeHelpBtn("Sensibilidad de Camara", "Velocidad con la que gira la camara al mover el raton. Tambien puedes ajustarla en vivo dentro del juego con F9 (-) y F10 (+).");
            Grid.SetColumn(_slKmSens, 1); Grid.SetColumn(_txtKmSensVal, 2); Grid.SetColumn(hSens, 3);
            sensGrid.Children.Add(_slKmSens); sensGrid.Children.Add(_txtKmSensVal); sensGrid.Children.Add(hSens);
            spTop.Children.Add(sensGrid);

            var radGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            radGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(175) });
            radGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            radGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(66) });
            radGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            radGrid.Children.Add(new TextBlock { Text = "Radio Joystick WASD:", VerticalAlignment = VerticalAlignment.Center });
            _slKmRadius = new Slider { Minimum = 5, Maximum = 22, TickFrequency = 1, Value = 11 };
            _txtKmRadiusVal = new TextBlock { Text = "0.11", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, FontWeight = FontWeights.Bold };
            _txtKmRadiusVal.SetResourceReference(TextBlock.ForegroundProperty, "AccentSecondaryBrush");
            _slKmRadius.ValueChanged += delegate
            {
                _kmRadius = (float)(_slKmRadius.Value / 100.0);
                _txtKmRadiusVal.Text = _kmRadius.ToString("0.00", CultureInfo.InvariantCulture);
                RedrawKeymapperCanvas();
            };
            var hRad = MakeHelpBtn("Radio Joystick WASD", "Tamano del circulo que recorren las teclas WASD alrededor del joystick virtual del juego.");
            Grid.SetColumn(_slKmRadius, 1); Grid.SetColumn(_txtKmRadiusVal, 2); Grid.SetColumn(hRad, 3);
            radGrid.Children.Add(_slKmRadius); radGrid.Children.Add(_txtKmRadiusVal); radGrid.Children.Add(hRad);
            spTop.Children.Add(radGrid);

            root.Children.Add(MakeSectionCard(I18n.T("KEYMAPPER TACTIL NATIVO (PARA JUEGOS MOVILES)", "NATIVE TOUCH KEYMAPPER (MOBILE GAMES)"), spTop));

            // Visual Mapper Canvas
            var spVis = new StackPanel();
            var toolRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            toolRow.Children.Add(new TextBlock { Text = "Mover:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            _cbKmTarget = new ComboBox { Width = 185, Height = 28, Margin = new Thickness(0, 0, 6, 4) };
            toolRow.Children.Add(_cbKmTarget);

            _txtKmAddKey = new TextBox { Width = 54, Height = 28, Margin = new Thickness(0, 0, 4, 4), ToolTip = "Nueva tecla (ej. G, V, M)" };
            toolRow.Children.Add(_txtKmAddKey);
            toolRow.Children.Add(MakeSmallBtn("+ Tecla", delegate
            {
                string nk = _txtKmAddKey.Text.Trim().ToUpperInvariant();
                if (!string.IsNullOrEmpty(nk))
                {
                    if (!_kmKeys.ContainsKey(nk)) _kmKeys[nk] = new Point(0.50, 0.50);
                    _txtKmAddKey.Text = "";
                    PopulateKmTargets(nk);
                    RedrawKeymapperCanvas();
                }
            }));
            toolRow.Children.Add(MakeSmallBtn("- Quitar", delegate
            {
                if (_cbKmTarget.SelectedItem == null) return;
                string sel = _cbKmTarget.SelectedItem.ToString();
                if (_kmKeys.ContainsKey(sel))
                {
                    _kmKeys.Remove(sel);
                    PopulateKmTargets(null);
                    RedrawKeymapperCanvas();
                    AppendLog("[KEYMAPPER] Tecla eliminada: " + sel);
                }
                else if (sel == "BOTON LATERAL X1 (Atras)") { _kmHasX1 = false; RedrawKeymapperCanvas(); AppendLog("[KEYMAPPER] Boton X1 quitado."); }
                else if (sel == "BOTON LATERAL X2 (Adelante)") { _kmHasX2 = false; RedrawKeymapperCanvas(); AppendLog("[KEYMAPPER] Boton X2 quitado."); }
                else if (sel == "RUEDA ARRIBA (Wheel Up)") { _kmHasWheelUp = false; RedrawKeymapperCanvas(); AppendLog("[KEYMAPPER] Rueda arriba quitada."); }
                else if (sel == "RUEDA ABAJO (Wheel Down)") { _kmHasWheelDown = false; RedrawKeymapperCanvas(); AppendLog("[KEYMAPPER] Rueda abajo quitada."); }
                else
                {
                    AppendLog("[KEYMAPPER] Selecciona una tecla extra o boton lateral/rueda para quitar.");
                }
            }));
            toolRow.Children.Add(MakeSmallBtn("Capturar Juego", async delegate
            {
                string t = GetTargetSerialForAdb();
                if (string.IsNullOrEmpty(t)) { AppendLog("[KEYMAPPER] Conecta el telefono primero."); return; }
                string kmDir = Path.Combine(_baseDir, "Keymapper");
                if (!Directory.Exists(kmDir)) Directory.CreateDirectory(kmDir);
                string bgPath = Path.Combine(kmDir, "bg_preview.png");
                string res = await _adb.CaptureScreenshotAsync(t, bgPath);
                if (res == "OK")
                {
                    LoadKmBackgroundImage(bgPath);
                    AppendLog("[KEYMAPPER] Captura de juego cargada como fondo visual.");
                }
                else AppendLog("[KEYMAPPER] " + res);
            }));
            toolRow.Children.Add(MakeSmallBtn("Cargar PNG...", delegate
            {
                var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Imagenes|*.png;*.jpg;*.jpeg" };
                if (dlg.ShowDialog() == true) LoadKmBackgroundImage(dlg.FileName);
            }));
            spVis.Children.Add(toolRow);

            var canvasFrame = new Border
            {
                Width = 482,
                Height = 272,
                BorderThickness = new Thickness(1.5),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            canvasFrame.SetResourceReference(Border.BorderBrushProperty, "AccentSecondaryBrush");
            canvasFrame.SetResourceReference(Border.BackgroundProperty, "BgInputBrush");

            var gridCanvas = new Grid { Width = 480, Height = 270 };
            _kmBgImage = new Image { Width = 480, Height = 270, Stretch = Stretch.Fill, Opacity = 0.75 };
            gridCanvas.Children.Add(_kmBgImage);

            _kmCanvas = new Canvas { Width = 480, Height = 270, Background = Brushes.Transparent, Cursor = Cursors.Cross };
            _kmCanvas.MouseLeftButtonDown += OnKmCanvasClick;
            gridCanvas.Children.Add(_kmCanvas);

            canvasFrame.Child = gridCanvas;
            spVis.Children.Add(canvasFrame);

            var helpTxt = new TextBlock
            {
                Text = "Haz clic en el recuadro para mover el boton seleccionado. Pulsa F12 en scrcpy para bloquear/soltar el raton, y click medio para centrar camara.",
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0)
            };
            helpTxt.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            spVis.Children.Add(helpTxt);

            root.Children.Add(MakeSectionCard("EDITOR VISUAL DE BOTONES (CLIC PARA POSICIONAR)", spVis));
            RefreshKeymapperProfilesList("Default_FPS.ini");
            return root;
        }

        private void LoadKmBackgroundImage(string path)
        {
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.UriSource = new Uri(path, UriKind.Absolute);
                bi.EndInit();
                _kmBgImage.Source = bi;
            }
            catch { }
        }

        private void RefreshKeymapperProfilesList(string selectName)
        {
            string kmDir = Path.Combine(_baseDir, "Keymapper");
            if (!Directory.Exists(kmDir)) Directory.CreateDirectory(kmDir);
            string defIni = Path.Combine(kmDir, "Default_FPS.ini");
            if (!File.Exists(defIni)) SaveKeymapperIniToPath(defIni);

            bool prev = _isLoadingUi;
            _isLoadingUi = true;
            _cbKmProfile.Items.Clear();
            string[] files = Directory.GetFiles(kmDir, "*.ini");
            int idx = 0;
            for (int i = 0; i < files.Length; i++)
            {
                string fn = Path.GetFileName(files[i]);
                _cbKmProfile.Items.Add(fn);
                if (fn.Equals(selectName, StringComparison.OrdinalIgnoreCase)) idx = i;
            }
            if (_cbKmProfile.Items.Count > 0)
            {
                _cbKmProfile.SelectedIndex = idx;
                LoadKeymapperIni(_cbKmProfile.SelectedItem.ToString());
            }
            _isLoadingUi = prev;
        }

        private void LoadKeymapperIni(string fileName)
        {
            string kmDir = Path.Combine(_baseDir, "Keymapper");
            string path = Path.IsPathRooted(fileName) ? fileName : Path.Combine(kmDir, fileName);
            if (!File.Exists(path)) return;

            _kmKeys.Clear();
            _kmHasX1 = false;
            _kmHasX2 = false;
            _kmHasWheelUp = false;
            _kmHasWheelDown = false;
            string section = "";
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string s = lines[i].Trim();
                if (s.Length == 0 || s.StartsWith("#") || s.StartsWith(";")) continue;
                if (s.StartsWith("[") && s.EndsWith("]"))
                {
                    section = s.Substring(1, s.Length - 2).Trim().ToLowerInvariant();
                    continue;
                }
                int eq = s.IndexOf('=');
                if (eq <= 0) continue;
                string k = s.Substring(0, eq).Trim();
                string v = s.Substring(eq + 1).Trim();
                float val;
                if (section == "aim")
                {
                    if (k == "x" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out val)) _kmAimX = val;
                    else if (k == "y" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out val)) _kmAimY = val;
                    else if (k == "sens_x" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out val)) _kmSens = val;
                }
                else if (section == "joystick")
                {
                    if (k == "x" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out val)) _kmJoyX = val;
                    else if (k == "y" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out val)) _kmJoyY = val;
                    else if (k == "radius" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out val)) _kmRadius = val;
                }
                else if (section == "mouse" || section == "keys")
                {
                    string[] pts = v.Split(',');
                    float px, py;
                    if (pts.Length == 2 &&
                        float.TryParse(pts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out px) &&
                        float.TryParse(pts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out py))
                    {
                        if (section == "mouse")
                        {
                            if (k == "left") { _kmFireX = px; _kmFireY = py; }
                            else if (k == "right") { _kmScopeX = px; _kmScopeY = py; }
                            else if (k == "x1") { _kmX1X = px; _kmX1Y = py; _kmHasX1 = true; }
                            else if (k == "x2") { _kmX2X = px; _kmX2Y = py; _kmHasX2 = true; }
                            else if (k == "wheel_up") { _kmWheelUpX = px; _kmWheelUpY = py; _kmHasWheelUp = true; }
                            else if (k == "wheel_down") { _kmWheelDownX = px; _kmWheelDownY = py; _kmHasWheelDown = true; }
                        }
                        else
                        {
                            _kmKeys[k.ToUpperInvariant()] = new Point(px, py);
                        }
                    }
                }
            }

            if (_slKmSens != null) _slKmSens.Value = Math.Max(5, Math.Min(50, Math.Round(_kmSens * 10000.0)));
            if (_slKmRadius != null) _slKmRadius.Value = Math.Max(5, Math.Min(22, Math.Round(_kmRadius * 100.0)));
            PopulateKmTargets(null);
            RedrawKeymapperCanvas();
        }

        private void SaveKeymapperIni()
        {
            string kmDir = Path.Combine(_baseDir, "Keymapper");
            if (!Directory.Exists(kmDir)) Directory.CreateDirectory(kmDir);
            string target = _txtKmNewName.Text.Trim();
            if (string.IsNullOrEmpty(target))
            {
                target = _cbKmProfile.SelectedItem != null ? _cbKmProfile.SelectedItem.ToString() : "Default_FPS.ini";
            }
            if (!target.EndsWith(".ini", StringComparison.OrdinalIgnoreCase)) target += ".ini";
            string full = Path.Combine(kmDir, target);
            SaveKeymapperIniToPath(full);
            _txtKmNewName.Text = "";
            RefreshKeymapperProfilesList(target);
            AppendLog("[KEYMAPPER] Perfil guardado: " + target);
        }

        private void SaveKeymapperIniToPath(string path)
        {
            var sb = new StringBuilder();
            var ci = CultureInfo.InvariantCulture;
            sb.AppendLine("[aim]");
            sb.AppendLine("x=" + _kmAimX.ToString("0.000", ci));
            sb.AppendLine("y=" + _kmAimY.ToString("0.000", ci));
            sb.AppendLine("sens_x=" + _kmSens.ToString("0.00000", ci));
            sb.AppendLine("sens_y=" + _kmSens.ToString("0.00000", ci));
            sb.AppendLine("box=0.160");
            sb.AppendLine();
            sb.AppendLine("[joystick]");
            sb.AppendLine("x=" + _kmJoyX.ToString("0.000", ci));
            sb.AppendLine("y=" + _kmJoyY.ToString("0.000", ci));
            sb.AppendLine("radius=" + _kmRadius.ToString("0.000", ci));
            sb.AppendLine();
            sb.AppendLine("[mouse]");
            sb.AppendLine("left=" + _kmFireX.ToString("0.000", ci) + "," + _kmFireY.ToString("0.000", ci));
            sb.AppendLine("right=" + _kmScopeX.ToString("0.000", ci) + "," + _kmScopeY.ToString("0.000", ci));
            if (_kmHasX1) sb.AppendLine("x1=" + _kmX1X.ToString("0.000", ci) + "," + _kmX1Y.ToString("0.000", ci));
            if (_kmHasX2) sb.AppendLine("x2=" + _kmX2X.ToString("0.000", ci) + "," + _kmX2Y.ToString("0.000", ci));
            if (_kmHasWheelUp) sb.AppendLine("wheel_up=" + _kmWheelUpX.ToString("0.000", ci) + "," + _kmWheelUpY.ToString("0.000", ci));
            if (_kmHasWheelDown) sb.AppendLine("wheel_down=" + _kmWheelDownX.ToString("0.000", ci) + "," + _kmWheelDownY.ToString("0.000", ci));
            sb.AppendLine();
            sb.AppendLine("[keys]");
            foreach (var kv in _kmKeys)
            {
                sb.AppendLine(kv.Key + "=" + kv.Value.X.ToString("0.000", ci) + "," + kv.Value.Y.ToString("0.000", ci));
            }
            File.WriteAllText(path, sb.ToString(), Encoding.ASCII);
        }

        private void PopulateKmTargets(string selectKey)
        {
            if (_cbKmTarget == null) return;
            string prev = selectKey ?? (_cbKmTarget.SelectedItem != null ? _cbKmTarget.SelectedItem.ToString() : "AIM (Camara)");
            _cbKmTarget.Items.Clear();
            _cbKmTarget.Items.Add("AIM (Camara)");
            _cbKmTarget.Items.Add("WASD (Joystick)");
            _cbKmTarget.Items.Add("CLICK IZQ (Disparo)");
            _cbKmTarget.Items.Add("CLICK DER (Mira)");
            _cbKmTarget.Items.Add("BOTON LATERAL X1 (Atras)");
            _cbKmTarget.Items.Add("BOTON LATERAL X2 (Adelante)");
            _cbKmTarget.Items.Add("RUEDA ARRIBA (Wheel Up)");
            _cbKmTarget.Items.Add("RUEDA ABAJO (Wheel Down)");
            foreach (var kv in _kmKeys)
            {
                _cbKmTarget.Items.Add(kv.Key);
            }
            _cbKmTarget.SelectedItem = prev;
            if (_cbKmTarget.SelectedIndex < 0) _cbKmTarget.SelectedIndex = 0;
        }

        private void OnKmCanvasClick(object sender, MouseButtonEventArgs e)
        {
            if (_cbKmTarget.SelectedItem == null) return;
            Point p = e.GetPosition(_kmCanvas);
            float nx = (float)Math.Max(0.0, Math.Min(1.0, p.X / _kmCanvas.Width));
            float ny = (float)Math.Max(0.0, Math.Min(1.0, p.Y / _kmCanvas.Height));
            string sel = _cbKmTarget.SelectedItem.ToString();

            if (sel == "AIM (Camara)") { _kmAimX = nx; _kmAimY = ny; }
            else if (sel == "WASD (Joystick)") { _kmJoyX = nx; _kmJoyY = ny; }
            else if (sel == "CLICK IZQ (Disparo)") { _kmFireX = nx; _kmFireY = ny; }
            else if (sel == "CLICK DER (Mira)") { _kmScopeX = nx; _kmScopeY = ny; }
            else if (sel == "BOTON LATERAL X1 (Atras)") { _kmX1X = nx; _kmX1Y = ny; _kmHasX1 = true; }
            else if (sel == "BOTON LATERAL X2 (Adelante)") { _kmX2X = nx; _kmX2Y = ny; _kmHasX2 = true; }
            else if (sel == "RUEDA ARRIBA (Wheel Up)") { _kmWheelUpX = nx; _kmWheelUpY = ny; _kmHasWheelUp = true; }
            else if (sel == "RUEDA ABAJO (Wheel Down)") { _kmWheelDownX = nx; _kmWheelDownY = ny; _kmHasWheelDown = true; }
            else _kmKeys[sel] = new Point(nx, ny);

            RedrawKeymapperCanvas();
        }

        private void DrawKmPin(string label, double nx, double ny, string brushKey, double ringRadiusNorm)
        {
            double px = nx * _kmCanvas.Width;
            double py = ny * _kmCanvas.Height;
            if (ringRadiusNorm > 0)
            {
                double rx = ringRadiusNorm * _kmCanvas.Width;
                double ry = ringRadiusNorm * _kmCanvas.Height;
                var ring = new System.Windows.Shapes.Ellipse
                {
                    Width = rx * 2,
                    Height = ry * 2,
                    StrokeThickness = 1.5,
                    StrokeDashArray = new DoubleCollection(new double[] { 3, 2 }),
                    IsHitTestVisible = false
                };
                ring.SetResourceReference(System.Windows.Shapes.Ellipse.StrokeProperty, brushKey);
                Canvas.SetLeft(ring, px - rx);
                Canvas.SetTop(ring, py - ry);
                _kmCanvas.Children.Add(ring);
            }

            var tag = new Border
            {
                Padding = new Thickness(5, 2, 5, 2),
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1.5),
                IsHitTestVisible = false
            };
            tag.SetResourceReference(Border.BackgroundProperty, "BgMainBrush");
            tag.SetResourceReference(Border.BorderBrushProperty, brushKey);
            var tb = new TextBlock { Text = label, FontSize = 9.5, FontWeight = FontWeights.Bold };
            tb.SetResourceReference(TextBlock.ForegroundProperty, brushKey);
            tag.Child = tb;
            tag.Measure(new Size(120, 40));
            Canvas.SetLeft(tag, px - tag.DesiredSize.Width / 2.0);
            Canvas.SetTop(tag, py - tag.DesiredSize.Height / 2.0);
            _kmCanvas.Children.Add(tag);
        }

        private void RedrawKeymapperCanvas()
        {
            if (_kmCanvas == null) return;
            _kmCanvas.Children.Clear();
            DrawKmPin("AIM", _kmAimX, _kmAimY, "AccentSecondaryBrush", 0);
            DrawKmPin("WASD", _kmJoyX, _kmJoyY, "AccentPrimaryBrush", _kmRadius);
            DrawKmPin("L-CLK", _kmFireX, _kmFireY, "AccentAlertBrush", 0);
            DrawKmPin("R-CLK", _kmScopeX, _kmScopeY, "AccentAlertBrush", 0);
            if (_kmHasX1) DrawKmPin("M-X1", _kmX1X, _kmX1Y, "AccentSecondaryBrush", 0);
            if (_kmHasX2) DrawKmPin("M-X2", _kmX2X, _kmX2Y, "AccentSecondaryBrush", 0);
            if (_kmHasWheelUp) DrawKmPin("WHL+", _kmWheelUpX, _kmWheelUpY, "AccentSecondaryBrush", 0);
            if (_kmHasWheelDown) DrawKmPin("WHL-", _kmWheelDownX, _kmWheelDownY, "AccentSecondaryBrush", 0);
            foreach (var kv in _kmKeys)
            {
                DrawKmPin(kv.Key, kv.Value.X, kv.Value.Y, "TextPrimaryBrush", 0);
            }
        }

        private UIElement BuildToolsTerminalTab()
        {
            var root = new StackPanel();

            // Connection & Pairing Center card
            var spConn = new StackPanel();
            var connBtns = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            connBtns.Children.Add(MakeToolBtn(I18n.T("Preparar Wi-Fi desde USB (Auto-IP)", "Prepare Wi-Fi from USB (Auto-IP)"), async delegate
            {
                if (string.IsNullOrEmpty(_activeUsbSerial))
                {
                    AppendLog("[WI-FI] Necesitas USB ONLINE para activar TCP/IP automaticamente (o usa 'Emparejar Wi-Fi' abajo sin cable).");
                    return;
                }
                _isBusyAdb = true;
                try
                {
                    AppendLog("[WI-FI] Detectando IP Wi-Fi y abriendo puerto 5555 en " + _activeUsbSerial + "...");
                    string res = await _adb.EnableTcpipFromUsbAsync(_activeUsbSerial);
                    AppendLog("[WI-FI] " + res);
                    Match mIp = Regex.Match(res, @"IP=(\d{1,3}(?:\.\d{1,3}){3}):5555");
                    if (mIp.Success)
                    {
                        _txtWifiIp.Text = mIp.Groups[1].Value;
                        _cbLinkMode.SelectedIndex = 1;
                        AppendLog("[WI-FI] Listo: IP fijada en " + _txtWifiIp.Text + ". Ya puedes desconectar el cable si conecto.");
                    }
                }
                finally { _isBusyAdb = false; }
                RefreshDeviceStatusAsync();
            }));
            connBtns.Children.Add(MakeToolBtn(I18n.T("Conectar IP actual", "Connect current IP"), async delegate
            {
                string ip = _txtWifiIp.Text.Trim();
                if (string.IsNullOrEmpty(ip))
                {
                    AppendLog("[WI-FI] Escribe primero una IP (ej. 192.168.1.50 o 192.168.1.50:PUERTO) en la barra superior.");
                    return;
                }
                _isBusyAdb = true;
                try
                {
                    AppendLog("[WI-FI] Conectando ADB a " + ip + "...");
                    string res = await _adb.ConnectWifiAsync(ip);
                    AppendLog("[WI-FI] " + (string.IsNullOrEmpty(res) ? "Sin respuesta" : res.Trim()));
                }
                finally { _isBusyAdb = false; }
                RefreshDeviceStatusAsync();
            }));
            connBtns.Children.Add(MakeToolBtn(I18n.T("Solo USB (Desconectar Wi-Fi)", "USB Only (Disconnect Wi-Fi)"), async delegate
            {
                _isBusyAdb = true;
                try
                {
                    await _adb.DisconnectAllAsync();
                    _cbLinkMode.SelectedIndex = 0;
                    AppendLog("[ENLACE] Sesiones Wi-Fi cerradas. Modo cambiado a USB (-d).");
                }
                finally { _isBusyAdb = false; }
                RefreshDeviceStatusAsync();
            }));
            connBtns.Children.Add(MakeToolBtn(I18n.T("Diagnostico ADB", "ADB Diagnostic"), async delegate { await RunAdbDiagnosticAsync(); }));
            spConn.Children.Add(connBtns);

            var pairRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            pairRow.Children.Add(new TextBlock { Text = "Android 11-16 Sin Cable (Depuracion inalambrica):", VerticalAlignment = VerticalAlignment.Center, FontSize = 11, Margin = new Thickness(0, 0, 6, 0) });
            _txtPairIpPort = new TextBox { Width = 148, Height = 28, FontSize = 11, Margin = new Thickness(0, 0, 5, 0), ToolTip = "IP:Puerto mostrado en 'Emparejar con codigo' (ej. 192.168.1.50:37123)" };
            pairRow.Children.Add(_txtPairIpPort);
            _txtPairCode = new TextBox { Width = 78, Height = 28, FontSize = 11, Margin = new Thickness(0, 0, 5, 0), ToolTip = "Codigo Wi-Fi de 6 digitos" };
            pairRow.Children.Add(_txtPairCode);
            pairRow.Children.Add(MakeSmallBtn("Emparejar (adb pair)", async delegate
            {
                _isBusyAdb = true;
                try
                {
                    AppendLog("[PAIR] Emparejando con " + _txtPairIpPort.Text.Trim() + "...");
                    string res = await _adb.PairWifiAsync(_txtPairIpPort.Text, _txtPairCode.Text);
                    AppendLog("[PAIR] " + (string.IsNullOrEmpty(res) ? "Sin respuesta" : res.Trim()));
                }
                finally { _isBusyAdb = false; }
                RefreshDeviceStatusAsync();
            }));
            pairRow.Children.Add(MakeSmallBtn(I18n.T("Emparejar con QR", "Pair via QR"), delegate { ShowQrPairingDialog(); }));
            spConn.Children.Add(pairRow);
            root.Children.Add(MakeSectionCard(I18n.T("CENTRO DE ENLACE Y EMPAREJAMIENTO (USB / WI-FI)", "LINK & PAIRING CENTER (USB / WI-FI)"), spConn,
                I18n.T("Conexion USB y Wi-Fi sin Cable", "USB & Wireless Connection"),
                I18n.T("• Preparar Wi-Fi desde USB: Con el cable conectado, detecta la IP del telefono, abre el puerto 5555 y conecta Wi-Fi.\n• Emparejar (adb pair): En Android 11-16 permite conectar por Wi-Fi usando el codigo de 'Depuracion inalambrica' sin usar cable.\n• Diagnostico ADB: Muestra dispositivos activos y si otra app esta usando el puerto 5037.",
                "• Prepare Wi-Fi from USB: Detects phone IP, opens port 5555 and connects Wi-Fi.\n• Pair (adb pair): Pairs Android 11-16 wirelessly via pairing code.\n• ADB Diagnostic: Shows attached devices and port conflicts.")));

            // CyberLink Companion App card
            var spComp = new StackPanel();
            var compTop = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            _chkCompanionEnabled = new CheckBox
            {
                Content = I18n.T("Activar receptor para App Android CyberLink (Wi-Fi / USB remoto)", "Enable CyberLink Android Companion receiver (Wi-Fi / USB remote)"),
                IsChecked = (_config != null && _config.CompanionEnabled),
                Margin = new Thickness(0)
            };
            _chkCompanionEnabled.Checked += delegate
            {
                if (_config != null) { _config.CompanionEnabled = true; SaveConfig(); }
                InitAndStartCompanionServer();
            };
            _chkCompanionEnabled.Unchecked += delegate
            {
                if (_config != null) { _config.CompanionEnabled = false; SaveConfig(); }
                if (_companion != null) _companion.Stop();
                UpdateCompanionInfoText();
            };
            compTop.Children.Add(_chkCompanionEnabled);
            compTop.Children.Add(MakeHelpBtn(I18n.T("App Companera CyberLink", "CyberLink Companion App"), I18n.T("Permite conectar desde CyberLink.apk en cualquier Android para decidir en 1 toque si transmites por USB o Wi-Fi y elegir perfil, protegido por PIN de 6 digitos y deteccion mDNS automatica.", "Lets CyberLink.apk on any Android phone switch USB/Wi-Fi and launch/stop profiles remotely, protected by a 6-digit PIN and mDNS auto-detection.")));
            spComp.Children.Add(compTop);

            _txtCompanionInfo = new TextBlock
            {
                Text = "Estado: --",
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 8)
            };
            _txtCompanionInfo.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
            spComp.Children.Add(_txtCompanionInfo);

            var compBtns = new WrapPanel();
            compBtns.Children.Add(MakeToolBtn(I18n.T("Nuevo PIN", "New PIN"), delegate
            {
                _config.CompanionPin = GeneratePin6();
                SaveConfig();
                UpdateCompanionInfoText();
                AppendLog("[CYBERLINK] Nuevo PIN generado: " + _config.CompanionPin);
            }));
            compBtns.Children.Add(MakeToolBtn(I18n.T("Instalar CyberLink.apk en Telefono", "Install CyberLink.apk on Phone"), async delegate
            {
                string t = GetTargetSerialForAdb();
                string apk = Path.Combine(_baseDir, "CyberLink.apk");
                if (string.IsNullOrEmpty(t)) { AppendLog("[CYBERLINK] Conecta tu telefono por USB primero para instalar CyberLink.apk."); return; }
                if (!File.Exists(apk)) { AppendLog("[CYBERLINK] No se encontro CyberLink.apk en " + _baseDir); return; }
                AppendLog("[CYBERLINK] Instalando CyberLink.apk en " + t + "...");
                string res = await _adb.InstallApkOrPushFileAsync(t, apk);
                AppendLog("[CYBERLINK] " + (string.IsNullOrEmpty(res) ? "Instalado." : res.Trim()));
            }));
            compBtns.Children.Add(MakeToolBtn(I18n.T("Permitir en Firewall Windows", "Allow in Windows Firewall"), delegate
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c netsh advfirewall firewall delete rule name=\"CyberScrcpy CyberLink\" >nul 2>&1 & netsh advfirewall firewall add rule name=\"CyberScrcpy CyberLink\" dir=in action=allow protocol=TCP localport=" + _config.CompanionPort + " & netsh advfirewall firewall add rule name=\"CyberScrcpy CyberLink UDP\" dir=in action=allow protocol=UDP localport=" + CompanionServer.DiscoveryUdpPort,
                        Verb = "runas",
                        UseShellExecute = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    Process.Start(psi);
                    AppendLog("[CYBERLINK] Solicitada regla de Firewall Windows para TCP " + _config.CompanionPort + " y UDP " + CompanionServer.DiscoveryUdpPort);
                }
                catch (Exception ex) { AppendLog("[CYBERLINK] Firewall cancelado o error: " + ex.Message); }
            }));
            spComp.Children.Add(compBtns);
            root.Children.Add(MakeSectionCard("APP COMPANERA CYBERLINK (TELEFONO -> PC)", spComp));

            // Tools card
            var spTools = new WrapPanel();
            spTools.Children.Add(MakeToolBtn("Activar Barra Escritorio (sin ventanas flotantes)", async delegate
            {
                string t = GetTargetSerialForAdb();
                if (string.IsNullOrEmpty(t)) { AppendLog("[ADB] Conecta un dispositivo."); return; }
                await _adb.EnableCleanDesktopTaskbarAsync(t);
                AppendLog("[ADB] Barra de escritorio activada en " + t + " (sin aviso de ventanas flotantes).");
                RefreshDeviceStatusAsync();
            }));
            spTools.Children.Add(MakeToolBtn("Restaurar Ajustes Pantalla del Telefono", async delegate
            {
                string t = GetTargetSerialForAdb();
                if (string.IsNullOrEmpty(t)) { AppendLog("[ADB] Conecta un dispositivo."); return; }
                await _adb.ResetDesktopSettingsToCleanAsync(t);
                _config.PendingDesktopRestore = new DesktopSnapshot();
                SaveConfig();
                AppendLog("[ADB] Ajustes de pantalla secundaria restaurados a valores limpios en " + t);
                RefreshDeviceStatusAsync();
            }));
            spTools.Children.Add(MakeToolBtn("Captura PNG a PC", async delegate
            {
                string t = GetTargetSerialForAdb();
                if (string.IsNullOrEmpty(t)) { AppendLog("[ADB] Conecta un dispositivo."); return; }
                string dir = Path.Combine(_baseDir, "Capturas");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "Captura_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                AppendLog("[ADB] Tomando captura...");
                string res = await _adb.CaptureScreenshotAsync(t, file);
                if (res == "OK") AppendLog("[CAPTURA] Guardada en: " + file);
                else AppendLog("[CAPTURA] " + res);
            }));
            spTools.Children.Add(MakeToolBtn("Enviar APK / Archivo...", async delegate
            {
                string t = GetTargetSerialForAdb();
                if (string.IsNullOrEmpty(t)) { AppendLog("[ADB] Conecta un dispositivo."); return; }
                var dlg = new Microsoft.Win32.OpenFileDialog { Title = "Selecciona APK para instalar o archivo para enviar a Descargas" };
                if (dlg.ShowDialog() == true)
                {
                    await HandleFileSendAsync(t, dlg.FileName);
                }
            }));
            spTools.Children.Add(MakeToolBtn("Abrir carpeta scrcpy", delegate
            {
                Process.Start("explorer.exe", _baseDir);
            }));
            root.Children.Add(MakeSectionCard("HERRAMIENTAS RAPIDAS ADB (TAMBIEN PUEDES ARRASTRAR UN .APK AQUI)", spTools));

            // Shortcuts card
            var shortcutsTxt = new TextBlock
            {
                Text = "Alt+F: Pantalla completa   |   Alt+O: Apagar pantalla fisica   |   Alt+Shift+O: Encender pantalla   |   Alt+I: Mostrar/Ocultar FPS\n" +
                       "Alt Izq / Win: Liberar raton en modo UHID   |   Alt+K: Ajustes teclado fisico   |   Alt+W: Ajustar bordes   |   Alt+G: Tamano 1:1",
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap
            };
            root.Children.Add(MakeSectionCard("ATAJOS UTILES DENTRO DE SCRCPY", shortcutsTxt));

            // Command & Terminal card
            var spTerm = new StackPanel();
            _txtCmdPreview = new TextBox
            {
                IsReadOnly = true,
                Height = 32,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                Margin = new Thickness(0, 0, 0, 6)
            };
            spTerm.Children.Add(_txtCmdPreview);

            var termBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            termBtns.Children.Add(MakeSmallBtn("Copiar Comando", delegate
            {
                Clipboard.SetText(_txtCmdPreview.Text);
                AppendLog("[INFO] Comando copiado al portapapeles.");
            }));
            termBtns.Children.Add(MakeSmallBtn("Exportar como .bat", delegate
            {
                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    InitialDirectory = _baseDir,
                    Filter = "Archivo Batch (*.bat)|*.bat",
                    FileName = "Perfil_Personalizado_CyberScrcpy.bat"
                };
                if (dlg.ShowDialog() == true)
                {
                    var opt = ReadOptionsFromUi();
                    string rec;
                    string args = opt.BuildArguments(_baseDir, 0, out rec);
                    string prio = opt.CpuPriority == "High" ? "/HIGH" : (opt.CpuPriority == "AboveNormal" ? "/ABOVENORMAL" : "/NORMAL");
                    string bat = "@echo off\r\ncd /d \"%~dp0\"\r\nstart \"\" /B /WAIT " + prio + " scrcpy.exe " + args + " --pause-on-exit=if-error\r\n";
                    File.WriteAllText(dlg.FileName, bat, Encoding.ASCII);
                    AppendLog("[EXPORT] Guardado: " + dlg.FileName);
                }
            }));
            termBtns.Children.Add(MakeSmallBtn("Limpiar Log", delegate { _txtTerminalLog.Clear(); }));
            spTerm.Children.Add(termBtns);

            _txtTerminalLog = new TextBox
            {
                IsReadOnly = true,
                Height = 145,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                AcceptsReturn = true,
                VerticalContentAlignment = VerticalAlignment.Top
            };
            spTerm.Children.Add(_txtTerminalLog);

            root.Children.Add(MakeSectionCard("TERMINAL CYBERPUNK EN VIVO (COMANDO Y LOGS FPS)", spTerm));
            return root;
        }

        private Button MakeToolBtn(string text, RoutedEventHandler onClick)
        {
            var b = new Button
            {
                Content = text,
                Height = 30,
                Padding = new Thickness(10, 4, 10, 4),
                FontSize = 11,
                Margin = new Thickness(0, 0, 6, 6)
            };
            b.Style = (Style)Application.Current.Resources["CyberButton"];
            b.Click += onClick;
            return b;
        }

        private UIElement BuildFooterBar()
        {
            var bd = new Border
            {
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(14, 7, 14, 7)
            };
            bd.SetResourceReference(Border.BackgroundProperty, "BgHeaderGradBrush");
            bd.SetResourceReference(Border.BorderBrushProperty, "BorderGradBrush");

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var topLine = new StackPanel { Orientation = Orientation.Horizontal };
            _txtLiveFps = new TextBlock
            {
                Text = I18n.T("FPS EN VIVO: --", "LIVE FPS: --"),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 12, 0)
            };
            _txtLiveFps.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
            topLine.Children.Add(_txtLiveFps);

            _txtBottomSummary = new TextBlock { Text = "", FontSize = 11.5 };
            _txtBottomSummary.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            topLine.Children.Add(_txtBottomSummary);
            left.Children.Add(topLine);

            Grid.SetColumn(left, 0);
            grid.Children.Add(left);

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _btnTest5s = new Button
            {
                Content = I18n.T("PROBAR 5s", "TEST 5s"),
                Height = 36,
                Padding = new Thickness(14, 4, 14, 4),
                FontSize = 12,
                Margin = new Thickness(0, 0, 8, 0)
            };
            _btnTest5s.Style = (Style)Application.Current.Resources["CyberButton"];
            _btnTest5s.Click += delegate { LaunchScrcpyAsync(5); };
            right.Children.Add(_btnTest5s);

            _btnStop = new Button
            {
                Content = I18n.T("DETENER", "STOP"),
                Height = 36,
                Padding = new Thickness(14, 4, 14, 4),
                FontSize = 12,
                Margin = new Thickness(0, 0, 8, 0),
                IsEnabled = false
            };
            _btnStop.Style = (Style)Application.Current.Resources["CyberAlertButton"];
            _btnStop.Click += delegate { StopActiveScrcpy(); };
            right.Children.Add(_btnStop);

            _btnLaunch = new Button
            {
                Content = I18n.T("TRANSMITIR", "START"),
                Height = 36,
                Padding = new Thickness(24, 4, 24, 4),
                FontSize = 13
            };
            _btnLaunch.Style = (Style)Application.Current.Resources["CyberPrimaryButton"];
            _btnLaunch.Click += delegate { LaunchScrcpyAsync(0); };
            right.Children.Add(_btnLaunch);

            Grid.SetColumn(right, 1);
            grid.Children.Add(right);

            bd.Child = grid;
            return bd;
        }

        private void ApplySelectedTheme(string themeName)
        {
            CyberTheme selected = _themes[0];
            for (int i = 0; i < _themes.Count; i++)
            {
                if (_themes[i].Name == themeName)
                {
                    selected = _themes[i];
                    break;
                }
            }
            ThemeEngine.ApplyTheme(Application.Current.Resources, selected);
            if (_cbTheme != null && (_cbTheme.SelectedItem == null || _cbTheme.SelectedItem.ToString() != selected.Name))
            {
                _cbTheme.SelectedItem = selected.Name;
            }
        }

        private string BuildProfileSummary(LaunchOptions opt)
        {
            if (opt.CameraMode) return "Cam " + (opt.CameraId == "1" ? "Frontal" : "Trasera") + " " + opt.CameraSize + " • " + opt.CameraFps + "fps";
            string m = opt.IsVirtualDisplayMode() ? "Escritorio" : "Espejo";
            string f = opt.MaxFps == 0 ? "Max" : opt.MaxFps + "fps";
            string rf = opt.RenderFit == "stretched" ? "Stretch" : (opt.RenderFit == "ambient" ? "Ambilight" : opt.RenderFit);
            return m + " • " + opt.ResolutionMode + " • " + f + " • " + rf;
        }

        private void UpdateProfileActionButtonState(ScrcpyProfile p)
        {
            if (_btnDeleteProfile == null || p == null) return;
            if (p.IsBuiltIn)
            {
                bool hasOv = (_config.BuiltInOverrides != null && _config.BuiltInOverrides.ContainsKey(p.Name));
                _btnDeleteProfile.Content = I18n.T("De Fabrica", "Default");
                _btnDeleteProfile.IsEnabled = hasOv;
                _btnDeleteProfile.ToolTip = hasOv ? I18n.T("Devuelve este Modo Base a sus valores originales de fabrica", "Reset this preset to factory defaults") : I18n.T("Este Modo Base ya tiene sus valores originales", "This preset already uses defaults");
            }
            else
            {
                _btnDeleteProfile.Content = I18n.T("Borrar", "Delete");
                _btnDeleteProfile.IsEnabled = true;
                _btnDeleteProfile.ToolTip = I18n.T("Elimina este perfil personalizado", "Delete this custom profile");
            }
        }

        private void RefreshProfilesList(string selectName)
        {
            _allProfiles = ScrcpyProfile.GetBuiltInProfiles();
            for (int i = 0; i < _allProfiles.Count; i++)
            {
                var bp = _allProfiles[i];
                if (_config.BuiltInOverrides != null && _config.BuiltInOverrides.ContainsKey(bp.Name))
                {
                    var ov = _config.BuiltInOverrides[bp.Name];
                    if (ov != null)
                    {
                        bp.Options = ov.Clone();
                        bp.Summary = BuildProfileSummary(bp.Options);
                    }
                }
            }
            if (_config.CustomProfiles != null)
            {
                for (int i = 0; i < _config.CustomProfiles.Count; i++)
                {
                    _allProfiles.Add(_config.CustomProfiles[i]);
                }
            }

            _isLoadingUi = true;
            _lbProfiles.Items.Clear();
            int matchIdx = -1;
            for (int i = 0; i < _allProfiles.Count; i++)
            {
                var p = _allProfiles[i];
                bool isOv = (p.IsBuiltIn && _config.BuiltInOverrides != null && _config.BuiltInOverrides.ContainsKey(p.Name));
                var item = new ListBoxItem
                {
                    Tag = p
                };

                var sp = new StackPanel();
                var top = new StackPanel { Orientation = Orientation.Horizontal };
                string catLabel = I18n.DisplayCategory(p.Category);
                if (isOv) catLabel = catLabel + (I18n.IsEnglish ? " • EDITED" : " • EDITADO");
                var cat = new TextBlock
                {
                    Text = "[" + catLabel + "] ",
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold
                };
                cat.SetResourceReference(TextBlock.ForegroundProperty, (p.IsBuiltIn && !isOv) ? "AccentSecondaryBrush" : "AccentPrimaryBrush");
                top.Children.Add(cat);

                var nameTb = new TextBlock { Text = I18n.DisplayProfileName(p.Name), FontSize = 11.5, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
                top.Children.Add(nameTb);
                sp.Children.Add(top);

                var sumTb = new TextBlock { Text = I18n.DisplayProfileSummary(p.Name, p.Summary), FontSize = 10, TextTrimming = TextTrimming.CharacterEllipsis };
                sumTb.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
                sp.Children.Add(sumTb);

                item.Content = sp;
                _lbProfiles.Items.Add(item);
                if (p.Name == selectName) matchIdx = i;
            }
            if (matchIdx < 0 && _allProfiles.Count > 0) matchIdx = 0;
            if (matchIdx >= 0)
            {
                _lbProfiles.SelectedIndex = matchIdx;
                _selectedProfileObj = _allProfiles[matchIdx];
                UpdateProfileActionButtonState(_selectedProfileObj);
            }
            _isLoadingUi = false;
        }

        private void PopulateResolutionChoices(bool isVirtual, string selectKey)
        {
            if (_cbResolution == null) return;
            _cbResolution.Items.Clear();
            if (isVirtual)
            {
                _cbResolution.Items.Add(new ComboBoxItem { Content = I18n.T("1920x1080 Full HD (16:9 Nitido)", "1920x1080 Full HD (16:9 Sharp)"), Tag = "v1920" });
                _cbResolution.Items.Add(new ComboBoxItem { Content = I18n.T("1366x768 (16:9 Max Monitor)", "1366x768 (16:9 Laptop Screen)"), Tag = "v1366" });
                _cbResolution.Items.Add(new ComboBoxItem { Content = I18n.T("1280x720 HD (16:9 Ligero / Wi-Fi)", "1280x720 HD (16:9 Light / Wi-Fi)"), Tag = "v1280" });
            }
            else
            {
                _cbResolution.Items.Add(new ComboBoxItem { Content = I18n.T("1080p Full HD (max 2400)", "1080p Full HD (max 2400)"), Tag = "2400" });
                _cbResolution.Items.Add(new ComboBoxItem { Content = I18n.T("1920 Ancho (max 1920)", "1920 Wide (max 1920)"), Tag = "1920" });
                _cbResolution.Items.Add(new ComboBoxItem { Content = I18n.T("720p Monitor (max 1600 - Recomendado)", "720p Monitor (max 1600 - Recommended)"), Tag = "1600" });
                _cbResolution.Items.Add(new ComboBoxItem { Content = I18n.T("Equilibrado (max 1280)", "Balanced (max 1280)"), Tag = "1280" });
                _cbResolution.Items.Add(new ComboBoxItem { Content = I18n.T("Ligero (max 1080)", "Light (max 1080)"), Tag = "1080" });
                _cbResolution.Items.Add(new ComboBoxItem { Content = I18n.T("Nativa del Telefono (Max detalle)", "Phone Native (Max detail)"), Tag = "native" });
            }

            int pick = 0;
            for (int i = 0; i < _cbResolution.Items.Count; i++)
            {
                var ci = _cbResolution.Items[i] as ComboBoxItem;
                if (ci != null && ci.Tag != null && ci.Tag.ToString() == selectKey)
                {
                    pick = i;
                    break;
                }
            }
            if (isVirtual && pick == 0 && selectKey != "v1920" && selectKey != "1920" && selectKey != "2400")
            {
                pick = (selectKey == "v1366") ? 1 : 0;
            }
            else if (!isVirtual && pick == 0 && selectKey != "2400")
            {
                pick = 2; // 1600 default mirror
            }
            _cbResolution.SelectedIndex = pick;
        }

        private string GetSelectedResolutionTag()
        {
            if (_cbResolution == null) return "1600";
            var ci = _cbResolution.SelectedItem as ComboBoxItem;
            if (ci != null && ci.Tag != null) return ci.Tag.ToString();
            return (_cbDisplayMode != null && _cbDisplayMode.SelectedIndex == 1) ? "v1920" : "1600";
        }

        private void OnProfileSelected(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoadingUi) return;
            var item = _lbProfiles.SelectedItem as ListBoxItem;
            if (item == null) return;
            var p = item.Tag as ScrcpyProfile;
            if (p == null) return;

            ApplyProfileWithLinkLock(p);
        }

        private void ApplyProfileWithLinkLock(ScrcpyProfile p)
        {
            _selectedProfileObj = p;
            _config.LastProfileName = p.Name;
            UpdateProfileActionButtonState(p);
            int prevLink = _cbLinkMode != null ? _cbLinkMode.SelectedIndex : 0;
            string prevIp = _txtWifiIp != null ? _txtWifiIp.Text : "";
            LoadOptionsToUi(p.Options);
            if (_txtWifiIp != null && string.IsNullOrEmpty(_txtWifiIp.Text.Trim()))
            {
                string fallbackIp = !string.IsNullOrEmpty(prevIp) ? prevIp.Trim() : (!string.IsNullOrEmpty(_activeWifiSerial) ? _activeWifiSerial : "");
                if (!string.IsNullOrEmpty(fallbackIp))
                {
                    _isLoadingUi = true;
                    _txtWifiIp.Text = fallbackIp;
                    _isLoadingUi = false;
                }
            }
            if (_chkLockLink != null && _chkLockLink.IsChecked == true)
            {
                _isLoadingUi = true;
                _cbLinkMode.SelectedIndex = prevLink;
                _txtWifiIp.Text = prevIp;
                _txtWifiIp.IsEnabled = (prevLink == 1);
                _isLoadingUi = false;
            }
            UpdateCommandPreview();
        }

        private void OnSaveToCurrentProfile(object sender, RoutedEventArgs e)
        {
            if (_selectedProfileObj == null) return;
            var opt = ReadOptionsFromUi();
            if (_selectedProfileObj.IsBuiltIn)
            {
                if (_config.BuiltInOverrides == null) _config.BuiltInOverrides = new Dictionary<string, LaunchOptions>();
                _config.BuiltInOverrides[_selectedProfileObj.Name] = opt;
                AppendLog("[PERFIL] Cambios guardados en Modo Base: " + _selectedProfileObj.Name);
            }
            else
            {
                _selectedProfileObj.Options = opt;
                _selectedProfileObj.Summary = BuildProfileSummary(opt);
                AppendLog("[PERFIL] Cambios guardados en perfil: " + _selectedProfileObj.Name);
            }
            SaveConfig();
            RefreshProfilesList(_selectedProfileObj.Name);
            UpdateCommandPreview();
        }

        private void OnSaveCustomProfile(object sender, RoutedEventArgs e)
        {
            string name = _txtNewProfileName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                AppendLog("[PERFIL] Escribe un nombre para crear un perfil nuevo (o usa 'Guardar aqui' arriba).");
                return;
            }

            var opt = ReadOptionsFromUi();
            string sum = BuildProfileSummary(opt);

            ScrcpyProfile existing = null;
            for (int i = 0; i < _config.CustomProfiles.Count; i++)
            {
                if (_config.CustomProfiles[i].Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    existing = _config.CustomProfiles[i];
                    break;
                }
            }

            if (existing != null)
            {
                existing.Options = opt;
                existing.Summary = sum;
            }
            else
            {
                _config.CustomProfiles.Add(new ScrcpyProfile
                {
                    Name = name,
                    Category = "PROPIO",
                    Summary = sum,
                    IsBuiltIn = false,
                    Options = opt
                });
            }

            _txtNewProfileName.Text = "";
            SaveConfig();
            RefreshProfilesList(name);
            UpdateCommandPreview();
            AppendLog("[PERFIL] Guardado como perfil nuevo: " + name);
        }

        private void OnDeleteOrResetFactoryProfile(object sender, RoutedEventArgs e)
        {
            var item = _lbProfiles.SelectedItem as ListBoxItem;
            if (item == null) return;
            var p = item.Tag as ScrcpyProfile;
            if (p == null) return;

            if (p.IsBuiltIn)
            {
                if (_config.BuiltInOverrides != null && _config.BuiltInOverrides.ContainsKey(p.Name))
                {
                    _config.BuiltInOverrides.Remove(p.Name);
                    SaveConfig();
                    RefreshProfilesList(p.Name);
                    if (_selectedProfileObj != null) ApplyProfileWithLinkLock(_selectedProfileObj);
                    AppendLog("[PERFIL] Restaurado a valores de fabrica: " + p.Name);
                }
                return;
            }

            _config.CustomProfiles.Remove(p);
            SaveConfig();
            RefreshProfilesList("1. Juegos (Max Fluidez)");
            if (_selectedProfileObj != null) ApplyProfileWithLinkLock(_selectedProfileObj);
            AppendLog("[PERFIL] Eliminado: " + p.Name);
        }

        private void LoadOptionsToUi(LaunchOptions o)
        {
            if (o == null) o = new LaunchOptions();
            _isLoadingUi = true;

            _cbLinkMode.SelectedIndex = o.LinkMode == "wifi" ? 1 : (o.LinkMode == "tcpip_setup" ? 2 : 0);
            _txtWifiIp.Text = o.WifiIp ?? "";
            _txtWifiIp.IsEnabled = (o.LinkMode == "wifi");

            _cbCodec.SelectedIndex = o.VideoCodec == "h265" ? 1 : 0;
            if (_cbEncoder != null)
            {
                string enc = string.IsNullOrEmpty(o.VideoEncoder) ? "" : o.VideoEncoder.Trim();
                if (string.IsNullOrEmpty(enc)) _cbEncoder.SelectedIndex = 0;
                else
                {
                    if (!_cbEncoder.Items.Contains(enc)) _cbEncoder.Items.Add(enc);
                    _cbEncoder.SelectedItem = enc;
                }
            }
            if (_cbTargetDevice != null && !string.IsNullOrEmpty(o.TargetSerial))
            {
                if (_cbTargetDevice.Items.Contains(o.TargetSerial)) _cbTargetDevice.SelectedItem = o.TargetSerial;
            }
            bool isVirt = o.IsVirtualDisplayMode();
            _cbDisplayMode.SelectedIndex = isVirt ? 1 : 0;
            PopulateResolutionChoices(isVirt, string.IsNullOrEmpty(o.ResolutionMode) ? (isVirt ? "v1920" : "1600") : o.ResolutionMode);

            _slDpi.Value = o.VirtualDpi >= 120 && o.VirtualDpi <= 240 ? o.VirtualDpi : 180;
            _txtDpiVal.Text = ((int)_slDpi.Value) + " dpi";
            _slDpi.IsEnabled = isVirt;

            _slBitrate.Value = o.BitrateMbps >= 2 && o.BitrateMbps <= 24 ? o.BitrateMbps : 12;
            _txtBitrateVal.Text = ((int)_slBitrate.Value) + " Mbps";

            if (o.MaxFps == 30) _cbFps.SelectedIndex = 0;
            else if (o.MaxFps == 45) _cbFps.SelectedIndex = 1;
            else if (o.MaxFps == 50) _cbFps.SelectedIndex = 2;
            else if (o.MaxFps == 60) _cbFps.SelectedIndex = 3;
            else if (o.MaxFps == 90) _cbFps.SelectedIndex = 4;
            else if (o.MaxFps == 120) _cbFps.SelectedIndex = 5;
            else _cbFps.SelectedIndex = 6;

            _cbHwdec.SelectedIndex = o.HwdecMode == "d3d11va" ? 1 : (o.HwdecMode == "disabled" ? 2 : 0);
            _cbRender.SelectedIndex = o.RenderDriver == "opengl" ? 1 : (o.RenderDriver == "direct3d" ? 2 : 0);
            if (o.RenderFit == "stretched") _cbRenderFit.SelectedIndex = 0;
            else if (o.RenderFit == "ambient") _cbRenderFit.SelectedIndex = 1;
            else if (o.RenderFit == "unscaled") _cbRenderFit.SelectedIndex = 3;
            else _cbRenderFit.SelectedIndex = 2;

            if (o.VideoBufferMs == 15) _cbVideoBuffer.SelectedIndex = 1;
            else if (o.VideoBufferMs == 30) _cbVideoBuffer.SelectedIndex = 2;
            else if (o.VideoBufferMs == 50) _cbVideoBuffer.SelectedIndex = 3;
            else _cbVideoBuffer.SelectedIndex = 0;

            if (o.CpuPriority == "Normal") _cbCpuPriority.SelectedIndex = 0;
            else if (o.CpuPriority == "High") _cbCpuPriority.SelectedIndex = 2;
            else _cbCpuPriority.SelectedIndex = 1;

            if (o.CaptureOrientation == 90) _cbOrientation.SelectedIndex = 1;
            else if (o.CaptureOrientation == 180) _cbOrientation.SelectedIndex = 2;
            else if (o.CaptureOrientation == 270) _cbOrientation.SelectedIndex = 3;
            else _cbOrientation.SelectedIndex = 0;

            _chkAudio.IsChecked = o.AudioEnabled;
            _cbAudioSource.SelectedIndex = o.AudioSource == "playback" ? 1 : (o.AudioSource == "mic" ? 2 : 0);
            _chkAudioDup.IsChecked = o.AudioDup;
            if (o.AudioBufferMs <= 25) _cbAudioBuffer.SelectedIndex = 0;
            else if (o.AudioBufferMs <= 50) _cbAudioBuffer.SelectedIndex = 1;
            else if (o.AudioBufferMs <= 80) _cbAudioBuffer.SelectedIndex = 2;
            else _cbAudioBuffer.SelectedIndex = 3;
            _chkNoAudioPlayback.IsChecked = o.NoAudioPlayback;

            _cbMouseMode.SelectedIndex = o.MouseMode == "uhid" ? 1 : (o.MouseMode == "disabled" ? 2 : 0);
            _chkNoMouseHover.IsChecked = o.NoMouseHover;
            _cbKeyboardMode.SelectedIndex = o.KeyboardMode == "uhid" ? 1 : (o.KeyboardMode == "disabled" ? 2 : 0);
            _cbGamepadMode.SelectedIndex = o.GamepadMode == "uhid" ? 1 : 0;
            _cbImePolicy.SelectedIndex = o.ImePolicy == "local" ? 1 : (o.ImePolicy == "fallback" ? 2 : 0);

            _chkTurnScreenOff.IsChecked = o.TurnScreenOff;
            _chkStayAwake.IsChecked = o.StayAwake;
            _chkPowerOffClose.IsChecked = o.PowerOffOnClose;
            _chkNoPowerOn.IsChecked = o.NoPowerOn;
            _chkFullscreen.IsChecked = o.Fullscreen;
            _chkBorderless.IsChecked = o.Borderless;
            _chkAlwaysOnTop.IsChecked = o.AlwaysOnTop;
            _chkPrintFps.IsChecked = o.PrintFps;
            _chkAutoMinimize.IsChecked = o.AutoMinimize;
            _chkDisablePcScreensaver.IsChecked = o.DisablePcScreensaver;
            _chkTempDesktopTaskbar.IsChecked = o.TempDesktopTaskbar;
            _chkKeepActive.IsChecked = o.KeepActive;
            _chkFlexDisplay.IsChecked = o.FlexDisplay;
            _chkNoVdDestroyContent.IsChecked = o.NoVdDestroyContent;
            _chkNoVdSystemDecorations.IsChecked = o.NoVdSystemDecorations;

            _chkRecord.IsChecked = o.RecordEnabled;
            _cbRecordFormat.SelectedIndex = o.RecordFormat == "mkv" ? 1 : 0;

            _chkCameraMode.IsChecked = o.CameraMode;
            _cbCameraId.SelectedIndex = o.CameraId == "1" ? 1 : 0;
            _cbCameraSize.SelectedIndex = o.CameraSize == "1920x1080" ? 1 : (o.CameraSize == "native" ? 2 : 0);
            _cbCameraFps.SelectedIndex = o.CameraFps == 24 ? 1 : (o.CameraFps == 15 ? 2 : 0);

            _chkKeymapperEnabled.IsChecked = o.KeymapperEnabled;
            if (_chkKmTabToggle != null) _chkKmTabToggle.IsChecked = o.KeymapperEnabled;
            if (!string.IsNullOrEmpty(o.KeymapperProfile) && _cbKmProfile.Items.Contains(o.KeymapperProfile))
            {
                _cbKmProfile.SelectedItem = o.KeymapperProfile;
                LoadKeymapperIni(o.KeymapperProfile);
            }

            _isLoadingUi = false;
            UpdateContextUiStates();
        }

        private void UpdateContextUiStates()
        {
            if (_cbDisplayMode == null) return;
            bool isCam = (_chkCameraMode != null && _chkCameraMode.IsChecked == true);
            bool isVirt = (_cbDisplayMode.SelectedIndex == 1);
            bool audioOn = (_chkAudio != null && _chkAudio.IsChecked == true);

            _cbDisplayMode.IsEnabled = !isCam;
            if (_cbResolution != null) _cbResolution.IsEnabled = !isCam;
            if (_cbFps != null) _cbFps.IsEnabled = !isCam;
            if (_chkKeymapperEnabled != null) _chkKeymapperEnabled.IsEnabled = !isCam;
            if (_chkTurnScreenOff != null) _chkTurnScreenOff.IsEnabled = !isCam;

            if (_slDpi != null) _slDpi.IsEnabled = (!isCam && isVirt);
            if (_chkTempDesktopTaskbar != null) _chkTempDesktopTaskbar.IsEnabled = (!isCam && isVirt);
            if (_chkFlexDisplay != null) _chkFlexDisplay.IsEnabled = (!isCam && isVirt);
            if (_chkNoVdDestroyContent != null) _chkNoVdDestroyContent.IsEnabled = (!isCam && isVirt);
            if (_chkNoVdSystemDecorations != null) _chkNoVdSystemDecorations.IsEnabled = (!isCam && isVirt);
            if (_cbImePolicy != null) _cbImePolicy.IsEnabled = (!isCam && isVirt);

            if (_cbAudioSource != null) _cbAudioSource.IsEnabled = (!isCam && audioOn);
            if (_cbAudioBuffer != null) _cbAudioBuffer.IsEnabled = (!isCam && audioOn);
            if (_chkAudioDup != null) _chkAudioDup.IsEnabled = (!isCam && audioOn);
            if (_chkNoAudioPlayback != null) _chkNoAudioPlayback.IsEnabled = (!isCam && audioOn);

            if (_cbCameraId != null) _cbCameraId.IsEnabled = isCam;
            if (_cbCameraSize != null) _cbCameraSize.IsEnabled = isCam;
            if (_cbCameraFps != null) _cbCameraFps.IsEnabled = isCam;

            if (_txtModeHint != null)
            {
                if (isCam) _txtModeHint.Text = I18n.T("Modo Webcam PC activo (puedes cambiarlo eligiendo un perfil de Juegos/Diario o en Avanzado).", "PC Webcam mode active (switch by picking a preset or in Advanced).");
                else if (isVirt) _txtModeHint.Text = I18n.T("Escritorio Virtual 16:9 activo: abre una pantalla PC independiente con restauracion automatica al cerrar.", "Virtual Desktop 16:9 active: opens an independent PC screen and restores phone settings on exit.");
                else _txtModeHint.Text = I18n.T("Modo Espejo activo: en ventana normal o al maximizar / pulsar Alt+F aplicara el ajuste de franjas seleccionado.", "Mirror mode active: maximize or press Alt+F to apply your selected border/scaling mode.");
            }
        }

        private LaunchOptions ReadOptionsFromUi()
        {
            var o = new LaunchOptions();

            o.LinkMode = _cbLinkMode.SelectedIndex == 1 ? "wifi" : (_cbLinkMode.SelectedIndex == 2 ? "tcpip_setup" : "usb");
            o.WifiIp = _txtWifiIp.Text.Trim();
            if (_cbTargetDevice != null && _cbTargetDevice.SelectedIndex > 0 && _cbTargetDevice.SelectedItem != null)
            {
                string rawSel = _cbTargetDevice.SelectedItem.ToString();
                int spIdx = rawSel.IndexOf(' ');
                o.TargetSerial = spIdx > 0 ? rawSel.Substring(0, spIdx).Trim() : rawSel.Trim();
            }
            else
            {
                o.TargetSerial = "";
            }

            o.VideoCodec = _cbCodec.SelectedIndex == 1 ? "h265" : "h264";
            if (_cbEncoder != null && _cbEncoder.SelectedIndex > 0 && _cbEncoder.SelectedItem != null)
            {
                o.VideoEncoder = _cbEncoder.SelectedItem.ToString().Trim();
            }
            else
            {
                o.VideoEncoder = "";
            }
            o.DisplayMode = (_cbDisplayMode != null && _cbDisplayMode.SelectedIndex == 1) ? "virtual" : "mirror";
            o.ResolutionMode = GetSelectedResolutionTag();

            o.VirtualDpi = (int)_slDpi.Value;
            o.BitrateMbps = (int)_slBitrate.Value;

            int fpsIdx = _cbFps.SelectedIndex;
            if (fpsIdx == 0) o.MaxFps = 30;
            else if (fpsIdx == 1) o.MaxFps = 45;
            else if (fpsIdx == 2) o.MaxFps = 50;
            else if (fpsIdx == 3) o.MaxFps = 60;
            else if (fpsIdx == 4) o.MaxFps = 90;
            else if (fpsIdx == 5) o.MaxFps = 120;
            else o.MaxFps = 0;

            o.HwdecMode = _cbHwdec.SelectedIndex == 1 ? "d3d11va" : (_cbHwdec.SelectedIndex == 2 ? "disabled" : "auto");
            o.RenderDriver = _cbRender.SelectedIndex == 1 ? "opengl" : (_cbRender.SelectedIndex == 2 ? "direct3d" : "");
            int rfIdx = _cbRenderFit.SelectedIndex;
            o.RenderFit = rfIdx == 0 ? "stretched" : (rfIdx == 1 ? "ambient" : (rfIdx == 3 ? "unscaled" : "letterbox"));

            int vbIdx = _cbVideoBuffer.SelectedIndex;
            o.VideoBufferMs = vbIdx == 1 ? 15 : (vbIdx == 2 ? 30 : (vbIdx == 3 ? 50 : 0));

            int cpuIdx = _cbCpuPriority.SelectedIndex;
            o.CpuPriority = cpuIdx == 0 ? "Normal" : (cpuIdx == 2 ? "High" : "AboveNormal");

            int orIdx = _cbOrientation.SelectedIndex;
            o.CaptureOrientation = orIdx == 1 ? 90 : (orIdx == 2 ? 180 : (orIdx == 3 ? 270 : 0));

            o.AudioEnabled = (_chkAudio.IsChecked == true);
            o.AudioSource = _cbAudioSource.SelectedIndex == 1 ? "playback" : (_cbAudioSource.SelectedIndex == 2 ? "mic" : "output");
            o.AudioDup = (_chkAudioDup.IsChecked == true);
            int abIdx = _cbAudioBuffer.SelectedIndex;
            o.AudioBufferMs = abIdx == 0 ? 25 : (abIdx == 2 ? 80 : (abIdx == 3 ? 120 : 50));
            o.NoAudioPlayback = (_chkNoAudioPlayback.IsChecked == true);

            o.MouseMode = _cbMouseMode.SelectedIndex == 1 ? "uhid" : (_cbMouseMode.SelectedIndex == 2 ? "disabled" : "sdk");
            o.NoMouseHover = (_chkNoMouseHover.IsChecked == true);
            o.KeyboardMode = _cbKeyboardMode.SelectedIndex == 1 ? "uhid" : (_cbKeyboardMode.SelectedIndex == 2 ? "disabled" : "sdk");
            o.GamepadMode = _cbGamepadMode.SelectedIndex == 1 ? "uhid" : "disabled";
            o.ImePolicy = _cbImePolicy.SelectedIndex == 1 ? "local" : (_cbImePolicy.SelectedIndex == 2 ? "fallback" : "hide");

            o.TurnScreenOff = (_chkTurnScreenOff.IsChecked == true);
            o.StayAwake = (_chkStayAwake.IsChecked == true);
            o.PowerOffOnClose = (_chkPowerOffClose.IsChecked == true);
            o.NoPowerOn = (_chkNoPowerOn.IsChecked == true);
            o.Fullscreen = (_chkFullscreen.IsChecked == true);
            o.Borderless = (_chkBorderless.IsChecked == true);
            o.AlwaysOnTop = (_chkAlwaysOnTop.IsChecked == true);
            o.PrintFps = (_chkPrintFps.IsChecked == true);
            o.AutoMinimize = (_chkAutoMinimize.IsChecked == true);
            o.DisablePcScreensaver = (_chkDisablePcScreensaver.IsChecked == true);
            o.TempDesktopTaskbar = (_chkTempDesktopTaskbar.IsChecked == true);
            o.KeepActive = (_chkKeepActive.IsChecked == true);
            o.FlexDisplay = (_chkFlexDisplay.IsChecked == true);
            o.NoVdDestroyContent = (_chkNoVdDestroyContent.IsChecked == true);
            o.NoVdSystemDecorations = (_chkNoVdSystemDecorations.IsChecked == true);

            o.RecordEnabled = (_chkRecord.IsChecked == true);
            o.RecordFormat = _cbRecordFormat.SelectedIndex == 1 ? "mkv" : "mp4";

            var appItem = _cbStartApp.SelectedItem as AndroidAppItem;
            o.StartAppPackage = appItem != null ? appItem.PackageName : "";

            o.CameraMode = (_chkCameraMode.IsChecked == true);
            o.CameraId = _cbCameraId.SelectedIndex == 1 ? "1" : "0";
            o.CameraSize = _cbCameraSize.SelectedIndex == 1 ? "1920x1080" : (_cbCameraSize.SelectedIndex == 2 ? "native" : "1280x720");
            o.CameraFps = _cbCameraFps.SelectedIndex == 1 ? 24 : (_cbCameraFps.SelectedIndex == 2 ? 15 : 30);

            o.KeymapperEnabled = (_chkKeymapperEnabled != null && _chkKeymapperEnabled.IsChecked == true);
            o.KeymapperProfile = (_cbKmProfile != null && _cbKmProfile.SelectedItem != null) ? _cbKmProfile.SelectedItem.ToString() : "Default_FPS.ini";

            return o;
        }

        private void OnAnyOptionChanged()
        {
            if (_isLoadingUi) return;
            UpdateCommandPreview();
        }

        private void UpdateCommandPreview()
        {
            var o = ReadOptionsFromUi();
            string dummyRec;
            string args = o.BuildArguments(_baseDir, 0, out dummyRec);
            if (_txtCmdPreview != null)
            {
                _txtCmdPreview.Text = "scrcpy.exe " + args;
            }
            if (_txtBottomSummary != null)
            {
                if (o.CameraMode)
                {
                    _txtBottomSummary.Text = "WEBCAM • Cam " + o.CameraId + " • " + o.CameraSize + " • " + o.CameraFps + "fps • " + o.LinkMode.ToUpper();
                }
                else
                {
                    string modeTxt = o.IsVirtualDisplayMode() ? I18n.T("ESCRITORIO", "DESKTOP") : I18n.T("ESPEJO", "MIRROR");
                    string fpsTxt = o.MaxFps == 0 ? "Max" : o.MaxFps.ToString();
                    string rndTxt = string.IsNullOrEmpty(o.RenderDriver) ? "D3D11" : o.RenderDriver;
                    string profTag = "";
                    if (_selectedProfileObj != null && _selectedProfileObj.Options != null)
                    {
                        var curNorm = o.Clone();
                        var baseNorm = _selectedProfileObj.Options.Clone();
                        baseNorm.DisplayMode = baseNorm.IsVirtualDisplayMode() ? "virtual" : "mirror";
                        if (_chkLockLink != null && _chkLockLink.IsChecked == true)
                        {
                            baseNorm.LinkMode = curNorm.LinkMode;
                            baseNorm.WifiIp = curNorm.WifiIp;
                        }
                        if (_json.Serialize(curNorm) != _json.Serialize(baseNorm))
                        {
                            profTag = I18n.T(" [Editado]", " [Edited]");
                        }
                    }
                    _txtBottomSummary.Text = modeTxt + profTag + " • " + o.VideoCodec.ToUpper() + " • " + o.ResolutionMode + " • " + o.BitrateMbps + "M • " + fpsTxt + "fps • " + rndTxt + " • " + o.LinkMode.ToUpper();
                }
            }
        }

        private string GetTargetSerialForAdb()
        {
            if (_cbTargetDevice != null && _cbTargetDevice.SelectedIndex > 0 && _cbTargetDevice.SelectedItem != null)
            {
                string raw = _cbTargetDevice.SelectedItem.ToString();
                int sp = raw.IndexOf(' ');
                string sel = sp > 0 ? raw.Substring(0, sp).Trim() : raw.Trim();
                if (!string.IsNullOrEmpty(sel)) return sel;
            }
            if (!string.IsNullOrEmpty(_activeUsbSerial)) return _activeUsbSerial;
            if (!string.IsNullOrEmpty(_activeWifiSerial)) return _activeWifiSerial;
            return null;
        }

        private async Task CleanAdbFromUiAsync()
        {
            if (_isBusyAdb) return;
            _isBusyAdb = true;
            SetHudAdbButtonsEnabled(false);
            try
            {
                StopActiveScrcpy();
                AppendLog("[ADB] Limpiando sesiones scrcpy, desconectando TCP/IP y reintentando dispositivos offline...");
                string res = await _adb.CleanAdbSessionAsync();
                AppendLog("[ADB] " + (string.IsNullOrEmpty(res) ? "Limpieza completada." : res));
                string conflict = _adb.GetExternalAdbConflictNotice();
                if (!string.IsNullOrEmpty(conflict))
                {
                    AppendLog("[AVISO CONFLICTO] Otros programas usando ADB en esta PC: " + conflict);
                }
            }
            finally
            {
                _isBusyAdb = false;
                SetHudAdbButtonsEnabled(true);
            }
            RefreshDeviceStatusAsync();
        }

        private async Task RestartAdbFromUiAsync()
        {
            if (_isBusyAdb) return;
            _isBusyAdb = true;
            SetHudAdbButtonsEnabled(false);
            try
            {
                StopActiveScrcpy();
                AppendLog("[ADB] Cerrando scrcpy/adb colgados y reiniciando servidor ADB desde cero...");
                string res = await _adb.RestartAdbAsync();
                AppendLog("[ADB] " + (string.IsNullOrEmpty(res) ? "Servidor ADB reiniciado." : res));
                string conflict = _adb.GetExternalAdbConflictNotice();
                if (!string.IsNullOrEmpty(conflict))
                {
                    AppendLog("[AVISO CONFLICTO] Detectado en PC: " + conflict + " (puede reconectarse al puerto 5037).");
                }
            }
            finally
            {
                _isBusyAdb = false;
                SetHudAdbButtonsEnabled(true);
            }
            RefreshDeviceStatusAsync();
        }

        private void SetHudAdbButtonsEnabled(bool enabled)
        {
            if (_btnHudRefresh != null) _btnHudRefresh.IsEnabled = enabled;
            if (_btnHudClean != null) _btnHudClean.IsEnabled = enabled;
            if (_btnHudRestart != null) _btnHudRestart.IsEnabled = enabled;
        }

        private async Task RunAdbDiagnosticAsync()
        {
            AppendLog("=== DIAGNOSTICO ADB ===");
            var devs = await _adb.GetDevicesAsync();
            if (devs.Count == 0) AppendLog("Dispositivos ADB: ninguno detectado.");
            for (int i = 0; i < devs.Count; i++)
            {
                AppendLog(" - [" + devs[i].Transport.ToUpper() + "] " + devs[i].Serial + " => estado: " + devs[i].State);
            }
            string conflict = _adb.GetExternalAdbConflictNotice();
            if (!string.IsNullOrEmpty(conflict))
            {
                AppendLog("POSIBLE CONFLICTO EN PC: " + conflict);
            }
            else
            {
                AppendLog("Conflictos conocidos en PC: ninguno.");
            }
            AppendLog("Si USB y Wi-Fi marcan 'offline' a la vez: desbloquea el telefono y apaga/enciende 'Depuracion USB' en Opciones de desarrollador.");
        }

        private async void RefreshDeviceStatusAsync()
        {
            if (_isBusyAdb || _isPollingAdb) return;
            _isPollingAdb = true;
            if (!_adb.HasAdb || !_adb.HasScrcpy)
            {
                _txtStatusBadge.Text = "FALTA SCRCPY";
                _txtStatusBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentAlertBrush");
                _bdStatusBadge.SetResourceReference(Border.BorderBrushProperty, "AccentAlertBrush");
                _txtTelemetry.Text = I18n.T(
                    "No se encontro adb.exe / scrcpy.exe. Coloca CyberScrcpy.exe junto a los archivos de scrcpy para Windows.",
                    "Missing adb.exe / scrcpy.exe. Place CyberScrcpy.exe next to the scrcpy Windows files.");
                _isPollingAdb = false;
                return;
            }
            try
            {
                var devices = await _adb.GetDevicesAsync();
                _lastDevices = devices;
                _activeUsbSerial = null;
                _activeWifiSerial = null;
                bool hasOffline = false;
                bool hasUnauth = false;

                var onlineLabels = new List<string>();
                for (int i = 0; i < devices.Count; i++)
                {
                    var d = devices[i];
                    if (d.State == "device")
                    {
                        if (d.Transport == "usb") _activeUsbSerial = d.Serial;
                        else _activeWifiSerial = d.Serial;
                        string mName = string.IsNullOrEmpty(d.Model) ? "" : (" • " + d.Model);
                        onlineLabels.Add(d.Serial + " [" + (d.Transport == "usb" ? "USB" : "WI-FI") + mName + "]");
                    }
                    else if (d.State == "offline") hasOffline = true;
                    else if (d.State == "unauthorized") hasUnauth = true;
                }

                if (_cbTargetDevice != null)
                {
                    string prevSel = _cbTargetDevice.SelectedItem != null ? _cbTargetDevice.SelectedItem.ToString() : "";
                    bool diff = (_cbTargetDevice.Items.Count != onlineLabels.Count + 1);
                    if (!diff)
                    {
                        for (int k = 0; k < onlineLabels.Count; k++)
                        {
                            if (!object.Equals(_cbTargetDevice.Items[k + 1], onlineLabels[k])) { diff = true; break; }
                        }
                    }
                    if (diff)
                    {
                        _isLoadingUi = true;
                        _cbTargetDevice.Items.Clear();
                        _cbTargetDevice.Items.Add(I18n.T("Auto (1 equipo)", "Auto (single)"));
                        int keepIdx = 0;
                        for (int k = 0; k < onlineLabels.Count; k++)
                        {
                            _cbTargetDevice.Items.Add(onlineLabels[k]);
                            if (onlineLabels[k] == prevSel) keepIdx = k + 1;
                        }
                        _cbTargetDevice.SelectedIndex = keepIdx;
                        _isLoadingUi = false;
                    }
                }

                if (_activeUsbSerial != null && _activeWifiSerial != null)
                {
                    _txtStatusBadge.Text = "USB + WI-FI";
                    _txtStatusBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
                    _bdStatusBadge.SetResourceReference(Border.BorderBrushProperty, "AccentPrimaryBrush");
                }
                else if (_activeUsbSerial != null)
                {
                    _txtStatusBadge.Text = "USB ONLINE";
                    _txtStatusBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentSecondaryBrush");
                    _bdStatusBadge.SetResourceReference(Border.BorderBrushProperty, "AccentSecondaryBrush");
                }
                else if (_activeWifiSerial != null)
                {
                    _txtStatusBadge.Text = "WI-FI ONLINE";
                    _txtStatusBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
                    _bdStatusBadge.SetResourceReference(Border.BorderBrushProperty, "AccentPrimaryBrush");
                }
                else if (hasUnauth)
                {
                    _txtStatusBadge.Text = "AUTORIZAR USB";
                    _txtStatusBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentAlertBrush");
                    _bdStatusBadge.SetResourceReference(Border.BorderBrushProperty, "AccentAlertBrush");
                    _txtTelemetry.Text = "Acepta la depuracion USB en la pantalla del telefono.";
                    return;
                }
                else if (hasOffline)
                {
                    _txtStatusBadge.Text = "ADB OFFLINE";
                    _txtStatusBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentAlertBrush");
                    _bdStatusBadge.SetResourceReference(Border.BorderBrushProperty, "AccentAlertBrush");
                    _txtTelemetry.Text = "adbd del telefono no responde (offline). Apaga/enciende 'Depuracion USB' o pulsa 'Reiniciar ADB'.";
                    return;
                }
                else
                {
                    _txtStatusBadge.Text = I18n.T("DESCONECTADO", "DISCONNECTED");
                    _txtStatusBadge.SetResourceReference(TextBlock.ForegroundProperty, "AccentAlertBrush");
                    _bdStatusBadge.SetResourceReference(Border.BorderBrushProperty, "AccentAlertBrush");
                    _txtTelemetry.Text = I18n.T("Conecta tu telefono por USB o activa Wi-Fi ADB.", "Connect your phone via USB or enable Wi-Fi ADB.");
                    return;
                }

                string telSerial = GetTargetSerialForAdb();
                if (string.IsNullOrEmpty(telSerial)) telSerial = _activeUsbSerial != null ? _activeUsbSerial : _activeWifiSerial;
                if (_activeScrcpy == null && _config.PendingDesktopRestore != null && _config.PendingDesktopRestore.HasPendingRestore)
                {
                    await RestorePendingDesktopAsync(telSerial);
                }

                var tel = await _adb.GetTelemetryAsync(telSerial);
                if (tel.Connected)
                {
                    _lastTelemetry = tel;
                    _activeDeviceName = !string.IsNullOrEmpty(tel.MarketName) ? tel.MarketName : "Android";
                    Title = "CyberScrcpy // " + _activeDeviceName;
                    string chg = tel.IsCharging ? I18n.T(" (Cargando)", " (Charging)") : "";
                    string ff = tel.FreeformEnabled ? I18n.T("Barra ON", "Bar ON") : "Normal";
                    string hz = tel.RefreshHz > 0 ? (" • " + tel.RefreshHz + "Hz") : "";
                    string soc = !string.IsNullOrEmpty(tel.SocName) ? (" • " + tel.SocName) : "";
                    _txtTelemetry.Text = string.Format("{0} • Android {1} • {2}{3}{4} • Bat {5}%{6} • {7:0.0} C • {8}",
                        tel.MarketName, tel.AndroidVersion, tel.Resolution, hz, soc, tel.BatteryLevel, chg, tel.BatteryTempC, ff);
                }
            }
            catch { }
            finally
            {
                _isPollingAdb = false;
            }
        }

        private async Task LoadInstalledAppsAsync()
        {
            string serial = GetTargetSerialForAdb();
            if (string.IsNullOrEmpty(serial))
            {
                AppendLog("[APPS] Conecta primero tu telefono para leer las apps.");
                return;
            }

            _btnLoadApps.IsEnabled = false;
            AppendLog("[APPS] Consultando aplicaciones instaladas en " + serial + "...");
            try
            {
                _loadedApps = await _adb.GetInstalledAppsAsync(serial);
                FilterAppsCombo();
                AppendLog("[APPS] Cargadas " + _loadedApps.Count + " aplicaciones.");
            }
            catch (Exception ex)
            {
                AppendLog("[ERROR] " + ex.Message);
            }
            finally
            {
                _btnLoadApps.IsEnabled = true;
            }
        }

        private void FilterAppsCombo()
        {
            string filter = _txtAppFilter != null ? _txtAppFilter.Text.Trim().ToLowerInvariant() : "";
            _cbStartApp.Items.Clear();
            _cbStartApp.Items.Add(new AndroidAppItem { DisplayName = "(Ninguna - Abrir pantalla normal)", PackageName = "" });
            for (int i = 0; i < _loadedApps.Count; i++)
            {
                var app = _loadedApps[i];
                if (string.IsNullOrEmpty(filter) ||
                    app.DisplayName.ToLowerInvariant().Contains(filter) ||
                    app.PackageName.ToLowerInvariant().Contains(filter))
                {
                    _cbStartApp.Items.Add(app);
                }
            }
            _cbStartApp.SelectedIndex = 0;
        }

        private async void LaunchScrcpyAsync(int timeLimitSeconds)
        {
            if (_activeScrcpy != null && !_activeScrcpy.HasExited)
            {
                AppendLog("[INFO] Ya hay una sesion scrcpy en ejecucion. Detenla primero.");
                return;
            }
            if (_isBusyAdb)
            {
                AppendLog("[INFO] Espera a que termine la operacion ADB en curso.");
                return;
            }

            if (!_adb.HasAdb || !_adb.HasScrcpy)
            {
                AppendLog(I18n.T(
                    "[ERROR] Faltan adb.exe y/o scrcpy.exe en " + _baseDir + ". Copia CyberScrcpy.exe dentro de la carpeta oficial de scrcpy para Windows (scrcpy.exe, adb.exe, scrcpy-server y DLLs).",
                    "[ERROR] Missing adb.exe and/or scrcpy.exe in " + _baseDir + ". Copy CyberScrcpy.exe into your official scrcpy Windows folder (scrcpy.exe, adb.exe, scrcpy-server and DLLs)."));
                return;
            }

            var opt = ReadOptionsFromUi();
            _isBusyAdb = true;
            try
            {
                var preDevs = await _adb.GetDevicesAsync();
                _activeUsbSerial = null;
                _activeWifiSerial = null;
                bool hasOffline = false;
                int usbCount = 0;
                int wifiCount = 0;
                for (int i = 0; i < preDevs.Count; i++)
                {
                    if (preDevs[i].State == "device")
                    {
                        if (preDevs[i].Transport == "usb") { _activeUsbSerial = preDevs[i].Serial; usbCount++; }
                        else { _activeWifiSerial = preDevs[i].Serial; wifiCount++; }
                    }
                    else if (preDevs[i].State == "offline") hasOffline = true;
                }

                if (string.IsNullOrEmpty(opt.TargetSerial))
                {
                    if (opt.LinkMode == "usb" && usbCount >= 2 && !string.IsNullOrEmpty(_activeUsbSerial))
                    {
                        opt.TargetSerial = _activeUsbSerial;
                        AppendLog("[MULTI-DISPOSITIVO] " + usbCount + " equipos USB detectados; usando " + opt.TargetSerial + " (puedes cambiarlo en el selector EQUIPO).");
                    }
                    else if (opt.LinkMode == "wifi" && wifiCount >= 2 && !string.IsNullOrEmpty(_activeWifiSerial))
                    {
                        opt.TargetSerial = _activeWifiSerial;
                        AppendLog("[MULTI-DISPOSITIVO] " + wifiCount + " equipos Wi-Fi detectados; usando " + opt.TargetSerial + ".");
                    }
                }

                if (!string.IsNullOrEmpty(opt.TargetSerial))
                {
                    bool foundSel = false;
                    for (int i = 0; i < preDevs.Count; i++)
                    {
                        if (preDevs[i].State == "device" && preDevs[i].Serial == opt.TargetSerial)
                        {
                            foundSel = true;
                            break;
                        }
                    }
                    if (!foundSel)
                    {
                        AppendLog("[ERROR] El dispositivo seleccionado (" + opt.TargetSerial + ") no esta ONLINE.");
                        return;
                    }
                }
                else if (opt.LinkMode == "usb")
                {
                    if (string.IsNullOrEmpty(_activeUsbSerial) && hasOffline)
                    {
                        AppendLog("[ADB] USB detectado como OFFLINE; intentando reconectar...");
                        await _adb.ReconnectOfflineAsync();
                        await Task.Delay(700);
                        preDevs = await _adb.GetDevicesAsync();
                        for (int i = 0; i < preDevs.Count; i++)
                        {
                            if (preDevs[i].State == "device" && preDevs[i].Transport == "usb") _activeUsbSerial = preDevs[i].Serial;
                        }
                    }
                    if (string.IsNullOrEmpty(_activeUsbSerial))
                    {
                        AppendLog("[ERROR USB] No hay dispositivo USB en estado ONLINE (si sigue offline, desbloquea el telefono y apaga/enciende 'Depuracion USB').");
                        return;
                    }
                }
                else if (opt.LinkMode == "wifi")
                {
                    if (string.IsNullOrEmpty(_activeWifiSerial))
                    {
                        string mdnsEp = await _adb.TryConnectMdnsAsync();
                        if (!string.IsNullOrEmpty(mdnsEp))
                        {
                            AppendLog("[WI-FI mDNS] Depuracion inalambrica detectada automaticamente en " + mdnsEp);
                            _activeWifiSerial = mdnsEp;
                        }
                    }

                    if (!string.IsNullOrEmpty(opt.WifiIp) && string.IsNullOrEmpty(_activeWifiSerial))
                    {
                        AppendLog("[WI-FI] Conectando a " + opt.WifiIp + "...");
                        string cRes = await _adb.ConnectWifiAsync(opt.WifiIp);
                        AppendLog("[WI-FI] " + (string.IsNullOrEmpty(cRes) ? "Sin respuesta" : cRes.Trim()));
                        preDevs = await _adb.GetDevicesAsync();
                        for (int i = 0; i < preDevs.Count; i++)
                        {
                            if (preDevs[i].State == "device" && preDevs[i].Transport != "usb") _activeWifiSerial = preDevs[i].Serial;
                        }
                    }

                    if (string.IsNullOrEmpty(_activeWifiSerial))
                    {
                        if (string.IsNullOrEmpty(opt.WifiIp) && !string.IsNullOrEmpty(_activeUsbSerial))
                        {
                            AppendLog("[WI-FI] No hay sesion Wi-Fi activa; limpiando sesiones previas y usando --tcpip desde USB...");
                            await _adb.DisconnectAllAsync();
                            opt.LinkMode = "tcpip_setup";
                        }
                        else
                        {
                            AppendLog("[ERROR WI-FI] No hay conexion Wi-Fi ADB activa. Usa 'Preparar Wi-Fi desde USB', 'Conectar IP actual' o 'Emparejar (adb pair)' en Herramientas.");
                            return;
                        }
                    }
                }
                else if (opt.LinkMode == "tcpip_setup")
                {
                    if (string.IsNullOrEmpty(_activeUsbSerial))
                    {
                        AppendLog("[ERROR WI-FI] --tcpip requiere cable USB ONLINE la primera vez (o usa 'Emparejar (adb pair)' sin cable).");
                        return;
                    }
                    await _adb.DisconnectAllAsync();
                }

                string targetSerial = opt.LinkMode == "wifi" ? _activeWifiSerial : _activeUsbSerial;
                if (!opt.CameraMode && opt.IsVirtualDisplayMode() && opt.TempDesktopTaskbar && !string.IsNullOrEmpty(targetSerial))
                {
                    if (_config.PendingDesktopRestore == null || !_config.PendingDesktopRestore.HasPendingRestore)
                    {
                        var snap = await _adb.SnapshotDesktopSettingsAsync(targetSerial);
                        if (snap != null)
                        {
                            _config.PendingDesktopRestore = snap;
                            SaveConfig();
                        }
                    }
                    await _adb.EnableCleanDesktopTaskbarAsync(targetSerial);
                    AppendLog("[ESCRITORIO] Barra de tareas activada temporalmente (se restaurara al cerrar).");
                }
            }
            finally
            {
                _isBusyAdb = false;
            }

            var supportedFlags = await _adb.GetSupportedScrcpyFlagsAsync();
            if (supportedFlags != null && supportedFlags.Count > 0)
            {
                if (opt.RenderFit == "ambient" && !supportedFlags.Contains("ambient-render-fit"))
                {
                    AppendLog(I18n.T(
                        "[COMPAT] scrcpy.exe oficial detectado (sin Ambilight): usando proporcion real (letterbox) automaticamente.",
                        "[COMPAT] Stock scrcpy.exe detected (no Ambilight): falling back to letterbox automatically."));
                }
                if (opt.KeymapperEnabled && !supportedFlags.Contains("--keymapper"))
                {
                    AppendLog(I18n.T(
                        "[COMPAT] scrcpy.exe actual no incluye --keymapper; usa el paquete Portable de CyberScrcpy-Suite para activarlo.",
                        "[COMPAT] Current scrcpy.exe does not include --keymapper; use the CyberScrcpy-Suite Portable bundle to enable it."));
                }
            }

            string recPath;
            string args = opt.BuildArguments(_baseDir, timeLimitSeconds, _activeDeviceName, supportedFlags, out recPath);
            AppendLog(">> scrcpy.exe " + args);
            if (!string.IsNullOrEmpty(recPath))
            {
                AppendLog("[GRABACION] Guardando video en: " + recPath);
            }

            _btnLaunch.IsEnabled = false;
            _btnTest5s.IsEnabled = false;
            _btnStop.IsEnabled = true;
            _txtLiveFps.Text = "FPS EN VIVO: INICIANDO...";

            try
            {
                if (opt.DisablePcScreensaver)
                {
                    SetPcDisplayKeepAwake(true);
                }

                bool handshakeOk = false;
                string lastErrLine = "";
                var launchedProc = _adb.StartScrcpy(args, opt.CpuPriority,
                    delegate(string line)
                    {
                        if (line.Contains("Texture (") || line.Contains("[server] INFO:") || line.Contains("Renderer:"))
                        {
                            handshakeOk = true;
                        }
                        if (line.IndexOf("ERROR:", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            lastErrLine = line.Trim();
                        }
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            AppendLog(line);
                            Match m = Regex.Match(line, @"INFO:\s*(\d+)\s*fps");
                            if (m.Success)
                            {
                                _txtLiveFps.Text = "FPS EN VIVO: " + m.Groups[1].Value + " fps";
                            }
                        }));
                    },
                    delegate(int exitCode)
                    {
                        Dispatcher.BeginInvoke(new Action(async delegate
                        {
                            SetPcDisplayKeepAwake(false);
                            AppendLog("[SCRCPY] Proceso finalizado (codigo " + exitCode + ").");
                            if (exitCode != 0)
                            {
                                AppendLog("[AYUDA] Conexion fallida o interrumpida. Revisa 'Diagnostico ADB' o pulsa 'Reiniciar ADB'.");
                                if (!handshakeOk && !string.IsNullOrEmpty(lastErrLine))
                                {
                                    MessageBox.Show(
                                        this,
                                        I18n.T("scrcpy.exe no pudo iniciar la transmision:\n\n", "scrcpy.exe failed to start streaming:\n\n") + lastErrLine,
                                        "CyberScrcpy",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Warning);
                                }
                            }
                            _txtLiveFps.Text = "FPS EN VIVO: --";
                            _btnLaunch.IsEnabled = true;
                            _btnTest5s.IsEnabled = true;
                            _btnStop.IsEnabled = false;
                            _activeScrcpy = null;
                            if (_config.PendingDesktopRestore != null && _config.PendingDesktopRestore.HasPendingRestore)
                            {
                                string s = GetTargetSerialForAdb();
                                if (!string.IsNullOrEmpty(s)) await RestorePendingDesktopAsync(s);
                            }
                            if (WindowState == WindowState.Minimized)
                            {
                                WindowState = WindowState.Normal;
                            }
                            RefreshDeviceStatusAsync();
                        }));
                    });
                _activeScrcpy = launchedProc;

                // Watchdog: evita que scrcpy quede congelado para siempre si adb push se atasca
                var watchdog = Task.Run(async delegate
                {
                    await Task.Delay(14000);
                    if (!handshakeOk && _activeScrcpy == launchedProc && launchedProc != null && !launchedProc.HasExited)
                    {
                        await Dispatcher.InvokeAsync(async delegate
                        {
                            if (!handshakeOk && _activeScrcpy == launchedProc && !launchedProc.HasExited)
                            {
                                AppendLog("[TIMEOUT] scrcpy quedo colgado enviando scrcpy-server por ADB (posible conflicto con Nectarlink/otro adb.exe o adbd congelado).");
                                AppendLog("[TIMEOUT] Limpiando proceso bloqueado y reiniciando servidor ADB...");
                                try { launchedProc.Kill(); } catch { }
                                await RestartAdbFromUiAsync();
                            }
                        });
                    }
                });

                if (opt.AutoMinimize && timeLimitSeconds == 0)
                {
                    WindowState = WindowState.Minimized;
                }
            }
            catch (Exception ex)
            {
                SetPcDisplayKeepAwake(false);
                AppendLog("[ERROR AL INICIAR] " + ex.Message);
                _btnLaunch.IsEnabled = true;
                _btnTest5s.IsEnabled = true;
                _btnStop.IsEnabled = false;
            }
        }

        private void StopActiveScrcpy()
        {
            if (_activeScrcpy != null && !_activeScrcpy.HasExited)
            {
                try
                {
                    _activeScrcpy.Kill();
                    AppendLog("[SCRCPY] Sesion detenida manualmente.");
                }
                catch (Exception ex)
                {
                    AppendLog("[ERROR] " + ex.Message);
                }
            }
        }

        private async void OnWindowFileDrop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files == null || files.Length == 0) return;

            string serial = GetTargetSerialForAdb();
            if (string.IsNullOrEmpty(serial))
            {
                AppendLog("[DROP] Conecta un dispositivo antes de enviar archivos o APKs.");
                return;
            }

            for (int i = 0; i < files.Length; i++)
            {
                await HandleFileSendAsync(serial, files[i]);
            }
        }

        private async Task HandleFileSendAsync(string serial, string filePath)
        {
            string name = Path.GetFileName(filePath);
            bool isApk = filePath.EndsWith(".apk", StringComparison.OrdinalIgnoreCase);
            AppendLog(isApk ? "[APK] Instalando " + name + "..." : "[ENVIO] Copiando " + name + " a /sdcard/Download/...");
            string res = await _adb.InstallApkOrPushFileAsync(serial, filePath);
            AppendLog("[ADB] " + (string.IsNullOrEmpty(res) ? "Completado." : res.Trim()));
        }

        private async Task RestorePendingDesktopAsync(string serial)
        {
            if (_config.PendingDesktopRestore == null || !_config.PendingDesktopRestore.HasPendingRestore) return;
            try
            {
                await _adb.RestoreDesktopSettingsAsync(serial, _config.PendingDesktopRestore);
                _config.PendingDesktopRestore = new DesktopSnapshot();
                SaveConfig();
                AppendLog("[ESCRITORIO] Ajustes originales del telefono restaurados automaticamente.");
            }
            catch { }
        }

        private void RestorePendingDesktopSync()
        {
            if (_config.PendingDesktopRestore == null || !_config.PendingDesktopRestore.HasPendingRestore) return;
            string serial = GetTargetSerialForAdb();
            if (string.IsNullOrEmpty(serial)) return;
            try
            {
                var t = _adb.RestoreDesktopSettingsAsync(serial, _config.PendingDesktopRestore);
                t.Wait(3000);
                _config.PendingDesktopRestore = new DesktopSnapshot();
            }
            catch { }
        }

        private void SetPcDisplayKeepAwake(bool keepAwake)
        {
            try
            {
                if (keepAwake)
                {
                    SetThreadExecutionState(ES_CONTINUOUS | ES_DISPLAY_REQUIRED | ES_SYSTEM_REQUIRED);
                }
                else
                {
                    SetThreadExecutionState(ES_CONTINUOUS);
                }
            }
            catch { }
        }

        private void AppendLog(string text)
        {
            if (_txtTerminalLog == null) return;
            if (_txtTerminalLog.Text.Length > 18000)
            {
                _txtTerminalLog.Text = _txtTerminalLog.Text.Substring(_txtTerminalLog.Text.Length - 10000);
            }
            _txtTerminalLog.AppendText(text + Environment.NewLine);
            _txtTerminalLog.ScrollToEnd();
        }

        private void InitSystemTray()
        {
            try
            {
                if (_trayIcon != null) return;
                _trayIcon = new System.Windows.Forms.NotifyIcon();
                string icoPath = Path.Combine(_baseDir, "CyberScrcpy_src", "cyber_icon.ico");
                if (File.Exists(icoPath)) _trayIcon.Icon = new System.Drawing.Icon(icoPath);
                else _trayIcon.Icon = System.Drawing.SystemIcons.Application;
                _trayIcon.Text = "CyberScrcpy Control Deck";
                _trayIcon.Visible = true;
                _trayIcon.DoubleClick += delegate { Dispatcher.Invoke(new Action(ShowFromTray)); };

                var menu = new System.Windows.Forms.ContextMenuStrip();
                menu.Items.Add(I18n.T("Abrir CyberScrcpy", "Open CyberScrcpy"), null, delegate { Dispatcher.Invoke(new Action(ShowFromTray)); });
                menu.Items.Add(I18n.T("Detener transmision", "Stop streaming"), null, delegate { Dispatcher.Invoke(new Action(StopActiveScrcpy)); });
                menu.Items.Add("-");
                menu.Items.Add(I18n.T("Salir", "Exit"), null, delegate
                {
                    Dispatcher.Invoke(new Action(delegate { Close(); }));
                });
                _trayIcon.ContextMenuStrip = menu;
            }
            catch { }
        }

        private void HideToTray()
        {
            if (_trayIcon == null) InitSystemTray();
            Hide();
            if (_trayIcon != null)
            {
                try
                {
                    _trayIcon.ShowBalloonTip(2000, "CyberScrcpy",
                        I18n.T("Minimizado en bandeja. El receptor CyberLink sigue activo.", "Hidden in system tray. CyberLink receiver remains active."),
                        System.Windows.Forms.ToolTipIcon.Info);
                }
                catch { }
            }
        }

        private void ShowFromTray()
        {
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        private async Task LoadDeviceEncodersAsync()
        {
            string serial = GetTargetSerialForAdb();
            if (string.IsNullOrEmpty(serial))
            {
                AppendLog(I18n.T("[ENCODER] Conecta un telefono Android primero.", "[ENCODER] Connect an Android phone first."));
                return;
            }
            string codec = (_cbCodec != null && _cbCodec.SelectedIndex == 1) ? "h265" : "h264";
            AppendLog("[ENCODER] " + I18n.T("Escaneando encoders " + codec.ToUpperInvariant() + " en " + serial + "...", "Scanning " + codec.ToUpperInvariant() + " encoders on " + serial + "..."));
            var list = await _adb.ListVideoEncodersAsync(serial, codec);
            if (_cbEncoder != null)
            {
                string prev = _cbEncoder.SelectedIndex > 0 && _cbEncoder.SelectedItem != null ? _cbEncoder.SelectedItem.ToString() : "";
                _isLoadingUi = true;
                _cbEncoder.Items.Clear();
                _cbEncoder.Items.Add("Auto (Universal)");
                for (int i = 0; i < list.Count; i++) _cbEncoder.Items.Add(list[i]);
                if (!string.IsNullOrEmpty(prev) && _cbEncoder.Items.Contains(prev)) _cbEncoder.SelectedItem = prev;
                else _cbEncoder.SelectedIndex = 0;
                _isLoadingUi = false;
            }
            AppendLog("[ENCODER] " + I18n.T("Encoders encontrados: ", "Found encoders: ") + list.Count + (list.Count > 0 ? " (" + string.Join(", ", list.ToArray()) + ")" : ""));
        }

        private async Task AutoProfileDeviceAsync()
        {
            string serial = GetTargetSerialForAdb();
            if (string.IsNullOrEmpty(serial))
            {
                AppendLog(I18n.T("[AUTO-PERFIL] Conecta un telefono Android primero.", "[AUTO-TUNE] Connect an Android phone first."));
                return;
            }
            var tel = await _adb.GetTelemetryAsync(serial);
            if (!tel.Connected)
            {
                AppendLog(I18n.T("[AUTO-PERFIL] No se pudo leer telemetria del dispositivo.", "[AUTO-TUNE] Could not read device telemetry."));
                return;
            }
            int maxDim = 1600;
            Match m = Regex.Match(tel.Resolution ?? "", @"(\d+)x(\d+)");
            if (m.Success)
            {
                int w, h;
                int.TryParse(m.Groups[1].Value, out w);
                int.TryParse(m.Groups[2].Value, out h);
                int longer = Math.Max(w, h);
                if (longer > 0 && longer <= 1600) maxDim = 1280;
                else if (longer > 2400) maxDim = 1600;
                else maxDim = 1600;
            }
            bool isWifi = (_cbLinkMode != null && _cbLinkMode.SelectedIndex == 1);
            int recBitrate = isWifi ? 8 : (maxDim >= 1600 ? 12 : 10);
            int recFps = (tel.RefreshHz > 0 && tel.RefreshHz < 60) ? 30 : 60;

            _isLoadingUi = true;
            if (_cbCodec != null) _cbCodec.SelectedIndex = 0; // H.264 universal
            if (_cbEncoder != null) _cbEncoder.SelectedIndex = 0; // Auto encoder
            if (_cbDisplayMode != null && _cbDisplayMode.SelectedIndex == 0)
            {
                PopulateResolutionChoices(false, maxDim.ToString());
            }
            if (_slBitrate != null) _slBitrate.Value = recBitrate;
            if (_txtBitrateVal != null) _txtBitrateVal.Text = recBitrate + " Mbps";
            if (_cbFps != null) _cbFps.SelectedIndex = (recFps <= 30) ? 0 : 3;
            _isLoadingUi = false;
            UpdateCommandPreview();
            AppendLog(string.Format("[AUTO-PERFIL] {0} ({1}, {2}Hz, SoC: {3}) -> H.264 Auto, {4}p, {5} Mbps, {6} FPS.",
                tel.MarketName, tel.Resolution, tel.RefreshHz > 0 ? tel.RefreshHz : 60,
                string.IsNullOrEmpty(tel.SocName) ? "Universal" : tel.SocName, maxDim, recBitrate, recFps));
        }

        private async Task CheckGitHubUpdatesAsync()
        {
            string repo = (_config != null && !string.IsNullOrEmpty(_config.GitHubRepo)) ? _config.GitHubRepo.Trim() : "";
            if (string.IsNullOrEmpty(repo) || repo.Contains("TU_USUARIO"))
            {
                AppendLog(I18n.T("[UPDATES] Configura 'GitHubRepo' (ej. usuario/CyberScrcpy) en CyberScrcpy.config.json para consultar Releases.",
                    "[UPDATES] Set 'GitHubRepo' (e.g. user/CyberScrcpy) in CyberScrcpy.config.json to check GitHub Releases."));
                return;
            }
            AppendLog("[UPDATES] " + I18n.T("Consultando GitHub Releases de ", "Checking GitHub Releases for ") + repo + "...");
            try
            {
                string apiUrl = "https://api.github.com/repos/" + repo + "/releases/latest";
                string body = await Task.Run(delegate
                {
                    var req = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(apiUrl);
                    req.UserAgent = "CyberScrcpy/" + APP_VERSION;
                    req.Timeout = 8000;
                    using (var resp = (System.Net.HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        return sr.ReadToEnd();
                    }
                });
                Match mTag = Regex.Match(body, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                if (mTag.Success)
                {
                    string latest = mTag.Groups[1].Value.TrimStart('v', 'V');
                    if (string.Equals(latest, APP_VERSION, StringComparison.OrdinalIgnoreCase))
                    {
                        AppendLog("[UPDATES] " + I18n.T("Ya tienes la ultima version: v", "You are up to date: v") + APP_VERSION);
                    }
                    else
                    {
                        AppendLog("[UPDATES] " + I18n.T("Nueva version disponible: v", "New version available: v") + latest + " -> https://github.com/" + repo + "/releases/latest");
                    }
                }
            }
            catch (Exception ex)
            {
                AppendLog("[UPDATES] " + I18n.T("No se pudo consultar actualizaciones: ", "Failed to check updates: ") + ex.Message);
            }
        }

        private void ShowQrPairingDialog()
        {
            var rng = new Random();
            string svc = "CyberScrcpy-" + rng.Next(1000, 9999);
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var passSb = new StringBuilder();
            for (int i = 0; i < 8; i++) passSb.Append(chars[rng.Next(chars.Length)]);
            string pass = passSb.ToString();
            string payload = "WIFI:T:ADB;S:" + svc + ";P:" + pass + ";;";

            var win = new Window
            {
                Title = I18n.T("Emparejamiento Wi-Fi por QR (Android 11+)", "Wi-Fi QR Pairing (Android 11+)"),
                Width = 370,
                Height = 460,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize
            };
            win.SetResourceReference(BackgroundProperty, "BgMainBrush");

            var sp = new StackPanel { Margin = new Thickness(18), HorizontalAlignment = HorizontalAlignment.Center };
            var hdr = new TextBlock
            {
                Text = I18n.T("Escanea con Depuracion Inalambrica", "Scan with Wireless Debugging"),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 6)
            };
            hdr.SetResourceReference(TextBlock.ForegroundProperty, "AccentPrimaryBrush");
            sp.Children.Add(hdr);

            var sub = new TextBlock
            {
                Text = I18n.T("Opciones de desarrollador -> Depuracion inalambrica -> Emparejar dispositivo con codigo QR",
                    "Developer options -> Wireless debugging -> Pair device with QR code"),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };
            sub.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            sp.Children.Add(sub);

            var imgBorder = new Border
            {
                Background = Brushes.White,
                Padding = new Thickness(8),
                CornerRadius = new CornerRadius(8),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            imgBorder.Child = new Image
            {
                Source = QrCodeGenerator.RenderToBitmap(payload, 6, 3),
                Width = 240,
                Height = 240,
                Stretch = Stretch.Uniform
            };
            sp.Children.Add(imgBorder);

            var statusTb = new TextBlock
            {
                Text = I18n.T("Esperando escaneo via mDNS...", "Waiting for scan via mDNS..."),
                FontSize = 11.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 14, 0, 8)
            };
            statusTb.SetResourceReference(TextBlock.ForegroundProperty, "AccentSecondaryBrush");
            sp.Children.Add(statusTb);

            var btnClose = MakeSmallBtn(I18n.T("Cerrar", "Close"), delegate { win.Close(); });
            btnClose.HorizontalAlignment = HorizontalAlignment.Center;
            sp.Children.Add(btnClose);

            win.Content = sp;

            bool cancelled = false;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            bool busy = false;
            timer.Tick += async delegate
            {
                if (cancelled || busy) return;
                busy = true;
                try
                {
                    var eps = await _adb.GetMdnsPairingEndpointsAsync();
                    if (eps.Count > 0 && !cancelled)
                    {
                        statusTb.Text = I18n.T("Emparejando con ", "Pairing with ") + eps[0] + "...";
                        string res = await _adb.PairWifiAsync(eps[0], pass);
                        if (!string.IsNullOrEmpty(res) && res.IndexOf("Successfully paired", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            timer.Stop();
                            statusTb.Text = I18n.T("Emparejado! Conectando Wi-Fi...", "Paired! Connecting Wi-Fi...");
                            string conn = await _adb.TryConnectMdnsAsync();
                            AppendLog("[QR PAIR] " + res.Trim() + (string.IsNullOrEmpty(conn) ? "" : " -> " + conn));
                            RefreshDeviceStatusAsync();
                            await Task.Delay(1200);
                            if (!cancelled) win.Close();
                        }
                        else
                        {
                            statusTb.Text = I18n.T("Intento: ", "Attempt: ") + (res ?? "").Trim();
                        }
                    }
                }
                catch { }
                finally { busy = false; }
            };
            win.Closed += delegate { cancelled = true; timer.Stop(); };
            timer.Start();
            win.ShowDialog();
        }
    }
}
