/*
  الترجمة: عربي (الافتراضي) وإنجليزي.
  المفتاح هو النص العربي نفسه، فلو نص اتنسى ترجمته بيبان عربي — والاختبار
  tests/frontend_i18n.js بيمسك أي مفتاح ناقص قبل النشر.
  في الإنجليزي الاتجاه LTR، وفي العربي RTL.
*/
(function (global) {
  var EN = {
    /* التنقل */
    'لوحة التحكم': 'Dashboard',
    'الكليات والفرق': 'Faculties & levels',
    'إدارة الحسابات': 'Accounts',
    'المقررات': 'Courses',
    'مقرراتي': 'My courses',
    'موادي': 'My courses',
    'الامتحانات': 'Exams',
    'الرومات': 'Rooms',
    'حسابي': 'My account',
    'الجدول الدراسي': 'Timetable',
    'جدول الامتحانات': 'Exam schedule',
    'درجاتي': 'My grades',
    'رصد الدرجات': 'Grade entry',
    'رصد درجات Section': 'Section grades',
    'المستشار الذكي': 'Advisor',
    'الحضور والغياب': 'Attendance',
    'حضور المحاضرات': 'Lecture attendance',
    'حضور Sections': 'Section attendance',
    'شات الطلاب': 'Student chat',
    'رومات الكلية': 'Faculty rooms',
    'خروج': 'Sign out',
    'إدارة النظام': 'System admin',

    /* العناوين */
    'نظرة سريعة على حالتك في النظام': 'A quick look at where you stand',
    'المقررات الدراسية ومكوّنات الدرجات': 'Courses and grade components',
    'مواعيد المحاضرات و Sections': 'Lecture and section times',
    'مواعيد الامتحانات الرسمية': 'Official exam times',
    'تفصيل الدرجات ومكوّنات كل مقرر': 'Grade breakdown per course',
    'شرح المواضيع واختيار المواد ومراجعة الجدول': 'Explanations, course choices and timetable checks',
    'رومات الكلية والفرقة': 'Faculty and level rooms',
    'إنشاء وحذف حسابات الطلاب والهيئة المعاونة': 'Create and remove student and staff accounts',
    'هيكل الجامعة وإدارة كلمات المرور': 'University structure and password management',
    'نسبتك في كل مقرر مقابل الحد الأدنى 75%': 'Your attendance per course against the 75% minimum',
    'سجّل حضور وغياب طلبة محاضراتك أو Sections': 'Record attendance for your lectures or sections',
    'بياناتك وكلمة المرور': 'Your details and password',
    'الشات': 'Chat',

    /* حسابي */
    'بياناتي': 'My details',
    'الاسم': 'Name',
    'الكود': 'Code',
    'الدور': 'Role',
    'الكلية': 'Faculty',
    'الفرقة': 'Level',
    'البريد': 'Email',
    'كلمة المرور': 'Password',
    'تغيير كلمة المرور': 'Change password',
    'اللغة': 'Language',
    'لغة الواجهة': 'Interface language',
    'العربية': 'Arabic',
    'الإنجليزية': 'English',
    'اللغة بتتحفظ مع حسابك، والواجهة بتتغيّر على طول.': 'The language is saved with your account and the interface changes right away.',
    'تم تغيير اللغة': 'Language changed',
    'تعذّر تغيير اللغة': 'Could not change the language',
    'وضع التشغيل الحالي:': 'Running mode:',
    'بيانات تجريبية محلية': 'Local demo data',
    'متصل بخادم': 'Connected to server',
    'كلمة المرور الموحّدة للفرقة معروفة لأكتر من طالب، فغيّرها لكلمة خاصة بيك.': 'The shared level password is known to more than one student, so set your own.',
    'الطالب': 'Student',
    'الدكتور': 'Doctor',
    'المعيد': 'Teaching assistant',
    'أدمن': 'Admin',

    /* الدخول */
    'تسجيل الدخول': 'Sign in',
    'الرقم الجامعي': 'University ID',
    'دخول': 'Sign in',
    'اكتب الرقم الجامعي وكلمة المرور.': 'Enter your university ID and password.'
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
  }

  function getLang() { return lang; }
  function isEn() { return lang === 'en'; }

  /* العناصر اللي في index.html ومكتوب عليها data-i18n بتتترجم هنا. */
  function applyDom() {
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

  global.I18n = {
    t: t,
    setLang: setLang,
    lang: getLang,
    isEn: isEn,
    applyDom: applyDom,
    dict: EN
  };
})(window);
