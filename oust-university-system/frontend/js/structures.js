/* ==========================================================================
   structures.js — نسخة المتصفح من البنيات والخوارزميات اللي في الباك إند
   (backend/src/Oust.Api/DataStructures). بتشتغل لما الـAPI مش متاح،
   والنسخة الأساسية تفضل C#.
   ========================================================================== */
(function (global) {
  'use strict';

  /* ------------------------------ SinglyLinkedList ------------------------------ */
  function SinglyLinkedList() {
    this._head = null;
    this._tail = null;
    this._count = 0;
  }
  SinglyLinkedList.prototype.addFirst = function (value) {          // O(1)
    this._head = { value: value, next: this._head };
    if (!this._tail) this._tail = this._head;
    this._count++;
  };
  SinglyLinkedList.prototype.addLast = function (value) {           // O(1) مع tail
    var node = { value: value, next: null };
    if (!this._tail) { this._head = this._tail = node; }
    else { this._tail.next = node; this._tail = node; }
    this._count++;
  };
  SinglyLinkedList.prototype.removeFirst = function () {            // O(1)
    if (!this._head) return null;
    var value = this._head.value;
    this._head = this._head.next;
    if (!this._head) this._tail = null;
    this._count--;
    return value;
  };
  SinglyLinkedList.prototype.find = function (match) {              // O(n)
    for (var current = this._head; current; current = current.next) {
      if (match(current.value)) return current.value;
    }
    return null;
  };
  Object.defineProperty(SinglyLinkedList.prototype, 'count', { get: function () { return this._count; } });
  SinglyLinkedList.prototype.toArray = function () {                // O(n)
    var out = [];
    for (var current = this._head; current; current = current.next) out.push(current.value);
    return out;
  };

  /* --------------------------------- LinkedStack -------------------------------- */
  function LinkedStack() { this._top = null; this._count = 0; }
  LinkedStack.prototype.push = function (value) { this._top = { value: value, next: this._top }; this._count++; };   // O(1)
  LinkedStack.prototype.pop = function () {                                                                          // O(1)
    if (!this._top) return null;
    var value = this._top.value;
    this._top = this._top.next;
    this._count--;
    return value;
  };
  LinkedStack.prototype.peek = function () { return this._top ? this._top.value : null; };                            // O(1)
  Object.defineProperty(LinkedStack.prototype, 'isEmpty', { get: function () { return this._top === null; } });

  /* -------------------------------- CircularQueue -------------------------------- */
  function CircularQueue(capacity) {
    this._buffer = new Array(capacity);
    this._head = 0;
    this._count = 0;
  }
  CircularQueue.prototype.enqueue = function (value) {              // O(1)
    if (this._count === this._buffer.length) return false;
    this._buffer[(this._head + this._count) % this._buffer.length] = value;
    this._count++;
    return true;
  };
  CircularQueue.prototype.dequeue = function () {                   // O(1)
    if (this._count === 0) return null;
    var value = this._buffer[this._head];
    this._buffer[this._head] = undefined;
    this._head = (this._head + 1) % this._buffer.length;
    this._count--;
    return value;
  };
  CircularQueue.prototype.front = function () { return this._count ? this._buffer[this._head] : null; };
  Object.defineProperty(CircularQueue.prototype, 'isFull', { get: function () { return this._count === this._buffer.length; } });
  Object.defineProperty(CircularQueue.prototype, 'size', { get: function () { return this._count; } });

  /* ---------------------------------- HashTable --------------------------------- */
  function HashTable(buckets) {
    this._buckets = new Array(buckets || 101);
    for (var i = 0; i < this._buckets.length; i++) this._buckets[i] = new SinglyLinkedList();
    this._count = 0;
    this._rehashCount = 0;
  }
  HashTable.prototype._hash = function (key) {
    var hash = 0, text = String(key);
    for (var i = 0; i < text.length; i++) hash = (hash * 31 + text.charCodeAt(i)) | 0;
    return Math.abs(hash) % this._buckets.length;
  };
  HashTable.prototype.put = function (key, value) {                 // متوسط O(1)
    var bucket = this._buckets[this._hash(key)];
    var existing = bucket.find(function (entry) { return entry.key === key; });
    if (existing) { existing.value = value; return; }
    bucket.addFirst({ key: key, value: value });
    this._count++;
    if (this._count / this._buckets.length > 0.75) this._rehash();  // O(n) نادرة
  };
  HashTable.prototype.get = function (key) {                        // متوسط O(1)
    var bucket = this._buckets[this._hash(key)];
    var existing = bucket.find(function (entry) { return entry.key === key; });
    return existing ? existing.value : undefined;
  };
  HashTable.prototype._rehash = function () {
    var old = this._buckets;
    this._buckets = new Array(old.length * 2 + 1);
    for (var i = 0; i < this._buckets.length; i++) this._buckets[i] = new SinglyLinkedList();
    var previous = this._count;
    this._count = 0;
    for (var b = 0; b < old.length; b++) {
      var entries = old[b].toArray();
      for (var e = 0; e < entries.length; e++) this.put(entries[e].key, entries[e].value);
    }
    this._count = previous;
    this._rehashCount++;
  };
  Object.defineProperty(HashTable.prototype, 'count', { get: function () { return this._count; } });
  Object.defineProperty(HashTable.prototype, 'bucketCount', { get: function () { return this._buckets.length; } });
  Object.defineProperty(HashTable.prototype, 'loadFactor', { get: function () { return this._count / this._buckets.length; } });
  Object.defineProperty(HashTable.prototype, 'rehashCount', { get: function () { return this._rehashCount; } });

  /* ------------------------------- BinarySearchTree ------------------------------ */
  function BinarySearchTree() { this._root = null; this._count = 0; }
  BinarySearchTree.prototype.insert = function (key, value) {       // متوسط O(log n)
    var node = { key: key, value: value, left: null, right: null };
    if (!this._root) { this._root = node; this._count = 1; return; }
    var current = this._root;
    while (true) {
      if (key === current.key) { current.value = value; return; }
      if (key < current.key) {
        if (!current.left) { current.left = node; this._count++; return; }
        current = current.left;
      } else {
        if (!current.right) { current.right = node; this._count++; return; }
        current = current.right;
      }
    }
  };
  BinarySearchTree.prototype.get = function (key) {                 // متوسط O(log n)
    var current = this._root;
    while (current) {
      if (key === current.key) return current.value;
      current = key < current.key ? current.left : current.right;
    }
    return undefined;
  };
  BinarySearchTree.prototype.inOrder = function () {                // O(n) ومرتّب
    var out = [], stack = [], current = this._root;
    while (current || stack.length) {
      while (current) { stack.push(current); current = current.left; }
      current = stack.pop();
      out.push({ key: current.key, value: current.value });
      current = current.right;
    }
    return out;
  };
  Object.defineProperty(BinarySearchTree.prototype, 'count', { get: function () { return this._count; } });

  /* ------------------------------- SearchAlgorithms ------------------------------ */
  function linearSearch(items, match) {                             // O(n)
    var comparisons = 0;
    for (var i = 0; i < items.length; i++) {
      comparisons++;
      if (match(items[i])) return { index: i, comparisons: comparisons };
    }
    return { index: -1, comparisons: comparisons };
  }

  function binarySearch(sortedItems, target, keyOf) {               // O(log n)
    var comparisons = 0, low = 0, high = sortedItems.length - 1;
    var key = keyOf || function (x) { return x; };
    while (low <= high) {
      var middle = low + ((high - low) >> 1);
      comparisons++;
      var value = key(sortedItems[middle]);
      if (value === target) return { index: middle, comparisons: comparisons };
      if (value < target) low = middle + 1;
      else high = middle - 1;
    }
    return { index: -1, comparisons: comparisons };
  }

  /* -------------------------------- SortAlgorithms ------------------------------- */
  function bubbleSort(items, compare) {                             // O(n²)
    var comparisons = 0, swaps = 0;
    var start = performance.now();
    var swapped = true;
    for (var i = 0; i < items.length - 1 && swapped; i++) {
      swapped = false;
      for (var j = 0; j < items.length - 1 - i; j++) {
        comparisons++;
        if (compare(items[j], items[j + 1]) > 0) {
          var temp = items[j]; items[j] = items[j + 1]; items[j + 1] = temp;
          swaps++;
          swapped = true;
        }
      }
    }
    return { algorithm: 'BubbleSort', n: items.length, comparisons: comparisons, swaps: swaps, elapsedMs: performance.now() - start };
  }

  function mergeSort(items, compare) {                              // O(n log n)
    var comparisons = 0, writes = 0;
    var start = performance.now();

    function sort(array) {
      if (array.length <= 1) return array;
      var middle = array.length >> 1;
      var left = sort(array.slice(0, middle));
      var right = sort(array.slice(middle));
      var merged = [], i = 0, j = 0;
      while (i < left.length && j < right.length) {
        comparisons++;
        if (compare(left[i], right[j]) <= 0) merged.push(left[i++]);
        else merged.push(right[j++]);
      }
      while (i < left.length) merged.push(left[i++]);
      while (j < right.length) merged.push(right[j++]);
      writes += merged.length;
      return merged;
    }

    var result = sort(items.slice());
    for (var k = 0; k < items.length; k++) items[k] = result[k];
    return { algorithm: 'MergeSort', n: items.length, comparisons: comparisons, swaps: writes, elapsedMs: performance.now() - start };
  }

  function quickSort(items, compare) {                              // متوسط O(n log n)
    var comparisons = 0, swaps = 0;
    var start = performance.now();

    function partition(low, high) {
      var pivot = items[high], smaller = low - 1;
      for (var i = low; i < high; i++) {
        comparisons++;
        if (compare(items[i], pivot) <= 0) {
          smaller++;
          var temp = items[smaller]; items[smaller] = items[i]; items[i] = temp;
          swaps++;
        }
      }
      var temp2 = items[smaller + 1]; items[smaller + 1] = items[high]; items[high] = temp2;
      swaps++;
      return smaller + 1;
    }

    function sort(low, high) {
      if (low >= high) return;
      var pivotIndex = partition(low, high);
      sort(low, pivotIndex - 1);
      sort(pivotIndex + 1, high);
    }

    sort(0, items.length - 1);
    return { algorithm: 'QuickSort', n: items.length, comparisons: comparisons, swaps: swaps, elapsedMs: performance.now() - start };
  }

  /* ------------------------------- تجارب القياس ------------------------------- */
  function runSearch(records) {
    var codes = records.map(function (r) { return r.code; }).sort();
    var target = codes[codes.length - 1];        // أسوأ حالة للبحث الخطي

    var t0 = performance.now();
    var linear = linearSearch(codes, function (c) { return c === target; });
    var linearMs = performance.now() - t0;

    t0 = performance.now();
    var binary = binarySearch(codes, target);
    var binaryMs = performance.now() - t0;

    t0 = performance.now();
    var table = new HashTable(Math.max(101, Math.floor(codes.length / 2)));
    for (var i = 0; i < codes.length; i++) table.put(codes[i], i);
    var buildMs = performance.now() - t0;

    t0 = performance.now();
    var hashed = table.get(target);
    var hashMs = performance.now() - t0;

    return {
      source: 'browser',
      n: codes.length,
      target: target,
      results: [
        { algorithm: 'Linear Search', complexity: 'O(n)', comparisons: linear.comparisons, elapsedMs: linearMs, index: linear.index },
        { algorithm: 'Binary Search', complexity: 'O(log n)', comparisons: binary.comparisons, elapsedMs: binaryMs, index: binary.index },
        { algorithm: 'Hash Table (Get)', complexity: 'O(1) متوسط', comparisons: 1, elapsedMs: hashMs, index: hashed === undefined ? -1 : hashed }
      ],
      hashTable: {
        buckets: table.bucketCount, count: table.count,
        loadFactor: table.loadFactor, rehashCount: table.rehashCount, buildMs: buildMs
      }
    };
  }

  function runInsert(count) {
    count = count || 1000;

    var t0 = performance.now();
    var list = [];
    for (var i = 0; i < count; i++) list.splice(list.length >> 1, 0, i);   // إزاحة عناصر = O(n)
    var arrayMs = performance.now() - t0;

    t0 = performance.now();
    var linked = new SinglyLinkedList();
    for (var j = 0; j < count; j++) linked.addFirst(j);                    // O(1)
    var linkedMs = performance.now() - t0;

    return {
      source: 'browser',
      n: count,
      results: [
        { structure: 'Array — إدخال في المنتصف (splice)', complexity: 'O(n) لكل إدخال', elapsedMs: arrayMs, operations: count },
        { structure: 'SinglyLinkedList — AddFirst', complexity: 'O(1) لكل إدخال', elapsedMs: linkedMs, operations: count }
      ],
      speedup: linkedMs > 0 ? arrayMs / linkedMs : 0
    };
  }

  function runSort(records) {
    var values = records.map(function (r) { return r.gpa; });
    var compare = function (a, b) { return a - b; };

    var bubble = bubbleSort(values.slice(), compare);
    var merge = mergeSort(values.slice(), compare);
    var quick = quickSort(values.slice(), compare);

    return { source: 'browser', n: values.length, results: [bubble, merge, quick] };
  }

  global.Structures = {
    SinglyLinkedList: SinglyLinkedList,
    LinkedStack: LinkedStack,
    CircularQueue: CircularQueue,
    HashTable: HashTable,
    BinarySearchTree: BinarySearchTree,
    linearSearch: linearSearch,
    binarySearch: binarySearch,
    bubbleSort: bubbleSort,
    mergeSort: mergeSort,
    quickSort: quickSort,
    runSearch: runSearch,
    runInsert: runInsert,
    runSort: runSort
  };
})(window);
