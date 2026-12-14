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
    return d.toLocaleDateString('ar-EG', { day: '2-digit', month: '2-digit', year: 'numeric' });
  }

  function fmtAi(text) {
    return esc(text).replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>').replace(/\n/g, '<br>');
  }

  var ROLE_LABEL = { Admin: 'إدارة النظام', Student: 'طالب', Doctor: 'دكتور', Ta: 'معيد' };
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
          '<button type="button" class="modal-close" data-close="1" aria-label="إغلاق">×</button></div>' +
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
      { id: 'dashboard', label: 'لوحة التحكم', icon: 'home' },
      { id: 'courses', label: 'موادي', icon: 'book' },
      { id: 'schedule', label: 'الجدول الدراسي', icon: 'calendar' },
      { id: 'exams', label: 'جدول الامتحانات', icon: 'calendar' },
      { id: 'grades', label: 'درجاتي', icon: 'chart' },
      { id: 'advisor', label: 'المستشار الذكي', icon: 'bot' },
      { id: 'attendance', label: 'الحضور والغياب', icon: 'calendar' },
      { id: 'warnings', label: 'الإنذارات والرسوم', icon: 'alert' },
      { id: 'chat', label: 'شات الطلاب', icon: 'chat' },
      { id: 'profile', label: 'حسابي', icon: 'user' }
    ],
    Doctor: [
      { id: 'dashboard', label: 'لوحة التحكم', icon: 'home' },
      { id: 'courses', label: 'مقرراتي', icon: 'book' },
      { id: 'grades', label: 'رصد الدرجات', icon: 'chart' },
      { id: 'advisor', label: 'المستشار الذكي', icon: 'bot' },
      { id: 'warn', label: 'إنذار أكاديمي', icon: 'alert' },
      { id: 'attendance', label: 'حضور المحاضرات', icon: 'calendar' },
      { id: 'chat', label: 'رومات الكلية', icon: 'chat' },
      { id: 'profile', label: 'حسابي', icon: 'user' }
    ],
    Ta: [
      { id: 'dashboard', label: 'لوحة التحكم', icon: 'home' },
      { id: 'courses', label: 'المقررات', icon: 'book' },
      { id: 'grades', label: 'رصد درجات Section', icon: 'chart' },
      { id: 'advisor', label: 'المستشار الذكي', icon: 'bot' },
      { id: 'warn', label: 'إنذار أكاديمي', icon: 'alert' },
      { id: 'attendance', label: 'حضور Sections', icon: 'calendar' },
      { id: 'chat', label: 'رومات الكلية', icon: 'chat' },
      { id: 'profile', label: 'حسابي', icon: 'user' }
    ],
    Admin: [
      { id: 'dashboard', label: 'لوحة التحكم', icon: 'home' },
      { id: 'faculties', label: 'الكليات والفرق', icon: 'building' },
      { id: 'users', label: 'إدارة الحسابات', icon: 'users' },
      { id: 'fees', label: 'المصاريف الدراسية', icon: 'chart' },
      { id: 'warn', label: 'إنذار أكاديمي', icon: 'alert' },
      { id: 'courses', label: 'المقررات', icon: 'book' },
      { id: 'exams', label: 'الامتحانات', icon: 'calendar' },
      { id: 'chat', label: 'الرومات', icon: 'chat' },
      { id: 'profile', label: 'حسابي', icon: 'user' }
    ]
  };

  var TITLES = {
    dashboard: ['لوحة التحكم', 'نظرة سريعة على حالتك في النظام'],
    courses: ['المقررات', 'المقررات الدراسية ومكوّنات الدرجات'],
    schedule: ['الجدول الدراسي', 'مواعيد المحاضرات و Sections'],
    exams: ['جدول الامتحانات', 'مواعيد الامتحانات الرسمية'],
    grades: ['الدرجات', 'تفصيل الدرجات ومكوّنات كل مقرر'],
    fees: ['المصاريف الدراسية', 'حالة سداد المصاريف لكل طالب'],
    warnings: ['الإنذارات والرسوم', 'إنذاراتك الأكاديمية وحالة مصاريفك'],
    warn: ['إنذار أكاديمي', 'إرسال إنذار لطالب في مادة معيّنة'],
    advisor: ['المستشار الذكي', 'شرح المواضيع واختيار المواد ومراجعة الجدول'],
    chat: ['الشات', 'رومات الكلية والفرقة'],
    users: ['إدارة الحسابات', 'إنشاء وحذف حسابات الطلاب والهيئة المعاونة'],
    faculties: ['الكليات والفرق', 'هيكل الجامعة وإدارة كلمات المرور'],
    attendance: ['الحضور والغياب', 'نسبتك في كل مقرر مقابل الحد الأدنى 75%'],
    // عنوان شاشة الحضور بيتغيّر حسب الدور: الطالب بيشوف نسبته، والدكتور/المعيد بيسجّلوا.
    attendanceStaff: ['الحضور والغياب', 'سجّل حضور وغياب طلبة محاضراتك أو Sections'],
    profile: ['حسابي', 'بياناتك وكلمة المرور']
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
      badge.textContent = 'تعذّر الاتصال بالخادم';
      if (pill) { pill.className = 'pill demo'; pill.textContent = 'اتصال'; }
      return;
    }
    if (mode === 'api') {
      badge.className = 'badge badge-green';
      badge.textContent = 'متصل بالخادم';
      if (pill) { pill.className = 'pill api'; pill.textContent = 'API'; }
    } else {
      badge.className = 'badge badge-amber';
      badge.textContent = 'وضع العرض التجريبي';
      if (pill) { pill.className = 'pill demo'; pill.textContent = 'بيانات تجريبية'; }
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
    btn.textContent = 'جارٍ الدخول…';
    return Api.login(username, password).then(function (res) {
      enterApp(res.user);
    }).catch(function (err) {
      showLoginError(err && err.message ? err.message : 'تعذّر الدخول.');
    }).then(function () {
      btn.disabled = false;
      btn.textContent = 'دخول';
    });
  }

  function enterApp(user) {
    // أي حساب جديد يبدأ من صفحة بيضاء: ممنوع يورث محادثة المستشار أو روم الشات
    // من حساب تاني اتفتح على نفس المتصفح.
    if (!state.user || state.user.id !== user.id) resetSessionState();
    state.user = user;
    document.getElementById('login-view').classList.add('hidden');
    document.getElementById('app-view').classList.remove('hidden');
    document.getElementById('user-name').textContent = user.fullName || user.username;
    var meta = ROLE_LABEL[user.role] || user.role;
    if (user.facultyName) meta += ' · ' + user.facultyName;
    if (user.levelName) meta += ' · ' + user.levelName;
    document.getElementById('user-meta').textContent = meta;
    var roleBadge = document.getElementById('sidebar-role');
    roleBadge.className = 'badge ' + (ROLE_BADGE[user.role] || 'badge');
    roleBadge.textContent = ROLE_LABEL[user.role] || user.role;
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
      title: forced ? 'لازم تغيّر كلمة المرور' : 'تغيير كلمة المرور',
      body:
        (forced
          ? '<div class="notice notice-warn" style="margin-bottom:.9rem">كلمة المرور اللي بتستخدمها موحّدة لكل فرقة، فمحدش يعرفها غيرك. اختر كلمة مرور خاصة بيك دلوقتي.</div>'
          : '') +
        '<div class="field"><label for="pw-current">كلمة المرور الحالية</label>' +
        '<input id="pw-current" type="password" autocomplete="current-password"></div>' +
        '<div class="field"><label for="pw-new">كلمة المرور الجديدة (8 حروف على الأقل)</label>' +
        '<input id="pw-new" type="password" autocomplete="new-password"></div>' +
        '<div class="field"><label for="pw-new2">تأكيد كلمة المرور</label>' +
        '<input id="pw-new2" type="password" autocomplete="new-password"></div>' +
        '<p id="pw-error" class="form-error" hidden></p>',
      footer: (forced ? '' : '<button type="button" class="btn btn-ghost" data-close="1">إلغاء</button>') +
        '<button type="button" class="btn btn-primary" id="pw-save">حفظ</button>',
      onMount: function (root) {
        root.querySelector('#pw-save').addEventListener('click', function () {
          var cur = root.querySelector('#pw-current').value;
          var nw = root.querySelector('#pw-new').value;
          var nw2 = root.querySelector('#pw-new2').value;
          var errEl = root.querySelector('#pw-error');
          if (nw.length < 8) { errEl.textContent = 'كلمة المرور الجديدة لازم 8 حروف على الأقل.'; errEl.hidden = false; return; }
          if (nw !== nw2) { errEl.textContent = 'التأكيد غير مطابق.'; errEl.hidden = false; return; }
          Api.changePassword(cur, nw).then(function () {
            state.user.mustChangePassword = false;
            closeModal();
            toast('تم تغيير كلمة المرور.', 'success');
          }).catch(function (e) {
            errEl.textContent = e.message || 'تعذّر التغيير.';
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
        '<span class="nav-ico">' + icon(item.icon) + '</span><span>' + esc(item.label) + '</span></button>';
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
        toast('هذه الصفحة غير متاحة لحسابك.', 'danger');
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
    document.getElementById('page-title').textContent = meta[0];
    document.getElementById('page-subtitle').textContent = meta[1];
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
      // الفوكس للقارئ الشاشي من غير ما الصفحه تتزحلق تحت الهيدر
      root.focus({ preventScroll: true });
    }).catch(function (err) {
      if (token !== state.renderId) return;
      // 403 معناه الشاشة دي مش من صلاحيات الدور الحالي: رسالة عربية مفهومة بدل نص الخطأ.
      if (err && err.status === 403) {
        root.innerHTML = '<div class="card empty"><h3>هذه الصفحة ليست من صلاحياتك</h3>' +
          '<p class="muted">الشاشة دي متاحة لدور تاني. ارجع للوحة التحكم.</p></div>';
        return;
      }
      root.innerHTML = '<div class="notice notice-danger">تعذّر تحميل الصفحة: ' + esc(err && err.message ? err.message : err) + '</div>';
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
        if (!c.items || !c.items.length) html += '<div class="empty">لا توجد عناصر لعرضها.</div>';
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
      html += '<div class="card"><div class="card-head"><h3>حالة النظام</h3>' +
        '<span class="badge badge-muted">' + esc(data.semester || '') + '</span></div>' +
        '<dl class="kv">' +
        '<dt>الفرق</dt><dd>' + nf(ov.levels) + '</dd>' +
        '<dt>المقررات</dt><dd>' + nf(ov.coursesWithEnrollments) + ' مسجّلة</dd>' +
        '<dt>Sections</dt><dd>' + nf(ov.sections) + '</dd>' +
        '<dt>التسجيلات</dt><dd>' + nf(ov.enrollments) + '</dd>' +
        '<dt>الرومات</dt><dd>' + nf(ov.rooms) + ' · ' + nf(ov.messages) + ' رسالة</dd>' +
        '</dl></div>';
    }
    html += '</div>';
    root.innerHTML = html;
  };

  VIEWS.courses = async function (root) {
    var user = state.user;
    if (user.role === 'Student') {
      var items = await Api.myCourses();
      if (!items.length) { root.innerHTML = '<div class="card empty"><h3>لا توجد مقررات مسجّلة</h3><p>راجع شؤون الطلاب للتسجيل.</p></div>'; return; }
      root.innerHTML = '<div class="grid-2">' + items.map(function (c) {
        return '<div class="card"><div class="card-head"><div><h3>' + esc(c.nameAr) + '</h3>' +
          '<div class="course-code">' + esc(c.code) + ' · ' + c.creditHours + ' ساعات</div></div>' +
          '<div class="row-end"><span class="badge ' + (c.percent >= 60 ? 'badge-green' : 'badge-red') + '">' +
          c.percent.toFixed(1) + '% · ' + esc(c.letter) + '</span></div></div>' +
          '<dl class="kv"><dt>الدكتور</dt><dd>' + esc(c.doctorName || '—') + '</dd>' +
          '<dt>الموعد</dt><dd>' + esc(c.day || '—') + ' ' + esc(c.startTime || '') + '-' + esc(c.endTime || '') + '</dd>' +
          '<dt>القاعة</dt><dd>' + esc(c.room || '—') + '</dd></dl>' +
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
    root.innerHTML = '<div class="card"><div class="card-head"><h3>المقررات (' + nf(courses.length) + ')</h3></div>' +
      '<div class="table-wrap"><table class="table"><thead><tr>' +
      '<th>الكود</th><th>المقرر</th><th class="num">الساعات</th><th class="num">الفرقة</th>' +
      '<th>المتطلب السابق</th><th class="num">Sections</th></tr></thead><tbody>' +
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
    if (!secs.length) { root.innerHTML = '<div class="card empty"><h3>لا توجد مواعيد</h3></div>'; return; }
    var days = ['الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس'];

    // كل مقرر له اتنين في الجدول: المحاضرة (الدكتور) والسكشن (المعيد).
    // الـAPI بيرجّع الاتنين في نفس السطر، فبنفصلهم هنا عشان الطالب يشوف أسبوعه كامل.
    var items = [];
    secs.forEach(function (s) {
      if (s.lectureDay) {
        items.push({ kind: 'محاضرة', code: s.courseCode, name: s.courseName, day: s.lectureDay,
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
      html += '<div class="notice notice-danger" style="margin-bottom:1rem"><strong>تعارض في الجدول:</strong> ' +
        conflicts.map(function (p) { return esc(p[0].code) + ' ' + esc(p[0].kind) + ' مع ' + esc(p[1].code) + ' ' + esc(p[1].kind); }).join(' · ') +
        '</div>';
    }
    html += '<div class="grid-2">' + days.map(function (day) {
      var list = items.filter(function (s) { return s.day === day; })
        .sort(function (a, b) { return a.start < b.start ? -1 : 1; });
      return '<div class="card"><div class="card-head"><h3>' + esc(day) + '</h3>' +
        '<span class="badge badge-muted">' + list.length + ' موعد</span></div>' +
        (list.length ? '<ul class="list">' + list.map(function (s) {
          var cls = s.kind === 'Section' ? 'badge badge-gold' : 'badge badge-muted';
          return '<li><div class="grow"><strong>' + esc(s.code || '') + ' — ' + esc(s.name || '') + '</strong>' +
            ' <span class="' + cls + '">' + esc(s.kind) + '</span>' +
            '<div class="small muted">' + esc(s.start) + '-' + esc(s.end) + ' · ' + esc(s.room || '') + '</div>' +
            '<div class="small muted">' + esc(s.who || '') + '</div></div></li>';
        }).join('') + '</ul>' : '<div class="empty small">لا توجد مواعيد</div>') + '</div>';
    }).join('') + '</div>';
    root.innerHTML = html;
  };

  VIEWS.grades = async function (root) {
    var user = state.user;
    if (user.role === 'Student') {
      var items = await Api.grades();
      if (!items.length) { root.innerHTML = '<div class="card empty"><h3>لا توجد درجات مسجّلة</h3></div>'; return; }
      var summary = null;
      try { summary = await Api.gradesSummary(); } catch (e) { summary = null; }
      var avg = summary ? Number(summary.average) : items.reduce(function (s, i) { return s + i.percent; }, 0) / items.length;
      var avgLetter = summary ? summary.letter : '—';
      var html = '<div class="stat-grid">' +
        '<div class="stat"><div class="stat-label">المتوسط</div><div class="stat-value">' + avg.toFixed(1) + '%</div>' +
        '<div class="stat-foot">تقدير ' + esc(avgLetter) + '</div></div>' +
        '<div class="stat gold"><div class="stat-label">عدد المقررات</div><div class="stat-value">' + items.length + '</div>' +
        '<div class="stat-foot">' + items.reduce(function (s, i) { return s + i.creditHours; }, 0) + ' ساعة معتمدة</div></div>' +
        '<div class="stat green"><div class="stat-label">أعلى مقرر</div><div class="stat-value">' +
        Math.max.apply(null, items.map(function (i) { return i.percent; })).toFixed(1) + '%</div>' +
        '<div class="stat-foot">' + esc(items.slice().sort(function (a, b) { return b.percent - a.percent; })[0].nameAr) + '</div></div>' +
        '</div>';
      html += '<div class="card"><div class="card-head"><h3>تفصيل الدرجات</h3>' +
        '<div class="row-end"><button class="btn btn-ghost btn-sm" type="button" id="btn-print">طباعة / PDF</button></div></div>' +
        '<div class="table-wrap"><table class="table"><thead><tr><th>المقرر</th>' +
        '<th class="num">الكويزات</th><th class="num">العملي</th><th class="num">الميدتيرم</th><th class="num">النهائي</th>' +
        '<th class="num">المجموع</th><th class="num">التقدير</th></tr></thead><tbody>' +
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
    var unit = 'Sections';
    if (!secs.length) { root.innerHTML = '<div class="card empty"><h3>لا توجد ' + unit + ' مسندة إليك</h3></div>'; return; }

    // خريطة الكلية لكل مقرر، عشان خانة اختيار الكلية
    var facs = await Api.faculties();
    var courseFaculty = {};
    try {
      (await Api.courses()).forEach(function (c) { courseFaculty[c.code] = c.facultyId; });
    } catch (e) { /* لو فشلت، الخانة بتفضل "كل الكليات" */ }

    var facultyIds = secs.map(function (s) { return courseFaculty[s.courseCode]; })
      .filter(function (v) { return v !== undefined && v !== null; });
    var defaultFaculty = state.params.facultyId !== undefined ? String(state.params.facultyId)
      : (facultyIds.indexOf(state.user.facultyId) >= 0 ? String(state.user.facultyId) : 'all');

    var visible = defaultFaculty === 'all'
      ? secs
      : secs.filter(function (s) { return String(courseFaculty[s.courseCode]) === defaultFaculty; });
    // كلية مفيهاش سكاشن للمستخدم: ما نكسرش الشاشة، نقولها ونخلي الخانة شغالة
    var emptyFaculty = !visible.length;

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
        (head.lectureDay ? ' · محاضرة ' + head.lectureDay + ' ' + head.lectureStartTime : '');
      return '<optgroup label="' + esc(lectureLabel) + '">' +
        g.items.map(function (s) {
          // كود المقرر واسمه كمان، عشان سكشنين لمقررين مختلفين في نفس الساعة ما يتلخبطوش
          var text = s.courseCode + (s.courseName ? ' — ' + s.courseName : '') +
            ' · Section ' + s.day + ' ' + s.startTime + (s.room ? ' · قاعة ' + s.room : '');
          return '<option value="' + s.id + '"' + (String(s.id) === String(activeId) ? ' selected' : '') + '>' +
            esc(text) + '</option>';
        }).join('') + '</optgroup>';
    }).join('');

    root.innerHTML =
      '<div class="card" style="margin-bottom:1rem"><div class="row" style="gap:.6rem;align-items:center">' +
        '<label for="fac-select" class="small"><strong>الكلية:</strong></label>' +
        '<select id="fac-select" class="input" style="max-width:220px">' +
          '<option value="all"' + (defaultFaculty === 'all' ? ' selected' : '') + '>كل الكليات</option>' +
          facs.map(function (f) {
            return '<option value="' + f.id + '"' + (String(f.id) === defaultFaculty ? ' selected' : '') + '>' +
              esc(label(f.nameAr)) + '</option>';
          }).join('') +
        '</select>' +
        '<label for="sec-select" class="small"><strong>المحاضرة / Section:</strong></label>' +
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
      root.querySelector('#roster-count').textContent = '0 طالب';
      root.querySelector('#roster-box').innerHTML = '<div class="card empty"><h3>لا توجد Sections في هذه الكلية</h3>' +
        '</div>';
      return;
    }

    var data = await Api.roster(activeId);
    var box = root.querySelector('#roster-box');
    root.querySelector('#roster-count').textContent = nf(data.rows.length) + ' طالب';
    var comps = (data.course && data.course.components) || [];
    box.innerHTML = '<div class="card"><div class="card-head"><div><h3>' + esc(data.course ? data.course.nameAr : '') + '</h3>' +
      '<div class="small muted">' + esc(data.section.day) + ' ' + esc(data.section.startTime) + '-' + esc(data.section.endTime) +
      ' · ' + esc(data.section.room) + '</div></div>' +
      '<div class="row-end"><button class="btn btn-ghost btn-sm" type="button" id="btn-roster-print">طباعة كشف</button></div></div>' +
      '<div class="notice notice-info" style="margin-bottom:.8rem">الدرجة بتتحفظ تلقائيًا لما تكتبها وتخرج من الخانة. مجموع المكوّنات = 100%.</div>' +
      '<div class="table-wrap"><table class="table"><thead><tr><th class="num">#</th><th>الكود</th><th>الطالب</th>' +
      comps.map(function (c) { return '<th class="num">' + esc(c.name) + '<div class="small muted">من ' + c.maxScore + '</div></th>'; }).join('') +
      '<th class="num">المجموع</th><th class="num">التقدير</th></tr></thead><tbody>' +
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
          toast('الدرجة لازم تكون بين 0 و' + input.max, 'error');
          return;
        }
        Api.saveGrade(enrollId, input.getAttribute('data-comp'), val).then(function (saved) {
          // الأرقام والتقدير من الخادم زي ما هي، من غير أي حساب في المتصفح.
          tr.querySelector('.js-total').textContent = Number(saved.total).toFixed(1);
          var letter = tr.querySelector('.js-letter');
          letter.textContent = saved.letter;
          letter.className = 'badge js-letter ' + (Number(saved.percent) >= 60 ? 'badge-green' : 'badge-red');
          toast('تم حفظ الدرجة.', 'success');
        }).catch(function (e) { toast(e.message || 'تعذّر الحفظ.', 'error'); });
      });
    });
    var rp = box.querySelector('#btn-roster-print');
    if (rp) rp.addEventListener('click', function () { window.print(); });
  };

  /* الأدمن والدكتور والمعيد: إرسال إنذار أكاديمي لطالب في مادة.
     الطالب بيتختار من طلبة المادة المختارة بس، والقايمة بتيجي من السيرفر لكل طلبة المادة. */
  VIEWS.warn = async function (root) {
    var isAdmin = state.user.role === 'Admin';
    var courses = [];

    if (isAdmin) {
      var all = await Api.courses();
      courses = all.map(function (c) { return { code: c.code, name: c.nameAr }; });
    } else {
      var mine = await Api.schedule();
      var seen = {};
      mine.forEach(function (s) {
        if (!seen[s.courseCode]) { seen[s.courseCode] = 1; courses.push({ code: s.courseCode, name: s.courseName }); }
      });
    }

    if (!courses.length) {
      root.innerHTML = '<div class="card empty"><h3>مفيش مادة متاحة لحسابك دلوقتي.</h3></div>';
      return;
    }

    var courseCode = state.params.course || courses[0].code;
    if (!courses.some(function (c) { return c.code === courseCode; })) courseCode = courses[0].code;
    var q = state.params.q || '';

    // مفيش قايمة محمّلة مقدمًا: الطالب بيظهر بس بعد بحث، والبحث على السيرفر فوق كل طلبة المادة.
    var rows = [];
    var total = 0;
    if (q) {
      var cand = await Api.warningsCandidates(courseCode, q);
      rows = cand.rows || [];
      total = (cand.total === undefined || cand.total === null) ? rows.length : cand.total;
    }
    var badge = total
      ? (rows.length < total ? nf(rows.length) + ' من ' + nf(total) : nf(total) + ' طالب')
      : 'مفيش طالب';
    var emptyText = q ? 'مفيش طالب مطابق في المادة دي' : 'اكتب كود الطالب أو اسمه وابحث';

    root.innerHTML =
      '<div class="card" style="max-width:640px">' +
        '<div class="field"><label for="warn-course">المادة</label>' +
          '<select id="warn-course" class="input">' +
            courses.map(function (c) {
              return '<option value="' + esc(c.code) + '"' + (c.code === courseCode ? ' selected' : '') + '>' +
                esc(c.code + ' — ' + c.name) + '</option>';
            }).join('') +
          '</select></div>' +
        '<div class="field"><label for="warn-q">بحث بالكود أو الاسم</label>' +
          '<div class="search-bar">' +
            '<input id="warn-q" class="input search-input" type="search" placeholder="كود الطالب أو اسمه" value="' + esc(q) + '">' +
            '<button class="btn btn-primary" type="button" id="warn-search">بحث</button>' +
            (q ? '<span class="badge badge-muted search-count">' + badge + '</span>' : '') +
          '</div></div>' +
        '<div class="field"><label for="warn-student">الطالب</label>' +
          '<select id="warn-student" class="input"' + (rows.length ? '' : ' disabled') + '>' +
            (rows.length
              ? rows.map(function (s) {
                  return '<option value="' + s.studentId + '">' + esc(s.code + ' — ' + s.fullName) + '</option>';
                }).join('')
              : '<option value="">' + emptyText + '</option>') +
          '</select></div>' +
        '<div class="field"><label>السبب</label>' +
          '<label class="radio"><input type="radio" name="warn-reason" value="Attendance" checked> بسبب الحضور</label>' +
          '<label class="radio"><input type="radio" name="warn-reason" value="WeakResults"> بسبب نتائج ضعيفة</label>' +
        '</div>' +
        '<div class="field"><label for="warn-note">ملاحظة (اختياري)</label>' +
          '<textarea id="warn-note" class="input" rows="3"></textarea></div>' +
        '<p id="warn-error" class="form-error" hidden></p>' +
        '<button class="btn btn-primary" type="button" id="warn-send"' + (rows.length ? '' : ' disabled') + '>إرسال الإنذار</button>' +
      '</div>';

    var courseEl = root.querySelector('#warn-course');
    courseEl.addEventListener('change', function () {
      navigate('warn', { course: courseEl.value, q: '' }, true);
    });

    var searchBox = root.querySelector('#warn-q');
    function runSearch() {
      navigate('warn', { course: courseEl.value, q: searchBox.value.trim() }, true);
    }
    root.querySelector('#warn-search').addEventListener('click', runSearch);
    searchBox.addEventListener('keydown', function (e) {
      if (e.key === 'Enter') { e.preventDefault(); runSearch(); }
    });

    var errEl = root.querySelector('#warn-error');
    var sendBtn = root.querySelector('#warn-send');
    sendBtn.addEventListener('click', function () {
      var studentEl = root.querySelector('#warn-student');
      if (!studentEl.value) return;
      sendBtn.disabled = true;
      errEl.hidden = true;
      Api.createWarning({
        studentId: Number(studentEl.value),
        courseCode: courseEl.value,
        reason: root.querySelector('input[name="warn-reason"]:checked').value,
        note: root.querySelector('#warn-note').value.trim()
      }).then(function () {
        root.querySelector('#warn-note').value = '';
        toast('تم إرسال الإنذار وإشعار الطالب.', 'success');
      }).catch(function (e) {
        errEl.textContent = e.message || 'تعذّر إرسال الإنذار.';
        errEl.hidden = false;
      }).then(function () { sendBtn.disabled = false; });
    });
  };

  /* الأدمن: المصاريف الدراسية لكل الطلبة. مدفوع افتراضيًا، والتغيير بيتحفظ فورًا. */
  VIEWS.fees = async function (root) {
    var q = state.params.q || '';
    var status = state.params.status || '';
    var page = Number(state.params.page || 1);
    var data = await Api.feesList({ q: q, status: status, page: page, pageSize: 50 });
    var rows = data.rows || [];

    var body = rows.map(function (r) {
      var unpaid = r.status === 'Unpaid';
      return '<tr><td class="mono small">' + esc(r.code) + '</td><td>' + esc(r.fullName) + '</td>' +
        '<td><span class="badge ' + (unpaid ? 'badge-red' : 'badge-green') + '">' +
        (unpaid ? 'غير مدفوع' : 'مدفوع') + '</span></td>' +
        '<td class="num"><button class="btn btn-ghost btn-sm" data-fee="' + r.studentId +
        '" data-next="' + (unpaid ? 'Paid' : 'Unpaid') + '">' +
        (unpaid ? 'تسجيل مدفوع' : 'تسجيل غير مدفوع') + '</button></td></tr>';
    }).join('');

    root.innerHTML =
      '<div class="card" style="margin-bottom:1rem"><div class="search-bar">' +
        '<input id="fee-q" class="input search-input" type="search" placeholder="كود الطالب أو اسمه" value="' + esc(q) + '">' +
        '<select id="fee-status" class="input search-filter">' +
          '<option value="">كل الحالات</option>' +
          '<option value="Paid"' + (status === 'Paid' ? ' selected' : '') + '>مدفوع</option>' +
          '<option value="Unpaid"' + (status === 'Unpaid' ? ' selected' : '') + '>غير مدفوع</option>' +
        '</select>' +
        '<button class="btn btn-primary" type="button" id="fee-search">بحث</button>' +
        '<span class="badge badge-muted search-count">' + nf(data.total) + ' طالب</span>' +
      '</div></div>' +
      '<div class="card"><div class="table-wrap"><table class="table"><thead><tr>' +
        '<th>الكود</th><th>الطالب</th><th>الحالة</th><th></th></tr></thead><tbody>' + body +
      '</tbody></table></div>' +
      '<div class="row-end" style="margin-top:.8rem">' +
        '<span class="small muted">صفحة ' + data.page + ' من ' + data.pages + '</span>' +
        '<button class="btn btn-ghost btn-sm" id="fee-prev"' + (data.page <= 1 ? ' disabled' : '') + '>السابق</button>' +
        '<button class="btn btn-ghost btn-sm" id="fee-next"' + (data.page >= data.pages ? ' disabled' : '') + '>التالي</button>' +
      '</div></div>';

    function go(params) {
      navigate('fees', { q: q, status: status, page: page, ...params }, true);
    }
    root.querySelector('#fee-search').addEventListener('click', function () {
      go({ q: root.querySelector('#fee-q').value.trim(), page: 1 });
    });
    root.querySelector('#fee-status').addEventListener('change', function (e) {
      go({ status: e.target.value, page: 1 });
    });
    var prev = root.querySelector('#fee-prev');
    var next = root.querySelector('#fee-next');
    if (prev) prev.addEventListener('click', function () { go({ page: page - 1 }); });
    if (next) next.addEventListener('click', function () { go({ page: page + 1 }); });

    root.querySelectorAll('button[data-fee]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        btn.disabled = true;
        Api.setFee(btn.getAttribute('data-fee'), btn.getAttribute('data-next')).then(function () {
          toast('تم تحديث حالة المصاريف.', 'success');
          go({ page: page });
        }).catch(function (e) {
          btn.disabled = false;
          toast(e.message || 'تعذّر التحديث.', 'error');
        });
      });
    });
  };

  /* الطالب: إنذاراته الأكاديمية وحالة مصاريفه وإشعاراته. */
  VIEWS.warnings = async function (root) {
    var fees = await Api.myFees();
    var warnings = await Api.myWarnings();
    var unpaid = fees.status === 'Unpaid';

    var noticeRows = (fees.notices || []).map(function (n) {
      return '<li><div><strong>' + esc(n.title) + '</strong>' +
        '<div class="small">' + esc(n.body) + '</div></div>' +
        '<span class="badge ' + (n.readAt ? 'badge-muted' : 'badge-gold') + '">' +
        (n.readAt ? 'مقروء' : 'جديد') + '</span></li>';
    }).join('');

    var warningRows = warnings.length
      ? warnings.map(function (w) {
          var reason = w.reason === 'Attendance' ? 'بسبب الحضور' : 'بسبب نتائج ضعيفة';
          return '<tr><td class="mono small">' + esc(w.courseCode) + '</td><td>' + esc(w.courseName) + '</td>' +
            '<td>' + reason + '</td><td>' + esc(w.note || '') + '</td>' +
            '<td class="small">' + esc(String(w.createdAt || '').slice(0, 10)) + '</td></tr>';
        }).join('')
      : '<tr><td colspan="5" class="empty">لا توجد إنذارات.</td></tr>';

    root.innerHTML =
      '<div class="stat-grid">' +
        '<div class="stat"><div class="stat-label">حالة المصاريف</div>' +
          '<div class="stat-value">' + (unpaid ? 'غير مدفوع' : 'مدفوع') + '</div></div>' +
        '<div class="stat"><div class="stat-label">عدد الإنذارات</div>' +
          '<div class="stat-value">' + nf(warnings.length) + '</div></div>' +
      '</div>' +
      (unpaid ? '<div class="notice notice-warn" style="margin:1rem 0">مصاريفك الدراسية لسه متسددتش. يرجى التوجه للكلية لدفع المصاريف.</div>' : '') +
      '<div class="card" style="margin:1rem 0"><div class="card-head"><h3>الإنذارات الأكاديمية</h3></div>' +
        '<div class="table-wrap"><table class="table"><thead><tr><th>المادة</th><th>اسم المادة</th><th>السبب</th><th>ملاحظة</th><th>التاريخ</th></tr></thead>' +
        '<tbody>' + warningRows + '</tbody></table></div></div>' +
      '<div class="card"><div class="card-head"><h3>الإشعارات</h3></div>' +
        (noticeRows ? '<ul class="list">' + noticeRows + '</ul>' : '<div class="empty">لا توجد إشعارات.</div>') +
      '</div>';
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
        '<input type="search" id="u-q" placeholder="ابحث بالكود أو الاسم" value="' + esc(q) + '" style="max-width:280px">' +
        '<select id="u-fac" style="max-width:230px"><option value="">كل الكليات</option>' +
        facs.map(function (f) { return '<option value="' + f.id + '"' + (String(f.id) === String(facId) ? ' selected' : '') + '>' + esc(f.nameAr) + '</option>'; }).join('') +
        '</select>' +
        '<select id="u-lvl" style="max-width:200px"><option value="">كل الفرق</option>' +
        facs.filter(function (f) { return !facId || String(f.id) === String(facId); }).map(function (f) {
          return f.levels.map(function (l) {
            return '<option value="' + l.id + '"' + (String(l.id) === String(lvlId) ? ' selected' : '') + '>' +
              esc(f.nameAr.replace('كلية ', '') + ' · ' + l.nameAr) + '</option>';
          }).join('');
        }).join('') + '</select>' +
        '<button class="btn btn-primary" type="button" id="u-search">بحث</button>' +
        '<div class="row-end"><span class="badge badge-muted">' + nf(data.total) + ' حساب</span>' +
        '<button class="btn btn-gold" type="button" id="u-add">+ إضافة حساب</button></div>' +
      '</div></div>' +
      '<div class="card"><div class="card-head"><h3>الحسابات</h3>' +
        '<div class="row-end"><span class="small muted">صفحة ' + page + ' من ' + pages + '</span></div></div>' +
      '<div class="table-wrap"><table class="table"><thead><tr>' +
      '<th class="num hide-sm">#</th><th>الكود</th><th>الاسم</th><th class="hide-sm">الكلية</th><th class="num hide-sm">الفرقة</th>' +
      '<th class="num hide-sm">المعدل</th><th class="num">الحالة</th><th class="num">إجراءات</th></tr></thead><tbody>' +
      (data.rows.length ? data.rows.map(function (r, i) {
        return '<tr><td class="num hide-sm">' + ((page - 1) * data.pageSize + i + 1) + '</td>' +
          '<td class="mono small">' + esc(r.code) + '</td><td>' + esc(r.fullName) + '</td>' +
          '<td class="small hide-sm">' + esc(label(r.facultyName)) + '</td><td class="num hide-sm">' + esc(r.levelNumber || '—') + '</td>' +
          '<td class="num hide-sm">' + (r.gpa ? Number(r.gpa).toFixed(2) : '—') + '</td>' +
          '<td class="num"><span class="badge ' + (r.active ? 'badge-green' : 'badge-red') + '">' + (r.active ? 'نشط' : 'موقوف') + '</span></td>' +
          '<td class="num"><button class="btn btn-danger btn-sm" type="button" data-del="' + r.id + '" data-name="' + esc(r.fullName) + '">حذف</button></td></tr>';
      }).join('') : '<tr><td colspan="8" class="table-empty">لا توجد نتائج مطابقة.</td></tr>') +
      '</tbody></table></div>' +
      '<div class="row" style="margin-top:.9rem;justify-content:center">' +
        '<button class="btn btn-ghost btn-sm" type="button" id="p-prev"' + (page <= 1 ? ' disabled' : '') + '>السابق</button>' +
        '<button class="btn btn-ghost btn-sm" type="button" id="p-next"' + (page >= pages ? ' disabled' : '') + '>التالي</button>' +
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
          title: 'تأكيد حذف الحساب',
          body: '<div class="notice notice-danger">هتحذف حساب <strong>' + esc(name) + '</strong> نهائيًا مع تسجيلاته. العملية دي مالهاش رجوع.</div>',
          footer: '<button class="btn btn-ghost" type="button" data-close="1">إلغاء</button>' +
            '<button class="btn btn-danger" type="button" id="confirm-del">حذف نهائي</button>',
          onMount: function (m) {
            m.querySelector('#confirm-del').addEventListener('click', function () {
              Api.deleteUser(id).then(function () {
                closeModal(); toast('تم حذف الحساب.', 'success'); reload({});
              }).catch(function (e) { toast(e.message || 'تعذّر الحذف.', 'error'); });
            });
          }
        });
      });
    });

    root.querySelector('#u-add').addEventListener('click', function () {
      openModal({
        title: 'إضافة حساب جديد',
        body:
          '<div class="field"><label for="n-name">الاسم الكامل</label><input id="n-name" type="text"></div>' +
          '<div class="field"><label for="n-role">الدور</label><select id="n-role">' +
          '<option value="Student">طالب</option><option value="Doctor">دكتور</option><option value="Ta">معيد</option></select></div>' +
          '<div class="field"><label for="n-fac">الكلية</label><select id="n-fac">' +
          facs.map(function (f) { return '<option value="' + f.id + '">' + esc(f.nameAr) + '</option>'; }).join('') + '</select></div>' +
          '<div class="field"><label for="n-lvl">الفرقة</label><select id="n-lvl">' +
          (facs[0] ? facs[0].levels.map(function (l) { return '<option value="' + l.id + '">' + esc(l.nameAr) + '</option>'; }).join('') : '') +
          '</select></div>' +
          '<div class="notice notice-info">كلمة المرور الافتراضية للطالب: <code>' + esc(DemoData.DEFAULT_PASSWORD) +
          '</code> وسيُطلب تغييرها أول دخول.</div>' +
          '<p id="n-err" class="form-error" hidden></p>',
        footer: '<button class="btn btn-ghost" type="button" data-close="1">إلغاء</button>' +
          '<button class="btn btn-primary" type="button" id="n-save">إنشاء</button>',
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
            if (!payload.fullName) { errEl.textContent = 'الاسم مطلوب.'; errEl.hidden = false; return; }
            Api.createUser(payload).then(function (res) {
              closeModal();
              toast('تم إنشاء الحساب: ' + (res.code || res.username || ''), 'success');
              reload({});
            }).catch(function (e) { errEl.textContent = e.message || 'تعذّر الإنشاء.'; errEl.hidden = false; });
          });
        }
      });
    });
  };

  VIEWS.faculties = async function (root) {
    var facs = await Api.faculties();
    var html = '<div class="grid-2">' + facs.map(function (f) {
      return '<div class="card"><div class="card-head"><div><h3><span class="code-chip">' + esc(f.code) + '</span> ' + esc(f.nameAr) + '</h3>' +
        '<div class="small muted">' + esc(f.nameEn) + ' · كود ' + esc(f.code) + '</div></div></div>' +
        '<div class="row" style="gap:1.2rem;margin-bottom:.8rem">' +
        '<div><div class="small muted">الطلاب</div><strong>' + nf(f.studentCount) + '</strong></div>' +
        '<div><div class="small muted">المقررات</div><strong>' + nf(f.courseCount) + '</strong></div>' +
        '<div><div class="small muted">الهيئة</div><strong>' + nf(f.staffCount) + '</strong></div></div>' +
        '<div class="table-wrap"><table class="table"><thead><tr><th>الفرقة</th><th class="num">الطلاب</th><th class="num">كلمة المرور</th></tr></thead><tbody>' +
        f.levels.map(function (l) {
          return '<tr><td>' + esc(l.nameAr) + '</td><td class="num">' + nf(l.studentCount) + '</td>' +
            '<td class="num"><button class="btn btn-ghost btn-sm" type="button" data-level="' + l.id + '" data-label="' +
            esc(f.nameAr + ' · ' + l.nameAr) + '">إعادة تعيين</button></td></tr>';
        }).join('') + '</tbody></table></div></div>';
    }).join('') + '</div>';
    root.innerHTML = html;

    root.querySelectorAll('[data-level]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        var levelId = btn.getAttribute('data-level');
        var label = btn.getAttribute('data-label');
        openModal({
          title: 'إعادة تعيين كلمة مرور الفرقة',
          body: '<div class="notice notice-warn" style="margin-bottom:.9rem">هتغيّر كلمة مرور كل طلاب <strong>' + esc(label) +
            '</strong> (450 طالب) لكلمة واحدة، وهيُطلب منهم تغييرها أول دخول.</div>' +
            '<div class="field"><label for="rp-pass">كلمة المرور الجديدة</label><input id="rp-pass" type="text" autocomplete="new-password"></div>' +
            '<p id="rp-err" class="form-error" hidden></p>',
          footer: '<button class="btn btn-ghost" type="button" data-close="1">إلغاء</button>' +
            '<button class="btn btn-primary" type="button" id="rp-save">تأكيد</button>',
          onMount: function (m) {
            m.querySelector('#rp-save').addEventListener('click', function () {
              var pass = m.querySelector('#rp-pass').value;
              var errEl = m.querySelector('#rp-err');
              if (pass.length < 8) { errEl.textContent = 'لازم 8 حروف على الأقل.'; errEl.hidden = false; return; }
              Api.resetLevelPassword(levelId, pass).then(function (res) {
                closeModal();
                toast('تم تحديث كلمة مرور ' + nf(res.updated) + ' حساب.', 'success');
              }).catch(function (e) { errEl.textContent = e.message || 'تعذّر التحديث.'; errEl.hidden = false; });
            });
          }
        });
      });
    });
  };


  /* ----------------------------- الامتحانات ----------------------------- */
  var EXAM_TYPES = [
    { code: 'Final', label: 'فاينل' },
    { code: 'Midterm', label: 'ميدتيرم' },
    { code: 'Practical', label: 'عملي' },
    { code: 'Oral', label: 'شفوي' },
    { code: 'ProjectDelivery', label: 'تسليم مشروع' }
  ];

  VIEWS.exams = async function (root) {
    // عنوان الصفحة حسب الدور: الإدارة بتدير المواعيد، والطالب بيقرا جدوله.
    var titleEl = document.getElementById('page-title');
    if (titleEl) titleEl.textContent = state.user.role === 'Admin' ? 'إدارة الامتحانات' : 'جدول الامتحانات';
    if (state.user.role === 'Admin') return examsAdmin(root);
    return examsStudent(root);
  };

  async function examsStudent(root) {
    var data = await Api.examsMine();
    var exams = data.exams || [];
    var pending = data.notAnnounced || [];

    var html = '<div class="card"><div class="card-head"><h3>امتحاناتي</h3>' +
      '<span class="badge badge-muted">' + nf(exams.length) + ' امتحان</span></div>';

    if (!exams.length) {
      html += '<div class="empty">لم يُعلن جدول الامتحانات لمقرراتك بعد. هيظهر هنا أول ما الإدارة تنشره.</div>';
    } else {
      html += '<div class="table-wrap"><table class="table"><thead><tr>' +
        '<th>المقرر</th><th>النوع</th><th>التاريخ</th><th>من - إلى</th><th>القاعة</th>' +
        '<th class="num">باقي أيام</th><th>تنبيه</th></tr></thead><tbody>' +
        exams.map(function (e) {
          var soon = e.daysRemaining >= 0 && e.daysRemaining <= 3;
          var days = e.daysRemaining < 0 ? 'انتهى' : (e.daysRemaining === 0 ? 'النهاردة' : nf(e.daysRemaining));
          return '<tr><td><span class="code-chip">' + esc(e.courseCode) + '</span> ' + esc(e.courseName) + '</td>' +
            '<td>' + esc(e.type) + '</td>' +
            '<td class="nowrap">' + esc(e.date) + '</td>' +
            '<td class="nowrap">' + esc(e.startTime) + ' - ' + esc(e.endTime) + '</td>' +
            '<td>' + esc(e.room || '—') + '</td>' +
            '<td class="num">' + (soon ? '<strong>' + days + '</strong>' : days) + '</td>' +
            '<td>' + (e.clashWith ? '<span class="badge badge-red">تعارض مع ' + esc(e.clashWith) + '</span>' : '') + '</td></tr>';
        }).join('') + '</tbody></table></div>';
    }

    if (pending.length) {
      html += '<div class="card-head" style="margin-top:1rem"><h3>لم يُعلن بعد</h3></div>' +
        '<ul class="list">' + pending.map(function (c) {
          return '<li><div><strong>' + esc(c.courseCode) + '</strong> ' + esc(c.courseName) +
            '<div class="small muted">لم يُعلن بعد</div></div></li>';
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
      '<div class="card"><div class="card-head"><h3>الامتحانات</h3>' +
      '</div>' +
      '<div class="row" style="gap:.6rem;flex-wrap:wrap">' +
      '<select id="ex-fac" class="input">' + facs.map(function (f) { return '<option value="' + f.id + '">' + esc(f.nameAr) + '</option>'; }).join('') + '</select>' +
      '<select id="ex-level" class="input"></select>' +
      '<select id="ex-sem" class="input"><option value="1">الترم الأول</option><option value="2">الترم الثاني</option></select>' +
      '</div></div>' +
      '<div class="card"><div class="card-head"><h3>إضافة امتحان</h3></div>' +
      '<div class="row" style="gap:.6rem;flex-wrap:wrap;align-items:flex-end">' +
      '<div class="field"><label for="ex-course">المقرر</label><select id="ex-course" class="input"></select></div>' +
      '<div class="field"><label for="ex-type">النوع</label><select id="ex-type" class="input">' +
      EXAM_TYPES.map(function (t) { return '<option value="' + t.code + '">' + t.label + '</option>'; }).join('') + '</select></div>' +
      '<div class="field"><label for="ex-date">التاريخ (يوم/شهر/سنة)</label><input id="ex-date" class="input" type="text" inputmode="numeric" placeholder="15/01/2027" style="width:9rem"></div>' +
      '<div class="field"><label for="ex-start">من</label><input id="ex-start" class="input" type="text" inputmode="numeric" value="09:00" style="width:5rem"></div>' +
      '<div class="field"><label for="ex-end">إلى</label><input id="ex-end" class="input" type="text" inputmode="numeric" value="11:00" style="width:5rem"></div>' +
      '<button class="btn btn-primary" type="button" id="ex-add">إضافة</button></div>' +
      '<div class="field" style="margin-top:.9rem;max-width:34rem">' +
      '<label>القاعات <span id="ex-rooms-count" class="badge badge-muted">—</span></label>' +
      '<div id="ex-rooms" class="room-picker"></div></div>' +
      '<p id="ex-msg" class="form-error" hidden></p></div>' +

      '<div class="card"><div class="card-head"><h3>الجدول المسجّل</h3><span id="ex-count" class="badge badge-muted"></span></div>' +
      '<div id="ex-list" class="muted">جارٍ التحميل…</div></div>';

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
          '<span class="small muted">' + nf(r.capacity) + ' طالب</span></label>';
      }).join('') : '<div class="small muted">لا توجد قاعة متاحة.</div>';
      roomCountEl.textContent = 'القاعات المتاحة: ' + nf(list.length);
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
      }).join('') || '<option value="">لا توجد مقررات لهذه الفرقة</option>';
    }

    async function loadList() {
      var f = currentFaculty(); var l = currentLevel();
      if (!f || !l) { listBox.textContent = 'اختر الكلية والفرقة.'; return; }
      var res = await Api.exams(f.id, l.number, semSel.value);
      var rows = res.exams || [];
      root.querySelector('#ex-count').textContent = nf(rows.length) + ' امتحان';
      if (!rows.length) { listBox.innerHTML = '<div class="empty">مفيش امتحانات مسجّلة للفرقة دي في الترم ده.</div>'; return; }
      listBox.innerHTML = '<div class="table-wrap"><table class="table"><thead><tr>' +
        '<th>المقرر</th><th>النوع</th><th>التاريخ</th><th>من - إلى</th><th>القاعة</th><th></th></tr></thead><tbody>' +
        rows.map(function (e) {
          return '<tr><td><span class="code-chip">' + esc(e.courseCode) + '</span> ' + esc(e.courseName) + '</td>' +
            '<td>' + esc(e.type) + '</td><td class="nowrap">' + esc(e.date) + '</td>' +
            '<td class="nowrap">' + esc(e.startTime) + ' - ' + esc(e.endTime) + '</td><td>' + seatCell(e) + '</td>' +
            '<td><button class="btn btn-danger btn-sm" type="button" data-del="' + e.id + '">حذف</button></td></tr>';
        }).join('') + '</tbody></table></div>';

      listBox.querySelectorAll('[data-del]').forEach(function (b) {
        b.addEventListener('click', async function () {
          if (!window.confirm('حذف الامتحان ده؟')) return;
          try { await Api.deleteExam(b.getAttribute('data-del')); toast('تم حذف الامتحان'); await loadList(); }
          catch (e) { toast(e.message || 'تعذّر الحذف', 'danger'); }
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
        toast('تمت إضافة الامتحان');
        await loadList();
        await refreshRooms();
      } catch (e) { msg.textContent = e.message || 'تعذّرت الإضافة.'; msg.hidden = false; }
    });

    fillLevels(); fillCourses(); await refreshRooms(); await loadList();
  }

  VIEWS.chat = async function (root) {
    var rooms = await Api.chatRooms();
    state.rooms = rooms;
    if (!rooms.length) { root.innerHTML = '<div class="card empty"><h3>لا توجد رومات متاحة</h3></div>'; return; }
    var activeId = state.params.id || rooms[0].id;
    var active = rooms.filter(function (r) { return String(r.id) === String(activeId); })[0] || rooms[0];

    root.innerHTML =
      '<div class="chat-layout">' +
        '<div class="chat-rooms"><div class="chat-rooms-head">الرومات (' + rooms.length + ')</div>' +
        rooms.map(function (r) {
          return '<button type="button" class="room-item' + (r.id === active.id ? ' active' : '') + '" data-room="' + r.id + '">' +
            esc(r.name) + '<small>' + (r.lastMessage ? esc(label(r.lastMessage.senderName)) + ': ' + esc(String(r.lastMessage.body).slice(0, 40)) : 'لا توجد رسائل') + '</small></button>';
        }).join('') + '</div>' +
        '<div class="chat-panel">' +
          '<div class="chat-head"><h3>' + esc(active.name) + '</h3>' +
            '<span class="badge badge-muted">' + (active.type === 'faculty' ? 'روم كلية' : 'روم فرقة') + '</span>' +
            '<div class="row-end"><span class="small muted" id="chat-count">—</span></div></div>' +
          '<div class="chat-body" id="chat-body"><div class="empty small">جارٍ تحميل الرسائل…</div></div>' +
          '<form class="chat-form" id="chat-form">' +
            '<input type="text" id="chat-input" placeholder="اكتب رسالتك…" autocomplete="off" maxlength="1000">' +
            '<button class="btn btn-primary" type="submit">إرسال</button>' +
          '</form>' +
        '</div>' +
      '</div>';

    root.querySelectorAll('[data-room]').forEach(function (b) {
      b.addEventListener('click', function () { navigate('chat', { id: b.getAttribute('data-room') }, true); });
    });

    var body = root.querySelector('#chat-body');
    var countEl = root.querySelector('#chat-count');

    function paint(msgs) {
      countEl.textContent = msgs.length + ' رسالة';
      if (!msgs.length) { body.innerHTML = '<div class="empty small">لا توجد رسائل. ابدأ المحادثة.</div>'; return; }
      var nearBottom = body.scrollHeight - body.scrollTop - body.clientHeight < 60;
      body.innerHTML = msgs.map(function (m) {
        var mine = m.mine || (state.user && m.senderId === state.user.id);
        return '<div class="msg' + (mine ? ' mine' : '') + '">' +
          '<span class="msg-meta">' + esc(label(m.senderName)) + ' · ' + esc(ROLE_LABEL[m.senderRole] || m.senderRole) + ' · ' + esc(fmtTime(m.sentAt)) + '</span>' +
          '<span class="msg-body">' + esc(m.body) + '</span></div>';
      }).join('');
      if (nearBottom) body.scrollTop = body.scrollHeight;
    }

    function load() {
      return Api.chatMessages(active.id).then(paint).catch(function (e) {
        body.innerHTML = '<div class="notice notice-danger">' + esc(e.message || 'تعذّر تحميل الرسائل') + '</div>';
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
        .catch(function (err) { toast(err.message || 'تعذّر الإرسال.', 'error'); });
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
        text: 'أهلاً ' + (user.fullName || '') + '\nأنا مستشارك الدراسي. اسألني عن أي موضوع في مقرراتك، أو خليني أقترح عليك مواد الترم الجاي، أو أراجع جدولك.',
        suggestions: ['اشرحلي Stack و Queue', 'اقترح مواد الترم الجاي', 'في تعارض في جدولي؟', 'إزاي أحسّن معدلي؟']
      }];
    }

    root.innerHTML =
      '<div class="advisor-layout">' +
        '<div class="advisor-panel">' +
          '<div class="advisor-body" id="ai-body"></div>' +
          '<div class="advisor-chips" id="ai-chips"></div>' +
          '<form class="advisor-form" id="ai-form">' +
            '<input type="text" id="ai-input" placeholder="اكتب سؤالك… مثال: اشرحلي Normalization في قواعد البيانات" autocomplete="off" maxlength="500">' +
            '<button class="btn btn-primary" type="submit">إرسال</button>' +
          '</form>' +
        '</div>' +
        '<div class="card"><div class="card-head"><h3>المستشار بيشتغل إزاي؟</h3></div>' +
          '' +
          '<ul class="list small">' +
            '<li>شرح المواضيع من محاور المقرر</li>' +
            '<li>اقتراح مواد بمراعاة المتطلبات السابقة</li>' +
            '<li>كشف تعارض الجدول واقتراح حل</li>' +
            '<li>تحليل الدرجات وخطة مذاكرة</li>' +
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
        state.advisor.push({ who: 'bot', text: 'حصل خطأ: ' + (e.message || 'تعذّر الاتصال.'), bullets: [] });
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
    if (p >= 85) return { label: 'منتظم', cls: 'badge-green' };
    if (p >= 75) return { label: 'مقبول', cls: 'badge-muted' };
    if (p >= 60) return { label: 'تحت الحد', cls: 'badge-gold' };
    return { label: 'معرض للحرمان', cls: 'badge-red' };
  }
  /* -------------------------- الحضور والغياب -------------------------- */
  VIEWS.attendance = async function (root) {
    var u = state.user;
    root.innerHTML = '<div class="card"><div class="muted">جارٍ التحميل…</div></div>';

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
        '<div class="card"><div class="card-head"><h3>نسب الحضور</h3>' +
          '<span class="pill">الحد الأدنى ' + nf(data.minimum) + '%</span></div>' +
          (data.belowMinimumCount ? '<div class="notice notice-danger">عندك ' + nf(data.belowMinimumCount) + ' مقرر تحت الحد الأدنى. راجع شؤون الطلاب.</div>' : '') +
          '<div class="table-wrap"><table class="table"><thead><tr>' +
            '<th>المقرر</th><th>غياب المحاضرة</th><th>النسبة</th><th>غياب Section</th><th>النسبة</th><th>نسبة الحضور</th><th>نسبة الغياب</th><th>الحالة</th>' +
          '</tr></thead><tbody>' + (rows || '<tr><td colspan="8">لا توجد بيانات.</td></tr>') + '</tbody></table></div>' +
          '' +
        '</div>';
      return;
    }

    // الدكتور/المعيد: يختار محاضرة أو سكشن ويشوف كشف الحضور
    var isDoctor = state.user.role === 'Doctor';
    var mine = isDoctor ? await Api.lecturesMine() : await Api.schedule();
    mine = mine || [];
    if (!mine.length) {
      root.innerHTML = '<div class="card"><div class="muted">لا توجد ' + (isDoctor ? 'محاضرات' : 'Sections') + ' مسندة إليك.</div></div>';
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
      var where = s.room ? ' · قاعة ' + s.room : '';
      var kind = (isDoctor ? 'محاضرة' : 'Section') + (when ? ' ' + when : '') + where;
      var name = s.courseName ? ' — ' + s.courseName : '';
      var fac = facultyOf[s.courseCode] ? ' · ' + facultyOf[s.courseCode] : '';
      return '<option value="' + s.id + '">' + esc(s.courseCode + name + fac + ' · ' + kind) + '</option>';
    }).join('');

    root.innerHTML =
      '<div class="card"><div class="card-head"><h3>كشف الحضور</h3>' +
        '<select id="att-section" class="input">' + options + '</select></div>' +
        '<div id="att-body" class="muted">اختار Section.</div></div>';

    var select = root.querySelector('#att-section');
    var body = root.querySelector('#att-body');

    // staged: الحالات اللي اتظبطت بالزر الجماعي ولسه ما اتحفظتش (بتتراجع بزرار واحد)
    var staged = {};

    function render(data) {
      var rows = (data.rows || []).map(function (r) {
        var st = staged[r.enrollmentId] !== undefined ? staged[r.enrollmentId] : r.sessionStatus;
        var stateBadge = st === 'Absent' ? '<span class="badge badge-red">غائب</span>'
          : st === 'Present' ? '<span class="badge badge-gold">حاضر</span>'
          : st === 'Excused' ? '<span class="badge">غياب بعذر</span>'
          : '<span class="muted">—</span>';
        return '<tr><td class="att-code">' + esc(r.code) + '</td><td>' + esc(label(r.fullName)) + '</td>' +
          '<td class="num att-count">' + nf(r.lectureAbsences) + '</td><td class="num att-count">' + nf(r.sectionAbsences) + '</td>' +
          '<td class="num"><strong>' + r.percent + '%</strong></td>' +
          '<td class="num">' + (100 - Number(r.percent)).toFixed(1) + '%</td>' +
          '<td>' + stateBadge + '</td>' +
          '<td><span class="badge ' + attStatus(r.percent).cls + '">' + attStatus(r.percent).label + '</span></td>' +
          '<td class="nowrap">' +
            '<button class="btn btn-ghost' + (st === 'Absent' ? ' is-active' : '') + '" data-mark="Absent" data-enrollment="' + r.enrollmentId + '">غياب</button> ' +
            '<button class="btn btn-ghost' + (st === 'Present' ? ' is-active' : '') + '" data-mark="Present" data-enrollment="' + r.enrollmentId + '">حضور</button>' +
          '</td></tr>';
      }).join('');

      var pending = Object.keys(staged).length;
      var toolbar = '<div class="row" style="gap:.5rem;align-items:center;margin-bottom:.7rem">' +
        '<button class="btn btn-ghost btn-sm" type="button" data-bulk="Present">الكل حاضر</button>' +
        '<button class="btn btn-ghost btn-sm" type="button" data-bulk="Absent">الكل غائب</button>' +
        (pending
          ? '<span class="badge badge-gold">' + nf(pending) + ' تغيير لسه ما اتحفظش</span>' +
            '<button class="btn btn-primary btn-sm" type="button" id="bulk-save">حفظ التغييرات</button>' +
            '<button class="btn btn-danger btn-sm" type="button" id="bulk-clear" title="يمسح كل العلامات اللي لسه ما اتحفظتش ويرجّع الكشف زي ما كان">مسح الكل</button>'
          : '') +
        '</div>';

      body.innerHTML = toolbar + '<div class="table-wrap"><table class="table"><thead><tr>' +
        '<th class="att-code">الكود</th><th>الاسم</th><th class="att-count">غياب محاضرة</th><th class="att-count">غياب Section</th><th>نسبة الحضور</th><th>نسبة الغياب</th><th>حالة اليوم</th><th>حالة الحضور</th><th>غياب / حضور</th>' +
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
            toast(status === 'Absent' ? 'تم تسجيل الغياب' : 'تم تسجيل الحضور');
            await loadSection();
          } catch (e) {
            toast(e.message || 'تعذّر تسجيل الحضور والغياب', 'danger');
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
          toast('تم حفظ ' + nf(res.saved || items.length) + ' طالب');
          await loadSection();
        } catch (e) {
          toast(e.message || 'تعذّر حفظ الحضور', 'danger');
          saveBtn.disabled = false;
        }
      });

      // «مسح الكل»: تصفير الكشف من غير أي كتابة في الداتا — بيمسح العلامات اللي
      // لسه ما اتحفظتش بس، فالكشف يرجع زي ما كان بالظبط (بحضوره المحفوظ لو موجود).
      var clearBtn = body.querySelector('#bulk-clear');
      if (clearBtn) clearBtn.addEventListener('click', function () {
        staged = {};
        render(data);
        toast('اتمسحت العلامات اللي لسه ما اتحفظتش. الكشف زي ما كان.');
      });
    }

    async function loadSection() {
      body.innerHTML = '<div class="muted">جارٍ التحميل…</div>';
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
        '<div class="card"><div class="card-head"><h3>بياناتي</h3></div>' +
          '<dl class="kv">' +
            '<dt>الاسم</dt><dd>' + esc(u.fullName) + '</dd>' +
            '<dt>الكود</dt><dd class="mono">' + esc(u.code || u.username) + '</dd>' +
            '<dt>الدور</dt><dd>' + esc(ROLE_LABEL[u.role] || u.role) + '</dd>' +
            '<dt>الكلية</dt><dd>' + esc(u.facultyName || '—') + '</dd>' +
            '<dt>الفرقة</dt><dd>' + esc(u.levelName || '—') + '</dd>' +
            '<dt>البريد</dt><dd class="small">' + esc(u.email || '—') + '</dd>' +
          '</dl>' +

        '</div>' +
        '<div class="card"><div class="card-head"><h3>كلمة المرور</h3></div>' +
          '' +
          '<button class="btn btn-primary" type="button" id="btn-change-pw">تغيير كلمة المرور</button>' +
        '</div>' +
      '</div>';
    root.querySelector('#btn-change-pw').addEventListener('click', function () { promptPasswordChange(false); });
  };

  /* ------------------------------ التشغيل ------------------------------ */

  function wireLogin() {
    document.getElementById('login-form').addEventListener('submit', function (e) {
      e.preventDefault();
      var u = document.getElementById('login-username').value;
      var p = document.getElementById('login-password').value;
      if (!u || !p) { showLoginError('اكتب الرقم الجامعي وكلمة المرور.'); return; }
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
