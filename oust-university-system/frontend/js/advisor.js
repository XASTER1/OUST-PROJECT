/* ==========================================================================
   advisor.js — مستشار الطالب (نسخة محلية rule-based)
   نفس منطق RuleBasedAdvisorService في الباك إند، بيشتغل من غير أي API key.
   ========================================================================== */
(function (global) {
  'use strict';

  /* قاموس مفاهيم: كل مدخل بيشرح الفكرة ببساطة + مثال + نصيحة مذاكرة */
  /* أسماء المحاور في البيانات عربية؛ الشيبس بتعرض المصطلح الإنجليزي زي ما في المقرر. */
  var TOPIC_NAMES = [['المصفوفات','Arrays'],['القوائم المترابطة','Linked Lists'],['القوائم','Linked Lists'],
    ['المكدس','Stack'],['الطابور','Queue'],['الأشجار','Trees'],['الرسوم البيانية','Graphs'],
    ['تعقيد الخوارزميات','Big-O'],['الخوارزميات','Algorithms'],['التطبيع','Normalization'],
    ['الجداول','Tables'],['الاستعلامات','Queries'],['الشبكات','Networks'],['التشفير','Encryption']];
  function englishTopic(topic) {
    var text = topic || '';
    TOPIC_NAMES.forEach(function (p) { text = text.split(p[0]).join(p[1]); });
    return text;
  }

  var GLOSSARY = [
    { keys: ['مصفوفة', 'array', 'arrays'], title: 'Array',
      simple: 'Array مكان واحد في الذاكرة فيه عناصر من نفس النوع مرتّبة جنب بعض، وكل عنصر ليه رقم (index) بيبدأ من صفر.',
      example: 'لو عندك درجات 5 طلاب: [80, 65, 90, 72, 88]، فالدرجة التالتة بتوصلها بـ marks[2] في زمن ثابت O(1).',
      tip: 'الوصول بالمكان سريع جداً، لكن الإضافة أو الحذف في النص بتكلّف O(n) لأن باقي العناصر بتتزحزح.' },
    { keys: ['قائمة مترابطة', 'linked list', 'linkedlist'], title: 'Linked List',
      simple: 'كل عنصر (node) فيه القيمة ومؤشر للعنصر اللي بعده، فمفيش داعي إنهم يبقوا جنب بعض في الذاكرة.',
      example: 'الإضافة في أول القائمة O(1) لأنك بتغيّر مؤشر واحد بس، لكن الوصول للعنصر رقم 100 محتاج تمشي عليهم واحد واحد O(n).',
      tip: 'قارن دايمًا مع Array: لو شغلك إدخال وحذف كتير من الأول، الـlinked list أنسب.' },
    { keys: ['مكدس', 'stack'], title: 'Stack',
      simple: 'بنية LIFO — آخر حاجة دخلت أول حاجة تطلع، زي رصة أطباق.',
      example: 'زرار الـUndo في أي برنامج، وترتيب استدعاء الدوال (call stack)، وتحويل التعبيرات الرياضية.',
      tip: 'العمليات كلها push/pop من طرف واحد في O(1)، فلو المسألة فيها رجوع لآخر خطوة فالإجابة غالبًا Stack.' },
    { keys: ['طابور', 'queue'], title: 'Queue',
      simple: 'بنية FIFO — أول واحد دخل أول واحد يخرج، زي طابور العيش.',
      example: 'طابور الطباعة، ومعالجة الطلبات على السيرفر، وخوارزمية BFS في Graphs.',
      tip: 'لو المسألة فيها "بالترتيب اللي وصلوا بيه" فده Queue؛ ولو "الأقرب أولاً" يبقى Priority Queue.' },
    { keys: ['شجرة', 'tree', 'binary search tree', 'bst'], title: 'Tree',
      simple: 'عُقد متصلة بفروع من غير أي دورة، وفيها جذر واحد. Binary Tree كل عقدة فيها طفلين على الأكثر.',
      example: 'Binary Search Tree (BST) بتخلي البحث O(log n) لو Tree متوازنة، لأنك بتستبعد نص العناصر كل خطوة.',
      tip: 'اتأكد من ترتيب المشي: In-order في BST بيطلع القيم مرتّبة تصاعديًا.' },
    { keys: ['رسم بياني', 'graph', 'graphs'], title: 'Graph',
      simple: 'مجموعة عُقد (vertices) وخطوط بينها (edges)، ممكن تكون موجّهة أو غير موجّهة وموزونة أو لأ.',
      example: 'خرايط الطرق، وشبكات التواصل، والـdependencies بين الملفات في مشروع برمجي.',
      tip: 'BFS بيطلع أقصر مسار بعدد الخطوات، وDijkstra لو فيه أوزان. اتعلم تمثيل adjacency list الأول.' },
    { keys: ['عودية', 'recursion', 'recursive'], title: 'Recursion',
      simple: 'دالة بتنادي نفسها على نسخة أصغر من المسألة، لحد ما توصل للحالة الأساسية (base case) اللي بتوقفها.',
      example: 'المضروب: fact(n) = n * fact(n-1) وحالة التوقف fact(1)=1. ومثلها متسلسلة فيبوناتشي.',
      tip: 'أي حل عودي لازم فيه: حالة توقف واضحة + خطوة بتقرّب من الحالة دي. من غيرهم هتحصل Stack Overflow.' },
    { keys: ['تعقيد', 'complexity', 'big o', 'big-o'], title: 'Big-O',
      simple: 'مقياس لسرعة نمو زمن التنفيذ مع حجم البيانات n، مش للثواني.',
      example: 'O(1) ثابت، O(log n) زي البحث الثنائي، O(n) مرور واحد، O(n log n) الترتيب الفعّال، O(n²) حلقتين متداخلتين.',
      tip: 'عدّ الحلقات المتداخلة وضربها في حجم البيانات؛ الحلقة اللي بتقسّم n على 2 كل مرة = log n.' },
    { keys: ['ترتيب', 'sorting', 'sort'], title: 'Sorting Algorithms',
      simple: 'الترتيب بياخد عناصر غير مرتّبة ويطلعها مرتّبة. كل خوارزمية ليها مقايضة بين الوقت والذاكرة.',
      example: 'Bubble/Insertion O(n²) بسيطة، Merge O(n log n) بس محتاجة مساحة زيادة، Quick O(n log n) في المتوسط.',
      tip: 'في الامتحان بيطلبوا مقارنة: عدد المقارنات، الاستقرار (stability)، وأسوأ حالة.' },
    { keys: ['تجزئة', 'hash', 'hashing', 'hash table'], title: 'Hash Table',
      simple: 'دالة بتحوّل المفتاح لرقم مكان في الجدول، فالوصول بيبقى O(1) في المتوسط.',
      example: 'قاموس بايثون، وجداول المستخدمين في قواعد البيانات، وكاشات الـsessions.',
      tip: 'اعرف مفهوم التصادم (collision) وطرق حلّه: chaining أو open addressing.' },
    { keys: ['تطبيع', 'normalization', 'normalisation'], title: 'Normalization',
      simple: 'خطوات لتقليل التكرار وتناقض البيانات بتقسيم الجداول على أساس التبعيات الوظيفية.',
      example: '1NF: قيم ذرية. 2NF: مفيش تبعية جزئية. 3NF: مفيش تبعية متعدية. 3NF غالبًا كافية للمشاريع.',
      tip: 'لو بتصمم ERD، اسأل نفسك: "هل كل حقل بيعتمد على المفتاح الأساسي بالكامل؟" لو لأ، افصل الجدول.' },
    { keys: ['join', 'inner join', 'left join', 'sql'], title: 'JOIN & SQL',
      simple: 'JOIN بيجمع صفوف من جدولين على أساس عمود مشترك. INNER بيرجّع المطابق بس، LEFT بيرجّع كل صفوف الشمال.',
      example: 'SELECT s.name, g.total FROM Students s JOIN Grades g ON g.student_id = s.id;',
      tip: 'لو الأعمدة متشابهة في الجدولين استخدم aliases، ومتنساش WHERE قبل GROUP BY.' },
    { keys: ['مفتاح أساسي', 'primary key', 'foreign key', 'مفتاح أجنبي'], title: 'Primary Key / Foreign Key',
      simple: 'المفتاح الأساسي بيميّز كل صف بشكل فريد، والمفتاح الأجنبي بيربط الجدول بجدول تاني.',
      example: 'Enrollments.student_id مفتاح أجنبي على Students.id، والـFOREIGN KEY بيمنع تسجيل طالب مش موجود.',
      tip: 'خلي المفاتيح أرقام مش نصوص عشان الأداء، وزوّد UNIQUE على الكود الجامعي.' },
    { keys: ['فهرس', 'index', 'indexes'], title: 'Indexes',
      simple: 'هيكل مساعد بيسرّع البحث في عمود معيّن، لكنه بيكلّف وقت ومساحة عند الإضافة والتعديل.',
      example: 'CREATE INDEX IX_Students_Code ON Students(Code); بيخلي البحث بكود الطالب فوري بدل مسح كل الصفوف.',
      tip: 'افهرس الأعمدة اللي بتستخدمها في WHERE وJOIN، ومتفهرسش كل حاجة.' },
    { keys: ['معاملة', 'transaction', 'transactions'], title: 'Transactions',
      simple: 'مجموعة عمليات بتتنفّذ كلها أو مفيش ولا واحدة، وبتوصّل قاعدة البيانات من حالة صحيحة لحالة صحيحة.',
      example: 'تحويل درجة من دكتور لإدارة: خصم وإضافة لازم يكونوا معاملة واحدة، مش اتنين منفصلين.',
      tip: 'الحروف ACID: الذرّية، الاتساق، العزل، والدوام.' },
    { keys: ['كائن', 'oop', 'class', 'كائنات'], title: 'OOP',
      simple: 'بتنظّم الكود على شكل كائنات فيها بيانات (خصائص) وسلوك (دوال).',
      example: 'class Student { name; gpa; enroll(course) } — الكائن هو طالب واحد بعينه.',
      tip: 'الأربعة الكبار: Encapsulation، Inheritance، Polymorphism، وAbstraction.' },
    { keys: ['وراثة', 'inheritance', 'extends'], title: 'Inheritance',
      simple: 'صنف بيورث خصائص ودوال صنف تاني، فتعيد استخدام الكود من غير تكرار.',
      example: 'class Doctor extends User — الدكتور واخد كل خصائص المستخدم وزوّد عليها رقم القسم.',
      tip: 'متستخدمهاش لمجرد إعادة الاستخدام؛ لو العلاقة "has-a" يبقى composition أنسب.' },
    { keys: ['Polymorphism', 'polymorphism', 'override'], title: 'Polymorphism',
      simple: 'نفس اسم الدالة، وسلوك مختلف حسب الكائن اللي بينفّذها.',
      example: 'دالة calculateGrade() بتتنفّذ بشكل مختلف في مقرر عملي ومقرر نظري.',
      tip: 'override = إعادة تعريف في الصنف الابن، overload = نفس الاسم بمعاملات مختلفة.' },
    { keys: ['تغليف', 'encapsulation', 'private', 'public'], title: 'Encapsulation',
      simple: 'تخبّي البيانات الداخلية وتسمح بالوصول ليها من خلال دوال محكومة.',
      example: 'private double gpa; و public double getGpa() — محدش يعدّل المعدل مباشرة.',
      tip: 'دي أساس الأمان في التطبيقات: أي حقل حساس يبقى private.' },
    { keys: ['عملية', 'process', 'thread', 'خيط'], title: 'Processes & Threads',
      simple: 'العملية برنامج شغّال بذاكرة خاصة، والخيط وحدة تنفيذ جوه العملية بتشارك نفس الذاكرة.',
      example: 'كل تاب في المتصفح عملية منفصلة، وجواها خيوط للرسم والتحميل.',
      tip: 'Threads أسرع في التبديل لكن محتاجة تزامن (locks) وإلا يحصل race condition.' },
    { keys: ['جدولة', 'scheduling', 'deadlock'], title: 'CPU Scheduling & Deadlock',
      simple: 'Scheduling اختيار العملية اللي هتشتغل دلوقتي. الـDeadlock عمليتين كل واحدة مستنية موارد التانية.',
      example: 'FCFS، SJF، Round Robin (شريحة زمنية)، Priority. وDeadlock بيحتاج 4 شروط معًا.',
      tip: 'في المسائل احسب متوسط وقت الانتظار لكل خوارزمية وقارن.' },
    { keys: ['osi', 'tcp', 'ip', 'شبكات', 'dns'], title: 'OSI & TCP/IP',
      simple: 'الشبكات متقسّمة طبقات، كل طبقة بتقدّم خدمة لللي فوقها.',
      example: '7 طبقات OSI: فيزيائي، ربط بيانات، شبكة، نقل، جلسة، تقديم، تطبيقات. DNS بيترجم الاسم لـIP.',
      tip: 'اعرف عند أي طبقة بيشتغل: الراوتر (شبكة)، السويتش (ربط بيانات)، الـTCP (نقل).' },
    { keys: ['تشفير', 'encryption', 'hash password', 'jwt', 'أمان'], title: 'Encryption & Authentication',
      simple: 'Encryption بيخلي البيانات غير مفهومة لغير صاحب المفتاح. كلمات المرور بتتخزن كـhash مش مشفّرة.',
      example: 'PBKDF2/BCrypt لكلمات المرور، وJWT للجلسات: توكن موقّع فيه الدور والصلاحيات.',
      tip: 'عمري متخزّن باسورد كنص صريح، واستخدم salt لكل مستخدم.' },
    { keys: ['rest', 'api', 'json', 'endpoint'], title: 'REST API',
      simple: 'اتفاق لتبادل البيانات بين الفرونت والباك باستخدام HTTP: GET للقراءة، POST للإضافة، PUT للتعديل، DELETE للحذف.',
      example: 'GET /api/courses/12/grades بيرجّع درجات المقرر 12 بصيغة JSON.',
      tip: 'الـstatus code جزء من العقد: 200 نجاح، 400 طلب غلط، 401 مش مسجّل، 403 ممنوع، 404 مش موجود.' },
    { keys: ['html', 'css', 'javascript', 'واجهة'], title: 'HTML, CSS & JavaScript',
      simple: 'HTML بتبني المحتوى، CSS بتظبط الشكل، JavaScript بتضيف السلوك.',
      example: '<div class="card">…</div> مع .card { border-radius: 12px } و document.querySelector(".card").addEventListener("click", …)',
      tip: 'ابني الصفحة الأول HTML بدون تنسيق، بعدها CSS، وبعدها JS. كده بتفصل المشاكل.' },
    { keys: ['تفاضل', 'derivative', 'نهايات', 'limit'], title: 'Derivatives & Limits',
      simple: 'النهاية بتوصف قيمة الدالة لما المتغير يقرّب من نقطة. Derivatives معدّل التغير اللحظي = ميل المماس.',
      example: 'ميل المنحنى y = x² عند x = 3 هو 6 لأن المشتقة 2x.',
      tip: 'اتدرّب على قواعد الاشتقاق: القوة، الضرب، القسمة، وسلسلة الدوال المركبة.' },
    { keys: ['تكامل', 'integral', 'integration'], title: 'Integration',
      simple: 'Integration بيجمع تأثير متغير مستمر — المساحة تحت المنحنى.',
      example: 'المسافة = تكامل السرعة بالنسبة للزمن.',
      tip: 'Integration والتقاضل عمليتين عكسيتين؛ لو مش لاقي الحل جرّب التعويض أو Hashing.' },
    { keys: ['احتمال', 'probability', 'توزيع', 'distribution'], title: 'Probability & Distributions',
      simple: 'Probability قياس لإمكانية الحدث بين 0 و1، والتوزيع بيوصف احتمالات كل القيم الممكنة.',
      example: 'احتمال ظهور صورة مرتين في رميتين = 0.25. التوزيع الطبيعي بيوصف درجات الامتحانات غالبًا.',
      tip: 'افرق بين المستقل والمشروط: P(A|B) = P(A∩B)/P(B).' },
    { keys: ['عرض وطلب', 'supply', 'demand', 'اقتصاد'], title: 'Supply & Demand',
      simple: 'الطلب كمية يريدها المشتري بسعر معيّن، والعرض كمية يقدّمها البائع. التقاطع هو سعر التوازن.',
      example: 'لو الجامعة رفعت سعر الخدمة، الطلب غالبًا يقل حسب المرونة.',
      tip: 'المرونة = نسبة تغير الكمية ÷ نسبة تغير السعر.' },
    { keys: ['معادلة محاسبية', 'accounting equation', 'قيد مزدوج', 'محاسبة'], title: 'Accounting Equation',
      simple: 'الأصول = الالتزامات + حقوق الملكية، وكل عملية بتتسجّل بقيد مزدوج (طرف مدين وطرف دائن متساويين).',
      example: 'شراء جهاز بـ10000 نقدًا: الأصل يزيد 10000 والنقدية تقل 10000، فالميزان يفضل متوازن.',
      tip: 'قبل أي قيد اسأل: إيه الحساب المدين وإيه الدائن؟ ومجموعهم لازم يتساوى.' },
    { keys: ['مزيج تسويقي', 'marketing mix', '4ps', 'تسويق'], title: 'Marketing Mix (4Ps)',
      simple: 'المنتج، السعر، التوزيع، والترويج — العناصر الأربعة اللي بتحدد خطة تسويق.',
      example: 'تطبيق توصيل: المنتج خدمة، السعر اشتراك، التوزيع عبر المتاجر الرقمية، الترويج إعلانات مستهدفة.',
      tip: 'أي حالة في الامتحان: حدد الـ4Ps بوضوح وقارن بالمنافس.' },
    { keys: ['swot', 'استراتيجية', 'strategy'], title: 'تحليل SWOT',
      simple: 'إطار لتقييم موقف المنظمة: قوة، ضعف، فرص، وتهديدات.',
      example: 'قوة: فريق متميز. ضعف: ميزانية محدودة. فرصة: سوق جديد. تهديد: منافس بيخفّض السعر.',
      tip: 'القوة/الضعف داخليين، والفرص/التهديدات خارجيين — ده اللي بيتسأل عليه.' },
    { keys: ['خلية', 'cell', 'وراثة', 'genetics'], title: 'Cell وInheritance',
      simple: 'Cell وحدة البناء، وInheritance انتقال الصفات عبر الجينات في DNA.',
      example: 'الانقسام الميتوزي بينتج خلايا متطابقة، والميوزي بينتج أمشاج بنص الكروموسومات.',
      tip: 'اربط كل عضو بوظيفته: Mitochondria للطاقة، Ribosome لبناء البروتين.' },
    { keys: ['حركية الدواء', 'pharmacokinetics', 'adme'], title: 'Pharmacokinetics',
      simple: 'اللي الجسم بيعمله بالدواء: امتصاص، توزيع، تمثيل غذائي، وإخراج (ADME).',
      example: 'نصف العمر (half-life) بيحدد كل قد إيه بيتاخد الدواء عشان يفضل تركيزه في المدى العلاجي.',
      tip: 'افرق بين pharmacokinetics (الجسم للدواء) وpharmacodynamics (الدواء للجسم).' },
    { keys: ['شكل الجرعة', 'dosage form', 'أقراص', 'tablet'], title: 'أشكال الجرعات',
      simple: 'الشكل الصيدلي اللي بيتاخد بيه الدواء: أقراص، كبسولات، شراب، مرهم، حقن.',
      example: 'المريض اللي عنده صعوبة بلع بياخد شراب أو حقن بدل الأقراص.',
      tip: 'اختيار الشكل بيعتمد على مكان التأثير وسرعة المفعول وحالة المريض.' }
  ];

  function normalize(s) {
    return String(s || '')
      .toLowerCase()
      .replace(/[أإآ]/g, 'ا')
      .replace(/ى/g, 'ي')
      .replace(/ة/g, 'ه')
      .replace(/[\u064B-\u065F\u0670]/g, '')
      .trim();
  }

  function findCourseByCode(courses, message) {
    var m = String(message).toUpperCase().match(/\b([A-Z]{2,4})\s?-?\s?(\d{3})\b/);
    if (!m) return null;
    var code = m[1] + m[2];
    for (var i = 0; i < courses.length; i++) {
      if (courses[i].code.toUpperCase() === code) return courses[i];
    }
    return null;
  }

  function findCourseByTopic(courses, message) {
    var q = normalize(message);
    var best = null, bestScore = 0;
    courses.forEach(function (c) {
      var score = 0;
      if (q.indexOf(normalize(c.nameAr)) >= 0) score += 5;
      (c.topics || []).forEach(function (t) {
        var nt = normalize(t);
        if (nt && q.indexOf(nt) >= 0) score += 4;
        else {
          var words = nt.split(/\s+/);
          words.forEach(function (w) {
            if (w.length > 3 && q.indexOf(w) >= 0) score += 1;
          });
        }
      });
      if (score > bestScore) { bestScore = score; best = c; }
    });
    return bestScore > 0 ? best : null;
  }

  function glossaryFor(message) {
    var q = normalize(message);
    var best = null, bestLen = 0;
    GLOSSARY.forEach(function (g) {
      g.keys.forEach(function (k) {
        var nk = normalize(k);
        if (nk && q.indexOf(nk) >= 0 && nk.length > bestLen) { best = g; bestLen = nk.length; }
      });
    });
    return best;
  }

  function overlap(a, b) {
    return a.day === b.day && a.startTime < b.endTime && b.startTime < a.endTime;
  }

  function hours(sections) {
    return sections.reduce(function (sum, s) { return sum + (s.creditHours || 3); }, 0);
  }

  /* ------------------------- نوايا المستشار ------------------------- */

  function explain(ctx, course, topicHint) {
    var g = glossaryFor(topicHint || '') || glossaryFor(ctx.message || '');
    var lines = [];
    var bullets = [];

    if (g) {
      bullets.push('**' + g.title + '** — ' + g.simple);
      bullets.push('مثال: ' + g.example);
      bullets.push('نصيحة مذاكرة: ' + g.tip);
      lines.push('شرح مبسّط لـ' + g.title + (course ? ' (مقرر ' + course.nameAr + ')' : '') + ':');
    } else if (course) {
      var topic = (course.topics && course.topics[0]) || course.nameAr;
      bullets.push('**' + course.nameAr + '** (' + course.code + ') — ' + course.creditHours + ' ساعات معتمدة، ' + (course.description || ''));
      bullets.push('المحاور: ' + (course.topics || []).map(englishTopic).join('، ') + '.');
      bullets.push('الموضوع اللي سألت عنه (' + englishTopic(topic) + ') هو أول محور في المقرر، وده مدخلك لباقي المحاور.');
      bullets.push('خطة مذاكرة: ابدأ بتعريف المحور، بعدها مثال محلول، وبعدها حل مسألتين لوحدك من غير ما تبص على الحل.');
      lines.push('مفيش شرح محفوظ للموضوع ده بالظبط، لكن ده كل اللي عندي عن المقرر نفسه:');
    } else {
      bullets.push('مش لاقي المقرر أو الموضوع ده في بياناتك. اكتب كود المقرر (مثال: CS211) أو اسم الموضوع (مثال: Stack، Normalization، الجداول).');
      lines.push('محتاج أعرف تقصد إيه بالظبط عشان أشرح صح:');
    }

    return {
      intent: 'explain',
      answer: lines.join('\n'),
      bullets: bullets,
      suggestions: ['اشرحلي ' + englishTopic((course && course.topics && course.topics[0]) || 'Stack'), 'اقترح مواد الترم الجاي', 'في تعارض في جدولي؟']
    };
  }

  function recommend(ctx) {
    var enrolled = ctx.enrolledCourseIds || [];
    var level = ctx.levelNumber || 1;
    var courses = ctx.courses || [];
    var maxHours = 18;
    var picked = [], total = 0, bullets = [], skipped = [];

    courses.forEach(function (c) {
      if (enrolled.indexOf(c.id) >= 0) return;
      if (c.levelNumber > level + 1) return;
      var prereqOk = !c.prerequisiteCode || ctx.completedCodes.indexOf(c.prerequisiteCode) >= 0;
      if (!prereqOk) {
        skipped.push(c.nameAr + ' (محتاج ' + c.prerequisiteCode + ')');
        return;
      }
      if (total + c.creditHours > maxHours) return;
      total += c.creditHours;
      picked.push(c);
    });

    if (picked.length) {
      bullets.push('عندك ' + picked.length + ' مقرر متاح مناسب لمستواك (' + total + ' ساعة معتمدة من أصل ' + maxHours + ' كحد أقصى للتحميل):');
      picked.forEach(function (c) {
        bullets.push('• ' + c.nameAr + ' (' + c.code + ') — ' + c.creditHours + ' ساعات' +
          (c.prerequisiteCode ? '، متطلب سابق ' + c.prerequisiteCode : '، مفيش متطلب سابق'));
      });
    } else {
      bullets.push('كل مقررات مستواك مسجّل فيها بالفعل. راجع صفحة "موادي" أو كلّم شؤون الطلاب لو محتاج تحميل إضافي.');
    }
    if (skipped.length) bullets.push('مؤجّل لحد ما تخلص متطلباته: ' + skipped.join('، ') + '.');

    return {
      intent: 'recommend',
      answer: 'ده ترشيحي للمواد بناءً على فرقتك والمتطلبات السابقة والحد الأقصى للتحميل:',
      bullets: bullets,
      courses: picked.map(function (c) { return { id: c.id, code: c.code, nameAr: c.nameAr }; }),
      suggestions: ['في تعارض في جدولي؟', 'اشرحلي ' + (picked[0] ? picked[0].nameAr : 'CS211'), 'إزاي أحسّن معدلي؟']
    };
  }

  function schedule(ctx) {
    var secs = ctx.sections || [];
    var conflicts = [];
    for (var i = 0; i < secs.length; i++) {
      for (var j = i + 1; j < secs.length; j++) {
        if (overlap(secs[i], secs[j])) conflicts.push([secs[i], secs[j]]);
      }
    }
    var bullets = [];
    if (!secs.length) {
      bullets.push('مفيش Sections مسجّلة عندك في الترم ده، فمفيش تعارضات.');
    } else if (!conflicts.length) {
      bullets.push('جدولك سليم: ' + secs.length + ' Section من غير أي تعارض في المواعيد.');
      var byDay = {};
      secs.forEach(function (s) { (byDay[s.day] = byDay[s.day] || []).push(s); });
      Object.keys(byDay).forEach(function (d) {
        bullets.push('• ' + d + ': ' + byDay[d].map(function (s) { return s.courseCode + ' ' + s.startTime + '-' + s.endTime; }).join(' | '));
      });
    } else {
      bullets.push('عندك ' + conflicts.length + ' تعارض:');
      conflicts.forEach(function (pair) {
        bullets.push('• ' + pair[0].courseCode + ' (' + pair[0].day + ' ' + pair[0].startTime + '-' + pair[0].endTime + ') يتعارض مع ' +
          pair[1].courseCode + ' (' + pair[1].day + ' ' + pair[1].startTime + '-' + pair[1].endTime + ')');
      });
      bullets.push('الحل: غيّر Section واحد منهم — كل مقرر عنده اتنين Sections على الأقل، والتسجيل متاح من صفحة "الجدول".');
    }
    return {
      intent: 'schedule',
      answer: 'مراجعة جدولك:',
      bullets: bullets,
      suggestions: ['اقترح مواد الترم الجاي', 'إزاي أحسّن معدلي؟', 'اشرحلي CS211']
    };
  }

  function grades(ctx) {
    var items = ctx.grades || [];
    var bullets = [];
    if (!items.length) {
      bullets.push('مفيش درجات مسجّلة ليك لحد الآن. لما الدكتور يرفع الدرجات هتلاقيها في صفحة "درجاتي".');
    } else {
      var total = 0;
      items.forEach(function (g) { total += g.percent; });
      var avg = total / items.length;
      var sorted = items.slice().sort(function (a, b) { return a.percent - b.percent; });
      bullets.push('متوسطك الحالي: ' + avg.toFixed(1) + '% (' + DemoData.gradePoint(avg).letter + ').');
      bullets.push('أقوى مقرر: ' + sorted[sorted.length - 1].courseName + ' — ' + sorted[sorted.length - 1].percent.toFixed(1) + '%');
      bullets.push('أضعف مقرر: ' + sorted[0].courseName + ' — ' + sorted[0].percent.toFixed(1) + '% — ده أولوية المذاكرة.');
      bullets.push('خطة عملية: ٤ جلسات أسبوعيًا للمقرر الأضعف (٤٥ دقيقة لكل جلسة)، وراجع مكوّن "الامتحان النهائي" لأنه 60% من الدرجة.');
    }
    return { intent: 'grades', answer: 'تحليل درجاتك:', bullets: bullets, suggestions: ['اقترح مواد الترم الجاي', 'في تعارض في جدولي؟'] };
  }

  function fallback(ctx) {
    return {
      intent: 'help',
      answer: 'أنا مستشارك الدراسي. أقدر أساعدك في الحاجات دي:',
      bullets: [
        '**شرح المواضيع**: اكتب اسم الموضوع أو كود المقرر، مثال: «اشرحلي Stack» أو «CS211».',
        '**اختيار المواد**: «اقترح مواد الترم الجاي» — بيراعي المتطلبات السابقة والحد الأقصى للتحميل.',
        '**مراجعة الجدول**: «في تعارض في جدولي؟» — بيكشف التعارض ويقترح حل.',
        '**تحليل الدرجات**: «إزاي أحسّن معدلي؟» — بيحدد أضعف مقرر ويقترح خطة.'
      ],
      suggestions: ['اشرحلي Data Structures', 'اقترح مواد الترم الجاي', 'في تعارض في جدولي؟', 'إزاي أحسّن معدلي؟']
    };
  }

  /* --------------------------- نقطة الدخول --------------------------- */
  function ask(ctx) {
    ctx = ctx || {};
    var message = String(ctx.message || '');
    var q = normalize(message);
    var courses = ctx.courses || [];

    if (!message.trim()) return fallback(ctx);

    if (/(تعارض|جدول|مواعيد|conflict|schedule)/.test(q)) return schedule(ctx);
    if (/(معدلي|درجاتي|درجات|نتيجه|نتيجة|gpa|grade)/.test(q) && !/(اشرح|فسر)/.test(q)) return grades(ctx);
    if (/(اقترح|رشح|اختار|أختار|اسجل|أسجل|مواد|خطه|خطة|توصيه|توصية|recommend)/.test(q)) return recommend(ctx);

    var course = findCourseByCode(courses, message) || findCourseByTopic(courses, message);
    if (/(اشرح|فسر|وضح|ايه يعني|يعني ايه|explain|what is)/.test(q) || course || glossaryFor(message)) {
      return explain(ctx, course, message);
    }
    return fallback(ctx);
  }

  global.Advisor = {
    ask: ask,
    glossary: GLOSSARY,
    normalize: normalize,
    findCourseByCode: findCourseByCode,
    findCourseByTopic: findCourseByTopic
  };
})(window);
