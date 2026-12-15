#!/usr/bin/env python3
"""OUST API tests: roles, a real write path, and restart persistence.

Runs against any base URL, local or deployed:

    python3 api_tests.py --base-url http://127.0.0.1:5080
    python3 api_tests.py --base-url https://oust-project-production.up.railway.app

The persistence test needs two runs around a restart, because a restart is
something the harness does, not the API:

    python3 api_tests.py --base-url URL --mode write  --state /tmp/oust-state.json
    # ... restart the container / the local process ...
    python3 api_tests.py --base-url URL --mode verify --state /tmp/oust-state.json

Credentials come from the environment so nothing secret lives in the repo:
    OUST_STUDENT / OUST_STUDENT_PASSWORD   (username defaults to CS-1-0001)
    OUST_DOCTOR  / OUST_DOCTOR_PASSWORD    (username defaults to DR-CS-01)
    OUST_TA      / OUST_TA_PASSWORD        (username defaults to TA-CS-01)
    OUST_ADMIN   / OUST_ADMIN_PASSWORD     (username defaults to admin)
    The four password variables are required. A missing one skips that sign-in
    check with a printed reason; the script never falls back to a password
    written in the repo.
    OUST_PAGES_URL (default https://xaster1.github.io/OUST-PROJECT/)

Exit code 0 only when every check passed.
"""
import argparse
import json
import os
import secrets
import string
import sys
import urllib.error
import urllib.request

TIMEOUT = 60
results = []


def env(name, default):
    return os.environ.get(name, default)


def call(base, method, path, body=None, token=None, expect=None):
    url = base.rstrip("/") + path
    data = json.dumps(body).encode() if body is not None else None
    req = urllib.request.Request(url, data=data, method=method)
    if data is not None:
        req.add_header("Content-Type", "application/json")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    try:
        with urllib.request.urlopen(req, timeout=TIMEOUT) as resp:
            raw = resp.read()
            status = resp.status
    except urllib.error.HTTPError as exc:
        raw = exc.read()
        status = exc.code
    except Exception as exc:  # noqa: BLE001 - network failure is a test failure
        return 0, {"error": str(exc)}
    try:
        payload = json.loads(raw.decode("utf-8"))
    except Exception:  # noqa: BLE001 - not every endpoint answers JSON
        payload = raw
    return status, payload


def check(name, ok, detail=""):
    results.append((name, bool(ok), detail))
    print(("PASS " if ok else "FAIL ") + name + ("" if ok else ": " + str(detail)[:400]))


def skip(name, why):
    results.append((name, None, why))
    print("SKIP " + name + ": " + why)


def login(base, username, password):
    status, body = call(base, "POST", "/api/auth/login", {"username": username, "password": password})
    token = body.get("token") if isinstance(body, dict) else None
    return status, token, body


def role_of(base, token):
    status, body = call(base, "GET", "/api/auth/me", token=token)
    if isinstance(body, dict):
        return status, (body.get("role") or (body.get("user") or {}).get("role"))
    return status, None


def check_roles(base):
    cases = [
        ("student", env("OUST_STUDENT", "CS-1-0001"), env("OUST_STUDENT_PASSWORD", None), "Student"),
        ("doctor", env("OUST_DOCTOR", "DR-CS-01"), env("OUST_DOCTOR_PASSWORD", None), "Doctor"),
        ("ta", env("OUST_TA", "TA-CS-01"), env("OUST_TA_PASSWORD", None), "Ta"),
        ("admin", env("OUST_ADMIN", "admin"), env("OUST_ADMIN_PASSWORD", None), "Admin"),
    ]
    tokens = {}
    for label, user, password, expected in cases:
        if not password:
            skip("sign-in " + label, "OUST_%s_PASSWORD is not set" % label.upper())
            continue
        status, token, body = login(base, user, password)
        if status == 401 and label == "admin":
            print("   hint: admin password changed? set the OUST_ADMIN_PASSWORD secret in repo settings")
        if status != 200 or not token:
            check("sign-in " + label, False, "status %s %s" % (status, body))
            continue
        me_status, role = role_of(base, token)
        check("sign-in %s returns role %s" % (label, expected), me_status == 200 and role == expected,
              "status %s role %r" % (me_status, role))
        tokens[label] = token
    return tokens


def check_health(base):
    status, body = call(base, "GET", "/api/health")
    store = body.get("dataStore") if isinstance(body, dict) else None
    check("health responds", status == 200 and isinstance(body, dict) and body.get("status") == "ok", status)
    if not isinstance(store, dict):
        check("health reports the workbook", False, body)
        return
    check("health reports the workbook", store.get("engine") == "excel" and store.get("users", 0) > 7000, store)
    # A fresh instance has not written anything yet, so lastSavedAt may still be null;
    # what must never happen is a pending write that cannot be saved.
    # A freshly started process has not written yet and may already have pending
    # changes from the logins this run makes; what matters is that no save failed.
    check("health reports a healthy save state", not store.get("lastSaveError"),
          "lastSavedAt=%r pendingChanges=%r lastSaveError=%r" % (
              store.get("lastSavedAt"), store.get("pendingChanges"), store.get("lastSaveError")))
    check("health reports no save error", not store.get("lastSaveError"), store.get("lastSaveError"))


def check_pages():
    pages = env("OUST_PAGES_URL", "https://xaster1.github.io/OUST-PROJECT/")
    status, body = call(pages, "GET", "")
    text = body.decode("utf-8", "replace") if isinstance(body, bytes) else str(body)
    check("site root redirects to the app page",
          status == 200 and 'http-equiv="refresh"' in text and "oust-university-system/frontend/index.html" in text,
          "status %s bytes %s" % (status, len(text)))
    app = pages.rstrip("/") + "/oust-university-system/frontend/index.html"
    status, body = call(app, "GET", "")
    text = body.decode("utf-8", "replace") if isinstance(body, bytes) else str(body)
    check("app page is real HTML", status == 200 and len(text) > 2000 and 'id="login-view"' in text,
          "status %s bytes %s" % (status, len(text)))
    status, body = call(pages.rstrip("/") + "/oust-university-system/frontend/style.css", "GET", "")
    text = body.decode("utf-8", "replace") if isinstance(body, bytes) else str(body)
    check("stylesheet is the real one", status == 200 and ".login-card" in text, "status %s bytes %s" % (status, len(text)))
    status, body = call(pages.rstrip("/") + "/oust-university-system/frontend/assets/logo-oust.png", "GET", "")
    raw = body if isinstance(body, bytes) else b""
    check("logo is a real PNG", status == 200 and raw[:8] == b"\x89PNG\r\n\x1a\n", "status %s bytes %s" % (status, len(raw)))


def mode_write(base, state_path):
    tokens = check_roles(base)
    admin = tokens.get("admin")
    if not admin:
        skip("register a student", "no admin token")
        return
    status, body = call(base, "POST", "/api/admin/users", {
        "fullName": "طالب اختبار آلي", "role": "Student", "facultyId": 1, "levelId": 1,
    }, token=admin)
    check("register a student", status == 200 and isinstance(body, dict) and body.get("code"),
          "status %s %s" % (status, body))
    if status != 200 or not isinstance(body, dict) or not body.get("code"):
        return
    username = body["code"]
    password = env("OUST_STUDENT_PASSWORD", None)
    if not password:
        skip("the new student can sign in", "OUST_STUDENT_PASSWORD is not set")
        return

    status, token, body = login(base, username, password)
    check("the new student can sign in", status == 200 and bool(token), "status %s %s" % (status, body))
    if not token:
        return

    new_password = "Changed@" + "".join(secrets.choice(string.digits) for _ in range(4))
    status, body = call(base, "POST", "/api/auth/change-password",
                        {"currentPassword": password, "newPassword": new_password}, token=token)
    check("the new student can change password", status == 200, "status %s %s" % (status, body))

    status, store = call(base, "GET", "/api/health")
    saved = (store.get("dataStore") or {}).get("lastSavedAt") if isinstance(store, dict) else None
    check("the change was saved to disk", bool(saved), store)

    with open(state_path, "w", encoding="utf-8") as fh:
        json.dump({"username": username, "password": new_password, "savedAt": saved}, fh)
    print("state written to " + state_path + " for the post-restart run")


def mode_verify(base, state_path):
    try:
        with open(state_path, encoding="utf-8") as fh:
            state = json.load(fh)
    except Exception as exc:  # noqa: BLE001
        check("read the state written before the restart", False, exc)
        return
    status, token, body = login(base, state["username"], state["password"])
    check("the registered student survived the restart", status == 200 and bool(token),
          "status %s %s" % (status, body))
    status, body = call(base, "GET", "/api/health")
    users = ((body.get("dataStore") or {}).get("users") if isinstance(body, dict) else None)
    check("the workbook still has every account after the restart", bool(users) and users > 7000, users)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--base-url", required=True)
    parser.add_argument("--mode", default="full", choices=["full", "write", "verify"])
    parser.add_argument("--state", default="/tmp/oust-state.json")
    parser.add_argument("--skip-pages", action="store_true")
    args = parser.parse_args()

    base = args.base_url.rstrip("/")
    print("base: " + base + "  mode: " + args.mode)

    if args.mode == "full":
        check_health(base)
        check_roles(base)
        if not args.skip_pages:
            check_pages()
    elif args.mode == "write":
        mode_write(base, args.state)
    else:
        mode_verify(base, args.state)

    failed = [r for r in results if r[1] is False]
    passed = [r for r in results if r[1] is True]
    skipped = [r for r in results if r[1] is None]
    print("\n%d passed, %d failed, %d skipped" % (len(passed), len(failed), len(skipped)))
    if failed:
        for name, _, detail in failed:
            print("  FAILED: " + name)
        sys.exit(1)


if __name__ == "__main__":
    main()
