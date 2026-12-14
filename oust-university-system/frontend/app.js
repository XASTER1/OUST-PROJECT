/* ==========================================================================
   app.js — واجهة النظام (SPA بسيط: hash router + views حسب الدور)
   ========================================================================== */
(function (global) {
  'use strict';

  /* ------------------------------ أدوات ------------------------------ */

  function esc(value) {
    var text = value === null || value === undefined ? '' : String(value);
    // أي قيمة ناقصة بترجع فاضي بدل ما تظهر "undefined" في الصفحة
    if (text === 'undefined' || text === 'null') text = '';
    return text
      .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
  }

  /// اسم للعرض: بيرجّع شرطة بدل undefined لو القيمة ناقصة (كانت بتظهر "undefined" في الواجهة).
  function label(value, fallback) {
    if (value === undefined || value === null || value === '') return fallback === undefined ? '—' : fallback;
    return value;
  }


  function nf(n) {
    if (n === null || n === undefined || n === '') return '—';
    return Number(n).toLocaleString('en-US');
  }

  function fmtTime(iso) {
    if (!iso) return '';
    var d = new Date(iso);
    if (isNaN(d.getTime())) return String(iso).slice(11, 16);
    var hh = String(d.getHours()).padStart(2, '0');
    var mm = String(d.getMinutes()).padStart(2, '0');
    return hh + ':' + mm;
  }

  function fmtDate(iso) {
    if (!iso) return '';
    var d = new Date(iso);
    if (isNaN(d.getTime())) return String(iso).slice(0, 10);
    return d.toLocaleDateString(I18n.isEn() ? 'en-GB' : 'ar-EG', { day: '2-digit', month: '2-digit', year: 'numeric' });
  }

  function fmtAi(text) {
    return esc(text).replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>').replace(/\n/g, '<br>');
  }

  /* i18n:skip-start — مفاتيح ترجمة خام، الترجمة بتحصل وقت العرض */
  var ROLE_LABEL = { Admin: 'إدارة النظام', Student: 'طالب', Doctor: 'دكتور', Ta: 'معيد' };
  /* i18n:skip-end */
  var ROLE_BADGE = { Admin: 'badge-red', Student: 'badge', Doctor: 'badge-gold', Ta: 'badge-green' };

  /* أيقونات SVG (أدق من الإيموجي ومش بتعتمد على خطوط النظام) */
  var ICONS = {
    home: '<path d="M3 10.5 12 3l9 7.5"/><path d="M5 9.5V21h14V9.5"/>',
    book: '<path d="M4 4h8a3 3 0 0 1 3 3v13a3 3 0 0 0-3-3H4z"/><path d="M20 4h-5a3 3 0 0 0-3 3v13a3 3 0 0 1 3-3h5z"/>',
    calendar: '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M8 3v4M16 3v4M3 11h18"/>',
    chart: '<path d="M4 20V10M10 20V4M16 20v-7M22 20H2"/>',
    bot: '<rect x="4" y="8" width="16" height="11" rx="3"/><path d="M12 3v5M9 13h.01M15 13h.01"/>',
    chat: '<path d="M21 12a8 8 0 0 1-8 8H7l-4 3v-8a8 8 0 0 1 8-8h2a8 8 0 0 1 8 5z"/>',
    user: '<circle cx="12" cy="8" r="4"/><path d="M4 21c0-4 4-6 8-6s8 2 8 6"/>',
    building: '<path d="M3 21h18M6 21V7l6-4 6 4v14"/><path d="M10 11h.01M14 11h.01M10 16h.01M14 16h.01"/>',
    users: '<circle cx="9" cy="8" r="3.5"/><path d="M2 20c0-3.5 3-5.5 7-5.5s7 2 7 5.5"/><path d="M17 8.5a3 3 0 0 1 0 5.5M18 20c0-2.5-.8-4-2-5"/>'
  };

  function icon(name) {
    return '<svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" ' +
      'stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' +
      (ICONS[name] || '') + '</svg>';
  }

  function toast(message, type) {
    var root = document.getElementById('toast-root');
    var el = document.createElement('div');
    el.className = 'toast' + (type ? ' ' + type : '');
    el.textContent = message;
    root.appendChild(el);
    setTimeout(function () {
      el.style.opacity = '0';
      setTimeout(function () { if (el.parentNode) el.parentNode.removeChild(el); }, 220);
    }, 3600);
  }

  var modalRoot = null;
  function closeModal() {
    modalRoot.innerHTML = '';
    modalRoot.classList.add('hidden');
  }
  function openModal(opts) {
    modalRoot = document.getElementById('modal-root');
    modalRoot.innerHTML =
      '<div class="modal" role="dialog" aria-modal="true">' +
        '<div class="modal-head"><h3>' + esc(opts.title) + '</h3>' +
          '<button type="button" class="modal-close" data-close="1" aria-label="' + I18n.t('إغلاق"') + '>×</button></div>' +
        '<div class="modal-body">' + (opts.body || '') + '</div>' +
        (opts.footer ? '<div class="modal-foot">' + opts.footer + '</div>' : '') +
      '</div>';
    modalRoot.classList.remove('hidden');
    modalRoot.querySelectorAll('[data-close]').forEach(function (b) {
      b.addEventListener('click', closeModal);
    });
    if (opts.onMount) opts.onMount(modalRoot);
  }

  /* --------------------------- قائمة التنقل --------------------------- */

  var NAV = {
    Student: [
      { id: 'dashboard', label: I18n.t('لوحة التحكم'), icon: 'home' },
      { id: 'courses', label: I18n.t('موادي'), icon: 'book' },
      { id: 'schedule', label: I18n.t('الجدول الدراسي'), icon: 'calendar' },
      { id: 'exams', label: I18n.t('جدول الامتحانات'), icon: 'calendar' },
      { id: 'grades', label: I18n.t('درجاتي'), icon: 'chart' },
      { id: 'advisor', label: I18n.t('المستشار الذكي'), icon: 'bot' },
      { id: 'attendance', label: I18n.t('الحضور والغياب'), icon: 'calendar' },
      { id: 'chat', label: I18n.t('شات الطلاب'), icon: 'chat' },
      { id: 'profile', label: I18n.t('حسابي'), icon: 'user' }
    ],
    Doctor: [
      { id: 'dashboard', label: I18n.t('لوحة التحكم'), icon: 'home' },
      { id: 'courses', label: I18n.t('مقرراتي'), icon: 'book' },
      { id: 'grades', label: I18n.t('رصد الدرجات'), icon: 'chart' },
      { id: 'advisor', label: I18n.t('المستشار الذكي'), icon: 'bot' },
      { id: 'attendance', label: I18n.t('حضور المحاضرات'), icon: 'calendar' },
      { id: 'chat', label: I18n.t('رومات الكلية'), icon: 'chat' },
      { id: 'profile', label: I18n.t('حسابي'), icon: 'user' }
    ],
    Ta: [
      { id: 'dashboard', label: I18n.t('لوحة التحكم'), icon: 'home' },
      { id: 'courses', label: I18n.t('المقررات'), icon: 'book' },
      { id: 'grades', label: I18n.t('رصد درجات السكشنات'), icon: 'chart' },
      { id: 'advisor', label: I18n.t('المستشار الذكي'), icon: 'bot' },
      { id: 'attendance', label: I18n.t('حضور السكشنات'), icon: 'calendar' },
      { id: 'chat', label: I18n.t('رومات الكلية'), icon: 'chat' },
      { id: 'profile', label: I18n.t('حسابي'), icon: 'user' }
    ],
    Admin: [
      { id: 'dashboard', label: I18n.t('لوحة التحكم'), icon: 'home' },
      { id: 'faculties', label: I18n.t('الكليات والفرق'), icon: 'building' },
      { id: 'users', label: I18n.t('إدارة الحسابات'), icon: 'users' },
      { id: 'courses', label: I18n.t('المقررات'), icon: 'book' },
      { id: 'exams', label: I18n.t('الامتحانات'), icon: 'calendar' },
      { id: 'chat', label: I18n.t('الرومات'), icon: 'chat' },
      { id: 'profile', label: I18n.t('حسابي'), icon: 'user' }
    ]
  };

  var TITLES = {
    dashboard: [I18n.t('لوحة التحكم'), I18n.t('نظرة سريعة على حالتك في النظام')],
    courses: [I18n.t('المقررات'), I18n.t('المقررات الدراسية ومكوّنات الدرجات')],
    schedule: [I18n.t('الجدول الدراسي'), I18n.t('مواعيد المحاضرات والسكشنات')],
    exams: [I18n.t('جدول الامتحانات'), I18n.t('مواعيد الامتحانات الرسمية')],
    grades: [I18n.t('الدرجات'), I18n.t('تفصيل الدرجات ومكوّنات كل مقرر')],
    advisor: [I18n.t('المستشار الذكي'), I18n.t('شرح المواضيع واختيار المواد ومراجعة الجدول')],
    chat: [I18n.t('الشات'), I18n.t('رومات الكلية والفرقة')],
    users: [I18n.t('إدارة الحسابات'), I18n.t('إنشاء وحذف حسابات الطلاب والهيئة المعاونة')],
    faculties: [I18n.t('الكليات والفرق'), I18n.t('هيكل الجامعة وإدارة كلمات المرور')],
    attendance: [I18n.t('الحضور والغياب'), I18n.t('نسبتك في كل مقرر مقابل الحد الأدنى 75%')],
    // عنوان شاشة الحضور بيتغيّر حسب الدور: الطالب بيشوف نسبته، والدكتور/المعيد بيسجّلوا.
    attendanceStaff: [I18n.t('الحضور والغياب'), I18n.t('سجّل حضور وغياب طلبة محاضراتك أو السكشنات')],
    profile: [I18n.t('حسابي'), I18n.t('بياناتك وكلمة المرور')]
  };

  /* ------------------------------ الحالة ------------------------------ */

  var state = { view: null, params: {}, poll: null, chat: null, advisor: [], rooms: [] };

  function clearPoll() {
    if (state.poll) { clearInterval(state.poll); state.poll = null; }
  }

  /* ------------------------------ الدخول ------------------------------ */

  function setModeBadge(mode) {
    var badge = document.getElementById('mode-badge');
    if (!badge) return;
    var pill = document.getElementById('mode-pill');
    if (mode === 'api' && Api.offline) {
      badge.className = 'badge badge-red';
      badge.textContent = I18n.t('تعذّر الاتصال بالخادم');
      if (pill) { pill.className = 'pill demo'; pill.textContent = I18n.t('اتصال'); }
      return;
    }
    if (mode === 'api') {
      badge.className = 'badge badge-green';
      badge.textContent = I18n.t('متصل بالخادم');
      if (pill) { pill.className = 'pill api'; pill.textContent = 'API'; }
    } else {
      badge.className = 'badge badge-amber';
      badge.textContent = I18n.t('وضع العرض التجريبي');
      if (pill) { pill.className = 'pill demo'; pill.textContent = I18n.t('بيانات تجريبية'); }
    }
  }

  function showLoginError(msg) {
    var el = document.getElementById('login-error');
    el.textContent = msg;
    el.hidden = !msg;
  }

  function doLogin(username, password) {
    showLoginError('');
    var btn = document.getElementById('login-submit');
    btn.disabled = true;
    btn.textContent = I18n.t('جارٍ الدخول') + '…';
    return Api.login(username, password).then(function (res) {
      enterApp(res.user);
    }).catch(function (err) {
      showLoginError(err && err.message ? err.message : I18n.t('تعذّر الدخول.'));
    }).then(function () {
      btn.disabled = false;
      btn.textContent = I18n.t('دخول');
    });
  }

  function enterApp(user) {
    // أي حساب جديد يبدأ من صفحة بيضاء: ممنوع يورث محادثة المستشار أو روم الشات
    // من حساب تاني اتفتح على نفس المتصفح.
    if (!state.user || state.user.id !== user.id) resetSessionState();
    state.user = user;
    I18n.setLang(user.language || 'ar');
    document.getElementById('login-view').classList.add('hidden');
    document.getElementById('app-view').classList.remove('hidden');
    document.getElementById('user-name').textContent = user.fullName || user.username;
    var meta = I18n.t(ROLE_LABEL[user.role] || user.role);
    var facName = I18n.isEn() ? (user.facultyNameEn || user.facultyName) : user.facultyName;
    if (facName) meta += ' · ' + facName;
    if (user.levelName) meta += ' · ' + (I18n.isEn() ? 'Level ' + String(user.levelName).replace(/\D+/g, '') : user.levelName);
    document.getElementById('user-meta').textContent = meta;
    var roleBadge = document.getElementById('sidebar-role');
    roleBadge.className = 'badge ' + (ROLE_BADGE[user.role] || 'badge');
    roleBadge.textContent = I18n.t(ROLE_LABEL[user.role] || user.role);
    buildNav(user.role);
    if (user.mustChangePassword) promptPasswordChange(true);
    var hash = (location.hash || '').replace(/^#\/?/, '');
    var target = hash.split('/')[0];
    if (!target || !NAV[user.role].some(function (n) { return n.id === target; })) {
      target = 'dashboard';
    }
    navigate(target, {}, true);
  }

  function promptPasswordChange(forced) {
    openModal({
      title: forced ? I18n.t('لازم تغيّر كلمة المرور') : I18n.t('تغيير كلمة المرور'),
      body:
        (forced
          ? '<div class="notice notice-warn" style="margin-bottom:.9rem">' + I18n.t('كلمة المرور اللي بتستخدمها موحّدة لكل فرقة، فمحدش يعرفها غيرك. اختر كلمة مرور خاصة بيك دلوقتي.') + '</div>'
          : '') +
        '<div class="field"><label for="pw-current">' + I18n.t('كلمة المرور الحالية') + '</label>' +
        '<input id="pw-current" type="password" autocomplete="current-password"></div>' +
        '<div class="field"><label for="pw-new">' + I18n.t('كلمة المرور الجديدة (8 حروف على الأقل)') + '</label>' +
        '<input id="pw-new" type="password" autocomplete="new-password"></div>' +
        '<div class="field"><label for="pw-new2">' + I18n.t('تأكيد كلمة المرور') + '</label>' +
        '<input id="pw-new2" type="password" autocomplete="new-password"></div>' +
        '<p id="pw-error" class="form-error" hidden></p>',
      footer: (forced ? '' : '<button type="button" class="btn btn-ghost" data-close="1">' + I18n.t('إلغاء') + '</button>') +
        '<button type="button" class="btn btn-primary" id="pw-save">' + I18n.t('حفظ') + '</button>',
      onMount: function (root) {
        root.querySelector('#pw-save').addEventListener('click', function () {
          var cur = root.querySelector('#pw-current').value;
          var nw = root.querySelector('#pw-new').value;
          var nw2 = root.querySelector('#pw-new2').value;
          var errEl = root.querySelector('#pw-error');
          if (nw.length < 8) { errEl.textContent = I18n.t('كلمة المرور الجديدة لازم 8 حروف على الأقل.'); errEl.hidden = false; return; }
          if (nw !== nw2) { errEl.textContent = I18n.t('التأكيد غير مطابق.'); errEl.hidden = false; return; }
          Api.changePassword(cur, nw).then(function () {
            state.user.mustChangePassword = false;
            closeModal();
            toast(I18n.t('تم تغيير كلمة المرور.'), 'success');
          }).catch(function (e) {
            errEl.textContent = e.message || I18n.t('تعذّر التغيير.');
            errEl.hidden = false;
          });
        });
      }
    });
  }

  function resetSessionState() {
    clearPoll();
    state.advisor = [];
    state.chat = null;
    state.rooms = [];
    state.params = {};
    state.view = null;
  }

  function logout() {
    clearPoll();
    Api.logout().then(function () {
      state.user = null;
      resetSessionState();
      document.getElementById('app-view').classList.add('hidden');
      document.getElementById('login-view').classList.remove('hidden');
      document.getElementById('login-form').reset();
      location.hash = '';
      Api.init().then(setModeBadge);
    });
  }

  /* ------------------------------ التنقل ------------------------------ */

  function buildNav(role) {
    var nav = document.getElementById('sidebar-nav');
    nav.innerHTML = (NAV[role] || []).map(function (item) {
      return '<button type="button" class="nav-item" data-view="' + item.id + '">' +
        '<span class="nav-ico">' + icon(item.icon) + '</span><span>' + esc(I18n.t(item.label)) + '</span></button>';
    }).join('');
    nav.querySelectorAll('.nav-item').forEach(function (btn) {
      btn.addEventListener('click', function () {
        navigate(btn.getAttribute('data-view'));
        document.getElementById('sidebar').classList.remove('open');
      });
    });
  }

  function setActiveNav(view) {
    document.querySelectorAll('.nav-item').forEach(function (b) {
      b.classList.toggle('active', b.getAttribute('data-view') === view);
    });
  }

  function navigate(view, params, replace) {
    var seg = params && (params.id || params.sectionId);
    var hash = '#/' + view + (seg ? '/' + seg : '');
    if (replace) { history.replaceState(null, '', hash); }
    else if (location.hash !== hash) { location.hash = hash; return; }
    render(view, params || {});
  }

  function render(view, params) {
    // حارس الصلاحيات: الدور لازم يكون عنده الصفحة دي في قائمته.
    // الخادم بيرفض أي طلب مش من حقه، لكن الصفحة نفسها ما تتفتحش أصلًا لو الدور مش من حقه.
    var role = state.user && state.user.role;
    var allowed = NAV[role] || [];
    if (!allowed.some(function (item) { return item.id === view; })) {
      if (view !== 'dashboard' && allowed.length) {
        toast(I18n.t('هذه الصفحة غير متاحة لحسابك.'), 'danger');
        navigate('dashboard', {}, true);
        return;
      }
      if (!allowed.length) return;
    }
    clearPoll();
    state.view = view;
    state.params = params || {};
    state.renderId = (state.renderId || 0) + 1;
    var token = state.renderId;
    // شاشة الحضور: الطالب بيشوف نسبته، والدكتور/المعيد بيسجّلوا — العنوان يتبع الدور.
    var titleKey = view;
    if (view === 'attendance' && state.user && state.user.role !== 'Student' && TITLES.attendanceStaff) titleKey = 'attendanceStaff';
    var meta = TITLES[titleKey] || ['—', ''];
    document.getElementById('page-title').textContent = I18n.t(meta[0]);
    document.getElementById('page-subtitle').textContent = I18n.t(meta[1]);
    setActiveNav(view);
    var root = document.getElementById('view');
    root.innerHTML = '<div class="card"><div class="skeleton" style="width:40%"></div>' +
      '<div class="skeleton" style="margin-top:.7rem;width:70%"></div>' +
      '<div class="skeleton" style="margin-top:.7rem;width:55%"></div></div>';
    /* كل عرض بيتبني في حاوية منفصلة، وميتعرضش للشاشة غير لو لسه هو الأحدث
       (يمنع إن عرض قديم تأخر تحميله يمسح صفحة أحدث). */
    var holder = document.createElement('div');
    holder.className = 'view-holder';
    var fn = VIEWS[view] || VIEWS.dashboard;
    Promise.resolve().then(function () { return fn(holder, state.params); }).then(function () {
      if (token !== state.renderId) return;
      root.innerHTML = '';
      /* الحاوية بتتحط نفسها في الصفحة (display:contents) بدل ما ننقل أبنائها،
         عشان العروض اللي بتحتفظ بـ root وتدوّر على عناصرها بعد الرسم تفضل شغالة. */
      root.appendChild(holder);
      root.focus();
    }).catch(function (err) {
      if (token !== state.renderId) return;
      // 403 معناه الشاشة دي مش من صلاحيات الدور الحالي: رسالة عربية مفهومة بدل نص الخطأ.
      if (err && err.status === 403) {
        root.innerHTML = '<div class="card empty"><h3>' + I18n.t('هذه الصفحة ليست من صلاحياتك') + '</h3>' +
          '<p class="muted">' + I18n.t('الشاشة دي متاحة لدور تاني. ارجع للوحة التحكم.') + '</p></div>';
        return;
      }
      root.innerHTML = '<div class="notice notice-danger">' + I18n.t('تعذّر تحميل الصفحة:') + ' ' + esc(err && err.message ? err.message : err) + '</div>';
    });
  }

  /* ------------------------------ العروض ------------------------------ */

  var VIEWS = {};

  VIEWS.dashboard = async function (root) {
    var data = await Api.dashboard();
    var user = state.user;
    var html = '<div class="stat-grid">' + data.stats.map(function (s, i) {
      return '<div class="stat ' + (i === 2 ? 'gold' : i === 3 ? 'green' : '') + '">' +
        '<div class="stat-label">' + esc(s.label) + '</div>' +
        '<div class="stat-value">' + esc(s.value) + '</div>' +
        '<div class="stat-foot">' + esc(s.foot || '') + '</div></div>';
    }).join('') + '</div>';

    html += '<div class="grid-2">';
    (data.cards || []).forEach(function (c) {
      html += '<div class="card"><div class="card-head"><h3>' + esc(c.title) + '</h3></div>';
      if (c.type === 'schedule') {
        if (!c.items || !c.items.length) html += '<div class="empty">' + I18n.t('لا توجد عناصر لعرضها.') + '</div>';
        else {
          html += '<ul class="list">' + c.items.map(function (it) {
            return '<li><div><strong>' + esc(it.title) + '</strong><div class="small muted">' + esc(it.meta) + '</div></div></li>';
          }).join('') + '</ul>';
        }
      } else if (c.type === 'bars') {
        html += c.items.map(function (it) {
          return '<div style="margin-bottom:.7rem"><div class="row" style="justify-content:space-between">' +
            '<span class="small">' + esc(it.label) + '</span><span class="small muted">' + nf(it.value) + '</span></div>' +
            '<div class="bar"><span style="width:' + Number(it.percent || 0) + '%"></span></div></div>';
        }).join('');
      } else if (c.type === 'notice') {
        html += '<div class="notice notice-info">' + esc(c.text) + '</div>';
      }
      html += '</div>';
    });

    if (user.role === 'Admin') {
      var ov = await Api.overview();
      html += '<div class="card"><div class="card-head"><h3>' + I18n.t('حالة النظام') + '</h3>' +
        '<span class="badge badge-muted">' + esc(data.semester || '') + '</span></div>' +
        '<dl class="kv">' +
        '<dt>' + I18n.t('الفرق') + '</dt><dd>' + nf(ov.levels) + '</dd>' +
        '<dt>' + I18n.t('المقررات') + '</dt><dd>' + nf(ov.coursesWithEnrollments) + ' ' + I18n.t('مسجّلة') + '</dd>' +
        '<dt>Sections</dt><dd>' + nf(ov.sections) + '</dd>' +
        '<dt>' + I18n.t('التسجيلات') + '</dt><dd>' + nf(ov.enrollments) + '</dd>' +
        '<dt>' + I18n.t('الرومات') + '</dt><dd>' + nf(ov.rooms) + ' · ' + nf(ov.messages) + ' ' + I18n.t('رسالة') + '</dd>' +
        '</dl></div>';
    }
    html += '</div>';
    root.innerHTML = html;
  };

  VIEWS.courses = async function (root) {
    var user = state.user;
    if (user.role === 'Student') {
      var items = await Api.myCourses();
      if (!items.length) { root.innerHTML = '<div class="card empty"><h3>' + I18n.t('لا توجد مقررات مسجّلة') + '</h3><p>' + I18n.t('راجع شؤون الطلاب للتسجيل.') + '</p></div>'; return; }
      root.innerHTML = '<div class="grid-2">' + items.map(function (c) {
        return '<div class="card"><div class="card-head"><div><h3>' + esc(c.nameAr) + '</h3>' +
          '<div class="course-code">' + esc(c.code) + ' · ' + c.creditHours + ' ' + I18n.t('ساعات') + '</div></div>' +
          '<div class="row-end"><span class="badge ' + (c.percent >= 60 ? 'badge-green' : 'badge-red') + '">' +
          c.percent.toFixed(1) + '% · ' + esc(c.letter) + '</span></div></div>' +
          '<dl class="kv"><dt>' + I18n.t('الدكتور') + '</dt><dd>' + esc(c.doctorName || '—') + '</dd>' +
          '<dt>' + I18n.t('الموعد') + '</dt><dd>' + esc(c.day || '—') + ' ' + esc(c.startTime || '') + '-' + esc(c.endTime || '') + '</dd>' +
          '<dt>' + I18n.t('القاعة') + '</dt><dd>' + esc(c.room || '—') + '</dd></dl>' +
          '<div style="margin-top:.8rem">' + (c.components || []).map(function (comp) {
            var pct = comp.maxScore ? (Number(comp.score) / Number(comp.maxScore)) * 100 : 0;
            return '<div style="margin-bottom:.45rem"><div class="row" style="justify-content:space-between">' +
              '<span class="small">' + esc(comp.name) + ' (' + comp.weight + '%)</span>' +
              '<span class="small muted">' + (comp.score === null ? '—' : Number(comp.score).toFixed(1)) + ' / ' + comp.maxScore + '</span></div>' +
              '<div class="bar gold"><span style="width:' + Math.max(0, Math.min(100, pct)) + '%"></span></div></div>';
          }).join('') + '</div></div>';
      }).join('') + '</div>';
      return;
    }

    var courses = await Api.courses();
    root.innerHTML = '<div class="card"><div class="card-head"><h3>' + I18n.t('المقررات (') + nf(courses.length) + ')</h3></div>' +
      '<div class="table-wrap"><table class="table"><thead><tr>' +
      '<th>' + I18n.t('الكود') + '</th><th>' + I18n.t('المقرر') + '</th><th class="num">' + I18n.t('الساعات') + '</th><th class="num">' + I18n.t('الفرقة') + '</th>' +
      '<th>' + I18n.t('المتطلب السابق') + '</th><th class="num">' + I18n.t('سكشنات') + '</th></tr></thead><tbody>' +
      courses.map(function (c) {
        return '<tr><td class="mono">' + esc(c.code) + '</td><td>' + esc(c.nameAr) +
          '<div class="small muted">' + esc((c.topics || []).slice(0, 3).join(' · ')) + '</div></td>' +
          '<td class="num">' + c.creditHours + '</td><td class="num">' + c.levelNumber + '</td>' +
          '<td class="mono small">' + esc(c.prerequisiteCode || '—') + '</td>' +
          '<td class="num">' + nf(c.sections) + '</td></tr>';
      }).join('') + '</tbody></table></div></div>';
  };

  VIEWS.schedule = async function (root) {
    var secs = await Api.schedule();
    if (!secs.length) { root.innerHTML = '<div class="card empty"><h3>' + I18n.t('لا توجد مواعيد') + '</h3></div>'; return; }
    var days = [I18n.t('الأحد'), I18n.t('الاثنين'), I18n.t('الثلاثاء'), I18n.t('الأربعاء'), I18n.t('الخميس')];

    // كل مقرر له اتنين في الجدول: المحاضرة (الدكتور) والسكشن (المعيد).
    // الـAPI بيرجّع الاتنين في نفس السطر، فبنفصلهم هنا عشان الطالب يشوف أسبوعه كامل.
    var items = [];
    secs.forEach(function (s) {
      if (s.lectureDay) {
        items.push({ kind: I18n.t('محاضرة'), code: s.courseCode, name: s.courseName, day: s.lectureDay,
          start: s.lectureStartTime, end: s.lectureEndTime, room: s.lectureRoom, who: s.doctorName });
      }
      items.push({ kind: 'Section', code: s.courseCode, name: s.courseName, day: s.day,
        start: s.startTime, end: s.endTime, room: s.room, who: s.taName });
    });

    var conflicts = [];
    for (var i = 0; i < items.length; i++) {
      for (var j = i + 1; j < items.length; j++) {
        if (items[i].day === items[j].day && items[i].start < items[j].end && items[j].start < items[i].end) {
          conflicts.push([items[i], items[j]]);
        }
      }
    }

    var html = '';
    if (conflicts.length) {
      html += '<div class="notice notice-danger" style="margin-bottom:1rem"><strong>' + I18n.t('تعارض في الجدول:') + '</strong> ' +
        conflicts.map(function (p) { return esc(p[0].code) + ' ' + esc(p[0].kind) + ' ' + I18n.t('مع') + ' ' + esc(p[1].code) + ' ' + esc(p[1].kind); }).join(' · ') +
        '</div>';
    }
    html += '<div class="grid-2">' + days.map(function (day) {
      var list = items.filter(function (s) { return s.day === day; })
        .sort(function (a, b) { return a.start < b.start ? -1 : 1; });
      return '<div class="card"><div class="card-head"><h3>' + esc(day) + '</h3>' +
        '<span class="badge badge-muted">' + list.length + ' ' + I18n.t('موعد') + '</span></div>' +
        (list.length ? '<ul class="list">' + list.map(function (s) {
          var cls = s.kind === 'Section' ? 'badge badge-gold' : 'badge badge-muted';
          return '<li><div class="grow"><strong>' + esc(s.code || '') + ' — ' + esc(s.name || '') + '</strong>' +
            ' <span class="' + cls + '">' + esc(s.kind) + '</span>' +
            '<div class="small muted">' + esc(s.start) + '-' + esc(s.end) + ' · ' + esc(s.room || '') + '</div>' +
            '<div class="small muted">' + esc(s.who || '') + '</div></div></li>';
        }).join('') + '</ul>' : '<div class="empty small">' + I18n.t('لا توجد مواعيد') + '</div>') + '</div>';
    }).join('') + '</div>';
    root.innerHTML = html;
  };

  VIEWS.grades = async function (root) {
    var user = state.user;
    if (user.role === 'Student') {
      var items = await Api.grades();
      if (!items.length) { root.innerHTML = '<div class="card empty"><h3>' + I18n.t('لا توجد درجات مسجّلة') + '</h3></div>'; return; }
      var summary = null;
      try { summary = await Api.gradesSummary(); } catch (e) { summary = null; }
      var avg = summary ? Number(summary.average) : items.reduce(function (s, i) { return s + i.percent; }, 0) / items.length;
      var avgLetter = summary ? summary.letter : '—';
      var html = '<div class="stat-grid">' +
        '<div class="stat"><div class="stat-label">' + I18n.t('المتوسط') + '</div><div class="stat-value">' + avg.toFixed(1) + '%</div>' +
        '<div class="stat-foot">' + I18n.t('تقدير') + ' ' + esc(avgLetter) + '</div></div>' +
        '<div class="stat gold"><div class="stat-label">' + I18n.t('عدد المقررات') + '</div><div class="stat-value">' + items.length + '</div>' +
        '<div class="stat-foot">' + items.reduce(function (s, i) { return s + i.creditHours; }, 0) + ' ' + I18n.t('ساعة معتمدة') + '</div></div>' +
        '<div class="stat green"><div class="stat-label">' + I18n.t('أعلى مقرر') + '</div><div class="stat-value">' +
        Math.max.apply(null, items.map(function (i) { return i.percent; })).toFixed(1) + '%</div>' +
        '<div class="stat-foot">' + esc(items.slice().sort(function (a, b) { return b.percent - a.percent; })[0].nameAr) + '</div></div>' +
        '</div>';
      html += '<div class="card"><div class="card-head"><h3>' + I18n.t('تفصيل الدرجات') + '</h3>' +
        '<div class="row-end"><button class="btn btn-ghost btn-sm" type="button" id="btn-print">' + I18n.t('طباعة /') + ' ' + 'PDF</button></div></div>' +
        '<div class="table-wrap"><table class="table"><thead><tr><th>' + I18n.t('المقرر') + '</th>' +
        '<th class="num">' + I18n.t('الكويزات') + '</th><th class="num">' + I18n.t('العملي') + '</th><th class="num">' + I18n.t('الميدتيرم') + '</th><th class="num">' + I18n.t('النهائي') + '</th>' +
        '<th class="num">' + I18n.t('المجموع') + '</th><th class="num">' + I18n.t('التقدير') + '</th></tr></thead><tbody>' +
        items.map(function (c) {
          var byName = {};
          (c.components || []).forEach(function (comp) { byName[comp.name] = comp; });
          var comps = c.components || [];
          return '<tr><td><strong>' + esc(c.nameAr) + '</strong><div class="small muted mono">' + esc(c.code) + '</div></td>' +
            comps.map(function (comp) {
              return '<td class="num">' + (comp.score === null ? '—' : Number(comp.score).toFixed(1)) +
                '<span class="small muted">/' + comp.maxScore + '</span></td>';
            }).join('') +
            '<td class="num"><strong>' + c.total.toFixed(1) + '</strong></td>' +
            '<td class="num"><span class="badge ' + (c.percent >= 60 ? 'badge-green' : 'badge-red') + '">' + esc(c.letter) + '</span></td></tr>';
        }).join('') + '</tbody></table></div></div>';
      root.innerHTML = html;
      var pb = root.querySelector('#btn-print');
      if (pb) pb.addEventListener('click', function () { window.print(); });
      return;
    }

    /* دكتور / معيد: رصد الدرجات */
    var secs = await Api.schedule();
    var unit = I18n.t('سكشنات');
    if (!secs.length) { root.innerHTML = '<div class="card empty"><h3>' + I18n.t('لا توجد') + ' ' + unit + ' ' + I18n.t('مسندة إليك') + '</h3></div>'; return; }

    // خريطة الكلية لكل مقرر، عشان خانة اختيار الكلية
    var facs = await Api.faculties();
    var courseFaculty = {};
    try {
      (await Api.courses()).forEach(function (c) { courseFaculty[c.code] = c.facultyId; });
    } catch (e) { /* لو فشلت، الخانة بتفضل I18n.t("كل الكليات") */ }

    var facultyIds = secs.map(function (s) { return courseFaculty[s.courseCode]; })
      .filter(function (v) { return v !== undefined && v !== null; });
    var defaultFaculty = state.params.facultyId !== undefined ? String(state.params.facultyId)
      : (facultyIds.indexOf(state.user.facultyId) >= 0 ? String(state.user.facultyId) : 'all');

    var visible = defaultFaculty === 'all'
      ? secs
      : secs.filter(function (s) { return String(courseFaculty[s.courseCode]) === defaultFaculty; });
    // كلية مفيهاش سكاشن للمستخدم: ما نكسرش الشاشة، نقولها ونخلي الخانة شغالة
    var emptyFaculty = !visible.length;
    if (emptyFaculty) visible = secs;

    var activeId = state.params.sectionId || (visible[0] && visible[0].id) || '';
    if (!visible.some(function (s) { return String(s.id) === String(activeId); })) activeId = visible[0] && visible[0].id || '';

    // تجميع بالقايمة: المحاضرة فوق، وتحتها سكاشنها
    var groups = [];
    var groupIndex = {};
    visible.forEach(function (s) {
      var key = s.courseCode + '|' + (s.lectureDay || '') + '|' + (s.lectureStartTime || '');
      if (groupIndex[key] === undefined) {
        groupIndex[key] = groups.length;
        groups.push({ head: s, items: [] });
      }
      groups[groupIndex[key]].items.push(s);
    });

    var options = groups.map(function (g) {
      var head = g.head;
      var lectureLabel = head.courseCode + ' — ' + head.courseName +
        (head.lectureDay ? ' · ' + I18n.t('محاضرة') + ' ' + head.lectureDay + ' ' + head.lectureStartTime : '');
      return '<optgroup label="' + esc(lectureLabel) + '">' +
        g.items.map(function (s) {
          // كود المقرر واسمه كمان، عشان سكشنين لمقررين مختلفين في نفس الساعة ما يتلخبطوش
          var text = s.courseCode + (s.courseName ? ' — ' + s.courseName : '') +
            ' · ' + I18n.t('سكشن') + ' ' + s.day + ' ' + s.startTime + (s.room ? ' · ' + I18n.t('قاعة') + ' ' + s.room : '');
          return '<option value="' + s.id + '"' + (String(s.id) === String(activeId) ? ' selected' : '') + '>' +
            esc(text) + '</option>';
        }).join('') + '</optgroup>';
    }).join('');

    root.innerHTML =
      '<div class="card" style="margin-bottom:1rem"><div class="row" style="gap:.6rem;align-items:center">' +
        '<label for="fac-select" class="small"><strong>' + I18n.t('الكلية:') + '</strong></label>' +
        '<select id="fac-select" class="input" style="max-width:220px">' +
          '<option value="all"' + (defaultFaculty === 'all' ? ' selected' : '') + '>' + I18n.t('كل الكليات') + '</option>' +
          facs.map(function (f) {
            return '<option value="' + f.id + '"' + (String(f.id) === defaultFaculty ? ' selected' : '') + '>' +
              esc(label(f.nameAr)) + '</option>';
          }).join('') +
        '</select>' +
        '<label for="sec-select" class="small"><strong>' + I18n.t('المحاضرة / السكشن:') + '</strong></label>' +
        '<select id="sec-select" class="input" style="max-width:460px">' + options + '</select>' +
        '<div class="row-end"><span class="badge badge-muted" id="roster-count">—</span></div>' +
      '</div></div><div id="roster-box"><div class="card"><div class="skeleton" style="width:50%"></div></div></div>';

    root.querySelector('#fac-select').addEventListener('change', function (e) {
      navigate('grades', { facultyId: e.target.value, sectionId: '' }, true);
    });
    root.querySelector('#sec-select').addEventListener('change', function (e) {
      navigate('grades', { facultyId: defaultFaculty, sectionId: e.target.value }, true);
    });

    if (emptyFaculty || !activeId) {
      root.querySelector('#roster-count').textContent = '0 ' + I18n.t('طالب');
      root.querySelector('#roster-box').innerHTML = '<div class="card empty"><h3>' + I18n.t('لا توجد') + ' ' + I18n.t('سكشنات') + ' ' + I18n.t('في هذه الكلية') + '</h3>' +
        '<p class="small muted">' + I18n.t('اختار كلية تانية أو «كل الكليات».') + '</p></div>';
      return;
    }

    // قبل الجلب: نفضّي الكشف والعدّاد عشان ما يفضلش كشف القسم القديم باين بعد تغيير الكلية
    root.querySelector('#roster-count').textContent = '—';
    root.querySelector('#roster-box').innerHTML = '<div class="card"><div class="skeleton" style="width:50%"></div>' +
      '<div class="skeleton" style="margin-top:.7rem;width:70%"></div></div>';
    var data = await Api.roster(activeId);
    var box = root.querySelector('#roster-box');
    root.querySelector('#roster-count').textContent = nf(data.rows.length) + ' ' + I18n.t('طالب');
    var comps = (data.course && data.course.components) || [];
    box.innerHTML = '<div class="card"><div class="card-head"><div><h3>' + esc(data.course ? data.course.nameAr : '') + '</h3>' +
      '<div class="small muted">' + esc(data.section.day) + ' ' + esc(data.section.startTime) + '-' + esc(data.section.endTime) +
      ' · ' + esc(data.section.room) + '</div></div>' +
      '<div class="row-end"><button class="btn btn-ghost btn-sm" type="button" id="btn-roster-print">' + I18n.t('طباعة كشف') + '</button></div></div>' +
      '<div class="notice notice-info" style="margin-bottom:.8rem">' + I18n.t('الدرجة بتتحفظ تلقائيًا لما تكتبها وتخرج من الخانة. مجموع المكوّنات = 100%.') + '</div>' +
      '<div class="table-wrap"><table class="table"><thead><tr><th class="num">#</th><th>' + I18n.t('الكود') + '</th><th>' + I18n.t('الطالب') + '</th>' +
      comps.map(function (c) { return '<th class="num">' + esc(c.name) + '<div class="small muted">' + I18n.t('من') + ' ' + c.maxScore + '</div></th>'; }).join('') +
      '<th class="num">' + I18n.t('المجموع') + '</th><th class="num">' + I18n.t('التقدير') + '</th></tr></thead><tbody>' +
      data.rows.map(function (r, idx) {
        return '<tr data-enroll="' + r.enrollmentId + '"><td class="num">' + (idx + 1) + '</td>' +
          '<td class="mono small">' + esc(r.code) + '</td><td>' + esc(r.fullName) + '</td>' +
          (r.components || []).map(function (c) {
            return '<td class="num"><input type="number" min="0" max="' + c.maxScore + '" step="0.5" value="' +
              (c.score === null ? '' : Number(c.score).toFixed(1)) + '" data-comp="' + c.id + '" ' +
              'style="width:76px;text-align:center;padding:.25rem"></td>';
          }).join('') +
          '<td class="num"><strong class="js-total">' + r.total.toFixed(1) + '</strong></td>' +
          '<td class="num"><span class="badge js-letter ' + (r.percent >= 60 ? 'badge-green' : 'badge-red') + '">' + esc(r.letter) + '</span></td></tr>';
      }).join('') + '</tbody></table></div></div>';

    box.querySelectorAll('input[data-comp]').forEach(function (input) {
      input.addEventListener('change', function () {
        var tr = input.closest('tr');
        var enrollId = tr.getAttribute('data-enroll');
        var val = input.value === '' ? null : Number(input.value);
        if (val !== null && (isNaN(val) || val < 0 || val > Number(input.max))) {
          toast(I18n.t('الدرجة لازم تكون بين 0 و') + input.max, 'error');
          return;
        }
        Api.saveGrade(enrollId, input.getAttribute('data-comp'), val).then(function (saved) {
          // الأرقام والتقدير من الخادم زي ما هي، من غير أي حساب في المتصفح.
          tr.querySelector('.js-total').textContent = Number(saved.total).toFixed(1);
          var letter = tr.querySelector('.js-letter');
          letter.textContent = saved.letter;
          letter.className = 'badge js-letter ' + (Number(saved.percent) >= 60 ? 'badge-green' : 'badge-red');
          toast(I18n.t('تم حفظ الدرجة.'), 'success');
        }).catch(function (e) { toast(e.message || I18n.t('تعذّر الحفظ.'), 'error'); });
      });
    });
    var rp = box.querySelector('#btn-roster-print');
    if (rp) rp.addEventListener('click', function () { window.print(); });
  };

  VIEWS.users = async function (root) {
    var facs = await Api.faculties();
    var q = state.params.q || '';
    var facId = state.params.facultyId || '';
    var lvlId = state.params.levelId || '';
    var page = Number(state.params.page || 1);
    var data = await Api.students({ q: q, facultyId: facId, levelId: lvlId, page: page, pageSize: 25 });
    var pages = Math.max(1, Math.ceil(data.total / data.pageSize));

    root.innerHTML =
      '<div class="card" style="margin-bottom:1rem"><div class="row">' +
        '<input type="search" id="u-q" placeholder="' + I18n.t('ابحث بالكود أو الاسم"') + ' ' + 'value="' + esc(q) + '" style="max-width:280px">' +
        '<select id="u-fac" style="max-width:230px"><option value="">' + I18n.t('كل الكليات') + '</option>' +
        facs.map(function (f) { return '<option value="' + f.id + '"' + (String(f.id) === String(facId) ? ' selected' : '') + '>' + esc(f.nameAr) + '</option>'; }).join('') +
        '</select>' +
        '<select id="u-lvl" style="max-width:200px"><option value="">' + I18n.t('كل الفرق') + '</option>' +
        facs.filter(function (f) { return !facId || String(f.id) === String(facId); }).map(function (f) {
          return f.levels.map(function (l) {
            return '<option value="' + l.id + '"' + (String(l.id) === String(lvlId) ? ' selected' : '') + '>' +
              esc(f.nameAr.replace(I18n.t('كلية') + ' ', '') + ' · ' + l.nameAr) + '</option>';
          }).join('');
        }).join('') + '</select>' +
        '<button class="btn btn-primary" type="button" id="u-search">' + I18n.t('بحث') + '</button>' +
        '<div class="row-end"><span class="badge badge-muted">' + nf(data.total) + ' ' + I18n.t('حساب') + '</span>' +
        '<button class="btn btn-gold" type="button" id="u-add">+ ' + I18n.t('إضافة حساب') + '</button></div>' +
      '</div></div>' +
      '<div class="card"><div class="card-head"><h3>' + I18n.t('الحسابات') + '</h3>' +
        '<div class="row-end"><span class="small muted">' + I18n.t('صفحة') + ' ' + page + ' ' + I18n.t('من') + ' ' + pages + '</span></div></div>' +
      '<div class="table-wrap"><table class="table"><thead><tr>' +
      '<th class="num hide-sm">#</th><th>' + I18n.t('الكود') + '</th><th>' + I18n.t('الاسم') + '</th><th class="hide-sm">' + I18n.t('الكلية') + '</th><th class="num hide-sm">' + I18n.t('الفرقة') + '</th>' +
      '<th class="num hide-sm">' + I18n.t('المعدل') + '</th><th class="num">' + I18n.t('الحالة') + '</th><th class="num">' + I18n.t('إجراءات') + '</th></tr></thead><tbody>' +
      (data.rows.length ? data.rows.map(function (r, i) {
        return '<tr><td class="num hide-sm">' + ((page - 1) * data.pageSize + i + 1) + '</td>' +
          '<td class="mono small">' + esc(r.code) + '</td><td>' + esc(r.fullName) + '</td>' +
          '<td class="small hide-sm">' + esc(label(r.facultyName)) + '</td><td class="num hide-sm">' + esc(r.levelNumber || '—') + '</td>' +
          '<td class="num hide-sm">' + (r.gpa ? Number(r.gpa).toFixed(2) : '—') + '</td>' +
          '<td class="num"><span class="badge ' + (r.active ? 'badge-green' : 'badge-red') + '">' + (r.active ? I18n.t('نشط') : I18n.t('موقوف')) + '</span></td>' +
          '<td class="num"><button class="btn btn-danger btn-sm" type="button" data-del="' + r.id + '" data-name="' + esc(r.fullName) + '">' + I18n.t('حذف') + '</button></td></tr>';
      }).join('') : '<tr><td colspan="8" class="table-empty">' + I18n.t('لا توجد نتائج مطابقة.') + '</td></tr>') +
      '</tbody></table></div>' +
      '<div class="row" style="margin-top:.9rem;justify-content:center">' +
        '<button class="btn btn-ghost btn-sm" type="button" id="p-prev"' + (page <= 1 ? ' disabled' : '') + '>' + I18n.t('السابق') + '</button>' +
        '<button class="btn btn-ghost btn-sm" type="button" id="p-next"' + (page >= pages ? ' disabled' : '') + '>' + I18n.t('التالي') + '</button>' +
      '</div></div>';

    function reload(extra) {
      var next = { q: root.querySelector('#u-q').value, facultyId: root.querySelector('#u-fac').value, levelId: root.querySelector('#u-lvl').value, page: page };
      Object.keys(extra || {}).forEach(function (k) { next[k] = extra[k]; });
      navigate('users', next, true);
    }

    root.querySelector('#u-search').addEventListener('click', function () { reload({ page: 1 }); });
    root.querySelector('#u-q').addEventListener('keydown', function (e) { if (e.key === 'Enter') reload({ page: 1 }); });
    root.querySelector('#u-fac').addEventListener('change', function () { reload({ page: 1, levelId: '' }); });
    root.querySelector('#u-lvl').addEventListener('change', function () { reload({ page: 1 }); });
    root.querySelector('#p-prev').addEventListener('click', function () { reload({ page: Math.max(1, page - 1) }); });
    root.querySelector('#p-next').addEventListener('click', function () { reload({ page: Math.min(pages, page + 1) }); });

    root.querySelectorAll('[data-del]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        var id = btn.getAttribute('data-del');
        var name = btn.getAttribute('data-name');
        openModal({
          title: I18n.t('تأكيد حذف الحساب'),
          body: '<div class="notice notice-danger">' + I18n.t('هتحذف حساب') + ' ' + '<strong>' + esc(name) + '</strong> ' + I18n.t('نهائيًا مع تسجيلاته. العملية دي مالهاش رجوع.') + '</div>',
          footer: '<button class="btn btn-ghost" type="button" data-close="1">' + I18n.t('إلغاء') + '</button>' +
            '<button class="btn btn-danger" type="button" id="confirm-del">' + I18n.t('حذف نهائي') + '</button>',
          onMount: function (m) {
            m.querySelector('#confirm-del').addEventListener('click', function () {
              Api.deleteUser(id).then(function () {
                closeModal(); toast(I18n.t('تم حذف الحساب.'), 'success'); reload({});
              }).catch(function (e) { toast(e.message || I18n.t('تعذّر الحذف.'), 'error'); });
            });
          }
        });
      });
    });

    root.querySelector('#u-add').addEventListener('click', function () {
      openModal({
        title: I18n.t('إضافة حساب جديد'),
        body:
          '<div class="field"><label for="n-name">' + I18n.t('الاسم الكامل') + '</label><input id="n-name" type="text"></div>' +
          '<div class="field"><label for="n-role">' + I18n.t('الدور') + '</label><select id="n-role">' +
          '<option value="Student">' + I18n.t('طالب') + '</option><option value="Doctor">' + I18n.t('دكتور') + '</option><option value="Ta">' + I18n.t('معيد') + '</option></select></div>' +
          '<div class="field"><label for="n-fac">' + I18n.t('الكلية') + '</label><select id="n-fac">' +
          facs.map(function (f) { return '<option value="' + f.id + '">' + esc(f.nameAr) + '</option>'; }).join('') + '</select></div>' +
          '<div class="field"><label for="n-lvl">' + I18n.t('الفرقة') + '</label><select id="n-lvl">' +
          (facs[0] ? facs[0].levels.map(function (l) { return '<option value="' + l.id + '">' + esc(l.nameAr) + '</option>'; }).join('') : '') +
          '</select></div>' +
          '<div class="notice notice-info">' + I18n.t('كلمة المرور الافتراضية للطالب:') + ' ' + '<code>' + esc(DemoData.DEFAULT_PASSWORD) +
          '</code> ' + I18n.t('وسيُطلب تغييرها أول دخول.') + '</div>' +
          '<p id="n-err" class="form-error" hidden></p>',
        footer: '<button class="btn btn-ghost" type="button" data-close="1">' + I18n.t('إلغاء') + '</button>' +
          '<button class="btn btn-primary" type="button" id="n-save">' + I18n.t('إنشاء') + '</button>',
        onMount: function (m) {
          var facSel = m.querySelector('#n-fac');
          var lvlSel = m.querySelector('#n-lvl');
          facSel.addEventListener('change', function () {
            var f = facs.filter(function (x) { return String(x.id) === facSel.value; })[0];
            lvlSel.innerHTML = (f ? f.levels : []).map(function (l) {
              return '<option value="' + l.id + '">' + esc(l.nameAr) + '</option>';
            }).join('');
          });
          m.querySelector('#n-save').addEventListener('click', function () {
            var payload = {
              fullName: m.querySelector('#n-name').value.trim(),
              role: m.querySelector('#n-role').value,
              facultyId: Number(facSel.value),
              levelId: Number(lvlSel.value)
            };
            var errEl = m.querySelector('#n-err');
            if (!payload.fullName) { errEl.textContent = I18n.t('الاسم مطلوب.'); errEl.hidden = false; return; }
            Api.createUser(payload).then(function (res) {
              closeModal();
              toast(I18n.t('تم إنشاء الحساب:') + ' ' + (res.code || res.username || ''), 'success');
              reload({});
            }).catch(function (e) { errEl.textContent = e.message || I18n.t('تعذّر الإنشاء.'); errEl.hidden = false; });
          });
        }
      });
    });
  };

  VIEWS.faculties = async function (root) {
    var facs = await Api.faculties();
    var html = '<div class="grid-2">' + facs.map(function (f) {
      return '<div class="card"><div class="card-head"><div><h3><span class="code-chip">' + esc(f.code) + '</span> ' + esc(f.nameAr) + '</h3>' +
        '<div class="small muted">' + esc(f.nameEn) + ' · ' + I18n.t('كود') + ' ' + esc(f.code) + '</div></div></div>' +
        '<div class="row" style="gap:1.2rem;margin-bottom:.8rem">' +
        '<div><div class="small muted">' + I18n.t('الطلاب') + '</div><strong>' + nf(f.studentCount) + '</strong></div>' +
        '<div><div class="small muted">' + I18n.t('المقررات') + '</div><strong>' + nf(f.courseCount) + '</strong></div>' +
        '<div><div class="small muted">' + I18n.t('الهيئة') + '</div><strong>' + nf(f.staffCount) + '</strong></div></div>' +
        '<div class="table-wrap"><table class="table"><thead><tr><th>' + I18n.t('الفرقة') + '</th><th class="num">' + I18n.t('الطلاب') + '</th><th class="num">' + I18n.t('كلمة المرور') + '</th></tr></thead><tbody>' +
        f.levels.map(function (l) {
          return '<tr><td>' + esc(l.nameAr) + '</td><td class="num">' + nf(l.studentCount) + '</td>' +
            '<td class="num"><button class="btn btn-ghost btn-sm" type="button" data-level="' + l.id + '" data-label="' +
            esc(f.nameAr + ' · ' + l.nameAr) + '">' + I18n.t('إعادة تعيين') + '</button></td></tr>';
        }).join('') + '</tbody></table></div></div>';
    }).join('') + '</div>';
    root.innerHTML = html;

    root.querySelectorAll('[data-level]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        var levelId = btn.getAttribute('data-level');
        var label = btn.getAttribute('data-label');
        openModal({
          title: I18n.t('إعادة تعيين كلمة مرور الفرقة'),
          body: '<div class="notice notice-warn" style="margin-bottom:.9rem">' + I18n.t('هتغيّر كلمة مرور كل طلاب') + ' ' + '<strong>' + esc(label) +
            '</strong> (450 ' + I18n.t('طالب) لكلمة واحدة، وهيُطلب منهم تغييرها أول دخول.') + '</div>' +
            '<div class="field"><label for="rp-pass">' + I18n.t('كلمة المرور الجديدة') + '</label><input id="rp-pass" type="text" value="Oust@2026"></div>' +
            '<p id="rp-err" class="form-error" hidden></p>',
          footer: '<button class="btn btn-ghost" type="button" data-close="1">' + I18n.t('إلغاء') + '</button>' +
            '<button class="btn btn-primary" type="button" id="rp-save">' + I18n.t('تأكيد') + '</button>',
          onMount: function (m) {
            m.querySelector('#rp-save').addEventListener('click', function () {
              var pass = m.querySelector('#rp-pass').value;
              var errEl = m.querySelector('#rp-err');
              if (pass.length < 8) { errEl.textContent = I18n.t('لازم 8 حروف على الأقل.'); errEl.hidden = false; return; }
              Api.resetLevelPassword(levelId, pass).then(function (res) {
                closeModal();
                toast(I18n.t('تم تحديث كلمة مرور') + ' ' + nf(res.updated) + ' ' + I18n.t('حساب.'), 'success');
              }).catch(function (e) { errEl.textContent = e.message || I18n.t('تعذّر التحديث.'); errEl.hidden = false; });
            });
          }
        });
      });
    });
  };


  /* ----------------------------- الامتحانات ----------------------------- */
  var EXAM_TYPES = [
    { code: 'Final', label: I18n.t('فاينل') },
    { code: 'Midterm', label: I18n.t('ميدتيرم') },
    { code: 'Practical', label: I18n.t('عملي') },
    { code: 'Oral', label: I18n.t('شفوي') },
    { code: 'ProjectDelivery', label: I18n.t('تسليم مشروع') }
  ];

  VIEWS.exams = async function (root) {
    // عنوان الصفحة حسب الدور: الإدارة بتدير المواعيد، والطالب بيقرا جدوله.
    var titleEl = document.getElementById('page-title');
    if (titleEl) titleEl.textContent = state.user.role === 'Admin' ? I18n.t('إدارة الامتحانات') : I18n.t('جدول الامتحانات');
    if (state.user.role === 'Admin') return examsAdmin(root);
    return examsStudent(root);
  };

  async function examsStudent(root) {
    var data = await Api.examsMine();
    var exams = data.exams || [];
    var pending = data.notAnnounced || [];

    var html = '<div class="card"><div class="card-head"><h3>' + I18n.t('امتحاناتي') + '</h3>' +
      '<span class="badge badge-muted">' + nf(exams.length) + ' ' + I18n.t('امتحان') + '</span></div>';

    if (!exams.length) {
      html += '<div class="empty">' + I18n.t('لم يُعلن جدول الامتحانات لمقرراتك بعد. هيظهر هنا أول ما الإدارة تنشره.') + '</div>';
    } else {
      html += '<div class="table-wrap"><table class="table"><thead><tr>' +
        '<th>' + I18n.t('المقرر') + '</th><th>' + I18n.t('النوع') + '</th><th>' + I18n.t('التاريخ') + '</th><th>' + I18n.t('من - إلى') + '</th><th>' + I18n.t('القاعة') + '</th>' +
        '<th class="num">' + I18n.t('باقي أيام') + '</th><th>' + I18n.t('تنبيه') + '</th></tr></thead><tbody>' +
        exams.map(function (e) {
          var soon = e.daysRemaining >= 0 && e.daysRemaining <= 3;
          var days = e.daysRemaining < 0 ? I18n.t('انتهى') : (e.daysRemaining === 0 ? I18n.t('النهاردة') : nf(e.daysRemaining));
          return '<tr><td><span class="code-chip">' + esc(e.courseCode) + '</span> ' + esc(e.courseName) + '</td>' +
            '<td>' + esc(e.type) + '</td>' +
            '<td class="nowrap">' + esc(e.date) + '</td>' +
            '<td class="nowrap">' + esc(e.startTime) + ' - ' + esc(e.endTime) + '</td>' +
            '<td>' + esc(e.room || '—') + '</td>' +
            '<td class="num">' + (soon ? '<strong>' + days + '</strong>' : days) + '</td>' +
            '<td>' + (e.clashWith ? '<span class="badge badge-red">' + I18n.t('تعارض مع') + ' ' + esc(e.clashWith) + '</span>' : '') + '</td></tr>';
        }).join('') + '</tbody></table></div>';
    }

    if (pending.length) {
      html += '<div class="card-head" style="margin-top:1rem"><h3>' + I18n.t('لم يُعلن بعد') + '</h3></div>' +
        '<ul class="list">' + pending.map(function (c) {
          return '<li><div><strong>' + esc(c.courseCode) + '</strong> ' + esc(c.courseName) +
            '<div class="small muted">' + I18n.t('لم يُعلن بعد') + '</div></div></li>';
        }).join('') + '</ul>';
    }
    html += '</div>';
    root.innerHTML = html;
  }

  function seatCell(e) {
    var seats = e.seats || [];
    if (!seats.length) return esc(e.room || '—');
    return '<div class="small">' + seats.map(function (g) {
      return '<div>' + esc(g.room) + ': ' + esc(g.fromCode || '—') + ' – ' + esc(g.toCode || '—') +
        ' <span class="muted">(' + nf(g.count) + ')</span></div>';
    }).join('') + '</div>';
  }

  async function examsAdmin(root) {
    var facs = await Api.faculties();
    var courses = await Api.courses();


    root.innerHTML =
      '<div class="card"><div class="card-head"><h3>' + I18n.t('الامتحانات') + '</h3>' +
      '<span class="small muted">' + I18n.t('الكلية ثم الفرقة ثم الترم — والتحقق بيحصل وقت الإدخال') + '</span></div>' +
      '<div class="row" style="gap:.6rem;flex-wrap:wrap">' +
      '<select id="ex-fac" class="input">' + facs.map(function (f) { return '<option value="' + f.id + '">' + esc(f.nameAr) + '</option>'; }).join('') + '</select>' +
      '<select id="ex-level" class="input"></select>' +
      '<select id="ex-sem" class="input"><option value="1">' + I18n.t('الترم الأول') + '</option><option value="2">' + I18n.t('الترم الثاني') + '</option></select>' +
      '</div></div>' +
      '<div class="card"><div class="card-head"><h3>' + I18n.t('إضافة امتحان') + '</h3></div>' +
      '<div class="row" style="gap:.6rem;flex-wrap:wrap;align-items:flex-end">' +
      '<div class="field"><label for="ex-course">' + I18n.t('المقرر') + '</label><select id="ex-course" class="input"></select></div>' +
      '<div class="field"><label for="ex-type">' + I18n.t('النوع') + '</label><select id="ex-type" class="input">' +
      EXAM_TYPES.map(function (t) { return '<option value="' + t.code + '">' + t.label + '</option>'; }).join('') + '</select></div>' +
      '<div class="field"><label for="ex-date">' + I18n.t('التاريخ (يوم/شهر/سنة)') + '</label><input id="ex-date" class="input" type="text" inputmode="numeric" placeholder="15/01/2027" style="width:9rem"></div>' +
      '<div class="field"><label for="ex-start">' + I18n.t('من') + '</label><input id="ex-start" class="input" type="text" inputmode="numeric" value="09:00" style="width:5rem"></div>' +
      '<div class="field"><label for="ex-end">' + I18n.t('إلى') + '</label><input id="ex-end" class="input" type="text" inputmode="numeric" value="11:00" style="width:5rem"></div>' +
      '<button class="btn btn-primary" type="button" id="ex-add">' + I18n.t('إضافة') + '</button></div>' +
      '<div class="field" style="margin-top:.9rem;max-width:34rem">' +
      '<label>' + I18n.t('القاعات') + ' ' + '<span id="ex-rooms-count" class="badge badge-muted">—</span></label>' +
      '<div id="ex-rooms" class="room-picker"></div></div>' +
      '<p id="ex-msg" class="form-error" hidden></p></div>' +

      '<div class="card"><div class="card-head"><h3>' + I18n.t('الجدول المسجّل') + '</h3><span id="ex-count" class="badge badge-muted"></span></div>' +
      '<div id="ex-list" class="muted">' + I18n.t('جارٍ التحميل') + '…</div></div>';

    var roomList = root.querySelector('#ex-rooms');
    var roomCountEl = root.querySelector('#ex-rooms-count');

    function pickedRooms() {
      return Array.prototype.slice.call(roomList.querySelectorAll('input[type=checkbox]'))
        .filter(function (c) { return c.checked; })
        .map(function (c) { return c.value; });
    }

    function paintRooms(list) {
      var keep = pickedRooms();
      roomList.innerHTML = list.length ? list.map(function (r) {
        return '<label class="room-row"><input type="checkbox" value="' + esc(r.name) + '"' +
          (keep.indexOf(r.name) >= 0 ? ' checked' : '') + '>' +
          '<span class="room-name">' + esc(r.name) + '</span>' +
          '<span class="small muted">' + nf(r.capacity) + ' ' + I18n.t('طالب') + '</span></label>';
      }).join('') : '<div class="small muted">' + I18n.t('لا توجد قاعة متاحة.') + '</div>';
      roomCountEl.textContent = I18n.t('القاعات المتاحة:') + ' ' + nf(list.length);
    }

    async function refreshRooms() {
      var f = currentFaculty();
      var d = root.querySelector('#ex-date').value.trim();
      var s1 = root.querySelector('#ex-start').value.trim();
      var e1 = root.querySelector('#ex-end').value.trim();
      try {
        var res = await Api.examRooms({ facultyId: f ? f.id : null, date: d, start: s1, end: e1 });
        paintRooms(res.rooms || [], !!res.filtered);
      } catch (e) { /* القايمة القديمة تفضل معروضة */ }
    }

    var facSel = root.querySelector('#ex-fac');
    var levelSel = root.querySelector('#ex-level');
    var semSel = root.querySelector('#ex-sem');
    var courseSel = root.querySelector('#ex-course');
    var listBox = root.querySelector('#ex-list');

    function currentFaculty() { return facs.filter(function (f) { return String(f.id) === facSel.value; })[0]; }
    function currentLevel() { var f = currentFaculty(); var l = f ? (f.levels || []).filter(function (x) { return String(x.id) === levelSel.value; })[0] : null; return l; }

    function fillLevels() {
      var f = currentFaculty();
      levelSel.innerHTML = (f ? f.levels : []).map(function (l) {
        return '<option value="' + l.id + '" data-number="' + l.number + '">' + esc(l.nameAr) + '</option>';
      }).join('');
    }

    function fillCourses() {
      var f = currentFaculty(); var l = currentLevel();
      var number = l ? l.number : 0;
      var mine = (courses || []).filter(function (c) {
        return String(c.facultyId) === String(f ? f.id : -1) && Number(c.levelNumber) === Number(number);
      });
      courseSel.innerHTML = mine.map(function (c) {
        return '<option value="' + c.id + '">' + esc(c.code) + ' — ' + esc(c.nameAr) + '</option>';
      }).join('') || '<option value="">' + I18n.t('لا توجد مقررات لهذه الفرقة') + '</option>';
    }

    async function loadList() {
      var f = currentFaculty(); var l = currentLevel();
      if (!f || !l) { listBox.textContent = I18n.t('اختر الكلية والفرقة.'); return; }
      var res = await Api.exams(f.id, l.number, semSel.value);
      var rows = res.exams || [];
      root.querySelector('#ex-count').textContent = nf(rows.length) + ' ' + I18n.t('امتحان');
      if (!rows.length) { listBox.innerHTML = '<div class="empty">' + I18n.t('مفيش امتحانات مسجّلة للفرقة دي في الترم ده.') + '</div>'; return; }
      listBox.innerHTML = '<div class="table-wrap"><table class="table"><thead><tr>' +
        '<th>' + I18n.t('المقرر') + '</th><th>' + I18n.t('النوع') + '</th><th>' + I18n.t('التاريخ') + '</th><th>' + I18n.t('من - إلى') + '</th><th>' + I18n.t('القاعة') + '</th><th></th></tr></thead><tbody>' +
        rows.map(function (e) {
          return '<tr><td><span class="code-chip">' + esc(e.courseCode) + '</span> ' + esc(e.courseName) + '</td>' +
            '<td>' + esc(e.type) + '</td><td class="nowrap">' + esc(e.date) + '</td>' +
            '<td class="nowrap">' + esc(e.startTime) + ' - ' + esc(e.endTime) + '</td><td>' + seatCell(e) + '</td>' +
            '<td><button class="btn btn-danger btn-sm" type="button" data-del="' + e.id + '">' + I18n.t('حذف') + '</button></td></tr>';
        }).join('') + '</tbody></table></div>';

      listBox.querySelectorAll('[data-del]').forEach(function (b) {
        b.addEventListener('click', async function () {
          if (!window.confirm(I18n.t('حذف الامتحان ده؟'))) return;
          try { await Api.deleteExam(b.getAttribute('data-del')); toast(I18n.t('تم حذف الامتحان')); await loadList(); }
          catch (e) { toast(e.message || I18n.t('تعذّر الحذف'), 'danger'); }
        });
      });
    }

    ['#ex-date', '#ex-start', '#ex-end'].forEach(function (sel) {
      root.querySelector(sel).addEventListener('change', refreshRooms);
      root.querySelector(sel).addEventListener('blur', refreshRooms);
    });

    facSel.addEventListener('change', function () { fillLevels(); fillCourses(); refreshRooms(); loadList(); });
    levelSel.addEventListener('change', function () { fillCourses(); loadList(); });
    semSel.addEventListener('change', loadList);

    root.querySelector('#ex-add').addEventListener('click', async function () {
      var f = currentFaculty(); var l = currentLevel();
      var msg = root.querySelector('#ex-msg');
      msg.hidden = true;
      try {
        await Api.createExam({
          facultyId: f.id,
          level: l.number,
          semester: semSel.value,
          courseId: Number(courseSel.value),
          type: root.querySelector('#ex-type').value,
          date: root.querySelector('#ex-date').value,
          startTime: root.querySelector('#ex-start').value,
          endTime: root.querySelector('#ex-end').value,
          rooms: pickedRooms()
        });
        toast(I18n.t('تمت إضافة الامتحان'));
        await loadList();
        await refreshRooms();
      } catch (e) { msg.textContent = e.message || I18n.t('تعذّرت الإضافة.'); msg.hidden = false; }
    });

    fillLevels(); fillCourses(); await refreshRooms(); await loadList();
  }

  VIEWS.chat = async function (root) {
    var rooms = await Api.chatRooms();
    state.rooms = rooms;
    if (!rooms.length) { root.innerHTML = '<div class="card empty"><h3>' + I18n.t('لا توجد رومات متاحة') + '</h3></div>'; return; }
    var activeId = state.params.id || rooms[0].id;
    var active = rooms.filter(function (r) { return String(r.id) === String(activeId); })[0] || rooms[0];

    root.innerHTML =
      '<div class="chat-layout">' +
        '<div class="chat-rooms"><div class="chat-rooms-head">' + I18n.t('الرومات (') + rooms.length + ')</div>' +
        rooms.map(function (r) {
          return '<button type="button" class="room-item' + (r.id === active.id ? ' active' : '') + '" data-room="' + r.id + '">' +
            esc(r.name) + '<small>' + (r.lastMessage ? esc(label(r.lastMessage.senderName)) + ': ' + esc(String(r.lastMessage.body).slice(0, 40)) : I18n.t('لا توجد رسائل')) + '</small></button>';
        }).join('') + '</div>' +
        '<div class="chat-panel">' +
          '<div class="chat-head"><h3>' + esc(active.name) + '</h3>' +
            '<span class="badge badge-muted">' + (active.type === 'faculty' ? I18n.t('روم كلية') : I18n.t('روم فرقة')) + '</span>' +
            '<div class="row-end"><span class="small muted" id="chat-count">—</span></div></div>' +
          '<div class="chat-body" id="chat-body"><div class="empty small">' + I18n.t('جارٍ تحميل الرسائل') + '…</div></div>' +
          '<form class="chat-form" id="chat-form">' +
            '<input type="text" id="chat-input" placeholder="' + I18n.t('اكتب رسالتك') + '…" autocomplete="off" maxlength="1000">' +
            '<button class="btn btn-primary" type="submit">' + I18n.t('إرسال') + '</button>' +
          '</form>' +
        '</div>' +
      '</div>';

    root.querySelectorAll('[data-room]').forEach(function (b) {
      b.addEventListener('click', function () { navigate('chat', { id: b.getAttribute('data-room') }, true); });
    });

    var body = root.querySelector('#chat-body');
    var countEl = root.querySelector('#chat-count');

    function paint(msgs) {
      countEl.textContent = msgs.length + ' ' + I18n.t('رسالة');
      if (!msgs.length) { body.innerHTML = '<div class="empty small">' + I18n.t('لا توجد رسائل. ابدأ المحادثة.') + '</div>'; return; }
      var nearBottom = body.scrollHeight - body.scrollTop - body.clientHeight < 60;
      body.innerHTML = msgs.map(function (m) {
        var mine = m.mine || (state.user && m.senderId === state.user.id);
        return '<div class="msg' + (mine ? ' mine' : '') + '">' +
          '<span class="msg-meta">' + esc(label(m.senderName)) + ' · ' + esc(I18n.t(ROLE_LABEL[m.senderRole] || m.senderRole)) + ' · ' + esc(fmtTime(m.sentAt)) + '</span>' +
          '<span class="msg-body">' + esc(m.body) + '</span></div>';
      }).join('');
      if (nearBottom) body.scrollTop = body.scrollHeight;
    }

    function load() {
      return Api.chatMessages(active.id).then(paint).catch(function (e) {
        body.innerHTML = '<div class="notice notice-danger">' + esc(e.message || I18n.t('تعذّر تحميل الرسائل')) + '</div>';
      });
    }

    await load();
    body.scrollTop = body.scrollHeight;

    root.querySelector('#chat-form').addEventListener('submit', function (e) {
      e.preventDefault();
      var input = root.querySelector('#chat-input');
      var text = input.value.trim();
      if (!text) return;
      input.value = '';
      Api.sendMessage(active.id, text).then(function () { return load(); })
        .catch(function (err) { toast(err.message || I18n.t('تعذّر الإرسال.'), 'error'); });
    });

    if (!Api.isDemo()) {
      state.poll = setInterval(load, 6000);
    }
  };

  VIEWS.advisor = async function (root) {
    var user = state.user;
    if (!state.advisor.length) {
      state.advisor = [{
        who: 'bot',
        text: I18n.t('أهلاً') + ' ' + (user.fullName || '') + '\n' + I18n.t('أنا مستشارك الدراسي. اسألني عن أي موضوع في مقرراتك، أو خليني أقترح عليك مواد الترم الجاي، أو أراجع جدولك.'),
        suggestions: [I18n.t('اشرحلي المكدس والطابور'), I18n.t('اقترح مواد الترم الجاي'), I18n.t('في تعارض في جدولي؟'), I18n.t('إزاي أحسّن معدلي؟')]
      }];
    }

    root.innerHTML =
      '<div class="advisor-layout">' +
        '<div class="advisor-panel">' +
          '<div class="advisor-body" id="ai-body"></div>' +
          '<div class="advisor-chips" id="ai-chips"></div>' +
          '<form class="advisor-form" id="ai-form">' +
            '<input type="text" id="ai-input" placeholder="' + I18n.t('اكتب سؤالك') + '… ' + I18n.t('مثال: اشرحلي التطبيع في قواعد البيانات"') + ' ' + 'autocomplete="off" maxlength="500">' +
            '<button class="btn btn-primary" type="submit">' + I18n.t('إرسال') + '</button>' +
          '</form>' +
        '</div>' +
        '<div class="card"><div class="card-head"><h3>' + I18n.t('المستشار بيشتغل إزاي؟') + '</h3></div>' +
          '<p class="small muted">' + I18n.t('المستشار بيقرأ مقررات فرقتك ومحاورها، ودرجاتك، وجدولك، وبعدها يبني إجابته. شغال من غير أي مفتاح خارجي؛ ولو الأدمن ضبط مفتاح مزوّد خارجي في الباك إند بيستخدمه تلقائيًا.') + '</p>' +
          '<ul class="list small">' +
            '<li>' + I18n.t('شرح المواضيع من محاور المقرر') + '</li>' +
            '<li>' + I18n.t('اقتراح مواد بمراعاة المتطلبات السابقة') + '</li>' +
            '<li>' + I18n.t('كشف تعارض الجدول واقتراح حل') + '</li>' +
            '<li>' + I18n.t('تحليل الدرجات وخطة مذاكرة') + '</li>' +
          '</ul></div>' +
      '</div>';

    var body = root.querySelector('#ai-body');
    var chips = root.querySelector('#ai-chips');

    function paint() {
      body.innerHTML = state.advisor.map(function (m) {
        if (m.who === 'user') return '<div class="ai-msg user">' + esc(m.text) + '</div>';
        if (m.typing) {
          return '<div class="ai-msg bot"><span class="typing"><i></i><i></i><i></i></span></div>';
        }
        var html = '<div class="ai-msg bot">' + (m.text ? fmtAi(m.text) : '');
        if (m.bullets && m.bullets.length) {
          html += '<ul class="ai-lines">' + m.bullets.map(function (b) { return '<li>' + fmtAi(b) + '</li>'; }).join('') + '</ul>';
        }
        html += '</div>';
        return html;
      }).join('');
      var last = state.advisor[state.advisor.length - 1];
      chips.innerHTML = (last && last.suggestions ? last.suggestions : []).map(function (s) {
        return '<button type="button" class="chip-btn" data-suggest="' + esc(s) + '">' + esc(s) + '</button>';
      }).join('');
      chips.querySelectorAll('[data-suggest]').forEach(function (b) {
        b.addEventListener('click', function () { send(b.getAttribute('data-suggest')); });
      });
      body.scrollTop = body.scrollHeight;
    }

    function send(text) {
      var msg = String(text || '').trim();
      if (!msg) return;
      state.advisor.push({ who: 'user', text: msg });
      state.advisor.push({ who: 'bot', typing: true, text: '' });
      paint();
      body.scrollTop = body.scrollHeight;
      Api.askAi(msg).then(function (res) {
        state.advisor.pop();
        state.advisor.push({
          who: 'bot',
          text: res.answer || '',
          bullets: res.bullets || [],
          suggestions: res.suggestions || []
        });
        paint();
      }).catch(function (e) {
        state.advisor.pop();
        state.advisor.push({ who: 'bot', text: I18n.t('حصل خطأ:') + ' ' + (e.message || I18n.t('تعذّر الاتصال.')), bullets: [] });
        paint();
      });
    }

    paint();
    root.querySelector('#ai-form').addEventListener('submit', function (e) {
      e.preventDefault();
      var input = root.querySelector('#ai-input');
      var v = input.value;
      input.value = '';
      send(v);
    });
  };



  /* حالة الحضور من النسبة: 85+ منتظم، 75+ مقبول، 60+ تحت الحد، أقل من 60 معرض للحرمان. */
  function attStatus(percent) {
    var p = Number(percent) || 0;
    if (p >= 85) return { label: I18n.t('منتظم'), cls: 'badge-green' };
    if (p >= 75) return { label: I18n.t('مقبول'), cls: 'badge-muted' };
    if (p >= 60) return { label: I18n.t('تحت الحد'), cls: 'badge-gold' };
    return { label: I18n.t('معرض للحرمان'), cls: 'badge-red' };
  }
  /* -------------------------- الحضور والغياب -------------------------- */
  VIEWS.attendance = async function (root) {
    var u = state.user;
    root.innerHTML = '<div class="card"><div class="muted">' + I18n.t('جارٍ التحميل') + '…</div></div>';

    if (u.role === 'Student') {
      var data = await Api.attendanceMine();
      var rows = (data.courses || []).map(function (c) {
        var cls = c.belowMinimum ? 'notice notice-danger' : '';
        return '<tr class="' + cls + '"><td>' + esc(c.code) + ' — ' + esc(c.nameAr) + '</td>' +
          '<td class="num"><span dir="ltr">' + nf(c.lectureAbsences) + ' / ' + nf(c.lectureSessions) + '</span></td>' +
          '<td class="num">' + c.lecturePercent + '%</td>' +
          '<td class="num"><span dir="ltr">' + nf(c.sectionAbsences) + ' / ' + nf(c.sectionSessions) + '</span></td>' +
          '<td class="num">' + c.sectionPercent + '%</td>' +
          '<td class="num"><strong>' + c.percent + '%</strong></td>' +
          '<td class="num">' + (100 - Number(c.percent)).toFixed(1) + '%</td>' +
          '<td><span class="badge ' + attStatus(c.percent).cls + '">' + attStatus(c.percent).label + '</span></td></tr>';
      }).join('');

      root.innerHTML =
        '<div class="card"><div class="card-head"><h3>' + I18n.t('نسب الحضور') + '</h3>' +
          '<span class="pill">' + I18n.t('الحد الأدنى') + ' ' + nf(data.minimum) + '%</span></div>' +
          (data.belowMinimumCount ? '<div class="notice notice-danger">' + I18n.t('عندك') + ' ' + nf(data.belowMinimumCount) + ' ' + I18n.t('مقرر تحت الحد الأدنى. راجع شؤون الطلاب.') + '</div>' : '') +
          '<div class="table-wrap"><table class="table"><thead><tr>' +
            '<th>' + I18n.t('المقرر') + '</th><th>' + I18n.t('غياب المحاضرة') + '</th><th>' + I18n.t('النسبة') + '</th><th>' + I18n.t('غياب السكشنات') + '</th><th>' + I18n.t('النسبة') + '</th><th>' + I18n.t('نسبة الحضور') + '</th><th>' + I18n.t('نسبة الغياب') + '</th><th>' + I18n.t('الحالة') + '</th>' +
          '</tr></thead><tbody>' + (rows || '<tr><td colspan="8">' + I18n.t('لا توجد بيانات.') + '</td></tr>') + '</tbody></table></div>' +
          '<p class="small muted">' + I18n.t('الحضور بيتسجل من الدكتور (محاضرة) والمعيد (السكشن).') + ' ' + I18n.t('الطالب بيشوف النسبة بس.') + '</p>' +
        '</div>';
      return;
    }

    // الدكتور/المعيد: يختار محاضرة أو سكشن ويشوف كشف الحضور
    var isDoctor = state.user.role === 'Doctor';
    var mine = isDoctor ? await Api.lecturesMine() : await Api.schedule();
    mine = mine || [];
    if (!mine.length) {
      root.innerHTML = '<div class="card"><div class="muted">' + I18n.t('لا توجد') + ' ' + (isDoctor ? I18n.t('محاضرات') : I18n.t('سكشنات')) + ' ' + I18n.t('مسندة إليك.') + '</div></div>';
      return;
    }

    // خريطة الكلية لكل مقرر: كل سطر في الخانة بيقول تابع لأنهي كلية.
    var facultyOf = {};
    try {
      var facs = await Api.faculties();
      var facName = {};
      (facs || []).forEach(function (f) { facName[f.id] = label(f.nameAr, ''); });
      (await Api.courses() || []).forEach(function (c) { facultyOf[c.code] = facName[c.facultyId] || ''; });
    } catch (e) { /* لو القايمة مش متاحة، السطر بيفضل من غير كلية */ }

    var options = mine.map(function (s) {
      // المحاضرة للدكتور والسكشن للمعيد، وكل سطر بيقول يومه وساعته وتبع أنهي كلية.
      var when = [s.day, s.startTime].filter(Boolean).join(' ');
      // القاعة بتميّز سكشنين لنفس المقرر في نفس اليوم والساعة
      var where = s.room ? ' · ' + I18n.t('قاعة') + ' ' + s.room : '';
      var kind = (isDoctor ? I18n.t('محاضرة') : I18n.t('سكشن')) + (when ? ' ' + when : '') + where;
      var name = s.courseName ? ' — ' + s.courseName : '';
      var fac = facultyOf[s.courseCode] ? ' · ' + facultyOf[s.courseCode] : '';
      return '<option value="' + s.id + '">' + esc(s.courseCode + name + fac + ' · ' + kind) + '</option>';
    }).join('');

    root.innerHTML =
      '<div class="card"><div class="card-head"><h3>' + I18n.t('كشف الحضور') + '</h3>' +
        '<select id="att-section" class="input">' + options + '</select></div>' +
        '<div id="att-body" class="muted">' + I18n.t('اختار سكشن.') + '</div></div>';

    var select = root.querySelector('#att-section');
    var body = root.querySelector('#att-body');

    // staged: الحالات اللي اتظبطت بالزر الجماعي ولسه ما اتحفظتش (بتتراجع بزرار واحد)
    var staged = {};

    function render(data) {
      var rows = (data.rows || []).map(function (r) {
        var st = staged[r.enrollmentId] !== undefined ? staged[r.enrollmentId] : r.sessionStatus;
        var stateBadge = st === 'Absent' ? '<span class="badge badge-red">' + I18n.t('غائب') + '</span>'
          : st === 'Present' ? '<span class="badge badge-gold">' + I18n.t('حاضر') + '</span>'
          : st === 'Excused' ? '<span class="badge">' + I18n.t('غياب بعذر') + '</span>'
          : '<span class="muted">—</span>';
        return '<tr><td class="att-code">' + esc(r.code) + '</td><td>' + esc(label(r.fullName)) + '</td>' +
          '<td class="num att-count">' + nf(r.lectureAbsences) + '</td><td class="num att-count">' + nf(r.sectionAbsences) + '</td>' +
          '<td class="num"><strong>' + r.percent + '%</strong></td>' +
          '<td class="num">' + (100 - Number(r.percent)).toFixed(1) + '%</td>' +
          '<td>' + stateBadge + '</td>' +
          '<td><span class="badge ' + attStatus(r.percent).cls + '">' + attStatus(r.percent).label + '</span></td>' +
          '<td class="nowrap">' +
            '<button class="btn btn-ghost' + (st === 'Absent' ? ' is-active' : '') + '" data-mark="Absent" data-enrollment="' + r.enrollmentId + '">' + I18n.t('غياب') + '</button> ' +
            '<button class="btn btn-ghost' + (st === 'Present' ? ' is-active' : '') + '" data-mark="Present" data-enrollment="' + r.enrollmentId + '">' + I18n.t('حضور') + '</button>' +
          '</td></tr>';
      }).join('');

      var pending = Object.keys(staged).length;
      var toolbar = '<div class="row" style="gap:.5rem;align-items:center;margin-bottom:.7rem">' +
        '<button class="btn btn-ghost btn-sm" type="button" data-bulk="Present">' + I18n.t('الكل حاضر') + '</button>' +
        '<button class="btn btn-ghost btn-sm" type="button" data-bulk="Absent">' + I18n.t('الكل غائب') + '</button>' +
        (pending
          ? '<span class="badge badge-gold">' + nf(pending) + ' ' + I18n.t('تغيير لسه ما اتحفظش') + '</span>' +
            '<button class="btn btn-primary btn-sm" type="button" id="bulk-save">' + I18n.t('حفظ التغييرات') + '</button>' +
            '<button class="btn btn-danger btn-sm" type="button" id="bulk-clear" title="' + I18n.t('يمسح كل العلامات اللي لسه ما اتحفظتش ويرجّع الكشف زي ما كان"') + '>' + I18n.t('مسح الكل') + '</button>'
          : '<span class="small muted">' + I18n.t('الزر الجماعي بيعلّم الكل، ولسه بيتحفظ لحد ما تدوس حفظ.') + '</span>') +
        '</div>';

      body.innerHTML = toolbar + '<div class="table-wrap"><table class="table"><thead><tr>' +
        '<th class="att-code">' + I18n.t('الكود') + '</th><th>' + I18n.t('الاسم') + '</th><th class="att-count">' + I18n.t('غياب محاضرة') + '</th><th class="att-count">' + I18n.t('غياب السكشنات') + '</th><th>' + I18n.t('نسبة الحضور') + '</th><th>' + I18n.t('نسبة الغياب') + '</th><th>' + I18n.t('حالة اليوم') + '</th><th>' + I18n.t('حالة الحضور') + '</th><th>' + I18n.t('غياب / حضور') + '</th>' +
        '</tr></thead><tbody>' + rows + '</tbody></table></div>';

      body.querySelectorAll('[data-mark]').forEach(function (btn) {
        btn.addEventListener('click', async function () {
          var status = btn.getAttribute('data-mark');
          var enrollId = Number(btn.getAttribute('data-enrollment'));
          body.querySelectorAll('[data-mark]').forEach(function (b) { b.disabled = true; });
          try {
            await Api.recordAttendance({
              enrollmentId: enrollId,
              kind: state.user.role === 'Doctor' ? 'Lecture' : 'Section',
              status: status
            });
            delete staged[enrollId];
            toast(status === 'Absent' ? I18n.t('تم تسجيل الغياب') : I18n.t('تم تسجيل الحضور'));
            await loadSection();
          } catch (e) {
            toast(e.message || I18n.t('تعذّر تسجيل الحضور والغياب'), 'danger');
          } finally {
            body.querySelectorAll('[data-mark]').forEach(function (b) { b.disabled = false; });
          }
        });
      });

      body.querySelectorAll('[data-bulk]').forEach(function (btn) {
        btn.addEventListener('click', function () {
          var status = btn.getAttribute('data-bulk');
          (data.rows || []).forEach(function (r) { staged[r.enrollmentId] = status; });
          render(data);
        });
      });

      var saveBtn = body.querySelector('#bulk-save');
      if (saveBtn) saveBtn.addEventListener('click', async function () {
        var items = Object.keys(staged).map(function (id) {
          return { enrollmentId: Number(id), status: staged[id] };
        });
        saveBtn.disabled = true;
        try {
          var res = await Api.recordAttendanceBulk({
            kind: state.user.role === 'Doctor' ? 'Lecture' : 'Section',
            items: items
          });
          staged = {};
          toast(I18n.t('تم حفظ') + ' ' + nf(res.saved || items.length) + ' ' + I18n.t('طالب'));
          await loadSection();
        } catch (e) {
          toast(e.message || I18n.t('تعذّر حفظ الحضور'), 'danger');
          saveBtn.disabled = false;
        }
      });

      // «مسح الكل»: تصفير الكشف من غير أي كتابة في الداتا — بيمسح العلامات اللي
      // لسه ما اتحفظتش بس، فالكشف يرجع زي ما كان بالظبط (بحضوره المحفوظ لو موجود).
      var clearBtn = body.querySelector('#bulk-clear');
      if (clearBtn) clearBtn.addEventListener('click', function () {
        staged = {};
        render(data);
        toast(I18n.t('اتمسحت العلامات اللي لسه ما اتحفظتش. الكشف زي ما كان.'));
      });
    }

    async function loadSection() {
      body.innerHTML = '<div class="muted">' + I18n.t('جارٍ التحميل') + '…</div>';
      var data = isDoctor ? await Api.attendanceLecture(select.value) : await Api.attendanceSection(select.value);
      staged = {};
      render(data);
    }

    select.addEventListener('change', loadSection);
    await loadSection();
  };

  VIEWS.profile = async function (root) {
    var u = state.user;
    root.innerHTML =
      '<div class="grid-2">' +
        '<div class="card"><div class="card-head"><h3>' + I18n.t('بياناتي') + '</h3></div>' +
          '<dl class="kv">' +
            '<dt>' + I18n.t('الاسم') + '</dt><dd>' + esc(u.fullName) + '</dd>' +
            '<dt>' + I18n.t('الكود') + '</dt><dd class="mono">' + esc(u.code || u.username) + '</dd>' +
            '<dt>' + I18n.t('الدور') + '</dt><dd>' + esc(I18n.t(ROLE_LABEL[u.role] || u.role)) + '</dd>' +
            '<dt>' + I18n.t('الكلية') + '</dt><dd>' + esc((I18n.isEn() ? (u.facultyNameEn || u.facultyName) : u.facultyName) || '—') + '</dd>' +
            '<dt>' + I18n.t('الفرقة') + '</dt><dd>' + esc(u.levelName || '—') + '</dd>' +
            '<dt>' + I18n.t('البريد') + '</dt><dd class="small">' + esc(u.email || '—') + '</dd>' +
          '</dl>' +
          '<div class="notice notice-info" style="margin-top:1rem">' + I18n.t('وضع التشغيل الحالي:') + ' <strong>' +
            (Api.isDemo() ? I18n.t('بيانات تجريبية محلية') : I18n.t('متصل بخادم') + ' ' + esc(Api.base)) + '</strong></div>' +
        '</div>' +
        '<div class="card"><div class="card-head"><h3>' + I18n.t('لغة الواجهة') + '</h3></div>' +
          '<p class="small muted">' + I18n.t('اللغة بتتحفظ مع حسابك، والواجهة بتتغيّر على طول.') + '</p>' +
          '<div class="row" style="gap:.5rem">' +
            '<button class="btn ' + (I18n.isEn() ? '' : 'btn-primary') + '" type="button" id="lang-ar">' + I18n.t('العربية') + '</button>' +
            '<button class="btn ' + (I18n.isEn() ? 'btn-primary' : '') + '" type="button" id="lang-en">' + I18n.t('الإنجليزية') + '</button>' +
          '</div>' +
        '</div>' +
        '<div class="card"><div class="card-head"><h3>' + I18n.t('كلمة المرور') + '</h3></div>' +
          '<p class="small muted">' + I18n.t('كلمة المرور الموحّدة للفرقة معروفة لأكتر من طالب، فغيّرها لكلمة خاصة بيك.') + '</p>' +
          '<button class="btn btn-primary" type="button" id="btn-change-pw">' + I18n.t('تغيير كلمة المرور') + '</button>' +
        '</div>' +
      '</div>';

    function pickLang(code) {
      Api.setLanguage(code).then(function () {
        state.user.language = code;
        I18n.setLang(code);
        toast(I18n.t('تم تغيير اللغة'));
        buildNav(state.user.role);
        render();
      }).catch(function (e) {
        toast((e && e.message) || I18n.t('تعذّر تغيير اللغة'), 'error');
      });
    }
    root.querySelector('#lang-ar').addEventListener('click', function () { pickLang('ar'); });
    root.querySelector('#lang-en').addEventListener('click', function () { pickLang('en'); });
    root.querySelector('#btn-change-pw').addEventListener('click', function () { promptPasswordChange(false); });
  };

  /* ------------------------------ التشغيل ------------------------------ */

  function wireLogin() {
    document.getElementById('login-form').addEventListener('submit', function (e) {
      e.preventDefault();
      var u = document.getElementById('login-username').value;
      var p = document.getElementById('login-password').value;
      if (!u || !p) { showLoginError(I18n.t('اكتب الرقم الجامعي وكلمة المرور.')); return; }
      doLogin(u, p);
    });

    document.querySelectorAll('[data-fill]').forEach(function (b) {
      b.addEventListener('click', function () {
        document.getElementById('login-username').value = b.getAttribute('data-fill');
        document.getElementById('login-password').value = b.getAttribute('data-pass');
        showLoginError('');
      });
    });

  }

  function wireShell() {
    document.getElementById('btn-logout').addEventListener('click', logout);
    document.getElementById('btn-menu').addEventListener('click', function () {
      document.getElementById('sidebar').classList.toggle('open');
    });
    window.addEventListener('hashchange', function () {
      if (!state.user) return;
      var hash = (location.hash || '').replace(/^#\/?/, '');
      var parts = hash.split('/');
      var view = parts[0] || 'dashboard';
      var params = {};
      if (parts[1]) {
        if (view === 'chat') params.id = parts[1];
        else if (view === 'grades') params.sectionId = parts[1];
      }
      if (state.view === view && view === 'grades' && params.sectionId) {
        render(view, { sectionId: params.sectionId });
        return;
      }
      render(view, params);
    });
  }

  /* دخول سريع للعرض التجريبي: ?demo=CS-1-0001&view=grades (بيشتغل في وضع الديمو فقط) */
  function demoAutoLogin() {
    if (!Api.isDemo()) return null;
    var params = new URLSearchParams(location.search);
    var code = params.get('demo');
    if (!code) return null;
    var pass = DemoData.tempPasswordFor(code);
    return { code: code, pass: pass, view: params.get('view') };
  }

  function logBootError(where, err) {
    try { console.error('[boot] ' + where, err); } catch (e) { /* مفيش حاجة نقدر نعملها */ }
  }

  /* بينفّذ خطوة تشغيل؛ لو رمت خطأ بيتسجل والباقي بيكمل. */
  function safe(where, fn) {
    try { fn(); } catch (err) { logBootError(where, err); }
  }

  window.addEventListener('error', function (e) { logBootError('window', e.error || e.message); });
  window.addEventListener('unhandledrejection', function (e) { logBootError('promise', e.reason); });

  function init() {
    modalRoot = document.getElementById('modal-root');
    // كل خطوة في التشغيل لوحدها: أي واحدة تفشل بتتسجل والباقي بيكمل.
    safe('wireLogin', wireLogin);
    safe('wireShell', wireShell);

    /* ?api=http://localhost:5080 — ربط سريع بخادم من الرابط */
    var apiParam = new URLSearchParams(location.search).get('api');
    if (apiParam) Api.setConfig({ base: apiParam, mode: 'api' });

    Api.init().then(function (mode) {
      setModeBadge(mode);
      var hint = document.getElementById('demo-hint');
      if (hint) hint.hidden = mode === 'api';
      return Api.restore();
    }).then(function (user) {
      if (user) { enterApp(user); return; }
      var auto = demoAutoLogin();
      if (auto) {
        return Api.login(auto.code, auto.pass).then(function (res) {
          enterApp(res.user);
          if (auto.view) navigate(auto.view, {}, true);
        }).catch(function () { /* تجاهل: المستخدم يدخل يدوي */ });
      }
    }).catch(function (err) {
      logBootError('boot', err);
      setModeBadge(Api.offline ? 'api' : 'demo');
    });

    // أمان أخير: لو الشارة فضلت على «جارٍ التحميل…» لأي سبب، بتستقر بعد 8 ثواني.
    setTimeout(function () {
      var badge = document.getElementById('mode-badge');
      if (badge && /جارٍ التحميل/.test(badge.textContent || '')) setModeBadge(Api.offline ? 'api' : 'demo');
    }, 8000);
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }

  global.App = { navigate: navigate, toast: toast };
})(window);
