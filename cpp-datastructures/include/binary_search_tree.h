#pragma once
// شجرة بحث ثنائية (BST) بمفتاح قابل للمقارنة وقيمة — ترجمة مباشرة من
// Oust.Api/DataStructures/BinarySearchTree.cs
//
// مستخدمة في: كتالوج المقررات مرتّب بكود المقرر — الـ InOrder بيطلعهم مرتّبين
// بدون أي Sort إضافي.
//
// التعقيد (h = ارتفاع الشجرة):
//   Insert / TryGet  متوسط O(log n) | أسوأ O(n) لو دخلت مرتّبة فبقت قائمة
//   InOrder O(n) · Min / Max O(h) · Height O(n) · المساحة O(n)
//
// في الـ C# المفتاح مقيّد بـ IComparable<TKey>؛ في C++ المقابل هو operator<
// (std::less). لو المفتاح مش بيدعم < مش هيترجم — وده نفس معنى القيد في C#.

#include <cstddef>
#include <optional>
#include <utility>
#include <vector>

namespace oust {

template <class TKey, class TValue>
class BinarySearchTree {
private:
    struct Node {
        TKey Key;
        TValue Value;
        Node* Left = nullptr;
        Node* Right = nullptr;
        Node(const TKey& key, const TValue& value) : Key(key), Value(value) {}
    };

    Node* root_ = nullptr;
    int count_ = 0;

    static void Destroy(Node* node) {
        if (node == nullptr) return;
        Destroy(node->Left);
        Destroy(node->Right);
        delete node;
    }

    static int HeightOf(Node* node) {
        if (node == nullptr) return 0;
        const int left = HeightOf(node->Left);
        const int right = HeightOf(node->Right);
        return 1 + (left > right ? left : right);
    }

public:
    BinarySearchTree() = default;

    ~BinarySearchTree() { Destroy(root_); }

    // الشجرة تملك عقدها، فنسخها بالمرجع كان هيبقى حذف مزدوج — ممنوع زي أي شجرة بمؤشرات.
    BinarySearchTree(const BinarySearchTree&) = delete;
    BinarySearchTree& operator=(const BinarySearchTree&) = delete;

    int Count() const { return count_; }
    bool IsEmpty() const { return root_ == nullptr; }

    /// متوسط O(log n)، أسوأ O(n).
    void Insert(const TKey& key, const TValue& value) {
        if (root_ == nullptr) {
            root_ = new Node(key, value);
            count_ = 1;
            return;
        }

        Node* current = root_;
        while (true) {
            if (!(key < current->Key) && !(current->Key < key)) {
                current->Value = value;  // تحديث القيمة لنفس المفتاح
                return;
            }
            if (key < current->Key) {
                if (current->Left == nullptr) {
                    current->Left = new Node(key, value);
                    ++count_;
                    return;
                }
                current = current->Left;
            } else {
                if (current->Right == nullptr) {
                    current->Right = new Node(key, value);
                    ++count_;
                    return;
                }
                current = current->Right;
            }
        }
    }

    /// متوسط O(log n)، أسوأ O(n).
    std::optional<TValue> TryGet(const TKey& key) const {
        Node* current = root_;
        while (current != nullptr) {
            if (!(key < current->Key) && !(current->Key < key)) return current->Value;
            current = key < current->Key ? current->Left : current->Right;
        }
        return std::nullopt;
    }

    /// المرور في الترتيب: يسار ← الجذر ← يمين = مرتّب تصاعديًا. O(n).
    std::vector<std::pair<TKey, TValue>> InOrder() const {
        std::vector<std::pair<TKey, TValue>> items;
        items.reserve(static_cast<std::size_t>(count_));

        std::vector<Node*> stack;
        Node* current = root_;
        while (current != nullptr || !stack.empty()) {
            while (current != nullptr) {
                stack.push_back(current);
                current = current->Left;
            }
            current = stack.back();
            stack.pop_back();
            items.emplace_back(current->Key, current->Value);
            current = current->Right;
        }
        return items;
    }

    /// O(h).
    std::optional<TKey> TryMin() const {
        if (root_ == nullptr) return std::nullopt;
        Node* current = root_;
        while (current->Left != nullptr) current = current->Left;
        return current->Key;
    }

    /// O(h).
    std::optional<TKey> TryMax() const {
        if (root_ == nullptr) return std::nullopt;
        Node* current = root_;
        while (current->Right != nullptr) current = current->Right;
        return current->Key;
    }

    /// O(n).
    int Height() const { return HeightOf(root_); }

    void Clear() {
        Destroy(root_);
        root_ = nullptr;
        count_ = 0;
    }
};

}  // namespace oust
