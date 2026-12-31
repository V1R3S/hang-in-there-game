"""Shows a web build in the browser and prints the address for a phone in the same Wi-Fi.
  python tools/serve.py [folder] [port] [--no-open]"""
import functools, http.server, os, socket, sys, webbrowser
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

UNPACKED = {}

class H(http.server.SimpleHTTPRequestHandler):
    extensions_map = {**http.server.SimpleHTTPRequestHandler.extensions_map, '.js': 'application/javascript', '.wasm': 'application/wasm', '.data': 'application/octet-stream'}
    def guess_type(self, p):
        for e in ('.br', '.gz'):
            if p.endswith(e): p = p[:-3]
        return super().guess_type(p)
    def do_GET(self):                                         # phones refuse Brotli without https, so unpack it for them here
        p = self.translate_path(self.path)
        self.plain = p.endswith('.br') and 'br' not in self.headers.get('Accept-Encoding', '')
        if not self.plain or not os.path.exists(p): return super().do_GET()
        import brotli
        if p not in UNPACKED: UNPACKED[p] = brotli.decompress(open(p, 'rb').read())
        b = UNPACKED[p]; self.send_response(200); self.send_header('Content-Type', self.guess_type(p)); self.send_header('Content-Length', str(len(b)))
        self.end_headers(); self.wfile.write(b)
    plain = False
    def end_headers(self):                                    # the same headers that itch.io sends
        p = self.path.split('?')[0]
        if p.endswith('.br') and not self.plain: self.send_header('Content-Encoding', 'br')
        if p.endswith('.gz'): self.send_header('Content-Encoding', 'gzip')
        self.send_header('Cache-Control', 'no-store'); super().end_headers()
    def log_message(self, *a): pass

def address():
    s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    try: s.connect(('10.255.255.255', 1)); return s.getsockname()[0]
    except OSError: return '127.0.0.1'
    finally: s.close()

class Server(http.server.ThreadingHTTPServer): allow_reuse_address = False      # or Windows lets two games share one port
def server(folder, port): return Server(('0.0.0.0', port), functools.partial(H, directory=folder))

if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if not x.startswith('--')]
    folder = os.path.abspath(a[0]) if a else f'{ROOT}/builds/final/web'; port = int(a[1]) if len(a) > 1 else 8080
    page = next((x[7:] for x in sys.argv if x.startswith('--page=')), '')
    if not os.path.exists(f'{folder}/index.html'): sys.exit(f'There is no game in {folder}. Make one with: tools\\make final')
    for i in range(20):                                       # the port may be taken: try the next one
        try: srv = server(folder, port); break
        except OSError: port += 1
    print(f'\n  On this computer:             http://localhost:{port}/{page}\n  On your phone (same Wi-Fi):   http://{address()}:{port}/{page}\n\n  Close this window to stop.\n', flush=True)
    if '--no-open' not in sys.argv: webbrowser.open(f'http://localhost:{port}/{page}')
    try: srv.serve_forever()
    except KeyboardInterrupt: pass
