#pragma once
// قائمة مترابطة مزدوجة (Doubly Linked List) — ترجمة مباشرة من
// Oust.Api/DataStructures/DoublyLinkedList.cs
//
// في الـ C# موثّقة إنها بتاعة «سجل نشاط الطالب» (بنمشي فيه في الاتجاهين)،
// لكنها فعليًا مش مستخدمة في أي service ولا controller — التوثيق بس اللي بيذكرها.
//
// التعقيد (زي الـ C#):
//   AddFirst / AddLast O(1) · RemoveFirst / RemoveLast O(1)
//   Find / Remove(value) O(n) · Traverse / TraverseBackward O(n) · المساحة O(n)

#include <cstddef>
#include <optional>
#include <utility>
#include <vector>

namespace oust {

template <class T>
class DoublyLinkedList {
private:
    struct Node {
        T Value;
        Node* Previous;
        Node* Next;
        Node(const T& value, Node* previous, Node* next)
            : Value(value), Previous(previous), Next(next) {}
        Node(T&& value, Node* previous, Node* next)
            : Value(std::move(value)), Previous(previous), Next(next) {}
    };

    Node* head_ = nullptr;
    Node* tail_ = nullptr;
    int count_ = 0;

public:
    DoublyLinkedList() = default;

    ~DoublyLinkedList() { Clear(); }

    DoublyLinkedList(const DoublyLinkedList& other) {
        for (const T& value : other.Traverse()) AddLast(value);
    }

    DoublyLinkedList& operator=(const DoublyLinkedList& other) {
        if (this != &other) {
            Clear();
            for (const T& value : other.Traverse()) AddLast(value);
        }
        return *this;
    }

    DoublyLinkedList(DoublyLinkedList&& other) noexcept
        : head_(other.head_), tail_(other.tail_), count_(other.count_) {
        other.head_ = nullptr;
        other.tail_ = nullptr;
        other.count_ = 0;
    }

    DoublyLinkedList& operator=(DoublyLinkedList&& other) noexcept {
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

    /// O(1).
    void AddFirst(const T& value) {
        Node* node = new Node(value, nullptr, head_);
        if (head_ != nullptr) head_->Previous = node;
        head_ = node;
        if (tail_ == nullptr) tail_ = node;
        ++count_;
    }

    /// O(1).
    void AddLast(const T& value) {
        Node* node = new Node(value, tail_, nullptr);
        if (tail_ != nullptr) tail_->Next = node;
        tail_ = node;
        if (head_ == nullptr) head_ = node;
        ++count_;
    }

    /// O(1).
    std::optional<T> RemoveFirst() {
        if (head_ == nullptr) return std::nullopt;
        T value = std::move(head_->Value);
        Node* old = head_;
        head_ = head_->Next;
        if (head_ == nullptr) tail_ = nullptr;
        else head_->Previous = nullptr;
        delete old;
        --count_;
        return value;
    }

    /// O(1).
    std::optional<T> RemoveLast() {
        if (tail_ == nullptr) return std::nullopt;
        T value = std::move(tail_->Value);
        Node* old = tail_;
        tail_ = tail_->Previous;
        if (tail_ == nullptr) head_ = nullptr;
        else tail_->Next = nullptr;
        delete old;
        --count_;
        return value;
    }

    /// O(n).
    bool Remove(const T& value) {
        for (Node* current = head_; current != nullptr; current = current->Next) {
            if (!(current->Value == value)) continue;

            if (current->Previous != nullptr) current->Previous->Next = current->Next;
            else head_ = current->Next;

            if (current->Next != nullptr) current->Next->Previous = current->Previous;
            else tail_ = current->Previous;

            delete current;
            --count_;
            return true;
        }
        return false;
    }

    /// O(n).
    template <class Predicate>
    std::optional<T> Find(Predicate match) const {
        for (Node* current = head_; current != nullptr; current = current->Next) {
            if (match(current->Value)) return current->Value;
        }
        return std::nullopt;
    }

    /// من الأحدث للأقدم — O(n).
    std::vector<T> TraverseBackward() const {
        std::vector<T> items;
        items.reserve(static_cast<std::size_t>(count_));
        for (Node* current = tail_; current != nullptr; current = current->Previous) {
            items.push_back(current->Value);
        }
        return items;
    }

    /// من الأقدم للأحدث — O(n).
    std::vector<T> Traverse() const {
        std::vector<T> items;
        items.reserve(static_cast<std::size_t>(count_));
        for (Node* current = head_; current != nullptr; current = current->Next) {
            items.push_back(current->Value);
        }
        return items;
    }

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
