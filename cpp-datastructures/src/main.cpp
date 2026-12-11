// main.cpp — تشغيل كل بنية ببيانات حقيقية وقياس نفس تجارب صفحة «هياكل البيانات».
//
// البيانات: 7200 حساب طالب مولّدة بنفس قواعد DbSeeder في المشروع الأصلي
// (4 كليات × 4 فرق × 450 طالب، الكود = {كود الكلية}-{الفرقة}-{رقم بأربع خانات}،
// والمعدل = 1.90 + (seed % 220) / 100 بنفس دالة الـ hash بتاعة الـ seeder).

#include <algorithm>
#include <chrono>
#include <cmath>
#include <cstdio>
#include <cstdint>
#include <iomanip>
#include <iostream>
#include <random>
#include <string>
#include <vector>

#include "binary_search_tree.h"
#include "circular_queue.h"
#include "doubly_linked_list.h"
#include "graph.h"
#include "hash_table.h"
#include "linked_stack.h"
#include "search_algorithms.h"
#include "singly_linked_list.h"
#include "sort_algorithms.h"
#include "university_tree.h"

namespace {

using oust::BinarySearchTree;
using oust::CircularQueue;
using oust::DoublyLinkedList;
using oust::Graph;
using oust::HashTable;
using oust::LinkedStack;
using oust::SinglyLinkedList;
using oust::SortStats;
using oust::UniversityTree;

int g_failures = 0;

void Check(bool condition, const std::string& label) {
    if (condition) {
        std::cout << "  [OK]   " << label << "\n";
    } else {
        ++g_failures;
        std::cout << "  [FAIL] " << label << "\n";
    }
}

void Section(const std::string& title) {
    std::cout << "\n" << title << "\n" << std::string(78, '-') << "\n";
}

double MsSince(std::chrono::steady_clock::time_point start) {
    return std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - start).count();
}

// نفس دالة Hash في DbSeeder.cs (FNV-1a على 32 بت).
std::uint32_t Fnv1a(const std::string& value) {
    std::uint32_t hash = 2166136261u;
    for (unsigned char ch : value) {
        hash ^= ch;
        hash *= 16777619u;
    }
    return hash & 0x7FFFFFFFu;
}

struct StudentAccount {
    std::string Code;
    std::string FullName;
    double Gpa = 0.0;
};

// نفس SeedCatalog.Faculties و StudentsPerLevel = 450.
std::vector<StudentAccount> BuildAccounts() {
    static const char* kFaculties[] = {"ENG", "CS", "BUS", "PHR"};
    static const char* kFirstNames[] = {"أحمد", "محمد", "مصطفى", "يوسف", "عمر",  "كريم",
                                        "زياد", "مروان", "حسن",  "إبراهيم", "مريم", "سارة",
                                        "نور",  "هبة",   "ياسمين", "دينا",  "أمنية", "فاطمة"};
    static const char* kFamilyNames[] = {"عبد الله", "السيد",     "حسين",    "الشريف",  "فؤاد",   "رمضان",
                                         "النجار",   "منصور",     "عبد الرحمن", "الطحاوي", "سليمان", "الشناوي",
                                         "زكي",      "عوض",       "الشامي",  "الجندي",  "بدوي",   "الفقي"};

    const std::size_t firstCount = sizeof(kFirstNames) / sizeof(kFirstNames[0]);
    const std::size_t familyCount = sizeof(kFamilyNames) / sizeof(kFamilyNames[0]);

    std::vector<StudentAccount> accounts;
    accounts.reserve(7200);

    for (const char* faculty : kFaculties) {
        for (int level = 1; level <= 4; ++level) {
            for (int i = 1; i <= 450; ++i) {
                char buffer[32];
                std::snprintf(buffer, sizeof(buffer), "%s-%d-%04d", faculty, level, i);
                const std::string code(buffer);
                const std::uint32_t seed = Fnv1a(code);

                StudentAccount account;
                account.Code = code;
                account.FullName = std::string(kFirstNames[seed % firstCount]) + " " +
                                   kFamilyNames[(seed >> 5) % familyCount] + " " +
                                   kFamilyNames[(seed >> 11) % familyCount];
                account.Gpa = std::round((1.90 + static_cast<double>(seed % 220) / 100.0) * 100.0) / 100.0;
                accounts.push_back(account);
            }
        }
    }
    return accounts;
}

// ---------- 1) البحث في 7200 حساب: خطي ضد ثنائي ضد جدول تجزئة ----------
void BenchmarkSearch(const std::vector<StudentAccount>& accounts) {
    Section("[1] البحث في " + std::to_string(accounts.size()) + " حساب — LinearSearch ضد BinarySearch ضد HashTable");

    std::vector<std::string> codes;
    codes.reserve(accounts.size());
    for (const StudentAccount& account : accounts) codes.push_back(account.Code);
    std::sort(codes.begin(), codes.end());  // ترتيب ordinal زي StringComparer.Ordinal

    const std::string target = codes.back();       // أسوأ حالة للبحث الخطي: آخر عنصر
    const std::string missing = "ZZ-9-9999";       // حالة «مش موجود»

    int linearComparisons = 0;
    auto start = std::chrono::steady_clock::now();
    const int linearIndex = oust::LinearSearch(codes, [&target](const std::string& code) { return code == target; },
                                               linearComparisons);
    const double linearMs = MsSince(start);

    int binaryComparisons = 0;
    start = std::chrono::steady_clock::now();
    const int binaryIndex = oust::BinarySearch(codes, target, binaryComparisons);
    const double binaryMs = MsSince(start);

    int missingLinearComparisons = 0;
    oust::LinearSearch(codes, [&missing](const std::string& code) { return code == missing; },
                       missingLinearComparisons);
    int missingBinaryComparisons = 0;
    oust::BinarySearch(codes, missing, missingBinaryComparisons);

    const int capacityHint = std::max(101, static_cast<int>(codes.size()) / 2);
    HashTable<std::string, int> table(capacityHint);
    start = std::chrono::steady_clock::now();
    for (int i = 0; i < static_cast<int>(codes.size()); ++i) table.Put(codes[i], i);
    const double hashBuildMs = MsSince(start);

    start = std::chrono::steady_clock::now();
    const auto hashHit = table.TryGet(target);
    const double hashMs = MsSince(start);

    std::cout << std::fixed << std::setprecision(4);
    std::cout << "  target = " << target << " (آخر كود في الترتيب)\n";
    std::cout << "  " << std::left << std::setw(22) << "Linear Search" << std::setw(10) << "O(n)"
              << " comparisons=" << std::setw(6) << linearComparisons << " time=" << std::setw(9) << linearMs
              << " ms  index=" << linearIndex << "\n";
    std::cout << "  " << std::left << std::setw(22) << "Binary Search" << std::setw(10) << "O(log n)"
              << " comparisons=" << std::setw(6) << binaryComparisons << " time=" << std::setw(9) << binaryMs
              << " ms  index=" << binaryIndex << "\n";
    std::cout << "  " << std::left << std::setw(22) << "Hash Table (Get)" << std::setw(10) << "O(1)"
              << " comparisons=" << std::setw(6) << 1 << " time=" << std::setw(9) << hashMs << " ms  index="
              << (hashHit ? *hashHit : -1) << "\n";
    std::cout << "  حالة «مش موجود» (" << missing << "): linear=" << missingLinearComparisons
              << " مقارنة، binary=" << missingBinaryComparisons << " مقارنة\n";

    const std::vector<int> sizes = table.BucketSizes();
    const int largestBucket = *std::max_element(sizes.begin(), sizes.end());
    std::cout << "  HashTable: buckets=" << table.BucketCount() << " count=" << table.Count()
              << " loadFactor=" << std::setprecision(3) << table.LoadFactor() << std::setprecision(4)
              << " rehashes=" << table.RehashCount() << " build=" << hashBuildMs
              << " ms  largestBucket=" << largestBucket << "\n";

    Check(linearIndex == static_cast<int>(codes.size()) - 1, "الخطي لاقى آخر كود في الفهرس الصح");
    Check(binaryIndex == linearIndex, "الثنائي رجّع نفس الفهرس بتاع الخطي");
    Check(hashHit.has_value() && *hashHit == linearIndex, "جدول التجزئة رجّع نفس الفهرس");
    Check(missingBinaryComparisons <= 14, "البحث الثنائي على عنصر مش موجود = log2(7200) مقارنة تقريبًا");
    Check(largestBucket <= 8, "أطول سلسلة في الخلية صغيرة (تجزئة موزّعة كويس)");
}

// ---------- 2) الإدخال: منتصف مصفوفة ضد أول قائمة مترابطة ----------
void BenchmarkInsert(int n) {
    Section("[2] إدخال " + std::to_string(n) + " عنصر — منتصف std::vector (O(n) لكل إدخال) ضد SinglyLinkedList::AddFirst (O(1))");

    auto start = std::chrono::steady_clock::now();
    std::vector<int> array;
    array.reserve(static_cast<std::size_t>(n));
    for (int i = 0; i < n; ++i) array.insert(array.begin() + static_cast<long>(array.size() / 2), i);
    const double arrayMs = MsSince(start);

    start = std::chrono::steady_clock::now();
    SinglyLinkedList<int> linked;
    for (int i = 0; i < n; ++i) linked.AddFirst(i);
    const double linkedMs = MsSince(start);

    std::cout << std::fixed << std::setprecision(4);
    std::cout << "  " << std::left << std::setw(46) << "std::vector — insert في المنتصف" << std::setw(20)
              << "O(n) لكل إدخال" << " time=" << std::setw(10) << arrayMs << " ms\n";
    std::cout << "  " << std::left << std::setw(46) << "SinglyLinkedList — AddFirst" << std::setw(20)
              << "O(1) لكل إدخال" << " time=" << std::setw(10) << linkedMs << " ms\n";
    if (linkedMs > 0.0) {
        std::cout << "  الفرق: " << std::setprecision(1) << (arrayMs / linkedMs) << "× لصالح القائمة المترابطة\n";
    }
    std::cout << std::setprecision(4);
    Check(static_cast<int>(array.size()) == n, "المصفوفة فيها " + std::to_string(n) + " عنصر");
    Check(linked.Count() == n, "القائمة المترابطة فيها " + std::to_string(n) + " عنصر");
    Check(linked.ToArray().size() == static_cast<std::size_t>(n), "Traverse رجّع كل العناصر");
}

// ---------- 3) ترتيب 7200 معدل تراكمي ----------
void BenchmarkSort(const std::vector<StudentAccount>& accounts) {
    Section("[3] ترتيب " + std::to_string(accounts.size()) + " معدل تراكمي — BubbleSort ضد MergeSort ضد QuickSort");

    std::vector<double> gpas;
    gpas.reserve(accounts.size());
    for (const StudentAccount& account : accounts) gpas.push_back(account.Gpa);

    std::vector<double> bubbleData = gpas;
    std::vector<double> mergeData = gpas;
    std::vector<double> quickData = gpas;
    const std::function<int(const double&, const double&)> ascending = [](const double& a, const double& b) {
        return a < b ? -1 : (b < a ? 1 : 0);
    };

    const SortStats bubble = oust::BubbleSort(bubbleData, ascending);
    const SortStats merge = oust::MergeSort(mergeData, ascending);
    const SortStats quick = oust::QuickSort(quickData, ascending);

    const auto printStats = [](const SortStats& stats) {
        std::cout << "  " << std::left << std::setw(14) << stats.Algorithm << " n=" << std::setw(6) << stats.ItemCount
                  << " comparisons=" << std::setw(11) << stats.Comparisons << " swaps=" << std::setw(11)
                  << stats.Swaps << " time=" << std::setprecision(3) << stats.ElapsedMilliseconds << " ms\n";
    };
    std::cout << std::fixed;
    printStats(bubble);
    printStats(merge);
    printStats(quick);

    const bool sortedCorrectly = std::is_sorted(mergeData.begin(), mergeData.end()) && mergeData == quickData &&
                                 mergeData == bubbleData;
    std::cout << "  sortedCorrectly = " << (sortedCorrectly ? "true" : "false") << "\n";

    Check(sortedCorrectly, "التلاتة طلعوا نفس الترتيب الصحيح");
    Check(bubble.Comparisons > merge.Comparisons, "الفقاعي عمل مقارنات أكتر من الدمج (زي المتوقع)");
}

// ---------- 4) SinglyLinkedList كـ ChatHistoryCache ----------
void DemoChatHistory() {
    Section("[4] SinglyLinkedList — كاش تاريخ الشات (آخر 50 رسالة لكل روم)");

    struct ChatMessage {
        int Id;
        std::string Room;
        std::string Text;
    };

    const int capacity = 50;
    SinglyLinkedList<ChatMessage> room;

    auto start = std::chrono::steady_clock::now();
    for (int id = 1; id <= 200; ++id) {
        room.AddLast(ChatMessage{id, "CS-2", "رسالة رقم " + std::to_string(id)});
        if (room.Count() > capacity) room.RemoveFirst();
    }
    const double ms = MsSince(start);

    const std::vector<ChatMessage> messages = room.Traverse();
    std::cout << "  دخلوا 200 رسالة على روم واحد، الكاش محتفظ بـ " << room.Count() << " رسالة\n";
    std::cout << "  أقدم رسالة في الكاش: #" << messages.front().Id << " · أحدث رسالة: #" << messages.back().Id
              << " · الوقت الكلي " << std::fixed << std::setprecision(4) << ms << " ms\n";

    const auto found = room.Find([](const ChatMessage& message) { return message.Id == 180; });
    const auto absent = room.Find([](const ChatMessage& message) { return message.Id == 3; });

    Check(room.Count() == capacity, "الكاش وقف عند 50 رسالة");
    Check(messages.front().Id == 151 && messages.back().Id == 200, "اللي فضل هو آخر 50 رسالة بالترتيب");
    Check(found.has_value() && found->Id == 180, "Find لاقى رسالة موجودة");
    Check(!absent.has_value(), "Find رجّع nullopt لرسالة اتشالت");
}

// ---------- 5) DoublyLinkedList كسجل نشاط ----------
void DemoActivityLog() {
    Section("[5] DoublyLinkedList — سجل نشاط الطالب (الاتجاهين)");

    struct ActivityEntry {
        int Id;
        std::string Text;
        bool operator==(const ActivityEntry& other) const { return Id == other.Id; }
    };

    DoublyLinkedList<ActivityEntry> log;
    log.AddLast(ActivityEntry{1, "تسجيل دخول"});
    log.AddLast(ActivityEntry{2, "فتح صفحة الدرجات"});
    log.AddLast(ActivityEntry{3, "تعديل درجة"});
    log.AddLast(ActivityEntry{4, "سؤال للمستشار"});
    log.AddLast(ActivityEntry{5, "تسجيل مقرر"});
    log.AddLast(ActivityEntry{6, "تسجيل خروج"});

    const std::vector<ActivityEntry> forward = log.Traverse();
    const std::vector<ActivityEntry> backward = log.TraverseBackward();

    std::cout << "  من الأقدم للأحدث:";
    for (const ActivityEntry& entry : forward) std::cout << " " << entry.Id;
    std::cout << "\n  من الأحدث للأقدم:";
    for (const ActivityEntry& entry : backward) std::cout << " " << entry.Id;
    std::cout << "\n";

    const bool removedMiddle = log.Remove(ActivityEntry{3, "تعديل درجة"});
    const auto first = log.RemoveFirst();
    const auto last = log.RemoveLast();
    std::cout << "  بعد حذف #3 و RemoveFirst و RemoveLast: count=" << log.Count() << " (الطرفين: " << first->Id
              << " و " << last->Id << ")\n";

    Check(forward.size() == 6 && backward.size() == 6, "المرور في الاتجاهين رجّع 6 عناصر");
    Check(backward.front().Id == 6 && backward.back().Id == 1, "المرور العكسي بيبدأ من الأحدث");
    Check(removedMiddle && log.Count() == 3, "حذف عنصر من النص شغال");
    Check(first->Id == 1 && last->Id == 6, "RemoveFirst/RemoveLast رجّعوا الطرفين الصح");
}

// ---------- 6) LinkedStack كـ GradeUndoService ----------
void DemoGradeUndo() {
    Section("[6] LinkedStack — الرجوع في تعديلات الدرجات (GradeUndoService)");

    struct GradeEdit {
        int EnrollmentId;
        int ComponentId;
        double PreviousScore;
    };

    LinkedStack<GradeEdit> undo;
    undo.Push(GradeEdit{10, 2, 15.0});
    undo.Push(GradeEdit{10, 2, 18.0});
    undo.Push(GradeEdit{10, 2, 12.5});
    std::cout << "  عمق المكدس بعد 3 تعديلات: " << undo.Count() << " · القمة (آخر قيمة قبل التعديل): "
              << undo.Peek().PreviousScore << "\n";

    std::cout << "  Undo واحد ورا التاني:";
    while (const auto edit = undo.TryPop()) std::cout << " " << edit->PreviousScore;
    std::cout << "\n  العمق بعد ما فضّيناه: " << undo.Count() << " · TryPop على مكدس فاضي رجّع "
              << (undo.TryPop().has_value() ? "قيمة" : "nullopt") << "\n";

    bool threw = false;
    try {
        undo.Pop();
    } catch (const std::runtime_error&) {
        threw = true;
    }

    Check(threw, "Pop على مكدس فاضي بيرمي استثناء زي الـ C#");
    Check(undo.IsEmpty(), "المكدس بقى فاضي بعد السحب الكامل");
}

// ---------- 7) CircularQueue كـ AdvisorRequestQueue ----------
void DemoAdvisorQueue() {
    Section("[7] CircularQueue — طابور طلبات المستشار (سعة 50، لفّة كاملة)");

    const int capacity = 50;
    CircularQueue<int> queue(capacity);

    int accepted = 0;
    int rejected = 0;
    for (int id = 1; id <= 55; ++id) {
        if (queue.Enqueue(id)) ++accepted;
        else ++rejected;
    }
    std::cout << "  دخلنا 55 طلب على طابور سعته 50: اتقبل " << accepted << " واترفض " << rejected
              << " · Front=" << queue.Front() << " · Count=" << queue.Count() << "\n";

    std::vector<int> served;
    for (int i = 0; i < 3; ++i) served.push_back(queue.Dequeue());
    for (int id = 56; id <= 58; ++id) queue.Enqueue(id);  // اللفّة: بنكتب في أول الطابور تاني

    const std::vector<int> snapshot = queue.Snapshot();
    std::cout << "  اتنفذوا:";
    for (int id : served) std::cout << " " << id;
    std::cout << "\n  اللي فاضل في الطابور (" << snapshot.size() << "): من " << snapshot.front() << " لـ "
              << snapshot.back() << " · Front=" << queue.Front() << " · IsFull=" << (queue.IsFull() ? "true" : "false")
              << "\n";

    Check(accepted == capacity && rejected == 5, "الطابور رفض 5 طلبات لما ملي");
    Check(served.front() == 1 && served.back() == 3, "الطلبات اتنفذت بترتيب وصولها (FIFO)");
    Check(snapshot.back() == 58 && queue.IsFull(), "اللفّة الدائرية رجّعت الكتابة على أول الطابور");
    Check(!queue.TryDequeue().has_value() == false, "TryDequeue على طابور فيه عناصر بيرجع قيمة");
}

// ---------- 8) BinarySearchTree ككتالوج المقررات ----------
void DemoCourseCatalog() {
    Section("[8] BinarySearchTree — كتالوج المقررات مرتّب بـ InOrder بدون أي Sort");

    const std::vector<std::pair<std::string, std::string>> courses = {
        {"CS201", "هياكل البيانات"}, {"CS101", "مقدمة البرمجة"},  {"CS301", "قواعد البيانات"},
        {"CS302", "الشبكات"},        {"MA101", "رياضة 1"},         {"CS202", "الخوارزميات"},
        {"ENG101", "إنجليزي"},       {"CS401", "الذكاء الاصطناعي"}, {"CS303", "نظم التشغيل"},
        {"MA201", "رياضة 2"},        {"CS204", "البرمجة الكائنية"}, {"BUS101", "مبادئ إدارة"},
    };

    BinarySearchTree<std::string, std::string> catalog;
    // إدخال بترتيب عشوائي عشان الشجرة تبان كشجرة مش قائمة
    const std::vector<std::size_t> insertionOrder = {5, 0, 8, 2, 10, 1, 7, 11, 3, 9, 4, 6};
    for (std::size_t index : insertionOrder) catalog.Insert(courses[index].first, courses[index].second);

    const auto sorted = catalog.InOrder();
    bool isSorted = true;
    for (std::size_t i = 1; i < sorted.size(); ++i) {
        if (sorted[i - 1].first > sorted[i].first) isSorted = false;
    }

    std::cout << "  عدد المقررات: " << catalog.Count() << " · ارتفاع الشجرة: " << catalog.Height() << "\n";
    std::cout << "  أول 4 في الترتيب:";
    for (std::size_t i = 0; i < 4 && i < sorted.size(); ++i) std::cout << " " << sorted[i].first;
    std::cout << " · آخر 2:";
    for (std::size_t i = sorted.size() >= 2 ? sorted.size() - 2 : 0; i < sorted.size(); ++i)
        std::cout << " " << sorted[i].first;
    std::cout << "\n  أصغر كود: " << *catalog.TryMin() << " · أكبر كود: " << *catalog.TryMax() << "\n";

    const auto found = catalog.TryGet("CS303");
    const auto missing = catalog.TryGet("CS999");
    std::cout << "  TryGet(CS303) = " << (found ? *found : "مش موجود") << " · TryGet(CS999) = "
              << (missing ? *missing : "مش موجود") << "\n";

    Check(isSorted, "InOrder طلع المقررات مرتّبة بالكود");
    Check(catalog.Count() == static_cast<int>(courses.size()), "كل المقررات اتسجلت مرة واحدة");
    Check(*catalog.TryMin() == "BUS101" && *catalog.TryMax() == "MA201", "Min/Max صح");
    Check(found.has_value() && *found == "نظم التشغيل", "TryGet لاقى المقرر الصح");
    Check(!missing.has_value(), "TryGet على كود مش موجود رجّع nullopt");

    catalog.Insert("CS303", "نظم التشغيل (محدّث)");
    Check(catalog.Count() == static_cast<int>(courses.size()) && *catalog.TryGet("CS303") == "نظم التشغيل (محدّث)",
          "إدخال نفس المفتاح بيحدّث القيمة ومش بيزوّد العدد");
}

// ---------- 9) HashTable كـ SessionDirectory ----------
void DemoSessionDirectory() {
    Section("[9] HashTable — دليل الجلسات (توكن ← مستخدم) وإعادة التجزئة عند 0.75");

    struct SessionInfo {
        int UserId;
        std::string Username;
        std::string Role;
    };

    HashTable<std::string, SessionInfo> sessions(101);

    auto start = std::chrono::steady_clock::now();
    for (int i = 1; i <= 5000; ++i) {
        sessions.Put("tok-" + std::to_string(i) + "-abcdef", SessionInfo{i, "CS-2-" + std::to_string(i), "Student"});
    }
    const double buildMs = MsSince(start);

    const std::vector<int> sizes = sessions.BucketSizes();
    const int largestBucket = *std::max_element(sizes.begin(), sizes.end());

    std::cout << std::fixed << std::setprecision(3);
    std::cout << "  5000 جلسة: buckets=" << sessions.BucketCount() << " count=" << sessions.Count()
              << " loadFactor=" << sessions.LoadFactor() << " rehashes=" << sessions.RehashCount()
              << " build=" << buildMs << " ms\n";
    std::cout << "  أطول سلسلة في خلية واحدة: " << largestBucket << " · عدد المفاتيح: " << sessions.Keys().size()
              << "\n";

    const auto hit = sessions.TryGet("tok-4321-abcdef");
    const auto miss = sessions.TryGet("tok-9999-nope");
    const bool removed = sessions.Remove("tok-4321-abcdef");
    const auto afterRemove = sessions.TryGet("tok-4321-abcdef");

    std::cout << "  TryGet(tok-4321-abcdef) = " << (hit ? hit->Username : "مش موجود")
              << " · بعد Remove: " << (afterRemove ? "لسه موجود" : "اتشال") << "\n";

    Check(hit.has_value() && hit->UserId == 4321, "TryGet لاقى الجلسة الصح");
    Check(!miss.has_value(), "TryGet على توكن مش موجود رجّع nullopt");
    Check(removed && !afterRemove.has_value() && sessions.Count() == 4999, "Remove شغال والعدد قلّ");
    Check(sessions.LoadFactor() <= 0.75, "معامل التحميل فضل تحت 0.75 بعد الـ rehash");
    Check(largestBucket <= 10, "أطول سلسلة معقولة (تجزئة موزّعة)");
}

// ---------- 10) Graph كخطة دراسة ومتطلبات ----------
void DemoPrerequisiteGraph() {
    Section("[10] Graph — المتطلبات السابقة: BFS / DFS / TopologicalSort / كشف الدواير");

    // نفس منطق PrerequisiteResolver.ToGraph: الحافة من المتطلب للمقرر.
    const std::vector<std::pair<std::string, std::string>> courses = {
        {"CS101", ""},       {"CS102", "CS101"},  {"CS201", "CS102"},  {"CS202", "CS201"},
        {"CS203", "CS201"},  {"CS301", "CS202"},  {"CS302", "CS203"},  {"CS303", "CS203"},
        {"CS401", "CS301"},  {"CS402", "CS302"},  {"MA101", ""},       {"MA201", "MA101"},
    };

    Graph graph;
    std::vector<std::string> codeById;
    const auto idOf = [&graph, &codeById](const std::string& code) -> int {
        if (code.empty()) return -1;
        for (std::size_t i = 0; i < codeById.size(); ++i) {
            if (codeById[i] == code) return static_cast<int>(i);
        }
        const int id = static_cast<int>(codeById.size());
        codeById.push_back(code);
        graph.AddVertex(id);
        return id;
    };

    for (const auto& pair : courses) {
        const int courseId = idOf(pair.first);
        const int prerequisiteId = idOf(pair.second);
        if (prerequisiteId >= 0) graph.AddEdge(prerequisiteId, courseId);
    }

    const int startId = idOf("CS101");
    const int targetId = idOf("CS401");
    const std::vector<int> chain = graph.ShortestPath(startId, targetId);

    std::cout << "  V=" << graph.VertexCount() << " · E=" << graph.EdgeCount() << "\n";
    std::cout << "  أقصر سلسلة متطلبات من CS101 لـ CS401 (BFS):";
    for (int id : chain) std::cout << " " << codeById[static_cast<std::size_t>(id)];
    std::cout << "\n";

    std::cout << "  DFS من CS101:";
    for (int id : graph.DFS(startId)) std::cout << " " << codeById[static_cast<std::size_t>(id)];
    std::cout << "\n";

    const auto order = graph.TopologicalSort();
    std::cout << "  ترتيب دراسة مقترح (TopologicalSort):";
    if (order) {
        for (int id : *order) std::cout << " " << codeById[static_cast<std::size_t>(id)];
    }
    std::cout << "\n  HasCycle = " << (graph.HasCycle() ? "true" : "false") << "\n";

    Graph cyclic;
    cyclic.AddEdge(1, 2);
    cyclic.AddEdge(2, 3);
    cyclic.AddEdge(3, 1);
    std::cout << "  رسم فيه دورة (1→2→3→1): HasCycle = " << (cyclic.HasCycle() ? "true" : "false")
              << " · TopologicalSort = " << (cyclic.TopologicalSort() ? "رجّع ترتيب" : "nullopt") << "\n";

    const bool chainIsValid = chain.size() == 6 && codeById[static_cast<std::size_t>(chain.front())] == "CS101" &&
                              codeById[static_cast<std::size_t>(chain.back())] == "CS401";
    Check(chainIsValid, "BFS لاقى أقصر سلسلة CS101 ← CS102 ← CS201 ← CS202 ← CS301 ← CS401");
    Check(order.has_value() && static_cast<int>(order->size()) == graph.VertexCount(),
          "الترتيب الطوبولوجي شمل كل العقد");
    Check(!graph.HasCycle(), "خطة الدراسة مفيهاش دواير");
    Check(cyclic.HasCycle() && !cyclic.TopologicalSort().has_value(), "كشف الدورة شغال");
}

// ---------- 11) UniversityTree ----------
void DemoUniversityTree() {
    Section("[11] UniversityTree — الجامعة ← كلية ← فرقة ← مقرر ← سكشن");

    UniversityTree tree;
    int nextId = 1;
    int sections = 0;

    const std::vector<std::pair<std::string, std::string>> faculties = {
        {"ENG", "كلية الهندسة"}, {"CS", "كلية الحاسبات والمعلومات"}, {"BUS", "كلية الأعمال"}, {"PHR", "كلية الصيدلة"}};
    const std::vector<std::string> levelNames = {"الفرقة الأولى", "الفرقة الثانية", "الفرقة الثالثة",
                                                 "الفرقة الرابعة"};

    for (const auto& facultySeed : faculties) {
        UniversityTree::TreeNode* faculty = tree.AddFaculty(facultySeed.first, facultySeed.second, nextId++);
        for (int levelNumber = 1; levelNumber <= 4; ++levelNumber) {
            UniversityTree::TreeNode* level =
                tree.AddLevel(faculty, levelNumber, levelNames[static_cast<std::size_t>(levelNumber - 1)], nextId++);
            for (int courseIndex = 1; courseIndex <= 3; ++courseIndex) {
                char codeBuffer[32];
                std::snprintf(codeBuffer, sizeof(codeBuffer), "%s-%d-%03d", facultySeed.first.c_str(), levelNumber,
                              courseIndex);
                const std::string code(codeBuffer);
                UniversityTree::TreeNode* course =
                    tree.AddCourse(level, code, "مقرر " + code, nextId++, 3 + courseIndex % 2);
                for (int sectionIndex = 1; sectionIndex <= 2; ++sectionIndex) {
                    const int sectionId = nextId++;
                    tree.AddSection(course, sectionId, "الأحد", "10:00-12:00",
                                    "قاعة " + std::to_string(sectionId % 100));
                    ++sections;
                }
            }
        }
    }

    std::cout << "  عدد العقد: " << tree.CountNodes() << " · الارتفاع: " << tree.Height()
              << " · الكليات: " << tree.Root()->Children.size() << " · السكاشن: " << sections << "\n";
    std::cout << "  مسار مقرر: " << tree.DescribePath("CS-2-002") << "\n";
    std::cout << "  مقرر مش موجود: " << tree.DescribePath("ZZ-9-999") << "\n";

    const std::vector<UniversityTree::TreeNode*> preOrder = tree.PreOrder();
    Check(preOrder.size() == static_cast<std::size_t>(tree.CountNodes()), "PreOrder بيرجع كل العقد");
    Check(tree.Height() == 5, "الارتفاع 5 (جامعة ← كلية ← فرقة ← مقرر ← سكشن)");
    Check(tree.FindFaculty("cs") != nullptr, "FindFaculty بيتجاهل حالة الحروف");
    Check(tree.FindCourse("PHR-4-003") != nullptr, "FindCourse لاقى مقرر");
    Check(tree.DescribePath("CS-2-002").find("كلية الحاسبات") != std::string::npos,
          "DescribePath بيرجّع مسار المقرر الكامل");
}

}  // namespace

int main() {
    const auto started = std::chrono::steady_clock::now();

    std::cout << "OUST University System — بنية البيانات بلغة C++17 (ترجمة من النسخة C#)\n";
    std::cout << "المترجم: g++ " << __VERSION__ << " · المعيار: " << __cplusplus << "\n";

    const std::vector<StudentAccount> accounts = BuildAccounts();
    std::cout << "البيانات: " << accounts.size() << " حساب طالب (4 كليات × 4 فرق × 450) — أول كود: "
              << accounts.front().Code << " · آخر كود: " << accounts.back().Code << " · أول معدل: "
              << std::fixed << std::setprecision(2) << accounts.front().Gpa << "\n";

    BenchmarkSearch(accounts);
    BenchmarkInsert(1000);
    BenchmarkInsert(20000);
    BenchmarkSort(accounts);
    DemoChatHistory();
    DemoActivityLog();
    DemoGradeUndo();
    DemoAdvisorQueue();
    DemoCourseCatalog();
    DemoSessionDirectory();
    DemoPrerequisiteGraph();
    DemoUniversityTree();

    Section("الخلاصة");
    std::cout << "  الزمن الكلي: " << std::fixed << std::setprecision(1) << MsSince(started) << " ms\n";
    if (g_failures == 0) {
        std::cout << "  كل الفحوصات نجحت (" << g_failures << " فشل)\n";
    } else {
        std::cout << "  فيه " << g_failures << " فحص فشل\n";
    }
    return g_failures == 0 ? 0 : 1;
}
