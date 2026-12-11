# سلايدات العرض (١٢–١٤ سلايد) — مناقشة ١٣–١٧ ديسمبر

كل سلايد لبنية: **الفكرة / مكانها في المشروع / التعقيد / سطر كود**.

---

## سلايد ١ — الغلاف

**نظام إدارة جامعة العبور — طبقة البيانات**
CS214 Data Structures & Algorithms · CS212 Computer Networks

- سيستم كامل شغّال: واجهة + API + قاعدة بيانات + شات + مستشار ذكي
- ١٠ بنيات وخوارزميات **مكتوبة بأيدينا** في `backend/src/Oust.Api/DataStructures/`
- كل بنية مستخدمة في مكان حقيقي، بتعقيد محسوب، وقياس فعلي بالأرقام

---

## سلايد ٢ — المشكلة اللي حلّيناها

قبل: كل الشغل على `EF Core` و`LINQ` و`OrderBy` — مفيش بنية واحدة مكتوبة بأيدينا.

بعد: `DataStructures/` فيه ١٠ ملفات، كل ملف بيبدأ بتعليق فيه تعقيد كل دالة:

```
SinglyLinkedList.cs   LinkedStack.cs        BinarySearchTree.cs   SearchAlgorithms.cs
DoublyLinkedList.cs   CircularQueue.cs      UniversityTree.cs     SortAlgorithms.cs
HashTable.cs          Graph.cs
```

والربط: ٤ خدمات + ٥ controllers + صفحة قياس في الواجهة.

---

## سلايد ٣ — Singly Linked List

- **الفكرة:** عقد مترابطة، كل عقدة فيها القيمة ومؤشر للي بعدها + مؤشر `tail`.
- **مكانها:** `ChatHistoryCache` — آخر 50 رسالة لكل روم. الـ`ChatController` بيقرأ منها الأول
  ويرجع للداتابيز لو الروم مش معمّر (هيدر `X-Chat-Source` بيقول المصدر).
- **التعقيد:** `AddLast` O(1) مع tail · `Find` O(n) · `Remove` O(n) · المساحة O(n).
- **سطر كود:** `list.AddLast(message); while (list.Count > 50) list.RemoveFirst(out _);`

---

## سلايد ٤ — Doubly Linked List

- **الفكرة:** كل عقدة فيها مؤشر للسابق واللي بعده → مشي في الاتجاهين.
- **مكانها:** سجل نشاط الطالب (الأحدث ↔ الأقدم) وبيستخدم في عرض النشاط.
- **التعقيد:** إضافة/حذف من الطرفين O(1) · بحث O(n) · المساحة O(n) بمؤشرين لكل عقدة.
- **سطر كود:** `list.AddLast(activity)` / `foreach (var a in list.TraverseBackward())`

---

## سلايد ٥ — Linked Stack (الـUndo)

- **الفكرة:** LIFO — آخر حاجة دخلت أول حاجة تطلع.
- **مكانها:** `GradeUndoService` — قبل أي تعديل درجة بنحفظ القيمة القديمة في مكدس،
  و`POST /api/grades/undo` بيرجّع آخر قيمة (تطبيق Lab 3 بالظبط).
- **التعقيد:** Push/Pop/Peek كلها O(1) · المساحة O(number of edits) بحد 20 لكل مكوّن.
- **سطر كود:** `_undo.Record(new GradeEdit(enrollment.Id, component.Id, previousScore, userId, DateTime.UtcNow));`

---

## سلايد ٦ — Circular Queue

- **الفكرة:** مصفوفة ثابتة السعة بمؤشر `head` وعدّاد، و`tail = (head + count) % capacity` → مفيش إزاحة.
- **مكانها:** `AdvisorRequestQueue` — طلبات المستشار الذكي بتتنفذ بالترتيب (عامل خلفي واحد)،
  ولو الطابور مليان بيرجع **429** برسالة مؤدبة. و`SectionWaitingList` — قائمة انتظار السكشن (50).
- **التعقيد:** Enqueue/Dequeue/Front O(1) · المساحة O(capacity) ثابتة.
- **سطر كود:** `if (!_queue.Enqueue(job)) return StatusCode(429, new { message = "المستشار مشغول…" });`

---

## سلايد ٧ — Recursion: المتطلبات السابقة

- **الفكرة:** `CanEnroll` بتنادي نفسها على متطلب المتطلب لحد ما تلاقي متطلب متسجل أو توصل لـnull.
- **مكانها:** `PrerequisiteResolver` — بيستخدمه `AiController` قبل ترشيح المواد (المقررات
  اللي متطلبها مش جاهز بتتحط في `BlockedCodes`)، وفيه endpoint `POST /api/structures/can-enroll`.
- **التعقيد:** O(depth) أول استعلام، وO(1) بعد الـmemo · `HashSet` بيكشف الدواير.
- **سطر كود:**
  ```csharp
  if (enrolled.Contains(code)) return true;
  if (!visiting.Add(code)) return false;          // دورة
  return CanEnroll(course.PrerequisiteCode, enrolled, visiting);
  ```

---

## سلايد ٨ — الشجرة: UniversityTree + BST

- **UniversityTree:** الجامعة ← كلية ← فرقة ← مقرر ← سكشن. مبنية من الداتابيز،
  وبتتعرض في `GET /api/structures/university-tree` (عدد العقد + الارتفاع + مسار مثال).
  **التعقيد:** بناء O(n) · مرور O(n) · بحث عن مقرر O(n).
- **BinarySearchTree<string,string>:** كتالوج المقررات بكود المقرر.
  `InOrder` بيطلع 80 مقرر **مرتّبين** بدون أي `Sort` — O(n).
  **التعقيد:** بحث/إضافة متوسط O(log n) وأسوأ O(n) لو الشجرة مايلة.
- **سطر كود:** `foreach (var pair in tree.InOrder()) yield return pair;`

---

## سلايد ٩ — Hash Table

- **الفكرة:** مصفوفة خلايا، كل خلية قائمة مترابطة (Separate Chaining)، وإعادة تجزئة عند 0.75.
- **مكانها:** `SessionDirectory` (توكن ← مستخدم) بيتعمّر عند الدخول وبيتقرأ في SignalR
  و`GET /api/admin/sessions`، وجوّه المستشار لكود الطالب ← سجله.
- **التعقيد:** Get/Put متوسط O(1) · أسوأ O(n) مع تصادمات · Rehash O(n) · المساحة O(n + B).
- **سطر كود:** `if (LoadFactor > 0.75) Rehash();`

---

## سلايد ١٠ — Graph

- **الفكرة:** قائمة تجاور، موجّه، مع BFS/DFS/TopologicalSort/HasCycle.
- **مكانها:** رسم المتطلبات السابقة. الترتيب الطوبولوجي بيدي **ترتيب دراسة مقترح**،
  وBFS بيدي أقصر سلسلة متطلبات، و`HasCycle` بيكشف متطلبات دايرية.
  `GET /api/structures/study-plan`.
- **التعقيد:** BFS/DFS/Topological كلها O(V+E) · المساحة O(V+E).
- **سطر كود:** `foreach (var neighbour in _adjacency[vertex]) if (visited.Add(neighbour)) queue.Enqueue(neighbour);`

---

## سلايد ١١ — البحث والترتيب

- **البحث:** `LinearSearch` O(n) · `BinarySearch` O(log n) — بيشغّلوا «البحث السريع» في لوحة الإدارة
  على 7200 كود (`GET /api/admin/users/quick-search`).
- **الترتيب:** `BubbleSort` O(n²) · `MergeSort` O(n log n) · `QuickSort` متوسط O(n log n)
  — و`MergeSort` هو اللي بيرتّب الطلاب بالمعدل في صفحة العميد (`SortedByGpa`).
- **قياس فعلي (7200 سجل):** فقاعي ≈ 25.9 مليون مقارنة · دمج ≈ 66 ألف · سريع ≈ 592 ألف.
- **سطر كود:** `var stats = SortAlgorithms.MergeSort(array, (a, b) => b.Gpa.CompareTo(a.Gpa));`

---

## سلايد ١٢ — صفحة القياس (نفتحها في المناقشة)

`هياكل البيانات` في الواجهة → ٣ أزرار، كل واحد بيطبع زمن حقيقي بالمللي ثانية:

1. **بحث في 7200 حساب:** خطي 7200 مقارنة / 1.9ms · ثنائي 13 مقارنة / 0.06ms · هاش 1 مقارنة / 0.1ms
2. **إدخال 1000 عنصر:** مصفوفة 0.11ms · قائمة مترابطة 0.03ms (أسرع ~3.5×)
3. **ترتيب 7200 سجل:** فقاعي 58ms · دمج 12.4ms · سريع 13.3ms

النسخة الأساسية C# في الباك إند، و`frontend/js/structures.js` نسخة JS بتشتغل لو الـAPI واقف.

---

## سلايد ١٣ — جدول التعقيد النهائي

| البنية / العملية | Average | Worst | المساحة |
| --- | --- | --- | --- |
| Array — وصول بالمكان | O(1) | O(1) | O(n) |
| Array — إدخال/حذف في النص | O(n) | O(n) | O(n) |
| Linked List — إضافة في الأول | O(1) | O(1) | O(n) |
| Linked List — بحث | O(n) | O(n) | — |
| Stack / Queue — push/pop/enqueue/dequeue | O(1) | O(1) | O(n) / O(C) |
| Binary Search (مرتّب) | O(log n) | O(log n) | O(1) |
| Hash Table — Get/Put | O(1) | O(n) | O(n + B) |
| BST — بحث/إضافة | O(log n) | O(n) لو مايلة | O(n) |
| Merge Sort | O(n log n) | O(n log n) | O(n) |
| Quick Sort | O(n log n) | O(n²) | O(log n) |
| Bubble Sort | O(n²) | O(n²) | O(1) |
| Graph — BFS/DFS/Topological | O(V+E) | O(V+E) | O(V+E) |
| Recursion — المتطلبات | O(depth) / O(1) بالـmemo | O(depth) | O(depth) |

---

## سلايد ١٤ — الشبكات + الأسئلة

**الشبكات:** HTTPS/TLS للواجهة · WebSocket (wss) للشات · SQL على 1433 داخلي فقط ·
VLAN لكل كلية + ACLs (نفس عزل `FacultyId` في الكود) · DMZ للـAPI · VPN للوحة الإدارة ·
`/health` و`/metrics` للـKPIs.

**أسئلة متوقعة:** فين البنيات؟ (افتح الفولدر) · ليه مش List جاهزة؟ (O(1) vs O(n)) ·
إزاي متأكد؟ (صفحة القياس) · إيه أسوأ حالة؟ (Quick O(n²) · BST O(n) · Hash O(n)) ·
علاقة المشروع بالشبكات؟ (`docs/network-design.md`)
