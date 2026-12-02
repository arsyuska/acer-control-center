namespace AcerControlCenter.Core;

/// <summary>Fixed-capacity history that overwrites the oldest item. No allocations after construction.</summary>
public sealed class RingBuffer<T>
{
    private readonly T[] _items;
    private int _start;

    public RingBuffer(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _items = new T[capacity];
    }

    public int Capacity => _items.Length;
    public int Count { get; private set; }

    /// <summary>Index 0 is the oldest item.</summary>
    public T this[int index]
    {
        get
        {
            if ((uint)index >= (uint)Count) throw new ArgumentOutOfRangeException(nameof(index));
            return _items[(_start + index) % _items.Length];
        }
    }

    public void Add(T item)
    {
        _items[(_start + Count) % _items.Length] = item;
        if (Count < _items.Length) Count++;
        else _start = (_start + 1) % _items.Length;
    }
}
