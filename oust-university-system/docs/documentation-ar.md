# التوثيق الفني — نظام إدارة جامعة العبور (OUST)

مشروع مادة Data Structures. يغطي هذا الملف: المعمارية، مخطط قاعدة البيانات، مصفوفة الأدوار،
ربط كل متطلب بالوحدة المسؤولة عنه، وسيناريو عرض عملي.

---

## ١. المتطلبات كما طُلبت، وربطها بالوحدات

| # | المتطلب | مكان التنفيذ |
| --- | --- | --- |
| ١ | سيستم كامل لجامعة العبور بلوجوها | `frontend/assets/logo-oust.png` (اللوجو الرسمي من oust.edu.eg) + الهوية اللونية من `theme-color.css` الرسمي |
| ٢ | كود متقسم: `index.html` + `style.css` + JS | `frontend/index.html`, `frontend/style.css`, `frontend/app.js` + `frontend/js/*` |
| ٣ | `.NET` باك إند | `backend/src/Oust.Api` (ASP.NET Core 8 Web API) |
| ٤ | SQL database | `database/01_schema.sql` + EF Core (`AppDbContext`) |
| ٥ | فرق بين المستخدمين (أدمن / طالب / دكتور / معيد) | `UserRole` + `[Authorize(Roles=…)]` في كل Controller + قائمة تنقل مختلفة لكل دور في `app.js` |
| ٦ | كل كلية جروب لوحدها | `Faculty` ككيان مستقل، وكل استعلام مقيّد بـ`FacultyId` من التوكن (مش من العميل) |
| ٧ | كل فرقة ليها نظامها | `Level` (١..٤) لكل كلية، ومقرراتها وسكاشنها وروم شاتها |
| ٨ | شبكة/Network للموضوع | `ChatRoom` نوعان (كلية / فرقة) + `ChatHub` (SignalR) + REST fallback |
| ٩ | شات للطلاب | `ChatController` + `ChatHub` + صفحة «شات الطلاب» |
| ١٠ | أداة AI تبسّط للطلاب + تساعد في اختيار المواد والمواعيد | `IAiAdvisorService` → `RuleBasedAdvisorService` (شغال بدون مفتاح) + `AiController` + صفحة «المستشار الذكي» |
| ١١ | تسهيل تقسيم الدرجات | `GradeComponent` (كويزات/عملي/ميدتيرم/نهائي) + `GradeCalculator` + صفحة رصد الدرجات |
| ١٢ | ٤٥٠ طالب لكل فرقة، كل واحد ليه ID وباسورد موحّد | `DbSeeder` / `03_accounts_seed.sql`: ٤٥٠ × ٤ × ٤ = **٧٢٠٠ حساب**، كلمة مرور موحّدة لكل فرقة |
| ١٣ | الأمن بس اللي يشيل الحسابات | `AdminController.DeleteUser` بـ`[Authorize(Roles="Admin")]` — مفيش أي endpoint تاني بيحذف مستخدم |

---

## ٢. المعمارية

```
┌──────────────────────────────────────────────────────────────┐
│  المتصفح — frontend/                                         │
│  index.html + style.css + app.js                             │
│      app.js (راوتر + صفحات حسب الدور)                        │
│           │                                                  │
│           ├── js/api.js ────────► fetch /api/...  (وضع API)  │
│           │        └───────────► Demo (بيانات محلية مولّدة)   │
│           └── js/advisor.js ───► مستشار محلي (وضع الديمو)    │
└───────────────────────────┬──────────────────────────────────┘
                            │ HTTPS + JWT (Bearer)
┌───────────────────────────▼──────────────────────────────────┐
│  ASP.NET Core 8 — backend/src/Oust.Api                       │
│  Controllers  ←  DTOs  ←  Services  ←  EF Core  →  SQL Server │
│  AuthController · DashboardController · CoursesController     │
│  SectionsController · GradesController · ChatController       │
│  AiController · AdminController · FacultiesController         │
│  Services: PasswordService · TokenService · GradeCalculator   │
│            IAiAdvisorService (RuleBased | External)           │
│  Hubs: ChatHub (SignalR)                                      │
└───────────────────────────┬──────────────────────────────────┘
                            │ EF Core 8
┌───────────────────────────▼──────────────────────────────────┐
│  SQL Server — OustUniversity                                 │
│  Faculties · Levels · Users · Courses · GradeComponents        │
│  Sections · Enrollments · GradeEntries · ChatRooms · ChatMessages │
└──────────────────────────────────────────────────────────────┘
```

### مسار الطلب (مثال: رصد درجة)

1. الدكتور يعدّل خانة درجة في صفحة «رصد الدرجات».
2. `app.js` → `Api.saveGrade(enrollmentId, componentId, score)` → `POST /api/grades` بـJWT.
3. `GradesController.Save` يتحقق من: (أ) الدور دكتور/معيد، (ب) إن السكشن بتاعه فعلًا،
   (ج) إن المكوّن تابع لنفس المقرر، (د) إن الدرجة بين ٠ والعظمى.
4. الحفظ في `GradeEntries` (upsert على `EnrollmentId + ComponentId`).
5. الواجهة تعيد حساب المجموع والتقدير محليًا فورًا (`Api.computeTotal`) بدون رحلة إضافية.

### مسار الطلب (مثال: سؤال للمستشار)

`POST /api/ai/ask` → `AiController` يبني `AdvisorContext` من قاعدة البيانات (مقررات الكلية،
تسجيلات الطالب، درجاته، جدوله) → `AiAdvisorRouter` يختار المزوّد → يرجع
`{ answer, bullets, suggestions }` → الواجهة تعرضها كنقاط.

---

## ٣. مخطط قاعدة البيانات (ERD)

```
Faculties 1 ──── * Levels 1 ──── * Users (Students)
    │                  │
    │                  └──── * ChatRooms (type = Level)
    │
    ├──── * Courses 1 ── * GradeComponents
    │          │
    │          └──── * Sections 1 ── * Enrollments * ── 1 Users (Student)
    │                    │                  │
    │                    │                  └──── * GradeEntries * ── 1 GradeComponents
    │                    └── Doctor / Ta (Users)
    │
    └──── * ChatRooms (type = Faculty) 1 ── * ChatMessages * ── 1 Users (Sender)
```

### الجداول

| الجدول | الغرض | أهم الأعمدة |
| --- | --- | --- |
| `Faculties` | الكليات الأربع | `Code` (فريد), `NameAr`, `NameEn` |
| `Levels` | الفرق (١..٤) لكل كلية | `FacultyId`, `Number` — فريد مع بعض |
| `Users` | كل الحسابات | `Username` (فريد), `PasswordHash`, `Role`, `FacultyId`, `LevelId`, `MustChangePassword` |
| `Courses` | المقررات | `Code` (فريد), `FacultyId`, `LevelNumber`, `Topics`, `PrerequisiteCode` |
| `GradeComponents` | مكوّنات الدرجة | `CourseId`, `Weight`, `MaxScore` |
| `Sections` | السكاشن | `CourseId`, `DoctorId`, `TaId`, `Day`, `StartTime`, `EndTime`, `Room` |
| `Enrollments` | تسجيل طالب في سكشن | `StudentId` + `SectionId` (فريد مع بعض), `Semester`, `Status` |
| `GradeEntries` | درجة مكوّن | `EnrollmentId` + `ComponentId` (فريد مع بعض), `Score`, `EnteredById` |
| `ChatRooms` | رومات الشات | `Type` (Faculty/Level), `FacultyId`, `LevelId` |
| `ChatMessages` | الرسائل | `RoomId`, `SenderId`, `Body`, `SentAt` |

**القيود المهمة:**
- `UNIQUE(StudentId, SectionId)` — مفيش تسجيل مكرر لنفس السكشن.
- `UNIQUE(EnrollmentId, ComponentId)` — درجة واحدة لكل مكوّن لكل طالب (upsert).
- `ON DELETE CASCADE` على الطالب → تسجيلاته → درجاته (حذف نظيف).
- `RESTRICT` على الدكتور/المعيد في `Sections` — مينفعش تمسح عضو هيئة مسند لسكاشن.

---

## ٤. مصفوفة الأدوار

| القدرة | Admin | Student | Doctor | Ta |
| --- | :-: | :-: | :-: | :-: |
| دخول النظام | ✅ | ✅ | ✅ | ✅ |
| تغيير كلمة المرور | ✅ | ✅ | ✅ | ✅ |
| عرض لوحة التحكم | ✅ (إحصاءات الجامعة) | ✅ (مقرراتي) | ✅ (سكاشني) | ✅ (سكاشني) |
| عرض المقررات | كل الكليات | كلية الطالب | كلية الدكتور | كلية المعيد |
| عرض الجدول | كل السكاشن | سكاشنه | سكاشنه | سكاشنه |
| عرض درجاته | — | ✅ | — | — |
| رصد/تعديل درجة | ❌ | ❌ | ✅ (سكاشنه) | ✅ (سكاشنه) |
| كشف سكشن بالدرجات | ✅ | ❌ | ✅ | ✅ |
| الشات | كل الرومات | روم كليته + فرقته | رومات كليته | رومات كليته |
| المستشار الذكي | ✅ | ✅ | ✅ | ✅ |
| إنشاء حساب | ✅ | ❌ | ❌ | ❌ |
| حذف حساب | ✅ | ❌ | ❌ | ❌ |
| إعادة تعيين كلمة مرور فرقة | ✅ | ❌ | ❌ | ❌ |

التحقق على السيرفر (`[Authorize]` + فحص العلاقة داخل الـaction)، والواجهة بتخفي الأزرار
غير المسموحة كطبقة تجميلية فقط — مش هي الحماية.

---

## ٥. الأمان

1. **كلمات المرور**: PBKDF2-HMAC-SHA256، ١٠٠٬٠٠٠ دورة، salt عشوائي ١٦ بايت، مفتاح ٣٢ بايت،
   ومقارنة بزمن ثابت (`CryptographicOperations.FixedTimeEquals`). مفيش نص صريح في أي مكان.
2. **الجلسات**: JWT موقّع HS256، فيه `NameIdentifier` و`Role` و`FacultyId` و`LevelId`،
   وصلاحية ١٢ ساعة. الـkey من `appsettings.json` ولازم يتغير قبل النشر.
3. **الصلاحيات**: كل endpoint عليه `[Authorize]`، وكل endpoint حسّاس عليه دور محدد،
   وكل عملية على بيانات طالب بتتحقق من العلاقة (دكتور السكشن / كلية الطالب) مش من الـID بس.
4. **العزل بين الكليات**: `FacultyId` بيُقرأ من التوكن، مش من الـrequest، فمفيش تجاوز.
5. **كلمة المرور الموحّدة**: أخطر نقطة في التصميم ده — مشروحة بالتفصيل مع التخفيفات في
   [`security-notes.md`](security-notes.md).

---

## ٦. المستشار الذكي — التفاصيل

```
IAiAdvisorService
 ├── RuleBasedAdvisorService   ← الافتراضي، شغال بدون مفتاح
 └── ExternalAiAdvisorService  ← اختياري (OpenAI-compatible)، بيرجع للمحلي عند أي فشل
AiAdvisorRouter يختار حسب Ai:UseExternal + وجود Ai:ApiKey
```

المحلي بيشتغل على ٤ نوايا (Intent) بالترتيب:

| النية | الكلمات المفتاحية | المصدر |
| --- | --- | --- |
| `schedule` | تعارض، جدول، مواعيد | سكاشن الطالب من `Enrollments` |
| `grades` | معدلي، درجاتي، gpa | `GradeEntries` + `GradeCalculator` |
| `recommend` | اقترح، مواد، خطة | `Courses` + `PrerequisiteCode` + `EnrolledCodes` + حد ١٨ ساعة |
| `explain` | اشرح، فسر، أو كود مقرر/مصطلح | قاموس ٢٤ مفهوم + `Courses.Topics` |
| `help` (fallback) | أي حاجة تانية | قائمة القدرات |

مثال مخرج حقيقي:

> **اقترح مواد الترم الجاي** →
> عندك ٦ مقرر متاح مناسب لمستواك (١٦ ساعة معتمدة من أصل ١٨):
> • هياكل البيانات (CS211) — ٤ ساعات، متطلب سابق CS111 ✔ …

---

## ٧. سيناريو العرض (٥ دقائق)

1. **الواجهة بدون خادم** — `python3 -m http.server 8000`، افتح `http://localhost:8000`.
   اللوجو والهوية، وأربع حسابات تجربة في شاشة الدخول.
2. **طالب** (`CS-1-0001`): لوحة التحكم (٥ مقررات، ١٣ ساعة، متوسط، معدل) → «درجاتي»
   (تفصيل كل مكوّن + التقدير + طباعة) → «الجدول» (٥ أيام، كشف تعارض).
3. **المستشار الذكي**: «اشرحلي المكدس والطابور» → شرح + مثال + نصيحة،
   بعدها «اقترح مواد الترم الجاي» → قائمة بمتطلباتها، بعدها «في تعارض في جدولي؟».
4. **شات**: روم الكلية + روم الفرقة، ابعت رسالة وبتظهر فورًا.
5. **دكتور** (`DR-CS-01`): «رصد الدرجات» → اختيار سكشن (٤٥٠ طالب) → تعديل درجة
   → المجموع والتقدير بيتحدّثوا فورًا.
6. **إدارة** (`admin`): «الكليات والفرق» (٤ كليات × ٤ فرق × ٤٥٠ طالب + إعادة تعيين كلمة مرور فرقة)
   → «إدارة الحسابات» (بحث، تصفية، إضافة، حذف نهائي).
7. **الباك إند**: `dotnet run` → Swagger → جرّب `POST /api/auth/login` و`GET /api/dashboard`،
   والواجهة تتحول تلقائيًا لوضع الـAPI.

---

## ٨. قرارات تصميم مقصودة

| القرار | السبب |
| --- | --- |
| الواجهة بدون أي مكتبة خارجية | تشتغل offline وتُعرض في أي لاب، ومفيش `npm install` |
| وضع ديمو كامل في الواجهة | العرض ميعتمدش على SQL Server شغال |
| `Topics` نص مفصول بـ`\|` بدل جدول منفصل | محاور المقرر بتُقرأ كوحدة واحدة للمستشار، ومفيش استعلام عليها |
| الوقت كـ`nvarchar` (`08:00`) | مقارنة نصية مباشرة للتعارض، وتوافق تام مع الـJSON |
| مكوّنات الدرجة موحّدة لكل مقرر | تبسيط للعرض؛ تصميمها كجدول بيسمح بأي توزيع لكل مقرر |
| `MustChangePassword` | يعالج خطر الباسورد الموحّد بأقل احتكاك ممكن |
| حذف/إيقاف | `IsActive` للإيقاف المؤقت، والحذف النهائي للإدارة فقط مع تأكيد |

---

## ٨.ب — طبقة البيانات (CS214) والشبكات (CS212)

عشرة ملفات في `backend/src/Oust.Api/DataStructures/` مكتوبة بأيدينا، كل ملف بيبدأ بتعليق
فيه تعقيد كل دالة:

| البنية | مكانها في النظام | Average |
| --- | --- | --- |
| `SinglyLinkedList` | `ChatHistoryCache` — آخر 50 رسالة لكل روم | Add O(1) / Find O(n) |
| `DoublyLinkedList` | سجل نشاط الطالب | Add/Remove O(1) |
| `LinkedStack` | `GradeUndoService` + `POST /api/grades/undo` | كل العمليات O(1) |
| `CircularQueue` | `AdvisorRequestQueue` + `SectionWaitingList` | O(1) |
| `BinarySearchTree` | كتالوج المقررات مرتّب بـ`InOrder` | O(log n) |
| `UniversityTree` | كلية ← فرقة ← مقرر ← سكشن | O(n) مرور |
| `HashTable` | `SessionDirectory` (توكن ← مستخدم) | O(1) |
| `Graph` | المتطلبات السابقة + خطة الدراسة | O(V+E) |
| `SearchAlgorithms` | البحث السريع في لوحة الإدارة | O(n) / O(log n) |
| `SortAlgorithms` | ترتيب الطلاب بالمعدل (Merge Sort) | O(n log n) |

التحليل الكامل في `docs/complexity.md`، والشبكات في `docs/network-design.md`،
وصفحة القياس في الواجهة: **«هياكل البيانات»**.

## ٩. القيود المعروفة

- الشات في الواجهة بـpolling كل ٦ ثواني (SignalR جاهز في الباك إند لكن الواجهة مش بتستخدمه
  عشان تفضل بدون مكتبات).
- مفيش تسجيل مواد ذاتي من الطالب (التسجيل بيتولّد في الـseed) — الإضافة متاحة كتوسّع واضح.
- صفحة القياس بتستخدم أرقام الـAPI لما يكون شغال، ونسخة JS (`frontend/js/structures.js`) لما يكون واقف.
- المستشار المحلي قاموس + قواعد، مش نموذج لغوي؛ بيدي إجابات مفيدة ومتوقعة على الأسئلة
  الأكاديمية الشائعة، ولو محتاج إجابات مفتوحة استخدم المزوّد الخارجي بمفتاح.
- مشروع المادة ده مش نظام إنتاجي: مفيش rate limiting ولا audit log ولا استرجاع كلمة مرور
  بالإيميل.
