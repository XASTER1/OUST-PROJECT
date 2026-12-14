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

  /* قاموس مفاهيم: كل مدخل بيشرح الفكرة ببساطة + مثال + نصيحة مذاكرة */
  var GLOSSARY = [
    { keys: ['مكدس', 'stack'], title: 'Stack',
      simple: 'بنية LIFO — آخر حاجة دخلت أول حاجة تطلع، زي رصة أطباق.',
      example: 'زرار الـUndo، وترتيب استدعاء الدوال (call stack)، وتحويل التعبيرات الرياضية.',
      tip: 'العمليات push/pop من طرف واحد في O(1)، فلو المسألة فيها رجوع لآخر خطوة فالإجابة غالبًا Stack.' },
    { keys: ['طابور', 'queue'], title: 'Queue',
      simple: 'بنية FIFO — أول واحد دخل أول واحد يخرج.',
      example: 'طابور الطباعة، ومعالجة الطلبات على السيرفر، وخوارزمية BFS.',
      tip: 'لو المسألة فيها "بالترتيب اللي وصلوا بيه" فده Queue، ولو "الأقرب أولاً" يبقى Priority Queue.' },
    { keys: ['مصفوفة', 'array'], title: 'Array',
      simple: 'مكان واحد في الذاكرة فيه عناصر من نفس النوع مرتّبة جنب بعض، وكل عنصر ليه index يبدأ من صفر.',
      example: 'درجات 5 طلاب [80, 65, 90, 72, 88]: الدرجة التالتة في marks[2] في زمن ثابت O(1).',
      tip: 'الوصول بالمكان سريع، لكن الإضافة أو الحذف في النص بتكلّف O(n).' },
    { keys: ['قائمة مترابطة', 'linked list'], title: 'Linked List',
      simple: 'كل عنصر node فيه القيمة ومؤشر للعنصر اللي بعده، فمش لازم يكونوا جنب بعض في الذاكرة.',
      example: 'الإضافة في أول القائمة O(1) لأنك بتغيّر مؤشر واحد، لكن الوصول للعنصر 100 محتاج تمشي عليهم.',
      tip: 'قارنها بArray: لو الإدخال والحذف كتير من الأول، الـlinked list أنسب.' },
    { keys: ['شجرة', 'tree'], title: 'Tree',
      simple: 'عُقد متصلة بفروع من غير أي دورة، وفيها جذر واحد. Binary Tree كل عقدة فيها طفلين على الأكثر.',
      example: 'Binary Search Tree (BST) بتخلي البحث O(log n) لو Tree متوازنة.',
      tip: 'اتأكد من ترتيب المشي: In-order في BST بيطلع القيم مرتّبة تصاعديًا.' },
    { keys: ['رسم بياني', 'graph'], title: 'Graph',
      simple: 'عُقد (vertices) وخطوط بينها (edges)، ممكن موجّهة أو غير موجّهة وموزونة أو لأ.',
      example: 'خرايط الطرق، وشبكات التواصل، والـdependencies بين الملفات.',
      tip: 'BFS بيطلع أقصر مسار بعدد الخطوات، وDijkstra لو فيه أوزان.' },
    { keys: ['عودية', 'recursion'], title: 'Recursion',
      simple: 'دالة بتنادي نفسها على نسخة أصغر من المسألة لحد ما توصل للحالة الأساسية (base case).',
      example: 'fact(n) = n * fact(n-1) وحالة التوقف fact(1) = 1.',
      tip: 'أي حل عودي لازم فيه حالة توقف واضحة وخطوة بتقرّب منها، وإلا يحصل Stack Overflow.' },
    { keys: ['تعقيد', 'complexity', 'big o'], title: 'Big-O',
      simple: 'مقياس لسرعة نمو زمن التنفيذ مع حجم البيانات n، مش للثواني.',
      example: 'O(1) ثابت، O(log n) زي البحث الثنائي، O(n) مرور واحد، O(n log n) الترتيب الفعّال، O(n²) حلقتين متداخلتين.',
      tip: 'عدّ الحلقات المتداخلة واضربها في حجم البيانات؛ الحلقة اللي بتقسّم n على 2 كل مرة = log n.' },
    { keys: ['تطبيع', 'normalization'], title: 'Normalization',
      simple: 'خطوات لتقليل التكرار وتناقض البيانات بتقسيم الجداول على أساس التبعيات الوظيفية.',
      example: '1NF قيم ذرية، 2NF مفيش تبعية جزئية، 3NF مفيش تبعية متعدية.',
      tip: 'لو بتصمم ERD اسأل: هل كل حقل بيعتمد على المفتاح الأساسي بالكامل؟ لو لأ افصل الجدول.' },
    { keys: ['join', 'sql', 'ربط الجداول'], title: 'ربط الجداول (JOIN)',
      simple: 'JOIN بيجمع صفوف من جدولين على أساس عمود مشترك. INNER بيرجّع المطابق بس، وLEFT بيرجّع كل صفوف الشمال.',
      example: 'SELECT s.FullName, g.Total FROM Users s JOIN Grades g ON g.StudentId = s.Id;',
      tip: 'استخدم aliases لو الأعمدة متشابهة، ومتنساش WHERE قبل GROUP BY.' },
    { keys: ['فهرس', 'index'], title: 'Indexes',
      simple: 'هيكل مساعد بيسرّع البحث في عمود معيّن، لكنه بيكلّف وقت ومساحة عند الإضافة والتعديل.',
      example: 'CREATE INDEX IX_Users_Username ON Users(Username) بيخلي البحث بالكود فوري.',
      tip: 'افهرس أعمدة WHERE وJOIN، ومتفهرسش كل حاجة.' },
    { keys: ['كائن', 'oop', 'class'], title: 'OOP',
      simple: 'بتنظّم الكود على شكل كائنات فيها بيانات (خصائص) وسلوك (دوال).',
      example: 'class Student { Name; Gpa; Enroll(course) } — الكائن طالب واحد بعينه.',
      tip: 'الأربعة الكبار: Encapsulation، Inheritance، Polymorphism، وAbstraction.' },
    { keys: ['وراثة', 'inheritance'], title: 'Inheritance',
      simple: 'صنف بيورث خصائص ودوال صنف تاني فتعيد استخدام الكود من غير تكرار.',
      example: 'class Doctor : User — الدكتور واخد كل خصائص المستخدم وزوّد عليها.',
      tip: 'متستخدمهاش لمجرد إعادة الاستخدام؛ لو العلاقة has-a يبقى composition أنسب.' },
    { keys: ['Polymorphism', 'polymorphism'], title: 'Polymorphism',
      simple: 'نفس اسم الدالة وسلوك مختلف حسب الكائن اللي بينفّذها.',
      example: 'CalculateGrade() بتتنفّذ بشكل مختلف في مقرر عملي ومقرر نظري.',
      tip: 'override = إعادة تعريف في الصنف الابن، overload = نفس الاسم بمعاملات مختلفة.' },
    { keys: ['تشفير', 'encryption', 'jwt', 'أمان'], title: 'Encryption & Authentication',
      simple: 'Encryption بيخلي البيانات غير مفهومة لغير صاحب المفتاح. كلمات المرور بتتخزن كـhash مش مشفّرة.',
      example: 'PBKDF2/BCrypt لكلمات المرور، وJWT للجلسات: توكن موقّع فيه الدور والصلاحيات.',
      tip: 'عمري متخزّن باسورد كنص صريح، واستخدم salt لكل مستخدم.' },
    { keys: ['rest', 'api', 'endpoint'], title: 'REST API',
      simple: 'اتفاق لتبادل البيانات عبر HTTP: GET قراءة، POST إضافة، PUT تعديل، DELETE حذف.',
      example: 'GET /api/courses/12 بيرجّع بيانات المقرر بصيغة JSON.',
      tip: 'الـstatus code جزء من العقد: 200 نجاح، 401 مش مسجّل، 403 ممنوع، 404 مش موجود.' },
    { keys: ['تفاضل', 'derivative'], title: 'Derivatives',
      simple: 'Derivatives معدّل التغير اللحظي = ميل المماس للمنحنى.',
      example: 'ميل y = x² عند x = 3 هو 6 لأن المشتقة 2x.',
      tip: 'اتدرّب على قواعد القوة والضرب والقسمة وسلسلة الدوال المركبة.' },
    { keys: ['تكامل', 'integral'], title: 'Integration',
      simple: 'Integration بيجمع تأثير متغير مستمر — المساحة تحت المنحنى.',
      example: 'المسافة = تكامل السرعة بالنسبة للزمن.',
      tip: 'Integration والتقاضل عمليتين عكسيتين؛ لو مش لاقي الحل جرّب التعويض أو Hashing.' },
    { keys: ['احتمال', 'probability'], title: 'Probability & Distributions',
      simple: 'Probability قياس لإمكانية الحدث بين 0 و1، والتوزيع بيوصف احتمالات كل القيم الممكنة.',
      example: 'احتمال ظهور صورة مرتين في رميتين = 0.25.',
      tip: 'افرق بين المستقل والمشروط: P(A|B) = P(A∩B)/P(B).' },
    { keys: ['عرض وطلب', 'supply', 'demand'], title: 'Supply & Demand',
      simple: 'الطلب كمية يريدها المشتري بسعر معيّن، والعرض كمية يقدّمها البائع، والتقاطع هو سعر التوازن.',
      example: 'لو الجامعة رفعت سعر الخدمة، الطلب غالبًا يقل حسب المرونة.',
      tip: 'المرونة = نسبة تغير الكمية ÷ نسبة تغير السعر.' },
    { keys: ['محاسبة', 'accounting', 'قيد مزدوج'], title: 'Accounting Equation',
      simple: 'الأصول = الالتزامات + حقوق الملكية، وكل عملية بتتسجّل بقيد مزدوج متساوي الطرفين.',
      example: 'شراء جهاز بـ10000 نقدًا: الأصل يزيد 10000 والنقدية تقل 10000.',
      tip: 'قبل أي قيد اسأل: إيه المدين وإيه الدائن؟ والمجموع لازم يتساوى.' },
    { keys: ['تسويق', 'marketing mix'], title: 'Marketing Mix (4Ps)',
      simple: 'المنتج، السعر، التوزيع، والترويج — العناصر الأربعة اللي بتحدد خطة تسويق.',
      example: 'تطبيق توصيل: المنتج خدمة، السعر اشتراك، التوزيع متاجر رقمية، الترويج إعلانات مستهدفة.',
      tip: 'أي حالة في الامتحان: حدد الـ4Ps بوضوح وقارن بالمنافس.' },
    { keys: ['حركية الدواء', 'pharmacokinetics'], title: 'Pharmacokinetics',
      simple: 'اللي الجسم بيعمله بالدواء: امتصاص، توزيع، تمثيل غذائي، وإخراج (ADME).',
      example: 'نصف العمر (half-life) بيحدد كل قد إيه بيتاخد الدواء.',
      tip: 'افرق بين pharmacokinetics (الجسم للدواء) وpharmacodynamics (الدواء للجسم).' },
    { keys: ['خلية', 'cell'], title: 'Cell',
      simple: 'Cell وحدة بناء الكائن الحي، وكل عضية فيها ليها وظيفة محددة.',
      example: 'Mitochondria بتنتج الطاقة، وRibosome بيبني البروتين.',
      tip: 'اربط كل عضية بوظيفتها؛ ده أكتر سؤال بيتكرر.' },
    { keys: ['شبكات', 'osi', 'tcp'], title: 'OSI & TCP/IP',
      simple: 'الشبكات متقسّمة طبقات، كل طبقة بتقدّم خدمة لللي فوقها.',
      example: '7 طبقات OSI: فيزيائي، ربط بيانات، شبكة، نقل، جلسة، تقديم، تطبيقات.',
      tip: 'اعرف عند أي طبقة بيشتغل: الراوتر (شبكة)، السويتش (ربط بيانات)، TCP (نقل).' },
    { keys: ['الجبر الأساسي', 'basic algebra'], title: 'Basic Algebra',
      simple: 'حل المعادلات وتبسيط التعبيرات الجبرية بالقواعد الأساسية: الجمع والطرح والضرب والقسمة على المجهول.',
      example: '2x + 5 = 13 → 2x = 8 → x = 4.',
      tip: 'اتعامل مع المعادلة ككفة ميزان: أي عملية تعملها في طرف اعملها في التاني.' },
    { keys: ['القياس والوحدات', 'measurement and units'], title: 'Measurement and Units',
      simple: 'القياس مقارنة كمية بمرجع متفق عليه، والوحدات هي المرجع: متر، كيلوجرام، ثانية.',
      example: 'سرعة 72 km/h = 20 m/s لأن 72 ÷ 3.6 = 20.',
      tip: 'حوّل للوحدات الأساسية (SI) قبل أي حساب، وبعدها رجّع الوحدة المطلوبة.' },
    { keys: ['التركيب الذري', 'atomic structure'], title: 'Atomic Structure',
      simple: 'الذرة نواة فيها بروتونات ونيوترونات، وحواليها إلكترونات في مستويات طاقة.',
      example: 'عدد البروتونات هو العدد الذري: الكربون 6 بروتونات و6 إلكترونات متعادل.',
      tip: 'العدد الذري يحدد العنصر، والعدد الكتلي يحدد النظير؛ متلخبطهمش في الامتحان.' },
    { keys: ['مهنة المهندس', 'engineering profession'], title: 'Engineering Profession',
      simple: 'دور المهندس إنه يحوّل احتياج واقعي لحل تقني آمن وقابل للتنفيذ، مع مسؤولية مهنية وأخلاقية على القرار.',
      example: 'قرار اختيار مادة لكوبري مش قرار أداء بس، فيه مسؤولية سلامة على المستخدمين.',
      tip: 'في أي حالة عملية، اذكر القيود (تكلفة، سلامة، وقت) قبل ما تقترح الحل.' },
    { keys: ['مكونات الحاسب', 'computer components'], title: 'Computer Components',
      simple: 'الحاسب وحدتين: العتاد (معالج، ذاكرة، تخزين، أطراف) والبرمجيات (نظام التشغيل والتطبيقات).',
      example: 'المعالج ينفّذ، والذاكرة RAM تحمل الشغل الحالي، والتخزين بيحفظ بعد إغلاق الجهاز.',
      tip: 'افرق بين الذاكرة والتخزين: RAM سريعة ومؤقتة، SSD/HDD أبطأ ودائمية.' },
    { keys: ['الاستاتيكا', 'statics'], title: 'Statics',
      simple: 'فرع الميكانيكا اللي بيدرس الأجسام الساكنة: القوى والمحصلة واتزان الجسم.',
      example: 'كوبري ساكن: مجموع القوى ومجموع العزوم كل واحد فيهم = صفر.',
      tip: 'ابدأ دايمًا برسم الجسم الحر (FBD) قبل أي معادلة.' },
    { keys: ['قانون أوم', 'ohm\'s law'], title: 'Ohm\'s Law',
      simple: 'الجهد = التيار × المقاومة، وده بيربط الثلاثة في أي مقاومة.',
      example: 'مقاومة 10Ω ويمر فيها تيار 2A يبقى الجهد عليها 20V.',
      tip: 'في الدوائر المركّبة بسّط المقاومات (توالي/توازي) قبل ما تستخدم القانون.' },
    { keys: ['الإسقاط الهندسي', 'orthographic projection'], title: 'Orthographic Projection',
      simple: 'تمثيل الجسم ثلاثي الأبعاد بمساقط ثنائية الأبعاد: أمامي، جانبي، وأفقي، كل واحد بيورّي بُعدين.',
      example: 'مكعب بمسقط أمامي مربع ومسقط جانبي مربع ومسقط أفقي مربع.',
      tip: 'راعي إن المساقط مترابطة: الارتفاع واحد في الأمامي والجانبي، والعرض واحد في الأمامي والأفقي.' },
    { keys: ['المتغيرات', 'variables'], title: 'Variables',
      simple: 'المتغير اسم بيشاور على مكان في الذاكرة بيحمل قيمة، وليه نوع بيحدد العمليات المسموحة عليه.',
      example: 'int count = 5; بتحجز مكان لعدد صحيح اسمه count وقيمته 5.',
      tip: 'اختار النوع المناسب للبيانات، والنوع الغلط أشهر سبب لأخطاء غريبة.' },
    { keys: ['الإجهاد والانفعال', 'stress and strain'], title: 'Stress and Strain',
      simple: 'الإجهاد = القوة على مساحة المقطع، والانفعال = التغير في الطول على الطول الأصلي.',
      example: 'سلك طوله 2m استطال 2mm يبقى الانفعال 0.001.',
      tip: 'الإجهاد والانفعال مربوطين بمعامل يونج: σ = E × ε.' },
    { keys: ['القانون الأول', 'first law'], title: 'First Law',
      simple: 'القانون الأول للديناميكا الحرارية: الطاقة لا تفنى ولا تُستحدث، الحرارة المضافة = الشغل المبذول + تغير الطاقة الداخلية.',
      example: 'محرك بياخد حرارة ويطلع شغل، والباقي بيروح لطاقة داخلية.',
      tip: 'لو العملية معزولة (أدياباتية) الحرارة = صفر، والشغل = -تغير الطاقة الداخلية.' },
    { keys: ['الدايود', 'diode'], title: 'Diode',
      simple: 'عنصر شبه موصل بيوصّل التيار في اتجاه واحد بس، وليه جهد عتبة لازم يتعداه.',
      example: 'دايود سيليكون بيبدأ يوصّل عند حوالي 0.7V.',
      tip: 'في تحليل الدايرة افترض الدايود مثالي الأول، وبعدين راجع جهد العتبة.' },
    { keys: ['قياس الزوايا', 'angle measurement'], title: 'Angle Measurement',
      simple: 'قياس الزوايا بالدرجات أو بالجراديان، وبالأجهزة زي الثيودوليت في المساحة.',
      example: 'دورة كاملة 360 درجة = 400 جراديان.',
      tip: 'خد بالك من اتجاه القياس (يمين/شمال) عند تجميع الزوايا.' },
    { keys: ['معادلات الرتبة الأولى', 'first order equations'], title: 'First Order Equations',
      simple: 'معادلات تفاضلية فيها المشتقة الأولى بس، وبتتحل بالفصل أو بعامل التكامل.',
      example: 'dy/dx = 3y → y = Ce^(3x).',
      tip: 'اتأكد إن المعادلة خطية في y الأول، بعدها استخدم عامل التكامل.' },
    { keys: ['منهجية التصميم', 'design methodology'], title: 'Design Methodology',
      simple: 'خطوات منظمة للتصميم: تحديد المشكلة، المتطلبات، بدائل، اختيار، تفصيل، وتوثيق.',
      example: 'تصميم ماسورة: تحديد الضغط المطلوب ثم اختيار المادة والقطر ثم الفحص.',
      tip: 'اكتب المتطلبات والقيود قبل الأفكار، وإلا التصميم يميل لرأي الشخص.' },
    { keys: ['دورة حياة المشروع', 'project lifecycle'], title: 'Project Lifecycle',
      simple: 'مراحل المشروع من الفكرة للتسليم: تعريف، تخطيط، تنفيذ، متابعة، وإغلاق.',
      example: 'مشروع تخرج: اقتراح، جدول، تنفيذ، اختبار، ومناقشة.',
      tip: 'أي سؤال عن تأخير المشروع: ارجع للمرحلة اللي اتأخرت وخطة المتابعة.' },
    { keys: ['أنظمة التحكم', 'control systems'], title: 'Control Systems',
      simple: 'نظام بيقارن الخرج بالمطلوب ويعدّل الدخل تلقائيًا عشان يقلل الفرق.',
      example: 'مكيف بيقيس الحرارة ويشغّل/يفصل الكباس عشان يوصل للدرجة المطلوبة.',
      tip: 'افرق بين الحلقة المفتوحة (بدون رجوع) والمغلقة (بقياس ورجوع).' },
    { keys: ['اختيار الموضوع', 'topic selection'], title: 'Topic Selection',
      simple: 'اختيار موضوع البحث أو المشروع: يكون محدد، ليه مصادر، وقابل للتنفيذ في الوقت المتاح.',
      example: 'موضوع «أثر الذكاء الاصطناعي على التعليم» أوسع من اللازم؛ تضييقه لمدرسة أو مادة واحدة أحسن.',
      tip: 'اكتب سؤال البحث في سطر واحد؛ لو مش قادر يبقى الموضوع لسه واسع.' },
    { keys: ['تلوث المياه', 'water pollution'], title: 'Water Pollution',
      simple: 'دخول مواد أو كائنات للمياه بتركيز يضر الاستخدام أو الكائنات الحية.',
      example: 'صرف صناعي فيه معادن ثقيلة بيرفع تركيزها فوق الحد المسموح.',
      tip: 'افرق بين الملوث العضوي (بيستهلك أكسجين) وغير العضوي (معادن).' },
    { keys: ['المتغيرات وأنواع البيانات', 'variables and data types'], title: 'Variables and Data Types',
      simple: 'المتغير اسم لقيمة في الذاكرة، والنوع بيحدد القيم المسموحة والعمليات.',
      example: 'int age = 20; float gpa = 3.4; string name = "Sara";',
      tip: 'التحويل بين الأنواع (casting) له قواعد؛ متحوّلش نص لرقم من غير تحقق.' },
    { keys: ['المنطق الرياضي', 'mathematical logic'], title: 'Mathematical Logic',
      simple: 'قواعد الحكم على صحة العبارات: AND, OR, NOT, والاستلزام والتكافؤ.',
      example: 'p → q بتكذب في حالة واحدة بس: p صح و q غلط.',
      tip: 'اتدرّب على جداول الحقيقة وجرّب نفي العبارة للتأكد من الفهم.' },
    { keys: ['بنية الحاسب', 'computer architecture'], title: 'Computer Architecture',
      simple: 'تنظيم المكونات الداخلية: المعالج، الذاكرة، النواقل، ودورة تنفيذ التعليمة.',
      example: 'دورة التعليمة: جلب، فك، تنفيذ، تخزين النتيجة.',
      tip: 'افهم الهرم: مسجلات أسرع من الكاش، والكاش أسرع من RAM، والكل أسرع من التخزين.' },
    { keys: ['معالجة النصوص', 'word processing'], title: 'Word Processing',
      simple: 'برامج كتابة وتنسيق المستندات: تنسيق الفقرات، الأنماط، الجداول، والمراجع.',
      example: 'فهرس تلقائي وترقيم صفحات ومراجع بتخلي التقرير جاهز للتسليم.',
      tip: 'استخدم الأنماط (Styles) بدل التنسيق اليدوي عشان الفهرس يتحدّث لوحده.' },
    { keys: ['المصفوفات والقوائم', 'arrays and linked lists'], title: 'Arrays and Linked Lists',
      simple: 'Array عناصر متجاورة بوصول مباشر بالـindex، وLinked List عُقد متصلة بمؤشرات.',
      example: 'Array: الوصول O(1) والحذف من النص O(n). Linked List: الإضافة في الأول O(1) والوصول O(n).',
      tip: 'السؤال المعتاد: عايز وصول سريع؟ Array. عايز إضافة وحذف كتير؟ Linked List.' },
    { keys: ['الأصناف والكائنات', 'classes and objects'], title: 'Classes and Objects',
      simple: 'الصنف قالب بيوصف البيانات والسلوك، والكائن نسخة فعلية منه.',
      example: 'class Student فيه name وgpa؛ student1 و student2 كائنين من نفس الصنف بقيم مختلفة.',
      tip: 'الفرق بين الصنف والكائن = الفرق بين التصميم والنسخة المنفّذة.' },
    { keys: ['نظام الأعداد', 'number systems'], title: 'Number Systems',
      simple: 'طرق كتابة الأعداد بأساسات مختلفة: ثنائي (2)، ثماني (8)، عشري (10)، ست عشري (16).',
      example: '1101 ثنائي = 13 عشري = D ست عشري.',
      tip: 'اتعلم التحويل بالوزن (2^n) وبالقسمة المتكررة، وجرّب التحويل في الاتجاهين.' },
    { keys: ['نماذج البيانات', 'data models'], title: 'Data Models',
      simple: 'طريقة تنظيم البيانات وعلاقاتها قبل التصميم: هرمي، شبكي، علائقي، كائني.',
      example: 'النموذج العلائقي بيمثّل البيانات جداول وعلاقات بمفاتيح.',
      tip: 'افرق بين النموذج (فكرة التنظيم) وDBMS (البرنامج اللي بينفّذها).' },
    { keys: ['الاحتمال الشرطي', 'conditional probability'], title: 'Conditional Probability',
      simple: 'احتمال حدث بشرط إن حدث تاني حصل بالفعل.',
      example: 'P(A|B) = P(A∩B)/P(B)؛ احتمال مرض بشرط نتيجة تحليل موجبة.',
      tip: 'متبدّلش P(A|B) بـP(B|A)؛ دول مش نفس الحاجة.' },
    { keys: ['التعقيد الزمني', 'time complexity'], title: 'Time Complexity',
      simple: 'مقياس نمو عدد العمليات مع حجم البيانات n، مش زمن بالثواني.',
      example: 'البحث الخطي O(n)، والبحث الثنائي O(log n)، والترتيب الفعّال O(n log n).',
      tip: 'عدّ الحلقات المتداخلة، والحلقة اللي بتقسّم n على 2 كل مرة = log n.' },
    { keys: ['نموذج OSI', 'osi model'], title: 'OSI Model',
      simple: 'نموذج سبع طبقات لوصف الشبكات: فيزيائي، ربط بيانات، شبكة، نقل، جلسة، تقديم، تطبيقات.',
      example: 'الراوتر بيشتغل في طبقة الشبكة، والسويتش في ربط البيانات، وTCP في النقل.',
      tip: 'اسأل نفسك: المشكلة في إيه بالظبط (كابل، عنوان، منفذ، تطبيق)؟ ده يحدد الطبقة.' },
    { keys: ['العمليات والخيوط', 'processes and threads'], title: 'Processes and Threads',
      simple: 'العملية برنامج شغّال بذاكرة خاصة، والخيط وحدة تنفيذ جواها بتشارك نفس الذاكرة.',
      example: 'كل تاب في المتصفح عملية، وجواها خيوط للرسم والتحميل.',
      tip: 'الخيوط أسرع في التبديل لكن محتاجة تزامن، وإلا يحصل race condition.' },
    { keys: ['دورة حياة البرمجيات', 'software lifecycle'], title: 'Software Lifecycle',
      simple: 'مراحل بناء النظام: تحليل، تصميم، تنفيذ، اختبار، نشر، وصيانة.',
      example: 'نظام الجامعة: متطلبات، تصميم قاعدة البيانات، برمجة، اختبار، ثم صيانة.',
      tip: 'نموذج الشلال مناسب للمتطلبات الثابتة، وAgile لما المتطلبات تتغير.' },
    { keys: ['البحث والعوامل', 'search and heuristics'], title: 'Search and Heuristics',
      simple: 'البحث في فضاء الحالات للوصول لهدف، والعامل (heuristic) تقدير بيقصّر البحث.',
      example: 'A* بيستخدم المسافة المستقيمة كتقدير عشان يوصل أسرع من BFS.',
      tip: 'العامل لازم يكون admissible (مش بيبالغ) عشان A* يضمن الحل الأمثل.' },
    { keys: ['التعلم المراقب', 'supervised learning'], title: 'Supervised Learning',
      simple: 'تدريب موديل على بيانات فيها المدخلات والنتيجة الصحيحة، عشان يتوقع نتائج جديدة.',
      example: 'بيانات طلبة بمعدلاتهم ونتيجة «نجح/رسب» لتدريب موديل تصنيف.',
      tip: 'افصل بيانات التدريب عن الاختبار؛ التقييم على بيانات التدريب بيبالغ.' },
    { keys: ['نماذج الخدمة', 'service models'], title: 'Service Models',
      simple: 'نماذج الحوسبة السحابية: IaaS (بنية تحتية)، PaaS (منصة)، SaaS (برنامج جاهز).',
      example: 'استخدام جهاز افتراضي = IaaS، ومنصة نشر زي Railway = PaaS، والبريد كخدمة = SaaS.',
      tip: 'المسؤولية بتقل كل ما تطلع في النموذج: IaaS أنت مسؤول عن النظام، SaaS المزوّد.' },
    { keys: ['HTML وCSS', 'html and css'], title: 'HTML and CSS',
      simple: 'HTML بتبني هيكل المحتوى، وCSS بتظبط الشكل والتنسيق.',
      example: '<div class="card">…</div> مع .card { border-radius: 12px }',
      tip: 'اكتب HTML الأول من غير تنسيق، بعدها CSS؛ كده بتفصل المشاكل.' },
    { keys: ['أنواع المنظمات', 'organization types'], title: 'Organization Types',
      simple: 'تصنيف المنظمات حسب الملكية والهدف: خاصة، عامة، غير ربحية، ومختلطة.',
      example: 'شركة مساهمة هدفها الربح، وجمعية خيرية هدفها خدمة المجتمع.',
      tip: 'في أي حالة: حدد نوع المنظمة الأول لأنه بيحدد أهدافها ومقاييس نجاحها.' },
    { keys: ['التواصل اللفظي', 'verbal communication'], title: 'Verbal Communication',
      simple: 'نقل الرسالة بالكلام مع الاستماع الفعّال، ووضوح الهدف ونبرة الصوت.',
      example: 'اجتماع فريق: تبدأ بالهدف، تسمع الاعتراضات، وتلخّص القرار.',
      tip: 'التلخيص في آخر الكلام بيقلل سوء الفهم أكتر من أي حاجة تانية.' },
    { keys: ['التخطيط', 'planning'], title: 'Planning',
      simple: 'تحديد الأهداف ووسائل تحقيقها والموارد والجدول الزمني قبل التنفيذ.',
      example: 'خطة فصل دراسي: أهداف، مهام أسبوعية، ومراجعة كل أسبوع.',
      tip: 'الخطة اللي مفيهاش مواعيد مش خطة؛ حدد تاريخ لكل مهمة.' },
    { keys: ['الأصول الثابتة', 'fixed assets'], title: 'Fixed Assets',
      simple: 'أصول طويلة الأجل بتُستخدم في النشاط مش للبيع، وبتتحسب لها إهلاك.',
      example: 'ماكينة بـ120,000 عمرها 10 سنين إهلاك سنوي 12,000 (قسط ثابت).',
      tip: 'افرق بين المصروف (بيتخصم فورًا) والأصل الثابت (بيتوزّع على سنين).' },
    { keys: ['المزيج التسويقي', 'marketing mix'], title: 'Marketing Mix',
      simple: 'العناصر الأربعة اللي بتحدد خطة تسويق: المنتج، السعر، التوزيع، والترويج.',
      example: 'تطبيق توصيل: المنتج خدمة، السعر اشتراك، التوزيع رقمي، الترويج إعلانات مستهدفة.',
      tip: 'في أي حالة: حدد الـ4Ps بوضوح وقارن بالمنافس.' },
    { keys: ['القيمة الزمنية للنقود', 'time value of money'], title: 'Time Value of Money',
      simple: 'الجنيه النهارده أغلى من الجنيه بكرة، لأن الفلوس بتكسب فايدة مع الوقت.',
      example: '1000 جنيه بفايدة 10% تبقى 1100 بعد سنة، و909 تقريبًا قيمتها الحالية لو هتستلمها بعد سنة.',
      tip: 'استخدم PV/FV ونسبة الخصم، وخد بالك من عدد الفترات.' },
    { keys: ['العينات', 'sampling'], title: 'Sampling',
      simple: 'اختيار جزء من المجتمع يمثّله عشان نستنتج عنه بدون مسح كامل.',
      example: 'عينة عشوائية 100 طالب من 7000 لتقدير متوسط المعدل.',
      tip: 'العينة العشوائية شرط أساسي؛ العينة المتحيّزة بتدي نتيجة غلط بثقة عالية.' },
    { keys: ['الدافعية', 'motivation'], title: 'Motivation',
      simple: 'القوى الداخلية والخارجية اللي بتدفع الشخص للأداء، زي الحوافز والاعتراف والنمو.',
      example: 'مكافأة أداء واضحة بترفع الالتزام لو مرتبطة بمعيار عادل.',
      tip: 'نظريات المحتوى (ماسلو، هرزبرج) بتفسر «إيه اللي بيحرّك»، ونظريات العملية بتفسر «إزاي».' },
    { keys: ['بحوث التسويق', 'marketing research'], title: 'Marketing Research',
      simple: 'جمع وتحليل بيانات عن السوق والعملاء لدعم قرار تسويقي.',
      example: 'استبيان عن أسباب اختيار الطلبة لجامعة معيّنة قبل حملة إعلانية.',
      tip: 'حدد سؤال البحث الأول؛ جمع بيانات بدون سؤال = بيانات بلا فايدة.' },
    { keys: ['الأسواق المالية', 'financial markets'], title: 'Financial Markets',
      simple: 'أسواق بيلتقي فيها مشترين وبايعين للأوراق المالية: أسواق المال وأسواق رأس المال.',
      example: 'البورصة سوق رأس مال، وسوق الصرف سوق عملات.',
      tip: 'افرق بين السوق الأولي (إصدار جديد) والثانوي (تداول بين المستثمرين).' },
    { keys: ['تخطيط الإنتاج', 'production planning'], title: 'Production Planning',
      simple: 'تحديد الكميات والمواعيد والموارد المطلوبة لتلبية الطلب في الوقت المناسب.',
      example: 'خطة إنتاج شهرية بتحدد عدد الوحدات ومواعيد التشغيل والمخزون.',
      tip: 'وازن بين تكلفة التخزين وتكلفة التأخير؛ الطلب الموسمي بيوضّح الفرق.' },
    { keys: ['قواعد البيانات', 'databases'], title: 'Databases',
      simple: 'تنظيم البيانات في جداول مترابطة بمفاتيح، مع لغة استعلام (SQL) للوصول والإدارة.',
      example: 'جدول Students وجدول Enrollments بيربطهم student_id.',
      tip: 'المفتاح الأساسي بيمنع التكرار، والمفتاح الأجنبي بيمنع سجلات يتيمة.' },
    { keys: ['تكلفة المنتج', 'product costing'], title: 'Product Costing',
      simple: 'تجميع تكاليف المواد والعمالة والتكاليف غير المباشرة لتحديد تكلفة الوحدة.',
      example: 'وحدة بتستهلك مواد 40 وعمالة 25 وتحميل صناعي 15 = تكلفة 80.',
      tip: 'افرق بين التكلفة المباشرة وغير المباشرة قبل التوزيع؛ التوزيع الغلط بيحرّف القرار.' },
    { keys: ['تحليل SWOT', 'swot analysis'], title: 'SWOT Analysis',
      simple: 'تحليل بيئي: قوة وضعف داخليان، وفرص وتهديدات خارجيتان.',
      example: 'جامعة: قوة (هيئة تدريس)، ضعف (مبنى صغير)، فرصة (طلب متزايد)، تهديد (منافسة).',
      tip: 'القوة/الضعف عن المنظمة نفسها، والفرص/التهديدات عن السوق — متخلطهمش.' },
    { keys: ['فكرة المشروع', 'project idea'], title: 'Project Idea',
      simple: 'الفكرة الأولية للمشروع: مشكلة حقيقية وحل مقترح وقيمة متوقعة.',
      example: 'تطبيق يربط الطلبة بالشركات للتدريب الصيفي.',
      tip: 'اختبر الفكرة بسؤال: مين العميل؟ وإيه المشكلة اللي بيحلها؟' },
    { keys: ['الأوراق المالية', 'securities'], title: 'Securities',
      simple: 'أدوات مالية قابلة للتداول: أسهم (ملكية) وسندات (دين).',
      example: 'سهم بيدي حصة في الملكية وأرباح، وسند بيدي فايدة وسداد أصل.',
      tip: 'المخاطر والعائد بيمشوا مع بعض: السهم أعلى عائد وأعلى مخاطرة من السند.' },
    { keys: ['التوظيف', 'recruitment'], title: 'Recruitment',
      simple: 'جذب واختيار المرشحين المناسبين للوظيفة: إعلان، فرز، مقابلات، وتعيين.',
      example: 'إعلان وظيفة معيد، فرز السير الذاتية، مقابلة، ثم عرض عمل.',
      tip: 'حدد وصف الوظيفة قبل الإعلان؛ من غيره الفرز بيبقى عشوائي.' },
    { keys: ['مهنة الصيدلة', 'pharmacy profession'], title: 'Pharmacy Profession',
      simple: 'دور الصيدلي في صرف الأدوية ومتابعة الاستخدام الآمن وتقديم المشورة للمريض.',
      example: 'صيدلي بيشرح جرعة المضاد الحيوي ومدة العلاج وضرورة إكمالها.',
      tip: 'السلامة أولًا: راجع التفاعلات والجرعة قبل أي صرف.' },
    { keys: ['اللزوجة', 'viscosity'], title: 'Viscosity',
      simple: 'مقاومة السائل للانسياب، وبتقل مع ارتفاع درجة الحرارة في السوائل.',
      example: 'العسل لزوجته أعلى من الماء، فالانسياب أبطأ.',
      tip: 'اللزوجة مؤثرة في تصنيع الأشربة والمعلقات؛ متجاهلهاش في حسابات الصب.' },
    { keys: ['جذور الكلمات', 'word roots'], title: 'Word Roots',
      simple: 'أجزاء الكلمة الطبية: جذر، سابقة، ولاحقة، وكل جزء بيدي معنى.',
      example: 'Hepatitis = hepat (كبد) + itis (التهاب).',
      tip: 'اتعلم السوابق واللواحق المتكررة؛ بيفتحلك معنى مئات المصطلحات.' },
    { keys: ['الهيدروكربونات', 'hydrocarbons'], title: 'Hydrocarbons',
      simple: 'مركبات فيها كربون وهيدروجين بس: ألكانات وألكينات وألكاينات وعطرية.',
      example: 'الميثان CH4 ألكان مشبع، والإيثيلين C2H4 ألكين فيه رابطة مزدوجة.',
      tip: 'الروابط المزدوجة والثلاثية بتخلي المركب أنشط كيميائيًا.' },
    { keys: ['المحاليل', 'solutions'], title: 'Solutions',
      simple: 'خليط متجانس من مذيب ومذاب، وتركيزه بيتحدد بكمية المذاب في حجم أو وزن المذيب.',
      example: 'محلول ملح 0.9% في الماء للاستخدام الوريدي.',
      tip: 'افرق بين التركيز المولاري والمولالي، وخد بالك من الوحدات في المسائل.' },
    { keys: ['الجهاز الهضمي', 'digestive system'], title: 'Digestive System',
      simple: 'سلسلة أعضاء بتهضم الطعام وتمتص العناصر الغذائية من الفم للمعدة والأمعاء.',
      example: 'الأمعاء الدقيقة مكان امتصاص معظم العناصر، والكبد بيفرز العصارة الصفراوية.',
      tip: 'اربط كل عضو بوظيفته وبنوع الإنزيم اللي بيفرزه.' },
    { keys: ['المعايرة', 'titration'], title: 'Titration',
      simple: 'إضافة محلول معلوم التركيز لمحلول مجهول لحد نقطة التعادل لمعرفة تركيزه.',
      example: 'معايرة حمض بالقلوي لحد تغير لون المؤشر، وبعدها حساب التركيز من الحجم.',
      tip: 'خد الحجم عند نقطة التعادل بدقة، والخطأ في القراءة بيكبر في النتيجة.' },
    { keys: ['الأقراص', 'tablets'], title: 'Tablets',
      simple: 'شكل جرعة صلب فيه المادة الفعالة والسواغات، بيتصنع بالضغط.',
      example: 'قرص 500mg فيه المادة الفعالة مع مواد رابطة ومفتتة.',
      tip: 'السواغات مش حشو: هي اللي بتحدد التفتت والامتصاص.' },
    { keys: ['أدوية الجهاز العصبي', 'cns drugs'], title: 'CNS Drugs',
      simple: 'أدوية بتأثر على الجهاز العصبي المركزي: مهدئات، مضادات اكتئاب، مضادات صرع.',
      example: 'البنزوديازيبينات مهدئة وبتزود تأثير GABA.',
      tip: 'خد بالك من الاعتماد والتفاعل مع الكحول والمهدئات التانية.' },
    { keys: ['العلاقة بين البناء والفعل', 'structure activity relationship'], title: 'Structure Activity Relationship',
      simple: 'العلاقة بين تركيب الجزيء الكيميائي وتأثيره الدوائي، وبتُستخدم لتحسين الدواء.',
      example: 'إضافة مجموعة على حلقة بنزين بتغيّر القوة والانتقائية للدواء.',
      tip: 'أي تعديل في التركيب بيغيّر الفعل: اربط التعديل بالتأثير المتوقع.' },
    { keys: ['البكتيريا', 'bacteria'], title: 'Bacteria',
      simple: 'كائنات وحيدة الخلية بدون نواة، بتتصنّف حسب الشكل وصفة الصبغة (جرام).',
      example: 'الكرويات العنقودية جرام موجب، والعصيات جرام سالب.',
      tip: 'لون جرام بيوجّه اختيار المضاد الحيوي؛ ده مش تفصيلة.' },
    { keys: ['الجرعات السامة', 'toxic doses'], title: 'Toxic Doses',
      simple: 'الجرعة اللي بتسبب ضرر، وبتتقاس بمؤشرات زي LD50 ومدى العلاج.',
      example: 'LD50 هي الجرعة اللي بتقتل نصف الحيوانات المختبرة.',
      tip: 'الفرق بين الجرعة العلاجية والسامة (المدى العلاجي) هو اللي يحدد أمان الدواء.' },
    { keys: ['الرعاية الصيدلية', 'pharmaceutical care'], title: 'Pharmaceutical Care',
      simple: 'مسؤولية الصيدلي عن نتيجة العلاج للمريض: متابعة الاستخدام والالتزام والسلامة.',
      example: 'متابعة مريض ضغط شهريًا للتأكد من الالتزام وضبط الجرعة.',
      tip: 'الرعاية مش صرف بس: متابعة وتوثيق وتعديل مع الطبيب.' },
    { keys: ['قانون الصيدلة', 'pharmacy law'], title: 'Pharmacy Law',
      simple: 'قواعد تنظيم مهنة الصيدلة: الترخيص، صرف الأدوية، الوصفات، والمسؤولية المهنية.',
      example: 'صرف دواء بوصفة محظورة أو بدون ترخيص يعرّض الصيدلي للمساءلة.',
      tip: 'افرق بين الأدوية اللي بتصرف بوصفة واللي بدون؛ التصنيف قانوني مش تجاري.' },
    { keys: ['شراء المخزون', 'inventory purchasing'], title: 'Inventory Purchasing',
      simple: 'تخطيط شراء الأدوية والمستلزمات بكميات مناسبة ومواعيد مناسبة وصلاحية كافية.',
      example: 'شراء كمية بناءً على معدل الصرف الشهري وتواريخ الانتهاء.',
      tip: 'وازن بين تكلفة النفاد وتكلفة انتهاء الصلاحية.' },
    { keys: ['التصنيع', 'manufacturing'], title: 'Manufacturing',
      simple: 'خطوات إنتاج الدواء: خلط، تحبيب، ضغط أو تعبئة، ثم فحص جودة.',
      example: 'تصنيع أقراص: خلط المواد، تحبيب، ضغط، تغليف، وفحص.',
      tip: 'كل خطوة ليها ضوابط GMP؛ أي انحراف بيتأثر على الجودة.' },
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
