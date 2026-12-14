/* ==========================================================================
   advisor.js — مستشار الطالب (نسخة محلية rule-based)
   نفس منطق RuleBasedAdvisorService في الباك إند، بيشتغل من غير أي API key.
   ========================================================================== */
(function (global) {
  'use strict';

  /* قاموس مفاهيم: كل مدخل بيشرح الفكرة ببساطة + مثال + نصيحة مذاكرة */
  /* أسماء المحاور في البيانات عربية؛ الشيبس بتعرض المصطلح الإنجليزي زي ما في المقرر. */
  var TOPIC_NAMES = [
    ['المعادلات التفاضلية البسيطة','Simple Differential Equations'],
    ['المتغيرات وأنواع البيانات','Variables and Data Types'],
    ['العلاقة بين البناء والفعل','Structure Activity Relationship'],
    ['المتتابعات والمتسلسلات','Sequences and Series'],
    ['دوائر التوالي والتوازي','Series and Parallel Circuits'],
    ['معادلات الرتبة الأولى','First Order Equations'],
    ['قواعد البيانات والنشر','Databases and Deployment'],
    ['القيمة الزمنية للنقود','Time Value of Money'],
    ['حل المشكلات الهندسية','Engineering Problem Solving'],
    ['الاختبارات الإحصائية','Statistical Tests'],
    ['المسؤولية الاجتماعية','Social Responsibility'],
    ['الاستراتيجيات العامة','Generic Strategies'],
    ['البرمجة بلغة بايثون','Python Programming'],
    ['الجداول الإلكترونية','Spreadsheets'],
    ['المتغيرات العشوائية','Random Variables'],
    ['البرمجة الديناميكية','Dynamic Programming'],
    ['دورة حياة البرمجيات','Software Lifecycle'],
    ['المحاكاة الافتراضية','Virtualization'],
    ['الموازنة الرأسمالية','Capital Budgeting'],
    ['المصطلحات التشريحية','Anatomical Terminology'],
    ['أدوية الجهاز العصبي','CNS Drugs'],
    ['الروابط الكيميائية','Chemical Bonds'],
    ['الإحداثيات القطبية','Polar Coordinates'],
    ['الأبعاد والتسامحات','Dimensions and Tolerances'],
    ['التطبيقات الهندسية','Engineering Applications'],
    ['تقييم الأثر البيئي','Environmental Impact Assessment'],
    ['المصفوفات والقوائم','Arrays and Linked Lists'],
    ['المعاملات والفهارس','Transactions and Indexes'],
    ['الخوارزميات الجشعة','Greedy Algorithms'],
    ['المعادلة المحاسبية','Accounting Equation'],
    ['استراتيجيات المنتج','Product Strategies'],
    ['التكاليف المعيارية','Standard Costs'],
    ['المصطلحات الصيدلية','Pharmaceutical Terminology'],
    ['المجموعات الوظيفية','Functional Groups'],
    ['التفاعلات الدوائية','Drug Interactions'],
    ['الدوال والمنحنيات','Functions and Curves'],
    ['النهايات والاتصال','Limits and Continuity'],
    ['الاتزان الكيميائي','Chemical Equilibrium'],
    ['المكثفات والملفات','Capacitors and Inductors'],
    ['الإجهاد والانفعال','Stress and Strain'],
    ['الدوائر المتكاملة','Integrated Circuits'],
    ['دورة حياة المشروع','Project Lifecycle'],
    ['الحلقات التكرارية','Loops'],
    ['الدوال والمصفوفات','Functions and Arrays'],
    ['تعقيد الخوارزميات','Big-O'],
    ['الأصناف والكائنات','Classes and Objects'],
    ['التغليف والواجهات','Encapsulation and Interfaces'],
    ['الانحدار والتصنيف','Regression and Classification'],
    ['الحسابات الختامية','Closing Accounts'],
    ['الثقافة التنظيمية','Organizational Culture'],
    ['الدراسة الميدانية','Field Study'],
    ['التحكم في الإطلاق','Release Control'],
    ['الأدوية المستهدفة','Targeted Drugs'],
    ['المسؤولية المهنية','Professional Liability'],
    ['الكهرباء الساكنة','Electrostatics'],
    ['أخلاقيات الهندسة','Engineering Ethics'],
    ['الدورات الحرارية','Thermodynamic Cycles'],
    ['المعادلات الخطية','Linear Equations'],
    ['العلاقات والدوال','Relations and Functions'],
    ['الفضاءات المتجهة','Vector Spaces'],
    ['العروض التقديمية','Presentations'],
    ['العنونة والتوجيه','Addressing and Routing'],
    ['العمليات والخيوط','Processes and Threads'],
    ['التصميم المعماري','Architectural Design'],
    ['الكتابة الإدارية','Business Writing'],
    ['رأس المال العامل','Working Capital'],
    ['العلامة التجارية','Branding'],
    ['الميزة التنافسية','Competitive Advantage'],
    ['التعبئة والتغليف','Packaging'],
    ['المضادات الحيوية','Antibiotics'],
    ['الرعاية الصيدلية','Pharmaceutical Care'],
    ['الوصفات المحظورة','Controlled Prescriptions'],
    ['مراجعة الأدبيات','Literature Review'],
    ['القياس والوحدات','Measurement and Units'],
    ['الإسقاط الهندسي','Orthographic Projection'],
    ['المساقط الثلاثة','Three Views'],
    ['النماذج الأولية','Prototyping'],
    ['معالجة المخلفات','Waste Treatment'],
    ['البحث الأكاديمي','Academic Research'],
    ['المكدس والطابور','Stack and Queue'],
    ['الرسوم البيانية','Graphs'],
    ['الاحتمال الشرطي','Conditional Probability'],
    ['الشبكات العصبية','Neural Networks'],
    ['الثغرات الشائعة','Common Vulnerabilities'],
    ['النشر والمراقبة','Deployment and Monitoring'],
    ['القوائم المالية','Financial Statements'],
    ['المزيج التسويقي','Marketing Mix'],
    ['الأسواق المالية','Financial Markets'],
    ['المخاطر والعائد','Risk and Return'],
    ['الأوراق المالية','Securities'],
    ['أخلاقيات المهنة','Professional Ethics'],
    ['الحموض والقواعد','Acids and Bases'],
    ['الكروماتوغرافيا','Chromatography'],
    ['التقييم المخبري','Laboratory Assessment'],
    ['الأمراض المزمنة','Chronic Diseases'],
    ['الموقع والتجهيز','Site and Setup'],
    ['الرقابة النوعية','Quality Control'],
    ['البرمجة الشيئية','OOP'],
    ['المفتاح الأساسي','Primary Key'],
    ['المفتاح الأجنبي','Foreign Key'],
    ['اختيار الموضوع','Topic Selection'],
    ['التيار المتردد','AC Current'],
    ['القانون الثاني','Second Law'],
    ['منهجية التصميم','Design Methodology'],
    ['التخطيط الزمني','Scheduling'],
    ['استجابة النظام','System Response'],
    ['العرض التقديمي','Presentation'],
    ['المنطق الرياضي','Mathematical Logic'],
    ['تمثيل البيانات','Data Representation'],
    ['نماذج البيانات','Data Models'],
    ['التعقيد الزمني','Big-O'],
    ['البحث والعوامل','Search and Heuristics'],
    ['التعلم المراقب','Supervised Learning'],
    ['أنواع المنظمات','Organization Types'],
    ['الاقتصاد الكلي','Macroeconomics'],
    ['التواصل اللفظي','Verbal Communication'],
    ['الأصول الثابتة','Fixed Assets'],
    ['السلوك الشرائي','Buying Behavior'],
    ['التسويق الرقمي','Digital Marketing'],
    ['قواعد البيانات','Databases'],
    ['قرارات التسعير','Pricing Decisions'],
    ['الضغط الأسموزي','Osmotic Pressure'],
    ['الهيدروكربونات','Hydrocarbons'],
    ['التحليل الطيفي','Spectroscopy'],
    ['الجرعات السامة','Toxic Doses'],
    ['السموم البيئية','Environmental Toxins'],
    ['مراجعة الأدوية','Medication Review'],
    ['التركيب الذري','Atomic Structure'],
    ['الجمل الشرطية','Conditional Statements'],
    ['إدارة المخاطر','Risk Management'],
    ['الجبر الأساسي','Basic Algebra'],
    ['الشغل والطاقة','Work and Energy'],
    ['الجدول الدوري','Periodic Table'],
    ['الرسم الهندسي','Engineering Drawing'],
    ['مكونات الحاسب','Computer Components'],
    ['الرسم بالحاسب','Computer Aided Drawing'],
    ['تصميم الكمرات','Beam Design'],
    ['القانون الأول','First Law'],
    ['الرفع المساحي','Surveying'],
    ['اختيار المواد','Material Selection'],
    ['توثيق التصميم','Design Documentation'],
    ['نظرية الأعداد','Number Theory'],
    ['القيم الذاتية','Eigenvalues'],
    ['معالجة النصوص','Word Processing'],
    ['جدولة المعالج','CPU Scheduling'],
    ['إدارة الذاكرة','Memory Management'],
    ['جمع المتطلبات','Requirements Gathering'],
    ['تمثيل المعرفة','Knowledge Representation'],
    ['تقييم النماذج','Model Evaluation'],
    ['أمن التطبيقات','Application Security'],
    ['وظائف الإدارة','Management Functions'],
    ['القيد المزدوج','Double Entry'],
    ['العمل الجماعي','Teamwork'],
    ['إعداد القوائم','Statement Preparation'],
    ['تخطيط الإنتاج','Production Planning'],
    ['سلسلة الإمداد','Supply Chain'],
    ['التحول الرقمي','Digital Transformation'],
    ['أمن المعلومات','Information Security'],
    ['أشكال الجرعات','Dosage Forms'],
    ['الضوء والمادة','Light and Matter'],
    ['الجهاز الهضمي','Digestive System'],
    ['الجهاز الدوري','Circulatory System'],
    ['الجهاز العصبي','Nervous System'],
    ['مراقبة الجودة','Quality Control'],
    ['أدوية الأورام','Oncology Drugs'],
    ['التثقيف الصحي','Health Education'],
    ['قانون الصيدلة','Pharmacy Law'],
    ['تسجيل الأدوية','Drug Registration'],
    ['الرسم البياني','Graph'],
    ['قوانين نيوتن','Newton\'s Laws'],
    ['مهنة المهندس','Engineering Profession'],
    ['عزم الانحناء','Bending Moment'],
    ['قياس الزوايا','Angle Measurement'],
    ['تحويل لابلاس','Laplace Transform'],
    ['أنظمة التحكم','Control Systems'],
    ['تعدد الأشكال','Polymorphism'],
    ['نظام الأعداد','Number Systems'],
    ['نظام الملفات','File System'],
    ['التعلم الآلي','Machine Learning'],
    ['معالجة اللغة','Language Processing'],
    ['نماذج الخدمة','Service Models'],
    ['بيئة الأعمال','Business Environment'],
    ['العرض والطلب','Supply and Demand'],
    ['بحوث التسويق','Marketing Research'],
    ['تقييم الأسهم','Stock Valuation'],
    ['إدارة الجودة','Quality Management'],
    ['تكلفة المنتج','Product Costing'],
    ['فكرة المشروع','Project Idea'],
    ['دراسة الجدوى','Feasibility Study'],
    ['تقييم الأداء','Performance Appraisal'],
    ['مهنة الصيدلة','Pharmacy Profession'],
    ['جذور الكلمات','Word Roots'],
    ['حركية الدواء','Pharmacokinetics'],
    ['تصميم الدواء','Drug Design'],
    ['شراء المخزون','Inventory Purchasing'],
    ['إدارة الفريق','Team Management'],
    ['نظم التشغيل','Operating Systems'],
    ['الخوارزميات','Algorithms'],
    ['مراكز الثقل','Centroids'],
    ['الترانزستور','Transistor'],
    ['تلوث المياه','Water Pollution'],
    ['بنية الحاسب','Computer Architecture'],
    ['لغة التجميع','Assembly Language'],
    ['أمن الشبكات','Network Security'],
    ['خطة المشروع','Project Plan'],
    ['واجهات REST','REST APIs'],
    ['تقسيم السوق','Market Segmentation'],
    ['تحليل النسب','Ratio Analysis'],
    ['نموذج العمل','Business Model'],
    ['كفاءة السوق','Market Efficiency'],
    ['أدوية القلب','Cardiac Drugs'],
    ['الاختبارات','Testing'],
    ['الاستاتيكا','Statics'],
    ['الإنتروبيا','Entropy'],
    ['الإحداثيات','Coordinates'],
    ['دالة النقل','Transfer Function'],
    ['التحكم PID','PID Control'],
    ['دعم القرار','Decision Support'],
    ['تحليل SWOT','SWOT Analysis'],
    ['الاختصارات','Abbreviations'],
    ['الأيزومرات','Isomers'],
    ['المستقبلات','Receptors'],
    ['دقة القياس','Measurement Accuracy'],
    ['الاحتمالات','Probabilities'],
    ['التوزيعات','Distributions'],
    ['قانون أوم','Ohm\'s Law'],
    ['المتغيرات','Variables'],
    ['الميزانية','Budgeting'],
    ['خطة العمل','Business Plan'],
    ['الاستدامة','Sustainability'],
    ['المجموعات','Sets'],
    ['المصفوفات','Arrays'],
    ['نموذج OSI','OSI Model'],
    ['HTML وCSS','HTML and CSS'],
    ['الموازنات','Budgets'],
    ['التعويضات','Compensation'],
    ['التفاعلات','Reactions'],
    ['الكبسولات','Capsules'],
    ['الاستقرار','Stability'],
    ['البكتيريا','Bacteria'],
    ['الفيروسات','Viruses'],
    ['المعاملات','Transactions'],
    ['الاحتكاك','Friction'],
    ['الالتواء','Torsion'],
    ['المكبرات','Amplifiers'],
    ['المحددات','Determinants'],
    ['فرّق تسد','Divide and Conquer'],
    ['المصادقة','Authentication'],
    ['الحاويات','Containers'],
    ['التكاليف','Costs'],
    ['المخصصات','Provisions'],
    ['الانحدار','Regression'],
    ['الدافعية','Motivation'],
    ['الجماعات','Groups'],
    ['المشتقات','Derivatives'],
    ['القياسات','Measurements'],
    ['المحاليل','Solutions'],
    ['المعلقات','Suspensions'],
    ['المعايرة','Titration'],
    ['الفطريات','Fungi'],
    ['الاحتمال','Probability'],
    ['المصفوفة','Array'],
    ['الكائنات','Objects'],
    ['العمليات','Processes'],
    ['المحاسبة','Accounting'],
    ['المخزون','Inventory'],
    ['التحليل','Analysis'],
    ['الحلقات','Loops'],
    ['الدايود','Diode'],
    ['الميزان','Leveling'],
    ['الشبكات','Networks'],
    ['الأشجار','Trees'],
    ['المعالج','Processor'],
    ['الذاكرة','Memory'],
    ['التطبيع','Normalization'],
    ['التشفير','Encryption'],
    ['التوثيق','Documentation'],
    ['المرونة','Elasticity'],
    ['التخطيط','Planning'],
    ['التنظيم','Organizing'],
    ['القيادة','Leadership'],
    ['الرقابة','Control'],
    ['الترويج','Promotion'],
    ['العينات','Sampling'],
    ['الاتصال','Communication'],
    ['المحافظ','Portfolios'],
    ['التنفيذ','Implementation'],
    ['التمويل','Financing'],
    ['التوظيف','Recruitment'],
    ['التدريب','Training'],
    ['الروابط','Bonds'],
    ['الاتزان','Equilibrium'],
    ['الأنسجة','Tissues'],
    ['اللزوجة','Viscosity'],
    ['الوصفات','Prescriptions'],
    ['المراهم','Ointments'],
    ['الأقراص','Tablets'],
    ['التعقيم','Sterilization'],
    ['الترياق','Antidote'],
    ['التسعير','Pricing'],
    ['التصنيع','Manufacturing'],
    ['التعبئة','Packaging'],
    ['التفاضل','Derivatives'],
    ['التكامل','Integration'],
    ['الوراثة','Inheritance'],
    ['الفهارس','Indexes'],
    ['العودية','Recursion'],
    ['التعقيد','Big-O'],
    ['الطابور','Queue'],
    ['التغليف','Encapsulation'],
    ['التجريد','Abstraction'],
    ['الجدولة','Scheduling'],
    ['التجزئة','Hashing'],
    ['التسويق','Marketing'],
    ['العزوم','Moments'],
    ['الدوال','Functions'],
    ['العروض','Presentations'],
    ['الخلية','Cell'],
    ['السموم','Toxins'],
    ['الشجرة','Tree'],
    ['المكدس','Stack'],
    ['الخيوط','Threads'],
    ['الفهرس','Index'],
    ['العرض','Supply'],
    ['الأيض','Metabolism'],
    ['الغدد','Glands'],
    ['البحث','Research']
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

  function matchesTopic(message, topic) {
    var text = normalize(message || ''), ar = normalize(topic || ''), en = normalize(englishTopic(topic || ''));
    return (ar && text.indexOf(ar) >= 0) || (en && text.indexOf(en) >= 0);
  }

  function words(text) {
    var out = {};
    normalize(text || '').split(/[\s\-&\/(),.]+/).forEach(function (w) {
      if (!w) return;
      if (w.length > 3 && w.charAt(w.length - 1) === 's') w = w.slice(0, -1);
      out[w] = 1;
    });
    return out;
  }
  function subset(a, b) {
    for (var k in a) if (!(k in b)) return false;
    return true;
  }
  function conceptForTopic(topic) {
    var name = words(englishTopic(topic || ''));
    if (!Object.keys(name).length) return null;
    for (var i = 0; i < GLOSSARY.length; i++) {
      var title = words(GLOSSARY[i].title);
      if (!Object.keys(title).length) continue;
      if (subset(name, title) || subset(title, name)) return GLOSSARY[i];
    }
    return null;
  }

  function explain(ctx, course, topicHint) {
    var topics = (course && course.topics) || [];
    var askedTopic = null;
    for (var i = 0; i < topics.length; i++) if (matchesTopic(ctx.message, topics[i])) { askedTopic = topics[i]; break; }
    var g = askedTopic ? conceptForTopic(askedTopic)
          : (glossaryFor(topicHint || '') || glossaryFor(ctx.message || '') || glossaryFor(topics.join('|')));
    var lines = [], bullets = [];

    if (g) {
      bullets.push('**' + g.title + '** — ' + g.simple);
      bullets.push('مثال: ' + g.example);
      bullets.push('نصيحة مذاكرة: ' + g.tip);
      lines.push('شرح مبسّط لـ' + g.title + (course ? ' (مقرر ' + course.nameAr + ')' : '') + ':');
    } else if (course) {
      var covered = topics.filter(function (t) { return glossaryFor(t); }).map(englishTopic);
      var named = askedTopic ? englishTopic(askedTopic) : null;
      bullets.push('**' + course.nameAr + '** (' + course.code + ') — ' + course.creditHours + ' ساعات معتمدة، ' + (course.description || ''));
      if (topics.length) bullets.push('المحاور: ' + topics.map(englishTopic).join('، ') + '.');
      if (covered.length) bullets.push('المواضيع اللي عندي شرح ليها في المقرر ده: ' + covered.join('، ') + '.');
      bullets.push('خطة مذاكرة: ابدأ بتعريف ' + (named || 'المحور') + ' من المحاور اللي فوق، بعدها مثال محلول، وبعدها حل مسألتين لوحدك من غير ما تبص على الحل.');
      lines.push(named ? 'مفيش شرح محفوظ لـ' + named + ' عندي لحد الآن، ومش هشرحلك موضوع تاني مكانه:'
                       : 'مفيش شرح محفوظ للموضوع ده عندي لحد الآن:');
    } else {
      bullets.push('مش لاقي المقرر أو الموضوع ده في بياناتك. اكتب كود المقرر (مثال: CS211) أو اسم الموضوع (مثال: Stack، Normalization، الجداول).');
      lines.push('محتاج أعرف تقصد إيه بالظبط عشان أشرح صح:');
    }

    var nextChip = askedTopic ? englishTopic(askedTopic) : englishTopic(topics[0] || 'Stack');
    return {
      intent: 'explain',
      answer: lines.join('\n'),
      bullets: bullets,
      suggestions: ['اشرحلي ' + nextChip, 'اقترح مواد الترم الجاي', 'في تعارض في جدولي؟']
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
