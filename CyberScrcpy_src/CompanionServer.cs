using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace CyberScrcpy
{
    public class CompanionStatusSnapshot
    {
        public string host { get; set; }
        public string lanIp { get; set; }
        public int port { get; set; }
        public bool usbOnline { get; set; }
        public bool wifiOnline { get; set; }
        public bool offline { get; set; }
        public string usbSerial { get; set; }
        public string wifiSerial { get; set; }
        public bool streaming { get; set; }
        public string activeProfile { get; set; }
        public string activeLinkMode { get; set; }
        public string activeDevice { get; set; }
        public string language { get; set; }
        public List<string> profiles { get; set; }
        public List<string> mdnsEndpoints { get; set; }
        public string conflictWarning { get; set; }
    }

    public class CompanionActionRequest
    {
        public string action { get; set; }
        public string link { get; set; }
        public string profile { get; set; }
        public string phoneIp { get; set; }
        public string ipPort { get; set; }
        public string code { get; set; }
    }

    public class CompanionServer
    {
        public const int DiscoveryUdpPort = 8766;

        private readonly Func<string> _getPin;
        private readonly Func<Task<CompanionStatusSnapshot>> _getStatusAsync;
        private readonly Func<CompanionActionRequest, Task<string>> _handleActionAsync;
        private readonly Action<string> _log;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        private TcpListener _tcp;
        private UdpClient _udp;
        private CancellationTokenSource _cts;
        private int _httpPort = 8765;

        public bool IsRunning { get; private set; }
        public int HttpPort { get { return _httpPort; } }

        public CompanionServer(
            Func<string> getPin,
            Func<Task<CompanionStatusSnapshot>> getStatusAsync,
            Func<CompanionActionRequest, Task<string>> handleActionAsync,
            Action<string> log)
        {
            _getPin = getPin;
            _getStatusAsync = getStatusAsync;
            _handleActionAsync = handleActionAsync;
            _log = log;
        }

        public static string GetLocalLanIp()
        {
            try
            {
                string fallback = "";
                var nics = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nics.Length; i++)
                {
                    var nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                    string desc = (nic.Description + " " + nic.Name).ToLowerInvariant();
                    if (desc.Contains("virtual") || desc.Contains("vmware") || desc.Contains("vbox") || desc.Contains("hyper-v") || desc.Contains("wsl"))
                        continue;

                    var props = nic.GetIPProperties();
                    if (props == null) continue;
                    for (int j = 0; j < props.UnicastAddresses.Count; j++)
                    {
                        var addr = props.UnicastAddresses[j];
                        if (addr.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string s = addr.Address.ToString();
                        if (s.StartsWith("169.254.")) continue;
                        if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) return s;
                        if (string.IsNullOrEmpty(fallback)) fallback = s;
                    }
                }
                if (!string.IsNullOrEmpty(fallback)) return fallback;
            }
            catch { }
            return "127.0.0.1";
        }

        public void Start(int httpPort)
        {
            Stop();
            _httpPort = httpPort > 1024 && httpPort < 65535 ? httpPort : 8765;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            try
            {
                _tcp = new TcpListener(IPAddress.Any, _httpPort);
                _tcp.Start();
                IsRunning = true;
                Task.Run(delegate { AcceptHttpLoopAsync(token); });
            }
            catch (Exception ex)
            {
                IsRunning = false;
                if (_log != null) _log("[CYBERLINK] Error iniciando HTTP :" + _httpPort + " -> " + ex.Message);
                return;
            }

            try
            {
                _udp = new UdpClient(DiscoveryUdpPort);
                _udp.EnableBroadcast = true;
                Task.Run(delegate { UdpDiscoveryLoopAsync(token); });
            }
            catch (Exception ex)
            {
                if (_log != null) _log("[CYBERLINK] Aviso UDP :" + DiscoveryUdpPort + " -> " + ex.Message);
            }

            if (_log != null)
            {
                _log("[CYBERLINK] Servidor activo en " + GetLocalLanIp() + ":" + _httpPort + " (UDP discovery :" + DiscoveryUdpPort + ")");
            }
        }

        public void Stop()
        {
            IsRunning = false;
            try { if (_cts != null) _cts.Cancel(); } catch { }
            try { if (_tcp != null) _tcp.Stop(); } catch { }
            try { if (_udp != null) _udp.Close(); } catch { }
            _tcp = null;
            _udp = null;
        }

        private async void UdpDiscoveryLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested && _udp != null)
            {
                bool backoff = false;
                try
                {
                    var res = await _udp.ReceiveAsync();
                    string msg = Encoding.UTF8.GetString(res.Buffer).Trim();
                    if (msg.StartsWith("CYBERLINK_DISCOVER"))
                    {
                        var info = new Dictionary<string, object>();
                        info["app"] = "CyberScrcpy";
                        info["host"] = Environment.MachineName;
                        info["ip"] = GetLocalLanIp();
                        info["port"] = _httpPort;
                        info["requiresPin"] = true;
                        byte[] payload = Encoding.UTF8.GetBytes(_json.Serialize(info));
                        await _udp.SendAsync(payload, payload.Length, res.RemoteEndPoint);
                    }
                }
                catch
                {
                    if (token.IsCancellationRequested) break;
                    backoff = true;
                }
                if (backoff) await Task.Delay(200);
            }
        }

        private async void AcceptHttpLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested && _tcp != null)
            {
                bool backoff = false;
                try
                {
                    var client = await _tcp.AcceptTcpClientAsync();
                    var unused = HandleHttpClientAsync(client);
                }
                catch
                {
                    if (token.IsCancellationRequested) break;
                    backoff = true;
                }
                if (backoff) await Task.Delay(100);
            }
        }

        private async Task HandleHttpClientAsync(TcpClient client)
        {
            using (client)
            {
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 5000;
                var stream = client.GetStream();
                var buffer = new byte[8192];
                int totalRead = 0;
                int headerEnd = -1;

                while (totalRead < buffer.Length)
                {
                    int n = await stream.ReadAsync(buffer, totalRead, buffer.Length - totalRead);
                    if (n <= 0) break;
                    totalRead += n;
                    string soFar = Encoding.UTF8.GetString(buffer, 0, totalRead);
                    headerEnd = soFar.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                    if (headerEnd >= 0) break;
                }
                if (headerEnd < 0) return;

                string headerStr = Encoding.UTF8.GetString(buffer, 0, headerEnd);
                string[] lines = headerStr.Split(new[] { "\r\n" }, StringSplitOptions.None);
                if (lines.Length == 0) return;

                string[] reqParts = lines[0].Split(' ');
                if (reqParts.Length < 2) return;
                string method = reqParts[0].ToUpperInvariant();
                string rawTarget = reqParts[1];

                int contentLen = 0;
                string providedPin = "";
                for (int i = 1; i < lines.Length; i++)
                {
                    int colon = lines[i].IndexOf(':');
                    if (colon <= 0) continue;
                    string hk = lines[i].Substring(0, colon).Trim().ToLowerInvariant();
                    string hv = lines[i].Substring(colon + 1).Trim();
                    if (hk == "content-length") int.TryParse(hv, out contentLen);
                    else if (hk == "x-cyber-pin") providedPin = hv;
                }

                string path = rawTarget;
                string query = "";
                int qIdx = rawTarget.IndexOf('?');
                if (qIdx >= 0)
                {
                    path = rawTarget.Substring(0, qIdx);
                    query = rawTarget.Substring(qIdx + 1);
                }

                if (string.IsNullOrEmpty(providedPin) && !string.IsNullOrEmpty(query))
                {
                    providedPin = ExtractQueryParam(query, "pin");
                }

                int byteHeaderEnd = Encoding.UTF8.GetByteCount(headerStr) + 4;
                int bodyAlready = Math.Max(0, totalRead - byteHeaderEnd);
                string body = "";
                if (contentLen > 0 && contentLen < 65536)
                {
                    byte[] bodyBytes = new byte[contentLen];
                    int copyNow = Math.Min(bodyAlready, contentLen);
                    if (copyNow > 0) Array.Copy(buffer, byteHeaderEnd, bodyBytes, 0, copyNow);
                    int rem = contentLen - copyNow;
                    int pos = copyNow;
                    while (rem > 0)
                    {
                        int n = await stream.ReadAsync(bodyBytes, pos, rem);
                        if (n <= 0) break;
                        pos += n;
                        rem -= n;
                    }
                    body = Encoding.UTF8.GetString(bodyBytes, 0, pos);
                }

                if (path == "/ping")
                {
                    var pong = new Dictionary<string, object>();
                    pong["ok"] = true;
                    pong["host"] = Environment.MachineName;
                    pong["ip"] = GetLocalLanIp();
                    pong["port"] = _httpPort;
                    await WriteJsonAsync(stream, 200, "OK", _json.Serialize(pong));
                    return;
                }

                string expectedPin = _getPin != null ? _getPin() : "";
                if (!string.Equals(providedPin, expectedPin, StringComparison.Ordinal))
                {
                    await WriteJsonAsync(stream, 401, "Unauthorized", "{\"ok\":false,\"error\":\"PIN incorrecto\"}");
                    return;
                }

                if (method == "GET" && path == "/status")
                {
                    var st = await _getStatusAsync();
                    await WriteJsonAsync(stream, 200, "OK", _json.Serialize(st));
                    return;
                }

                if (method == "POST" && path == "/action")
                {
                    CompanionActionRequest act = null;
                    try { act = _json.Deserialize<CompanionActionRequest>(body); } catch { }
                    if (act == null) act = new CompanionActionRequest();
                    string msg = await _handleActionAsync(act);
                    var resp = new Dictionary<string, object>();
                    resp["ok"] = !msg.StartsWith("ERROR", StringComparison.OrdinalIgnoreCase);
                    resp["message"] = msg;
                    await WriteJsonAsync(stream, 200, "OK", _json.Serialize(resp));
                    return;
                }

                await WriteJsonAsync(stream, 404, "Not Found", "{\"ok\":false,\"error\":\"Endpoint no encontrado\"}");
            }
        }

        private static string ExtractQueryParam(string query, string key)
        {
            string[] pairs = query.Split('&');
            for (int i = 0; i < pairs.Length; i++)
            {
                int eq = pairs[i].IndexOf('=');
                if (eq > 0 && pairs[i].Substring(0, eq).Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    return Uri.UnescapeDataString(pairs[i].Substring(eq + 1));
                }
            }
            return "";
        }

        private static async Task WriteJsonAsync(NetworkStream stream, int code, string status, string jsonBody)
        {
            byte[] bodyBytes = Encoding.UTF8.GetBytes(jsonBody);
            string headers =
                "HTTP/1.1 " + code + " " + status + "\r\n" +
                "Content-Type: application/json; charset=utf-8\r\n" +
                "Content-Length: " + bodyBytes.Length + "\r\n" +
                "Connection: close\r\n\r\n";
            byte[] headerBytes = Encoding.UTF8.GetBytes(headers);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length);
            await stream.WriteAsync(bodyBytes, 0, bodyBytes.Length);
        }
    }
}
