#!/usr/bin/env node
/* ==========================================================================
   بوابة الوضع الإنجليزي: بترندر كل شاشة لكل دور باللغة الإنجليزية، وبتفشل لو
   ظهر أي حرف عربي في الصفحة — بما في ذلك النصوص اللي جاية من الخادم (أسماء
   الكليات، الترم، أسماء الأشخاص، مسمّيات الإحصاءات).
   اللي بيتستثنى: نص المستخدم نفسه (رسائل الشات) لأنه مكتوب بإيده ومش بيتترجم.

   الاستخدام:
     API_URL=http://127.0.0.1:5199 node tests/frontend_en_dom.js
   المتغيّرات: API_URL، CHROME (افتراضي google-chrome)، PORT (افتراضي 5198)
   الخروج بكود 1 لو فيه أي حرف عربي.
   ========================================================================== */
'use strict';
const http = require('http');
const fs = require('fs');
const path = require('path');
const os = require('os');
const { spawnSync } = require('child_process');

const API = process.env.API_URL || 'http://127.0.0.1:5199';
const PORT = Number(process.env.PORT || 5198);
const CHROME = process.env.CHROME || 'google-chrome';
const FE_DIR = path.resolve(__dirname, '..', 'frontend');
const ARABIC = /[\u0600-\u06FF]/;

const VIEWS_ONLY = (process.env.VIEWS || '').split(',').map(s => s.trim()).filter(Boolean);
const ONLY = (process.env.ROLES || '').split(',').map(s => s.trim()).filter(Boolean);
const ALL_ROLES = [
  { role: 'Student', user: process.env.STUDENT_USER || 'CS-1-0001', pass: process.env.STUDENT_PASS || 'Oust@2026',
    views: ['dashboard', 'courses', 'schedule', 'exams', 'grades', 'advisor', 'attendance', 'chat', 'profile'] },
  { role: 'Doctor', user: process.env.DOCTOR_USER || 'DR-CS-01', pass: process.env.DOCTOR_PASS || 'Oust@2026',
    views: ['dashboard', 'courses', 'grades', 'advisor', 'attendance', 'chat', 'profile'] },
  { role: 'Ta', user: process.env.TA_USER || 'TA-CS-01', pass: process.env.TA_PASS || 'Oust@2026',
    views: ['dashboard', 'courses', 'grades', 'advisor', 'attendance', 'chat', 'profile'] },
  { role: 'Admin', user: process.env.ADMIN_USER || 'admin', pass: process.env.ADMIN_PASS || 'Xaster@00',
    views: ['dashboard', 'faculties', 'users', 'courses', 'exams', 'chat', 'profile'] }
];

function post(urlPath, body, token) {
  return fetch(API + urlPath, {
    method: 'POST',
    headers: Object.assign({ 'Content-Type': 'application/json' }, token ? { Authorization: 'Bearer ' + token } : {}),
    body: JSON.stringify(body)
  }).then(r => r.json());
}

function serve() {
  const types = { '.html': 'text/html; charset=utf-8', '.js': 'application/javascript; charset=utf-8', '.css': 'text/css; charset=utf-8', '.png': 'image/png', '.svg': 'image/svg+xml', '.json': 'application/json' };
  return new Promise(resolve => {
    const server = http.createServer((req, res) => {
      const url = decodeURIComponent(req.url.split('?')[0]);
      if (url === '/__en_gate.html') {
        const q = new URL(req.url, 'http://127.0.0.1').searchParams;
        const token = (q.get('t') || '').toString();
        const view = (q.get('v') || 'dashboard').toString();
        res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' });
        return res.end('<!doctype html><html><body><script>' +
          'localStorage.setItem("oust.config", JSON.stringify({base:"' + API + '",mode:"api"}));' +
          'localStorage.setItem("oust.token", "' + token + '");' +
          'location.replace("/index.html#/' + view + '");' +
          '</script></body></html>');
      }
      const file = path.join(FE_DIR, url === '/' ? 'index.html' : url);
      if (!file.startsWith(FE_DIR) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) {
        res.writeHead(404); return res.end('not found');
      }
      res.writeHead(200, { 'Content-Type': types[path.extname(file)] || 'application/octet-stream' });
      fs.createReadStream(file).pipe(res);
    });
    server.listen(PORT, '127.0.0.1', () => resolve(server));
  });
}

/* بنشيل عناصر نص المستخدم (data-keep-arabic) قبل الفحص، والباقي لازم يكون إنجليزي. */
function textOf(dom) {
  const withoutUserContent = dom.replace(/<(\w+)[^>]*data-keep-arabic[^>]*>[\s\S]*?<\/\1>/g, ' ');
  const withoutCode = withoutUserContent.replace(/<script[\s\S]*?<\/script>/g, ' ').replace(/<style[\s\S]*?<\/style>/g, ' ');
  return withoutCode.replace(/<[^>]+>/g, '\n').split('\n').map(s => s.trim()).filter(Boolean);
}

function shot(view, token, role, budget) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'en-shot-'));
  const file = '/downloads/en-' + role.toLowerCase() + '-' + view + '.png';
  spawnSync(CHROME, [
    '--headless=new', '--disable-gpu', '--no-sandbox', '--disable-dev-shm-usage',
    '--user-data-dir=' + dir, '--window-size=1400,1400', '--hide-scrollbars',
    '--virtual-time-budget=' + (budget || 3500), '--screenshot=' + file,
    'http://127.0.0.1:' + PORT + '/__en_gate.html?t=' + encodeURIComponent(token) + '&v=' + encodeURIComponent(view)
  ], { encoding: 'utf8', maxBuffer: 16 * 1024 * 1024 });
  try { fs.rmSync(dir, { recursive: true, force: true }); } catch (e) { /* ignore */ }
  return fs.existsSync(file) ? file : null;
}

function render(view, token, budget) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'en-gate-'));
  const out = spawnSync(CHROME, [
    '--headless=new', '--disable-gpu', '--no-sandbox', '--disable-dev-shm-usage',
    '--user-data-dir=' + dir, '--window-size=1400,1100',
    '--virtual-time-budget=' + (budget || 2500), '--dump-dom',
    'http://127.0.0.1:' + PORT + '/__en_gate.html?t=' + encodeURIComponent(token) + '&v=' + encodeURIComponent(view)
  ], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  try { fs.rmSync(dir, { recursive: true, force: true }); } catch (e) { /* ignore */ }
  return out.stdout || '';
}

const ROLES = ONLY.length ? ALL_ROLES.filter(r => ONLY.indexOf(r.role) >= 0) : ALL_ROLES;

(async () => {
  const server = await serve();
  let failures = 0, checked = 0;
  for (const r of ROLES) {
    let token;
    try {
      const login = await post('/api/auth/login', { username: r.user, password: r.pass });
      token = login.token || login.accessToken;
      if (!token) throw new Error('no token');
      await post('/api/auth/language', { language: 'en' }, token);
    } catch (e) {
      console.log('SKIP ' + r.role + ': تعذّر تسجيل الدخول (' + r.user + ')');
      failures++;
      continue;
    }
    for (const view of r.views.filter(v => !VIEWS_ONLY.length || VIEWS_ONLY.indexOf(v) >= 0)) {
      checked++;
      const lines = textOf(render(view, token));
      const arabic = lines.filter(l => ARABIC.test(l));
      if (arabic.length) {
        failures++;
        console.log('FAIL ' + r.role + ' / ' + view + ' — ' + arabic.length + ' سطر عربي:');
        arabic.slice(0, 8).forEach(l => console.log('     | ' + l.slice(0, 100)));
      } else {
        console.log('ok   ' + r.role + ' / ' + view);
      }
      if (process.env.SHOTS === '1') {
        const f = shot(view, token, r.role);
        console.log('     shot: ' + (f || 'FAILED'));
      }
    }
  }
  server.close();
  console.log(failures ? 'FAILED: ' + failures + ' من ' + checked + ' شاشة فيها عربي'
                       : 'OK: ' + checked + ' شاشة بالإنجليزي من غير حرف عربي واحد');
  process.exit(failures ? 1 : 0);
})();
