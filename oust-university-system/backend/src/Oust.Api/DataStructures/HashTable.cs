namespace Oust.Api.DataStructures;

/// <summary>
/// جدول تجزئة (Hash Table) بالفصل المتسلسل (Separate Chaining) —
/// كل خلية في المصفوفة عبارة عن قائمة مترابطة، فالتصادم بيتحل بإضافة العقدة للقائمة.
/// إعادة تجزئة (Rehash) لما معامل التحميل يعدّي 0.75.
///
/// مستخدم في: كاش الجلسات (توكن ← مستخدم) وكاش كود الطالب ← سجله في المستشار.
///
/// التعقيد:
///   Put / TryGet / Remove   متوسط O(1) | أسوأ O(n) لو كل المفاتيح وقعت في نفس الخلية
///   Rehash                  O(n) — نعيد توزيع كل العناصر (بتحصل نادرًا)
///   Keys                    O(n + buckets)
///   المساحة                 O(n + buckets)
/// </summary>
public class HashTable<K, V>
{
    private const double LoadFactorLimit = 0.75;

    private sealed class Entry
    {
        public K Key;
        public V Value;
        public Entry(K key, V value) { Key = key; Value = value; }
    }

    private SinglyLinkedList<Entry>[] _buckets;
    private int _count;

    public HashTable(int buckets = 101)
    {
        if (buckets <= 0) throw new ArgumentOutOfRangeException(nameof(buckets));
        _buckets = new SinglyLinkedList<Entry>[buckets];
        for (var i = 0; i < buckets; i++) _buckets[i] = new SinglyLinkedList<Entry>();
    }

    public int Count => _count;
    public int BucketCount => _buckets.Length;
    public double LoadFactor => (double)_count / _buckets.Length;
    public int RehashCount { get; private set; }

    private int IndexOf(K key)
    {
        var hash = key == null ? 0 : key.GetHashCode() & 0x7FFFFFFF;
        return hash % _buckets.Length;
    }

    /// <summary>متوسط O(1).</summary>
    public void Put(K key, V value)
    {
        var bucket = _buckets[IndexOf(key)];
        var existing = bucket.Find(entry => EqualityComparer<K>.Default.Equals(entry.Key, key));
        if (existing != null)
        {
            existing.Value = value;
            return;
        }

        bucket.AddFirst(new Entry(key, value));
        _count++;

        if (LoadFactor > LoadFactorLimit) Rehash();
    }

    /// <summary>متوسط O(1).</summary>
    public bool TryGet(K key, out V value)
    {
        var entry = _buckets[IndexOf(key)]
            .Find(candidate => EqualityComparer<K>.Default.Equals(candidate.Key, key));
        if (entry == null) { value = default; return false; }
        value = entry.Value;
        return true;
    }

    /// <summary>متوسط O(1).</summary>
    public bool Remove(K key)
    {
        var bucket = _buckets[IndexOf(key)];
        var entry = bucket.Find(candidate => EqualityComparer<K>.Default.Equals(candidate.Key, key));
        if (entry == null) return false;
        bucket.Remove(entry);
        _count--;
        return true;
    }

    /// <summary>O(n) — بتتنادى لما معامل التحميل يعدّي 0.75 عشان نحافظ على O(1) في المتوسط.</summary>
    private void Rehash()
    {
        var oldBuckets = _buckets;
        _buckets = new SinglyLinkedList<Entry>[oldBuckets.Length * 2 + 1];
        for (var i = 0; i < _buckets.Length; i++) _buckets[i] = new SinglyLinkedList<Entry>();

        var previousCount = _count;
        _count = 0;
        foreach (var bucket in oldBuckets)
        {
            foreach (var entry in bucket.Traverse()) Put(entry.Key, entry.Value);
        }
        _count = previousCount;
        RehashCount++;
    }

    /// <summary>O(n).</summary>
    public IEnumerable<K> Keys()
    {
        foreach (var bucket in _buckets)
        {
            foreach (var entry in bucket.Traverse()) yield return entry.Key;
        }
    }

    /// <summary>توزيع العناصر على الخلايا — للتشخيص وفي صفحة القياس. O(buckets).</summary>
    public int[] BucketSizes()
    {
        var sizes = new int[_buckets.Length];
        for (var i = 0; i < _buckets.Length; i++) sizes[i] = _buckets[i].Count;
        return sizes;
    }

    public void Clear()
    {
        for (var i = 0; i < _buckets.Length; i++) _buckets[i].Clear();
        _count = 0;
    }
}
