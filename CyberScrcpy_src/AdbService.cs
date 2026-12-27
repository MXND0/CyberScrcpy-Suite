using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CyberScrcpy
{
    public class AdbService
    {
        private readonly string _baseDir;
        private readonly string _adbPath;
        private readonly string _scrcpyPath;

        public AdbService(string baseDir)
        {
            _baseDir = baseDir;
            _adbPath = ResolveExe(baseDir, "adb.exe");
            _scrcpyPath = ResolveExe(baseDir, "scrcpy.exe");
        }

        private static string ResolveExe(string baseDir, string exeName)
        {
            string local = Path.Combine(baseDir, exeName);
            if (File.Exists(local)) return local;
            try
            {
                string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
                string[] dirs = pathEnv.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < dirs.Length; i++)
                {
                    try
                    {
                        string candidate = Path.Combine(dirs[i].Trim(), exeName);
                        if (File.Exists(candidate)) return candidate;
                    }
                    catch { }
                }
            }
            catch { }
            return local;
        }

        public bool HasAdb { get { return File.Exists(_adbPath); } }
        public bool HasScrcpy { get { return File.Exists(_scrcpyPath); } }

        private HashSet<string> _supportedFlagsCache;
        private DateTime _supportedFlagsStamp = DateTime.MinValue;

        public async Task<HashSet<string>> GetSupportedScrcpyFlagsAsync()
        {
            if (!HasScrcpy) return null;
            DateTime stamp = DateTime.MinValue;
            try { stamp = File.GetLastWriteTimeUtc(_scrcpyPath); } catch { }
            if (_supportedFlagsCache != null && stamp == _supportedFlagsStamp)
            {
                return _supportedFlagsCache;
            }

            string help = await RunCommandAsync(_scrcpyPath, "--help", 6000);
            if (string.IsNullOrEmpty(help) || help == "TIMEOUT" || help.StartsWith("ERROR:"))
            {
                return null;
            }
            var flags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            MatchCollection matches = Regex.Matches(help, @"(--[a-z0-9-]+)");
            for (int i = 0; i < matches.Count; i++)
            {
                flags.Add(matches[i].Groups[1].Value);
            }
            if (help.IndexOf("\"ambient\"", StringComparison.OrdinalIgnoreCase) >= 0
                || help.IndexOf("or ambient", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                flags.Add("ambient-render-fit");
            }
            _supportedFlagsCache = flags;
            _supportedFlagsStamp = stamp;
            return flags;
        }

        public string BaseDir { get { return _baseDir; } }
        public string AdbPath { get { return _adbPath; } }
        public string ScrcpyPath { get { return _scrcpyPath; } }

        private Task<string> RunCommandAsync(string exePath, string arguments, int timeoutMs)
        {
            return Task.Run(delegate
            {
                if (!File.Exists(exePath))
                {
                    return "ERROR: No se encontro " + Path.GetFileName(exePath);
                }

                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arguments,
                    WorkingDirectory = _baseDir,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                using (var proc = Process.Start(psi))
                {
                    var stdoutTask = proc.StandardOutput.ReadToEndAsync();
                    var stderrTask = proc.StandardError.ReadToEndAsync();
                    if (!proc.WaitForExit(timeoutMs))
                    {
                        try { proc.Kill(); } catch { }
                        return "TIMEOUT";
                    }
                    string outText = stdoutTask.Result;
                    string errText = stderrTask.Result;
                    if (!string.IsNullOrEmpty(errText) && string.IsNullOrEmpty(outText))
                    {
                        return errText;
                    }
                    if (!string.IsNullOrEmpty(errText))
                    {
                        return outText + "\n" + errText;
                    }
                    return outText;
                }
            });
        }

        public async Task<List<AdbDeviceInfo>> GetDevicesAsync()
        {
            var result = new List<AdbDeviceInfo>();
            string output = await RunCommandAsync(_adbPath, "devices -l", 6000);
            if (string.IsNullOrEmpty(output)) return result;

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("List of devices") || line.StartsWith("*")) continue;

                string[] parts = Regex.Split(line, @"\s+");
                if (parts.Length < 2) continue;

                string serial = parts[0];
                string state = parts[1];
                string transport = serial.Contains(":") ? "tcpip" : "usb";
                string model = "";
                for (int j = 2; j < parts.Length; j++)
                {
                    if (parts[j].StartsWith("model:"))
                    {
                        model = parts[j].Substring(6).Replace('_', ' ');
                        break;
                    }
                }

                result.Add(new AdbDeviceInfo
                {
                    Serial = serial,
                    State = state,
                    Transport = transport,
                    Model = model
                });
            }
            return result;
        }

        public async Task<DeviceTelemetry> GetTelemetryAsync(string serial)
        {
            var tel = new DeviceTelemetry();
            if (string.IsNullOrEmpty(serial)) return tel;

            string cmd = "-s \"" + serial + "\" shell \"getprop ro.product.marketname; echo ---; getprop ro.product.model; echo ---; getprop ro.build.version.release; echo ---; wm size; echo ---; dumpsys battery | grep -E 'level|status|temperature'; echo ---; settings get global force_desktop_mode_on_external_displays; echo ---; getprop ro.soc.model; getprop ro.hardware; echo ---; dumpsys display | grep -E 'renderFrameRate' | head -n 1\"";
            string output = await RunCommandAsync(_adbPath, cmd, 6000);
            if (string.IsNullOrEmpty(output) || output == "TIMEOUT") return tel;

            string[] sections = output.Split(new[] { "---" }, StringSplitOptions.None);
            if (sections.Length < 6) return tel;

            tel.Connected = true;
            tel.MarketName = sections[0].Trim();
            if (string.IsNullOrEmpty(tel.MarketName)) tel.MarketName = sections[1].Trim();
            if (string.IsNullOrEmpty(tel.MarketName)) tel.MarketName = "Android";
            tel.AndroidVersion = sections[2].Trim();

            string wmOut = sections[3].Trim();
            Match mSize = Regex.Match(wmOut, @"(\d+x\d+)");
            tel.Resolution = mSize.Success ? mSize.Groups[1].Value : "";

            string batOut = sections[4];
            Match mLvl = Regex.Match(batOut, @"level:\s*(\d+)");
            if (mLvl.Success)
            {
                int lvl;
                if (int.TryParse(mLvl.Groups[1].Value, out lvl)) tel.BatteryLevel = lvl;
            }
            Match mTemp = Regex.Match(batOut, @"temperature:\s*(\d+)");
            if (mTemp.Success)
            {
                int rawTemp;
                if (int.TryParse(mTemp.Groups[1].Value, out rawTemp)) tel.BatteryTempC = rawTemp / 10.0;
            }
            Match mStat = Regex.Match(batOut, @"status:\s*(\d+)");
            if (mStat.Success)
            {
                tel.IsCharging = (mStat.Groups[1].Value == "2" || mStat.Groups[1].Value == "5");
            }

            string ff = sections[5].Trim();
            tel.FreeformEnabled = (ff == "1");

            if (sections.Length >= 7)
            {
                string[] socLines = sections[6].Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                tel.SocName = socLines.Length > 0 ? socLines[0].Trim() : "";
            }
            if (sections.Length >= 8)
            {
                Match mHz = Regex.Match(sections[7], @"renderFrameRate\s+(\d+(?:\.\d+)?)");
                if (mHz.Success)
                {
                    double hz;
                    if (double.TryParse(mHz.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out hz))
                    {
                        tel.RefreshHz = (int)Math.Round(hz);
                    }
                }
            }
            return tel;
        }

        public int KillOrphanScrcpy()
        {
            return KillProcessesByName("scrcpy");
        }

        public async Task<string> CleanAdbSessionAsync()
        {
            var sb = new StringBuilder();
            int killedScrcpy = KillProcessesByName("scrcpy");
            if (killedScrcpy > 0) sb.AppendLine("Procesos scrcpy cerrados: " + killedScrcpy);

            string disc = await RunCommandAsync(_adbPath, "disconnect", 5000);
            if (!string.IsNullOrEmpty(disc)) sb.AppendLine(disc.Trim());

            string rec = await RunCommandAsync(_adbPath, "reconnect offline", 5000);
            if (!string.IsNullOrEmpty(rec)) sb.AppendLine(rec.Trim());

            if (disc == "TIMEOUT" || rec == "TIMEOUT")
            {
                sb.AppendLine("Daemon ADB bloqueado; aplicando reinicio completo...");
                sb.AppendLine(await RestartAdbAsync());
            }

            return sb.ToString().Trim();
        }

        public Task<string> DisconnectAllAsync()
        {
            return RunCommandAsync(_adbPath, "disconnect", 5000);
        }

        public async Task<string> RestartAdbAsync()
        {
            var sb = new StringBuilder();
            int killedScrcpy = KillProcessesByName("scrcpy");
            if (killedScrcpy > 0) sb.AppendLine("scrcpy terminados: " + killedScrcpy);

            await RunCommandAsync(_adbPath, "kill-server", 3500);
            await Task.Delay(350);

            int killedAdb = KillProcessesByName("adb");
            if (killedAdb > 0) sb.AppendLine("adb.exe forzados a cerrar: " + killedAdb);

            await Task.Delay(500);
            string started = await RunCommandAsync(_adbPath, "start-server", 10000);
            if (!string.IsNullOrEmpty(started)) sb.AppendLine(started.Trim());

            return sb.ToString().Trim();
        }

        private int KillProcessesByName(string procName)
        {
            int count = 0;
            try
            {
                var procs = Process.GetProcessesByName(procName);
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        if (!procs[i].HasExited)
                        {
                            procs[i].Kill();
                            procs[i].WaitForExit(1500);
                            count++;
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return count;
        }

        public Task<string> ReconnectOfflineAsync()
        {
            return RunCommandAsync(_adbPath, "reconnect offline", 5000);
        }

        public async Task<string> ConnectWifiAsync(string ipPort)
        {
            if (string.IsNullOrEmpty(ipPort)) return "ERROR: Escribe una IP (ej. 192.168.1.50 o 192.168.1.50:5555)";
            string target = ipPort.Trim();
            if (!target.Contains(":")) target = target + ":5555";
            return await RunCommandAsync(_adbPath, "connect \"" + target + "\"", 8000);
        }

        public async Task<string> PairWifiAsync(string ipPort, string pairingCode)
        {
            if (string.IsNullOrEmpty(ipPort) || string.IsNullOrEmpty(pairingCode))
            {
                return "ERROR: Debes indicar IP:Puerto de emparejamiento y el codigo de 6 digitos.";
            }
            return await RunCommandAsync(_adbPath, "pair \"" + ipPort.Trim() + "\" \"" + pairingCode.Trim() + "\"", 12000);
        }

        public async Task<string> GetPhoneWifiIpAsync(string serial)
        {
            if (string.IsNullOrEmpty(serial)) return "";
            string outText = await RunCommandAsync(_adbPath, "-s \"" + serial + "\" shell ip addr show wlan0", 5000);
            if (string.IsNullOrEmpty(outText)) return "";
            Match m = Regex.Match(outText, @"inet\s+(\d{1,3}(?:\.\d{1,3}){3})/");
            return m.Success ? m.Groups[1].Value : "";
        }

        public async Task<string> EnableTcpipFromUsbAsync(string usbSerial)
        {
            if (string.IsNullOrEmpty(usbSerial)) return "ERROR: No hay USB online.";
            string ip = await GetPhoneWifiIpAsync(usbSerial);
            await RunCommandAsync(_adbPath, "disconnect", 4000);
            string tcpOut = await RunCommandAsync(_adbPath, "-s \"" + usbSerial + "\" tcpip 5555", 7000);
            if (string.IsNullOrEmpty(ip))
            {
                return "TCPIP 5555 enviado (" + (tcpOut ?? "").Trim() + "), pero no se detecto IP en wlan0 (verifica que el Wi-Fi del telefono este conectado).";
            }
            await Task.Delay(1200);
            string connOut = await ConnectWifiAsync(ip + ":5555");
            return "IP=" + ip + ":5555 | " + (connOut ?? "").Trim();
        }

        public async Task<List<string>> ListVideoEncodersAsync(string serial, string codecFilter)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(_scrcpyPath) || !File.Exists(_scrcpyPath)) return list;
            string arg = string.IsNullOrEmpty(serial) ? "--list-encoders" : ("-s \"" + serial + "\" --list-encoders");
            string outText = await RunCommandAsync(_scrcpyPath, arg, 8000);
            if (string.IsNullOrEmpty(outText)) return list;
            string want = (codecFilter == "h265") ? "h265" : "h264";
            string[] lines = outText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                Match m = Regex.Match(lines[i], @"--video-codec=(\w+)\s+--video-encoder=([^\s]+)");
                if (m.Success)
                {
                    string c = m.Groups[1].Value.ToLowerInvariant();
                    string enc = m.Groups[2].Value.Trim();
                    if ((string.IsNullOrEmpty(codecFilter) || c == want) && !list.Contains(enc))
                    {
                        list.Add(enc);
                    }
                }
            }
            return list;
        }

        public async Task<List<string>> GetMdnsPairingEndpointsAsync()
        {
            var list = new List<string>();
            string outText = await RunCommandAsync(_adbPath, "mdns services", 4000);
            if (string.IsNullOrEmpty(outText)) return list;
            string[] lines = outText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Contains("_adb-tls-pairing._tcp"))
                {
                    Match m = Regex.Match(line, @"(\d{1,3}(?:\.\d{1,3}){3}:\d+)");
                    if (m.Success && !list.Contains(m.Groups[1].Value))
                    {
                        list.Add(m.Groups[1].Value);
                    }
                }
            }
            return list;
        }

        public async Task<List<string>> GetMdnsConnectEndpointsAsync()
        {
            var list = new List<string>();
            string outText = await RunCommandAsync(_adbPath, "mdns services", 4000);
            if (string.IsNullOrEmpty(outText)) return list;
            string[] lines = outText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Contains("_adb-tls-connect._tcp"))
                {
                    Match m = Regex.Match(line, @"(\d{1,3}(?:\.\d{1,3}){3}:\d+)");
                    if (m.Success && !list.Contains(m.Groups[1].Value))
                    {
                        list.Add(m.Groups[1].Value);
                    }
                }
            }
            return list;
        }

        public async Task<string> TryConnectMdnsAsync()
        {
            var eps = await GetMdnsConnectEndpointsAsync();
            for (int i = 0; i < eps.Count; i++)
            {
                string res = await ConnectWifiAsync(eps[i]);
                if (!string.IsNullOrEmpty(res) && (res.IndexOf("connected", StringComparison.OrdinalIgnoreCase) >= 0 || res.IndexOf("already connected", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return eps[i];
                }
            }
            return "";
        }

        public string GetExternalAdbConflictNotice()
        {
            try
            {
                var alerts = new List<string>();
                string[] known = new[] { "nectarlink-desktop", "AndroidStudio", "studio64", "HD-Player", "LdVBoxHeadless" };
                for (int i = 0; i < known.Length; i++)
                {
                    var p = Process.GetProcessesByName(known[i]);
                    if (p != null && p.Length > 0) alerts.Add(known[i] + ".exe (PID " + p[0].Id + ")");
                }
                var adbs = Process.GetProcessesByName("adb");
                for (int i = 0; i < adbs.Length; i++)
                {
                    try
                    {
                        string path = adbs[i].MainModule != null ? adbs[i].MainModule.FileName : "";
                        if (!string.IsNullOrEmpty(path) && !path.StartsWith(_baseDir, StringComparison.OrdinalIgnoreCase))
                        {
                            alerts.Add("Otro adb.exe externo (" + path + ")");
                        }
                    }
                    catch { }
                }
                return string.Join(", ", alerts.ToArray());
            }
            catch { return ""; }
        }

        public async Task<DesktopSnapshot> SnapshotDesktopSettingsAsync(string serial)
        {
            var snap = new DesktopSnapshot();
            string cmd = "-s \"" + serial + "\" shell \"settings get global force_desktop_mode_on_external_displays; echo ---; settings get global enable_freeform_support; echo ---; settings get global enable_non_resizable_multi_window\"";
            string output = await RunCommandAsync(_adbPath, cmd, 5000);
            if (string.IsNullOrEmpty(output) || output == "TIMEOUT") return null;

            string[] parts = output.Split(new[] { "---" }, StringSplitOptions.None);
            if (parts.Length < 3) return null;

            snap.HasPendingRestore = true;
            snap.OrigForceDesktop = parts[0].Trim();
            snap.OrigFreeform = parts[1].Trim();
            snap.OrigNonResizable = parts[2].Trim();
            return snap;
        }

        public async Task<string> EnableCleanDesktopTaskbarAsync(string serial)
        {
            string cmd = "-s \"" + serial + "\" shell \"settings put global force_desktop_mode_on_external_displays 1; settings put global enable_freeform_support 0; settings put global enable_non_resizable_multi_window 1\"";
            return await RunCommandAsync(_adbPath, cmd, 5000);
        }

        private string BuildSettingRestoreCmd(string key, string origVal)
        {
            if (string.IsNullOrEmpty(origVal) || origVal == "null")
            {
                return "settings delete global " + key;
            }
            return "settings put global " + key + " " + origVal;
        }

        public async Task<string> RestoreDesktopSettingsAsync(string serial, DesktopSnapshot snap)
        {
            if (snap == null) return "";
            string c1 = BuildSettingRestoreCmd("force_desktop_mode_on_external_displays", snap.OrigForceDesktop);
            string c2 = BuildSettingRestoreCmd("enable_freeform_support", snap.OrigFreeform);
            string c3 = BuildSettingRestoreCmd("enable_non_resizable_multi_window", string.IsNullOrEmpty(snap.OrigNonResizable) || snap.OrigNonResizable == "null" ? "0" : snap.OrigNonResizable);
            string cmd = "-s \"" + serial + "\" shell \"" + c1 + "; " + c2 + "; " + c3 + "\"";
            return await RunCommandAsync(_adbPath, cmd, 5000);
        }

        public async Task<string> ResetDesktopSettingsToCleanAsync(string serial)
        {
            string cmd = "-s \"" + serial + "\" shell \"settings delete global force_desktop_mode_on_external_displays; settings delete global enable_freeform_support; settings put global enable_non_resizable_multi_window 0\"";
            return await RunCommandAsync(_adbPath, cmd, 5000);
        }

        public async Task<string> OpenPhysicalKeyboardSettingsAsync(string serial)
        {
            string cmd = "-s \"" + serial + "\" shell am start -a android.settings.HARD_KEYBOARD_SETTINGS";
            return await RunCommandAsync(_adbPath, cmd, 5000);
        }

        public Task<string> CaptureScreenshotAsync(string serial, string outputPath)
        {
            return Task.Run(delegate
            {
                var psi = new ProcessStartInfo
                {
                    FileName = _adbPath,
                    Arguments = "-s \"" + serial + "\" exec-out screencap -p",
                    WorkingDirectory = _baseDir,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var proc = Process.Start(psi))
                using (var ms = new MemoryStream())
                {
                    proc.StandardOutput.BaseStream.CopyTo(ms);
                    string err = proc.StandardError.ReadToEnd();
                    proc.WaitForExit(10000);
                    byte[] bytes = ms.ToArray();
                    if (bytes.Length < 100)
                    {
                        return "ERROR: " + (string.IsNullOrEmpty(err) ? "Captura vacia" : err);
                    }
                    File.WriteAllBytes(outputPath, bytes);
                    return "OK";
                }
            });
        }

        public async Task<string> InstallApkOrPushFileAsync(string serial, string localPath)
        {
            if (localPath.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            {
                return await RunCommandAsync(_adbPath, "-s \"" + serial + "\" install -r \"" + localPath + "\"", 60000);
            }
            string fileName = Path.GetFileName(localPath);
            return await RunCommandAsync(_adbPath, "-s \"" + serial + "\" push \"" + localPath + "\" \"/sdcard/Download/" + fileName + "\"", 60000);
        }

        public async Task<List<AndroidAppItem>> GetInstalledAppsAsync(string serial)
        {
            var apps = new List<AndroidAppItem>();
            string output = await RunCommandAsync(_scrcpyPath, "-s \"" + serial + "\" --list-apps", 20000);
            if (string.IsNullOrEmpty(output)) return apps;

            string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i];
                if (raw.StartsWith(" * ") || raw.StartsWith(" - "))
                {
                    string body = raw.Substring(3).Trim();
                    int lastSpace = body.LastIndexOf(' ');
                    if (lastSpace > 0)
                    {
                        string name = body.Substring(0, lastSpace).Trim();
                        string pkg = body.Substring(lastSpace + 1).Trim();
                        if (!string.IsNullOrEmpty(pkg) && pkg.Contains("."))
                        {
                            apps.Add(new AndroidAppItem { DisplayName = name, PackageName = pkg });
                        }
                    }
                }
            }
            return apps;
        }

        public Process StartScrcpy(string arguments, string priorityName, Action<string> onOutput, Action<int> onExit)
        {
            var psi = new ProcessStartInfo
            {
                FileName = _scrcpyPath,
                Arguments = arguments,
                WorkingDirectory = _baseDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            var proc = new Process();
            proc.StartInfo = psi;
            proc.EnableRaisingEvents = true;

            proc.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
            {
                if (e.Data != null && onOutput != null) onOutput(e.Data);
            };
            proc.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
            {
                if (e.Data != null && onOutput != null) onOutput(e.Data);
            };
            proc.Exited += delegate
            {
                int code = -1;
                try { code = proc.ExitCode; } catch { }
                if (onExit != null) onExit(code);
            };

            proc.Start();
            try
            {
                if (priorityName == "High") proc.PriorityClass = ProcessPriorityClass.High;
                else if (priorityName == "AboveNormal") proc.PriorityClass = ProcessPriorityClass.AboveNormal;
                else proc.PriorityClass = ProcessPriorityClass.Normal;
            }
            catch { }

            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            return proc;
        }
    }
}
