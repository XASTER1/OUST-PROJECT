/* فحص سطح الـAPI في الفرونت: كل Api.X اللي app.js بيناديه لازم يكون موجود فعلًا
   في كائن Api جوه js/api.js. الغلطة دي (دالة في Demo بس ومش في Api) بتظهر في وقت
   التشغيل بس: زرار بيضرب «Api.foo is not a function» على الموقع المنشور. */
const fs=require('fs');
const path=require('path');
const dir=process.argv[2] || '.';
const api=fs.readFileSync(path.join(dir,'js/api.js'),'utf8');
// find Api object
const start=api.indexOf('var Api = {');
if(start<0) throw new Error('no Api object');
// brace match
let i=api.indexOf('{',start), depth=0, end=-1;
for(let j=i;j<api.length;j++){ if(api[j]==='{')depth++; else if(api[j]==='}'){depth--; if(depth===0){end=j;break;}} }
const body=api.slice(i+1,end);
// top-level keys: lines with exactly 4 spaces indentation followed by name: or get name(
const keys=new Set();
body.split('\n').forEach(l=>{
  let m=l.match(/^    (?:get )?([A-Za-z_$][\w$]*)\s*[:(]/);
  if(m) keys.add(m[1]);
});
// demo object keys
const ds=api.indexOf('var Demo = {');
let di=api.indexOf('{',ds),dd=0,de=-1;
for(let j=di;j<api.length;j++){ if(api[j]==='{')dd++; else if(api[j]==='}'){dd--; if(dd===0){de=j;break;}} }
const demoBody=api.slice(di+1,de);
const demoKeys=new Set();
demoBody.split('\n').forEach(l=>{let m=l.match(/^    (?:get )?([A-Za-z_$][\w$]*)\s*[:(]/); if(m)demoKeys.add(m[1]);});
const app=fs.readFileSync(path.join(dir,'app.js'),'utf8');
const used=new Set();
let m,re=/\bApi\.([A-Za-z_$][\w$]*)/g;
while((m=re.exec(app))) used.add(m[1]);
const missing=[...used].filter(k=>!keys.has(k)).sort();
console.log('Api keys:',keys.size,'Demo keys:',demoKeys.size,'used in app.js:',used.size);
console.log('MISSING from Api object:',missing.length?missing.join(', '):'(none)');
// Demo methods referenced by Api but absent in Demo
const refs=new Set(); let r2=/\bDemo\.([A-Za-z_$][\w$]*)/g;
while((m=r2.exec(api))) refs.add(m[1]);
const missDemo=[...refs].filter(k=>!demoKeys.has(k)).sort();
console.log('Demo methods referenced but missing:',missDemo.length?missDemo.join(', '):'(none)');
if (missing.length) {
  console.error('::error::app.js calls Api methods that api.js does not define: ' + missing.join(', '));
  process.exit(1);
}
if (missDemo.length) {
  console.error('::error::api.js calls Demo methods that the Demo object does not define: ' + missDemo.join(', '));
  process.exit(1);
}
