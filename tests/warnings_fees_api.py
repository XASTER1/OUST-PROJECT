#!/usr/bin/env python3
"""API tests for the warnings and fees features.

Runs against a locally started API on a copy of the workbook, never production:

    Excel__Path=/tmp/copy.xlsx ASPNETCORE_URLS=http://127.0.0.1:5199 \
        dotnet run --project oust-university-system/backend/src/Oust.Api -c Release

    python3 tests/warnings_fees_api.py http://127.0.0.1:5199

Prints one line per test and a pass/fail count. Exit code 1 if anything fails.
"""
import json
import sys
import urllib.error
import urllib.request

BASE = (sys.argv[1] if len(sys.argv) > 1 else "http://127.0.0.1:5199").rstrip("/")
PASS, FAIL = [], []


def call(method, path, body=None, token=None):
    req = urllib.request.Request(BASE + path, method=method)
    req.add_header("Content-Type", "application/json")
    if token:
        req.add_header("Authorization", "Bearer " + token)
    data = json.dumps(body).encode() if body is not None else None
    try:
        with urllib.request.urlopen(req, data) as res:
            return res.status, json.loads(res.read().decode() or "{}")
    except urllib.error.HTTPError as err:
        try:
            return err.code, json.loads(err.read().decode() or "{}")
        except Exception:
            return err.code, {}


def check(name, condition, detail=""):
    (PASS if condition else FAIL).append(name)
    print(("PASS " if condition else "FAIL ") + name + ("" if condition else "  -> " + str(detail)))


def login(user, password):
    status, body = call("POST", "/api/auth/login", {"username": user, "password": password})
    return body.get("token")


admin = login("admin", "Xaster@00")
doctor = login("DR-CS-01", "Oust@2026")
ta = login("TA-CS-01", "Oust@2026")
student = login("CS-1-0002", "Oust@2026")
student_id = 1863
check("login: admin, doctor, ta and student all get tokens", all([admin, doctor, ta, student]))

# --- fees list paging reaches every student ---
status, page1 = call("GET", "/api/fees?page=1&pageSize=50", token=admin)
status, last = call("GET", "/api/fees?page=%d&pageSize=50" % page1.get("pages", 1), token=admin)
check("fees: total is the whole student body", page1.get("total", 0) > 7000, page1.get("total"))
check("fees: first page has 50 rows", len(page1.get("rows", [])) == 50, len(page1.get("rows", [])))
check("fees: last page is reachable and non-empty", len(last.get("rows", [])) > 0, last)
check("fees: every student starts Paid",
      all(r["status"] == "Paid" for r in page1["rows"]), page1["rows"][:1])
status, by_code = call("GET", "/api/fees?q=CS-1-0002", token=admin)
check("fees: search by code finds one student", len(by_code.get("rows", [])) == 1, by_code)

# --- paid and unpaid states, notices follow ---
call("POST", "/api/fees", {"studentId": student_id, "status": "Unpaid"}, token=admin)
call("POST", "/api/fees", {"studentId": student_id, "status": "Unpaid"}, token=admin)
status, mine = call("GET", "/api/fees/mine", token=student)
fees_notices = [n for n in mine.get("notices", []) if n.get("kind") == "Fees" and n.get("readAt") is None]
check("fees: unpaid sets the student status", mine.get("status") == "Unpaid", mine.get("status"))
check("fees: switching twice leaves exactly one open notice", len(fees_notices) == 1, len(fees_notices))
call("POST", "/api/fees", {"studentId": student_id, "status": "Paid"}, token=admin)
status, mine = call("GET", "/api/fees/mine", token=student)
open_fees = [n for n in mine.get("notices", []) if n.get("kind") == "Fees" and n.get("readAt") is None]
check("fees: back to Paid clears the open notice",
      mine.get("status") == "Paid" and len(open_fees) == 0, mine)

# --- warnings by each role, and the 403 walls ---
status, _ = call("POST", "/api/warnings", {"studentId": student_id, "courseCode": "CS112",
                                           "reason": "Attendance", "note": "doctor own course"}, token=doctor)
check("warning: doctor may warn on a course he lectures", status == 200, status)
status, _ = call("POST", "/api/warnings", {"studentId": student_id, "courseCode": "MTH101",
                                           "reason": "Attendance"}, token=doctor)
check("warning: doctor blocked on a course he does not lecture", status == 403, status)
status, _ = call("POST", "/api/warnings", {"studentId": student_id, "courseCode": "CS111",
                                           "reason": "WeakResults", "note": "ta own course"}, token=ta)
check("warning: ta may warn on a course he has a section on", status == 200, status)
status, _ = call("POST", "/api/warnings", {"studentId": student_id, "courseCode": "PHY101",
                                           "reason": "Attendance"}, token=ta)
check("warning: ta blocked on a foreign course", status == 403, status)
status, _ = call("POST", "/api/warnings", {"studentId": student_id, "courseCode": "MTH101",
                                           "reason": "WeakResults", "note": "admin any course"}, token=admin)
check("warning: admin may warn on any course", status == 200, status)
status, _ = call("POST", "/api/warnings", {"studentId": student_id, "courseCode": "CS112",
                                           "reason": "Attendance"}, token=student)
check("warning: student cannot create one", status == 403, status)
status, _ = call("POST", "/api/warnings", {"studentId": student_id, "courseCode": "NOPE999",
                                           "reason": "Attendance"}, token=admin)
check("warning: unknown course code rejected", status == 400, status)
status, _ = call("POST", "/api/warnings", {"studentId": 999999, "courseCode": "MTH101",
                                           "reason": "Attendance"}, token=admin)
check("warning: unknown student rejected", status == 400, status)

# --- the student sees his own warnings, and they are marked seen ---
status, warnings = call("GET", "/api/warnings/mine", token=student)
check("student: sees his own warnings", len(warnings) >= 3, len(warnings))
check("student: warnings come back as seen", all(w.get("seenByStudent") for w in warnings), warnings[:1])
status, admin_view = call("GET", "/api/warnings?studentId=%d" % student_id, token=admin)
check("admin: sees the seen flag set", all(w.get("seenByStudent") for w in admin_view), admin_view[:1])

# --- role walls on the admin surfaces ---
for role, token in (("student", student), ("doctor", doctor), ("ta", ta)):
    status, _ = call("GET", "/api/fees", token=token)
    check("wall: %s cannot read the admin fees list" % role, status == 403, status)
    status, _ = call("POST", "/api/fees", {"studentId": student_id, "status": "Paid"}, token=token)
    check("wall: %s cannot change a fee status" % role, status == 403, status)
    status, _ = call("GET", "/api/warnings", token=token)
    check("wall: %s cannot read the admin warning list" % role, status == 403, status)

# --- no token at all ---
for path in ("/api/fees", "/api/warnings", "/api/fees/mine", "/api/warnings/mine"):
    status, _ = call("GET", path)
    check("wall: %s rejects a request with no token" % path, status == 401, status)

# --- course lists by role: the admin has no lectures of his own ---
status, admin_courses = call("GET", "/api/courses", token=admin)
status2, doctor_courses = call("GET", "/api/courses", token=doctor)
status3, ta_courses = call("GET", "/api/courses", token=ta)
check("courses: admin with no lectures still gets every course",
      status == 200 and len(admin_courses) >= 80, (status, len(admin_courses) if isinstance(admin_courses, list) else admin_courses))
check("courses: doctor gets only his own courses",
      status2 == 200 and 0 < len(doctor_courses) < len(admin_courses), len(doctor_courses) if isinstance(doctor_courses, list) else doctor_courses)
check("courses: ta gets only his own courses",
      status3 == 200 and 0 < len(ta_courses) < len(admin_courses), len(ta_courses) if isinstance(ta_courses, list) else ta_courses)
status, students_page = call("GET", "/api/admin/users?page=1&pageSize=200", token=admin)
student_rows = [r for r in students_page.get("rows", []) if r.get("role") == "Student"]
check("warning form: the admin student source has students in it", len(student_rows) > 0, len(student_rows))

# --- login: no username enumeration ---
status_a, body_a = call("POST", "/api/auth/login", {"username": "CS-1-0001", "password": "wrong-password"})
status_b, body_b = call("POST", "/api/auth/login", {"username": "NO-SUCH-USER", "password": "wrong-password"})
check("login: wrong password and unknown user return the same status", status_a == status_b == 401, (status_a, status_b))
check("login: the two answers carry the same message",
      body_a.get("message") == body_b.get("message"), (body_a.get("message"), body_b.get("message")))

# --- login: lockout after repeated failures ---
locked_user = "CS-1-0450"
last = None
for _ in range(10):
    last_status, last = call("POST", "/api/auth/login", {"username": locked_user, "password": "wrong-password"})
status_locked, body_locked = call("POST", "/api/auth/login", {"username": locked_user, "password": "wrong-password"})
check("login: repeated failures end in 429", status_locked == 429, (status_locked, body_locked))
check("login: the lockout answer says how long to wait",
      isinstance(body_locked.get("retryAfterSeconds"), int) and body_locked["retryAfterSeconds"] > 0, body_locked)
status_correct, _ = call("POST", "/api/auth/login", {"username": locked_user, "password": "Oust@2026"})
check("login: even the right password is refused while locked", status_correct == 429, status_correct)

print()
print("%d passed, %d failed" % (len(PASS), len(FAIL)))
if FAIL:
    print("failed: " + ", ".join(FAIL))
sys.exit(1 if FAIL else 0)
