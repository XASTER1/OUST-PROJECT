# تحليل التعقيد — بنيات وخوارزميات المشروع (CS214)

كل الأسعار هنا مأخوذة من الكود الفعلي في `backend/src/Oust.Api/DataStructures/`،
وطريقة الحساب مكتوبة بنفس أسلوب Lab 9: **عدّ الحلقات المتداخلة، وأي حلقة بتقسّم n على 2 = log n**.

`n` = عدد العناصر · `h` = ارتفاع الشجرة · `V` = عدد العقد في الرسم البياني · `E` = عدد الحواف · `C` = سعة الطابور.

---

## ١. SinglyLinkedList&lt;T&gt; — `SinglyLinkedList.cs`

| العملية | Best | Average | Worst | المساحة | إزاي حسبناها |
| --- | --- | --- | --- | --- | --- |
| `Count` | O(1) | O(1) | O(1) | O(1) | عداد محفوظ، مفيش مرور |
| `AddFirst` | O(1) | O(1) | O(1) | O(1) | تعديل مؤشر واحد، مفيش حلقة |
| `AddLast` | O(1) | O(1) | O(1) | O(1) | مؤشر `tail` بيوصل للآخر مباشرة — من غيره كان O(n) |
| `Find(match)` | O(1) | O(n) | O(n) | O(1) | حلقة واحدة على العقد؛ الأفضل لو أول عنصر طابق |
| `Remove(value)` | O(1) | O(n) | O(n) | O(1) | حلقة بحث + تعديل مؤشرين |
| `RemoveFirst` | O(1) | O(1) | O(1) | O(1) | حذف من الأول |
| `Traverse` / `ToArray` | O(n) | O(n) | O(n) | O(n) للمصفوفة | مرور واحد على كل عقدة |
| **الكل** | — | — | — | **O(n)** | عقدة لكل عنصر: القيمة + مؤشر |

**الاستخدام في المشروع:** `ChatHistoryCache` — آخر 50 رسالة لكل روم. الإضافة في الآخر O(1) والحذف من الأول O(1)، فالحفاظ على 50 رسالة مجاني.

---

## ٢. DoublyLinkedList&lt;T&gt; — `DoublyLinkedList.cs`

| العملية | Best | Average | Worst | المساحة | إزاي حسبناها |
| --- | --- | --- | --- | --- | --- |
| `AddFirst` / `AddLast` | O(1) | O(1) | O(1) | O(1) | تعديل مؤشرين |
| `RemoveFirst` / `RemoveLast` | O(1) | O(1) | O(1) | O(1) | الطرفين متاحين مباشرة |
| `Find` / `Remove(value)` | O(1) | O(n) | O(n) | O(1) | بحث خطي |
| `Traverse` / `TraverseBackward` | O(n) | O(n) | O(n) | O(1) | مرور في اتجاه واحد |
| **الكل** | — | — | — | **O(n)** | كل عقدة فيها مؤشرين (مساحة أكبر من الأحادية) |

**الاستخدام:** سجل نشاط الطالب — محتاجين نمشي في الاتجاهين (الأحدث/الأقدم).

---

## ٣. LinkedStack&lt;T&gt; — `LinkedStack.cs`

| العملية | Best | Average | Worst | المساحة |
| --- | --- | --- | --- | --- |
| `Push` | O(1) | O(1) | O(1) | O(1) — عقدة واحدة |
| `Pop` / `Peek` | O(1) | O(1) | O(1) | O(1) |
| `IsEmpty` / `Count` | O(1) | O(1) | O(1) | O(1) |
| **الكل** | — | — | — | **O(n)** |

كل العمليات على القمة فقط، فمفيش أي حلقة → O(1) في كل الحالات.

**الاستخدام:** `GradeUndoService` — مكدس لكل (تسجيل، مكوّن)، و`POST /api/grades/undo` بيسحب آخر تعديل (LIFO).

---

## ٤. CircularQueue&lt;T&gt; — `CircularQueue.cs`

| العملية | Best | Average | Worst | المساحة |
| --- | --- | --- | --- | --- |
| `Enqueue` | O(1) | O(1) | O(1) | O(1) |
| `Dequeue` | O(1) | O(1) | O(1) | O(1) |
| `Front` | O(1) | O(1) | O(1) | O(1) |
| `IsFull` / `IsEmpty` | O(1) | O(1) | O(1) | O(1) |
| **الكل** | — | — | — | **O(C)** — ثابتة |

`tail = (head + count) % capacity` — عملية حسابية بدل الإزاحة، فمفيش حلقة خالص.

**الاستخدام:** `AdvisorRequestQueue` (طلبات المستشار بالترتيب، والرفض بأدب لو مليان) و`SectionWaitingList` (قائمة انتظار السكشن، 50 لكل سكشن).

---

## ٥. BinarySearchTree&lt;K,V&gt; — `BinarySearchTree.cs`

| العملية | Best | Average | Worst | المساحة | إزاي حسبناها |
| --- | --- | --- | --- | --- | --- |
| `Insert` | O(1) | O(log n) | O(n) | O(1) | بننزل مستوى واحد كل مقارنة؛ أسوأ حالة لو الشجرة بقت قائمة (إدخال مرتّب) |
| `TryGet` | O(1) | O(log n) | O(n) | O(1) | نفس النزول |
| `InOrder` | O(n) | O(n) | O(n) | O(h) للمكدس | مرور على كل عقدة مرة واحدة، والنتيجة مرتّبة |
| `TryMin` / `TryMax` | O(1) | O(h) | O(n) | O(1) | نزول لأقصى الشمال/اليمين |
| `Height` | O(n) | O(n) | O(n) | O(h) | مرور على كل العقد |
| **الكل** | — | — | — | **O(n)** | عقدة لكل مفتاح |

**الاستخدام:** كتالوج المقررات بكود المقرر — `InOrder` بيطلع 80 مقرر مرتّبين بدون أي `Sort` إضافي.

---

## ٦. UniversityTree — `UniversityTree.cs`

| العملية | Best | Average | Worst | المساحة |
| --- | --- | --- | --- | --- |
| `AddFaculty/AddLevel/AddCourse/AddSection` | O(1) | O(1) | O(1) | O(1) |
| `FindFaculty(code)` | O(1) | O(F) | O(F) | O(1) |
| `FindCourse(code)` | O(1) | O(n) | O(n) | O(1) |
| `PreOrder` / `CountNodes` | O(n) | O(n) | O(n) | O(h) للمكدس |
| `Height` | O(n) | O(n) | O(n) | O(h) |
| `DescribePath(code)` | O(1) | O(n) | O(n) | O(1) |
| **الكل** | — | — | — | **O(n)** |

الشجرة من 4 كليات × 4 فرق × 80 مقرر × 160 سكشن = **260 عقدة** تقريبًا. الارتفاع ثابت (5 مستويات) لأن الهيكل إداري مش متغيّر.

---

## ٧. HashTable&lt;K,V&gt; — `HashTable.cs`

| العملية | Best | Average | Worst | المساحة | إزاي حسبناها |
| --- | --- | --- | --- | --- | --- |
| `Put` | O(1) | O(1) | O(n) | O(1) | متوسط O(1) لو التوزيع كويس؛ O(n) لو كل المفاتيح في خلية واحدة |
| `TryGet` | O(1) | O(1) | O(n) | O(1) | نفس السبب |
| `Remove` | O(1) | O(1) | O(n) | O(1) | بحث داخل القائمة + حذف |
| `Rehash` | O(n) | O(n) | O(n) | O(n) | إعادة توزيع كل العناصر — بتحصل لما `load factor > 0.75` |
| `Keys` / `BucketSizes` | O(n + B) | O(n + B) | O(n + B) | O(n) | مرور على الخلايا |
| **الكل** | — | — | — | **O(n + B)** | B = عدد الخلايا |

**ليه 0.75؟** لو المعامل زاد، متوسط طول القائمة في كل خلية بيزيد فالبحث بيقرب من O(n). إعادة التجزئة بتخلي المتوسط يفضل O(1) بتكلفة O(n) نادرة (amortized O(1)).

**الاستخدام:** `SessionDirectory` (توكن ← مستخدم) و`HashTable` جوّه تجربة البحث في صفحة القياس.

---

## ٨. Graph — `Graph.cs`

| العملية | Best | Average | Worst | المساحة |
| --- | --- | --- | --- | --- |
| `AddVertex` / `AddEdge` | O(1) | O(1) | O(1) | O(1) |
| `BFS(start)` | O(V+E) | O(V+E) | O(V+E) | O(V) |
| `DFS(start)` | O(V+E) | O(V+E) | O(V+E) | O(V) |
| `TopologicalSort` | O(V+E) | O(V+E) | O(V+E) | O(V) |
| `HasCycle` | O(V+E) | O(V+E) | O(V+E) | O(V) |
| `ShortestPath` | O(V+E) | O(V+E) | O(V+E) | O(V) |
| **الكل** | — | — | — | **O(V+E)** |

قائمة التجاور: كل عقدة بتمر مرة واحدة، وكل حافة مرة واحدة → O(V+E). مساحة O(V+E) مش O(V²) زي مصفوفة التجاور.

**الاستخدام:** رسم المتطلبات السابقة — الترتيب الطوبولوجي بيدي ترتيب دراسة مقترح، وBFS بيدي أقصر سلسلة متطلبات، و`HasCycle` بيكشف متطلبات دايرية.

---

## ٩. SearchAlgorithms — `SearchAlgorithms.cs`

| الخوارزمية | Best | Average | Worst | المساحة | إزاي حسبناها |
| --- | --- | --- | --- | --- | --- |
| `LinearSearch` | O(1) | O(n) | O(n) | O(1) | حلقة واحدة؛ الأفضل لو العنصر أول واحد |
| `BinarySearch` | O(1) | O(log n) | O(log n) | O(1) | كل مقارنة بتقسّم النطاق على 2 → log₂(7200) ≈ 13 مقارنة |
| `BinarySearchBy` | O(1) | O(log n) | O(log n) | O(1) | نفس الفكرة بمفتاح مستخرج |

**شرط إلزامي:** البحث الثنائي بيشتغل على مصفوفة **مرتّبة**. في `AdminController.QuickSearch` بنرتّب الأكواد مرة واحدة (`List.Sort` = O(n log n)) وبعدها كل بحث O(log n).

**قياس فعلي على 7200 حساب:** خطي = 7200 مقارنة، ثنائي = 13 مقارنة، هاش = 1.

---

## ١٠. SortAlgorithms — `SortAlgorithms.cs`

| الخوارزمية | Best | Average | Worst | المساحة | إزاي حسبناها |
| --- | --- | --- | --- | --- | --- |
| `BubbleSort` | O(n) | O(n²) | O(n²) | O(1) | حلقتان متداخلتان → n²؛ الأفضل لو المصفوفة مرتّبة (مع العلم) |
| `MergeSort` | O(n log n) | O(n log n) | O(n log n) | **O(n)** | تقسيم log n مستوى × دمج O(n) لكل مستوى |
| `QuickSort` | O(n log n) | O(n log n) | **O(n²)** | O(log n) | التقسيم O(n) × عدد المستويات؛ أسوأ حالة لو المحور دايمًا أصغر/أكبر عنصر |

**قياس فعلي على 7200 سجل:** فقاعي ≈ 25.9 مليون مقارنة، دمج ≈ 66 ألف، سريع ≈ 592 ألف.

**الاستخدام:** `AdminController.SortedByGpa` بيرتّب الطلاب بالمعدل التراكمي بـ`MergeSort` (ضمان O(n log n) في كل الحالات بدل ما نقع في O(n²) بتاع الفقاعي).

---

## ١١. PrerequisiteResolver — العودية

| العملية | Best | Average | Worst | المساحة |
| --- | --- | --- | --- | --- |
| `CanEnroll` أول استعلام | O(1) | O(depth) | O(depth) | O(depth) للمكدس |
| `CanEnroll` بعد الـmemo | O(1) | O(1) | O(1) | O(n) للـmemo |
| `ChainOf` | O(1) | O(depth) | O(depth) | O(depth) |
| `HasCycle` | O(n) | O(n × depth) | O(n × depth) | O(depth) |
| `ToGraph` | O(n) | O(n) | O(n) | O(n) |

**إزاي حسبناها:** دالة عودية بتنزل مستوى واحد في كل نداء → عمق المكدس = طول سلسلة المتطلبات.
`HashSet` للزيارة بيكشف الدواير في O(1) لكل عنصر، و`Dictionary` للـmemo بيحوّل الاستعلامات المتكررة من O(depth) لـO(1).
مثال: `CS411 ← CS215 ← CS111` → العمق 3.

---

## ١٢. الجدول النهائي (سلايد المناقشة)

| البنية / العملية | Average | Worst | المساحة |
| --- | --- | --- | --- |
| المصفوفة — وصول بالمكان | O(1) | O(1) | O(n) |
| المصفوفة — إدخال/حذف في النص | O(n) | O(n) | O(n) |
| القائمة المترابطة — إضافة في الأول | O(1) | O(1) | O(n) |
| القائمة المترابطة — بحث | O(n) | O(n) | — |
| المكدس / الطابور — push/pop/enqueue/dequeue | O(1) | O(1) | O(n) / O(C) |
| البحث الثنائي (مصفوفة مرتّبة) | O(log n) | O(log n) | O(1) |
| جدول التجزئة — Get/Put | O(1) | O(n) مع تصادمات | O(n + B) |
| شجرة البحث — بحث/إضافة | O(log n) | O(n) لو مايلة | O(n) |
| الدمج (Merge Sort) | O(n log n) | O(n log n) | O(n) |
| السريع (Quick Sort) | O(n log n) | O(n²) | O(log n) |
| الفقاعي (Bubble Sort) | O(n²) | O(n²) | O(1) |
| الرسم البياني — BFS / DFS / Topological | O(V+E) | O(V+E) | O(V+E) |
| العودية — سلسلة المتطلبات | O(depth) / O(1) بالـmemo | O(depth) | O(depth) |

---

## أسئلة المناقشة المتوقعة وإجاباتها

**«فين الـdata structures اللي انت كتبتها؟»**
افتح `backend/src/Oust.Api/DataStructures` — عشرة ملفات، كل ملف بيبدأ بتعليق فيه تعقيد كل دالة. وأماكن استخدامها:
`ChatHistoryCache` (Linked List) · `GradeUndoService` (Stack) · `AdvisorRequestQueue` + `SectionWaitingList` (Circular Queue) · `PrerequisiteResolver` (Recursion + HashSet + memo) · `UniversityTree` + `BinarySearchTree` (شجر) · `SessionDirectory` (Hash Table) · `Graph` (متطلبات سابقة) · `SearchAlgorithms` (البحث السريع) · `SortAlgorithms` (ترتيب الطلاب بالمعدل).

**«ليه Linked List مش List جاهزة؟»**
لأن اللي محتاجينه في كاش الشات إضافة في الآخر O(1) وحذف من الأول O(1). الـ`List<T>` عندها `Insert(0, …)` بـO(n) لأنها بتزيح كل العناصر. وفي المقابل البحث في الـLinked List O(n) — فالمقارنة نفسها هي الإجابة.

**«إزاي متأكد إن ده أسرع؟»**
صفحة «هياكل البيانات» بتشغّل التجربة قدامه بأرقام حقيقية على 7200 حساب: خطي 7200 مقارنة مقابل ثنائي 13 مقابل هاش 1، ودمج 66 ألف مقابل فقاعي 25.9 مليون.

**«إيه أسوأ حالة عندك؟»**
`QuickSort` O(n²) لو المحور دايمًا أصغر عنصر · `BST` O(n) لو دخلت مرتّبة · `HashTable` O(n) لو كل المفاتيح في خلية واحدة · `BubbleSort` O(n²) دايمًا تقريبًا.

**«إيه علاقة المشروع بالشبكات؟»**
`docs/network-design.md`: HTTPS/TLS للواجهة، WebSocket للشات، قاعدة البيانات مش مكشوفة، وعزل كل كلية VLAN مطابق لعزلها في الكود بـ`FacultyId`.
