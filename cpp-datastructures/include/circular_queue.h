#pragma once
// طابور دائري بسعة ثابتة — ترجمة مباشرة من Oust.Api/DataStructures/CircularQueue.cs
//
// مستخدم في: AdvisorRequestQueue (طلبات المستشار تتنفذ بالترتيب)
// و SectionWaitingList. بيلف على المصفوفة بمؤشرين (head/count) فمفيش إزاحة عناصر.
//
// التعقيد: Enqueue / Dequeue / Front O(1) · المساحة O(capacity) ثابتة

#include <cstddef>
#include <optional>
#include <stdexcept>
#include <utility>
#include <vector>

namespace oust {

template <class T>
class CircularQueue {
private:
    // std::optional عشان الخلية تتحرر عند الـ Dequeue، بدل ما تفضل شايلة نسخة قديمة
    // (الـ C# بتعمل ده بـ _buffer[_head] = default).
    std::vector<std::optional<T>> buffer_;
    std::size_t head_ = 0;
    int count_ = 0;

public:
    explicit CircularQueue(int capacity) {
        if (capacity <= 0) throw std::invalid_argument("سعة الطابور لازم تكون أكبر من صفر.");
        buffer_.resize(static_cast<std::size_t>(capacity));
    }

    int Capacity() const { return static_cast<int>(buffer_.size()); }
    int Count() const { return count_; }
    bool IsEmpty() const { return count_ == 0; }
    bool IsFull() const { return count_ == static_cast<int>(buffer_.size()); }

    /// O(1) — بيرجع false لو الطابور مليان (مش بيرمي استثناء).
    bool Enqueue(const T& value) {
        if (IsFull()) return false;
        const std::size_t tail = (head_ + static_cast<std::size_t>(count_)) % buffer_.size();
        buffer_[tail] = value;
        ++count_;
        return true;
    }

    bool Enqueue(T&& value) {
        if (IsFull()) return false;
        const std::size_t tail = (head_ + static_cast<std::size_t>(count_)) % buffer_.size();
        buffer_[tail] = std::move(value);
        ++count_;
        return true;
    }

    /// O(1).
    std::optional<T> TryDequeue() {
        if (IsEmpty()) return std::nullopt;
        T value = std::move(*buffer_[head_]);
        buffer_[head_].reset();
        head_ = (head_ + 1) % buffer_.size();
        --count_;
        return value;
    }

    /// O(1).
    T Dequeue() {
        auto value = TryDequeue();
        if (!value) throw std::runtime_error("الطابور فاضي.");
        return *value;
    }

    /// O(1).
    T Front() const {
        if (IsEmpty()) throw std::runtime_error("الطابور فاضي.");
        return *buffer_[head_];
    }

    std::optional<T> TryFront() const {
        if (IsEmpty()) return std::nullopt;
        return *buffer_[head_];
    }

    /// محتويات الطابور من الأول للآخر — O(n).
    std::vector<T> Snapshot() const {
        std::vector<T> items;
        items.reserve(static_cast<std::size_t>(count_));
        for (int i = 0; i < count_; ++i) {
            items.push_back(*buffer_[(head_ + static_cast<std::size_t>(i)) % buffer_.size()]);
        }
        return items;
    }
};

}  // namespace oust
