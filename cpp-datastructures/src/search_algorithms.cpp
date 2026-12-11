#include "search_algorithms.h"

namespace oust {

int BinarySearch(const std::vector<std::string>& sortedItems, const std::string& target, int& comparisons) {
    comparisons = 0;
    int low = 0;
    int high = static_cast<int>(sortedItems.size()) - 1;

    while (low <= high) {
        const int middle = low + (high - low) / 2;
        ++comparisons;
        const std::string& candidate = sortedItems[static_cast<std::size_t>(middle)];

        if (candidate == target) return middle;
        if (candidate < target) low = middle + 1;
        else high = middle - 1;
    }
    return -1;
}

}  // namespace oust
