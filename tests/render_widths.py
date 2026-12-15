#!/usr/bin/env python3
"""Layout check at phone and desktop widths.

Renders each role's main screens at 390 and 1400 wide and checks three things:
no sideways overflow, every stat card keeps its label and value, and nothing slides
under the header.

    Excel__Path=/tmp/copy.xlsx ASPNETCORE_URLS=http://127.0.0.1:5199 \
        dotnet run --project oust-university-system/backend/src/Oust.Api -c Release
    python3 tests/render_widths.py http://127.0.0.1:5199

Needs google-chrome on PATH. Exit code 1 if any check fails.
"""
import functools
import http.server
import json
import os
import socketserver
import subprocess
import sys
import tempfile
import threading
import urllib.parse
import urllib.request

API = (sys.argv[1] if len(sys.argv) > 1 else "http://127.0.0.1:5199").rstrip("/")
PORT = int(os.environ.get("PORT", "5196"))
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FE = os.path.join(REPO, "oust-university-system", "frontend")
CHROME = os.environ.get("CHROME", "google-chrome")
COMBOS = [
    ("Admin", "admin", "Xaster@00", ["dashboard", "fees", "warn"]),
    ("Student", "CS-1-0001", os.environ.get("OUST_STUDENT_PASSWORD", ""), ["dashboard", "warnings"]),
    ("Doctor", "DR-CS-01", os.environ.get("OUST_DOCTOR_PASSWORD", ""), ["dashboard", "warn"]),
    ("Ta", "TA-CS-01", os.environ.get("OUST_TA_PASSWORD", ""), ["dashboard"]),
]
HARNESS = """<html><body style="margin:0"><iframe id="f" style="border:0;width:100%%;height:100vh"></iframe>
<script>
localStorage.setItem('oust.config', JSON.stringify({base:'%(api)s',mode:'api'}));
localStorage.setItem('oust.token','%(token)s');
var f=document.getElementById('f'); f.src='/index.html#/%(view)s';
setTimeout(function(){
  var out={problems:[]};
  try{
    var d=f.contentDocument,w=f.contentWindow;
    if(d.documentElement.scrollWidth>w.innerWidth+2) out.problems.push('sideways overflow');
    var st=d.querySelectorAll('.stat');
    for(var i=0;i<st.length;i++){
      var l=st[i].querySelector('.stat-label'),v=st[i].querySelector('.stat-value');
      if(!l||!l.textContent.trim()) out.problems.push('stat '+i+' has no label');
      if(!v||!v.textContent.trim()) out.problems.push('stat '+i+' has no value');
    }
    var bar=d.querySelector('.topbar'),first=d.querySelector('#view .card, #view .stat, #view .table-wrap');
    if(bar&&first&&first.getBoundingClientRect().top+2<bar.getBoundingClientRect().bottom) out.problems.push('content under the header');
  }catch(e){ out.problems.push('could not read the page: '+e.message); }
  var pre=document.createElement('pre'); pre.id='result'; pre.textContent=JSON.stringify(out); document.body.appendChild(pre);
},3200);
</script></body></html>"""


class Handler(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, directory=FE, **kwargs)

    def do_GET(self):
        if self.path.startswith("/__gate.html"):
            query = urllib.parse.parse_qs(urllib.parse.urlparse(self.path).query)
            body = HARNESS % {"api": API, "token": query.get("t", [""])[0], "view": query.get("v", ["dashboard"])[0]}
            data = body.encode()
            self.send_response(200)
            self.send_header("Content-Type", "text/html; charset=utf-8")
            self.send_header("Content-Length", str(len(data)))
            self.end_headers()
            self.wfile.write(data)
            return
        super().do_GET()

    def log_message(self, *args):
        pass


def login(user, password):
    req = urllib.request.Request(API + "/api/auth/login", method="POST",
                                 data=json.dumps({"username": user, "password": password}).encode(),
                                 headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req) as res:
        return json.loads(res.read().decode()).get("token")


def measure(token, view, width):
    url = "http://127.0.0.1:%d/__gate.html?t=%s&v=%s" % (PORT, urllib.parse.quote(token), view)
    profile = tempfile.mkdtemp(prefix="width-")
    out = subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--no-sandbox", "--disable-web-security",
                          "--allow-file-access-from-files", "--user-data-dir=" + profile,
                          "--window-size=%d,900" % width, "--virtual-time-budget=5000", "--dump-dom", url],
                         capture_output=True, text=True).stdout
    start = out.find('<pre id="result">')
    if start < 0:
        return ["no result from the browser"]
    body = out[start + len('<pre id="result">'):out.find("</pre>", start)]
    return json.loads(body.replace("&quot;", '"').replace("&amp;", "&"))["problems"]


socketserver.TCPServer.allow_reuse_address = True
server = socketserver.TCPServer(("127.0.0.1", PORT), functools.partial(Handler))
threading.Thread(target=server.serve_forever, daemon=True).start()

passed, failed = 0, []
for role, user, password, views in COMBOS:
    token = login(user, password)
    if not token:
        failed.append(role + ": could not sign in")
        continue
    for view in views:
        for width in (390, 1400):
            problems = measure(token, view, width)
            name = "%s / %s @%d" % (role, view, width)
            if problems:
                failed.append(name + ": " + ", ".join(problems))
                print("FAIL " + name + " -> " + ", ".join(problems))
            else:
                passed += 1
                print("PASS " + name)

server.shutdown()
print()
print("%d passed, %d failed" % (passed, len(failed)))
if failed:
    print("\n".join("  " + f for f in failed))
    sys.exit(1)
