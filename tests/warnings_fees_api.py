#!/usr/bin/env python3
"""API tests for the warnings and fees features.

Runs against a locally started API on a copy of the workbook, never production:

    Excel__Path=/tmp/copy.xlsx ASPNETCORE_URLS=http://127.0.0.1:5199 \
        dotnet run --project oust-university-system/backend/src/Oust.Api -c Release

    python3 tests/warnings_fees_api.py http://127.0.0.1:5199

Prints one line per test and a pass/fail count. Exit code 1 if anything fails.
"""
import os
import json
import sys
import urllib.parse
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
doctor = login("DR-CS-01", os.environ.get("OUST_DOCTOR_PASSWORD", ""))
ta = login("TA-CS-01", os.environ.get("OUST_TA_PASSWORD", ""))
student = login("CS-1-0002", os.environ.get("OUST_STUDENT_PASSWORD", ""))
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

# --- the picker: only students enrolled in the chosen course, searched on the server ---
def candidates(token, course, q=""):
    path = "/api/warnings/candidates?courseCode=" + urllib.parse.quote(course)
    if q:
        path += "&q=" + urllib.parse.quote(q)
    return call("GET", path, token=token)


def first_candidate(token, course):
    status, body = candidates(token, course)
    rows = body.get("rows", [])
    return rows[0] if rows else None


status, cs201 = candidates(admin, "CS201")
cs201_rows = cs201.get("rows", [])
check("picker: admin gets CS201 students", status == 200 and cs201.get("total", 0) > 0, (status, cs201))
check("picker: CS201 holds only engineering students",
      bool(cs201_rows) and all(r["code"].startswith("ENG-") for r in cs201_rows), cs201_rows[:3])
check("picker: CS201 total is the whole enrolled list, not a hidden cap",
      cs201.get("total", 0) >= len(cs201_rows) and cs201.get("returned") == len(cs201_rows), cs201.get("total"))
status, no_cs = candidates(admin, "CS201", "CS-1-0002")
check("picker: a Computers student is not offered for CS201", no_cs.get("rows") == [], no_cs)
probe = cs201_rows[0]
status, by_code = candidates(admin, "CS201", probe["code"])
check("picker: search by code finds the enrolled student",
      [r["studentId"] for r in by_code.get("rows", [])] == [probe["studentId"]], by_code.get("rows", [])[:3])
status, by_name = candidates(admin, "CS201", probe["fullName"][:8])
check("picker: search by name finds the enrolled student",
      any(r["studentId"] == probe["studentId"] for r in by_name.get("rows", [])), by_name.get("rows", [])[:3])
status, empty = candidates(admin, "CS201", "ZZZ-9-9999")
check("picker: a search with no match returns nothing, not the whole list", empty.get("rows") == [], empty)
status, foreign = candidates(doctor, "MTH101")
check("picker: a doctor gets nobody for a course he does not lecture",
      status == 200 and foreign.get("total", 0) == 0, (status, foreign))
status, _ = candidates(admin, "NOPE999")
check("picker: unknown course rejected", status == 400, status)

# --- enrollment is enforced on the server, not only in the picker ---
doc_course = "CS112"
doc_pick = first_candidate(doctor, doc_course)
check("warning: doctor has a candidate in his own course", doc_pick is not None, doc_pick)
status, _ = call("POST", "/api/warnings", {"studentId": doc_pick["studentId"], "courseCode": doc_course,
                                           "reason": "Attendance", "note": "doctor own course"}, token=doctor)
check("warning: doctor may warn an enrolled student on a course he lectures", status == 200, status)

ta_course = "CS111"
ta_pick = first_candidate(ta, ta_course)
check("warning: ta has a candidate in his own section", ta_pick is not None, ta_pick)
status, _ = call("POST", "/api/warnings", {"studentId": ta_pick["studentId"], "courseCode": ta_course,
                                           "reason": "WeakResults", "note": "ta own course"}, token=ta)
check("warning: ta may warn an enrolled student in his section", status == 200, status)

status, admin_pick = candidates(admin, doc_course)
admin_row = (admin_pick.get("rows") or [None])[0]
status, _ = call("POST", "/api/warnings", {"studentId": admin_row["studentId"], "courseCode": doc_course,
                                           "reason": "WeakResults", "note": "admin any course"}, token=admin)
check("warning: admin may warn any student enrolled in the course", status == 200, status)

# CS-1-0002 من كلية الحاسبات ومش مسجّل في CS201 (مادة هندسة) — لازم يترفض
status, _ = call("POST", "/api/warnings", {"studentId": student_id, "courseCode": "CS201",
                                           "reason": "Attendance"}, token=admin)
check("warning: admin rejected for a student not enrolled in the course", status == 400, status)

# كل مادة عندها محاضرة واحدة للدكتور في البيانات دي، فحالة «طالب في المادة بس مش في محاضرته»
# مش موجودة؛ اللي بيتختبر إن الدكتور ما يقدرش ينذر طالب مش مسجّل في مادته أصلًا.
status, doc_absent = candidates(doctor, doc_course, probe["code"])
check("warning: setup: that student is not in the doctor's course", doc_absent.get("rows") == [], doc_absent)
status, _ = call("POST", "/api/warnings", {"studentId": probe["studentId"], "courseCode": doc_course,
                                           "reason": "Attendance"}, token=doctor)
check("warning: doctor rejected for a student not enrolled in his course", status == 400, status)
status, _ = call("POST", "/api/warnings", {"studentId": probe["studentId"], "courseCode": doc_course,
                                           "reason": "Attendance", "note": "admin sees the whole course"}, token=admin)
check("warning: admin is not exempt from the enrollment check on that course", status == 400, status)

ta_ids = {r["studentId"] for r in (candidates(ta, ta_course)[1].get("rows") or [])}
ta_admin = candidates(admin, ta_course)[1].get("rows") or []
ta_outside = next((r for r in ta_admin if r["studentId"] not in ta_ids), None)
check("warning: setup found a student in the course but outside the ta's sections", ta_outside is not None, ta_outside)
if ta_outside:
    status, _ = call("POST", "/api/warnings", {"studentId": ta_outside["studentId"], "courseCode": ta_course,
                                               "reason": "Attendance"}, token=ta)
    check("warning: ta rejected for a student outside his sections", status == 400, status)

status, _ = call("POST", "/api/warnings", {"studentId": doc_pick["studentId"], "courseCode": "MTH101",
                                           "reason": "Attendance"}, token=doctor)
check("warning: doctor blocked on a course he does not lecture", status == 403, status)
status, _ = call("POST", "/api/warnings", {"studentId": doc_pick["studentId"], "courseCode": "PHY101",
                                           "reason": "Attendance"}, token=ta)
check("warning: ta blocked on a foreign course", status == 403, status)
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
status, me = call("GET", "/api/admin/users?q=CS-1-0002", token=admin)
me_row = (me.get("rows") or [{}])[0]
status, course_list = call("GET", "/api/courses", token=admin)
mine_course = None
for c in course_list:
    if c.get("facultyId") != me_row.get("facultyId") or c.get("levelNumber") != me_row.get("levelNumber"):
        continue
    if candidates(admin, c["code"], "CS-1-0002")[1].get("rows"):
        mine_course = c["code"]
        break
check("setup: found a course the student is enrolled in", mine_course is not None, mine_course)
for _ in range(2):
    call("POST", "/api/warnings", {"studentId": student_id, "courseCode": mine_course,
                                   "reason": "Attendance"}, token=admin)
status, warnings = call("GET", "/api/warnings/mine", token=student)
check("student: sees his own warnings", len(warnings) >= 2, len(warnings))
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
status_correct, _ = call("POST", "/api/auth/login", {"username": locked_user, "password": os.environ.get("OUST_STUDENT_PASSWORD", "")})
check("login: even the right password is refused while locked", status_correct == 429, status_correct)

print()
print("%d passed, %d failed" % (len(PASS), len(FAIL)))
if FAIL:
    print("failed: " + ", ".join(FAIL))
sys.exit(1 if FAIL else 0)
