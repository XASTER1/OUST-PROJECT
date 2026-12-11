# نظام إدارة جامعة العبور للعلوم والتكنولوجيا — OUST University System

نظام كامل لإدارة الجامعة: واجهة ويب (HTML/CSS/JS بدون build step)، وAPI بـASP.NET Core 8،
وقاعدة بيانات SQL Server، مع شات للطلاب ومستشار ذكي يساعد الطالب في شرح المواد واختيار المقررات
ومراجعة الجدول.

مشروع مادة **Data Structures** — جامعة العبور للعلوم والتكنولوجيا (OUST).

---

## ١. نظرة سريعة

| العنصر | التفاصيل |
| --- | --- |
| الواجهة | `frontend/` — HTML + CSS + JavaScript عادي، RTL عربي، بهوية الجامعة (تركواز `#256270` + ذهبي `#C9A227`) واللوجو الرسمي |
| الباك إند | `backend/` — ASP.NET Core 8 Web API، EF Core 8، JWT، SignalR |
| قاعدة البيانات | `database/` — سكربتات SQL Server (مخطط + بيانات تأسيس مولّدة) |
| الأدوار | إدارة (Admin) · طالب (Student) · دكتور (Doctor) · معيد (Ta) |
| الكليات | هندسة · حاسبات ومعلومات · أعمال · صيدلة — كل كلية معزولة تمامًا |
| الفرق | ٤ فرق لكل كلية، **٤٥٠ طالب** في كل فرقة (٧٢٠٠ حساب إجمالًا) |
| الشات | روم لكل كلية + روم لكل فرقة، مع SignalR للّحظي وREST كبديل |
| المستشار الذكي | `IAiAdvisorService` — محلي rule-based شغال بدون أي مفتاح + مزوّد خارجي اختياري |
| الدرجات | مكوّنات لكل مقرر (كويزات ١٠ + عملي ١٠ + ميدتيرم ٢٠ + نهائي ٦٠) ومجموع وتقدير محسوب |

**الواجهة بتشتغل لوحدها**: لو الـAPI مش شغال، بتتحول تلقائيًا لوضع عرض تجريبي ببيانات مولّدة
(نفس الأعداد الحقيقية) وكل الصفحات شغالة. ولما الـAPI يشتغل، بتستخدمه هو.

---

## ٢. شجرة المشروع

```
oust-university-system/
├── README.md                     ← الملف ده
├── .gitignore
├── frontend/                     ← الواجهة (تشتغل لوحدها)
│   ├── index.html
│   ├── style.css
│   ├── app.js                    ← الراوتر والصفحات حسب الدور
│   ├── js/api.js                 ← طبقة البيانات (API حقيقي أو ديمو)
│   ├── js/demo-data.js           ← مولّد بيانات العرض التجريبي
│   ├── js/advisor.js             ← المستشار المحلي (نسخة الواجهة)
│   └── assets/                   ← اللوجو الرسمي + الأيقونة
├── backend/
│   ├── Oust.sln
│   └── src/Oust.Api/
│       ├── Program.cs            ← الإعداد، JWT، CORS، التهيئة
│       ├── appsettings.json
│       ├── Models/               ← الكيانات (Faculty, Level, AppUser, Course, Section …)
│       ├── Data/                 ← AppDbContext + DbSeeder + SeedCatalog (مولّد)
│       ├── Dtos/                 ← عقود الـAPI
│       ├── Services/             ← كلمات المرور، التوكن، حساب الدرجات، المستشار الذكي
│       ├── Hubs/ChatHub.cs       ← SignalR
│       └── Controllers/          ← Auth, Dashboard, Courses, Sections, Grades, Chat, Ai, Admin …
├── backend/src/Oust.Api/DataStructures/   ← ١٠ بنيات وخوارزميات مكتوبة بأيدينا (CS214)
├── database/
│   ├── 01_schema.sql             ← المخطط
│   ├── 02_reference_seed.sql     ← كليات/فرق/مقررات/مكوّنات/هيئة/سكاشن/رومات (مولّد)
│   ├── 03_accounts_seed.sql      ← ٧٢٠٠ حساب طالب + تسجيلات + درجات (مولّد)
│   ├── 04_verify.sql             ← استعلامات تحقق من الأعداد
│   └── tools/generate_seed.py    ← مولّد الـseed (المصدر الوحيد: كتالوج الواجهة)
└── docs/
    ├── documentation-ar.md       ← التوثيق الكامل (معمارية، ERD، مصفوفة الأدوار، ربط المتطلبات)
    ├── ERD.md                    ← مخطط العلاقات (Mermaid)
    ├── role-matrix.md            ← مصفوفة الصلاحيات
    ├── api-reference.md          ← كل الـendpoints
    └── security-notes.md         ← مخاطر كلمة المرور الموحّدة والتخفيفات
```

---

## ٣. التشغيل

### ٣.أ — الواجهة فقط (أسرع طريقة للعرض، ٣٠ ثانية)

محتاج Python 3 فقط (أو أي سيرفر ملفات ثابتة):

```bash
cd oust-university-system/frontend
python3 -m http.server 8000
# افتح: http://localhost:8000
```

الواجهة هتفتح في **وضع العرض التجريبي** وكل الصفحات شغالة ببيانات مولّدة.

> مهم: افتحها من سيرفر (`http://localhost:8000`) مش بالدبل كليك على الملف، عشان المتصفح
> بيقفل بعض الإمكانيات على `file://`.

### ٣.ب — الباك إند + قاعدة البيانات

**المتطلبات:** .NET SDK 8، وSQL Server (Express / Developer / LocalDB).

```bash
cd oust-university-system/backend
dotnet restore
dotnet run --project src/Oust.Api
```

هيشتغل على `http://localhost:5080`، وSwagger على `http://localhost:5080/swagger`.

عند أول تشغيل الـAPI بيعمل حاجتين تلقائيًا:
1. `EnsureCreated` — ينشئ قاعدة `OustUniversity` من الموديل.
2. `DbSeeder` — يملاها: ٤ كليات، ١٦ فرقة، ٨٠ مقرر، ١٦٠ سكشن، ١٦ عضو هيئة، ٧٢٠٠ طالب،
   ٣٦٠٠٠ تسجيل، درجات، و٢٠ روم شات.

لو عايز تربطها بـSQL Server كامل بدل LocalDB، عدّل `ConnectionStrings:Default` في
`appsettings.json`، مثال:

```json
"Default": "Server=localhost;Database=OustUniversity;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

**لو حابب تنشئ القاعدة بسكربتات SQL بنفسك** (أسرع في التهيئة وأوضح للعرض):

```text
SSMS → افتح database/01_schema.sql → Execute
     → 02_reference_seed.sql → Execute
     → 03_accounts_seed.sql  → Execute   (بينشئ ٧٢٠٠ حساب)
     → 04_verify.sql         → Execute   (يتأكد من الأعداد)
```

وبعدين في `appsettings.json` خلي `"Database": { "EnsureCreated": false, "Seed": false }`
عشان الـAPI ميعملش تهيئة تانية. (الـseeder أصلًا بيتخطى نفسه لو لقى مستخدمين موجودين.)

بعد ما الـAPI يشتغل، اربط الواجهة بيه:

```text
افتح http://localhost:8000 → «إعدادات الاتصال» → اكتب http://localhost:5080 → حفظ
```

أو افتحها مباشرة بالرابط:

```text
http://localhost:8000/?api=http://localhost:5080
```

---

## ٤. الحسابات الافتراضية

| الدور | اسم المستخدم | كلمة المرور |
| --- | --- | --- |
| الإدارة | `admin` | `Admin@2026` |
| دكتور | `DR-CS-01` (وأي `DR-<كلية>-01/02`) | `Doctor@2026` |
| معيد | `TA-CS-01` (وأي `TA-<كلية>-01/02`) | `Ta@2026` |
| طالب | `CS-1-0001` … `CS-1-0450` | `Oust@` + آخر 4 من كوده (مثال: `CS-1-0042` → `Oust@0042`) |

- أكواد الطلاب: `<كود الكلية>-<الفرقة>-<تسلسل>` مثل `ENG-3-0142` أو `PHR-4-0007`.
- **كل طالب ليه كلمة مرور مؤقتة خاصة بيه** (مش موحّدة): `Oust@` + آخر 4 حروف من كوده،
  والنظام بيجبره يغيّرها أول دخول (`MustChangePassword`). الإدارة تقدر تولّد كلمات مؤقتة
  جديدة لفرقة كاملة من صفحة «الكليات والفرق».
- في وضع العرض التجريبي تقدر تدخل بأي كود طالب بكلمة المرور المؤقتة بتاعته (`Oust@` + آخر 4).

**دخول سريع للعرض التجريبي:** `?demo=admin` أو `?demo=CS-1-0001&view=grades`
(بيشتغل في وضع الديمو فقط).

---

## ٥. كل دور بيعمل إيه

| الدور | الصفحات |
| --- | --- |
| **طالب** | لوحة التحكم · موادي (مكوّنات الدرجات) · الجدول (بكشف التعارض) · درجاتي (طباعة) · المستشار الذكي · شات الفرقة · حسابي |
| **دكتور** | لوحة التحكم · مقرراتي · رصد الدرجات (كشف السكشن وتعديل كل مكوّن) · المستشار · رومات الكلية · حسابي |
| **معيد** | نفس الدكتور بس على سكاشنه هو فقط |
| **إدارة** | لوحة التحكم · الكليات والفرق (إعادة تعيين كلمة مرور فرقة) · إدارة الحسابات (إضافة/حذف/بحث/تصفية) · المقررات · الرومات · حسابي |

الحذف النهائي للحسابات متاح للإدارة فقط، ومحمي على مستوى الـAPI (`[Authorize(Roles="Admin")]`)
مش على مستوى الواجهة بس.

---

## ٦. المستشار الذكي

واجهة واحدة `IAiAdvisorService` وتنفيذين:

1. **`RuleBasedAdvisorService`** (الافتراضي) — شغال من غير أي مفتاح، بيقرأ بيانات الطالب
   الحقيقية من قاعدة البيانات ويجاوب على ٤ أنواع أسئلة:
   - **شرح موضوع**: قاموس مفاهيم (٢٤ مفهوم: مكدس، طابور، شجرة، تعقيد، تطبيع، JOIN، OOP،
     تفاضل، احتمال، محاسبة، حركية الدواء …) + محاور المقرر نفسه كخطة مذاكرة.
   - **اختيار مواد**: بيراعي الفرقة، المتطلبات السابقة، والحد الأقصى للتحميل (١٨ ساعة).
   - **تعارض الجدول**: بيكشف التعارض بين السكاشن ويقترح الحل.
   - **تحليل الدرجات**: المتوسط، أقوى وأضعف مقرر، وخطة عملية.
2. **`ExternalAiAdvisorService`** — أي مزوّد متوافق مع OpenAI. بيتفعّل بمفتاح في الإعدادات،
   وأي فشل بيرجع تلقائيًا للمحلي.

```json
"Ai": { "UseExternal": true, "BaseUrl": "https://api.openai.com/v1", "Model": "gpt-4o-mini", "ApiKey": "sk-..." }
```

---

## ٧. الـAPI (ملخص)

| الميثود | المسار | مين يستخدمه |
| --- | --- | --- |
| POST | `/api/auth/login` | الكل |
| GET | `/api/auth/me` | الكل |
| POST | `/api/auth/change-password` | الكل |
| GET | `/api/dashboard` | الكل (المحتوى حسب الدور) |
| GET | `/api/courses` · `/api/courses/{id}` | الكل |
| GET | `/api/enrollments/mine` · `/api/grades/mine` | طالب |
| GET | `/api/sections/mine` | الكل |
| GET | `/api/sections/{id}/roster` | دكتور / معيد / إدارة |
| POST | `/api/grades` | دكتور / معيد |
| GET | `/api/chat/rooms` · `/api/chat/rooms/{id}/messages` | الكل (حسب الصلاحية) |
| POST | `/api/chat/rooms/{id}/messages` | الكل (حسب الصلاحية) |
| POST | `/api/ai/ask` | الكل |
| GET | `/api/faculties` | الكل |
| GET | `/api/admin/users` · POST · DELETE | إدارة |
| POST | `/api/admin/levels/{id}/reset-password` | إدارة |
| GET | `/api/admin/overview` | إدارة |
| GET | `/api/health` | عام |

التفاصيل الكاملة في [`docs/api-reference.md`](docs/api-reference.md).

---

## ٨. النشر على GitHub

المشروع جاهز للرفع زي ما هو (`.gitignore` مستثني `bin/`, `obj/`, `.vs/`, `node_modules`,
و`appsettings.Development.json` اللي فيه أي أسرار محلية).

١) اعمل ريبو فاضي على GitHub (بدون README ولا .gitignore، عشان مفيش تعارض).

٢) من جوه مجلد المشروع:

```bash
cd oust-university-system
git init
git add .
git commit -m "OUST university management system: frontend + ASP.NET Core API + SQL Server"
git branch -M main
git remote add origin https://github.com/<username>/<repo-name>.git
git push -u origin main
```

٣) لو لسه مسجلش دخول من الجهاز:

```bash
git config --global user.name  "اسمك"
git config --global user.email "your@email.com"
```

٤) بعد الرفع: ضيف وصف للريبو و`topics` زي `aspnet-core`, `sql-server`, `university-management`.

> لو ظهر خطأ `remote origin already exists`، اكتب:
> `git remote set-url origin https://github.com/<username>/<repo>.git`

---

## ٩. استكشاف الأخطاء

| المشكلة | الحل |
| --- | --- |
| الواجهة بتقول «وضع العرض التجريبي» | الـAPI مش شغال، أو الـCORS مش بيسمح. شغّل الباك إند وتأكد إن `Cors:Origins` فيه `http://localhost:8000` |
| `A network-related error` عند تشغيل الـAPI | SQL Server/LocalDB مش شغال، أو اسم السيرفر غلط في `ConnectionStrings:Default` |
| `Cannot open database "OustUniversity"` | شغّل الـAPI بصلاحية تنشئ قواعد، أو نفّذ `01_schema.sql` يدويًا |
| الدخول بيرفض الباسورد | جرّب `admin` / `Admin@2026`. لو لسه، شغّل `04_verify.sql` وتأكد إن `PasswordHash` بيبدأ بـ`PBKDF2$` |
| `dotnet: command not found` | نزّل .NET SDK 8 من dotnet.microsoft.com |
| الشات مش بيتحدّث لوحده | طبيعي في وضع الديمو؛ في وضع الـAPI الواجهة بتعمل polling كل ٦ ثواني، وSignalR متاح على `/hubs/chat` |

---

## ١٠. حالة التحقق (بصراحة)

**اتحقق منه فعليًا:**
- الواجهة: تشغيل محلي + `node --check` على كل ملفات JS + متصفح حقيقي (Chrome headless) وصور
  لكل الصفحات في الأدوار الأربعة (دخول، لوحة طالب، درجات، مستشار، شات، كشف درجات دكتور،
  إدارة الحسابات، الكليات والفرق).
- توليد البيانات: ٤ كليات، ١٦ فرقة، ٧٢٠٠ طالب، ٨٠ مقرر، ١٦٠ سكشن، ٣٦٠٠٠ تسجيل، ٢٠ روم.
- منطق المستشار: تم اختباره على ٦ أنواع أسئلة (شرح موضوع، شرح مقرر، اقتراح مواد، تعارض جدول،
  تحليل درجات، سؤال غير مفهوم).
- هاش كلمة المرور: خوارزمية PBKDF2-HMAC-SHA256 اتطابقت مع متجه مرجعي معروف (RFC 6070/SHA-256).

**لم يُتحقق منه (بيئة العمل هنا مفيهاش .NET ولا SQL Server):**
- لم يتم `dotnet build` ولا تشغيل الـAPI ولا تنفيذ سكربتات SQL. الكود مكتوب بأنماط ASP.NET Core 8
  القياسية ومتّسق فيما بينه (الموديل ↔ DTOs ↔ الـendpoints ↔ استدعاءات الواجهة)، لكن أول
  `dotnet build` على جهازك ممكن يطلّع تحذيرات أو تعديلات بسيطة.
- الشات اللحظي عبر SignalR متاح في الباك إند، لكن الواجهة بتستخدم REST polling عشان تشتغل
  من غير أي مكتبات خارجية.

---

## ١١. مصادر الهوية البصرية

اللوجو مأخوذ من الموقع الرسمي للجامعة (oust.edu.eg)، والألوان من ملف الثيم الرسمي
(`--thm-base: #256270`). لو الجامعة حدّثت اللوجو، استبدل `frontend/assets/logo-oust.png`.
