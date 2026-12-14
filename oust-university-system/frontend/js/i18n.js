/*
  الترجمة: عربي (الافتراضي) وإنجليزي.
  المفتاح هو النص العربي نفسه، فلو نص اتنسى ترجمته بيبان عربي — والاختبار
  tests/frontend_i18n.js بيمسك أي مفتاح ناقص قبل النشر.
  في الإنجليزي الاتجاه LTR، وفي العربي RTL.
*/
(function (global) {
  var EN = {
    'إدارة النظام': 'System admin',
    'طالب': 'Student',
    'دكتور': 'Doctor',
    'معيد': 'Teaching assistant',
    'إغلاق"': 'Close"',
    'لوحة التحكم': 'Dashboard',
    'موادي': 'My courses',
    'الجدول الدراسي': 'Timetable',
    'جدول الامتحانات': 'Exam schedule',
    'درجاتي': 'My grades',
    'المستشار الذكي': 'Advisor',
    'الحضور والغياب': 'Attendance',
    'شات الطلاب': 'Student chat',
    'حسابي': 'My account',
    'مقرراتي': 'My courses',
    'رصد الدرجات': 'Grade entry',
    'حضور المحاضرات': 'Lecture attendance',
    'رومات الكلية': 'Faculty rooms',
    'المقررات': 'Courses',
    'رصد درجات': 'Section grades',
    'حضور': 'Attendance',
    'الكليات والفرق': 'Faculties & levels',
    'إدارة الحسابات': 'Accounts',
    'الامتحانات': 'Exams',
    'الرومات': 'Rooms',
    'نظرة سريعة على حالتك في النظام': 'A quick look at where you stand',
    'المقررات الدراسية ومكوّنات الدرجات': 'Courses and grade components',
    'مواعيد المحاضرات و': 'Lecture and',
    'مواعيد الامتحانات الرسمية': 'Official exam times',
    'الدرجات': 'Grades',
    'تفصيل الدرجات ومكوّنات كل مقرر': 'Grade breakdown per course',
    'شرح المواضيع واختيار المواد ومراجعة الجدول': 'Explanations, course choices and timetable checks',
    'الشات': 'Chat',
    'رومات الكلية والفرقة': 'Faculty and level rooms',
    'إنشاء وحذف حسابات الطلاب والهيئة المعاونة': 'Create and remove student and staff accounts',
    'هيكل الجامعة وإدارة كلمات المرور': 'University structure and password management',
    'نسبتك في كل مقرر مقابل الحد الأدنى 75%': 'Your attendance per course against the 75% minimum',
    'سجّل حضور وغياب طلبة محاضراتك أو': 'Record attendance for your lectures or',
    'بياناتك وكلمة المرور': 'Your details and password',
    'جارٍ التحميل': 'Loading',
    'اتصال': 'Connection',
    'متصل بالخادم': 'Connected to server',
    'وضع العرض التجريبي': 'Demo mode',
    'بيانات تجريبية': 'Demo data',
    'جارٍ الدخول': 'Signing in',
    'تعذّر الدخول.': 'Could not sign in.',
    'دخول': 'Sign in',
    'لازم تغيّر كلمة المرور': 'You need to change your password',
    'تغيير كلمة المرور': 'Change password',
    'كلمة المرور اللي بتستخدمها موحّدة لكل فرقة، فمحدش يعرفها غيرك. اختر كلمة مرور خاصة بيك دلوقتي.': 'Your password is shared across the whole level, so other people know it. Set your own password now.',
    'كلمة المرور الحالية': 'Current password',
    'كلمة المرور الجديدة (8 حروف على الأقل)': 'New password (at least 8 characters)',
    'تأكيد كلمة المرور': 'Confirm password',
    'إلغاء': 'Cancel',
    'حفظ': 'Save',
    'كلمة المرور الجديدة لازم 8 حروف على الأقل.': 'The new password must be at least 8 characters.',
    'التأكيد غير مطابق.': 'The confirmation does not match.',
    'تم تغيير كلمة المرور.': 'Password changed.',
    'تعذّر التغيير.': 'Could not change it.',
    'هذه الصفحة غير متاحة لحسابك.': 'This page is not available for your account.',
    'هذه الصفحة ليست من صلاحياتك': 'This page is not in your permissions',
    'الشاشة دي متاحة لدور تاني. ارجع للوحة التحكم.': 'This screen belongs to another role. Go back to the dashboard.',
    'تعذّر تحميل الصفحة:': 'Could not load the page:',
    'لا توجد عناصر لعرضها.': 'Nothing to show.',
    'حالة النظام': 'System status',
    'الفرق': 'Levels',
    'مسجّلة': 'registered',
    'التسجيلات': 'Enrollments',
    'رسالة': 'messages',
    'لا توجد مقررات مسجّلة': 'No registered courses',
    'راجع شؤون الطلاب للتسجيل.': 'Check with student affairs about registration.',
    'ساعات': 'credit hours',
    'الدكتور': 'Doctor',
    'الموعد': 'Time',
    'القاعة': 'Room',
    'المقررات (': 'Courses (',
    'الكود': 'Code',
    'المقرر': 'Course',
    'الساعات': 'Hours',
    'الفرقة': 'Level',
    'المتطلب السابق': 'Prerequisite',
    'لا توجد مواعيد': 'No times',
    'الأحد': 'Sunday',
    'الاثنين': 'Monday',
    'الثلاثاء': 'Tuesday',
    'الأربعاء': 'Wednesday',
    'الخميس': 'Thursday',
    'محاضرة': 'Lecture',
    'تعارض في الجدول:': 'Timetable clash:',
    'مع': 'with',
    'موعد': 'time',
    'لا توجد درجات مسجّلة': 'No grades recorded',
    'المتوسط': 'Average',
    'تقدير': 'Grade',
    'عدد المقررات': 'Courses',
    'ساعة معتمدة': 'credit hours',
    'أعلى مقرر': 'Best course',
    'تفصيل الدرجات': 'Grade breakdown',
    'طباعة /': 'Print /',
    'الكويزات': 'Quizzes',
    'العملي': 'Practical',
    'الميدتيرم': 'Midterm',
    'النهائي': 'Final',
    'المجموع': 'Total',
    'التقدير': 'Grade',
    'لا توجد': 'No',
    'مسندة إليك': 'assigned to you',
    'كل الكليات': 'All faculties',
    'قاعة': 'Room',
    'الكلية:': 'Faculty:',
    'المحاضرة /': 'Lecture /',
    'في هذه الكلية': 'in this faculty',
    'اختار كلية تانية أو «كل الكليات».': 'Pick another faculty or "All faculties".',
    'طباعة كشف': 'Print roster',
    'الدرجة بتتحفظ تلقائيًا لما تكتبها وتخرج من الخانة. مجموع المكوّنات = 100%.': 'A grade is saved automatically when you type it and leave the field. Components add up to 100%.',
    'الطالب': 'Student',
    'من': 'of',
    'الدرجة لازم تكون بين 0 و': 'A grade must be between 0 and',
    'تم حفظ الدرجة.': 'Grade saved.',
    'تعذّر الحفظ.': 'Could not save.',
    'ابحث بالكود أو الاسم"': 'Search by code or name"',
    'كل الفرق': 'All levels',
    'كلية': 'Faculty',
    'بحث': 'Search',
    'حساب': 'account',
    'إضافة حساب': 'Add account',
    'الحسابات': 'Accounts',
    'صفحة': 'Page',
    'الاسم': 'Name',
    'الكلية': 'Faculty',
    'المعدل': 'GPA',
    'الحالة': 'Status',
    'إجراءات': 'Actions',
    'نشط': 'Active',
    'موقوف': 'Disabled',
    'حذف': 'Delete',
    'لا توجد نتائج مطابقة.': 'No matching results.',
    'السابق': 'Previous',
    'التالي': 'Next',
    'تأكيد حذف الحساب': 'Confirm account deletion',
    'هتحذف حساب': 'You are deleting account',
    'نهائيًا مع تسجيلاته. العملية دي مالهاش رجوع.': 'permanently, with its enrollments. This cannot be undone.',
    'حذف نهائي': 'Delete permanently',
    'تم حذف الحساب.': 'Account deleted.',
    'تعذّر الحذف.': 'Could not delete.',
    'إضافة حساب جديد': 'Add a new account',
    'الاسم الكامل': 'Full name',
    'الدور': 'Role',
    'كلمة المرور الافتراضية للطالب:': 'Default student password:',
    'وسيُطلب تغييرها أول دخول.': 'and they will be asked to change it on first sign-in.',
    'إنشاء': 'Create',
    'الاسم مطلوب.': 'Name is required.',
    'تم إنشاء الحساب:': 'Account created:',
    'تعذّر الإنشاء.': 'Could not create it.',
    'كود': 'code',
    'الطلاب': 'Students',
    'الهيئة': 'Staff',
    'كلمة المرور': 'Password',
    'إعادة تعيين': 'Reset',
    'تعذّر الاتصال بالخادم': 'Could not reach the server',
    'إعادة تعيين كلمة مرور الفرقة': 'Reset the level password',
    'هتغيّر كلمة مرور كل طلاب': 'You are changing the password of every student in',
    'طالب) لكلمة واحدة، وهيُطلب منهم تغييرها أول دخول.': 'students) to one password, and they will be asked to change it on first sign-in.',
    'كلمة المرور الجديدة': 'New password',
    'تأكيد': 'Confirm',
    'لازم 8 حروف على الأقل.': 'At least 8 characters.',
    'تم تحديث كلمة مرور': 'Password updated for',
    'حساب.': 'accounts.',
    'تعذّر التحديث.': 'Could not update.',
    'فاينل': 'Final',
    'ميدتيرم': 'Midterm',
    'عملي': 'Practical',
    'شفوي': 'Oral',
    'تسليم مشروع': 'Project delivery',
    'إدارة الامتحانات': 'Exam administration',
    'امتحاناتي': 'My exams',
    'امتحان': 'exam',
    'لم يُعلن جدول الامتحانات لمقرراتك بعد. هيظهر هنا أول ما الإدارة تنشره.': 'The exam schedule for your courses has not been published yet. It will appear here as soon as the administration publishes it.',
    'النوع': 'Type',
    'التاريخ': 'Date',
    'من - إلى': 'From - to',
    'باقي أيام': 'Days left',
    'تنبيه': 'Alert',
    'انتهى': 'Finished',
    'النهاردة': 'Today',
    'تعارض مع': 'Clashes with',
    'لم يُعلن بعد': 'Not published yet',
    'الكلية ثم الفرقة ثم الترم — والتحقق بيحصل وقت الإدخال': 'Faculty, then level, then semester — checks run on entry',
    'الترم الأول': 'First semester',
    'الترم الثاني': 'Second semester',
    'إضافة امتحان': 'Add an exam',
    'التاريخ (يوم/شهر/سنة)': 'Date (day/month/year)',
    'إلى': 'To',
    'إضافة': 'Add',
    'القاعات': 'Rooms',
    'الجدول المسجّل': 'Registered schedule',
    'لا توجد قاعة متاحة.': 'No room available.',
    'القاعات المتاحة:': 'Available rooms:',
    'لا توجد مقررات لهذه الفرقة': 'No courses for this level',
    'اختر الكلية والفرقة.': 'Choose the faculty and level.',
    'مفيش امتحانات مسجّلة للفرقة دي في الترم ده.': 'No exams registered for this level in this semester.',
    'حذف الامتحان ده؟': 'Delete this exam?',
    'تم حذف الامتحان': 'Exam deleted',
    'تعذّر الحذف': 'Could not delete it',
    'تمت إضافة الامتحان': 'Exam added',
    'تعذّرت الإضافة.': 'Could not add it.',
    'لا توجد رومات متاحة': 'No rooms available',
    'الرومات (': 'Rooms (',
    'لا توجد رسائل': 'No messages',
    'روم كلية': 'Faculty room',
    'روم فرقة': 'Level room',
    'جارٍ تحميل الرسائل': 'Loading messages',
    'اكتب رسالتك': 'Write your message',
    'إرسال': 'Send',
    'لا توجد رسائل. ابدأ المحادثة.': 'No messages yet. Start the conversation.',
    'تعذّر تحميل الرسائل': 'Could not load the messages',
    'تعذّر الإرسال.': 'Could not send.',
    'أهلاً': 'Hello',
    'أنا مستشارك الدراسي. اسألني عن أي موضوع في مقرراتك، أو خليني أقترح عليك مواد الترم الجاي، أو أراجع جدولك.': "I am your academic advisor. Ask me about any topic in your courses, let me suggest next semester's courses, or check your timetable.",
    'اشرحلي المكدس والطابور': 'Explain stacks and queues',
    'اقترح مواد الترم الجاي': "Suggest next semester's courses",
    'في تعارض في جدولي؟': 'Is there a clash in my timetable?',
    'إزاي أحسّن معدلي؟': 'How can I improve my GPA?',
    'اكتب سؤالك': 'Write your question',
    'مثال: اشرحلي التطبيع في قواعد البيانات"': 'e.g. explain normalisation in databases"',
    'المستشار بيشتغل إزاي؟': 'How does the advisor work?',
    'المستشار بيقرأ مقررات فرقتك ومحاورها، ودرجاتك، وجدولك، وبعدها يبني إجابته. شغال من غير أي مفتاح خارجي؛ ولو الأدمن ضبط مفتاح مزوّد خارجي في الباك إند بيستخدمه تلقائيًا.': "The advisor reads your level's courses and their topics, your grades and your timetable, then builds its answer. It runs without any external key; if an admin configures an external provider key on the backend it uses it automatically.",
    'شرح المواضيع من محاور المقرر': 'Explain topics from the course outline',
    'اقتراح مواد بمراعاة المتطلبات السابقة': 'Suggest courses that respect prerequisites',
    'كشف تعارض الجدول واقتراح حل': 'Detect timetable clashes and suggest a fix',
    'تحليل الدرجات وخطة مذاكرة': 'Grade analysis and a study plan',
    'حصل خطأ:': 'Something went wrong:',
    'تعذّر الاتصال.': 'Could not connect.',
    'منتظم': 'Regular',
    'مقبول': 'Acceptable',
    'تحت الحد': 'Below the minimum',
    'معرض للحرمان': 'At risk of being barred',
    'نسب الحضور': 'Attendance rates',
    'الحد الأدنى': 'Minimum',
    'عندك': 'You have',
    'مقرر تحت الحد الأدنى. راجع شؤون الطلاب.': 'course(s) below the minimum. Check with student affairs.',
    'غياب المحاضرة': 'Lecture absences',
    'النسبة': 'Rate',
    'غياب': 'Absence',
    'نسبة الحضور': 'Attendance rate',
    'نسبة الغياب': 'Absence rate',
    'لا توجد بيانات.': 'No data.',
    'الحضور بيتسجل من الدكتور (محاضرة) والمعيد (': 'Attendance is recorded by the doctor (lecture) and the teaching assistant (',
    'الطالب بيشوف النسبة بس.': 'Students only see the rate.',
    'محاضرات': 'lectures',
    'مسندة إليك.': 'assigned to you.',
    'كشف الحضور': 'Attendance sheet',
    'اختار': 'Choose',
    'غائب': 'Absent',
    'حاضر': 'Present',
    'غياب بعذر': 'Excused absence',
    'الكل حاضر': 'Everyone present',
    'الكل غائب': 'Everyone absent',
    'تغيير لسه ما اتحفظش': 'unsaved change(s)',
    'حفظ التغييرات': 'Save changes',
    'يمسح كل العلامات اللي لسه ما اتحفظتش ويرجّع الكشف زي ما كان"': 'clears every unsaved mark and restores the sheet as it was"',
    'مسح الكل': 'Clear all',
    'الزر الجماعي بيعلّم الكل، ولسه بيتحفظ لحد ما تدوس حفظ.': 'The bulk button marks everyone; nothing is saved until you press save.',
    'غياب محاضرة': 'Lecture absences',
    'حالة اليوم': 'Today',
    'حالة الحضور': 'Attendance',
    'غياب / حضور': 'Absent / present',
    'تم تسجيل الغياب': 'Absence recorded',
    'تم تسجيل الحضور': 'Attendance recorded',
    'تعذّر تسجيل الحضور والغياب': 'Could not record attendance',
    'تم حفظ': 'Saved',
    'تعذّر حفظ الحضور': 'Could not save attendance',
    'اتمسحت العلامات اللي لسه ما اتحفظتش. الكشف زي ما كان.': 'Unsaved marks were cleared. The sheet is as it was.',
    'بياناتي': 'My details',
    'البريد': 'Email',
    'وضع التشغيل الحالي:': 'Running mode:',
    'بيانات تجريبية محلية': 'Local demo data',
    'متصل بخادم': 'Connected to server',
    'كلمة المرور الموحّدة للفرقة معروفة لأكتر من طالب، فغيّرها لكلمة خاصة بيك.': 'The shared level password is known to more than one student, so set your own.',
    'اكتب الرقم الجامعي وكلمة المرور.': 'Enter your university ID and password.',
    'نظام إدارة الجامعة': 'University management system',
    'جامعة العبور للعلوم والتكنولوجيا — OUST': 'Obour University for Science and Technology — OUST',
    'الرقم الجامعي / اسم المستخدم': 'University ID / username',
    'CS-1-0001 أو admin': 'CS-1-0001 or admin',
    'حسابات للتجربة (وضع العرض بدون خادم)': 'Demo accounts (offline demo mode)',
    'أدمن — admin': 'Admin — admin',
    'دكتور — DR-CS-01': 'Doctor — DR-CS-01',
    'معيد — TA-CS-01': 'Teaching assistant — TA-CS-01',
    'طالب — CS-1-0001': 'Student — CS-1-0001',
    'كل الحسابات (طلبة ومعيدين ودكاترة وأدمن) بتفتح بكلمة مرور واحدة: {pass} — للتجربة فقط، ولازم تتغيّر قبل أي استخدام حقيقي.': 'All accounts (students, teaching assistants, doctors and admin) open with one password: {pass} — for testing only, and it must be changed before any real use.',
    'جارٍ التحميل…': 'Loading…',
    'التنقل الرئيسي': 'Main navigation',
    'جامعة العبور للعلوم والتكنولوجيا': 'Obour University for Science and Technology',
    'القائمة': 'Menu',
    'خروج': 'Sign out',
    'تم تغيير اللغة': 'Language changed',
    'تعذّر تغيير اللغة': 'Could not change the language',
    'لغة الواجهة': 'Interface language',
    'العربية': 'Arabic',
    'الإنجليزية': 'English',
    'اللغة بتتحفظ مع حسابك، والواجهة بتتغيّر على طول.': 'The language is saved with your account and the interface changes right away.',
    'رصد درجات السكشنات': 'Section grades',
    'حضور السكشنات': 'Section attendance',
    'مواعيد المحاضرات والسكشنات': 'Lecture and section times',
    'سجّل حضور وغياب طلبة محاضراتك أو السكشنات': 'Record attendance for your lectures or sections',
    'المحاضرة / السكشن:': 'Lecture / section:',
    'غياب السكشنات': 'Section absences',
    'اختار سكشن.': 'Choose a section.',
    'سكشن': 'Section',
    'سكشنات': 'Sections',
    'الحضور بيتسجل من الدكتور (محاضرة) والمعيد (السكشن).': 'Attendance is recorded by the doctor (lecture) and the teaching assistant (section).',
    'جامعة العبور للعلوم والتكنولوجيا | نظام إدارة الجامعة': 'Obour University for Science and Technology | University Management System',
    'نظام إدارة الجامعة': 'University Management System',
    'الامتحان النهائي': 'Final exam',
    'الكويزات وأعمال السنة (10%)': 'Quizzes & coursework (10%)'
  };

  var lang = 'ar';

  function t(key, params) {
    var out = (lang === 'en' && EN[key]) ? EN[key] : key;
    if (params) {
      out = out.replace(/\{(\w+)\}/g, function (m, k) {
        return params[k] === undefined || params[k] === null ? m : params[k];
      });
    }
    return out;
  }

  function setLang(next) {
    lang = (next === 'en') ? 'en' : 'ar';
    var html = document.documentElement;
    html.setAttribute('lang', lang);
    html.setAttribute('dir', lang === 'en' ? 'ltr' : 'rtl');
    applyDom();
    if (lang === 'en' && typeof localizeTree === 'function') localizeTree(document.body);
  }

  function getLang() { return lang; }
  function isEn() { return lang === 'en'; }

  /* العناصر اللي في index.html ومكتوب عليها data-i18n بتتترجم هنا. */
  function applyDom() {
    var aria = document.querySelectorAll('[data-i18n-aria]');
    for (var a = 0; a < aria.length; a++) {
      aria[a].setAttribute('aria-label', t(aria[a].getAttribute('data-i18n-aria')));
    }
    var nodes = document.querySelectorAll('[data-i18n]');
    for (var i = 0; i < nodes.length; i++) {
      var key = nodes[i].getAttribute('data-i18n');
      var value = t(key);
      if (nodes[i].tagName === 'INPUT' || nodes[i].tagName === 'TEXTAREA') {
        nodes[i].setAttribute('placeholder', value);
      } else {
        nodes[i].textContent = value;
      }
    }
  }


  /* ======================= ترجمة بيانات الخادم =======================
     الخادم بيرجّع أسماء كليات ومواد وأيام ومسمّيات إحصاءات بالعربي. في الوضع
     الإنجليزي لازم الصفحة تطلع من غير حرف عربي واحد، فبنترجم النصوص دي هنا:
     قاموس للمسمّيات المعروفة، وقواعد للأجزاء المتغيّرة (اسم اليوم، رقم المحاضرة،
     الفرقة، الترم)، وأسماء الأشخاص بتتكتب بالحروف اللاتينية من قاموس أجزاء الأسماء.
     اللي مبيتلاقاش في القاموس بيتسجّل في auditList عشان يبان في اختبار الواجهة. */
  var DATA = {
    'الكليات': 'Faculties',
    'الطلاب': 'Students',
    'الهيئة': 'Staff',
    'المقررات': 'Courses',
    'كلية الهندسة': 'Faculty of Engineering',
    'كلية الحاسبات والمعلومات': 'Faculty of Computers & Information',
    'كلية الأعمال': 'Faculty of Business',
    'كلية الصيدلة': 'Faculty of Pharmacy',
    'الهندسة · الحاسبات والمعلومات · الأعمال · الصيدلة': 'Engineering · Computers & Information · Business · Pharmacy',
    '≈ 450 طالب لكل فرقة': '≈ 450 students per level',
    'توزيع الطلاب على الكليات': 'Students by faculty',
    'خريف 2026': 'Fall 2026',
    'المحاضرات المسندة': 'Assigned lectures',
    'دكتور المادة': 'Course doctor',
    'Sections المسندة': 'Assigned sections',
    'تحت محاضراتك': 'Under your lectures',
    'محاضراتك': 'Your lectures',
    'معيد Section': 'Teaching assistant',
    'عدد الطلاب': 'Students',
    'في Sections': 'in sections',
    'المقررات المسجّلة': 'Enrolled courses',
    'الترم الحالي': 'Current term',
    'الساعات المعتمدة': 'Credit hours',
    'الحد الأقصى 18 ساعة': 'Maximum 18 hours',
    'أقرب محاضرة': 'Next lecture',
    'ملاحظات': 'Notes',
    'المستشار الذكي جاهز يساعدك في شرح أي موضوع أو اختيار مواد الترم الجاي.': 'The advisor is ready to explain any topic or help you pick next term\'s courses.',
    'المتوسط الحالي': 'Current average',
    'المعدل الفصلي': 'Term GPA',
    'المعدل التراكمي': 'Cumulative GPA',
    'من 4.00 — خريف 2026': 'out of 4.00 — Fall 2026',
    'يظهر بعد إتمام أول فصل دراسي': 'Shown after your first completed term',
    'فاينل': 'Final',
    'ميدتيرم': 'Midterm',
    'شفوي': 'Oral',
    'عملي': 'Practical',
    'الكويزات وأعمال السنة': 'Quizzes & coursework',
    'العملي / المشروع': 'Lab / project',
    'الميدتيرم': 'Midterm',
    'الامتحان النهائي': 'Final exam',
    'حاضر': 'Present',
    'غايب': 'Absent',
    'بعذر': 'Excused',
    'أهلاً بكم. أي استفسار عن الجداول أو الدرجات اكتبوه هنا.': 'Welcome. Post any questions about schedules or grades here.',
    'روم عام لكل طلاب وهيئة تدريس كلية الحاسبات والمعلومات': 'General room for all students and staff of the Faculty of Computers & Information',
    'روم عام لكل طلاب وهيئة تدريس كلية الهندسة': 'General room for all students and staff of the Faculty of Engineering',
    'روم عام لكل طلاب وهيئة تدريس كلية الأعمال': 'General room for all students and staff of the Faculty of Business',
    'روم عام لكل طلاب وهيئة تدريس كلية الصيدلة': 'General room for all students and staff of the Faculty of Pharmacy',
    'لا توجد': 'No',
    'جارٍ التحميل': 'Loading',
    'لا يوجد': 'None',
    'إدارة النظام': 'System Administration',
    'لم يُعلن بعد': 'Not announced yet',
    'في Sections محاضراتك': 'in your lectures',
    'مقررات الترم': 'Term courses',
    'رومات الكلية': 'Faculty rooms',
    'متاحة للمحادثة': 'available to chat',
    'رومات الكلية متاحة للمحادثة': 'Faculty rooms are available to chat',
    'فيها تسجيل': 'with enrollments',
    'أعضاء هيئة التدريس': 'Faculty staff',
    'تسليم مشروع': 'Project submission',
    'مشروع': 'Project',
    'بحث': 'Research',
    'حضور': 'Attendance'
  };

  var DAYS = {
    'الأحد': 'Sunday', 'الإثنين': 'Monday', 'الاثنين': 'Monday', 'الثلاثاء': 'Tuesday',
    'الأربعاء': 'Wednesday', 'الخميس': 'Thursday', 'الجمعة': 'Friday', 'السبت': 'Saturday'
  };

  var LEVELS = { 'الأولى': 'First year', 'الثانية': 'Second year', 'الثالثة': 'Third year', 'الرابعة': 'Fourth year' };

  /* أجزاء الأسماء الشائعة في بيانات الجامعة (116 جزءًا بتغطي كل الأسماء المسجّلة). */
  var NAME = {
    'عبد': 'Abdel', 'الشناوي': 'El-Shenawy', 'درويش': 'Darwish', 'النجار': 'El-Naggar', 'الرحمن': 'Rahman',
    'الحلواني': 'El-Helwany', 'العزيز': 'El-Aziz', 'حسين': 'Hussein', 'بركات': 'Barakat', 'سالم': 'Salem',
    'الجندي': 'El-Gendy', 'الله': 'Allah', 'الفقي': 'El-Feky', 'الشاذلي': 'El-Shazly', 'عرفة': 'Arafa',
    'الديب': 'El-Deeb', 'السقا': 'El-Sakka', 'الشريف': 'El-Sherif', 'مرسي': 'Morsi', 'الحميد': 'El-Hamid',
    'الليثي': 'El-Leithy', 'الشامي': 'El-Shamy', 'نصار': 'Nassar', 'المقصود': 'El-Maqsoud', 'قنديل': 'Kandil',
    'زكي': 'Zaki', 'السيد': 'El-Sayed', 'صقر': 'Saqr', 'سليمان': 'Soliman', 'الزيات': 'El-Zayat',
    'الطحاوي': 'El-Tahawy', 'منصور': 'Mansour', 'عوض': 'Awad', 'رمضان': 'Ramadan', 'شلبي': 'Shalaby',
    'الغزالي': 'El-Ghazaly', 'فؤاد': 'Fouad', 'بدوي': 'Badawy', 'حجازي': 'Hegazy', 'سلمى': 'Salma',
    'أحمد': 'Ahmed', 'خالد': 'Khaled', 'محمد': 'Mohamed', 'بسنت': 'Basant', 'عمرو': 'Amr', 'طارق': 'Tarek',
    'رنا': 'Rana', 'يوسف': 'Youssef', 'دينا': 'Dina', 'فاطمة': 'Fatma', 'جنى': 'Jana', 'حنين': 'Haneen',
    'مصطفى': 'Mostafa', 'لمى': 'Lama', 'آية': 'Aya', 'هبة': 'Heba', 'مريم': 'Mariam', 'منى': 'Mona',
    'شريف': 'Sherif', 'وليد': 'Walid', 'أمنية': 'Omnia', 'نادية': 'Nadia', 'ريم': 'Reem', 'شيماء': 'Shaimaa',
    'إبراهيم': 'Ibrahim', 'حسن': 'Hassan', 'مايا': 'Maya', 'نور': 'Nour', 'عمر': 'Omar', 'هاني': 'Hany',
    'زياد': 'Ziad', 'ياسمين': 'Yasmine', 'كريم': 'Karim', 'سيف': 'Seif', 'سارة': 'Sara', 'أيمن': 'Ayman',
    'مروان': 'Marwan', 'عادل': 'Adel', 'إسراء': 'Esraa', 'م': 'Eng.', 'د': 'Dr.',
    'خفاجي': 'Khafagy', 'الفتاح': 'El-Fattah', 'الحديدي': 'El-Hadidy', 'العال': 'El-Aal', 'إيمان': 'Eman',
    'مي': 'Mai', 'نادر': 'Nader', 'نهى': 'Noha', 'ريهام': 'Reham', 'الشرقاوي': 'El-Sharkawy', 'سامح': 'Sameh',
    'هشام': 'Hesham', 'خليل': 'Khalil', 'لبنى': 'Lobna', 'باسم': 'Bassem', 'هند': 'Hind', 'أمل': 'Amal',
    'حازم': 'Hazem', 'حسنين': 'Hassanein', 'بدير': 'Bedair', 'إدارة': 'Administration', 'النظام': 'System',
    'هالة': 'Hala', 'رانيا': 'Rania', 'سامي': 'Samy', 'إسلام': 'Islam', 'نورهان': 'Nourhan', 'هدى': 'Hoda',
    'أسماء': 'Asmaa', 'رامي': 'Ramy', 'علا': 'Ola', 'محمود': 'Mahmoud', 'حسام': 'Hossam', 'غادة': 'Ghada',
    'نسرين': 'Nesrine'
  };

  /* الأسماء المركّبة اللي بتتكتب كلمة واحدة في الإنجليزي. */
  var BIGRAM = {
    'عبد الله': 'Abdullah', 'عبد الرحمن': 'Abdelrahman', 'عبد العزيز': 'Abdelaziz',
    'عبد الحميد': 'Abdelhamid', 'عبد المقصود': 'Abdelmaqsoud', 'عبد الفتاح': 'Abdelfattah',
    'عبد العال': 'Abdel-Aal', 'عبد السيد': 'Abdel-Sayed'
  };

  var LETTER = {
    'ا': 'a', 'أ': 'a', 'إ': 'e', 'آ': 'a', 'ب': 'b', 'ت': 't', 'ث': 'th', 'ج': 'g', 'ح': 'h',
    'خ': 'kh', 'د': 'd', 'ذ': 'z', 'ر': 'r', 'ز': 'z', 'س': 's', 'ش': 'sh', 'ص': 's', 'ض': 'd',
    'ط': 't', 'ظ': 'z', 'ع': 'a', 'غ': 'gh', 'ف': 'f', 'ق': 'k', 'ك': 'k', 'ل': 'l', 'م': 'm',
    'ن': 'n', 'ه': 'h', 'و': 'w', 'ي': 'y', 'ى': 'a', 'ة': 'a', 'ء': '', 'ئ': 'e', 'ؤ': 'o',
    'َ': 'a', 'ُ': 'o', 'ِ': 'e', 'ّ': '', 'ْ': '', 'ً': 'an', 'ٌ': 'on', 'ٍ': 'en'
  };

  var auditList = [];

  function hasArabic(s) { return /[\u0600-\u06FF]/.test(s); }

  function letterFallback(word) {
    var out = '';
    for (var i = 0; i < word.length; i++) out += (LETTER[word[i]] !== undefined ? LETTER[word[i]] : word[i]);
    return out ? out.charAt(0).toUpperCase() + out.slice(1) : '';
  }

  /* اسم شخص بالحروف اللاتينية: قاموس الأجزاء الأول، وبعده تحويل حرف بحرف. */
  function translitName(text) {
    var s = text;
    Object.keys(BIGRAM).forEach(function (k) { s = s.split(k).join(BIGRAM[k]); });
    var tokens = s.split(/(\s+)/);
    var out = [];
    for (var i = 0; i < tokens.length; i++) {
      var raw = tokens[i];
      if (!raw || /^\s+$/.test(raw)) { out.push(raw); continue; }
      var bare = raw.replace(/[^\u0600-\u06FF]/g, '');
      var punct = raw.replace(/[\u0600-\u06FF]/g, '');
      if (!bare) { out.push(raw); continue; }
      if (NAME[bare]) { out.push(NAME[bare] + punct); continue; }
      var guess = letterFallback(bare);
      auditList.push('name-fallback: ' + bare + ' -> ' + guess);
      out.push(guess + punct);
    }
    return out.join('');
  }

  /* نص بيانات من الخادم: قاموس، وبعده قواعد للأجزاء المتغيّرة، وإلا null. */
  function dataText(text) {
    var key = text.trim();
    if (DATA[key]) return text.replace(key, DATA[key]);
    /* نص مقطوع (معاينة رسالة مثلًا): بنلاقي المفتاح اللي بيبدأ بنفس الكلام. */
    if (key.length >= 12) {
      var keys = Object.keys(DATA);
      for (var ki = 0; ki < keys.length; ki++) {
        if (keys[ki].indexOf(key) === 0) {
          var full = DATA[keys[ki]];
          return text.replace(key, full.slice(0, Math.max(key.length, 1)) + (full.length > key.length ? '…' : ''));
        }
      }
    }
    var out = text;
    out = out.replace(/(الأحد|الإثنين|الاثنين|الثلاثاء|الأربعاء|الخميس|الجمعة|السبت)/g, function (m) { return DAYS[m] || m; });
    out = out.replace(/محاضرة\s*(\d+)/g, 'Lecture $1').replace(/سكشن\s*(\d+)/g, 'Section $1');
    out = out.replace(/الفرقة\s+(الأولى|الثانية|الثالثة|الرابعة)/g, function (m, o) { return LEVELS[o] || m; });
    out = out.replace(/خريف\s*(\d{4})/g, 'Fall $1').replace(/ربيع\s*(\d{4})/g, 'Spring $1');
    out = out.replace(/^(\s*)تقدير\s+/, '$1Grade ');
    out = out.replace(/^(\s*)من\s+(\d+(?:\.\d+)?)\s*—/, '$1out of $2 —');
    out = out.replace(/كلية\s+([\u0600-\u06FF]+(?:\s+و[\u0600-\u06FF]+)*)/g, function (m, name) {
      return DATA['كلية ' + name.trim()] || m;
    });
    out = out.replace(/—\s*روم الكلية/g, '— faculty room');
    out = out.replace(/روم الفرقة/g, 'Level room');
    out = out.replace(/(\d+)\s*طالب/g, '$1 students').replace(/(\d+)\s*ساعة/g, '$1 hours');
    out = out.replace(/(\d+)\s*دكتور/g, '$1 doctors').replace(/(\d+)\s*معيد/g, '$1 teaching assistants');
    /* «الكويزات وأعمال السنة (10%)» — المسمّى + الوزن في نفس النص */
    out = out.replace(/^(\s*)(.+?)\s*\((\d+)%\)\s*$/, function (m, pad, label, pct) {
      return DATA[label.trim()] ? pad + DATA[label.trim()] + ' (' + pct + '%)' : m;
    });
    if (!hasArabic(out)) return out;
    return null;
  }

  /* الاسم بيتميّز عن باقي النصوص: مفيش أرقام ولا لاتيني، وكلماته أجزاء أسماء معروفة. */
  function isNameLike(text) {
    var t = text.trim();
    if (!t || /\d/.test(t) || /[A-Za-z]/.test(t)) return false;
    var words = t.split(/\s+/);
    if (words.length > 6) return false;
    var known = 0;
    for (var i = 0; i < words.length; i++) {
      var w = words[i].replace(/[^\u0600-\u06FF]/g, '');
      if (!w) continue;
      if (NAME[w] || BIGRAM[words[i] + ' ' + (words[i + 1] || '')]) known++;
    }
    return known >= Math.ceil(words.length / 2);
  }

  /* نصوص مركّبة: «الاسم · الدور · الوقت» أو «الاسم: نص الرسالة». */
  function segmentText(text) {
    var m = text.match(/^(\s*)([^:·]{2,40}?)(\s*[:·]\s*)([\s\S]*)$/);
    if (!m) return null;
    var head = m[2].trim();
    var headOut = hasArabic(head) ? (isNameLike(head) ? translitName(head) : null) : head;
    if (headOut === null) return null;
    var rest = m[4];
    var restOut = hasArabic(rest) ? dataText(rest) : rest;
    if (restOut === null) return null;
    return m[1] + headOut + m[3] + restOut;
  }

  var SKIP_TAGS = { SCRIPT: 1, STYLE: 1, TEXTAREA: 1 };

  function localizeNode(node) {
    if (!node || node.nodeType !== 1) return;
    var walker = document.createTreeWalker(node, NodeFilter.SHOW_TEXT, null, false);
    var texts = [];
    while (walker.nextNode()) texts.push(walker.currentNode);
    for (var i = 0; i < texts.length; i++) {
      var tn = texts[i];
      var parent = tn.parentNode;
      if (!parent || SKIP_TAGS[parent.tagName]) continue;
      if (parent.closest && parent.closest('[data-keep-arabic]')) continue;
      if (!hasArabic(tn.nodeValue)) continue;
      var replaced = dataText(tn.nodeValue);
      if (replaced !== null) { tn.nodeValue = replaced; continue; }
      var seg = segmentText(tn.nodeValue);
      if (seg !== null) { tn.nodeValue = seg; continue; }
      if (isNameLike(tn.nodeValue)) { tn.nodeValue = translitName(tn.nodeValue); continue; }
      auditList.push('untranslated: ' + tn.nodeValue.trim().slice(0, 80));
    }
    var attrs = node.querySelectorAll ? node.querySelectorAll('[placeholder],[title],[aria-label]') : [];
    for (var a = 0; a < attrs.length; a++) {
      ['placeholder', 'title', 'aria-label'].forEach(function (name) {
        var v = attrs[a].getAttribute(name);
        if (!v || !hasArabic(v)) return;
        var r = dataText(v);
        if (r !== null) attrs[a].setAttribute(name, r);
        else if (isNameLike(v)) attrs[a].setAttribute(name, translitName(v));
      });
    }
  }

  /* بيمشي على الصفحة كلها (الهيدر والتوستات كمان) — في الوضع العربي مفيش أي تغيير. */
  function localizeTree(root) {
    if (!isEn()) return;
    var target = root || document.body;
    if (!target) return;
    localizeNode(target);
  }

  var observeTimer = null;
  function observeData() {
    if (!document.body) return;
    var obs = new MutationObserver(function (records) {
      if (!isEn()) return;
      for (var i = 0; i < records.length; i++) {
        if (records[i].addedNodes && records[i].addedNodes.length) {
          if (observeTimer) return;
          observeTimer = setTimeout(function () {
            observeTimer = null;
            localizeTree(document.body);
          }, 30);
          return;
        }
      }
    });
    obs.observe(document.body, { childList: true, subtree: true, characterData: true });
  }

  global.I18n = {
    t: t,
    setLang: setLang,
    lang: getLang,
    isEn: isEn,
    applyDom: applyDom,
    data: dataText,
    name: translitName,
    localizeTree: localizeTree,
    observeData: observeData,
    audit: function () { return auditList.slice(); },
    resetAudit: function () { auditList = []; },
    dict: EN
  };
})(window);
