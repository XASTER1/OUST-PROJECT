#pragma once
// قائمة مترابطة أحادية (Singly Linked List) — ترجمة مباشرة من
// Oust.Api/DataStructures/SinglyLinkedList.cs
//
// مستخدمة في النظام الأصلي في: ChatHistoryCache (آخر 50 رسالة لكل روم)
// وفي الـ HashTable (chaining).
//
// التعقيد (زي الـ C# بالحرف):
//   Count O(1) · AddFirst O(1) · AddLast O(1) بفضل مؤشر tail · Find O(n)
//   Remove O(n) · RemoveFirst O(1) · Traverse O(n) · المساحة O(n)

#include <cstddef>
#include <optional>
#include <utility>
#include <vector>

namespace oust {

template <class T>
class SinglyLinkedList {
private:
    struct Node {
        T Value;
        Node* Next;
        Node(const T& value, Node* next) : Value(value), Next(next) {}
        Node(T&& value, Node* next) : Value(std::move(value)), Next(next) {}
    };

    Node* head_ = nullptr;
    Node* tail_ = nullptr;
    int count_ = 0;

public:
    SinglyLinkedList() = default;

    ~SinglyLinkedList() { Clear(); }

    SinglyLinkedList(const SinglyLinkedList& other) {
        for (const T& value : other.Traverse()) AddLast(value);
    }

    SinglyLinkedList& operator=(const SinglyLinkedList& other) {
        if (this != &other) {
            Clear();
            for (const T& value : other.Traverse()) AddLast(value);
        }
        return *this;
    }

    SinglyLinkedList(SinglyLinkedList&& other) noexcept
        : head_(other.head_), tail_(other.tail_), count_(other.count_) {
        other.head_ = nullptr;
        other.tail_ = nullptr;
        other.count_ = 0;
    }

    SinglyLinkedList& operator=(SinglyLinkedList&& other) noexcept {
        if (this != &other) {
            Clear();
            head_ = other.head_;
            tail_ = other.tail_;
            count_ = other.count_;
            other.head_ = nullptr;
            other.tail_ = nullptr;
            other.count_ = 0;
        }
        return *this;
    }

    int Count() const { return count_; }
    bool IsEmpty() const { return count_ == 0; }

    /// إضافة في الأول — O(1).
    void AddFirst(const T& value) {
        Node* node = new Node(value, head_);
        head_ = node;
        if (tail_ == nullptr) tail_ = node;
        ++count_;
    }

    void AddFirst(T&& value) {
        Node* node = new Node(std::move(value), head_);
        head_ = node;
        if (tail_ == nullptr) tail_ = node;
        ++count_;
    }

    /// إضافة في الآخر — O(1) مع مؤشر tail.
    void AddLast(const T& value) {
        Node* node = new Node(value, nullptr);
        if (tail_ == nullptr) {
            head_ = tail_ = node;
        } else {
            tail_->Next = node;
            tail_ = node;
        }
        ++count_;
    }

    /// أول عنصر يطابق الشرط، أو nullopt — O(n).
    /// (الـ C# بترجع default(T)؛ في C++ البديل المكافئ هو std::optional.)
    template <class Predicate>
    std::optional<T> Find(Predicate match) const {
        for (Node* current = head_; current != nullptr; current = current->Next) {
            if (match(current->Value)) return current->Value;
        }
        return std::nullopt;
    }

    /// مؤشر للعنصر المخزّن نفسه (عشان التعديل في مكانه بدون حذف وإضافة).
    /// إضافة C++ صغيرة: الـ C# بتاخد المرجع مباشرة لأن الكلاسات reference types،
    /// والـ HashTable محتاجة نفس السلوك في Put لتحديث القيمة في الخلية.
    template <class Predicate>
    T* FindPointer(Predicate match) {
        for (Node* current = head_; current != nullptr; current = current->Next) {
            if (match(current->Value)) return &current->Value;
        }
        return nullptr;
    }

    /// حذف أول عنصر يساوي القيمة — O(n) للبحث + O(1) للحذف.
    bool Remove(const T& value) {
        Node* previous = nullptr;
        for (Node* current = head_; current != nullptr; previous = current, current = current->Next) {
            if (!(current->Value == value)) continue;

            if (previous == nullptr) head_ = current->Next;
            else previous->Next = current->Next;

            if (current == tail_) tail_ = previous;
            delete current;
            --count_;
            return true;
        }
        return false;
    }

    /// حذف أول عنصر يطابق الشرط — نفس تكلفة Remove، بيعتمد على شرط بدل مساواة القيمة.
    template <class Predicate>
    bool RemoveIf(Predicate match) {
        Node* previous = nullptr;
        for (Node* current = head_; current != nullptr; previous = current, current = current->Next) {
            if (!match(current->Value)) continue;

            if (previous == nullptr) head_ = current->Next;
            else previous->Next = current->Next;

            if (current == tail_) tail_ = previous;
            delete current;
            --count_;
            return true;
        }
        return false;
    }

    /// حذف أول عنصر — O(1).
    std::optional<T> RemoveFirst() {
        if (head_ == nullptr) return std::nullopt;
        T value = std::move(head_->Value);
        Node* old = head_;
        head_ = head_->Next;
        if (head_ == nullptr) tail_ = nullptr;
        delete old;
        --count_;
        return value;
    }

    /// مرور على كل العناصر من الأول للآخر — O(n).
    std::vector<T> Traverse() const {
        std::vector<T> items;
        items.reserve(static_cast<std::size_t>(count_));
        for (Node* current = head_; current != nullptr; current = current->Next) {
            items.push_back(current->Value);
        }
        return items;
    }

    /// نسخة في مصفوفة (للترتيب/العرض) — O(n).
    std::vector<T> ToArray() const { return Traverse(); }

    void Clear() {
        while (head_ != nullptr) {
            Node* next = head_->Next;
            delete head_;
            head_ = next;
        }
        tail_ = nullptr;
        count_ = 0;
    }
};

}  // namespace oust
