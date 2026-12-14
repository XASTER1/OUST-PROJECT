/* ==========================================================================
   api.js — طبقة البيانات
   وضعين: 'api' (بيكلّم ASP.NET Core backend) و 'demo' (بيانات محلية مولّدة).
   نفس التوقيع لكل الميثودز، فالواجهة مش بتفرق بينهم.
   ========================================================================== */
(function (global) {
  'use strict';

  var CONFIG_KEY = 'oust.config';
  var TOKEN_KEY = 'oust.token';

  /* عنوان الـAPI الافتراضي: النشر الحقيقي على Railway. الوضع auto بيفحص /api/health
     ولو الخادم مش راد بيرجع لوضع الديمو المحلي تلقائيًا. */
  var DEFAULT_API_BASE = 'https://oust-project-production.up.railway.app';

  function loadConfig() {
    try {
      var raw = JSON.parse(localStorage.getItem(CONFIG_KEY) || '{}');
      return {
        base: raw.base || DEFAULT_API_BASE,
        mode: raw.mode || 'auto'
      };
    } catch (e) {
      return { base: DEFAULT_API_BASE, mode: 'auto' };
    }
  }

  var config = loadConfig();
  var token = null;
  try { token = localStorage.getItem(TOKEN_KEY); } catch (e) { token = null; }
  var currentUser = null;

  /* ------------------------------ أدوات ------------------------------ */

  function delay(value, ms) {
    return new Promise(function (resolve) { setTimeout(function () { resolve(value); }, ms || 120); });
  }

  function fail(message, status) {
    var err = new Error(message);
    err.status = status || 400;
    return err;
  }

  function computeTotal(components, scoreOf) {
    var total = 0, max = 0;
    (components || []).forEach(function (c) {
      var sc = scoreOf(c);
      if (sc !== null && sc !== undefined && sc !== '') {
        total += (Number(sc) / Number(c.maxScore || 100)) * Number(c.weight || 0);
      }
      max += Number(c.weight || 0);
    });
    var percent = max ? (total / max) * 100 : 0;
    var gp = global.DemoData ? global.DemoData.gradePoint(percent) : { letter: '-', points: 0 };
    return {
      total: Math.round(total * 100) / 100,
      percent: Math.round(percent * 10) / 10,
      letter: gp.letter,
      points: gp.points
    };
  }

  /* --------------------------- نداءات HTTP --------------------------- */

  function request(path, options) {
    options = options || {};
    var headers = { 'Content-Type': 'application/json' };
    if (token) headers.Authorization = 'Bearer ' + token;
    var url = config.base.replace(/\/$/, '') + path;
    return fetch(url, {
      method: options.method || 'GET',
      headers: headers,
      body: options.body ? JSON.stringify(options.body) : undefined,
      cache: 'no-store'
    }).then(function (res) {
      var ct = res.headers.get('content-type') || '';
      var parse = ct.indexOf('application/json') >= 0 ? res.json() : res.text();
      return parse.then(function (payload) {
        if (!res.ok) {
          var msg = (payload && (payload.message || payload.title || payload.error)) || ('HTTP ' + res.status);
          throw fail(msg, res.status);
        }
        return payload;
      });
    });
  }

  /* ----------------------------- الديمو ----------------------------- */

  var Demo = {
    db: function () { return global.DemoData.get(); },

    login: function (username, password) {
      var db = Demo.db();
      var uname = String(username || '').trim().toLowerCase();
      var user = null;
      for (var i = 0; i < db.users.length; i++) {
        if (String(db.users[i].username).toLowerCase() === uname) { user = db.users[i]; break; }
      }
      if (!user) return Promise.reject(fail('الرقم الجامعي أو كلمة المرور غير صحيحة.', 401));
      if (String(user.password) !== String(password)) {
        return Promise.reject(fail('الرقم الجامعي أو كلمة المرور غير صحيحة.', 401));
      }
      if (user.active === false) return Promise.reject(fail('الحساب موقوف. راجع شؤون الطلاب.', 403));
      currentUser = user;
      token = 'demo.' + user.id + '.' + Date.now();
      return delay({ token: token, user: publicUser(user) });
    },

    me: function () {
      if (!currentUser) return Promise.reject(fail('انتهت الجلسة.', 401));
      return delay(publicUser(currentUser));
    },

    changePassword: function (current, next) {
      if (!currentUser) return Promise.reject(fail('انتهت الجلسة.', 401));
      if (String(currentUser.password) !== String(current)) {
        return Promise.reject(fail('كلمة المرور الحالية غير صحيحة.', 400));
      }
      if (String(next || '').length < 8) return Promise.reject(fail('يجب ألا تقل كلمة المرور الجديدة عن 8 أحرف.', 400));
      currentUser.password = next;
      currentUser.passwordChanged = true;
      currentUser.mustChangePassword = false;
      global.DemoData.save(Demo.db());
      return delay({ ok: true });
    },

    dashboard: function () {
      var db = Demo.db(), u = currentUser;
      if (!u) return Promise.reject(fail('انتهت الجلسة.', 401));
      var stats = [], cards = [];

      if (u.role === 'Student') {
        var mine = demoStudentSummary(u.id);
        stats = [
          { label: 'المقررات المسجّلة', value: mine.items.length, foot: 'الترم الحالي ' + db.semester },
          { label: 'الساعات المعتمدة', value: mine.creditHours, foot: 'الحد الأقصى 18 ساعة' },
          { label: 'المتوسط الحالي', value: mine.average.toFixed(1) + '%', foot: 'تقدير ' + mine.letter },
          { label: 'المعدل التراكمي', value: (u.gpa || 0).toFixed(2), foot: 'من 4.00' }
        ];
        cards.push({
          title: 'أقرب محاضرة',
          type: 'schedule',
          items: mine.sections.slice(0, 3).map(function (s) {
            return { title: s.courseCode + ' — ' + s.courseName, meta: s.day + ' ' + s.startTime + '-' + s.endTime + ' · ' + s.room };
          })
        });
        cards.push({
          title: 'ملاحظات',
          type: 'notice',
          text: 'المستشار الذكي جاهز يساعدك في شرح أي موضوع أو اختيار مواد الترم الجاي.'
        });
      } else if (u.role === 'Doctor' || u.role === 'Ta') {
        var mySections = db.sections.filter(function (s) {
          return u.role === 'Doctor' ? s.doctorId === u.id : s.taId === u.id;
        });
        var studentIds = {};
        mySections.forEach(function (s) {
          db.enrollments.forEach(function (e) { if (e.sectionId === s.id) studentIds[e.studentId] = 1; });
        });
        stats = [
          { label: 'Sections المسندة', value: mySections.length, foot: u.role === 'Doctor' ? 'دكتور المادة' : 'معيد Section' },
          { label: 'عدد الطلاب', value: Object.keys(studentIds).length, foot: 'في كل Sections' },
          { label: 'المقررات', value: uniq(mySections.map(function (s) { return s.courseId; })).length, foot: 'مقررات الترم' },
          { label: 'رومات الكلية', value: db.rooms.filter(function (r) { return r.facultyId === u.facultyId; }).length, foot: 'متاحة للمحادثة' }
        ];
        cards.push({
          title: 'Sections',
          type: 'schedule',
          items: mySections.slice(0, 5).map(function (s) {
            return { title: s.courseCode + ' — Section ' + (s.id % 2 === 0 ? 2 : 1), meta: s.day + ' ' + s.startTime + '-' + s.endTime + ' · ' + s.room };
          })
        });
      } else {
        stats = [
          { label: 'الكليات', value: db.faculties.length, foot: 'هندسة · حاسبات · أعمال · صيدلة' },
          { label: 'الطلاب', value: db.students.length, foot: '450 طالب لكل فرقة' },
          { label: 'المقررات', value: db.courses.length, foot: '4 فرق × 4 كليات' },
          { label: 'أعضاء هيئة التدريس', value: db.staff.length, foot: 'دكاترة ومعيدين' }
        ];
        cards.push({
          title: 'توزيع الطلاب على الكليات',
          type: 'bars',
          items: db.faculties.map(function (f) {
            return { label: f.nameAr, value: f.studentCount, percent: Math.round(f.studentCount / db.students.length * 100) };
          })
        });
      }
      return delay({ stats: stats, cards: cards, semester: db.semester });
    },

    courses: function () {
      var db = Demo.db(), u = currentUser;
      if (!u) return Promise.reject(fail('انتهت الجلسة.', 401));
      var list = db.courses.slice();
      if (u.role === 'Student') list = list.filter(function (c) { return c.facultyId === u.facultyId; });
      else if (u.role === 'Doctor' || u.role === 'Ta') list = list.filter(function (c) { return c.facultyId === u.facultyId; });
      return delay(list.map(function (c) {
        var secs = db.sections.filter(function (s) { return s.courseId === c.id; });
        return {
          id: c.id, code: c.code, nameAr: c.nameAr, creditHours: c.creditHours,
          levelNumber: c.levelNumber, facultyId: c.facultyId, description: c.description,
          topics: c.topics, prerequisiteCode: c.prerequisiteCode,
          components: c.components, sections: secs.length
        };
      }));
    },

    myCourses: function () {
      var db = Demo.db(), u = currentUser;
      var mine = demoStudentSummary(u.id);
      return delay(mine.items);
    },

    schedule: function () {
      var db = Demo.db(), u = currentUser;
      if (u.role === 'Student') return delay(demoStudentSummary(u.id).sections);
      var secs = db.sections.filter(function (s) {
        return u.role === 'Doctor' ? s.doctorId === u.id : (u.role === 'Ta' ? s.taId === u.id : true);
      });
      if (u.role === 'Admin') {
        secs = db.sections.filter(function (s) { return s.facultyId === u.facultyId; });
      }
      return delay(secs);
    },

    gradesSummary: function () {
      var items = this.grades();
      return items.then(function (list) {
        var avg = list.length ? list.reduce(function (s, i) { return s + i.percent; }, 0) / list.length : 0;
        return { courses: list.length, credits: list.reduce(function (s, i) { return s + i.creditHours; }, 0), average: Math.round(avg * 10) / 10, letter: global.DemoData.gradePoint(avg).letter };
      });
    },

    grades: function () {
      var u = currentUser;
      return delay(demoStudentSummary(u.id).items);
    },

    roster: function (sectionId) {
      var db = Demo.db();
      var sec = null;
      db.sections.forEach(function (s) { if (String(s.id) === String(sectionId)) sec = s; });
      if (!sec) return Promise.reject(fail('Section غير موجود.', 404));
      var course = null;
      db.courses.forEach(function (c) { if (c.id === sec.courseId) course = c; });
      var rows = db.enrollments.filter(function (e) { return e.sectionId === sec.id; }).map(function (e) {
        var stu = null;
        db.students.forEach(function (s) { if (s.id === e.studentId) stu = s; });
        var comps = (course ? course.components : []).map(function (c) {
          var score = global.DemoData.scoreFor(e.studentId, c.id, c.maxScore);
          return { id: c.id, name: c.name, weight: c.weight, maxScore: c.maxScore, score: score };
        });
        var sum = computeTotal(comps, function (c) { return c.score; });
        return {
          enrollmentId: e.id, studentId: e.studentId, code: e.studentCode,
          fullName: stu ? stu.fullName : '—', components: comps,
          total: sum.total, percent: sum.percent, letter: sum.letter
        };
      });
      return delay({ section: sec, course: course, rows: rows });
    },

    saveGrade: function (enrollmentId, componentId, score) {
      var db = Demo.db();
      var enroll = null;
      db.enrollments.forEach(function (e) { if (e.id === Number(enrollmentId)) enroll = e; });
      if (!enroll) return Promise.reject(fail('التسجيل غير موجود.', 404));
      global.DemoData.setScore(enroll.studentId, Number(componentId), score);
      return delay({ ok: true });
    },

    warningsCandidates: function (courseCode, q) {
      var db = Demo.db();
      var course = null;
      db.courses.forEach(function (c) { if (c.code === courseCode) course = c; });
      if (!course) return Promise.reject(fail('اختار المادة.', 400));
      var secIds = {};
      db.sections.forEach(function (s) { if (s.courseId === course.id) secIds[s.id] = 1; });
      var ids = {};
      db.enrollments.forEach(function (e) { if (secIds[e.sectionId]) ids[e.studentId] = 1; });
      var list = db.students.filter(function (s) { return ids[s.id]; });
      if (q) {
        var term = String(q).trim().toLowerCase();
        list = list.filter(function (s) {
          return s.code.toLowerCase().indexOf(term) >= 0 || s.fullName.toLowerCase().indexOf(term) >= 0;
        });
      }
      var total = list.length;
      var rows = list.slice()
        .sort(function (a, b) { return a.code < b.code ? -1 : (a.code > b.code ? 1 : 0); })
        .slice(0, 200)
        .map(function (s) { return { studentId: s.id, code: s.code, fullName: s.fullName }; });
      return delay({ total: total, returned: rows.length, rows: rows });
    },

    students: function (query) {
      var db = Demo.db();
      query = query || {};
      var list = db.students.slice();
      if (query.facultyId) list = list.filter(function (s) { return s.facultyId === Number(query.facultyId); });
      if (query.levelId) list = list.filter(function (s) { return s.levelId === Number(query.levelId); });
      if (query.q) {
        var q = String(query.q).trim().toLowerCase();
        list = list.filter(function (s) {
          return s.code.toLowerCase().indexOf(q) >= 0 || s.fullName.toLowerCase().indexOf(q) >= 0;
        });
      }
      var total = list.length;
      var page = Number(query.page || 1), size = Number(query.pageSize || 25);
      var slice = list.slice((page - 1) * size, page * size);
      return delay({
        total: total, page: page, pageSize: size,
        rows: slice.map(function (s) {
          var fac = null;
          db.faculties.forEach(function (f) { if (f.id === s.facultyId) fac = f; });
          return {
            id: s.id, code: s.code, fullName: s.fullName, role: s.role,
            facultyId: s.facultyId, facultyName: fac ? fac.nameAr : '—',
            levelId: s.levelId, levelNumber: s.levelNumber, active: s.active, gpa: s.gpa
          };
        })
      });
    },

    faculties: function () {
      var db = Demo.db();
      return delay(db.faculties.map(function (f) {
        return {
          id: f.id, code: f.code, nameAr: f.nameAr, nameEn: f.nameEn, icon: f.icon,
          studentCount: f.studentCount, courseCount: f.courseCount, staffCount: f.staffCount,
          levels: f.levels.map(function (l) {
            return { id: l.id, number: l.number, nameAr: l.nameAr, studentCount: l.studentCount };
          })
        };
      }));
    },

    chatRooms: function () {
      var db = Demo.db(), u = currentUser;
      var rooms = db.rooms.slice();
      if (u.role === 'Student') {
        rooms = rooms.filter(function (r) {
          return r.facultyId === u.facultyId && (r.type === 'faculty' || r.levelId === u.levelId);
        });
      } else if (u.role !== 'Admin') {
        rooms = rooms.filter(function (r) { return r.facultyId === u.facultyId; });
      }
      return delay(rooms.map(function (r) {
        var msgs = db.messages.filter(function (m) { return m.roomId === r.id; });
        var last = msgs.length ? msgs[msgs.length - 1] : null;
        return {
          id: r.id, name: r.name, type: r.type, description: r.description,
          messageCount: msgs.length,
          lastMessage: last ? { body: last.body, senderName: last.senderName, sentAt: last.sentAt } : null
        };
      }));
    },

    chatMessages: function (roomId) {
      var db = Demo.db();
      var msgs = db.messages.filter(function (m) { return String(m.roomId) === String(roomId); });
      return delay(msgs.map(function (m) {
        return {
          id: m.id, roomId: m.roomId, senderId: m.senderId, senderName: m.senderName,
          senderRole: m.senderRole, body: m.body, sentAt: m.sentAt,
          mine: currentUser && m.senderId === currentUser.id
        };
      }), 80);
    },

    sendMessage: function (roomId, body) {
      var db = Demo.db(), u = currentUser;
      var maxId = db.messages.reduce(function (max, m) { return Math.max(max, Number(m.id) || 0); }, 0);
      var msg = {
        id: maxId + 1, roomId: Number(roomId), senderId: u.id,
        senderName: u.fullName, senderRole: u.role, body: body,
        sentAt: new Date().toISOString().slice(0, 19)
      };
      msg.local = true;
      db.messages.push(msg);
      global.DemoData.save(db);
      return delay({
        id: msg.id, roomId: msg.roomId, senderId: msg.senderId, senderName: msg.senderName,
        senderRole: msg.senderRole, body: msg.body, sentAt: msg.sentAt, mine: true
      }, 60);
    },
    askAi: function (message) {
      var db = Demo.db(), u = currentUser;
      var ctx = demoAdvisorContext(u);
      ctx.message = message;
      var res = global.Advisor.ask(ctx);
      return delay(res, 320);
    },

    createUser: function (payload) {
      var db = Demo.db();
      var fac = null;
      db.faculties.forEach(function (f) { if (f.id === Number(payload.facultyId)) fac = f; });
      var lvl = null;
      db.levels.forEach(function (l) { if (l.id === Number(payload.levelId)) lvl = l; });
      if (!fac) return Promise.reject(fail('الكلية مطلوبة.', 400));

      var role = payload.role || 'Student';
      if (role === 'Admin') return Promise.reject(fail('الدور غير صالح.', 400));
      if (role === 'Student' && !lvl) return Promise.reject(fail('الفرقة مطلوبة للطالب.', 400));

      var fullName = String(payload.fullName || '').trim();
      if (fullName.length < 3) return Promise.reject(fail('الاسم مطلوب (3 أحرف على الأقل).', 400));

      // الكود بيتولّد بنمط الدور: طالب CS-1-0001 / دكتور DR-CS-01 / معيد TA-CS-01.
      // ده كان بياخد نمط الطالب لكل الأدوار، فالدكتور والمعيد كانوا بيتصادموا مع كود طالب.
      var code = String(payload.code || '').trim();
      if (!code) {
        code = nextDemoCode(db, role, fac.code, lvl ? lvl.number : 1);
      } else if (db.users.some(function (u) { return String(u.username).toLowerCase() === code.toLowerCase(); })) {
        return Promise.reject(fail('الكود مستخدم بالفعل.', 400));
      }

      var maxId = db.users.reduce(function (max, u) { return Math.max(max, Number(u.id) || 0); }, 0);
      var user = {
        id: maxId + 1, username: code, code: code, fullName: fullName,
        email: code.toLowerCase() + '@oust.edu.eg',
        role: role, facultyId: fac.id, levelId: role === 'Student' ? lvl.id : null,
        levelNumber: role === 'Student' ? lvl.number : null,
        password: global.DemoData.tempPasswordFor(code),
        mustChangePassword: role === 'Student', active: true, gpa: 0, created: true
      };

      db.users.push(user);
      if (role === 'Student') db.students.push(user); else db.staff.push(user);
      global.DemoData.save(db);

      return delay({ id: user.id, code: code, fullName: user.fullName, role: role }, 80);
    },

    deleteUser: function (id) {
      var db = Demo.db();
      var idx = -1;
      db.users.forEach(function (u, i) { if (u.id === Number(id)) idx = i; });
      if (idx < 0) return Promise.reject(fail('المستخدم غير موجود.', 404));
      if (db.users[idx].role === 'Admin') return Promise.reject(fail('لا يمكن حذف حساب الإدارة.', 400));
      db.deletedIds = db.deletedIds || [];
      db.deletedIds.push(Number(id));
      db.users.splice(idx, 1);
      db.students = db.students.filter(function (s) { return s.id !== Number(id); });
      db.staff = db.staff.filter(function (s) { return s.id !== Number(id); });
      global.DemoData.save(db);
      return delay({ ok: true });
    },

    resetLevelPassword: function (levelId, newPassword) {
      var db = Demo.db();
      var count = 0;
      var next = String(newPassword || '');
      if (next.length < 8) return Promise.reject(fail('يجب ألا تقل كلمة المرور الجديدة عن 8 أحرف.', 400));
      db.users.forEach(function (u) {
        if (u.role === 'Student' && u.levelId === Number(levelId)) {
          // كلمة المرور اللي الإدارة حددتها بتتخزن نهائي — مش علامة مؤقتة
          u.password = next;
          u.passwordChanged = true;
          u.mustChangePassword = false;
          count++;
        }
      });
      global.DemoData.save(db);
      return delay({ updated: count });
    },

    attendanceMine: function () {
      var db = global.DemoData.get(), u = currentUser;
      var mine = demoStudentSummary(u.id);
      var rows = mine.items.map(function (c) {
        var lec = 0, ses = 0;
        db.attendance.forEach(function (a) {
          if (a.studentId !== u.id || a.sectionId !== c.sectionId) return;
          if (a.kind === 'Lecture') lec++; else ses++;
        });
        var lp = attendancePercent(lec, SESSIONS_PER_TERM);
        var sp = attendancePercent(ses, SESSIONS_PER_TERM);
        var overall = Math.round(((lp + sp) / 2) * 10) / 10;
        return {
          courseId: c.courseId, code: c.code, nameAr: c.nameAr,
          lectureAbsences: lec, lectureSessions: SESSIONS_PER_TERM, lecturePercent: lp,
          sectionAbsences: ses, sectionSessions: SESSIONS_PER_TERM, sectionPercent: sp,
          percent: overall, minimum: ATTENDANCE_MINIMUM, belowMinimum: overall < ATTENDANCE_MINIMUM
        };
      });
      return delay({
        minimum: ATTENDANCE_MINIMUM,
        belowMinimumCount: rows.filter(function (r) { return r.belowMinimum; }).length,
        courses: rows
      });
    },

    attendanceSection: function (sectionId) {
      var db = global.DemoData.get();
      var sec = null;
      db.sections.forEach(function (s) { if (String(s.id) === String(sectionId)) sec = s; });
      if (!sec) return Promise.reject(fail('Section غير موجود.', 404));
      return delay({ sectionId: sec.id, section: sec, minimum: ATTENDANCE_MINIMUM, rows: demoAttendanceRows([sec]) });
    },

    attendanceLecture: function (lectureId) {
      var db = global.DemoData.get();
      var lecture = null;
      (db.lectures || []).forEach(function (l) { if (String(l.id) === String(lectureId)) lecture = l; });
      if (!lecture) return Promise.reject(fail('المحاضرة غير موجودة.', 404));
      var secs = db.sections.filter(function (s) { return String(s.lectureId) === String(lecture.id); });
      return delay({ lectureId: lecture.id, lecture: lecture, minimum: ATTENDANCE_MINIMUM, rows: demoAttendanceRows(secs) });
    },

    lecturesMine: function () {
      var db = global.DemoData.get(), u = currentUser;
      var list = db.lectures || [];
      if (u.role === 'Admin') return delay(list);
      if (u.role === 'Doctor') {
        return delay(list.filter(function (l) { return l.doctorId === u.id; }));
      }
      if (u.role === 'Ta') {
        var ids = db.sections.filter(function (s) { return s.taId === u.id; })
          .map(function (s) { return s.lectureId; });
        return delay(list.filter(function (l) { return ids.indexOf(l.id) >= 0; }));
      }
      var mine = demoStudentSummary(u.id).sections.map(function (s) { return s.lectureId; });
      return delay(list.filter(function (l) { return mine.indexOf(l.id) >= 0; }));
    },

    recordAttendance: function (payload) {
      var db = global.DemoData.get();
      var enrollment = null;
      db.enrollments.forEach(function (e) { if (e.id === Number(payload.enrollmentId)) enrollment = e; });
      if (!enrollment) return Promise.reject(fail('التسجيل غير موجود.', 404));

      var sec = null;
      db.sections.forEach(function (s) { if (s.id === enrollment.sectionId) sec = s; });
      var kind = String(payload.kind || '').toLowerCase() === 'lecture' ? 'Lecture' : 'Section';
      var date = payload.sessionDate ? String(payload.sessionDate).slice(0, 10) : new Date().toISOString().slice(0, 10);

      var existing = null;
      db.attendance.forEach(function (a) {
        if (a.studentId === enrollment.studentId && a.sectionId === enrollment.sectionId &&
            a.kind === kind && a.sessionDate === date) existing = a;
      });
      if (existing) {
        existing.status = payload.status || 'Absent';
      } else {
        db.attendance.push({
          id: db.attendance.length + 1, studentId: enrollment.studentId,
          sectionId: enrollment.sectionId, kind: kind,
          refId: kind === 'Lecture' ? (sec ? sec.lectureId : null) : enrollment.sectionId,
          sessionDate: date, status: payload.status || 'Absent'
        });
      }
      global.DemoData.save(db);
      return delay({ ok: true });
    },

    recordAttendanceBulk: function (payload) {
      var items = (payload.items || []);
      var kind = String(payload.kind || '').toLowerCase() === 'lecture' ? 'Lecture' : 'Section';
      var db = global.DemoData.get();
      var saved = 0;
      items.forEach(function (item) {
        var enrollment = null;
        db.enrollments.forEach(function (e) { if (e.id === Number(item.enrollmentId)) enrollment = e; });
        if (!enrollment) return;
        var sec = null;
        db.sections.forEach(function (s) { if (s.id === enrollment.sectionId) sec = s; });
        var date = item.sessionDate ? String(item.sessionDate).slice(0, 10) : new Date().toISOString().slice(0, 10);
        var existing = null;
        db.attendance.forEach(function (a) {
          if (a.studentId === enrollment.studentId && a.sectionId === enrollment.sectionId &&
              a.kind === kind && a.sessionDate === date) existing = a;
        });
        if (existing) {
          existing.status = item.status || 'Absent';
        } else {
          db.attendance.push({
            id: db.attendance.length + 1, studentId: enrollment.studentId,
            sectionId: enrollment.sectionId, kind: kind,
            refId: kind === 'Lecture' ? (sec ? sec.lectureId : null) : enrollment.sectionId,
            sessionDate: date, status: item.status || 'Absent'
          });
        }
        saved++;
      });
      global.DemoData.save(db);
      return delay({ ok: true, saved: saved });
    },

    overview: function () {
      var db = Demo.db();
      return delay({
        faculties: db.faculties.length,
        levels: db.levels.length,
        students: db.students.length,
        staff: db.staff.length,
        courses: db.courses.length,
        sections: db.sections.length,
        enrollments: db.enrollments.length,
        rooms: db.rooms.length,
        messages: db.messages.length
      });
    }
  };

  /* ------------------------- مساعدات الديمو ------------------------- */

  /// كود جديد فريد لنفس الدور — نفس منطق السيرفر (AdminController.NextCode).
  function nextDemoCode(db, role, facultyCode, levelNumber) {
    var prefix = role === 'Student'
      ? facultyCode + '-' + levelNumber + '-'
      : (role === 'Doctor' ? 'DR-' + facultyCode + '-' : 'TA-' + facultyCode + '-');

    var taken = {};
    db.users.forEach(function (u) { taken[String(u.username).toUpperCase()] = true; });

    var used = db.users.filter(function (u) {
      return String(u.username).toUpperCase().indexOf(prefix.toUpperCase()) === 0;
    }).length;

    var next = used + 1;
    var candidate;
    do {
      candidate = prefix + (role === 'Student' ? String(next).padStart(4, '0') : String(next).padStart(2, '0'));
      next++;
    } while (taken[candidate.toUpperCase()]);

    return candidate;
  }

  function uniq(arr) {
    var seen = {}, out = [];
    arr.forEach(function (x) { if (!seen[x]) { seen[x] = 1; out.push(x); } });
    return out;
  }

  function publicUser(u) {
    var db = global.DemoData.get();
    var fac = null, lvl = null;
    db.faculties.forEach(function (f) { if (f.id === u.facultyId) fac = f; });
    db.levels.forEach(function (l) { if (l.id === u.levelId) lvl = l; });
    return {
      id: u.id, username: u.username, fullName: u.fullName, role: u.role,
      facultyId: u.facultyId, facultyName: fac ? fac.nameAr : null,
      levelId: u.levelId, levelName: lvl ? lvl.nameAr : null,
      mustChangePassword: !!u.mustChangePassword, email: u.email || null, code: u.code || u.username,
      gpa: u.gpa || 0
    };
  }

  var ATTENDANCE_MINIMUM = 75;
  var SESSIONS_PER_TERM = 12;

  function attendancePercent(absences, sessions) {
    if (!sessions) return 100;
    var value = ((sessions - absences) / sessions) * 100;
    return Math.round(Math.max(0, value) * 10) / 10;
  }

  /* كشف حضور Section أو محاضرة في وضع الديمو — نفس شكل رد الباك إند */
  function demoAttendanceRows(sections) {
    var db = global.DemoData.get();
    var rows = [];
    sections.forEach(function (sec) {
      db.enrollments.forEach(function (e) {
        if (e.sectionId !== sec.id) return;
        var stu = null;
        db.students.forEach(function (x) { if (x.id === e.studentId) stu = x; });
        var lec = 0, ses = 0;
        db.attendance.forEach(function (a) {
          if (a.studentId !== e.studentId || a.sectionId !== sec.id) return;
          if (a.kind === 'Lecture') lec++; else ses++;
        });
        var lp = attendancePercent(lec, SESSIONS_PER_TERM);
        var sp = attendancePercent(ses, SESSIONS_PER_TERM);
        var overall = Math.round(((lp + sp) / 2) * 10) / 10;
        rows.push({
          enrollmentId: e.id, sectionId: sec.id, studentId: e.studentId,
          code: e.studentCode, fullName: stu ? stu.fullName : '—',
          lectureAbsences: lec, sectionAbsences: ses,
          lecturePercent: lp, sectionPercent: sp,
          percent: overall, belowMinimum: overall < ATTENDANCE_MINIMUM
        });
      });
    });
    rows.sort(function (a, b) { return a.code < b.code ? -1 : (a.code > b.code ? 1 : 0); });
    return rows;
  }

  function demoStudentSummary(studentId) {
    var db = global.DemoData.get();
    var items = [], sections = [], creditHours = 0, totalPercent = 0;
    var enrolls = db.enrollments.filter(function (e) { return e.studentId === studentId; });
    enrolls.forEach(function (e) {
      var course = null, sec = null;
      db.courses.forEach(function (c) { if (c.id === e.courseId) course = c; });
      db.sections.forEach(function (s) { if (s.id === e.sectionId) sec = s; });
      if (!course || !sec) return;
      var comps = course.components.map(function (c) {
        return {
          id: c.id, name: c.name, weight: c.weight, maxScore: c.maxScore,
          score: global.DemoData.scoreFor(studentId, c.id, c.maxScore)
        };
      });
      var sum = computeTotal(comps, function (c) { return c.score; });
      creditHours += course.creditHours;
      totalPercent += sum.percent;
      sections.push({
        id: sec.id, lectureId: sec.lectureId, courseId: course.id, courseCode: course.code, courseName: course.nameAr,
        day: sec.day, startTime: sec.startTime, endTime: sec.endTime, room: sec.room,
        doctorName: sec.doctorName, taName: sec.taName, creditHours: course.creditHours
      });
      items.push({
        enrollmentId: e.id, sectionId: sec.id, lectureId: sec.lectureId, courseId: course.id, code: course.code, nameAr: course.nameAr,
        creditHours: course.creditHours, components: comps,
        total: sum.total, percent: sum.percent, letter: sum.letter, points: sum.points,
        doctorName: sec.doctorName, sectionName: sec.name, day: sec.day,
        startTime: sec.startTime, endTime: sec.endTime, room: sec.room
      });
    });
    var average = items.length ? totalPercent / items.length : 0;
    return {
      items: items, sections: sections, creditHours: creditHours, average: average,
      letter: global.DemoData.gradePoint(average).letter
    };
  }

  function demoAdvisorContext(u) {
    var db = global.DemoData.get();
    var summary = u.role === 'Student' ? demoStudentSummary(u.id) : { items: [], sections: [] };
    var courses = db.courses.filter(function (c) { return c.facultyId === u.facultyId; });
    return {
      courses: courses,
      enrolledCourseIds: summary.items.map(function (i) { return i.courseId; }),
      completedCodes: summary.items.map(function (i) { return i.code; }),
      levelNumber: u.levelNumber || 1,
      sections: summary.sections,
      grades: summary.items.map(function (i) {
        return { courseName: i.nameAr, percent: i.percent };
      }),
      studentName: u.fullName
    };
  }

  /* ----------------------------- الـAPI ----------------------------- */

  var Api = {
    get mode() { return Api._mode || 'demo'; },
    _mode: 'demo',
    get base() { return config.base; },
    get config() { return { base: config.base, mode: config.mode }; },
    get token() { return token; },
    get user() { return currentUser; },

    setConfig: function (next) {
      config.base = next.base || config.base;
      config.mode = next.mode || config.mode;
      try { localStorage.setItem(CONFIG_KEY, JSON.stringify(config)); } catch (e) { /* ignore */ }
    },

    /* فحص الخادم وتحديد الوضع.
       الخادم المجاني بينام بعد شوية سكون، وأول طلب بعد النوم بياخد 20-30 ثانية،
       فالفحص بيستنى 25 ثانية لو العنوان سيرفر حقيقي (ومش localhost).
       ولو السيرفر مردش، بنفضل على وضع الـAPI ونعلّم offline — بنعرض للمستخدم
       "جارٍ الاتصال" وزرار إعادة محاولة، بدل ما نقع في الديمو من غير ما يبان. */
    offline: false,

    init: function () {
      var self = this;
      if (config.mode === 'demo') { self._mode = 'demo'; self.offline = false; return Promise.resolve('demo'); }
      var remote = !/^https?:\/\/(localhost|127\.0\.0\.1)(:|\/|$)/i.test(config.base || '');
      var ctrl = typeof AbortController !== 'undefined' ? new AbortController() : null;
      var timer = setTimeout(function () { if (ctrl) ctrl.abort(); }, remote ? 25000 : 4000);
      return fetch(config.base.replace(/\/$/, '') + '/api/health', {
        method: 'GET', signal: ctrl ? ctrl.signal : undefined, cache: 'no-store'
      }).then(function (res) {
        clearTimeout(timer);
        if (!res.ok) throw new Error('bad status');
        self._mode = 'api';
        self.offline = false;
        return 'api';
      }).catch(function () {
        clearTimeout(timer);
        if (config.mode === 'api' || remote) {
          self._mode = 'api';
          self.offline = true;
          return 'api';
        }
        self._mode = 'demo';
        self.offline = false;
        return 'demo';
      });
    },

    login: function (username, password) {
      var self = this;
      if (self.mode === 'api') {
        return request('/api/auth/login', { method: 'POST', body: { username: username, password: password } })
          .catch(function (err) {
            if (err && (err.status === undefined || err.status === 0)) {
              throw fail('تعذّر الاتصال بالخادم. تأكد من اتصالك بالإنترنت وأعد المحاولة. أول طلب بعد فترة عدم استخدام قد يستغرق حتى 30 ثانية.', 0);
            }
            throw err;
          })
          .then(function (res) {
            token = res.token;
            currentUser = res.user;
            try { localStorage.setItem(TOKEN_KEY, token); } catch (e) { /* ignore */ }
            return res;
          });
      }
      return Demo.login(username, password).then(function (res) {
        token = res.token;
        return res;
      });
    },

    logout: function () {
      token = null; currentUser = null;
      try { localStorage.removeItem(TOKEN_KEY); } catch (e) { /* ignore */ }
      return Promise.resolve({ ok: true });
    },

    restore: function () {
      var self = this;
      if (!token) return Promise.resolve(null);
      if (self.mode === 'demo') {
        if (currentUser) return Promise.resolve(currentUser);
        return Promise.resolve(null);
      }
      return request('/api/auth/me').then(function (u) { currentUser = u; return u; })
        .catch(function () { token = null; return null; });
    },

    me: function () { return this.mode === 'api' ? request('/api/auth/me') : Demo.me(); },
    changePassword: function (current, next) {
      return this.mode === 'api'
        ? request('/api/auth/change-password', { method: 'POST', body: { currentPassword: current, newPassword: next } })
        : Demo.changePassword(current, next);
    },
    dashboard: function () { return this.mode === 'api' ? request('/api/dashboard') : Demo.dashboard(); },
    courses: function () { return this.mode === 'api' ? request('/api/courses') : Demo.courses(); },
    myCourses: function () { return this.mode === 'api' ? request('/api/enrollments/mine') : Demo.myCourses(); },
    schedule: function () { return this.mode === 'api' ? request('/api/sections/mine') : Demo.schedule(); },
    grades: function () { return this.mode === 'api' ? request('/api/grades/mine') : Demo.grades(); },
    gradesSummary: function () {
      return this.mode === 'api' ? request('/api/grades/summary') : Demo.gradesSummary();
    },
    roster: function (sectionId) {
      return this.mode === 'api' ? request('/api/sections/' + sectionId + '/roster') : Demo.roster(sectionId);
    },
    saveGrade: function (enrollmentId, componentId, score) {
      return this.mode === 'api'
        ? request('/api/grades', { method: 'POST', body: { enrollmentId: enrollmentId, componentId: componentId, score: score } })
        : Demo.saveGrade(enrollmentId, componentId, score);
    },
    feesList: function (query) {
      if (this.mode !== 'api') return Promise.resolve({ total: 0, page: 1, pages: 1, rows: [] });
      var qs = [];
      Object.keys(query || {}).forEach(function (k) {
        if (query[k] !== undefined && query[k] !== null && query[k] !== '') {
          qs.push(encodeURIComponent(k) + '=' + encodeURIComponent(query[k]));
        }
      });
      return request('/api/fees' + (qs.length ? '?' + qs.join('&') : ''));
    },
    setFee: function (studentId, status) {
      return request('/api/fees', { method: 'POST', body: { studentId: studentId, status: status } });
    },
    myFees: function () {
      return request('/api/fees/mine');
    },
    myWarnings: function () {
      return request('/api/warnings/mine');
    },
    createWarning: function (payload) {
      return request('/api/warnings', { method: 'POST', body: payload });
    },
    warningsCandidates: function (courseCode, q) {
      if (this.mode !== 'api') return Demo.warningsCandidates(courseCode, q);
      var qs = 'courseCode=' + encodeURIComponent(courseCode);
      if (q) qs += '&q=' + encodeURIComponent(q);
      return request('/api/warnings/candidates?' + qs);
    },
    sectionStudents: function (sectionId) {
      return request('/api/attendance/section/' + sectionId);
    },
    students: function (query) {
      if (this.mode !== 'api') return Demo.students(query);
      var qs = [];
      Object.keys(query || {}).forEach(function (k) {
        if (query[k] !== undefined && query[k] !== null && query[k] !== '') {
          qs.push(encodeURIComponent(k) + '=' + encodeURIComponent(query[k]));
        }
      });
      return request('/api/admin/users' + (qs.length ? '?' + qs.join('&') : ''));
    },
    faculties: function () { return this.mode === 'api' ? request('/api/faculties') : Demo.faculties(); },
    chatRooms: function () { return this.mode === 'api' ? request('/api/chat/rooms') : Demo.chatRooms(); },
    chatMessages: function (roomId) {
      return this.mode === 'api' ? request('/api/chat/rooms/' + roomId + '/messages') : Demo.chatMessages(roomId);
    },
    sendMessage: function (roomId, body) {
      return this.mode === 'api'
        ? request('/api/chat/rooms/' + roomId + '/messages', { method: 'POST', body: { body: body } })
        : Demo.sendMessage(roomId, body);
    },
    askAi: function (message) {
      return this.mode === 'api' ? request('/api/ai/ask', { method: 'POST', body: { message: message } }) : Demo.askAi(message);
    },
    createUser: function (payload) {
      return this.mode === 'api' ? request('/api/admin/users', { method: 'POST', body: payload }) : Demo.createUser(payload);
    },
    deleteUser: function (id) {
      return this.mode === 'api' ? request('/api/admin/users/' + id, { method: 'DELETE' }) : Demo.deleteUser(id);
    },
    resetLevelPassword: function (levelId, newPassword) {
      return this.mode === 'api'
        ? request('/api/admin/levels/' + levelId + '/reset-password', { method: 'POST', body: { newPassword: newPassword } })
        : Demo.resetLevelPassword(levelId, newPassword);
    },
    attendanceMine: function () {
      return this.mode === 'api' ? request('/api/attendance/mine') : Demo.attendanceMine();
    },
    attendanceSection: function (sectionId) {
      return this.mode === 'api' ? request('/api/attendance/section/' + sectionId) : Demo.attendanceSection(sectionId);
    },
    attendanceLecture: function (lectureId) {
      return this.mode === 'api' ? request('/api/attendance/lecture/' + lectureId) : Demo.attendanceSection(lectureId);
    },
    recordAttendance: function (payload) {
      return this.mode === 'api'
        ? request('/api/attendance', { method: 'POST', body: payload })
        : Demo.recordAttendance(payload);
    },
    recordAttendanceBulk: function (payload) {
      return this.mode === 'api'
        ? request('/api/attendance/bulk', { method: 'POST', body: payload })
        : Demo.recordAttendanceBulk(payload);
    },
    lecturesMine: function () {
      return this.mode === 'api' ? request('/api/lectures/mine') : Promise.resolve([]);
    },
    examRooms: function (opts) {
      if (this.mode !== 'api') return Promise.resolve({ rooms: [], count: 0, filtered: false });
      var parts = [];
      if (opts && opts.facultyId) parts.push('facultyId=' + encodeURIComponent(opts.facultyId));
      if (opts && opts.date && opts.start && opts.end) {
        parts.push('date=' + encodeURIComponent(opts.date));
        parts.push('start=' + encodeURIComponent(opts.start));
        parts.push('end=' + encodeURIComponent(opts.end));
      }
      return request('/api/exams/rooms' + (parts.length ? '?' + parts.join('&') : ''));
    },
    examsMine: function () {
      return this.mode === 'api' ? request('/api/exams/mine')
        : Promise.resolve({ exams: [], notAnnounced: [], clashes: 0 });
    },
    exams: function (facultyId, level, semester) {
      var q = '?facultyId=' + encodeURIComponent(facultyId) + '&level=' + encodeURIComponent(level) +
        (semester ? '&semester=' + encodeURIComponent(semester) : '');
      return this.mode === 'api' ? request('/api/exams' + q) : Promise.resolve({ exams: [], count: 0 });
    },
    createExam: function (payload) {
      return this.mode === 'api' ? request('/api/exams', { method: 'POST', body: payload })
        : Promise.reject(fail('إضافة الامتحانات متاحة على الخادم فقط.', 400));
    },
    deleteExam: function (id) {
      return this.mode === 'api' ? request('/api/exams/' + id, { method: 'DELETE' }) : Promise.resolve({ ok: true });
    },
    overview: function () { return this.mode === 'api' ? request('/api/admin/overview') : Demo.overview(); },

    /* أدوات مشتركة للواجهة */
    computeTotal: computeTotal,
    isDemo: function () { return this.mode !== 'api'; }
  };

  global.Api = Api;
})(window);
