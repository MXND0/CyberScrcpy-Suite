"""Pure-stdlib CyberLink companion server (HTTP TCP 8765 + UDP 8766 discovery).

100% protocol-compatible with CyberLink.apk (same endpoints, JSON fields, and X-Cyber-Pin).
"""

from __future__ import annotations
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from typing import Callable, Dict, Optional
from urllib.parse import parse_qs, urlparse
import json
import socket
import threading


DISCOVERY_UDP_PORT = 8766


def get_local_lan_ip() -> str:
    try:
        sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        try:
            sock.connect(("8.8.8.8", 80))
            ip = sock.getsockname()[0]
            if ip and not ip.startswith("127."):
                return ip
        finally:
            sock.close()
    except Exception:
        pass
    try:
        ip = socket.gethostbyname(socket.gethostname())
        if ip and not ip.startswith("127."):
            return ip
    except Exception:
        pass
    return "127.0.0.1"


class CompanionServer:
    def __init__(
        self,
        get_pin: Callable[[], str],
        get_status: Callable[[], Dict],
        handle_action: Callable[[Dict], str],
        log: Optional[Callable[[str], None]] = None,
    ):
        self._get_pin = get_pin
        self._get_status = get_status
        self._handle_action = handle_action
        self._log = log
        self._httpd: Optional[ThreadingHTTPServer] = None
        self._udp_sock: Optional[socket.socket] = None
        self._running = False
        self.http_port = 8765

    @property
    def is_running(self) -> bool:
        return self._running

    def start(self, http_port: int = 8765) -> None:
        self.stop()
        self.http_port = http_port if 1024 < http_port < 65535 else 8765
        parent = self

        class Handler(BaseHTTPRequestHandler):
            def log_message(self, fmt, *args):
                return

            def _send_json(self, code: int, payload: Dict) -> None:
                data = json.dumps(payload).encode("utf-8")
                self.send_response(code)
                self.send_header("Content-Type", "application/json; charset=utf-8")
                self.send_header("Content-Length", str(len(data)))
                self.send_header("Connection", "close")
                self.end_headers()
                self.wfile.write(data)

            def _check_pin(self, query: Dict) -> bool:
                expected = (parent._get_pin() or "").strip()
                got = (self.headers.get("X-Cyber-Pin") or "").strip()
                if not got and "pin" in query:
                    got = query["pin"][0].strip()
                return bool(expected) and got == expected

            def do_GET(self) -> None:
                parsed = urlparse(self.path)
                query = parse_qs(parsed.query)
                if parsed.path == "/ping":
                    self._send_json(200, {
                        "ok": True,
                        "host": socket.gethostname(),
                        "ip": get_local_lan_ip(),
                        "port": parent.http_port,
                    })
                    return
                if parsed.path == "/status":
                    if not self._check_pin(query):
                        self._send_json(401, {"ok": False, "error": "Unauthorized"})
                        return
                    try:
                        self._send_json(200, parent._get_status())
                    except Exception as ex:
                        self._send_json(500, {"ok": False, "error": str(ex)})
                    return
                self._send_json(404, {"ok": False, "error": "Not found"})

            def do_POST(self) -> None:
                parsed = urlparse(self.path)
                query = parse_qs(parsed.query)
                if parsed.path != "/action":
                    self._send_json(404, {"ok": False, "error": "Not found"})
                    return
                if not self._check_pin(query):
                    self._send_json(401, {"ok": False, "error": "Unauthorized"})
                    return
                try:
                    length = int(self.headers.get("Content-Length", "0"))
                except ValueError:
                    length = 0
                raw = self.rfile.read(min(length, 65536)) if length > 0 else b"{}"
                try:
                    req = json.loads(raw.decode("utf-8"))
                except Exception:
                    self._send_json(400, {"ok": False, "error": "Invalid JSON"})
                    return
                try:
                    msg = parent._handle_action(req)
                    self._send_json(200, {"ok": True, "message": msg})
                except Exception as ex:
                    self._send_json(500, {"ok": False, "error": str(ex)})

        try:
            self._httpd = ThreadingHTTPServer(("0.0.0.0", self.http_port), Handler)
            self._running = True
            threading.Thread(target=self._httpd.serve_forever, daemon=True).start()
        except Exception as ex:
            self._running = False
            if self._log:
                self._log(f"[CYBERLINK] HTTP :{self.http_port} error -> {ex}")
            return

        try:
            sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
            sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
            sock.setsockopt(socket.SOL_SOCKET, socket.SO_BROADCAST, 1)
            sock.bind(("0.0.0.0", DISCOVERY_UDP_PORT))
            sock.settimeout(1.0)
            self._udp_sock = sock
            threading.Thread(target=self._udp_loop, daemon=True).start()
        except Exception as ex:
            if self._log:
                self._log(f"[CYBERLINK] UDP :{DISCOVERY_UDP_PORT} notice -> {ex}")

        if self._log:
            self._log(f"[CYBERLINK] Active on {get_local_lan_ip()}:{self.http_port} (UDP :{DISCOVERY_UDP_PORT})")

    def _udp_loop(self) -> None:
        while self._running and self._udp_sock is not None:
            try:
                data, addr = self._udp_sock.recvfrom(2048)
                msg = data.decode("utf-8", errors="ignore").strip()
                if msg.startswith("CYBERLINK_DISCOVER"):
                    payload = json.dumps({
                        "app": "CyberScrcpy",
                        "host": socket.gethostname(),
                        "ip": get_local_lan_ip(),
                        "port": self.http_port,
                        "requiresPin": True,
                    }).encode("utf-8")
                    self._udp_sock.sendto(payload, addr)
            except socket.timeout:
                continue
            except OSError:
                break
            except Exception:
                continue

    def stop(self) -> None:
        self._running = False
        if self._httpd is not None:
            try:
                self._httpd.shutdown()
                self._httpd.server_close()
            except Exception:
                pass
            self._httpd = None
        if self._udp_sock is not None:
            try:
                self._udp_sock.close()
            except Exception:
                pass
            self._udp_sock = None
