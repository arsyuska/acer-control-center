namespace AcerControlCenter.App.Services;

/// <summary>Allows one running copy; a second launch brings the first window forward.</summary>
public sealed class SingleInstance : IDisposable
{
    private const string Name = @"Local\AcerControlCenter.v1";

    private readonly EventWaitHandle _signal;
    private readonly RegisteredWaitHandle _registration;

    private SingleInstance(EventWaitHandle signal, Action activate)
    {
        _signal = signal;
        _registration = ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => activate(), null, Timeout.Infinite, false);
    }

    public static SingleInstance? TryAcquire(Action activate)
    {
        var signal = new EventWaitHandle(false, EventResetMode.AutoReset, Name, out var isFirst);
        if (isFirst) return new SingleInstance(signal, activate);

        signal.Set();
        signal.Dispose();
        return null;
    }

    public void Dispose()
    {
        _registration.Unregister(null);
        _signal.Dispose();
    }
}
