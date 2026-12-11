-- =====================================================================
-- 01_schema.sql — مخطط قاعدة بيانات نظام جامعة العبور (SQL Server)
-- نفس الشكل اللي بيولّده EF Core (EnsureCreated) من AppDbContext.cs،
-- فتقدر تشتغل بالمسارين: السكربتات دي، أو تشغيل الـAPI ويبني القاعدة لوحده.
-- التشغيل: SSMS → افتح الملف → Execute (أو sqlcmd -S . -i 01_schema.sql)
-- =====================================================================

IF DB_ID(N'OustUniversity') IS NULL
    CREATE DATABASE OustUniversity;
GO

USE OustUniversity;
GO

-- ---------------------------------------------------------------- الكليات
IF OBJECT_ID(N'dbo.Faculties', N'U') IS NULL
CREATE TABLE dbo.Faculties (
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Faculties PRIMARY KEY,
    Code      NVARCHAR(450) NOT NULL,
    NameAr    NVARCHAR(MAX) NOT NULL,
    NameEn    NVARCHAR(MAX) NOT NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Faculties_Code')
    CREATE UNIQUE INDEX IX_Faculties_Code ON dbo.Faculties (Code);
GO

-- ---------------------------------------------------------------- الفرق
IF OBJECT_ID(N'dbo.Levels', N'U') IS NULL
CREATE TABLE dbo.Levels (
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Levels PRIMARY KEY,
    FacultyId INT NOT NULL,
    Number    INT NOT NULL,
    NameAr    NVARCHAR(MAX) NOT NULL,
    CONSTRAINT FK_Levels_Faculties FOREIGN KEY (FacultyId) REFERENCES dbo.Faculties (Id) ON DELETE CASCADE
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Levels_FacultyId_Number')
    CREATE UNIQUE INDEX IX_Levels_FacultyId_Number ON dbo.Levels (FacultyId, Number);
GO

-- ---------------------------------------------------------------- المستخدمون
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users (
    Id                 INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Username           NVARCHAR(450) NOT NULL,
    FullName           NVARCHAR(MAX) NOT NULL,
    Email              NVARCHAR(MAX) NOT NULL,
    PasswordHash       NVARCHAR(MAX) NOT NULL,   -- PBKDF2$iterations$salt$key
    Role               NVARCHAR(20) NOT NULL,    -- Admin / Student / Doctor / Ta
    FacultyId          INT NULL,
    LevelId            INT NULL,
    MustChangePassword BIT NOT NULL CONSTRAINT DF_Users_MustChangePassword DEFAULT (0),
    IsActive           BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAt          DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
    Gpa                FLOAT NOT NULL CONSTRAINT DF_Users_Gpa DEFAULT (0),
    CONSTRAINT FK_Users_Faculties FOREIGN KEY (FacultyId) REFERENCES dbo.Faculties (Id),
    CONSTRAINT FK_Users_Levels FOREIGN KEY (LevelId) REFERENCES dbo.Levels (Id),
    CONSTRAINT CK_Users_Role CHECK (Role IN (N'Admin', N'Student', N'Doctor', N'Ta'))
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Users_Username')
    CREATE UNIQUE INDEX IX_Users_Username ON dbo.Users (Username);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Users_FacultyId')
    CREATE INDEX IX_Users_FacultyId ON dbo.Users (FacultyId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Users_LevelId')
    CREATE INDEX IX_Users_LevelId ON dbo.Users (LevelId);
GO

-- ---------------------------------------------------------------- المقررات
IF OBJECT_ID(N'dbo.Courses', N'U') IS NULL
CREATE TABLE dbo.Courses (
    Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Courses PRIMARY KEY,
    Code             NVARCHAR(450) NOT NULL,
    NameAr           NVARCHAR(MAX) NOT NULL,
    CreditHours      INT NOT NULL,
    FacultyId        INT NOT NULL,
    LevelNumber      INT NOT NULL,
    Description      NVARCHAR(MAX) NOT NULL,
    Topics           NVARCHAR(MAX) NOT NULL,      -- محاور مفصولة بـ |
    PrerequisiteCode NVARCHAR(MAX) NOT NULL,
    CONSTRAINT FK_Courses_Faculties FOREIGN KEY (FacultyId) REFERENCES dbo.Faculties (Id)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Courses_Code')
    CREATE UNIQUE INDEX IX_Courses_Code ON dbo.Courses (Code);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Courses_FacultyId')
    CREATE INDEX IX_Courses_FacultyId ON dbo.Courses (FacultyId);
GO

-- ---------------------------------------------------------------- مكوّنات الدرجات
IF OBJECT_ID(N'dbo.GradeComponents', N'U') IS NULL
CREATE TABLE dbo.GradeComponents (
    Id       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GradeComponents PRIMARY KEY,
    CourseId INT NOT NULL,
    Name     NVARCHAR(MAX) NOT NULL,
    Weight   DECIMAL(5,2) NOT NULL,
    MaxScore DECIMAL(6,2) NOT NULL,
    CONSTRAINT FK_GradeComponents_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses (Id) ON DELETE CASCADE
);
GO

-- ---------------------------------------------------------------- السكاشن
IF OBJECT_ID(N'dbo.Sections', N'U') IS NULL
CREATE TABLE dbo.Sections (
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sections PRIMARY KEY,
    CourseId  INT NOT NULL,
    DoctorId  INT NOT NULL,
    TaId      INT NOT NULL,
    Day       NVARCHAR(MAX) NOT NULL,
    StartTime NVARCHAR(MAX) NOT NULL,
    EndTime   NVARCHAR(MAX) NOT NULL,
    Room      NVARCHAR(MAX) NOT NULL,
    Capacity  INT NOT NULL,
    CONSTRAINT FK_Sections_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses (Id) ON DELETE CASCADE,
    CONSTRAINT FK_Sections_Doctor FOREIGN KEY (DoctorId) REFERENCES dbo.Users (Id),
    CONSTRAINT FK_Sections_Ta FOREIGN KEY (TaId) REFERENCES dbo.Users (Id)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sections_CourseId')
    CREATE INDEX IX_Sections_CourseId ON dbo.Sections (CourseId);
GO

-- ---------------------------------------------------------------- التسجيلات
IF OBJECT_ID(N'dbo.Enrollments', N'U') IS NULL
CREATE TABLE dbo.Enrollments (
    Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Enrollments PRIMARY KEY,
    StudentId INT NOT NULL,
    SectionId INT NOT NULL,
    CourseId  INT NOT NULL,
    Semester  NVARCHAR(MAX) NOT NULL,
    Status    NVARCHAR(20) NOT NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Enrollments_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Enrollments_Users FOREIGN KEY (StudentId) REFERENCES dbo.Users (Id) ON DELETE CASCADE,
    CONSTRAINT FK_Enrollments_Sections FOREIGN KEY (SectionId) REFERENCES dbo.Sections (Id),
    CONSTRAINT FK_Enrollments_Courses FOREIGN KEY (CourseId) REFERENCES dbo.Courses (Id),
    CONSTRAINT CK_Enrollments_Status CHECK (Status IN (N'Enrolled', N'Dropped', N'Completed'))
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Enrollments_StudentId_SectionId')
    CREATE UNIQUE INDEX IX_Enrollments_StudentId_SectionId ON dbo.Enrollments (StudentId, SectionId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Enrollments_SectionId')
    CREATE INDEX IX_Enrollments_SectionId ON dbo.Enrollments (SectionId);
GO

-- ---------------------------------------------------------------- الدرجات
IF OBJECT_ID(N'dbo.GradeEntries', N'U') IS NULL
CREATE TABLE dbo.GradeEntries (
    Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_GradeEntries PRIMARY KEY,
    EnrollmentId INT NOT NULL,
    ComponentId  INT NOT NULL,
    Score        DECIMAL(6,2) NULL,
    EnteredById  INT NULL,
    EnteredAt    DATETIME2 NULL,
    CONSTRAINT FK_GradeEntries_Enrollments FOREIGN KEY (EnrollmentId) REFERENCES dbo.Enrollments (Id) ON DELETE CASCADE,
    CONSTRAINT FK_GradeEntries_GradeComponents FOREIGN KEY (ComponentId) REFERENCES dbo.GradeComponents (Id)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_GradeEntries_EnrollmentId_ComponentId')
    CREATE UNIQUE INDEX IX_GradeEntries_EnrollmentId_ComponentId ON dbo.GradeEntries (EnrollmentId, ComponentId);
GO

-- ---------------------------------------------------------------- الشات
IF OBJECT_ID(N'dbo.ChatRooms', N'U') IS NULL
CREATE TABLE dbo.ChatRooms (
    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ChatRooms PRIMARY KEY,
    Name        NVARCHAR(MAX) NOT NULL,
    Type        NVARCHAR(20) NOT NULL,   -- Faculty / Level / General
    FacultyId   INT NULL,
    LevelId     INT NULL,
    Description NVARCHAR(MAX) NOT NULL,
    CONSTRAINT FK_ChatRooms_Faculties FOREIGN KEY (FacultyId) REFERENCES dbo.Faculties (Id) ON DELETE CASCADE,
    CONSTRAINT FK_ChatRooms_Levels FOREIGN KEY (LevelId) REFERENCES dbo.Levels (Id),
    CONSTRAINT CK_ChatRooms_Type CHECK (Type IN (N'Faculty', N'Level', N'General'))
);
GO

IF OBJECT_ID(N'dbo.ChatMessages', N'U') IS NULL
CREATE TABLE dbo.ChatMessages (
    Id       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ChatMessages PRIMARY KEY,
    RoomId   INT NOT NULL,
    SenderId INT NOT NULL,
    Body     NVARCHAR(MAX) NOT NULL,
    SentAt   DATETIME2 NOT NULL,
    CONSTRAINT FK_ChatMessages_ChatRooms FOREIGN KEY (RoomId) REFERENCES dbo.ChatRooms (Id) ON DELETE CASCADE,
    CONSTRAINT FK_ChatMessages_Users FOREIGN KEY (SenderId) REFERENCES dbo.Users (Id)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ChatMessages_RoomId')
    CREATE INDEX IX_ChatMessages_RoomId ON dbo.ChatMessages (RoomId);
GO

PRINT '01_schema.sql: done';
GO
