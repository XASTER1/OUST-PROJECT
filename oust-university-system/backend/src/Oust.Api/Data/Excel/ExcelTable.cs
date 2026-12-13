namespace Oust.Api.Data.Excel;

/// <summary>عمود واحد في شيت: اسم الهيدر + قراءة/كتابة القيمة كنص.</summary>
public sealed class SheetColumn<T>
{
    public SheetColumn(string header, Func<T, string> get, Action<T, string> set)
    {
        Header = header;
        Get = get;
        Set = set;
    }

    public string Header { get; }
    public Func<T, string> Get { get; }
    public Action<T, string> Set { get; }
}

/// <summary>وصف شيت واحد: اسمه، اسم الـExcel Table جواه، وعمود المفتاح الأساسي.</summary>
public sealed class SheetSpec<T> where T : class, new()
{
    public SheetSpec(string sheet, string table, string keyHeader, Func<T, int> getId, Action<T, int> setId)
    {
        Sheet = sheet;
        Table = table;
        KeyHeader = keyHeader;
        GetId = getId;
        SetId = setId;
    }

    public string Sheet { get; }
    public string Table { get; }
    public string KeyHeader { get; }
    public Func<T, int> GetId { get; }
    public Action<T, int> SetId { get; }
    public List<SheetColumn<T>> Columns { get; } = new();

    public SheetSpec<T> Col(string header, Func<T, string> get, Action<T, string> set)
    {
        Columns.Add(new SheetColumn<T>(header, get, set));
        return this;
    }
}

/// <summary>
/// جدول في الذاكرة مربوط بشيت Excel. بيدعم نفس العمليات اللي الكود كان بيعملها على DbSet
/// (Add / Remove / ToList / Where …) وبيسجّل الصفوف الجديدة والمحذوفة عشان تتكتب في الشيت.
/// </summary>
public sealed class ExcelTable<T> : IEnumerable<T> where T : class, new()
{
    private readonly object _sync = new();
    private readonly List<T> _items = new();
    private readonly HashSet<T> _added = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<T> _removed = new(ReferenceEqualityComparer.Instance);
    private int _nextId = 1;

    public ExcelTable(SheetSpec<T> spec) => Spec = spec;

    public SheetSpec<T> Spec { get; }

    /// <summary>بتتنادى لما صف جديد يتضاف، عشان الربط بالكيانات الموجودة يحصل على طول.</summary>
    public Action<T> OnAdded { get; set; }
    public IReadOnlyList<T> Items => _items;
    public bool IsDirty { get; private set; }

    public void Load(IEnumerable<T> rows)
    {
        lock (_sync)
        {
            _items.Clear();
            _added.Clear();
            _removed.Clear();
            _items.AddRange(rows);
            _nextId = _items.Count == 0 ? 1 : _items.Max(Spec.GetId) + 1;
            IsDirty = false;
        }
    }

    /// <summary>نسخة من الصفوف الحالية — الحفظ بيلف عليها من غير ما يتأثر بإضافة متزامنة.</summary>
    public List<T> Snapshot()
    {
        lock (_sync) return _items.ToList();
    }

    public int NextId() => _nextId++;

    public void Add(T item)
    {
        if (item == null) return;
        lock (_sync)
        {
            if (Spec.GetId(item) <= 0) Spec.SetId(item, NextId());
            _items.Add(item);
            _added.Add(item);
            IsDirty = true;
        }
        OnAdded?.Invoke(item);
    }

    public void AddRange(IEnumerable<T> items)
    {
        foreach (var item in items) Add(item);
    }

    public void Remove(T item)
    {
        if (item == null) return;
        lock (_sync)
        {
            if (!_items.Remove(item)) return;
            _removed.Add(item);
            _added.Remove(item);
            IsDirty = true;
        }
    }

    public void RemoveRange(IEnumerable<T> items)
    {
        foreach (var item in items.ToList()) Remove(item);
    }

    /// <summary>مفيش تتبع تغييرات لكل خاصية — المقارنة بتحصل مع آخر حفظ (snapshot) وده اللي يكتب سجل Data.</summary>
    public void Update(T item) => IsDirty = true;

    public void MarkSaved()
    {
        _added.Clear();
        _removed.Clear();
        IsDirty = false;
    }

    public IReadOnlyCollection<T> PendingDeletes => _removed;

    public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
}
