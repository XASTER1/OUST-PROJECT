#pragma once
// جدول تجزئة بالفصل المتسلسل (Separate Chaining) — ترجمة مباشرة من
// Oust.Api/DataStructures/HashTable.cs
//
// كل خلية عبارة عن قائمة مترابطة، والتصادم بيتحل بإضافة العقدة للقائمة.
// إعادة تجزئة (Rehash) لما معامل التحميل يعدّي 0.75، والحجم الجديد = القديم × 2 + 1.
//
// مستخدم في: كاش الجلسات (توكن ← مستخدم) وكاش كود الطالب ← سجله في المستشار.
//
// التعقيد:
//   Put / TryGet / Remove  متوسط O(1) | أسوأ O(n) لو كل المفاتيح وقعت في نفس الخلية
//   Rehash O(n) · Keys O(n + buckets) · المساحة O(n + buckets)
//
// في الـ C# الـ hash من GetHashCode؛ في C++ من std::hash<K> بنفس القناع 0x7FFFFFFF.

#include <cstddef>
#include <functional>
#include <optional>
#include <stdexcept>
#include <utility>
#include <vector>

#include "singly_linked_list.h"

namespace oust {

template <class K, class V>
class HashTable {
public:
    struct Entry {
        K Key;
        V Value;
        Entry(const K& key, const V& value) : Key(key), Value(value) {}
        Entry(K&& key, V&& value) : Key(std::move(key)), Value(std::move(value)) {}
    };

private:
    static constexpr double LoadFactorLimit = 0.75;

    std::vector<SinglyLinkedList<Entry>> buckets_;
    int count_ = 0;
    int rehashCount_ = 0;

    std::size_t IndexOf(const K& key) const {
        const std::size_t hash = std::hash<K>{}(key) & 0x7FFFFFFF;
        return hash % buckets_.size();
    }

    static bool KeyEquals(const K& left, const K& right) { return std::equal_to<K>{}(left, right); }

public:
    explicit HashTable(int buckets = 101) {
        if (buckets <= 0) throw std::invalid_argument("عدد الخلايا لازم يكون أكبر من صفر.");
        buckets_.resize(static_cast<std::size_t>(buckets));
    }

    int Count() const { return count_; }
    int BucketCount() const { return static_cast<int>(buckets_.size()); }
    double LoadFactor() const { return static_cast<double>(count_) / static_cast<double>(buckets_.size()); }
    int RehashCount() const { return rehashCount_; }

    /// متوسط O(1).
    void Put(const K& key, const V& value) {
        SinglyLinkedList<Entry>& bucket = buckets_[IndexOf(key)];
        if (Entry* existing = bucket.FindPointer([&key](const Entry& entry) { return KeyEquals(entry.Key, key); })) {
            existing->Value = value;
            return;
        }

        bucket.AddFirst(Entry(key, value));
        ++count_;

        if (LoadFactor() > LoadFactorLimit) Rehash();
    }

    /// متوسط O(1).
    std::optional<V> TryGet(const K& key) const {
        const SinglyLinkedList<Entry>& bucket = buckets_[IndexOf(key)];
        const auto entry = bucket.Find([&key](const Entry& candidate) { return KeyEquals(candidate.Key, key); });
        if (!entry) return std::nullopt;
        return entry->Value;
    }

    /// متوسط O(1).
    bool Remove(const K& key) {
        SinglyLinkedList<Entry>& bucket = buckets_[IndexOf(key)];
        if (!bucket.RemoveIf([&key](const Entry& candidate) { return KeyEquals(candidate.Key, key); })) return false;
        --count_;
        return true;
    }

    /// O(n) — بتتنادى لما معامل التحميل يعدّي 0.75 عشان يفضل المتوسط O(1).
    void Rehash() {
        std::vector<SinglyLinkedList<Entry>> oldBuckets = std::move(buckets_);
        buckets_.clear();
        buckets_.resize(oldBuckets.size() * 2 + 1);

        const int previousCount = count_;
        count_ = 0;
        for (const auto& bucket : oldBuckets) {
            for (const Entry& entry : bucket.Traverse()) Put(entry.Key, entry.Value);
        }
        count_ = previousCount;
        ++rehashCount_;
    }

    /// O(n).
    std::vector<K> Keys() const {
        std::vector<K> keys;
        keys.reserve(static_cast<std::size_t>(count_));
        for (const auto& bucket : buckets_) {
            for (const Entry& entry : bucket.Traverse()) keys.push_back(entry.Key);
        }
        return keys;
    }

    /// توزيع العناصر على الخلايا — للتشخيص وفي صفحة القياس. O(buckets).
    std::vector<int> BucketSizes() const {
        std::vector<int> sizes;
        sizes.reserve(buckets_.size());
        for (const auto& bucket : buckets_) sizes.push_back(bucket.Count());
        return sizes;
    }

    void Clear() {
        for (auto& bucket : buckets_) bucket.Clear();
        count_ = 0;
    }
};

}  // namespace oust
