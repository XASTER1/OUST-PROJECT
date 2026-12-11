#pragma once
// خوارزميات البحث المكتوبة بأيدينا — ترجمة مباشرة من
// Oust.Api/DataStructures/SearchAlgorithms.cs
//
// مستخدمة في: «البحث السريع» في لوحة الإدارة (بحث ثنائي على الأكواد المرتّبة)
// وفي صفحة القياس للمقارنة بين الخطي والثنائي وجدول التجزئة.
//
// التعقيد:
//   LinearSearch  Best O(1) | Average O(n) | Worst O(n) | مساحة O(1)
//   BinarySearch  Best O(1) | Average O(log n) | Worst O(log n) | مساحة O(1) — بشرط المصفوفة مرتّبة
//
// في الـ C# فيه out int comparisons؛ في C++ نفس المعنى بمرجع int&.

#include <string>
#include <vector>

namespace oust {

/// بحث خطي — O(n) في المتوسط والأسوأ، O(1) في الأفضل. بيرجع الفهرس أو -1.
template <class T, class Predicate>
int LinearSearch(const std::vector<T>& items, Predicate match, int& comparisons) {
    comparisons = 0;
    for (int i = 0; i < static_cast<int>(items.size()); ++i) {
        ++comparisons;
        if (match(items[i])) return i;
    }
    return -1;
}

/// بحث ثنائي على مصفوفة مرتّبة من النصوص — O(log n). بيرجع -1 لو مش موجود.
/// المقارنة ordinal (بايت ببايت) زي string.CompareOrdinal في الـ C#.
int BinarySearch(const std::vector<std::string>& sortedItems, const std::string& target, int& comparisons);

/// بحث ثنائي عام بمفتاح مستخرج من العنصر — O(log n).
template <class T, class TKey, class KeySelector>
int BinarySearchBy(const std::vector<T>& sortedItems, const TKey& target, KeySelector keySelector, int& comparisons) {
    comparisons = 0;
    int low = 0;
    int high = static_cast<int>(sortedItems.size()) - 1;

    while (low <= high) {
        const int middle = low + (high - low) / 2;
        ++comparisons;
        const TKey key = keySelector(sortedItems[static_cast<std::size_t>(middle)]);

        if (!(key < target) && !(target < key)) return middle;
        if (key < target) low = middle + 1;
        else high = middle - 1;
    }
    return -1;
}

}  // namespace oust
