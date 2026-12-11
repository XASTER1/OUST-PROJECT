-- =====================================================================
-- 02_reference_seed.sql — بيانات التأسيس المرجعية (مولّدة آليًا)
-- المولّد: database/tools/generate_seed.py  |  المصدر: frontend/js/demo-data.js
-- شغّل 01_schema.sql الأول، وبعدها 02 ثم 03.
-- =====================================================================
SET NOCOUNT ON;
GO

-- الكليات
INSERT INTO Faculties (Code, NameAr, NameEn) VALUES (N'ENG', N'كلية الهندسة', N'Faculty of Engineering');
INSERT INTO Faculties (Code, NameAr, NameEn) VALUES (N'CS', N'كلية الحاسبات والمعلومات', N'Faculty of Computers & Information');
INSERT INTO Faculties (Code, NameAr, NameEn) VALUES (N'BUS', N'كلية الأعمال', N'Faculty of Business');
INSERT INTO Faculties (Code, NameAr, NameEn) VALUES (N'PHR', N'كلية الصيدلة', N'Faculty of Pharmacy');
GO

-- الفرق (4 لكل كلية)
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 1, N'الفرقة الأولى' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 2, N'الفرقة الثانية' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 3, N'الفرقة الثالثة' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 4, N'الفرقة الرابعة' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 1, N'الفرقة الأولى' FROM Faculties WHERE Code = N'CS';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 2, N'الفرقة الثانية' FROM Faculties WHERE Code = N'CS';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 3, N'الفرقة الثالثة' FROM Faculties WHERE Code = N'CS';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 4, N'الفرقة الرابعة' FROM Faculties WHERE Code = N'CS';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 1, N'الفرقة الأولى' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 2, N'الفرقة الثانية' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 3, N'الفرقة الثالثة' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 4, N'الفرقة الرابعة' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 1, N'الفرقة الأولى' FROM Faculties WHERE Code = N'PHR';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 2, N'الفرقة الثانية' FROM Faculties WHERE Code = N'PHR';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 3, N'الفرقة الثالثة' FROM Faculties WHERE Code = N'PHR';
INSERT INTO Levels (FacultyId, Number, NameAr) SELECT Id, 4, N'الفرقة الرابعة' FROM Faculties WHERE Code = N'PHR';
GO

-- المقررات
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MTH101', N'رياضيات ١', 3, Id, 1, N'يغطي المقرر: الجبر الأساسي، الدوال والمنحنيات، النهايات والاتصال، التفاضل.', N'الجبر الأساسي|الدوال والمنحنيات|النهايات والاتصال|التفاضل', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHY101', N'فيزياء عامة', 3, Id, 1, N'يغطي المقرر: القياس والوحدات، قوانين نيوتن، الشغل والطاقة، الكهرباء الساكنة.', N'القياس والوحدات|قوانين نيوتن|الشغل والطاقة|الكهرباء الساكنة', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CHE101', N'كيمياء عامة', 3, Id, 1, N'يغطي المقرر: التركيب الذري، الجدول الدوري، الروابط الكيميائية، الاتزان الكيميائي.', N'التركيب الذري|الجدول الدوري|الروابط الكيميائية|الاتزان الكيميائي', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG101', N'مقدمة في الهندسة', 2, Id, 1, N'يغطي المقرر: مهنة المهندس، أخلاقيات الهندسة، الرسم الهندسي، حل المشكلات الهندسية.', N'مهنة المهندس|أخلاقيات الهندسة|الرسم الهندسي|حل المشكلات الهندسية', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS101', N'مقدمة في الحاسبات', 2, Id, 1, N'يغطي المقرر: مكونات الحاسب، نظم التشغيل، الخوارزميات، البرمجة بلغة بايثون.', N'مكونات الحاسب|نظم التشغيل|الخوارزميات|البرمجة بلغة بايثون', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MTH201', N'رياضيات ٢', 3, Id, 2, N'يغطي المقرر: التكامل، المتتابعات والمتسلسلات، المعادلات التفاضلية البسيطة، الإحداثيات القطبية.', N'التكامل|المتتابعات والمتسلسلات|المعادلات التفاضلية البسيطة|الإحداثيات القطبية', N'MTH101' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG201', N'ميكانيكا هندسية', 3, Id, 2, N'يغطي المقرر: الاستاتيكا، العزوم، مراكز الثقل، الاحتكاك.', N'الاستاتيكا|العزوم|مراكز الثقل|الاحتكاك', N'PHY101' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ELE201', N'أساسيات الدوائر الكهربية', 3, Id, 2, N'يغطي المقرر: قانون أوم، دوائر التوالي والتوازي، المكثفات والملفات، التيار المتردد.', N'قانون أوم|دوائر التوالي والتوازي|المكثفات والملفات|التيار المتردد', N'PHY101' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG202', N'الرسم الهندسي', 2, Id, 2, N'يغطي المقرر: الإسقاط الهندسي، المساقط الثلاثة، الأبعاد والتسامحات، الرسم بالحاسب.', N'الإسقاط الهندسي|المساقط الثلاثة|الأبعاد والتسامحات|الرسم بالحاسب', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS201', N'البرمجة للمهندسين', 2, Id, 2, N'يغطي المقرر: المتغيرات، الجمل الشرطية، الحلقات، الدوال.', N'المتغيرات|الجمل الشرطية|الحلقات|الدوال', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG301', N'مقاومة المواد', 3, Id, 3, N'يغطي المقرر: الإجهاد والانفعال، عزم الانحناء، الالتواء، تصميم الكمرات.', N'الإجهاد والانفعال|عزم الانحناء|الالتواء|تصميم الكمرات', N'ENG201' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG302', N'ديناميكا حرارية', 3, Id, 3, N'يغطي المقرر: القانون الأول، القانون الثاني، الدورات الحرارية، الإنتروبيا.', N'القانون الأول|القانون الثاني|الدورات الحرارية|الإنتروبيا', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ELE301', N'إلكترونيات', 3, Id, 3, N'يغطي المقرر: الدايود، الترانزستور، المكبرات، الدوائر المتكاملة.', N'الدايود|الترانزستور|المكبرات|الدوائر المتكاملة', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG303', N'مساحة', 2, Id, 3, N'يغطي المقرر: قياس الزوايا، الميزان، الإحداثيات، الرفع المساحي.', N'قياس الزوايا|الميزان|الإحداثيات|الرفع المساحي', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MTH301', N'معادلات تفاضلية', 3, Id, 3, N'يغطي المقرر: معادلات الرتبة الأولى، المعادلات الخطية، تحويل لابلاس، التطبيقات الهندسية.', N'معادلات الرتبة الأولى|المعادلات الخطية|تحويل لابلاس|التطبيقات الهندسية', N'MTH201' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG401', N'تصميم هندسي', 3, Id, 4, N'يغطي المقرر: منهجية التصميم، اختيار المواد، النماذج الأولية، توثيق التصميم.', N'منهجية التصميم|اختيار المواد|النماذج الأولية|توثيق التصميم', N'ENG301' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG402', N'إدارة مشروعات', 2, Id, 4, N'يغطي المقرر: دورة حياة المشروع، التخطيط الزمني، الميزانية، إدارة المخاطر.', N'دورة حياة المشروع|التخطيط الزمني|الميزانية|إدارة المخاطر', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG403', N'تحكم آلي', 3, Id, 4, N'يغطي المقرر: أنظمة التحكم، دالة النقل، استجابة النظام، التحكم PID.', N'أنظمة التحكم|دالة النقل|استجابة النظام|التحكم PID', N'ELE301' FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG404', N'مشروع التخرج ١', 3, Id, 4, N'يغطي المقرر: اختيار الموضوع، مراجعة الأدبيات، خطة العمل، العرض التقديمي.', N'اختيار الموضوع|مراجعة الأدبيات|خطة العمل|العرض التقديمي', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ENG405', N'هندسة بيئية', 2, Id, 4, N'يغطي المقرر: تلوث المياه، معالجة المخلفات، تقييم الأثر البيئي، الاستدامة.', N'تلوث المياه|معالجة المخلفات|تقييم الأثر البيئي|الاستدامة', NULL FROM Faculties WHERE Code = N'ENG';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS111', N'مقدمة في البرمجة', 3, Id, 1, N'يغطي المقرر: المتغيرات وأنواع البيانات، الجمل الشرطية، الحلقات التكرارية، الدوال والمصفوفات.', N'المتغيرات وأنواع البيانات|الجمل الشرطية|الحلقات التكرارية|الدوال والمصفوفات', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS112', N'رياضيات متقطعة', 3, Id, 1, N'يغطي المقرر: المنطق الرياضي، المجموعات، العلاقات والدوال، نظرية الأعداد.', N'المنطق الرياضي|المجموعات|العلاقات والدوال|نظرية الأعداد', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS113', N'مقدمة في الحاسبات', 2, Id, 1, N'يغطي المقرر: بنية الحاسب، تمثيل البيانات، نظم التشغيل، الشبكات.', N'بنية الحاسب|تمثيل البيانات|نظم التشغيل|الشبكات', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MA111', N'جبر خطي', 3, Id, 1, N'يغطي المقرر: المصفوفات، المحددات، الفضاءات المتجهة، القيم الذاتية.', N'المصفوفات|المحددات|الفضاءات المتجهة|القيم الذاتية', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS114', N'مهارات حاسوب', 2, Id, 1, N'يغطي المقرر: معالجة النصوص، الجداول الإلكترونية، العروض التقديمية، البحث الأكاديمي.', N'معالجة النصوص|الجداول الإلكترونية|العروض التقديمية|البحث الأكاديمي', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS211', N'هياكل البيانات', 4, Id, 2, N'يغطي المقرر: المصفوفات والقوائم، المكدس والطابور، الأشجار، الرسوم البيانية، تعقيد الخوارزميات.', N'المصفوفات والقوائم|المكدس والطابور|الأشجار|الرسوم البيانية|تعقيد الخوارزميات', N'CS111' FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS212', N'البرمجة الشيئية', 3, Id, 2, N'يغطي المقرر: الأصناف والكائنات، الوراثة، تعدد الأشكال، التغليف والواجهات.', N'الأصناف والكائنات|الوراثة|تعدد الأشكال|التغليف والواجهات', N'CS111' FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS213', N'تنظيم الحاسبات', 3, Id, 2, N'يغطي المقرر: نظام الأعداد، المعالج، الذاكرة، لغة التجميع.', N'نظام الأعداد|المعالج|الذاكرة|لغة التجميع', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS214', N'قواعد البيانات', 3, Id, 2, N'يغطي المقرر: نماذج البيانات، التطبيع، SQL، المعاملات والفهارس.', N'نماذج البيانات|التطبيع|SQL|المعاملات والفهارس', N'CS114' FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS215', N'احتمالات وإحصاء', 3, Id, 2, N'يغطي المقرر: الاحتمال الشرطي، المتغيرات العشوائية، التوزيعات، الاختبارات الإحصائية.', N'الاحتمال الشرطي|المتغيرات العشوائية|التوزيعات|الاختبارات الإحصائية', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS311', N'تحليل وتصميم الخوارزميات', 3, Id, 3, N'يغطي المقرر: التعقيد الزمني، فرّق تسد، البرمجة الديناميكية، الخوارزميات الجشعة.', N'التعقيد الزمني|فرّق تسد|البرمجة الديناميكية|الخوارزميات الجشعة', N'CS211' FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS312', N'شبكات الحاسوب', 3, Id, 3, N'يغطي المقرر: نموذج OSI، TCP/IP، العنونة والتوجيه، أمن الشبكات.', N'نموذج OSI|TCP/IP|العنونة والتوجيه|أمن الشبكات', N'CS213' FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS313', N'نظم التشغيل', 3, Id, 3, N'يغطي المقرر: العمليات والخيوط، جدولة المعالج، إدارة الذاكرة، نظام الملفات.', N'العمليات والخيوط|جدولة المعالج|إدارة الذاكرة|نظام الملفات', N'CS213' FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS314', N'هندسة البرمجيات', 3, Id, 3, N'يغطي المقرر: دورة حياة البرمجيات، جمع المتطلبات، التصميم المعماري، الاختبارات.', N'دورة حياة البرمجيات|جمع المتطلبات|التصميم المعماري|الاختبارات', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS315', N'الذكاء الاصطناعي', 3, Id, 3, N'يغطي المقرر: البحث والعوامل، تمثيل المعرفة، التعلم الآلي، معالجة اللغة.', N'البحث والعوامل|تمثيل المعرفة|التعلم الآلي|معالجة اللغة', N'CS211' FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS411', N'تعلم الآلة', 3, Id, 4, N'يغطي المقرر: التعلم المراقب، الانحدار والتصنيف، الشبكات العصبية، تقييم النماذج.', N'التعلم المراقب|الانحدار والتصنيف|الشبكات العصبية|تقييم النماذج', N'CS215' FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS412', N'أمن المعلومات', 3, Id, 4, N'يغطي المقرر: التشفير، المصادقة، الثغرات الشائعة، أمن التطبيقات.', N'التشفير|المصادقة|الثغرات الشائعة|أمن التطبيقات', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS413', N'الحوسبة السحابية', 3, Id, 4, N'يغطي المقرر: نماذج الخدمة، المحاكاة الافتراضية، الحاويات، النشر والمراقبة.', N'نماذج الخدمة|المحاكاة الافتراضية|الحاويات|النشر والمراقبة', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS414', N'مشروع التخرج ١', 3, Id, 4, N'يغطي المقرر: اختيار الموضوع، مراجعة الأدبيات، خطة المشروع، التوثيق.', N'اختيار الموضوع|مراجعة الأدبيات|خطة المشروع|التوثيق', NULL FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CS415', N'تطوير تطبيقات الويب', 3, Id, 4, N'يغطي المقرر: HTML وCSS، JavaScript، واجهات REST، قواعد البيانات والنشر.', N'HTML وCSS|JavaScript|واجهات REST|قواعد البيانات والنشر', N'CS214' FROM Faculties WHERE Code = N'CS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'BUS101', N'مقدمة في إدارة الأعمال', 3, Id, 1, N'يغطي المقرر: أنواع المنظمات، وظائف الإدارة، بيئة الأعمال، المسؤولية الاجتماعية.', N'أنواع المنظمات|وظائف الإدارة|بيئة الأعمال|المسؤولية الاجتماعية', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ACC101', N'مبادئ المحاسبة', 3, Id, 1, N'يغطي المقرر: المعادلة المحاسبية، القيد المزدوج، الحسابات الختامية، القوائم المالية.', N'المعادلة المحاسبية|القيد المزدوج|الحسابات الختامية|القوائم المالية', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ECO101', N'مبادئ الاقتصاد', 3, Id, 1, N'يغطي المقرر: العرض والطلب، المرونة، التكاليف، الاقتصاد الكلي.', N'العرض والطلب|المرونة|التكاليف|الاقتصاد الكلي', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'BUS102', N'مهارات التواصل', 2, Id, 1, N'يغطي المقرر: التواصل اللفظي، الكتابة الإدارية، العروض، العمل الجماعي.', N'التواصل اللفظي|الكتابة الإدارية|العروض|العمل الجماعي', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MGT101', N'مبادئ الإدارة', 3, Id, 1, N'يغطي المقرر: التخطيط، التنظيم، القيادة، الرقابة.', N'التخطيط|التنظيم|القيادة|الرقابة', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ACC201', N'محاسبة مالية', 3, Id, 2, N'يغطي المقرر: الأصول الثابتة، المخزون، المخصصات، إعداد القوائم.', N'الأصول الثابتة|المخزون|المخصصات|إعداد القوائم', N'ACC101' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MKT201', N'مبادئ التسويق', 3, Id, 2, N'يغطي المقرر: المزيج التسويقي، تقسيم السوق، السلوك الشرائي، الترويج.', N'المزيج التسويقي|تقسيم السوق|السلوك الشرائي|الترويج', N'BUS101' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'FIN201', N'إدارة مالية', 3, Id, 2, N'يغطي المقرر: القيمة الزمنية للنقود، تحليل النسب، الموازنة الرأسمالية، رأس المال العامل.', N'القيمة الزمنية للنقود|تحليل النسب|الموازنة الرأسمالية|رأس المال العامل', N'ACC101' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'BUS202', N'إحصاء للأعمال', 3, Id, 2, N'يغطي المقرر: العينات، التوزيعات، الانحدار، الاختبارات.', N'العينات|التوزيعات|الانحدار|الاختبارات', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MGT201', N'سلوك تنظيمي', 3, Id, 2, N'يغطي المقرر: الدافعية، الجماعات، الاتصال، الثقافة التنظيمية.', N'الدافعية|الجماعات|الاتصال|الثقافة التنظيمية', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MKT301', N'إدارة التسويق', 3, Id, 3, N'يغطي المقرر: بحوث التسويق، العلامة التجارية، التسويق الرقمي، استراتيجيات المنتج.', N'بحوث التسويق|العلامة التجارية|التسويق الرقمي|استراتيجيات المنتج', N'MKT201' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'FIN301', N'تحليل استثمار', 3, Id, 3, N'يغطي المقرر: الأسواق المالية، المخاطر والعائد، تقييم الأسهم، المحافظ.', N'الأسواق المالية|المخاطر والعائد|تقييم الأسهم|المحافظ', N'FIN201' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MGT301', N'إدارة العمليات', 3, Id, 3, N'يغطي المقرر: تخطيط الإنتاج، إدارة الجودة، المخزون، سلسلة الإمداد.', N'تخطيط الإنتاج|إدارة الجودة|المخزون|سلسلة الإمداد', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'BUS301', N'نظم معلومات إدارية', 3, Id, 3, N'يغطي المقرر: قواعد البيانات، دعم القرار، التحول الرقمي، أمن المعلومات.', N'قواعد البيانات|دعم القرار|التحول الرقمي|أمن المعلومات', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'ACC301', N'محاسبة تكاليف', 3, Id, 3, N'يغطي المقرر: تكلفة المنتج، التكاليف المعيارية، الموازنات، قرارات التسعير.', N'تكلفة المنتج|التكاليف المعيارية|الموازنات|قرارات التسعير', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'BUS401', N'إدارة استراتيجية', 3, Id, 4, N'يغطي المقرر: تحليل SWOT، الميزة التنافسية، الاستراتيجيات العامة، التنفيذ.', N'تحليل SWOT|الميزة التنافسية|الاستراتيجيات العامة|التنفيذ', N'MGT101' FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'BUS402', N'ريادة أعمال', 3, Id, 4, N'يغطي المقرر: فكرة المشروع، نموذج العمل، دراسة الجدوى، التمويل.', N'فكرة المشروع|نموذج العمل|دراسة الجدوى|التمويل', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'FIN401', N'أسواق مالية', 3, Id, 4, N'يغطي المقرر: الأوراق المالية، المشتقات، كفاءة السوق، إدارة المخاطر.', N'الأوراق المالية|المشتقات|كفاءة السوق|إدارة المخاطر', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'BUS403', N'مشروع التخرج', 3, Id, 4, N'يغطي المقرر: اختيار الموضوع، الدراسة الميدانية، التحليل، العرض.', N'اختيار الموضوع|الدراسة الميدانية|التحليل|العرض', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'MGT401', N'إدارة الموارد البشرية', 3, Id, 4, N'يغطي المقرر: التوظيف، التدريب، تقييم الأداء، التعويضات.', N'التوظيف|التدريب|تقييم الأداء|التعويضات', NULL FROM Faculties WHERE Code = N'BUS';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR101', N'مقدمة في الصيدلة', 2, Id, 1, N'يغطي المقرر: مهنة الصيدلة، المصطلحات الصيدلية، أشكال الجرعات، أخلاقيات المهنة.', N'مهنة الصيدلة|المصطلحات الصيدلية|أشكال الجرعات|أخلاقيات المهنة', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CHM101', N'كيمياء عامة', 3, Id, 1, N'يغطي المقرر: التركيب الذري، الروابط، الاتزان، الحموض والقواعد.', N'التركيب الذري|الروابط|الاتزان|الحموض والقواعد', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'BIO101', N'أحياء عامة', 3, Id, 1, N'يغطي المقرر: الخلية، الوراثة، الأيض، الأنسجة.', N'الخلية|الوراثة|الأيض|الأنسجة', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHY110', N'فيزياء صيدلية', 3, Id, 1, N'يغطي المقرر: اللزوجة، الضغط الأسموزي، الضوء والمادة، القياسات.', N'اللزوجة|الضغط الأسموزي|الضوء والمادة|القياسات', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR102', N'مصطلحات طبية وصيدلية', 2, Id, 1, N'يغطي المقرر: جذور الكلمات، المصطلحات التشريحية، الوصفات، الاختصارات.', N'جذور الكلمات|المصطلحات التشريحية|الوصفات|الاختصارات', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CHM201', N'كيمياء عضوية', 3, Id, 2, N'يغطي المقرر: الهيدروكربونات، المجموعات الوظيفية، التفاعلات، الأيزومرات.', N'الهيدروكربونات|المجموعات الوظيفية|التفاعلات|الأيزومرات', N'CHM101' FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR201', N'علم الأدوية ١', 3, Id, 2, N'يغطي المقرر: حركية الدواء، المستقبلات، أدوية القلب، التفاعلات الدوائية.', N'حركية الدواء|المستقبلات|أدوية القلب|التفاعلات الدوائية', N'BIO101' FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR202', N'صيدلانيات ١', 3, Id, 2, N'يغطي المقرر: المحاليل، المعلقات، المراهم، التعبئة والتغليف.', N'المحاليل|المعلقات|المراهم|التعبئة والتغليف', N'PHR101' FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'BIO201', N'تشريح وفسيولوجيا', 3, Id, 2, N'يغطي المقرر: الجهاز الهضمي، الجهاز الدوري، الجهاز العصبي، الغدد.', N'الجهاز الهضمي|الجهاز الدوري|الجهاز العصبي|الغدد', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'CHM202', N'كيمياء تحليلية', 3, Id, 2, N'يغطي المقرر: المعايرة، التحليل الطيفي، الكروماتوغرافيا، دقة القياس.', N'المعايرة|التحليل الطيفي|الكروماتوغرافيا|دقة القياس', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR301', N'صيدلانيات ٢', 3, Id, 3, N'يغطي المقرر: الأقراص، الكبسولات، التحكم في الإطلاق، مراقبة الجودة.', N'الأقراص|الكبسولات|التحكم في الإطلاق|مراقبة الجودة', N'PHR202' FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR302', N'علم الأدوية ٢', 3, Id, 3, N'يغطي المقرر: أدوية الجهاز العصبي، المضادات الحيوية، أدوية الأورام، السموم.', N'أدوية الجهاز العصبي|المضادات الحيوية|أدوية الأورام|السموم', N'PHR201' FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR303', N'كيمياء دوائية', 3, Id, 3, N'يغطي المقرر: العلاقة بين البناء والفعل، تصميم الدواء، الأدوية المستهدفة، الاستقرار.', N'العلاقة بين البناء والفعل|تصميم الدواء|الأدوية المستهدفة|الاستقرار', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR304', N'ميكروبيولوجي', 3, Id, 3, N'يغطي المقرر: البكتيريا، الفيروسات، الفطريات، التعقيم.', N'البكتيريا|الفيروسات|الفطريات|التعقيم', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR305', N'علم السموم', 2, Id, 3, N'يغطي المقرر: الجرعات السامة، الترياق، السموم البيئية، التقييم المخبري.', N'الجرعات السامة|الترياق|السموم البيئية|التقييم المخبري', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR401', N'صيدلة إكلينيكية', 3, Id, 4, N'يغطي المقرر: الرعاية الصيدلية، مراجعة الأدوية، الأمراض المزمنة، التثقيف الصحي.', N'الرعاية الصيدلية|مراجعة الأدوية|الأمراض المزمنة|التثقيف الصحي', N'PHR302' FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR402', N'تشريعات صيدلية', 2, Id, 4, N'يغطي المقرر: قانون الصيدلة، تسجيل الأدوية، الوصفات المحظورة، المسؤولية المهنية.', N'قانون الصيدلة|تسجيل الأدوية|الوصفات المحظورة|المسؤولية المهنية', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR403', N'إدارة صيدليات', 3, Id, 4, N'يغطي المقرر: شراء المخزون، التسعير، إدارة الفريق، الموقع والتجهيز.', N'شراء المخزون|التسعير|إدارة الفريق|الموقع والتجهيز', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR404', N'مشروع التخرج', 3, Id, 4, N'يغطي المقرر: اختيار الموضوع، البحث، التحليل، العرض.', N'اختيار الموضوع|البحث|التحليل|العرض', NULL FROM Faculties WHERE Code = N'PHR';
INSERT INTO Courses (Code, NameAr, CreditHours, FacultyId, LevelNumber, Description, Topics, PrerequisiteCode)
SELECT N'PHR405', N'صيدلة صناعية', 3, Id, 4, N'يغطي المقرر: التصنيع، GMP، التعبئة، الرقابة النوعية.', N'التصنيع|GMP|التعبئة|الرقابة النوعية', NULL FROM Faculties WHERE Code = N'PHR';
GO

-- مكوّنات الدرجات (نفس التوزيع لكل مقرر: 10 + 10 + 20 + 60 = 100)
INSERT INTO GradeComponents (CourseId, Name, Weight, MaxScore) SELECT Id, N'الكويزات وأعمال السنة', 10, 10 FROM Courses;
INSERT INTO GradeComponents (CourseId, Name, Weight, MaxScore) SELECT Id, N'العملي / المشروع', 10, 10 FROM Courses;
INSERT INTO GradeComponents (CourseId, Name, Weight, MaxScore) SELECT Id, N'الميدتيرم', 20, 20 FROM Courses;
INSERT INTO GradeComponents (CourseId, Name, Weight, MaxScore) SELECT Id, N'الامتحان النهائي', 60, 60 FROM Courses;
GO

-- الهيئة المعاونة (دكاترة ومعيدين) — كلمات المرور مخزّنة كـPBKDF2-SHA256
-- كل صف: كود، اسم، كلية، دور، هاش
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'DR-ENG-01', N'د. هالة الشاذلي', N'dr.eng1@oust.edu.eg', N'PBKDF2$100000$JW3AdeJdsBrjMg3WNCF2ng==$DyBcaGFWUBeIDezQZ2EQcGTO7gyjiYR1Gev/JoCTkAU=', 'Doctor', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'ENG';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'DR-ENG-02', N'د. عمرو الحلواني', N'dr.eng2@oust.edu.eg', N'PBKDF2$100000$UipFLk7mashRzLCunJM1Wg==$xFjL5Rxq620f8EJ5HsnBWUWay+W+ugtMN/KsIY9Qpts=', 'Doctor', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'ENG';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'TA-ENG-01', N'م. طارق منصور', N'ta.eng1@oust.edu.eg', N'PBKDF2$100000$BQdz9O2gYErIC1hflTCuLQ==$ZX0a6hn+wiNIkuQl5kwCOira0y02+1PWktLXX1BRzuA=', 'Ta', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'ENG';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'TA-ENG-02', N'م. نهى صقر', N'ta.eng2@oust.edu.eg', N'PBKDF2$100000$KqhZRfsczSzZX3lXuFgxCQ==$W3Eh15AGZfVPB2whjTDAZoxAeJNsSV0XeZ2fuNdhuj8=', 'Ta', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'ENG';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'DR-CS-01', N'د. محمد الشناوي', N'dr.cs1@oust.edu.eg', N'PBKDF2$100000$2+XYpbS+vG48QMC/DxnxbA==$kvrZa5uY46A+m9pYddDhxuyWYqxzy322g3bEJ6PCv/c=', 'Doctor', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'CS';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'DR-CS-02', N'د. رانيا عبد الحميد', N'dr.cs2@oust.edu.eg', N'PBKDF2$100000$lK8QB2ydXrqDyiv3oe/iQw==$dl3TJ4OLHIBrCp73Ik31hQ2OTWEPEs3j9e+Mr/oo05E=', 'Doctor', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'CS';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'TA-CS-01', N'م. كريم الفقي', N'ta.cs1@oust.edu.eg', N'PBKDF2$100000$m9ufeUDRBFcSkzuRGwqU7w==$OKtV01ZTvsEUXbDWuO5rUFzjgVkLs2506IyANRIG2Tw=', 'Ta', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'CS';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'TA-CS-02', N'م. مريم السقا', N'ta.cs2@oust.edu.eg', N'PBKDF2$100000$NyKrUQ+bcWrCOb5MWdxbWA==$UNmuBnh7kauT7O/6udECUvxyGgesFoH2twnUAviAT7o=', 'Ta', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'CS';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'DR-BUS-01', N'د. سامي بركات', N'dr.bus1@oust.edu.eg', N'PBKDF2$100000$gN+u3jsaEelQbEEiIuGnWQ==$itKtcVv5ac/3kV1TkC27qj1b8ioqchIJvMk4JEA4sJ8=', 'Doctor', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'BUS';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'DR-BUS-02', N'د. منى الجندي', N'dr.bus2@oust.edu.eg', N'PBKDF2$100000$LKvzkuLATYtqJjykk4dWuQ==$11fhtk3qtMIyFlTJARy5wtFDDsBiyPyh/eILCRyczuc=', 'Doctor', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'BUS';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'TA-BUS-01', N'م. يوسف عرفة', N'ta.bus1@oust.edu.eg', N'PBKDF2$100000$5HXIKzlbE2JXkKk1+P/vSA==$1JHf7Wtn7vHUt5zP0+TB9ol9ELE5sqts4Ekbb1CeaHY=', 'Ta', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'BUS';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'TA-BUS-02', N'م. دينا الليثي', N'ta.bus2@oust.edu.eg', N'PBKDF2$100000$eTmw82/5YoBH6XV9pLjDBg==$ByaE3/eHgdWYF1TTth/2BAJuDywAGPuE69fWY0PAzLg=', 'Ta', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'BUS';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'DR-PHR-01', N'د. إيمان الغزالي', N'dr.phr1@oust.edu.eg', N'PBKDF2$100000$y/93t4yLk7OxpTh4oymkcw==$Wox4JTcdlzu0GJ43K7FiE0Ym03GxwkcmNFgt/YMlP7k=', 'Doctor', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'PHR';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'DR-PHR-02', N'د. شريف نصار', N'dr.phr2@oust.edu.eg', N'PBKDF2$100000$ngyC+YP6rvjXLDuzg0aTyQ==$G9H4DjAz94rygqwaL1mO9jq8G26bSU1/ovAlnBt92E0=', 'Doctor', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'PHR';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'TA-PHR-01', N'م. حسن الديب', N'ta.phr1@oust.edu.eg', N'PBKDF2$100000$WZwF/+rNToQ6MWvCcCiqag==$OYewWIxMhOUKGG/M6fSmFgAObRztW4APIPJFWxpb6Zo=', 'Ta', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'PHR';
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
SELECT N'TA-PHR-02', N'م. رنا حجازي', N'ta.phr2@oust.edu.eg', N'PBKDF2$100000$9pdbWoLjF6xnqax2F0uztA==$Nmt3wMFm/yNghjkO0TaqSQcHnSkLtNyca/BRrs6IkW0=', 'Ta', f.Id, NULL, 0, 1, SYSUTCDATETIME(), 0 FROM Faculties f WHERE f.Code = N'PHR';
GO

-- حساب الإدارة
INSERT INTO Users (Username, FullName, Email, PasswordHash, Role, FacultyId, LevelId, MustChangePassword, IsActive, CreatedAt, Gpa)
VALUES (N'admin', N'إدارة النظام', N'admin@oust.edu.eg', N'PBKDF2$100000$jGl25bVBBBW96Qi9Te4V3w==$+IQBbadpEXWFFKoYFpVED3P2KDrj8Qu82iFI/a7ssWU=', 'Admin', NULL, NULL, 0, 1, SYSUTCDATETIME(), 0);
GO

-- السكاشن (سكشنان لكل مقرر، بأوقات وقاعات ثابتة قابلة للتكرار)
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة ENG-100', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'MTH101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة ENG-101', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'MTH101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة ENG-110', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'PHY101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة ENG-111', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'PHY101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة ENG-120', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'CHE101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة ENG-121', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'CHE101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة ENG-130', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة ENG-131', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة ENG-140', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'CS101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة ENG-141', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'CS101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة ENG-150', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'MTH201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة ENG-151', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'MTH201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة ENG-160', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة ENG-161', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة ENG-170', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ELE201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة ENG-171', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ELE201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة ENG-180', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG202';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة ENG-181', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG202';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة ENG-190', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'CS201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة ENG-191', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'CS201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة ENG-200', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة ENG-201', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة ENG-210', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG302';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة ENG-211', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG302';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة ENG-220', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ELE301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة ENG-221', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ELE301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة ENG-230', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG303';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة ENG-231', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG303';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة ENG-240', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'MTH301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة ENG-241', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'MTH301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة ENG-250', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة ENG-251', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة ENG-260', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG402';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة ENG-261', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG402';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة ENG-270', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG403';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة ENG-271', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG403';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة ENG-280', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG404';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة ENG-281', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG404';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة ENG-290', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-01' JOIN Users t ON t.Username = N'TA-ENG-01' WHERE c.Code = N'ENG405';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة ENG-291', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-ENG-02' JOIN Users t ON t.Username = N'TA-ENG-02' WHERE c.Code = N'ENG405';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة CS-100', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS111';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة CS-101', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS111';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة CS-110', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS112';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة CS-111', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS112';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة CS-120', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS113';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة CS-121', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS113';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة CS-130', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'MA111';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة CS-131', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'MA111';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة CS-140', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS114';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة CS-141', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS114';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة CS-150', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS211';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة CS-151', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS211';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة CS-160', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS212';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة CS-161', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS212';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة CS-170', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS213';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة CS-171', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS213';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة CS-180', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS214';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة CS-181', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS214';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة CS-190', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS215';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة CS-191', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS215';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة CS-200', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS311';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة CS-201', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS311';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة CS-210', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS312';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة CS-211', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS312';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة CS-220', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS313';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة CS-221', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS313';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة CS-230', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS314';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة CS-231', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS314';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة CS-240', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS315';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة CS-241', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS315';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة CS-250', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS411';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة CS-251', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS411';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة CS-260', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS412';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة CS-261', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS412';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة CS-270', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS413';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة CS-271', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS413';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة CS-280', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS414';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة CS-281', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS414';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة CS-290', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-01' JOIN Users t ON t.Username = N'TA-CS-01' WHERE c.Code = N'CS415';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة CS-291', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-CS-02' JOIN Users t ON t.Username = N'TA-CS-02' WHERE c.Code = N'CS415';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة BUS-100', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'BUS101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة BUS-101', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'BUS101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة BUS-110', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'ACC101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة BUS-111', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'ACC101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة BUS-120', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'ECO101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة BUS-121', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'ECO101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة BUS-130', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'BUS102';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة BUS-131', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'BUS102';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة BUS-140', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'MGT101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة BUS-141', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'MGT101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة BUS-150', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'ACC201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة BUS-151', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'ACC201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة BUS-160', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'MKT201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة BUS-161', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'MKT201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة BUS-170', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'FIN201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة BUS-171', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'FIN201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة BUS-180', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'BUS202';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة BUS-181', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'BUS202';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة BUS-190', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'MGT201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة BUS-191', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'MGT201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة BUS-200', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'MKT301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة BUS-201', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'MKT301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة BUS-210', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'FIN301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة BUS-211', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'FIN301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة BUS-220', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'MGT301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة BUS-221', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'MGT301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة BUS-230', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'BUS301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة BUS-231', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'BUS301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة BUS-240', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'ACC301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة BUS-241', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'ACC301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة BUS-250', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'BUS401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة BUS-251', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'BUS401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة BUS-260', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'BUS402';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة BUS-261', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'BUS402';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة BUS-270', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'FIN401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة BUS-271', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'FIN401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة BUS-280', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'BUS403';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة BUS-281', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'BUS403';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة BUS-290', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-01' JOIN Users t ON t.Username = N'TA-BUS-01' WHERE c.Code = N'MGT401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة BUS-291', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-BUS-02' JOIN Users t ON t.Username = N'TA-BUS-02' WHERE c.Code = N'MGT401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة PHR-100', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة PHR-101', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة PHR-110', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'CHM101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة PHR-111', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'CHM101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة PHR-120', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'BIO101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة PHR-121', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'BIO101';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة PHR-130', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHY110';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة PHR-131', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHY110';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة PHR-140', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR102';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة PHR-141', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR102';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة PHR-150', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'CHM201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة PHR-151', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'CHM201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة PHR-160', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة PHR-161', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة PHR-170', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR202';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة PHR-171', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR202';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة PHR-180', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'BIO201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة PHR-181', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'BIO201';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة PHR-190', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'CHM202';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة PHR-191', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'CHM202';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة PHR-200', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة PHR-201', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR301';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة PHR-210', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR302';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة PHR-211', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR302';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة PHR-220', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR303';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة PHR-221', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR303';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة PHR-230', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR304';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة PHR-231', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR304';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة PHR-240', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR305';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة PHR-241', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR305';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'08:00', N'09:30', N'قاعة PHR-250', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'09:30', N'11:00', N'قاعة PHR-251', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR401';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'09:30', N'11:00', N'قاعة PHR-260', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR402';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'11:00', N'12:30', N'قاعة PHR-261', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR402';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'11:00', N'12:30', N'قاعة PHR-270', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR403';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأحد', N'12:30', N'14:00', N'قاعة PHR-271', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR403';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الاثنين', N'12:30', N'14:00', N'قاعة PHR-280', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR404';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الثلاثاء', N'14:00', N'15:30', N'قاعة PHR-281', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR404';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الأربعاء', N'14:00', N'15:30', N'قاعة PHR-290', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-01' JOIN Users t ON t.Username = N'TA-PHR-01' WHERE c.Code = N'PHR405';
INSERT INTO Sections (CourseId, DoctorId, TaId, Day, StartTime, EndTime, Room, Capacity)
SELECT c.Id, d.Id, t.Id, N'الخميس', N'08:00', N'09:30', N'قاعة PHR-291', 60 FROM Courses c JOIN Users d ON d.Username = N'DR-PHR-02' JOIN Users t ON t.Username = N'TA-PHR-02' WHERE c.Code = N'PHR405';
GO

-- رومات الشات: روم لكل كلية + روم لكل فرقة
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'كلية الهندسة — روم الكلية', 'Faculty', f.Id, NULL, N'روم عام لكل طلاب وهيئة تدريس كلية الهندسة' FROM Faculties f WHERE f.Code = N'ENG';
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الأولى — كلية الهندسة', 'Level', f.Id, l.Id, N'روم الفرقة الأولى — كلية الهندسة' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'ENG' AND l.Number = 1;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الثانية — كلية الهندسة', 'Level', f.Id, l.Id, N'روم الفرقة الثانية — كلية الهندسة' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'ENG' AND l.Number = 2;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الثالثة — كلية الهندسة', 'Level', f.Id, l.Id, N'روم الفرقة الثالثة — كلية الهندسة' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'ENG' AND l.Number = 3;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الرابعة — كلية الهندسة', 'Level', f.Id, l.Id, N'روم الفرقة الرابعة — كلية الهندسة' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'ENG' AND l.Number = 4;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'كلية الحاسبات والمعلومات — روم الكلية', 'Faculty', f.Id, NULL, N'روم عام لكل طلاب وهيئة تدريس كلية الحاسبات والمعلومات' FROM Faculties f WHERE f.Code = N'CS';
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الأولى — كلية الحاسبات والمعلومات', 'Level', f.Id, l.Id, N'روم الفرقة الأولى — كلية الحاسبات والمعلومات' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'CS' AND l.Number = 1;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الثانية — كلية الحاسبات والمعلومات', 'Level', f.Id, l.Id, N'روم الفرقة الثانية — كلية الحاسبات والمعلومات' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'CS' AND l.Number = 2;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الثالثة — كلية الحاسبات والمعلومات', 'Level', f.Id, l.Id, N'روم الفرقة الثالثة — كلية الحاسبات والمعلومات' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'CS' AND l.Number = 3;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الرابعة — كلية الحاسبات والمعلومات', 'Level', f.Id, l.Id, N'روم الفرقة الرابعة — كلية الحاسبات والمعلومات' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'CS' AND l.Number = 4;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'كلية الأعمال — روم الكلية', 'Faculty', f.Id, NULL, N'روم عام لكل طلاب وهيئة تدريس كلية الأعمال' FROM Faculties f WHERE f.Code = N'BUS';
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الأولى — كلية الأعمال', 'Level', f.Id, l.Id, N'روم الفرقة الأولى — كلية الأعمال' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'BUS' AND l.Number = 1;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الثانية — كلية الأعمال', 'Level', f.Id, l.Id, N'روم الفرقة الثانية — كلية الأعمال' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'BUS' AND l.Number = 2;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الثالثة — كلية الأعمال', 'Level', f.Id, l.Id, N'روم الفرقة الثالثة — كلية الأعمال' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'BUS' AND l.Number = 3;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الرابعة — كلية الأعمال', 'Level', f.Id, l.Id, N'روم الفرقة الرابعة — كلية الأعمال' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'BUS' AND l.Number = 4;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'كلية الصيدلة — روم الكلية', 'Faculty', f.Id, NULL, N'روم عام لكل طلاب وهيئة تدريس كلية الصيدلة' FROM Faculties f WHERE f.Code = N'PHR';
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الأولى — كلية الصيدلة', 'Level', f.Id, l.Id, N'روم الفرقة الأولى — كلية الصيدلة' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'PHR' AND l.Number = 1;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الثانية — كلية الصيدلة', 'Level', f.Id, l.Id, N'روم الفرقة الثانية — كلية الصيدلة' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'PHR' AND l.Number = 2;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الثالثة — كلية الصيدلة', 'Level', f.Id, l.Id, N'روم الفرقة الثالثة — كلية الصيدلة' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'PHR' AND l.Number = 3;
INSERT INTO ChatRooms (Name, Type, FacultyId, LevelId, Description)
SELECT N'الفرقة الرابعة — كلية الصيدلة', 'Level', f.Id, l.Id, N'روم الفرقة الرابعة — كلية الصيدلة' FROM Faculties f JOIN Levels l ON l.FacultyId = f.Id WHERE f.Code = N'PHR' AND l.Number = 4;
GO

PRINT '02_reference_seed.sql: done';
