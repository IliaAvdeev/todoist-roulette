using System.Threading;

namespace TodoistRoulette.Core;

/// <summary>
/// Enforces that only one instance of the application is active for a given instance name.
/// Backed by a named <see cref="Mutex"/> so the scope is the current Windows session
/// (when the name uses a <c>Local\</c> prefix) without leaking across users.
/// </summary>
public sealed class SingleInstanceGate : IDisposable
{
    private readonly Mutex _mutex;
    private bool _ownsHandle;
    private bool _disposed;

    public SingleInstanceGate(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Instance name must be provided.", nameof(name));
        }

        Name = name;
        _mutex = new Mutex(initiallyOwned: false, name, out _);
    }

    /// <summary>The instance name backing this gate.</summary>
    public string Name { get; }

    /// <summary>True once this gate has successfully acquired ownership (this is the primary instance).</summary>
    public bool IsPrimaryInstance { get; private set; }

    /// <summary>
    /// Attempts to become the single active instance without blocking. Returns <c>true</c> if this process now
    /// owns the instance (primary), or <c>false</c> if another live instance already holds it.
    /// </summary>
    public bool TryAcquire()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (IsPrimaryInstance)
        {
            return true;
        }

        try
        {
            _ownsHandle = _mutex.WaitOne(TimeSpan.Zero, exitContext: false);
        }
        catch (AbandonedMutexException)
        {
            // The previous owner exited without releasing (e.g. crashed). The wait still transfers ownership
            // to us, so treat this process as the new primary instance.
            _ownsHandle = true;
        }

        IsPrimaryInstance = _ownsHandle;
        return _ownsHandle;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_ownsHandle)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Not the owning thread anymore; nothing to release.
            }

            _ownsHandle = false;
            IsPrimaryInstance = false;
        }

        _mutex.Dispose();
    }
}
