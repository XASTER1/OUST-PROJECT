/* ==========================================================================
   demo-data.js — مولّد بيانات العرض التجريبي
   كل البيانات هنا مولّدة إجرائياً (loops + hash) مش مكتوبة يدوياً، عشان
   الفرونت يشتغل كامل من غير backend.
   ========================================================================== */
(function (global) {
  'use strict';

  /* كلمة مرور واحدة لكل حسابات الديمو (طالب/معيد/دكتور/أدمن) */
  var SHARED_PASSWORD = 'demo'; // بيانات عرض محلية بس — مفيش حسابات حقيقية هنا
  function tempPasswordFor(code) {
    return SHARED_PASSWORD;
  }
  var DEFAULT_PASSWORD = tempPasswordFor('0000');
  var SEMESTER = 'خريف 2026';

  var FACULTIES = [
    { id: 1, code: 'ENG', nameAr: 'كلية الهندسة', nameEn: 'Faculty of Engineering', icon: 'gear' },
    { id: 2, code: 'CS', nameAr: 'كلية الحاسبات والمعلومات', nameEn: 'Faculty of Computers & Information', icon: 'laptop' },
    { id: 3, code: 'BUS', nameAr: 'كلية الأعمال', nameEn: 'Faculty of Business', icon: 'chart' },
    { id: 4, code: 'PHR', nameAr: 'كلية الصيدلة', nameEn: 'Faculty of Pharmacy', icon: 'pill' }
  ];

  var LEVEL_NAMES = ['الفرقة الأولى', 'الفرقة الثانية', 'الفرقة الثالثة', 'الفرقة الرابعة'];
  var DAYS = ['الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس'];
  var SLOTS = [['08:00', '09:30'], ['09:30', '11:00'], ['11:00', '12:30'], ['12:30', '14:00'], ['14:00', '15:30']];
  var STUDENTS_PER_LEVEL = 450;

  /* المقررات: [الكود، الاسم، الساعات، المحاور مفصولة بـ |] */
  var CATALOG = {
    ENG: {
      1: [
        ['MTH101', 'رياضيات ١', 3, 'الجبر الأساسي|الدوال والمنحنيات|النهايات والاتصال|التفاضل'],
        ['PHY101', 'فيزياء عامة', 3, 'القياس والوحدات|قوانين نيوتن|الشغل والطاقة|الكهرباء الساكنة'],
        ['CHE101', 'كيمياء عامة', 3, 'التركيب الذري|الجدول الدوري|الروابط الكيميائية|الاتزان الكيميائي'],
        ['ENG101', 'مقدمة في الهندسة', 2, 'مهنة المهندس|أخلاقيات الهندسة|الرسم الهندسي|حل المشكلات الهندسية'],
        ['CS101', 'مقدمة في الحاسبات', 2, 'مكونات الحاسب|نظم التشغيل|الخوارزميات|البرمجة بلغة بايثون']
      ],
      2: [
        ['MTH201', 'رياضيات ٢', 3, 'التكامل|المتتابعات والمتسلسلات|المعادلات التفاضلية البسيطة|الإحداثيات القطبية'],
        ['ENG201', 'ميكانيكا هندسية', 3, 'الاستاتيكا|العزوم|مراكز الثقل|الاحتكاك'],
        ['ELE201', 'أساسيات الدوائر الكهربية', 3, 'قانون أوم|دوائر التوالي والتوازي|المكثفات والملفات|التيار المتردد'],
        ['ENG202', 'الرسم الهندسي', 2, 'الإسقاط الهندسي|المساقط الثلاثة|الأبعاد والتسامحات|الرسم بالحاسب'],
        ['CS201', 'البرمجة للمهندسين', 2, 'المتغيرات|الجمل الشرطية|الحلقات|الدوال']
      ],
      3: [
        ['ENG301', 'مقاومة المواد', 3, 'الإجهاد والانفعال|عزم الانحناء|الالتواء|تصميم الكمرات'],
        ['ENG302', 'ديناميكا حرارية', 3, 'القانون الأول|القانون الثاني|الدورات الحرارية|الإنتروبيا'],
        ['ELE301', 'إلكترونيات', 3, 'الدايود|الترانزستور|المكبرات|الدوائر المتكاملة'],
        ['ENG303', 'مساحة', 2, 'قياس الزوايا|الميزان|الإحداثيات|الرفع المساحي'],
        ['MTH301', 'معادلات تفاضلية', 3, 'معادلات الرتبة الأولى|المعادلات الخطية|تحويل لابلاس|التطبيقات الهندسية']
      ],
      4: [
        ['ENG401', 'تصميم هندسي', 3, 'منهجية التصميم|اختيار المواد|النماذج الأولية|توثيق التصميم'],
        ['ENG402', 'إدارة مشروعات', 2, 'دورة حياة المشروع|التخطيط الزمني|الميزانية|إدارة المخاطر'],
        ['ENG403', 'تحكم آلي', 3, 'أنظمة التحكم|دالة النقل|استجابة النظام|التحكم PID'],
        ['ENG404', 'مشروع التخرج ١', 3, 'اختيار الموضوع|مراجعة الأدبيات|خطة العمل|العرض التقديمي'],
        ['ENG405', 'هندسة بيئية', 2, 'تلوث المياه|معالجة المخلفات|تقييم الأثر البيئي|الاستدامة']
      ]
    },
    CS: {
      1: [
        ['CS111', 'مقدمة في البرمجة', 3, 'المتغيرات وأنواع البيانات|الجمل الشرطية|الحلقات التكرارية|الدوال والمصفوفات'],
        ['CS112', 'رياضيات متقطعة', 3, 'المنطق الرياضي|المجموعات|العلاقات والدوال|نظرية الأعداد'],
        ['CS113', 'مقدمة في الحاسبات', 2, 'بنية الحاسب|تمثيل البيانات|نظم التشغيل|الشبكات'],
        ['MA111', 'جبر خطي', 3, 'المصفوفات|المحددات|الفضاءات المتجهة|القيم الذاتية'],
        ['CS114', 'مهارات حاسوب', 2, 'معالجة النصوص|الجداول الإلكترونية|العروض التقديمية|البحث الأكاديمي']
      ],
      2: [
        ['CS211', 'هياكل البيانات', 4, 'المصفوفات والقوائم|المكدس والطابور|الأشجار|الرسوم البيانية|تعقيد الخوارزميات'],
        ['CS212', 'البرمجة الشيئية', 3, 'الأصناف والكائنات|الوراثة|تعدد الأشكال|التغليف والواجهات'],
        ['CS213', 'تنظيم الحاسبات', 3, 'نظام الأعداد|المعالج|الذاكرة|لغة التجميع'],
        ['CS214', 'قواعد البيانات', 3, 'نماذج البيانات|التطبيع|SQL|المعاملات والفهارس'],
        ['CS215', 'احتمالات وإحصاء', 3, 'الاحتمال الشرطي|المتغيرات العشوائية|التوزيعات|الاختبارات الإحصائية']
      ],
      3: [
        ['CS311', 'تحليل وتصميم الخوارزميات', 3, 'التعقيد الزمني|فرّق تسد|البرمجة الديناميكية|الخوارزميات الجشعة'],
        ['CS312', 'شبكات الحاسوب', 3, 'نموذج OSI|TCP/IP|العنونة والتوجيه|أمن الشبكات'],
        ['CS313', 'نظم التشغيل', 3, 'العمليات والخيوط|جدولة المعالج|إدارة الذاكرة|نظام الملفات'],
        ['CS314', 'هندسة البرمجيات', 3, 'دورة حياة البرمجيات|جمع المتطلبات|التصميم المعماري|الاختبارات'],
        ['CS315', 'الذكاء الاصطناعي', 3, 'البحث والعوامل|تمثيل المعرفة|التعلم الآلي|معالجة اللغة']
      ],
      4: [
        ['CS411', 'تعلم الآلة', 3, 'التعلم المراقب|الانحدار والتصنيف|الشبكات العصبية|تقييم النماذج'],
        ['CS412', 'أمن المعلومات', 3, 'التشفير|المصادقة|الثغرات الشائعة|أمن التطبيقات'],
        ['CS413', 'الحوسبة السحابية', 3, 'نماذج الخدمة|المحاكاة الافتراضية|الحاويات|النشر والمراقبة'],
        ['CS414', 'مشروع التخرج ١', 3, 'اختيار الموضوع|مراجعة الأدبيات|خطة المشروع|التوثيق'],
        ['CS415', 'تطوير تطبيقات الويب', 3, 'HTML وCSS|JavaScript|واجهات REST|قواعد البيانات والنشر']
      ]
    },
    BUS: {
      1: [
        ['BUS101', 'مقدمة في إدارة الأعمال', 3, 'أنواع المنظمات|وظائف الإدارة|بيئة الأعمال|المسؤولية الاجتماعية'],
        ['ACC101', 'مبادئ المحاسبة', 3, 'المعادلة المحاسبية|القيد المزدوج|الحسابات الختامية|القوائم المالية'],
        ['ECO101', 'مبادئ الاقتصاد', 3, 'العرض والطلب|المرونة|التكاليف|الاقتصاد الكلي'],
        ['BUS102', 'مهارات التواصل', 2, 'التواصل اللفظي|الكتابة الإدارية|العروض|العمل الجماعي'],
        ['MGT101', 'مبادئ الإدارة', 3, 'التخطيط|التنظيم|القيادة|الرقابة']
      ],
      2: [
        ['ACC201', 'محاسبة مالية', 3, 'الأصول الثابتة|المخزون|المخصصات|إعداد القوائم'],
        ['MKT201', 'مبادئ التسويق', 3, 'المزيج التسويقي|تقسيم السوق|السلوك الشرائي|الترويج'],
        ['FIN201', 'إدارة مالية', 3, 'القيمة الزمنية للنقود|تحليل النسب|الموازنة الرأسمالية|رأس المال العامل'],
        ['BUS202', 'إحصاء للأعمال', 3, 'العينات|التوزيعات|الانحدار|الاختبارات'],
        ['MGT201', 'سلوك تنظيمي', 3, 'الدافعية|الجماعات|الاتصال|الثقافة التنظيمية']
      ],
      3: [
        ['MKT301', 'إدارة التسويق', 3, 'بحوث التسويق|العلامة التجارية|التسويق الرقمي|استراتيجيات المنتج'],
        ['FIN301', 'تحليل استثمار', 3, 'الأسواق المالية|المخاطر والعائد|تقييم الأسهم|المحافظ'],
        ['MGT301', 'إدارة العمليات', 3, 'تخطيط الإنتاج|إدارة الجودة|المخزون|سلسلة الإمداد'],
        ['BUS301', 'نظم معلومات إدارية', 3, 'قواعد البيانات|دعم القرار|التحول الرقمي|أمن المعلومات'],
        ['ACC301', 'محاسبة تكاليف', 3, 'تكلفة المنتج|التكاليف المعيارية|الموازنات|قرارات التسعير']
      ],
      4: [
        ['BUS401', 'إدارة استراتيجية', 3, 'تحليل SWOT|الميزة التنافسية|الاستراتيجيات العامة|التنفيذ'],
        ['BUS402', 'ريادة أعمال', 3, 'فكرة المشروع|نموذج العمل|دراسة الجدوى|التمويل'],
        ['FIN401', 'أسواق مالية', 3, 'الأوراق المالية|المشتقات|كفاءة السوق|إدارة المخاطر'],
        ['BUS403', 'مشروع التخرج', 3, 'اختيار الموضوع|الدراسة الميدانية|التحليل|العرض'],
        ['MGT401', 'إدارة الموارد البشرية', 3, 'التوظيف|التدريب|تقييم الأداء|التعويضات']
      ]
    },
    PHR: {
      1: [
        ['PHR101', 'مقدمة في الصيدلة', 2, 'مهنة الصيدلة|المصطلحات الصيدلية|أشكال الجرعات|أخلاقيات المهنة'],
        ['CHM101', 'كيمياء عامة', 3, 'التركيب الذري|الروابط|الاتزان|الحموض والقواعد'],
        ['BIO101', 'أحياء عامة', 3, 'الخلية|الوراثة|الأيض|الأنسجة'],
        ['PHY110', 'فيزياء صيدلية', 3, 'اللزوجة|الضغط الأسموزي|الضوء والمادة|القياسات'],
        ['PHR102', 'مصطلحات طبية وصيدلية', 2, 'جذور الكلمات|المصطلحات التشريحية|الوصفات|الاختصارات']
      ],
      2: [
        ['CHM201', 'كيمياء عضوية', 3, 'الهيدروكربونات|المجموعات الوظيفية|التفاعلات|الأيزومرات'],
        ['PHR201', 'علم الأدوية ١', 3, 'حركية الدواء|المستقبلات|أدوية القلب|التفاعلات الدوائية'],
        ['PHR202', 'صيدلانيات ١', 3, 'المحاليل|المعلقات|المراهم|التعبئة والتغليف'],
        ['BIO201', 'تشريح وفسيولوجيا', 3, 'الجهاز الهضمي|الجهاز الدوري|الجهاز العصبي|الغدد'],
        ['CHM202', 'كيمياء تحليلية', 3, 'المعايرة|التحليل الطيفي|الكروماتوغرافيا|دقة القياس']
      ],
      3: [
        ['PHR301', 'صيدلانيات ٢', 3, 'الأقراص|الكبسولات|التحكم في الإطلاق|مراقبة الجودة'],
        ['PHR302', 'علم الأدوية ٢', 3, 'أدوية الجهاز العصبي|المضادات الحيوية|أدوية الأورام|السموم'],
        ['PHR303', 'كيمياء دوائية', 3, 'العلاقة بين البناء والفعل|تصميم الدواء|الأدوية المستهدفة|الاستقرار'],
        ['PHR304', 'ميكروبيولوجي', 3, 'البكتيريا|الفيروسات|الفطريات|التعقيم'],
        ['PHR305', 'علم السموم', 2, 'الجرعات السامة|الترياق|السموم البيئية|التقييم المخبري']
      ],
      4: [
        ['PHR401', 'صيدلة إكلينيكية', 3, 'الرعاية الصيدلية|مراجعة الأدوية|الأمراض المزمنة|التثقيف الصحي'],
        ['PHR402', 'تشريعات صيدلية', 2, 'قانون الصيدلة|تسجيل الأدوية|الوصفات المحظورة|المسؤولية المهنية'],
        ['PHR403', 'إدارة صيدليات', 3, 'شراء المخزون|التسعير|إدارة الفريق|الموقع والتجهيز'],
        ['PHR404', 'مشروع التخرج', 3, 'اختيار الموضوع|البحث|التحليل|العرض'],
        ['PHR405', 'صيدلة صناعية', 3, 'التصنيع|GMP|التعبئة|الرقابة النوعية']
      ]
    }
  };

  /* المتطلبات السابقة */
  var PREREQ = {
    CS211: 'CS111', CS212: 'CS111', CS311: 'CS211', CS312: 'CS213', CS313: 'CS213',
    CS315: 'CS211', CS411: 'CS215', CS415: 'CS214', CS214: 'CS114',
    MTH201: 'MTH101', ENG201: 'PHY101', ELE201: 'PHY101', MTH301: 'MTH201',
    ENG301: 'ENG201', ENG401: 'ENG301', ENG403: 'ELE301',
    ACC201: 'ACC101', MKT201: 'BUS101', FIN201: 'ACC101', MKT301: 'MKT201',
    FIN301: 'FIN201', BUS401: 'MGT101',
    CHM201: 'CHM101', PHR201: 'BIO101', PHR202: 'PHR101', PHR301: 'PHR202',
    PHR302: 'PHR201', PHR401: 'PHR302'
  };

  var FIRST_NAMES = ['أحمد', 'محمد', 'مصطفى', 'يوسف', 'عمر', 'كريم', 'زياد', 'مروان', 'حسن', 'إبراهيم',
    'مريم', 'سارة', 'نور', 'هبة', 'ياسمين', 'دينا', 'أمنية', 'فاطمة', 'رنا', 'سلمى',
    'خالد', 'طارق', 'عمرو', 'شريف', 'وليد', 'هاني', 'أيمن', 'سيف', 'عادل', 'منى',
    'نادية', 'ريم', 'شيماء', 'إسراء', 'آية', 'مايا', 'جنى', 'لمى', 'حنين', 'بسنت'];

  var FAMILY_NAMES = ['عبد الله', 'السيد', 'حسين', 'الشريف', 'فؤاد', 'رمضان', 'النجار', 'منصور', 'عبد الرحمن',
    'الطحاوي', 'سليمان', 'الشناوي', 'زكي', 'عوض', 'الشامي', 'الجندي', 'بدوي', 'الفقي', 'نصار',
    'الزيات', 'سالم', 'قنديل', 'مرسي', 'عبد العزيز', 'الشاذلي', 'حجازي', 'درويش', 'عبد الحميد',
    'الغزالي', 'السقا', 'الليثي', 'بركات', 'صقر', 'الديب', 'عرفة', 'الحلواني', 'شلبي', 'عبد المقصود'];

  var STAFF_NAMES = {
    ENG: { doctors: ['د. هالة الشاذلي', 'د. عمرو الحلواني'], tas: ['م. طارق منصور', 'م. نهى صقر'] },
    CS: { doctors: ['د. محمد الشناوي', 'د. رانيا عبد الحميد'], tas: ['م. كريم الفقي', 'م. مريم السقا'] },
    BUS: { doctors: ['د. سامي بركات', 'د. منى الجندي'], tas: ['م. يوسف عرفة', 'م. دينا الليثي'] },
    PHR: { doctors: ['د. إيمان الغزالي', 'د. شريف نصار'], tas: ['م. حسن الديب', 'م. رنا حجازي'] }
  };

  /* ---------------------------- أدوات مساعدة ---------------------------- */

  function hash(str) {
    var h = 2166136261;
    for (var i = 0; i < str.length; i++) {
      h ^= str.charCodeAt(i);
      h = Math.imul(h, 16777619);
    }
    return h >>> 0;
  }

  function pick(list, n) { return list[n % list.length]; }

  function pad(n, len) {
    var s = String(n);
    while (s.length < len) s = '0' + s;
    return s;
  }

  /* درجة افتراضية ثابتة لأي (طالب، مكوّن) — نفس القيمة كل مرة */
  var scoreOverrides = {};
  function scoreFor(studentId, componentId, maxScore) {
    var key = studentId + ':' + componentId;
    if (Object.prototype.hasOwnProperty.call(scoreOverrides, key)) return scoreOverrides[key];
    var pct = 52 + (hash(key) % 46);           /* 52% .. 97% */
    return Math.round(maxScore * pct) / 100;
  }
  function setScore(studentId, componentId, value) {
    scoreOverrides[studentId + ':' + componentId] = Number(value);
  }

  function gradePoint(percent) {
    if (percent >= 90) return { letter: 'A', points: 4.0 };
    if (percent >= 85) return { letter: 'A-', points: 3.7 };
    if (percent >= 80) return { letter: 'B+', points: 3.3 };
    if (percent >= 75) return { letter: 'B', points: 3.0 };
    if (percent >= 70) return { letter: 'C+', points: 2.7 };
    if (percent >= 65) return { letter: 'C', points: 2.3 };
    if (percent >= 60) return { letter: 'D', points: 2.0 };
    return { letter: 'F', points: 0 };
  }

  /* ------------------------------ البناء ------------------------------ */

  var cache = null;

  function build() {
    var db = {
      faculties: [], levels: [], courses: [], lectures: [], sections: [], users: [],
      students: [], staff: [], enrollments: [], attendance: [], rooms: [], messages: [],
      semester: SEMESTER, studentsPerLevel: STUDENTS_PER_LEVEL
    };

    var courseId = 0, lectureId = 0, sectionId = 0, userId = 0, enrollId = 0, msgId = 0;

    /* الإدارة */
    var admin = {
      id: ++userId, username: 'admin', fullName: 'إدارة النظام',
      role: 'Admin', email: 'admin@oust.edu.eg', facultyId: null, levelId: null,
      password: SHARED_PASSWORD, mustChangePassword: false, active: true, code: 'ADMIN-01'
    };
    db.users.push(admin);
    db.admin = admin;

    FACULTIES.forEach(function (f) {
      var fac = {
        id: f.id, code: f.code, nameAr: f.nameAr, nameEn: f.nameEn, icon: f.icon,
        levels: [], studentCount: 0, courseCount: 0
      };

      /* الهيئة المعاونة */
      var names = STAFF_NAMES[f.code];

      // 5 دكاترة و10 معيدين لكل كلية — نفس أعداد ملف البيانات في الباك إند.
      var doctorsTarget = 5, tasTarget = 10;
      while (names.doctors.length < doctorsTarget) {
        var di = names.doctors.length;
        var dseed = hash(f.code + '-DR-' + di);
        names.doctors.push('د. ' + pick(FIRST_NAMES, dseed) + ' ' + pick(FAMILY_NAMES, dseed >>> 7));
      }
      while (names.tas.length < tasTarget) {
        var ti = names.tas.length;
        var tseed = hash(f.code + '-TA-' + ti);
        names.tas.push('م. ' + pick(FIRST_NAMES, tseed) + ' ' + pick(FAMILY_NAMES, tseed >>> 7));
      }

      var doctors = [], tas = [];
      names.doctors.forEach(function (name, i) {
        var d = {
          id: ++userId, username: 'DR-' + f.code + '-' + pad(i + 1, 2), fullName: name,
          role: 'Doctor', email: ('dr.' + f.code.toLowerCase() + (i + 1) + '@oust.edu.eg'),
          facultyId: f.id, levelId: null, password: SHARED_PASSWORD,
          mustChangePassword: false, active: true, code: 'DR-' + f.code + '-' + pad(i + 1, 2)
        };
        db.users.push(d); db.staff.push(d); doctors.push(d);
      });
      names.tas.forEach(function (name, i) {
        var t = {
          id: ++userId, username: 'TA-' + f.code + '-' + pad(i + 1, 2), fullName: name,
          role: 'Ta', email: ('ta.' + f.code.toLowerCase() + (i + 1) + '@oust.edu.eg'),
          facultyId: f.id, levelId: null, password: SHARED_PASSWORD,
          mustChangePassword: false, active: true, code: 'TA-' + f.code + '-' + pad(i + 1, 2)
        };
        db.users.push(t); db.staff.push(t); tas.push(t);
      });

      /* الفرق */
      for (var lv = 1; lv <= 4; lv++) {
        var level = {
          id: f.id * 100 + lv, number: lv, facultyId: f.id,
          nameAr: LEVEL_NAMES[lv - 1],
          nameEn: 'Level ' + lv,
          code: f.code + '-' + lv,
          studentCount: STUDENTS_PER_LEVEL
        };
        fac.levels.push(level);
        db.levels.push(level);

        /* الطلاب */
        for (var s = 1; s <= STUDENTS_PER_LEVEL; s++) {
          var code = f.code + '-' + lv + '-' + pad(s, 4);
          var seed = hash(code);
          var fullName = pick(FIRST_NAMES, seed) + ' ' + pick(FAMILY_NAMES, seed >>> 5) + ' ' + pick(FAMILY_NAMES, seed >>> 11);
          var st = {
            id: ++userId, username: code, code: code, fullName: fullName,
            role: 'Student', email: f.code.toLowerCase() + code.split('-')[1] + code.split('-')[2] + '@student.oust.edu.eg',
            facultyId: f.id, levelId: level.id, levelNumber: lv,
            password: tempPasswordFor(code), mustChangePassword: false, active: true,
            gpa: Math.round((1.9 + (seed % 220) / 100) * 100) / 100
          };
          db.users.push(st); db.students.push(st);
          fac.studentCount++;
        }

        /* المقررات و Sections */
        var list = (CATALOG[f.code] && CATALOG[f.code][lv]) || [];
        list.forEach(function (row, idx) {
          var cid = ++courseId;
          var topics = row[3].split('|');
          var course = {
            id: cid, code: row[0], nameAr: row[1], nameEn: row[0], creditHours: row[2],
            facultyId: f.id, levelNumber: lv, levelId: level.id,
            description: 'يغطي المقرر: ' + topics.join('، ') + '.',
            topics: topics, prerequisiteCode: PREREQ[row[0]] || null,
            components: [
              { id: cid * 10 + 1, name: 'الكويزات وأعمال السنة', weight: 10, maxScore: 10 },
              { id: cid * 10 + 2, name: 'العملي / المشروع', weight: 10, maxScore: 10 },
              { id: cid * 10 + 3, name: 'الميدتيرم', weight: 20, maxScore: 20 },
              { id: cid * 10 + 4, name: 'الامتحان النهائي', weight: 60, maxScore: 60 }
            ]
          };
          fac.courseCount++;
          db.courses.push(course);

          /* محاضرة لكل مادة (الدكتور المسؤول) + Sections تابعين ليها (معيد لكل Section)،
             بنفس شكل ملف البيانات في الباك إند: دكتور ← محاضرة ← سكاشن ← تسجيلات. */
          /* جدول من غير تعارض: محاضرات الفرقة في نفس التوقيت (slot رقم الفرقة) على 5 أيام
             مختلفة، والسكاشن في توقيت تاني خالص — فمفيش طالب عنده حاجتين في نفس الوقت. */
          var gi = fac.courseCount - 1;                    /* ترتيب المقرر داخل الكلية */
          var doc = doctors[idx % doctors.length];
          var lecSlot = SLOTS[(lv - 1) % SLOTS.length];
          var lecture = {
            id: ++lectureId, courseId: cid, courseCode: course.code, courseName: course.nameAr,
            facultyId: f.id, levelNumber: lv, doctorId: doc.id, doctorName: doc.fullName,
            day: DAYS[idx % DAYS.length], startTime: lecSlot[0], endTime: lecSlot[1],
            room: 'مدرج ' + f.code + '-' + (100 + idx), creditHours: course.creditHours
          };
          db.lectures.push(lecture);

          var secs = [];
          for (var k = 0; k < 2; k++) {
            var slot = SLOTS[(lv + k) % SLOTS.length];
            var day = DAYS[(idx + k) % DAYS.length];
            var ta = tas[(lv * 5 + idx * 2 + k) % tas.length];
            var sec = {
              id: ++sectionId, lectureId: lecture.id, courseId: cid,
              courseCode: course.code, courseName: course.nameAr,
              facultyId: f.id, levelNumber: lv,
              doctorId: doc.id, doctorName: doc.fullName,
              taId: ta.id, taName: ta.fullName,
              day: day, startTime: slot[0], endTime: slot[1],
              room: 'قاعة ' + f.code + '-' + (100 + gi * 10 + k), capacity: 240,
              name: course.code + ' — Section ' + (k + 1)
            };
            db.sections.push(sec);
            secs.push(sec);
          }

          /* الطلاب بينقسموا على Sectionين بالتساوي، بدل ما Section ياخد الكل والتاني يفضل فاضي */
          var studentsOfLevel = db.students.filter(function (x) { return x.levelId === level.id; });
          studentsOfLevel.forEach(function (stu, i) {
            var target = secs[i % secs.length];
            db.enrollments.push({
              id: ++enrollId, studentId: stu.id, studentCode: stu.code,
              sectionId: target.id, courseId: cid, courseCode: course.code,
              semester: SEMESTER, status: 'مُسجَّل'
            });
          });
        });
      }

      /* رومات الشات: روم الكلية + روم كل فرقة */
      var facultyRoom = {
        id: ++msgId, name: f.nameAr + ' — روم الكلية', type: 'faculty',
        facultyId: f.id, levelId: null, facultyCode: f.code,
        description: 'روم عام لكل طلاب وهيئة تدريس ' + f.nameAr
      };
      db.rooms.push(facultyRoom);
      db.messages.push({
        id: ++msgId, roomId: facultyRoom.id, senderId: doctors[0].id, senderName: doctors[0].fullName,
        senderRole: 'Doctor', body: 'أهلاً بكم في روم ' + f.nameAr + '. أي استفسار عن الجداول أو الدرجات اكتبوه هنا.',
        sentAt: '2026-12-10T10:15:00'
      });
      db.messages.push({
        id: ++msgId, roomId: facultyRoom.id, senderId: tas[0].id, senderName: tas[0].fullName,
        senderRole: 'Ta', body: 'سيتم نشر مواعيد Sections الإضافية قبل نهاية الأسبوع.',
        sentAt: '2026-12-10T12:40:00'
      });

      for (var lv2 = 1; lv2 <= 4; lv2++) {
        var lvl = fac.levels[lv2 - 1];
        var room = {
          id: ++msgId, name: lvl.nameAr + ' — ' + f.nameAr, type: 'level',
          facultyId: f.id, levelId: lvl.id, facultyCode: f.code,
          description: 'روم ' + lvl.nameAr + ' — ' + f.nameAr
        };
        db.rooms.push(room);
        db.messages.push({
          id: ++msgId, roomId: room.id, senderId: tas[0].id, senderName: tas[0].fullName,
          senderRole: 'Ta', body: 'مرحباً ' + lvl.nameAr + '، الجدول الدراسي متاح في صفحة الجدول.',
          sentAt: '2026-12-09T09:05:00'
        });
      }
    });

    /* ترتيب الكليات */
    db.faculties = [];
    FACULTIES.forEach(function (f) {
      var levels = db.levels.filter(function (l) { return l.facultyId === f.id; });
      db.faculties.push({
        id: f.id, code: f.code, nameAr: f.nameAr, nameEn: f.nameEn, icon: f.icon,
        levels: levels,
        studentCount: db.students.filter(function (s) { return s.facultyId === f.id; }).length,
        courseCount: db.courses.filter(function (c) { return c.facultyId === f.id; }).length,
        staffCount: db.staff.filter(function (s) { return s.facultyId === f.id; }).length
      });
    });

    return db;
  }

  /* ------------------------------------------------------------------
     الحفظ المحلي: وضع الديمو كان بيبني البيانات في الذاكرة كل مرة، فأي حساب
     بيتضاف أو كلمة مرور بتتغير كانت بتضيع مع أول تحديث للصفحة.
     هنا بنحفظ التغييرات بس (مش الـ7,200 حساب) ونعيد تطبيقها بعد البناء.
     ------------------------------------------------------------------ */
  var DELTA_KEY = 'oust.demo.delta.v1';

  function readDelta() {
    try {
      var raw = JSON.parse(localStorage.getItem(DELTA_KEY) || '{}');
      return {
        created: Array.isArray(raw.created) ? raw.created : [],
        deleted: Array.isArray(raw.deleted) ? raw.deleted : [],
        passwords: raw.passwords && typeof raw.passwords === 'object' ? raw.passwords : {},
        grades: raw.grades && typeof raw.grades === 'object' ? raw.grades : {},
        messages: Array.isArray(raw.messages) ? raw.messages : [],
        attendance: Array.isArray(raw.attendance) ? raw.attendance : []
      };
    } catch (e) {
      return { created: [], deleted: [], passwords: {}, grades: {}, messages: [], attendance: [] };
    }
  }

  function writeDelta(delta) {
    try { localStorage.setItem(DELTA_KEY, JSON.stringify(delta)); } catch (e) { /* التخزين مقفول */ }
  }

  function applyDelta(db) {
    var delta = readDelta();

    delta.deleted.forEach(function (id) {
      db.users = db.users.filter(function (u) { return u.id !== id; });
      db.students = db.students.filter(function (u) { return u.id !== id; });
      db.staff = db.staff.filter(function (u) { return u.id !== id; });
    });

    delta.created.forEach(function (user) {
      if (db.users.some(function (u) { return u.username === user.username; })) return;
      db.users.push(user);
      if (user.role === 'Student') db.students.push(user);
      else db.staff.push(user);
    });

    // الرسائل اللي اتكتبت في الديمو بترجع بعد إعادة التحميل — قبل كده كانت بتضيع
    // فتظهر كأن الإرسال مش شغال.
    // غياب اتسجّل من الدكتور/المعيد في وضع الديمو — بيرجع بعد إعادة التحميل
    (delta.attendance || []).forEach(function (rec) {
      var exists = db.attendance.some(function (a) {
        return a.studentId === rec.studentId && a.sectionId === rec.sectionId &&
          a.kind === rec.kind && a.sessionDate === rec.sessionDate;
      });
      if (!exists) db.attendance.push(rec);
    });

    (delta.messages || []).forEach(function (message) {
      var exists = db.messages.some(function (m) {
        return m.roomId === message.roomId && m.body === message.body && m.sentAt === message.sentAt;
      });
      if (!exists) { message.local = true; db.messages.push(message); }
    });

    Object.keys(delta.passwords).forEach(function (id) {
      db.users.forEach(function (u) { if (String(u.id) === String(id)) u.password = delta.passwords[id]; });
    });

    db.__delta = delta;
    return db;
  }

  /// بتحفظ التغييرات اللي حصلت في وضع الديمو (حسابات جديدة، حذف، كلمات مرور، رسائل).
  function save(db) {
    var delta = (db && db.__delta) || readDelta();

    delta.created = (db ? db.users.filter(function (u) { return u.created; }) : []);
    delta.deleted = (db && db.deletedIds) ? db.deletedIds.slice() : delta.deleted;
    delta.passwords = delta.passwords || {};
    (db ? db.users : []).forEach(function (u) {
      if (u.password && u.passwordChanged) delta.passwords[u.id] = u.password;
    });
    delta.messages = (db ? db.messages.filter(function (m) { return m.local; }) : delta.messages);
    delta.attendance = (db && db.attendance) ? db.attendance.slice() : (delta.attendance || []);

    if (db) db.__delta = delta;
    writeDelta(delta);
  }

  function get() {
    if (!cache) cache = applyDelta(build());
    return cache;
  }

  global.DemoData = {
    get: get,
    FACULTIES: FACULTIES,
    LEVEL_NAMES: LEVEL_NAMES,
    DAYS: DAYS,
    SLOTS: SLOTS,
    DEFAULT_PASSWORD: DEFAULT_PASSWORD,
    tempPasswordFor: tempPasswordFor,
    SEMESTER: SEMESTER,
    STUDENTS_PER_LEVEL: STUDENTS_PER_LEVEL,
    scoreFor: scoreFor,
    setScore: setScore,
    save: save,
    readDelta: readDelta,
    gradePoint: gradePoint,
    hash: hash
  };
})(window);
