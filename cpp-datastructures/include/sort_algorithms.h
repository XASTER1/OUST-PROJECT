#pragma once
// خوارزميات الترتيب المكتوبة بأيدينا — ترجمة مباشرة من
// Oust.Api/DataStructures/SortAlgorithms.cs
//
// مستخدمة في ترتيب الطلاب بالمعدل التراكمي في صفحة الإدارة،
// وفي صفحة القياس للمقارنة بين الفقاعي والدمج والسريع.
//
// التعقيد:
//   BubbleSort  Best O(n) (بالمعلّم) | Average O(n²) | Worst O(n²) | مساحة O(1)
//   MergeSort   Best/Average/Worst O(n log n) | مساحة O(n)
//   QuickSort   Best/Average O(n log n) | Worst O(n²) | مساحة O(log n) للمكدس
//
// المقارنة: الـ C# بتاخد Comparison<T> (بترجع int)؛ في C++ نفس التوقيع
// std::function<int(const T&, const T&)> عشان السلوك يفضل حرف بحرف.

#include <chrono>
#include <cstddef>
#include <functional>
#include <string>
#include <utility>
#include <vector>

namespace oust {

/// إحصائيات الترتيب: عدد المقارنات، عدد التبديلات، والزمن بالمللي ثانية.
struct SortStats {
    long long Comparisons = 0;
    long long Swaps = 0;
    double ElapsedMilliseconds = 0.0;
    std::string Algorithm;
    int ItemCount = 0;
};

namespace detail {

template <class T>
void MergeRange(std::vector<T>& items, std::vector<T>& buffer, int left, int middle, int right,
                const std::function<int(const T&, const T&)>& compare, SortStats& stats) {
    int i = left;
    int j = middle + 1;
    int k = left;

    while (i <= middle && j <= right) {
        ++stats.Comparisons;
        if (compare(items[static_cast<std::size_t>(i)], items[static_cast<std::size_t>(j)]) <= 0) {
            buffer[static_cast<std::size_t>(k++)] = items[static_cast<std::size_t>(i++)];
        } else {
            buffer[static_cast<std::size_t>(k++)] = items[static_cast<std::size_t>(j++)];
        }
    }
    while (i <= middle) buffer[static_cast<std::size_t>(k++)] = items[static_cast<std::size_t>(i++)];
    while (j <= right) buffer[static_cast<std::size_t>(k++)] = items[static_cast<std::size_t>(j++)];

    for (int index = left; index <= right; ++index) {
        items[static_cast<std::size_t>(index)] = buffer[static_cast<std::size_t>(index)];
        ++stats.Swaps;
    }
}

template <class T>
void MergeSortRange(std::vector<T>& items, std::vector<T>& buffer, int left, int right,
                    const std::function<int(const T&, const T&)>& compare, SortStats& stats) {
    if (left >= right) return;

    const int middle = left + (right - left) / 2;
    MergeSortRange(items, buffer, left, middle, compare, stats);
    MergeSortRange(items, buffer, middle + 1, right, compare, stats);
    MergeRange(items, buffer, left, middle, right, compare, stats);
}

template <class T>
int Partition(std::vector<T>& items, int low, int high, const std::function<int(const T&, const T&)>& compare,
              SortStats& stats) {
    const T pivot = items[static_cast<std::size_t>(high)];
    int smaller = low - 1;

    for (int i = low; i < high; ++i) {
        ++stats.Comparisons;
        if (compare(items[static_cast<std::size_t>(i)], pivot) > 0) continue;

        ++smaller;
        std::swap(items[static_cast<std::size_t>(smaller)], items[static_cast<std::size_t>(i)]);
        ++stats.Swaps;
    }

    std::swap(items[static_cast<std::size_t>(smaller + 1)], items[static_cast<std::size_t>(high)]);
    ++stats.Swaps;
    return smaller + 1;
}

template <class T>
void QuickSortRange(std::vector<T>& items, int low, int high, const std::function<int(const T&, const T&)>& compare,
                    SortStats& stats) {
    while (low < high) {
        const int pivotIndex = Partition(items, low, high, compare, stats);
        // نرتّب الجزء الأصغر الأول عشان عمق المكدس يفضل O(log n)
        if (pivotIndex - low < high - pivotIndex) {
            QuickSortRange(items, low, pivotIndex - 1, compare, stats);
            low = pivotIndex + 1;
        } else {
            QuickSortRange(items, pivotIndex + 1, high, compare, stats);
            high = pivotIndex - 1;
        }
    }
}

inline double ElapsedMs(std::chrono::steady_clock::time_point start) {
    return std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - start).count();
}

}  // namespace detail

/// ترتيب فقاعي — O(n²) في المتوسط والأسوأ، O(n) في الأفضل لو المصفوفة مرتّبة (مع العلم).
/// بيترتّب في مكانه (زي الـ C# اللي بتعدّل المصفوفة اللي بتيجي لها).
template <class T>
SortStats BubbleSort(std::vector<T>& items, const std::function<int(const T&, const T&)>& compare) {
    SortStats stats;
    stats.Algorithm = "BubbleSort";
    stats.ItemCount = static_cast<int>(items.size());
    const auto start = std::chrono::steady_clock::now();
    bool swapped = true;

    for (int i = 0; i < static_cast<int>(items.size()) - 1 && swapped; ++i) {
        swapped = false;
        for (int j = 0; j < static_cast<int>(items.size()) - 1 - i; ++j) {
            ++stats.Comparisons;
            if (compare(items[static_cast<std::size_t>(j)], items[static_cast<std::size_t>(j + 1)]) <= 0) continue;

            std::swap(items[static_cast<std::size_t>(j)], items[static_cast<std::size_t>(j + 1)]);
            ++stats.Swaps;
            swapped = true;
        }
    }

    stats.ElapsedMilliseconds = detail::ElapsedMs(start);
    return stats;
}

/// ترتيب بالدمج (فرّق تسد) — O(n log n) في كل الحالات، ومساحة O(n).
template <class T>
SortStats MergeSort(std::vector<T>& items, const std::function<int(const T&, const T&)>& compare) {
    SortStats stats;
    stats.Algorithm = "MergeSort";
    stats.ItemCount = static_cast<int>(items.size());
    const auto start = std::chrono::steady_clock::now();
    std::vector<T> buffer(items.size());
    detail::MergeSortRange(items, buffer, 0, static_cast<int>(items.size()) - 1, compare, stats);
    stats.ElapsedMilliseconds = detail::ElapsedMs(start);
    return stats;
}

/// ترتيب سريع (فرّق تسد) — متوسط O(n log n)، أسوأ O(n²).
template <class T>
SortStats QuickSort(std::vector<T>& items, const std::function<int(const T&, const T&)>& compare) {
    SortStats stats;
    stats.Algorithm = "QuickSort";
    stats.ItemCount = static_cast<int>(items.size());
    const auto start = std::chrono::steady_clock::now();
    detail::QuickSortRange(items, 0, static_cast<int>(items.size()) - 1, compare, stats);
    stats.ElapsedMilliseconds = detail::ElapsedMs(start);
    return stats;
}

}  // namespace oust
