namespace KeyMacro.Infrastructure;

public sealed class SingleInstanceGuard : IDisposable
{
    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showEvent;
    private readonly Thread? _listener;
    private readonly bool _ownsMutex;
    private volatile bool _disposed;

    public SingleInstanceGuard(string instanceName = "KeyMacro")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceName);
        _mutex = new Mutex(
            initiallyOwned: true,
            instanceName + ".SingleInstance",
            out var createdNew);
        _ownsMutex = createdNew;

        _showEvent = new EventWaitHandle(
            initialState: false,
            EventResetMode.AutoReset,
            instanceName + ".ShowWindow");

        if (!_ownsMutex)
        {
            _showEvent.Set();
            return;
        }

        _listener = new Thread(Listen)
        {
            IsBackground = true,
            Name = "KeyMacro.SingleInstance",
        };
        _listener.Start();
    }

    public bool IsFirstInstance => _ownsMutex;

    public event EventHandler? ShowRequested;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _showEvent.Set();
        }
        catch (ObjectDisposedException)
        {
        }

        if (_ownsMutex)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // The mutex may have been abandoned; nothing else to release.
            }
        }

        _showEvent.Dispose();
        _mutex.Dispose();
    }

    private void Listen()
    {
        while (!_disposed)
        {
            _showEvent.WaitOne();
            if (_disposed)
            {
                return;
            }

            ShowRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
