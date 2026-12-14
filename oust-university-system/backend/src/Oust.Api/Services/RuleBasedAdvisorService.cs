using System.Text;
using System.Text.RegularExpressions;
using Oust.Api.Dtos;

namespace Oust.Api.Services;

/// <summary>
/// المستشار المحلي (rule-based). شغال من غير أي API key، وبيعتمد على بيانات الطالب
/// الحقيقية: مقررات فرقته ومحاورها، درجاته، وجدوله. نفس المنطق موجود في
/// frontend/js/advisor.js عشان وضع العرض بدون خادم يدي نفس النتائج.
/// </summary>
public class RuleBasedAdvisorService : IAiAdvisorService
{
    public string Name => "rule-based";

    private sealed record Concept(string[] Keys, string Title, string Simple, string Example, string Tip);

    private static readonly Concept[] Glossary =
    {
        new(new[] { "مكدس", "stack" }, "Stack",
            "بنية LIFO — آخر حاجة دخلت أول حاجة تطلع، زي رصة أطباق.",
            "زرار الـUndo، وترتيب استدعاء الدوال (call stack)، وتحويل التعبيرات الرياضية.",
            "العمليات push/pop من طرف واحد في O(1)، فلو المسألة فيها رجوع لآخر خطوة فالإجابة غالبًا Stack."),
        new(new[] { "طابور", "queue" }, "Queue",
            "بنية FIFO — أول واحد دخل أول واحد يخرج.",
            "طابور الطباعة، ومعالجة الطلبات على السيرفر، وخوارزمية BFS.",
            "لو المسألة فيها \"بالترتيب اللي وصلوا بيه\" فده Queue، ولو \"الأقرب أولاً\" يبقى Priority Queue."),
        new(new[] { "مصفوفة", "array" }, "Array",
            "مكان واحد في الذاكرة فيه عناصر من نفس النوع مرتّبة جنب بعض، وكل عنصر ليه index يبدأ من صفر.",
            "درجات 5 طلاب [80, 65, 90, 72, 88]: الدرجة التالتة في marks[2] في زمن ثابت O(1).",
            "الوصول بالمكان سريع، لكن الإضافة أو الحذف في النص بتكلّف O(n)."),
        new(new[] { "قائمة مترابطة", "linked list" }, "Linked List",
            "كل عنصر node فيه القيمة ومؤشر للعنصر اللي بعده، فمش لازم يكونوا جنب بعض في الذاكرة.",
            "الإضافة في أول القائمة O(1) لأنك بتغيّر مؤشر واحد، لكن الوصول للعنصر 100 محتاج تمشي عليهم.",
            "قارنها بArray: لو الإدخال والحذف كتير من الأول، الـlinked list أنسب."),
        new(new[] { "شجرة", "tree" }, "Tree",
            "عُقد متصلة بفروع من غير أي دورة، وفيها جذر واحد. Binary Tree كل عقدة فيها طفلين على الأكثر.",
            "Binary Search Tree (BST) بتخلي البحث O(log n) لو Tree متوازنة.",
            "اتأكد من ترتيب المشي: In-order في BST بيطلع القيم مرتّبة تصاعديًا."),
        new(new[] { "رسم بياني", "graph" }, "Graph",
            "عُقد (vertices) وخطوط بينها (edges)، ممكن موجّهة أو غير موجّهة وموزونة أو لأ.",
            "خرايط الطرق، وشبكات التواصل، والـdependencies بين الملفات.",
            "BFS بيطلع أقصر مسار بعدد الخطوات، وDijkstra لو فيه أوزان."),
        new(new[] { "عودية", "recursion" }, "Recursion",
            "دالة بتنادي نفسها على نسخة أصغر من المسألة لحد ما توصل للحالة الأساسية (base case).",
            "fact(n) = n * fact(n-1) وحالة التوقف fact(1) = 1.",
            "أي حل عودي لازم فيه حالة توقف واضحة وخطوة بتقرّب منها، وإلا يحصل Stack Overflow."),
        new(new[] { "تعقيد", "complexity", "big o" }, "Big-O",
            "مقياس لسرعة نمو زمن التنفيذ مع حجم البيانات n، مش للثواني.",
            "O(1) ثابت، O(log n) زي البحث الثنائي، O(n) مرور واحد، O(n log n) الترتيب الفعّال، O(n²) حلقتين متداخلتين.",
            "عدّ الحلقات المتداخلة واضربها في حجم البيانات؛ الحلقة اللي بتقسّم n على 2 كل مرة = log n."),
        new(new[] { "تطبيع", "normalization" }, "Normalization",
            "خطوات لتقليل التكرار وتناقض البيانات بتقسيم الجداول على أساس التبعيات الوظيفية.",
            "1NF قيم ذرية، 2NF مفيش تبعية جزئية، 3NF مفيش تبعية متعدية.",
            "لو بتصمم ERD اسأل: هل كل حقل بيعتمد على المفتاح الأساسي بالكامل؟ لو لأ افصل الجدول."),
        new(new[] { "join", "sql", "ربط الجداول" }, "ربط الجداول (JOIN)",
            "JOIN بيجمع صفوف من جدولين على أساس عمود مشترك. INNER بيرجّع المطابق بس، وLEFT بيرجّع كل صفوف الشمال.",
            "SELECT s.FullName, g.Total FROM Users s JOIN Grades g ON g.StudentId = s.Id;",
            "استخدم aliases لو الأعمدة متشابهة، ومتنساش WHERE قبل GROUP BY."),
        new(new[] { "فهرس", "index" }, "Indexes",
            "هيكل مساعد بيسرّع البحث في عمود معيّن، لكنه بيكلّف وقت ومساحة عند الإضافة والتعديل.",
            "CREATE INDEX IX_Users_Username ON Users(Username) بيخلي البحث بالكود فوري.",
            "افهرس أعمدة WHERE وJOIN، ومتفهرسش كل حاجة."),
        new(new[] { "كائن", "oop", "class" }, "OOP",
            "بتنظّم الكود على شكل كائنات فيها بيانات (خصائص) وسلوك (دوال).",
            "class Student { Name; Gpa; Enroll(course) } — الكائن طالب واحد بعينه.",
            "الأربعة الكبار: Encapsulation، Inheritance، Polymorphism، وAbstraction."),
        new(new[] { "وراثة", "inheritance" }, "Inheritance",
            "صنف بيورث خصائص ودوال صنف تاني فتعيد استخدام الكود من غير تكرار.",
            "class Doctor : User — الدكتور واخد كل خصائص المستخدم وزوّد عليها.",
            "متستخدمهاش لمجرد إعادة الاستخدام؛ لو العلاقة has-a يبقى composition أنسب."),
        new(new[] { "Polymorphism", "polymorphism" }, "Polymorphism",
            "نفس اسم الدالة وسلوك مختلف حسب الكائن اللي بينفّذها.",
            "CalculateGrade() بتتنفّذ بشكل مختلف في مقرر عملي ومقرر نظري.",
            "override = إعادة تعريف في الصنف الابن، overload = نفس الاسم بمعاملات مختلفة."),
        new(new[] { "تشفير", "encryption", "jwt", "أمان" }, "Encryption & Authentication",
            "Encryption بيخلي البيانات غير مفهومة لغير صاحب المفتاح. كلمات المرور بتتخزن كـhash مش مشفّرة.",
            "PBKDF2/BCrypt لكلمات المرور، وJWT للجلسات: توكن موقّع فيه الدور والصلاحيات.",
            "عمري متخزّن باسورد كنص صريح، واستخدم salt لكل مستخدم."),
        new(new[] { "rest", "api", "endpoint" }, "REST API",
            "اتفاق لتبادل البيانات عبر HTTP: GET قراءة، POST إضافة، PUT تعديل، DELETE حذف.",
            "GET /api/courses/12 بيرجّع بيانات المقرر بصيغة JSON.",
            "الـstatus code جزء من العقد: 200 نجاح، 401 مش مسجّل، 403 ممنوع، 404 مش موجود."),
        new(new[] { "تفاضل", "derivative" }, "Derivatives",
            "Derivatives معدّل التغير اللحظي = ميل المماس للمنحنى.",
            "ميل y = x² عند x = 3 هو 6 لأن المشتقة 2x.",
            "اتدرّب على قواعد القوة والضرب والقسمة وسلسلة الدوال المركبة."),
        new(new[] { "تكامل", "integral" }, "Integration",
            "Integration بيجمع تأثير متغير مستمر — المساحة تحت المنحنى.",
            "المسافة = تكامل السرعة بالنسبة للزمن.",
            "Integration والتقاضل عمليتين عكسيتين؛ لو مش لاقي الحل جرّب التعويض أو Hashing."),
        new(new[] { "احتمال", "probability" }, "Probability & Distributions",
            "Probability قياس لإمكانية الحدث بين 0 و1، والتوزيع بيوصف احتمالات كل القيم الممكنة.",
            "احتمال ظهور صورة مرتين في رميتين = 0.25.",
            "افرق بين المستقل والمشروط: P(A|B) = P(A∩B)/P(B)."),
        new(new[] { "عرض وطلب", "supply", "demand" }, "Supply & Demand",
            "الطلب كمية يريدها المشتري بسعر معيّن، والعرض كمية يقدّمها البائع، والتقاطع هو سعر التوازن.",
            "لو الجامعة رفعت سعر الخدمة، الطلب غالبًا يقل حسب المرونة.",
            "المرونة = نسبة تغير الكمية ÷ نسبة تغير السعر."),
        new(new[] { "محاسبة", "accounting", "قيد مزدوج" }, "Accounting Equation",
            "الأصول = الالتزامات + حقوق الملكية، وكل عملية بتتسجّل بقيد مزدوج متساوي الطرفين.",
            "شراء جهاز بـ10000 نقدًا: الأصل يزيد 10000 والنقدية تقل 10000.",
            "قبل أي قيد اسأل: إيه المدين وإيه الدائن؟ والمجموع لازم يتساوى."),
        new(new[] { "تسويق", "marketing mix" }, "Marketing Mix (4Ps)",
            "المنتج، السعر، التوزيع، والترويج — العناصر الأربعة اللي بتحدد خطة تسويق.",
            "تطبيق توصيل: المنتج خدمة، السعر اشتراك، التوزيع متاجر رقمية، الترويج إعلانات مستهدفة.",
            "أي حالة في الامتحان: حدد الـ4Ps بوضوح وقارن بالمنافس."),
        new(new[] { "حركية الدواء", "pharmacokinetics" }, "Pharmacokinetics",
            "اللي الجسم بيعمله بالدواء: امتصاص، توزيع، تمثيل غذائي، وإخراج (ADME).",
            "نصف العمر (half-life) بيحدد كل قد إيه بيتاخد الدواء.",
            "افرق بين pharmacokinetics (الجسم للدواء) وpharmacodynamics (الدواء للجسم)."),
        new(new[] { "خلية", "cell" }, "Cell",
            "Cell وحدة بناء الكائن الحي، وكل عضية فيها ليها وظيفة محددة.",
            "Mitochondria بتنتج الطاقة، وRibosome بيبني البروتين.",
            "اربط كل عضية بوظيفتها؛ ده أكتر سؤال بيتكرر."),
        new(new[] { "شبكات", "osi", "tcp" }, "OSI & TCP/IP",
            "الشبكات متقسّمة طبقات، كل طبقة بتقدّم خدمة لللي فوقها.",
            "7 طبقات OSI: فيزيائي، ربط بيانات، شبكة، نقل، جلسة، تقديم، تطبيقات.",
            "اعرف عند أي طبقة بيشتغل: الراوتر (شبكة)، السويتش (ربط بيانات)، TCP (نقل).")
    };

    public Task<AdvisorReply> AskAsync(AdvisorContext context, string message, CancellationToken cancellationToken = default)
    {
        context ??= new AdvisorContext();
        message ??= string.Empty;
        var query = Normalize(message);

        if (string.IsNullOrWhiteSpace(message))
            return Task.FromResult(Fallback());

        if (Regex.IsMatch(query, "تعارض|جدول|مواعيد|conflict|schedule"))
            return Task.FromResult(Schedule(context));

        if (Regex.IsMatch(query, "معدلي|درجاتي|درجات|نتيجه|نتيجة|gpa|grade") && !Regex.IsMatch(query, "اشرح|فسر"))
            return Task.FromResult(Grades(context));

        if (Regex.IsMatch(query, "اقترح|رشح|اختار|اختار|اسجل|أسجل|مواد|خطه|خطة|توصيه|توصية|recommend"))
            return Task.FromResult(Recommend(context));

        var course = FindCourseByCode(context.Courses, message) ?? FindCourseByTopic(context.Courses, message);

        if (Regex.IsMatch(query, "اشرح|فسر|وضح|يعني|explain|what is") || course != null || FindConcept(message) != null)
            return Task.FromResult(Explain(context, course, message));

        return Task.FromResult(Fallback());
    }

    // ------------------------------------------------------------------ النوايا


    /// <summary>أسماء المحاور في البيانات عربية؛ الشيبس لازم تعرض المصطلح الإنجليزي زي ما في المقرر.</summary>
    private static readonly (string Ar, string En)[] TopicNames =
    {
        ("المعادلات التفاضلية البسيطة", "Simple Differential Equations"),
        ("المتغيرات وأنواع البيانات", "Variables and Data Types"),
        ("العلاقة بين البناء والفعل", "Structure Activity Relationship"),
        ("المتتابعات والمتسلسلات", "Sequences and Series"),
        ("دوائر التوالي والتوازي", "Series and Parallel Circuits"),
        ("معادلات الرتبة الأولى", "First Order Equations"),
        ("قواعد البيانات والنشر", "Databases and Deployment"),
        ("القيمة الزمنية للنقود", "Time Value of Money"),
        ("حل المشكلات الهندسية", "Engineering Problem Solving"),
        ("الاختبارات الإحصائية", "Statistical Tests"),
        ("المسؤولية الاجتماعية", "Social Responsibility"),
        ("الاستراتيجيات العامة", "Generic Strategies"),
        ("البرمجة بلغة بايثون", "Python Programming"),
        ("الجداول الإلكترونية", "Spreadsheets"),
        ("المتغيرات العشوائية", "Random Variables"),
        ("البرمجة الديناميكية", "Dynamic Programming"),
        ("دورة حياة البرمجيات", "Software Lifecycle"),
        ("المحاكاة الافتراضية", "Virtualization"),
        ("الموازنة الرأسمالية", "Capital Budgeting"),
        ("المصطلحات التشريحية", "Anatomical Terminology"),
        ("أدوية الجهاز العصبي", "CNS Drugs"),
        ("الروابط الكيميائية", "Chemical Bonds"),
        ("الإحداثيات القطبية", "Polar Coordinates"),
        ("الأبعاد والتسامحات", "Dimensions and Tolerances"),
        ("التطبيقات الهندسية", "Engineering Applications"),
        ("تقييم الأثر البيئي", "Environmental Impact Assessment"),
        ("المصفوفات والقوائم", "Arrays and Linked Lists"),
        ("المعاملات والفهارس", "Transactions and Indexes"),
        ("الخوارزميات الجشعة", "Greedy Algorithms"),
        ("المعادلة المحاسبية", "Accounting Equation"),
        ("استراتيجيات المنتج", "Product Strategies"),
        ("التكاليف المعيارية", "Standard Costs"),
        ("المصطلحات الصيدلية", "Pharmaceutical Terminology"),
        ("المجموعات الوظيفية", "Functional Groups"),
        ("التفاعلات الدوائية", "Drug Interactions"),
        ("الدوال والمنحنيات", "Functions and Curves"),
        ("النهايات والاتصال", "Limits and Continuity"),
        ("الاتزان الكيميائي", "Chemical Equilibrium"),
        ("المكثفات والملفات", "Capacitors and Inductors"),
        ("الإجهاد والانفعال", "Stress and Strain"),
        ("الدوائر المتكاملة", "Integrated Circuits"),
        ("دورة حياة المشروع", "Project Lifecycle"),
        ("الحلقات التكرارية", "Loops"),
        ("الدوال والمصفوفات", "Functions and Arrays"),
        ("تعقيد الخوارزميات", "Algorithm Complexity"),
        ("الأصناف والكائنات", "Classes and Objects"),
        ("التغليف والواجهات", "Encapsulation and Interfaces"),
        ("الانحدار والتصنيف", "Regression and Classification"),
        ("الحسابات الختامية", "Closing Accounts"),
        ("الثقافة التنظيمية", "Organizational Culture"),
        ("الدراسة الميدانية", "Field Study"),
        ("التحكم في الإطلاق", "Release Control"),
        ("الأدوية المستهدفة", "Targeted Drugs"),
        ("المسؤولية المهنية", "Professional Liability"),
        ("الكهرباء الساكنة", "Electrostatics"),
        ("أخلاقيات الهندسة", "Engineering Ethics"),
        ("الدورات الحرارية", "Thermodynamic Cycles"),
        ("المعادلات الخطية", "Linear Equations"),
        ("العلاقات والدوال", "Relations and Functions"),
        ("الفضاءات المتجهة", "Vector Spaces"),
        ("العروض التقديمية", "Presentations"),
        ("العنونة والتوجيه", "Addressing and Routing"),
        ("العمليات والخيوط", "Processes and Threads"),
        ("التصميم المعماري", "Architectural Design"),
        ("الكتابة الإدارية", "Business Writing"),
        ("رأس المال العامل", "Working Capital"),
        ("العلامة التجارية", "Branding"),
        ("الميزة التنافسية", "Competitive Advantage"),
        ("التعبئة والتغليف", "Packaging"),
        ("المضادات الحيوية", "Antibiotics"),
        ("الرعاية الصيدلية", "Pharmaceutical Care"),
        ("الوصفات المحظورة", "Controlled Prescriptions"),
        ("مراجعة الأدبيات", "Literature Review"),
        ("القياس والوحدات", "Measurement and Units"),
        ("الإسقاط الهندسي", "Orthographic Projection"),
        ("المساقط الثلاثة", "Three Views"),
        ("النماذج الأولية", "Prototyping"),
        ("معالجة المخلفات", "Waste Treatment"),
        ("البحث الأكاديمي", "Academic Research"),
        ("المكدس والطابور", "Stack and Queue"),
        ("الرسوم البيانية", "Graphs"),
        ("الاحتمال الشرطي", "Conditional Probability"),
        ("الشبكات العصبية", "Neural Networks"),
        ("الثغرات الشائعة", "Common Vulnerabilities"),
        ("النشر والمراقبة", "Deployment and Monitoring"),
        ("القوائم المالية", "Financial Statements"),
        ("المزيج التسويقي", "Marketing Mix"),
        ("الأسواق المالية", "Financial Markets"),
        ("المخاطر والعائد", "Risk and Return"),
        ("الأوراق المالية", "Securities"),
        ("أخلاقيات المهنة", "Professional Ethics"),
        ("الحموض والقواعد", "Acids and Bases"),
        ("الكروماتوغرافيا", "Chromatography"),
        ("التقييم المخبري", "Laboratory Assessment"),
        ("الأمراض المزمنة", "Chronic Diseases"),
        ("الموقع والتجهيز", "Site and Setup"),
        ("الرقابة النوعية", "Quality Control"),
        ("البرمجة الشيئية", "OOP"),
        ("المفتاح الأساسي", "Primary Key"),
        ("المفتاح الأجنبي", "Foreign Key"),
        ("اختيار الموضوع", "Topic Selection"),
        ("التيار المتردد", "AC Current"),
        ("القانون الثاني", "Second Law"),
        ("منهجية التصميم", "Design Methodology"),
        ("التخطيط الزمني", "Scheduling"),
        ("استجابة النظام", "System Response"),
        ("العرض التقديمي", "Presentation"),
        ("المنطق الرياضي", "Mathematical Logic"),
        ("تمثيل البيانات", "Data Representation"),
        ("نماذج البيانات", "Data Models"),
        ("التعقيد الزمني", "Time Complexity"),
        ("البحث والعوامل", "Search and Heuristics"),
        ("التعلم المراقب", "Supervised Learning"),
        ("أنواع المنظمات", "Organization Types"),
        ("الاقتصاد الكلي", "Macroeconomics"),
        ("التواصل اللفظي", "Verbal Communication"),
        ("الأصول الثابتة", "Fixed Assets"),
        ("السلوك الشرائي", "Buying Behavior"),
        ("التسويق الرقمي", "Digital Marketing"),
        ("قواعد البيانات", "Databases"),
        ("قرارات التسعير", "Pricing Decisions"),
        ("الضغط الأسموزي", "Osmotic Pressure"),
        ("الهيدروكربونات", "Hydrocarbons"),
        ("التحليل الطيفي", "Spectroscopy"),
        ("الجرعات السامة", "Toxic Doses"),
        ("السموم البيئية", "Environmental Toxins"),
        ("مراجعة الأدوية", "Medication Review"),
        ("التركيب الذري", "Atomic Structure"),
        ("الجمل الشرطية", "Conditional Statements"),
        ("إدارة المخاطر", "Risk Management"),
        ("الجبر الأساسي", "Basic Algebra"),
        ("الشغل والطاقة", "Work and Energy"),
        ("الجدول الدوري", "Periodic Table"),
        ("الرسم الهندسي", "Engineering Drawing"),
        ("مكونات الحاسب", "Computer Components"),
        ("الرسم بالحاسب", "Computer Aided Drawing"),
        ("تصميم الكمرات", "Beam Design"),
        ("القانون الأول", "First Law"),
        ("الرفع المساحي", "Surveying"),
        ("اختيار المواد", "Material Selection"),
        ("توثيق التصميم", "Design Documentation"),
        ("نظرية الأعداد", "Number Theory"),
        ("القيم الذاتية", "Eigenvalues"),
        ("معالجة النصوص", "Word Processing"),
        ("جدولة المعالج", "CPU Scheduling"),
        ("إدارة الذاكرة", "Memory Management"),
        ("جمع المتطلبات", "Requirements Gathering"),
        ("تمثيل المعرفة", "Knowledge Representation"),
        ("تقييم النماذج", "Model Evaluation"),
        ("أمن التطبيقات", "Application Security"),
        ("وظائف الإدارة", "Management Functions"),
        ("القيد المزدوج", "Double Entry"),
        ("العمل الجماعي", "Teamwork"),
        ("إعداد القوائم", "Statement Preparation"),
        ("تخطيط الإنتاج", "Production Planning"),
        ("سلسلة الإمداد", "Supply Chain"),
        ("التحول الرقمي", "Digital Transformation"),
        ("أمن المعلومات", "Information Security"),
        ("أشكال الجرعات", "Dosage Forms"),
        ("الضوء والمادة", "Light and Matter"),
        ("الجهاز الهضمي", "Digestive System"),
        ("الجهاز الدوري", "Circulatory System"),
        ("الجهاز العصبي", "Nervous System"),
        ("مراقبة الجودة", "Quality Control"),
        ("أدوية الأورام", "Oncology Drugs"),
        ("التثقيف الصحي", "Health Education"),
        ("قانون الصيدلة", "Pharmacy Law"),
        ("تسجيل الأدوية", "Drug Registration"),
        ("الرسم البياني", "Graph"),
        ("قوانين نيوتن", "Newton's Laws"),
        ("مهنة المهندس", "Engineering Profession"),
        ("عزم الانحناء", "Bending Moment"),
        ("قياس الزوايا", "Angle Measurement"),
        ("تحويل لابلاس", "Laplace Transform"),
        ("أنظمة التحكم", "Control Systems"),
        ("تعدد الأشكال", "Polymorphism"),
        ("نظام الأعداد", "Number Systems"),
        ("نظام الملفات", "File System"),
        ("التعلم الآلي", "Machine Learning"),
        ("معالجة اللغة", "Language Processing"),
        ("نماذج الخدمة", "Service Models"),
        ("بيئة الأعمال", "Business Environment"),
        ("العرض والطلب", "Supply and Demand"),
        ("بحوث التسويق", "Marketing Research"),
        ("تقييم الأسهم", "Stock Valuation"),
        ("إدارة الجودة", "Quality Management"),
        ("تكلفة المنتج", "Product Costing"),
        ("فكرة المشروع", "Project Idea"),
        ("دراسة الجدوى", "Feasibility Study"),
        ("تقييم الأداء", "Performance Appraisal"),
        ("مهنة الصيدلة", "Pharmacy Profession"),
        ("جذور الكلمات", "Word Roots"),
        ("حركية الدواء", "Pharmacokinetics"),
        ("تصميم الدواء", "Drug Design"),
        ("شراء المخزون", "Inventory Purchasing"),
        ("إدارة الفريق", "Team Management"),
        ("نظم التشغيل", "Operating Systems"),
        ("الخوارزميات", "Algorithms"),
        ("مراكز الثقل", "Centroids"),
        ("الترانزستور", "Transistor"),
        ("تلوث المياه", "Water Pollution"),
        ("بنية الحاسب", "Computer Architecture"),
        ("لغة التجميع", "Assembly Language"),
        ("أمن الشبكات", "Network Security"),
        ("خطة المشروع", "Project Plan"),
        ("واجهات REST", "REST APIs"),
        ("تقسيم السوق", "Market Segmentation"),
        ("تحليل النسب", "Ratio Analysis"),
        ("نموذج العمل", "Business Model"),
        ("كفاءة السوق", "Market Efficiency"),
        ("أدوية القلب", "Cardiac Drugs"),
        ("الاختبارات", "Testing"),
        ("الاستاتيكا", "Statics"),
        ("الإنتروبيا", "Entropy"),
        ("الإحداثيات", "Coordinates"),
        ("دالة النقل", "Transfer Function"),
        ("التحكم PID", "PID Control"),
        ("دعم القرار", "Decision Support"),
        ("تحليل SWOT", "SWOT Analysis"),
        ("الاختصارات", "Abbreviations"),
        ("الأيزومرات", "Isomers"),
        ("المستقبلات", "Receptors"),
        ("دقة القياس", "Measurement Accuracy"),
        ("الاحتمالات", "Probabilities"),
        ("التوزيعات", "Distributions"),
        ("قانون أوم", "Ohm's Law"),
        ("المتغيرات", "Variables"),
        ("الميزانية", "Budgeting"),
        ("خطة العمل", "Business Plan"),
        ("الاستدامة", "Sustainability"),
        ("المجموعات", "Sets"),
        ("المصفوفات", "Arrays"),
        ("نموذج OSI", "OSI Model"),
        ("HTML وCSS", "HTML and CSS"),
        ("الموازنات", "Budgets"),
        ("التعويضات", "Compensation"),
        ("التفاعلات", "Reactions"),
        ("الكبسولات", "Capsules"),
        ("الاستقرار", "Stability"),
        ("البكتيريا", "Bacteria"),
        ("الفيروسات", "Viruses"),
        ("المعاملات", "Transactions"),
        ("الاحتكاك", "Friction"),
        ("الالتواء", "Torsion"),
        ("المكبرات", "Amplifiers"),
        ("المحددات", "Determinants"),
        ("فرّق تسد", "Divide and Conquer"),
        ("المصادقة", "Authentication"),
        ("الحاويات", "Containers"),
        ("التكاليف", "Costs"),
        ("المخصصات", "Provisions"),
        ("الانحدار", "Regression"),
        ("الدافعية", "Motivation"),
        ("الجماعات", "Groups"),
        ("المشتقات", "Derivatives"),
        ("القياسات", "Measurements"),
        ("المحاليل", "Solutions"),
        ("المعلقات", "Suspensions"),
        ("المعايرة", "Titration"),
        ("الفطريات", "Fungi"),
        ("الاحتمال", "Probability"),
        ("المصفوفة", "Array"),
        ("الكائنات", "Objects"),
        ("العمليات", "Processes"),
        ("المحاسبة", "Accounting"),
        ("المخزون", "Inventory"),
        ("التحليل", "Analysis"),
        ("الحلقات", "Loops"),
        ("الدايود", "Diode"),
        ("الميزان", "Leveling"),
        ("الشبكات", "Networks"),
        ("الأشجار", "Trees"),
        ("المعالج", "Processor"),
        ("الذاكرة", "Memory"),
        ("التطبيع", "Normalization"),
        ("التشفير", "Encryption"),
        ("التوثيق", "Documentation"),
        ("المرونة", "Elasticity"),
        ("التخطيط", "Planning"),
        ("التنظيم", "Organizing"),
        ("القيادة", "Leadership"),
        ("الرقابة", "Control"),
        ("الترويج", "Promotion"),
        ("العينات", "Sampling"),
        ("الاتصال", "Communication"),
        ("المحافظ", "Portfolios"),
        ("التنفيذ", "Implementation"),
        ("التمويل", "Financing"),
        ("التوظيف", "Recruitment"),
        ("التدريب", "Training"),
        ("الروابط", "Bonds"),
        ("الاتزان", "Equilibrium"),
        ("الأنسجة", "Tissues"),
        ("اللزوجة", "Viscosity"),
        ("الوصفات", "Prescriptions"),
        ("المراهم", "Ointments"),
        ("الأقراص", "Tablets"),
        ("التعقيم", "Sterilization"),
        ("الترياق", "Antidote"),
        ("التسعير", "Pricing"),
        ("التصنيع", "Manufacturing"),
        ("التعبئة", "Packaging"),
        ("التفاضل", "Derivatives"),
        ("التكامل", "Integration"),
        ("الوراثة", "Inheritance"),
        ("الفهارس", "Indexes"),
        ("العودية", "Recursion"),
        ("التعقيد", "Big-O"),
        ("الطابور", "Queue"),
        ("التغليف", "Encapsulation"),
        ("التجريد", "Abstraction"),
        ("الجدولة", "Scheduling"),
        ("التجزئة", "Hashing"),
        ("التسويق", "Marketing"),
        ("العزوم", "Moments"),
        ("الدوال", "Functions"),
        ("العروض", "Presentations"),
        ("الخلية", "Cell"),
        ("السموم", "Toxins"),
        ("الشجرة", "Tree"),
        ("المكدس", "Stack"),
        ("الخيوط", "Threads"),
        ("الفهرس", "Index"),
        ("العرض", "Supply"),
        ("الأيض", "Metabolism"),
        ("الغدد", "Glands"),
        ("البحث", "Research")
    };

    private static string EnglishTopic(string topic)
    {
        var text = topic ?? string.Empty;
        foreach (var (ar, en) in TopicNames) text = text.Replace(ar, en, StringComparison.Ordinal);
        return text;
    }

    private static AdvisorReply Explain(AdvisorContext context, AdvisorCourse course, string message)
    {
        var topics = course != null ? SplitTopics(course.Topics) : Array.Empty<string>();
        var askedTopic = topics.FirstOrDefault(t => MatchesTopic(message, t));

        // لو الطالب سمّى محورًا بعينه ومفيش شرح محفوظ ليه، ما نجاوبش بشرح محور تاني مكانه.
        // لو الطالب سمّى محورًا: المفهوم لازم يطابق اسم المحور نفسه، مش أي كلمة جوه السؤال.
        var concept = askedTopic != null
            ? ConceptForTopic(askedTopic)
            : (FindConcept(message) ?? FindConcept(course?.Topics ?? string.Empty));
        var reply = new AdvisorReply { Intent = "explain" };

        if (concept != null)
        {
            reply.Answer = "شرح مبسّط لـ" + concept.Title +
                           (course != null ? $" (مقرر {course.NameAr})" : string.Empty) + ":";
            reply.Bullets.Add($"**{concept.Title}** — {concept.Simple}");
            reply.Bullets.Add("مثال: " + concept.Example);
            reply.Bullets.Add("نصيحة مذاكرة: " + concept.Tip);
        }
        else if (course != null)
        {
            var covered = topics.Where(t => FindConcept(t) != null).Select(EnglishTopic).Distinct().ToList();
            var named = askedTopic != null ? EnglishTopic(askedTopic) : null;
            reply.Answer = named != null
                ? $"مفيش شرح محفوظ لـ{named} عندي لحد الآن، ومش هشرحلك موضوع تاني مكانه:"
                : "مفيش شرح محفوظ للموضوع ده عندي لحد الآن:";
            reply.Bullets.Add($"**{course.NameAr}** ({course.Code}) — {course.CreditHours} ساعات معتمدة. {course.Description}");
            if (topics.Length > 0)
                reply.Bullets.Add("المحاور: " + string.Join("، ", topics.Select(EnglishTopic)) + ".");
            if (covered.Count > 0)
                reply.Bullets.Add("المواضيع اللي عندي شرح ليها في المقرر ده: " + string.Join("، ", covered) + ".");
            reply.Bullets.Add("خطة مذاكرة: ابدأ بتعريف " + (named ?? "المحور") + " من المحاور اللي فوق، بعدها مثال محلول، وبعدها حل مسألتين لوحدك من غير ما تبص على الحل.");
        }
        else
        {
            reply.Answer = "محتاج أعرف تقصد إيه بالظبط عشان أشرح صح:";
            reply.Bullets.Add("مش لاقي المقرر أو الموضوع ده في بياناتك. اكتب كود المقرر (مثال: CS211) أو اسم الموضوع (مثال: Stack، Normalization).");
        }

        var nextChip = askedTopic != null
            ? EnglishTopic(askedTopic)
            : (course != null && topics.Length > 0 ? EnglishTopic(topics[0]) : "Stack و Queue");
        reply.Suggestions.Add("اشرحلي " + nextChip);
        reply.Suggestions.Add("اقترح مواد الترم الجاي");
        reply.Suggestions.Add("في تعارض في جدولي؟");
        return reply;
    }

    /// <summary>كلمات نص بعد التطبيع (من غير حروف صغيرة/كبيرة ولا ترقيم) — للمقارنة كلمة بكلمة مش كجزء من كلمة.</summary>
    private static HashSet<string> Words(string text)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var raw in Normalize(text).Split(new[] { ' ', '-', '&', '/', '(', ')', ',', '.' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var word = raw.Trim();
            if (word.Length == 0) continue;
            if (word.Length > 3 && word.EndsWith("s", StringComparison.Ordinal)) word = word[..^1];
            set.Add(word);
        }
        return set;
    }

    /// <summary>المفهوم اللي عنوانه هو نفس المحور (أو جواه) — عشان «بحوث التسويق» ما تتردّش بـMarketing Mix.</summary>
    private static Concept? ConceptForTopic(string topic)
    {
        var name = Words(EnglishTopic(topic));
        if (name.Count == 0) return null;
        foreach (var concept in Glossary)
        {
            var title = Words(concept.Title);
            if (title.Count == 0) continue;
            if (name.SetEquals(title) || name.IsSubsetOf(title) || title.IsSubsetOf(name)) return concept;
        }
        return null;
    }

    /// <summary>هل الطالب سمّى المحور ده في سؤاله (بالعربي زي البيانات أو بالإنجليزي زي العرض)؟</summary>
    private static bool MatchesTopic(string message, string topic)
    {
        if (string.IsNullOrWhiteSpace(message) || string.IsNullOrWhiteSpace(topic)) return false;
        var text = Normalize(message);
        var ar = Normalize(topic);
        var en = Normalize(EnglishTopic(topic));
        return (ar.Length > 0 && text.Contains(ar, StringComparison.Ordinal))
               || (en.Length > 0 && text.Contains(en, StringComparison.Ordinal));
    }

    private static AdvisorReply Recommend(AdvisorContext context)
    {
        var reply = new AdvisorReply { Intent = "recommend" };
        var picked = new List<AdvisorCourse>();
        var skipped = new List<string>();
        var total = 0;

        foreach (var course in context.Courses)
        {
            if (context.EnrolledCodes.Contains(course.Code)) continue;
            if (course.LevelNumber > context.LevelNumber + 1) continue;

            var prereqOk = string.IsNullOrWhiteSpace(course.PrerequisiteCode)
                           || context.EnrolledCodes.Contains(course.PrerequisiteCode);

            // BlockedCodes جاية من PrerequisiteResolver (عودية + memo) — أدق من فحص مستوى واحد
            if (context.BlockedCodes.Contains(course.Code)) prereqOk = false;

            if (!prereqOk)
            {
                var chain = context.BlockedCodes.Contains(course.Code) && !string.IsNullOrWhiteSpace(course.PrerequisiteCode)
                    ? $"سلسلة المتطلبات مش مكتملة، أقرب متطلب: {course.PrerequisiteCode}"
                    : $"محتاج {course.PrerequisiteCode}";
                skipped.Add($"{course.NameAr} ({chain})");
                continue;
            }

            if (total + course.CreditHours > context.MaxCreditHours) continue;
            total += course.CreditHours;
            picked.Add(course);
        }

        if (picked.Count > 0)
        {
            reply.Bullets.Add($"عندك {picked.Count} مقرر متاح مناسب لمستواك ({total} ساعة معتمدة من أصل {context.MaxCreditHours} كحد أقصى للتحميل):");
            foreach (var course in picked)
            {
                var prereq = string.IsNullOrWhiteSpace(course.PrerequisiteCode)
                    ? "مفيش متطلب سابق"
                    : $"متطلب سابق {course.PrerequisiteCode} ✔";
                reply.Bullets.Add($"• {course.NameAr} ({course.Code}) — {course.CreditHours} ساعات، {prereq}");
            }
        }
        else
        {
            reply.Bullets.Add("كل مقررات مستواك مسجّل فيها بالفعل. راجع صفحة \"موادي\" أو كلّم شؤون الطلاب لو محتاج تحميل إضافي.");
        }

        if (skipped.Count > 0)
            reply.Bullets.Add("مؤجّل لحد ما تخلص متطلباته: " + string.Join("، ", skipped) + ".");

        reply.Answer = "ده ترشيحي للمواد بناءً على فرقتك والمتطلبات السابقة والحد الأقصى للتحميل:";
        reply.Suggestions.Add("في تعارض في جدولي؟");
        reply.Suggestions.Add("اشرحلي " + (picked.Count > 0 ? picked[0].NameAr : "CS211"));
        reply.Suggestions.Add("إزاي أحسّن معدلي؟");
        return reply;
    }

    private static AdvisorReply Schedule(AdvisorContext context)
    {
        var reply = new AdvisorReply { Intent = "schedule", Answer = "مراجعة جدولك:" };
        var sections = context.Sections;

        if (sections.Count == 0)
        {
            reply.Bullets.Add("مفيش Sections مسجّلة عندك في الترم ده، فمفيش تعارضات.");
        }
        else
        {
            var conflicts = new List<(AdvisorSection A, AdvisorSection B)>();
            for (var i = 0; i < sections.Count; i++)
            {
                for (var j = i + 1; j < sections.Count; j++)
                {
                    if (Overlaps(sections[i], sections[j])) conflicts.Add((sections[i], sections[j]));
                }
            }

            if (conflicts.Count == 0)
            {
                reply.Bullets.Add($"جدولك سليم: {sections.Count} Section من غير أي تعارض في المواعيد.");
                foreach (var group in sections.GroupBy(s => s.Day))
                {
                    reply.Bullets.Add("• " + group.Key + ": " +
                        string.Join(" | ", group.Select(s => $"{s.CourseCode} {s.StartTime}-{s.EndTime}")));
                }
            }
            else
            {
                reply.Bullets.Add($"عندك {conflicts.Count} تعارض:");
                foreach (var (a, b) in conflicts)
                {
                    reply.Bullets.Add($"• {a.CourseCode} ({a.Day} {a.StartTime}-{a.EndTime}) يتعارض مع " +
                                      $"{b.CourseCode} ({b.Day} {b.StartTime}-{b.EndTime})");
                }
                reply.Bullets.Add("الحل: غيّر Section واحد منهم — كل مقرر عنده اتنين Sections على الأقل.");
            }
        }

        reply.Suggestions.Add("اقترح مواد الترم الجاي");
        reply.Suggestions.Add("إزاي أحسّن معدلي؟");
        reply.Suggestions.Add("اشرحلي CS211");
        return reply;
    }

    private static AdvisorReply Grades(AdvisorContext context)
    {
        var reply = new AdvisorReply { Intent = "grades", Answer = "تحليل درجاتك:" };

        if (context.Grades.Count == 0)
        {
            reply.Bullets.Add("مفيش درجات مسجّلة ليك لحد الآن. لما الدكتور يرفع الدرجات هتلاقيها في صفحة \"درجاتي\".");
            return reply;
        }

        var average = context.Grades.Average(g => g.Percent);
        var ordered = context.Grades.OrderBy(g => g.Percent).ToList();
        var weakest = ordered[0];
        var strongest = ordered[^1];

        reply.Bullets.Add($"متوسطك الحالي: {average:F1}% ({FacultyScale.Grade(average, context.FacultyCode).Letter}).");
        reply.Bullets.Add($"أقوى مقرر: {strongest.CourseName} — {strongest.Percent:F1}%");
        reply.Bullets.Add($"أضعف مقرر: {weakest.CourseName} — {weakest.Percent:F1}% — ده أولوية المذاكرة.");
        reply.Bullets.Add("خطة عملية: 4 جلسات أسبوعيًا للمقرر الأضعف (45 دقيقة لكل جلسة)، وراجع مكوّن الامتحان النهائي لأنه 60% من الدرجة.");
        reply.Suggestions.Add("اقترح مواد الترم الجاي");
        reply.Suggestions.Add("في تعارض في جدولي؟");
        return reply;
    }

    private static AdvisorReply Fallback() => new()
    {
        Intent = "help",
        Answer = "أنا مستشارك الدراسي. أقدر أساعدك في الحاجات دي:",
        Bullets =
        {
            "**شرح المواضيع**: اكتب اسم الموضوع أو كود المقرر، مثال: «اشرحلي Stack» أو «CS211».",
            "**اختيار المواد**: «اقترح مواد الترم الجاي» — بيراعي المتطلبات السابقة والحد الأقصى للتحميل.",
            "**مراجعة الجدول**: «في تعارض في جدولي؟» — بيكشف التعارض ويقترح حل.",
            "**تحليل الدرجات**: «إزاي أحسّن معدلي؟» — بيحدد أضعف مقرر ويقترح خطة."
        },
        Suggestions =
        {
            "اشرحلي Data Structures", "اقترح مواد الترم الجاي", "في تعارض في جدولي؟", "إزاي أحسّن معدلي؟"
        }
    };

    // ------------------------------------------------------------------ أدوات

    private static bool Overlaps(AdvisorSection a, AdvisorSection b) =>
        a.Day == b.Day &&
        string.CompareOrdinal(a.StartTime, b.EndTime) < 0 &&
        string.CompareOrdinal(b.StartTime, a.EndTime) < 0;

    public static AdvisorCourse FindCourseByCode(IEnumerable<AdvisorCourse> courses, string message)
    {
        var match = Regex.Match(message ?? string.Empty, @"\b([A-Za-z]{2,4})\s?-?\s?(\d{3})\b");
        if (!match.Success) return null;
        var code = (match.Groups[1].Value + match.Groups[2].Value).ToUpperInvariant();
        return courses.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase));
    }

    public static AdvisorCourse FindCourseByTopic(IEnumerable<AdvisorCourse> courses, string message)
    {
        var query = Normalize(message);
        if (string.IsNullOrWhiteSpace(query)) return null;

        AdvisorCourse best = null;
        var bestScore = 0;

        foreach (var course in courses)
        {
            var score = 0;
            if (query.Contains(Normalize(course.NameAr))) score += 5;
            foreach (var topic in SplitTopics(course.Topics))
            {
                var normalized = Normalize(topic);
                if (normalized.Length > 0 && query.Contains(normalized)) score += 4;
                else
                {
                    foreach (var word in normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (word.Length > 3 && query.Contains(word)) score += 1;
                    }
                }
            }

            if (score > bestScore)
            {
                bestScore = score;
                best = course;
            }
        }

        return bestScore > 0 ? best : null;
    }

    private static Concept FindConcept(string message)
    {
        var query = Normalize(message);
        if (string.IsNullOrWhiteSpace(query)) return null;

        Concept best = null;
        var bestLength = 0;
        foreach (var concept in Glossary)
        {
            foreach (var key in concept.Keys)
            {
                var normalized = Normalize(key);
                if (normalized.Length > bestLength && query.Contains(normalized))
                {
                    best = concept;
                    bestLength = normalized.Length;
                }
            }
        }
        return best;
    }

    public static string[] SplitTopics(string topics) =>
        string.IsNullOrWhiteSpace(topics)
            ? Array.Empty<string>()
            : topics.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string Normalize(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var builder = new StringBuilder(text.Length);
        foreach (var raw in text.ToLowerInvariant())
        {
            if (raw >= '\u064B' && raw <= '\u0652') continue; // التشكيل
            builder.Append(raw switch
            {
                'أ' or 'إ' or 'آ' => 'ا',
                'ى' => 'ي',
                'ة' => 'ه',
                _ => raw
            });
        }
        return builder.ToString().Trim();
    }
}
