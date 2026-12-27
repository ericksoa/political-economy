"""Serve the rent-control demo at http://127.0.0.1:8765/."""

from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path


DEMO = Path(__file__).resolve().with_name("rent-control.html")


class DemoHandler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        pass

    def do_GET(self):
        if self.path.partition("?")[0] not in ("/", "/rent-control.html") or DEMO.is_symlink():
            self.send_error(404)
            return
        try:
            content = DEMO.read_bytes()
        except OSError:
            self.send_error(404)
            return
        self.send_response(200)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.send_header("Content-Length", str(len(content)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        if self.command == "GET":
            self.wfile.write(content)

    do_HEAD = do_GET


if __name__ == "__main__":
    with ThreadingHTTPServer(("127.0.0.1", 8765), DemoHandler) as server:
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass
