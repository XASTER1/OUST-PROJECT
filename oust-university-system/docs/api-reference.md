# مرجع الـAPI

الـbase URL الافتراضي: `http://localhost:5080`

- كل الطلبات والردود JSON (ما عدا `404/403` اللي بيرجعوا `{ "message": "..." }` أو فاضي).
- كل المسارات ما عدا `/api/health` و`/api/auth/login` بتحتاج هيدر:
  `Authorization: Bearer <token>`
- شكل المستخدم اللي بيرجع من الدخول:

```json
{
  "id": 2,
  "username": "CS-1-0001",
  "code": "CS-1-0001",
  "fullName": "دينا حسين عبد الرحمن",
  "role": "Student",
  "facultyId": 2,
  "facultyName": "كلية الحاسبات والمعلومات",
  "levelId": 201,
  "levelName": "الفرقة الأولى",
  "mustChangePassword": true,
  "email": "cs10001@student.oust.edu.eg",
  "gpa": 2.34
}
```

---

## المصادقة

### `POST /api/auth/login`

```json
{ "username": "CS-1-0001", "password": "<كلمة المرور>" }
```

**200** → `{ "token": "eyJ…", "user": { … } }`
**401** → الباسورد أو الكود غلط · **403** → الحساب موقوف

### `GET /api/auth/me`
**200** → كائن المستخدم.

### `POST /api/auth/change-password`

```json
{ "currentPassword": "<كلمة المرور الحالية>", "newPassword": "MyStrongPass1" }
```

**200** → `{ "ok": true }` · **400** → الباسورد الحالي غلط أو الجديد أقل من ٨ حروف.

---

## لوحة التحكم

### `GET /api/dashboard`
**200** →

```json
{
  "stats": [
    { "label": "المقررات المسجّلة", "value": 5, "foot": "الترم الحالي" },
    { "label": "المتوسط الحالي", "value": "76.6%", "foot": "تقدير B" }
  ],
  "cards": [
    { "title": "أقرب محاضرة", "type": "schedule",
      "items": [ { "title": "CS111 — مقدمة في البرمجة", "meta": "الأحد 08:00-09:30 · قاعة CS-100" } ] },
    { "title": "ملاحظات", "type": "notice", "text": "…" }
  ],
  "semester": "خريف 2026"
}
```

أنواع الكروت: `schedule` (فيها `items`)، `bars` (فيها `items` بـ`label/value/percent`)،
`notice` (فيها `text`).

---

## المقررات

### `GET /api/courses`
**200** →

```json
[{
  "id": 21, "code": "CS211", "nameAr": "هياكل البيانات", "creditHours": 4,
  "levelNumber": 2, "facultyId": 2, "description": "يغطي المقرر: …",
  "topics": ["المصفوفات والقوائم", "المكدس والطابور", "الأشجار"],
  "prerequisiteCode": "CS111",
  "components": [{ "id": 211, "name": "الميدتيرم", "weight": 20, "maxScore": 20, "score": null }],
  "sections": 2
}]
```

### `GET /api/courses/{id}`
**200** → نفس الشكل · **404** · **403** لو المقرر لكلية تانية.

---

## مقررات الطالب ودرجاته

### `GET /api/enrollments/mine` · `GET /api/grades/mine` (طالب)
**200** →

```json
[{
  "enrollmentId": 1, "courseId": 21, "code": "CS111", "nameAr": "مقدمة في البرمجة",
  "creditHours": 3,
  "components": [{ "id": 211, "name": "الكويزات وأعمال السنة", "weight": 10, "maxScore": 10, "score": 5.7 }],
  "total": 88.3, "percent": 88.3, "letter": "A-", "points": 3.7,
  "doctorName": "د. محمد الشناوي", "sectionName": "CS111 — سكشن 1",
  "day": "الأحد", "startTime": "08:00", "endTime": "09:30", "room": "قاعة CS-100"
}]
```

`total` = Σ (score ÷ maxScore × weight) — محسوب على السيرفر في `GradeCalculator`.

---

## السكاشن والدرجات

### `GET /api/sections/mine`
**200** → مصفوفة سكاشن: `{ id, courseId, courseCode, courseName, day, startTime, endTime, room, doctorName, taName, creditHours }`

### `GET /api/sections/{id}/roster` (دكتور / معيد / إدارة)
**200** →

```json
{
  "section": { "id": 1, "courseCode": "CS111", "day": "الأحد", "startTime": "08:00", "endTime": "09:30", "room": "قاعة CS-100" },
  "course":  { "id": 21, "nameAr": "مقدمة في البرمجة", "components": [ … ] },
  "rows": [{
    "enrollmentId": 1, "studentId": 33, "code": "CS-1-0001", "fullName": "دينا حسين عبد الرحمن",
    "components": [{ "id": 211, "name": "الكويزات", "weight": 10, "maxScore": 10, "score": 5.7 }],
    "total": 88.3, "percent": 88.3, "letter": "A-"
  }]
}
```

### `POST /api/grades` (دكتور / معيد)
```json
{ "enrollmentId": 1, "componentId": 211, "score": 9.5 }
```
**200** → `{ "ok": true, "enrollmentId": 1, "componentId": 211, "score": 9.5 }`
**400** → الدرجة خارج المدى أو المكوّن مش تابع للمقرر · **403** → السكشن مش بتاعه.

---

## الشات

### `GET /api/chat/rooms`
**200** →

```json
[{
  "id": 5, "name": "كلية الحاسبات والمعلومات — روم الكلية", "type": "faculty",
  "description": "روم عام …", "messageCount": 2,
  "lastMessage": { "body": "أهلاً بكم…", "senderName": "د. محمد الشناوي", "sentAt": "2026-12-10T10:15:00" }
}]
```

`type`: `faculty` أو `level`.

### `GET /api/chat/rooms/{id}/messages`
**200** → `[{ "id": 1, "roomId": 5, "senderId": 3, "senderName": "…", "senderRole": "Doctor", "body": "…", "sentAt": "…", "mine": false }]`

### `POST /api/chat/rooms/{id}/messages`
```json
{ "body": "السلام عليكم" }
```
**200** → الرسالة المحفوظة · **400** لو فاضية أو أطول من ١٠٠٠ حرف · **403** لو الروم مش من نطاقه.

### SignalR
`/hubs/chat?access_token=<jwt>` — ميثودز: `JoinRoom(roomId)`, `LeaveRoom(roomId)`,
`SendMessage(roomId, body)`، والحدث الوارد اسمه `message`.

---

## المستشار الذكي

### `POST /api/ai/ask`

```json
{ "message": "اشرحلي المكدس والطابور" }
```

**200** →

```json
{
  "intent": "explain",
  "answer": "شرح مبسّط لـالمكدس (Stack):",
  "bullets": [
    "**المكدس (Stack)** — بنية LIFO — آخر حاجة دخلت أول حاجة تطلع.",
    "مثال: زرار الـUndo، وترتيب استدعاء الدوال…",
    "نصيحة مذاكرة: العمليات push/pop من طرف واحد في O(1)…"
  ],
  "suggestions": ["اشرحلي المصفوفات والقوائم", "اقترح مواد الترم الجاي", "في تعارض في جدولي؟"]
}
```

`intent`: `explain` · `recommend` · `schedule` · `grades` · `help` · `external`

---

## الإدارة (Admin فقط)

### `GET /api/faculties`
**200** → `[{ id, code, nameAr, nameEn, icon, studentCount, courseCount, staffCount, levels: [{ id, number, nameAr, studentCount }] }]`

### `GET /api/admin/overview`
**200** → `{ faculties, levels, students, staff, courses, sections, enrollments, rooms, messages }`

### `GET /api/admin/users?q=&facultyId=&levelId=&page=1&pageSize=25`
**200** → `{ total, page, pageSize, rows: [{ id, code, fullName, role, facultyId, facultyName, levelId, levelNumber, active, gpa }] }`

### `POST /api/admin/users`
```json
{ "fullName": "طالب جديد", "role": "Student", "facultyId": 2, "levelId": 201 }
```
**200** → `{ "id": 7301, "code": "CS-1-0451", "fullName": "طالب جديد" }`
الكود بيتولّد تلقائيًا لو مش مبعوت، والباسورد الافتراضي هو باسورد الفرقة مع `MustChangePassword = true`.

### `DELETE /api/admin/users/{id}`
**200** → `{ "ok": true, "deletedId": 7301 }`
**400** → لو حاولت تحذف حساب إدارة أو عضو هيئة مسند لسكاشن.

### `POST /api/admin/levels/{id}/reset-password`
```json
{ "newPassword": "Oust@2027" }
```
**200** → `{ "updated": 450 }` — بيحدّث كل طلاب الفرقة ويفعّل `MustChangePassword`.

---

## الصحة

### `GET /api/health`
**200** → `{ "status": "ok", "service": "oust-api", "aiProvider": "rule-based", "time": "…" }`
الواجهة بتستخدمه عشان تقرر تشتغل على الـAPI ولا على وضع العرض التجريبي.

---

## أكواد الحالة المستخدمة

| الكود | المعنى في النظام ده |
| --- | --- |
| 200 | نجاح |
| 400 | بيانات ناقصة أو غير صالحة (مع `message` بالعربي) |
| 401 | مفيش توكن أو التوكن منتهي/غلط، أو بيانات دخول غلط |
| 403 | مسجّل لكن مش مسموح (دور تاني، أو كلية/سكشن تانية) |
| 404 | العنصر مش موجود |
| 500 | خطأ غير متوقع (بيتسجل في لوج الـAPI) |
