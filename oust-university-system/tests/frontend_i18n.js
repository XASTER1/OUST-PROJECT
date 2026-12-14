#!/usr/bin/env node
/*
  بوابة الترجمة: أي نص عربي في الواجهة لازم يكون جوه I18n.t('...')
  عشان يبقى له مقابل إنجليزي. السكربت بيعدّ النصوص اللي لسه من غير تغليف
  وبيطلع أول شوية أمثلة، ويرجع بكود 1 لو فيه أي نص ناقص.
*/
const fs = require('fs');
const path = require('path');

const root = process.argv[2] || path.join(__dirname, '..', 'frontend');
const appPath = path.join(root, 'app.js');
const htmlPath = path.join(root, 'index.html');
const dictPath = path.join(root, 'js', 'i18n.js');

const ARABIC = /[\u0600-\u06FF]/;
let failures = 0;

function checkFile(file, label) {
  const src = fs.readFileSync(file, 'utf8');
  const lines = src.split('\n');
  const missing = [];
  let skip = false;
  lines.forEach((line, i) => {
    if (/i18n:skip-start/.test(line)) { skip = true; return; }
    if (/i18n:skip-end/.test(line)) { skip = false; return; }
    if (skip) return;
    const re = /(['"])((?:(?!\1).)*)\1/g;
    let m;
    while ((m = re.exec(line)) !== null) {
      const value = m[2];
      if (!ARABIC.test(value)) continue;
      const before = line.slice(0, m.index);
      if (/I18n\.t\(\s*$/.test(before)) continue;      // مغلّف صح
      if (/^\s*(\/\/|\*|\/\*)/.test(line)) continue;    // تعليق
      missing.push({ line: i + 1, value: value.slice(0, 70) });
    }
  });
  console.log(`${label}: ${missing.length} نص عربي من غير I18n.t`);
  missing.slice(0, 15).forEach((x) => console.log(`   ${label}:${x.line}  ${x.value}`));
  failures += missing.length;
  return missing;
}

function checkHtml(file) {
  const src = fs.readFileSync(file, 'utf8');
  const body = src.replace(/<script[\s\S]*?<\/script>/g, '').replace(/<style[\s\S]*?<\/style>/g, '');
  const lines = body.split('\n');
  let count = 0;
  lines.forEach((line) => {
    if (!ARABIC.test(line)) return;
    if (/data-i18n=/.test(line)) return;              // عليه مفتاح ترجمة
    if (/data-i18n-aria=/.test(line)) return;         // aria-label مترجم
    if (/<!--/.test(line)) return;
    if (/<title>/.test(line) || /<meta/.test(line)) return;
    count++;
    if (count <= 8) console.log(`   index.html  ${line.trim().slice(0, 70)}`);
  });
  console.log(`index.html: ${count} سطر عربي من غير data-i18n`);
  failures += count;
}

const dict = fs.readFileSync(dictPath, 'utf8');
checkFile(appPath, 'app.js');
checkHtml(htmlPath);

/* كل مفتاح مستخدم في I18n.t لازم يكون له مقابل إنجليزي */
const used = new Set();
const src = fs.readFileSync(appPath, 'utf8') + fs.readFileSync(htmlPath, 'utf8');
const re = /I18n\.t\(\s*(['"])((?:(?!\1).)*)\1/g;
let m;
while ((m = re.exec(src)) !== null) used.add(m[2]);
const htmlKeys = [...fs.readFileSync(htmlPath, 'utf8').matchAll(/data-i18n="([^"]+)"/g)].map((x) => x[1]);
htmlKeys.forEach((k) => used.add(k));
const missingKeys = [...used].filter((k) => {
  const esc = k.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  return !new RegExp(`'${esc}'\\s*:`).test(dict);
});
console.log(`مفاتيح مستخدمة: ${used.size} — من غير ترجمة: ${missingKeys.length}`);
missingKeys.slice(0, 15).forEach((k) => console.log(`   ناقص: ${k}`));
failures += missingKeys.length;

console.log(failures === 0 ? 'OK: كل النصوص ليها ترجمة' : `FAIL: ${failures} نص محتاج ترجمة`);
process.exit(failures === 0 ? 0 : 1);
