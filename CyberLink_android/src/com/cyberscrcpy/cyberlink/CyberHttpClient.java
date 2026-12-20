package com.cyberscrcpy.cyberlink;

import android.content.Context;
import android.net.DhcpInfo;
import android.net.wifi.WifiManager;
import org.json.JSONObject;
import java.io.BufferedReader;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.net.DatagramPacket;
import java.net.DatagramSocket;
import java.net.HttpURLConnection;
import java.net.Inet4Address;
import java.net.InetAddress;
import java.net.NetworkInterface;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.Collections;
import java.util.Enumeration;

public class CyberHttpClient {

    public static class DiscoveryResult {
        public String host;
        public String ip;
        public int port;
    }

    public static String getLocalWifiIp(Context ctx) {
        try {
            // Modern Android-safe scan: prefer active Wi-Fi interface (wlan*)
            String fallback = "";
            Enumeration<NetworkInterface> ifaces = NetworkInterface.getNetworkInterfaces();
            for (NetworkInterface nif : Collections.list(ifaces)) {
                if (!nif.isUp() || nif.isLoopback()) continue;
                String name = nif.getName() != null ? nif.getName().toLowerCase() : "";
                Enumeration<InetAddress> addrs = nif.getInetAddresses();
                for (InetAddress addr : Collections.list(addrs)) {
                    if (addr instanceof Inet4Address && !addr.isLoopbackAddress()) {
                        String host = addr.getHostAddress();
                        if (host == null || host.startsWith("169.254.")) continue;
                        if (name.startsWith("wlan") || name.startsWith("wifi")) return host;
                        if (fallback.isEmpty()) fallback = host;
                    }
                }
            }
            if (!fallback.isEmpty()) return fallback;

            WifiManager wm = (WifiManager) ctx.getApplicationContext().getSystemService(Context.WIFI_SERVICE);
            if (wm != null) {
                int ipInt = wm.getConnectionInfo().getIpAddress();
                if (ipInt != 0) {
                    return (ipInt & 0xff) + "." + ((ipInt >> 8) & 0xff) + "."
                         + ((ipInt >> 16) & 0xff) + "." + ((ipInt >> 24) & 0xff);
                }
            }
        } catch (Exception ignored) {}
        return "";
    }

    private static InetAddress getBroadcastAddress(Context ctx) {
        try {
            WifiManager wm = (WifiManager) ctx.getApplicationContext().getSystemService(Context.WIFI_SERVICE);
            if (wm != null) {
                DhcpInfo dhcp = wm.getDhcpInfo();
                if (dhcp != null && dhcp.netmask != 0) {
                    int broadcast = (dhcp.ipAddress & dhcp.netmask) | ~dhcp.netmask;
                    byte[] quads = new byte[4];
                    for (int k = 0; k < 4; k++) {
                        quads[k] = (byte) ((broadcast >> (k * 8)) & 0xFF);
                    }
                    return InetAddress.getByAddress(quads);
                }
            }
        } catch (Exception ignored) {}
        return null;
    }

    public static DiscoveryResult discoverPcOnLan(Context ctx) throws Exception {
        DatagramSocket socket = new DatagramSocket();
        socket.setBroadcast(true);
        socket.setSoTimeout(2000);
        try {
            byte[] req = "CYBERLINK_DISCOVER".getBytes(StandardCharsets.UTF_8);
            InetAddress subnetBcast = getBroadcastAddress(ctx);
            if (subnetBcast != null) {
                socket.send(new DatagramPacket(req, req.length, subnetBcast, 8766));
            }
            socket.send(new DatagramPacket(req, req.length, InetAddress.getByName("255.255.255.255"), 8766));

            byte[] buf = new byte[2048];
            DatagramPacket resp = new DatagramPacket(buf, buf.length);
            socket.receive(resp);
            String raw = new String(resp.getData(), 0, resp.getLength(), StandardCharsets.UTF_8);
            JSONObject obj = new JSONObject(raw);
            DiscoveryResult res = new DiscoveryResult();
            res.host = obj.optString("host", "PC");
            res.ip = obj.optString("ip", resp.getAddress().getHostAddress());
            res.port = obj.optInt("port", 8765);
            return res;
        } finally {
            socket.close();
        }
    }

    public static JSONObject getStatus(String ip, int port, String pin) throws Exception {
        return request("GET", "http://" + ip + ":" + port + "/status", pin, null);
    }

    public static JSONObject postAction(String ip, int port, String pin, JSONObject body) throws Exception {
        return request("POST", "http://" + ip + ":" + port + "/action", pin, body);
    }

    private static JSONObject request(String method, String urlStr, String pin, JSONObject body) throws Exception {
        HttpURLConnection conn = null;
        try {
            URL url = new URL(urlStr);
            conn = (HttpURLConnection) url.openConnection();
            conn.setRequestMethod(method);
            conn.setConnectTimeout(3500);
            conn.setReadTimeout(12000);
            conn.setRequestProperty("X-Cyber-Pin", pin == null ? "" : pin.trim());
            if (body != null) {
                conn.setDoOutput(true);
                conn.setRequestProperty("Content-Type", "application/json; charset=utf-8");
                byte[] data = body.toString().getBytes(StandardCharsets.UTF_8);
                OutputStream os = conn.getOutputStream();
                os.write(data);
                os.flush();
                os.close();
            }

            int code = conn.getResponseCode();
            InputStream is = (code >= 200 && code < 400) ? conn.getInputStream() : conn.getErrorStream();
            StringBuilder sb = new StringBuilder();
            if (is != null) {
                BufferedReader br = new BufferedReader(new InputStreamReader(is, StandardCharsets.UTF_8));
                String line;
                while ((line = br.readLine()) != null) sb.append(line);
                br.close();
            }
            if (code == 401) {
                throw new Exception("PIN incorrecto (401). Verifica el PIN en CyberScrcpy.exe.");
            }
            if (code >= 400) {
                throw new Exception("HTTP " + code + ": " + sb.toString());
            }
            return new JSONObject(sb.toString());
        } finally {
            if (conn != null) conn.disconnect();
        }
    }
}
