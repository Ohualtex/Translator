using System.Security.Principal;

namespace Translator;

internal sealed class SingleInstanceGuard : IDisposable
{
    private readonly Mutex mutex;
    private bool disposed;

    private SingleInstanceGuard(Mutex mutex) => this.mutex = mutex;

    internal static SingleInstanceGuard? TryAcquireForCurrentUser()
    {
        using var identity = WindowsIdentity.GetCurrent();
        string? sid = identity.User?.Value;
        string name = sid is null ? @"Local\Ohualtex.Translator" : $@"Global\Ohualtex.Translator.{sid}";
        return TryAcquire(name);
    }

    internal static SingleInstanceGuard? TryAcquire(string name)
    {
        var mutex = new Mutex(initiallyOwned: false, name);
        try
        {
            try
            {
                if (mutex.WaitOne(0)) return new SingleInstanceGuard(mutex);
            }
            catch (AbandonedMutexException)
            {
                // Windows transfers ownership when the previous process terminates unexpectedly.
                return new SingleInstanceGuard(mutex);
            }
        }
        catch
        {
            mutex.Dispose();
            throw;
        }

        mutex.Dispose();
        return null;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        try { mutex.ReleaseMutex(); }
        finally { mutex.Dispose(); }
    }
}
