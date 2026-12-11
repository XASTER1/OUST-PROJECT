#pragma once
// مكدس مترابط (LIFO) — ترجمة مباشرة من Oust.Api/DataStructures/LinkedStack.cs
//
// مستخدم في: GradeUndoService — كل تعديل درجة بيتحفظ كنسخة قبل التعديل،
// والـ Undo بيرجّع آخر نسخة.
//
// التعقيد: كل العمليات O(1) · المساحة O(n)

#include <cstddef>
#include <optional>
#include <stdexcept>
#include <utility>
#include <vector>

namespace oust {

template <class T>
class LinkedStack {
private:
    struct Node {
        T Value;
        Node* Next;
        Node(const T& value, Node* next) : Value(value), Next(next) {}
        Node(T&& value, Node* next) : Value(std::move(value)), Next(next) {}
    };

    Node* top_ = nullptr;
    int count_ = 0;

public:
    LinkedStack() = default;

    ~LinkedStack() { Clear(); }

    LinkedStack(const LinkedStack& other) {
        // نفس ترتيب المكدس: نقرأ من القاع للقمة ثم نعيد البناء.
        auto values = other.ToVector();
        for (auto it = values.rbegin(); it != values.rend(); ++it) Push(*it);
    }

    LinkedStack& operator=(const LinkedStack& other) {
        if (this != &other) {
            Clear();
            auto values = other.ToVector();
            for (auto it = values.rbegin(); it != values.rend(); ++it) Push(*it);
        }
        return *this;
    }

    int Count() const { return count_; }
    bool IsEmpty() const { return top_ == nullptr; }

    /// O(1).
    void Push(const T& value) {
        top_ = new Node(value, top_);
        ++count_;
    }

    void Push(T&& value) {
        top_ = new Node(std::move(value), top_);
        ++count_;
    }

    /// O(1).
    T Pop() {
        if (top_ == nullptr) throw std::runtime_error("المكدس فاضي.");
        T value = std::move(top_->Value);
        Node* old = top_;
        top_ = top_->Next;
        delete old;
        --count_;
        return value;
    }

    /// O(1).
    std::optional<T> TryPop() {
        if (top_ == nullptr) return std::nullopt;
        T value = std::move(top_->Value);
        Node* old = top_;
        top_ = top_->Next;
        delete old;
        --count_;
        return value;
    }

    /// O(1).
    T Peek() const {
        if (top_ == nullptr) throw std::runtime_error("المكدس فاضي.");
        return top_->Value;
    }

    std::optional<T> TryPeek() const {
        if (top_ == nullptr) return std::nullopt;
        return top_->Value;
    }

    /// من القاع للقمة — للعرض والتشخيص فقط.
    std::vector<T> ToVector() const {
        std::vector<T> items;
        items.reserve(static_cast<std::size_t>(count_));
        for (Node* current = top_; current != nullptr; current = current->Next) {
            items.push_back(current->Value);
        }
        return items;
    }

    void Clear() {
        while (top_ != nullptr) {
            Node* next = top_->Next;
            delete top_;
            top_ = next;
        }
        count_ = 0;
    }
};

}  // namespace oust
