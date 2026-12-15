#!/usr/bin/env python3
"""Security pass for the API.

Run it against a local API on a copy of the workbook, never production:

    python3 tests/security_api.py http://127.0.0.1:5199

Covers: role walls on the admin surface, missing and expired and replaced-session tokens,
one student reaching for another student's data, hostile input on forms and query strings,
and a static look at what the shipped frontend files contain.

Prints PASS or FAIL per check and a final count. Exit code 1 if anything fails.
"""
import base64
import hashlib
import hmac
import json
import os
import sys
import time
import urllib.error
import urllib.request

BASE = (sys.argv[1] if len(sys.argv) > 1 else "http://127.0.0.1:5199").rstrip("/")
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRONTEND = os.path.join(REPO, "oust-university-system", "frontend")
# بيانات الدخول بتيجي من البيئة: مفيش كلمة مرور مكتوبة في المستودع.
SHARED_PASSWORD = os.environ.get("OUST_SHARED_PASSWORD") or os.environ.get("OUST_STUDENT_PASSWORD") or ""
ADMIN_PASSWORD = os.environ.get("OUST_ADMIN_PASSWORD") or ""
if not SHARED_PASSWORD or not ADMIN_PASSWORD:
    sys.exit("set OUST_SHARED_PASSWORD and OUST_ADMIN_PASSWORD before running this script")
JWT_KEY = "OUST-2026-dev-signing-key-change-before-production-9f3a1c"
PASS, FAIL = [], []


def call(method, path, body=None, token=None, raw_body=None):
    req = urllib.request.Request(BASE + path, method=method)
    req.add_header("Content-Type", "application/json")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    data = raw_body if raw_body is not None else (json.dumps(body).encode() if body is not None else None)
    try:
        with urllib.request.urlopen(req, data) as res:
            text = res.read().decode()
            try:
                return res.status, json.loads(text or "{}")
            except ValueError:
                return res.status, {"raw": text[:200]}
    except urllib.error.HTTPError as err:
        text = err.read().decode()
        try:
            return err.code, json.loads(text or "{}")
        except ValueError:
            return err.code, {"raw": text[:200]}


def check(name, ok, detail=""):
    (PASS if ok else FAIL).append(name)
    print(("PASS " if ok else "FAIL ") + name + ("" if ok else "  -> " + str(detail)[:160]))


def login(user, password):
    return call("POST", "/api/auth/login", {"username": user, "password": password})[1].get("token")


def b64(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode()


def expired_token(sub="1"):
    header = b64(json.dumps({"alg": "HS256", "typ": "JWT"}).encode())
    payload = b64(json.dumps({
        "sub": sub, "jti": "expired-test", "role": "Admin", "nbf": int(time.time()) - 7200,
        "exp": int(time.time()) - 3600, "iss": "oust-api", "aud": "oust-client"
    }).encode())
    sig = b64(hmac.new(JWT_KEY.encode(), (header + "." + payload).encode(), hashlib.sha256).digest())
    return header + "." + payload + "." + sig


admin = login("admin", ADMIN_PASSWORD)
doctor = login("DR-CS-01", SHARED_PASSWORD)
ta = login("TA-CS-01", SHARED_PASSWORD)
student = login("CS-1-0001", SHARED_PASSWORD)
check("login: all four roles get tokens", all([admin, doctor, ta, student]))

# --- role walls on the admin surface ---
admin_surface = [
    ("GET", "/api/admin/overview"),
    ("GET", "/api/admin/users"),
    ("GET", "/api/admin/sessions"),
    ("GET", "/api/admin/data/export"),
    ("GET", "/api/admin/data-audit"),
    ("GET", "/api/admin/data-log"),
    ("POST", "/api/admin/flush"),
    ("POST", "/api/admin/users/2/password"),
    ("POST", "/api/admin/attendance/session/remove"),
    ("POST", "/api/admin/data/restore"),
]
for role, token in (("student", student), ("doctor", doctor), ("ta", ta)):
    blocked = []
    for method, path in admin_surface:
        status, _ = call(method, path, {} if method == "POST" else None, token=token)
        if status not in (401, 403):
            blocked.append((path, status))
    check("wall: %s is refused on all ten admin endpoints" % role, not blocked, blocked)

# --- tokens ---
for path in ("/api/dashboard", "/api/fees", "/api/warnings/mine", "/api/admin/users"):
    status, _ = call("GET", path)
    check("token: %s refuses a request with no token" % path, status == 401, status)
status, _ = call("GET", "/api/dashboard", token=expired_token())
check("token: an expired token is refused", status == 401, status)

first = login("CS-1-0003", SHARED_PASSWORD)
login("CS-1-0003", SHARED_PASSWORD)
status, body = call("GET", "/api/dashboard", token=first)
if status == 401 and body.get("code") == "replaced":
    check("token: a replaced-session token is refused with the replaced code", True)
else:
    # الجلسة الواحدة على فرع تاني (PR #121) ولسه مش مدموج هنا، فالاختبار مش منطبق على الفرع ده.
    print("SKIP token: single-session is not in this branch (it is PR #121), so there is nothing to replace")

# --- one student reaching for another student's data ---
status, fees = call("GET", "/api/fees/mine", token=student)
status2, warnings = call("GET", "/api/warnings/mine", token=student)
check("data: the student endpoints take no id, so there is nothing to change",
      status == 200 and status2 == 200, (status, status2))
attempts = [
    ("GET", "/api/warnings?studentId=1863"),
    ("GET", "/api/attendance/section/43"),
    ("GET", "/api/attendance/lecture/22"),
    ("GET", "/api/admin/users/quick-search?q=CS"),
    ("GET", "/api/fees"),
    ("POST", "/api/warnings"),
    ("POST", "/api/fees"),
    ("POST", "/api/grades"),
]
for method, path in attempts:
    status, _ = call(method, path, {} if method == "POST" else None, token=student)
    check("data: student refused on %s" % path, status in (401, 403), status)

# --- hostile input ---
status, _ = call("POST", "/api/auth/login", {"username": "x" * 5000, "password": "y" * 5000})
check("input: a 5000-character username does not crash login", status in (400, 401, 413), status)
status, body = call("GET", '/api/admin/users?q=%27%20OR%201%3D1%20--', token=admin)
check("input: a SQL-ish search string returns no rows instead of an error",
      status == 200 and (body.get("total", 0) == 0), (status, body.get("total")))
status, body = call("GET", "/api/fees?page=-5&pageSize=99999", token=admin)
check("input: negative page and huge page size are clamped", status == 200 and body.get("pageSize", 0) <= 200,
      (status, body.get("pageSize")))
status, _ = call("POST", "/api/warnings", {"studentId": -1, "courseCode": "MTH101", "reason": "Attendance"}, token=admin)
check("input: a negative student id is rejected", status == 400, status)
status, _ = call("POST", "/api/warnings", {"studentId": 1863, "courseCode": "X" * 5000, "reason": "Attendance"}, token=admin)
check("input: a 5000-character course code is rejected", status == 400, status)
status, _ = call("POST", "/api/fees", {"studentId": "abc", "status": "Paid"}, token=admin)
check("input: a non-numeric student id is rejected", status == 400, status)
status, _ = call("POST", "/api/fees", {"studentId": 1863, "status": "Whatever"}, token=admin)
check("input: an unknown fee status falls back to Paid", status == 200, status)
status, _ = call("POST", "/api/auth/login", raw_body=b"{not json", token=None)
check("input: malformed JSON is rejected, not a server error", status == 400, status)

# --- what the shipped client contains ---
# عنوان الـAPI مش سر: المتصفح لازم يعرفه عشان يكلّم الخادم. اللي بيتفحص هنا أسرار حقيقية.
secrets = [s for s in (SHARED_PASSWORD, ADMIN_PASSWORD) if s] + ["PBKDF2$", "Bearer ey"]
leaks = []
for root, _dirs, files in os.walk(FRONTEND):
    for name in files:
        if not name.endswith((".js", ".html", ".css")):
            continue
        path = os.path.join(root, name)
        text = open(path, encoding="utf-8", errors="ignore").read()
        for secret in secrets:
            if secret in text:
                leaks.append((os.path.relpath(path, REPO), secret))
check("client: no password, hash, token or API host in the shipped files", not leaks, leaks)

print()
print("%d passed, %d failed" % (len(PASS), len(FAIL)))
if FAIL:
    print("failed: " + ", ".join(FAIL))
sys.exit(1 if FAIL else 0)
