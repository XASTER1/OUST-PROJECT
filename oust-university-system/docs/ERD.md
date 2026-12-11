# ERD — مخطط علاقات قاعدة البيانات

```mermaid
erDiagram
    FACULTIES ||--o{ LEVELS : "تحتوي"
    FACULTIES ||--o{ COURSES : "تقدّم"
    FACULTIES ||--o{ USERS : "تنتمي إليها"
    FACULTIES ||--o{ CHATROOMS : "روم كليتها"
    LEVELS ||--o{ USERS : "طلاب الفرقة"
    LEVELS ||--o{ CHATROOMS : "روم فرقتها"

    COURSES ||--o{ GRADECOMPONENTS : "مكوّنات الدرجة"
    COURSES ||--o{ SECTIONS : "سكاشن"
    COURSES ||--o{ ENROLLMENTS : "تسجيلات"

    USERS ||--o{ SECTIONS : "دكتور / معيد"
    SECTIONS ||--o{ ENROLLMENTS : "طلاب السكشن"
    USERS ||--o{ ENROLLMENTS : "تسجيل الطالب"

    ENROLLMENTS ||--o{ GRADEENTRIES : "درجات المكوّنات"
    GRADECOMPONENTS ||--o{ GRADEENTRIES : "المكوّن"

    CHATROOMS ||--o{ CHATMESSAGES : "رسائل"
    USERS ||--o{ CHATMESSAGES : "المرسل"

    FACULTIES {
        int Id PK
        nvarchar Code UK "ENG / CS / BUS / PHR"
        nvarchar NameAr
        nvarchar NameEn
    }

    LEVELS {
        int Id PK
        int FacultyId FK
        int Number "1..4"
        nvarchar NameAr
    }

    USERS {
        int Id PK
        nvarchar Username UK "CS-1-0001 / DR-CS-01 / admin"
        nvarchar FullName
        nvarchar PasswordHash "PBKDF2$..."
        nvarchar Role "Admin|Student|Doctor|Ta"
        int FacultyId FK
        int LevelId FK
        bit MustChangePassword
        bit IsActive
        float Gpa
    }

    COURSES {
        int Id PK
        nvarchar Code UK "CS211"
        nvarchar NameAr
        int CreditHours
        int FacultyId FK
        int LevelNumber
        nvarchar Topics "محاور مفصولة بـ |"
        nvarchar PrerequisiteCode
    }

    GRADECOMPONENTS {
        int Id PK
        int CourseId FK
        nvarchar Name
        decimal Weight "مجموع الأوزان = 100"
        decimal MaxScore
    }

    SECTIONS {
        int Id PK
        int CourseId FK
        int DoctorId FK
        int TaId FK
        nvarchar Day
        nvarchar StartTime
        nvarchar EndTime
        nvarchar Room
        int Capacity
    }

    ENROLLMENTS {
        int Id PK
        int StudentId FK
        int SectionId FK
        int CourseId FK
        nvarchar Semester
        nvarchar Status
        datetime2 CreatedAt
    }

    GRADEENTRIES {
        int Id PK
        int EnrollmentId FK
        int ComponentId FK
        decimal Score
        int EnteredById FK
        datetime2 EnteredAt
    }

    CHATROOMS {
        int Id PK
        nvarchar Name
        nvarchar Type "Faculty|Level|General"
        int FacultyId FK
        int LevelId FK
        nvarchar Description
    }

    CHATMESSAGES {
        int Id PK
        int RoomId FK
        int SenderId FK
        nvarchar Body
        datetime2 SentAt
    }
```

## القيود (Constraints)

| القيد | الجدول | الغرض |
| --- | --- | --- |
| `UQ_Faculties_Code` | Faculties | كود كلية فريد |
| `UQ_Levels_FacultyId_Number` | Levels | فرقة واحدة لكل رقم داخل الكلية |
| `UQ_Users_Username` | Users | الرقم الجامعي فريد على مستوى الجامعة |
| `UQ_Courses_Code` | Courses | كود المقرر فريد |
| `UQ_Enrollments_StudentId_SectionId` | Enrollments | مفيش تسجيل مكرر |
| `UQ_GradeEntries_EnrollmentId_ComponentId` | GradeEntries | درجة واحدة لكل مكوّن (upsert) |
| `CK_Users_Role` | Users | الأدوار المسموحة فقط |
| `CK_Enrollments_Status` | Enrollments | حالات التسجيل المسموحة |
| `CK_ChatRooms_Type` | ChatRooms | أنواع الرومات المسموحة |

## سلوك الحذف

| العلاقة | السلوك | الأثر |
| --- | --- | --- |
| Faculty → Levels, Courses, ChatRooms | CASCADE | حذف كلية يمسح هيكلها |
| Student → Enrollments → GradeEntries | CASCADE | حذف طالب يمسح تسجيلاته ودرجاته |
| Doctor/Ta → Sections | RESTRICT | لازم إعادة إسناد السكاشن الأول (رسالة واضحة في الـAPI) |
| Sender → ChatMessages | RESTRICT | الـAPI بيمسح رسائل المستخدم قبل حذفه |
| Room → ChatMessages | CASCADE | حذف الروم يمسح رسائله |

## تحويل العلاقات من ERD للجداول

- كل علاقة **1:N** اتحوّلت لمفتاح أجنبي في الجدول الأطراف (الـN).
- علاقة الطالب بالسكشن **M:N** اتحوّلت لجدول وسيط `Enrollments` بيحمل بيانات إضافية
  (الترم، الحالة).
- علاقة التسجيل بالمكوّن **M:N** اتحوّلت لجدول `GradeEntries` بيحمل الدرجة نفسها.
- `Courses.LevelNumber` و`Courses.FacultyId` بدل علاقة مباشرة بجدول `Levels`، لأن المقرر
  بينتمي لفترة دراسية داخل كلية، والتسجيل هو اللي بيربط الطالب بالسكشن الفعلي.
