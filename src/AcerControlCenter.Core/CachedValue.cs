namespace AcerControlCenter.Core;

/// <summary>Thread-safe in-memory cache for one value that is expensive to obtain.</summary>
public sealed class CachedValue<T>(Func<T> factory, TimeSpan? lifetime = null, TimeProvider? time = null)
{
    private readonly Lock _lock = new();
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private T _value = default!;
    private DateTimeOffset _expires;
    private bool _hasValue;

    public T Value
    {
        get
        {
            lock (_lock)
            {
                var now = _time.GetUtcNow();
                if (!_hasValue || now >= _expires)
                {
                    _value = factory();
                    _expires = lifetime is { } ttl ? now + ttl : DateTimeOffset.MaxValue;
                    _hasValue = true;
                }

                return _value;
            }
        }
    }

    public void Invalidate()
    {
        lock (_lock) _hasValue = false;
    }
}
