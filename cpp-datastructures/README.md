# OUST University System — بنية البيانات بلغة C++17

نسخة C++ من الـ 10 بنى بيانات اللي في المشروع (اللي كانت مكتوبة C# في `Oust.Api/DataStructures`).
المنطق نفسه، وأسماء الكلاسات والميثودز زي ما هي، والتوثيق بالتعقيد زي ما هو — مفيش إعادة تصميم.

الكود الأصلي بالـ C# متغيّرش ولا اتحرك من مكانه.

---

## البناء والتشغيل

محتاج `g++` بس (C++17) و`make` اختياري.

```bash
make            # يبني الملف التنفيذي oust-cpp-datastructures
make run        # يبني ويشغّل تجارب القياس
make clean      # يمسح الملف التنفيذي
```

أو بسطر واحد من غير Makefile:

```bash
g++ -std=c++17 -Wall -Wextra -O2 -Iinclude src/*.cpp -o oust-cpp-datastructures && ./oust-cpp-datastructures
```

المخرج المتوقع: قسم لكل بنية، كل قسم فيه سطر `[OK]` أو `[FAIL]` لكل فحص، وفي الآخر
`كل الفحوصات نجحت (0 فشل)`. لو فيه فشل الملف التنفيذي بيرجع كود خروج 1.

المشروع بيترجم بدون أي تحذير مع `-Wall -Wextra`، واتشغّل كمان تحت
`-fsanitize=address,undefined` من غير أي خطأ ولا تسريب ذاكرة.

---

## شكل المشروع

```
oust-cpp-datastructures/
├── Makefile
├── README.md
├── include/
│   ├── singly_linked_list.h      قائمة مترابطة أحادية
│   ├── doubly_linked_list.h      قائمة مترابطة مزدوجة
│   ├── linked_stack.h            مكدس مترابط (LIFO)
│   ├── circular_queue.h          طابور دائري بسعة ثابتة
│   ├── binary_search_tree.h      شجرة بحث ثنائية (مفتاح ← قيمة)
│   ├── hash_table.h              جدول تجزئة بالفصل المتسلسل + rehash عند 0.75
│   ├── graph.h                   رسم بياني موجّه بقائمة تجاور
│   ├── university_tree.h         شجرة الجامعة ← كلية ← فرقة ← مقرر ← سكشن
│   ├── search_algorithms.h       البحث الخطي والثنائي
│   └── sort_algorithms.h         الفقاعي والدمج والسريع
└── src/
    ├── graph.cpp
    ├── university_tree.cpp
    ├── search_algorithms.cpp
    └── main.cpp                  تجارب القياس على 7200 حساب
```

كل بنية ليها ملف واحد + هيدر. البنى اللي بتستخدم generics في الـ C# بقت `template`
في C++ (نفس المعنى بالحرف)، والقوالب لازم تكون في الهيدر فمكانها هناك.

---

## البنى: أهم الميثودز، التعقيد، ومستخدمة فين

| البنية | أهم الميثودز | التعقيد | مستخدمة في النظام في |
|---|---|---|---|
| `SinglyLinkedList<T>` | `AddFirst` `AddLast` `Find` `Remove` `RemoveFirst` `Traverse` `ToArray` | إضافة O(1)، بحث/حذف O(n) | `ChatHistoryCache` (آخر 50 رسالة لكل روم) وفي سلاسل الـ `HashTable` |
| `DoublyLinkedList<T>` | `AddFirst` `AddLast` `RemoveFirst` `RemoveLast` `Remove` `Find` `Traverse` `TraverseBackward` | كل الأطراف O(1)، بحث O(n) | **مش مستخدمة في أي service ولا controller** — التوثيق بس اللي بيذكر «سجل نشاط الطالب» |
| `LinkedStack<T>` | `Push` `Pop` `TryPop` `Peek` `Clear` | كله O(1) | `GradeUndoService` (الرجوع في تعديل الدرجات) |
| `CircularQueue<T>` | `Enqueue` `TryDequeue` `Dequeue` `Front` `Snapshot` | كله O(1)، مساحة O(capacity) | `AdvisorRequestQueue` و`SectionWaitingList` |
| `BinarySearchTree<TKey,TValue>` | `Insert` `TryGet` `InOrder` `TryMin` `TryMax` `Height` | متوسط O(log n)، أسوأ O(n)، `InOrder` O(n) | كتالوج المقررات مرتّب بكود المقرر بدون Sort |
| `HashTable<K,V>` | `Put` `TryGet` `Remove` `Rehash` `Keys` `BucketSizes` | متوسط O(1)، `Rehash` O(n) | `SessionDirectory` (توكن ← مستخدم) وكاش كود الطالب |
| `Graph` | `AddVertex` `AddEdge` `BFS` `DFS` `TopologicalSort` `HasCycle` `ShortestPath` | O(V + E) | `PrerequisiteResolver` — المتطلبات السابقة وخطة الدراسة |
| `UniversityTree` | `AddFaculty` `AddLevel` `AddCourse` `AddSection` `FindFaculty` `FindCourse` `PreOrder` `Height` `DescribePath` | إضافة O(1)، بحث O(n)، مرور O(n) | لوحة الإدارة (الهيكل كشجرة) والمستشار (مسار المقرر) |
| `SearchAlgorithms` | `LinearSearch` `BinarySearch` `BinarySearchBy` | O(n) / O(log n) | «البحث السريع» في لوحة الإدارة وصفحة القياس |
| `SortAlgorithms` | `BubbleSort` `MergeSort` `QuickSort` | O(n²) / O(n log n) / متوسط O(n log n) | ترتيب الطلاب بالمعدل التراكمي وصفحة القياس |

---

## نتايج آخر تشغيل (بيانات حقيقية: 7200 حساب)

الحسابات متولّدة بنفس قواعد `DbSeeder`: 4 كليات × 4 فرق × 450 طالب، الكود
`{كود الكلية}-{الفرقة}-{رقم}`, والمعدل `1.90 + (seed % 220) / 100` بنفس دالة الـ hash.

**البحث في 7200 حساب** (الهدف = آخر كود في الترتيب، أسوأ حالة للبحث الخطي):

| الخوارزمية | التعقيد | المقارنات | الزمن |
|---|---|---|---|
| Linear Search | O(n) | 7200 | 0.015 ms |
| Binary Search | O(log n) | 13 | 0.002 ms |
| Hash Table Get | O(1) متوسط | 1 | 0.0001 ms |

بحث عن عنصر مش موجود: الخطي 7200 مقارنة، الثنائي 13 مقارنة.

**الإدخال** (منتصف مصفوفة O(n) لكل إدخال ضد `AddFirst` O(1)):

| n | مصفوفة | قائمة مترابطة | الفرق |
|---|---|---|---|
| 1000 | 0.13 ms | 0.015 ms | 9× |
| 20000 | 3.84 ms | 0.27 ms | 14× |

**ترتيب 7200 معدل**:

| الخوارزمية | المقارنات | التبديلات | الزمن |
|---|---|---|---|
| BubbleSort | 25,914,054 | 12,863,063 | 102.6 ms |
| MergeSort | 82,539 | 92,608 | 0.66 ms |
| QuickSort | 184,307 | 155,516 | 0.77 ms |

الأرقام بتتغيّر من جهاز لجهاز ومن تشغيل لتشغيل (خصوصًا الأزمنة الصغيرة جدًا)،
لكن ترتيب المقارنات وفرق الحجم بين الخطي والثنائي ثابت.

---

## ملاحظات على الترجمة (اللي اختلف شكله واللي اتحافظ عليه)

1. **المنطق محفوظ بالحرف**: نفس المسارات، نفس شروط الحدود، نفس عدّادات
   `Comparisons`/`Swaps` في الترتيب، نفس `Rehash` (الحجم الجديد = القديم × 2 + 1،
   والـ rehash بيتنادى لما معامل التحميل يعدّي 0.75)، ونفس حساب التجزئة بالقناع `0x7FFFFFFF`.
2. **`out` في الـ C# بقت `std::optional`** في الميثودز اللي بترجع «قيمة أو مفيش»
   (`TryGet` `TryPop` `TryDequeue` `TryMin` `TryMax` `RemoveFirst` `RemoveLast`).
   السبب إن `default(T)` في C# ملهاش مقابل واضح في C++ (الصفر ممكن يكون قيمة حقيقية).
3. **`Func<T,bool>` و`IEnumerable<T>`**: البحث بشرط بقى `Find`/`FindPointer` بياخدوا
   predicate، والمرور بقى بيرجع `std::vector<T>` بدل `yield return`. النتيجة نفسها.
4. **إضافتين صغيرتين في `SinglyLinkedList`**: `FindPointer` (بترجع مؤشر للعنصر نفسه عشان
   الـ `HashTable` تحدّث القيمة في مكانها زي ما الـ C# بتعمل بالمرجع) و`RemoveIf`
   (حذف بشرط، بتستخدمها `HashTable::Remove`). مش تغيير في السلوك.
5. **`BinarySearchTree` و`UniversityTree` ممنوع نسخهم** (`= delete`) لأنهم بيملكوا عقدهم
   بمؤشرات، ونسخهم بالمرجع كان هيبقى حذف مزدوج. الـ C# مكانتش بتنسخهم أصلاً.
6. **الـ `Graph`**: قائمة التجاور مكتوبة بأيدينا (قائمة مترابطة من الرؤوس، وكل رأس شايل
   قائمة مترابطة من الحواف). الـ STL مستخدم كأدوات مساعدة بس (مصفوفات نتايج، علامات زيارة)،
   مش كبنية الجراف نفسه. البحث عن رأس بقى O(V) بدل O(1) لأن الـ `Dictionary` اتشالت من
   قلب البنية — عدد المقررات صغير فالتأثير مش محسوس.
7. **`HashTable`**: مفاتيحه بتتقارن بـ `operator==` وبتحسب hash بـ `std::hash` (بدل
   `GetHashCode`)، ونوع الـ hash والمساواة ما زالوا زي الـ C#.
8. **الرسائل العربية** زي ما هي (استثناءات «المكدس فاضي»، «الطابور فاضي»).
9. **الـ C# متغيّرش**: المشروع ده نسخة مستقلة في فولدر لوحده.

---

## ملاحظة للمناقشة

`DoublyLinkedList` مكتوبة وموثّقة وكاملة، بس مش مستخدمة في أي service ولا controller
في المشروع الأصلي (التوثيق بس اللي بيقول «سجل نشاط الطالب»). يعني اللي مربوط فعليًا
في النظام 9 بنى من 10. لو الدكتور سأل، الأمانة إننا نقول كده، أو نربطها في سجل نشاط
الطالب فعلاً قبل التسليم.
