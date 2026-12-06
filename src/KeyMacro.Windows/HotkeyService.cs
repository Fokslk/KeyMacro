using System.Collections.Concurrent;
using System.ComponentModel;
using System.Runtime.InteropServices;
using KeyMacro.Core.Models;

namespace KeyMacro.Windows;

public sealed record HotkeyRegistrationResult(bool Success, int ErrorCode, string? Message)
{
    public static HotkeyRegistrationResult Ok() => new(true, 0, null);

    public static HotkeyRegistrationResult Fail(int errorCode, string? message) =>
        new(false, errorCode, message);
}

public sealed class HotkeyService : IDisposable
{
    private const uint InvokeMessage = 0x8001;

    private readonly ManualResetEventSlim _started = new(false);
    private readonly object _gate = new();
    private readonly ConcurrentQueue<PendingCall> _calls = new();
    private readonly HashSet<int> _registered = [];
    private Thread? _thread;
    private uint _threadId;
    private IntPtr _window;
    private NativeMethods.WndProc? _wndProc;
    private Exception? _startException;
    private volatile bool _running;
    private readonly string _className = "KeyMacro.Hotkeys." + Guid.NewGuid().ToString("N");

    public event Action<int>? HotkeyPressed;

    public void Start()
    {
        lock (_gate)
        {
            if (_running)
            {
                return;
            }

            _started.Reset();
            _startException = null;
            _thread = new Thread(HotkeyThread)
            {
                IsBackground = true,
                Name = "KeyMacro.Hotkeys",
            };
            _thread.Start();
        }

        if (!_started.Wait(TimeSpan.FromSeconds(5)))
        {
            throw new TimeoutException("The hotkey thread did not start.");
        }

        if (_startException is not null)
        {
            throw new InvalidOperationException("Could not create the hotkey window.", _startException);
        }
    }

    public HotkeyRegistrationResult Register(int id, HotkeyBinding binding)
    {
        if (binding.IsEmpty || binding.VirtualKey is < 1 or > 0xFF)
        {
            return HotkeyRegistrationResult.Fail(0, "Empty hotkey.");
        }

        try
        {
            return Invoke(() =>
            {
                // RegisterHotKey only works on the thread that owns the message window.
                if (_window == IntPtr.Zero)
                {
                    return HotkeyRegistrationResult.Fail(0, "The hotkey service is not running.");
                }

                NativeMethods.UnregisterHotKey(_window, id);
                _registered.Remove(id);

                var modifiers = (uint)binding.Modifiers | NativeMethods.MOD_NOREPEAT;
                if (!NativeMethods.RegisterHotKey(_window, id, modifiers, (uint)binding.VirtualKey))
                {
                    var error = Marshal.GetLastWin32Error();
                    return HotkeyRegistrationResult.Fail(error, new Win32Exception(error).Message);
                }

                _registered.Add(id);
                return HotkeyRegistrationResult.Ok();
            });
        }
        catch (Exception exception)
        {
            return HotkeyRegistrationResult.Fail(0, exception.Message);
        }
    }

    public void Unregister(int id)
    {
        try
        {
            Invoke(() =>
            {
                if (_window != IntPtr.Zero)
                {
                    NativeMethods.UnregisterHotKey(_window, id);
                }

                _registered.Remove(id);
                return true;
            });
        }
        catch (Exception exception) when (exception is InvalidOperationException or TimeoutException)
        {
            // The hotkey thread is already gone; the OS has released its hotkeys.
        }
    }

    public void UnregisterAll()
    {
        try
        {
            Invoke(() =>
            {
                if (_window == IntPtr.Zero)
                {
                    _registered.Clear();
                    return true;
                }

                foreach (var id in _registered)
                {
                    NativeMethods.UnregisterHotKey(_window, id);
                }

                _registered.Clear();
                return true;
            });
        }
        catch (Exception exception) when (exception is InvalidOperationException or TimeoutException)
        {
            // The hotkey thread is already gone; the OS has released its hotkeys.
        }
    }

    public void Stop()
    {
        Thread? thread;
        lock (_gate)
        {
            thread = _thread;
            _thread = null;
        }

        if (thread is null)
        {
            return;
        }

        if (_threadId != 0)
        {
            NativeMethods.PostThreadMessage(_threadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        }

        thread.Join(TimeSpan.FromSeconds(2));
        _running = false;
    }

    public void Dispose()
    {
        Stop();
        _started.Dispose();
    }

    private void HotkeyThread()
    {
        _threadId = NativeMethods.GetCurrentThreadId();
        var hInstance = NativeMethods.GetModuleHandle(null);
        try
        {
            _wndProc = WindowProc;
            var windowClass = new NativeMethods.WNDCLASSEX
            {
                cbSize = (uint)Marshal.SizeOf<NativeMethods.WNDCLASSEX>(),
                lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
                hInstance = hInstance,
                lpszClassName = _className,
            };

            if (NativeMethods.RegisterClassEx(ref windowClass) == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not register the hotkey window class.");
            }

            _window = NativeMethods.CreateWindowEx(
                0,
                _className,
                string.Empty,
                0,
                0,
                0,
                0,
                0,
                NativeMethods.HWND_MESSAGE,
                IntPtr.Zero,
                hInstance,
                IntPtr.Zero);
            if (_window == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not create the hotkey window.");
            }

            _running = true;
        }
        catch (Exception exception)
        {
            _startException = exception;
            _started.Set();
            CleanupWindow(hInstance);
            return;
        }

        _started.Set();
        try
        {
            while (NativeMethods.GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
            {
                if (message.message == InvokeMessage)
                {
                    DrainPendingCalls();
                    continue;
                }

                NativeMethods.TranslateMessage(ref message);
                NativeMethods.DispatchMessage(ref message);
            }
        }
        finally
        {
            _running = false;
            CleanupWindow(hInstance);
        }
    }

    private T Invoke<T>(Func<T> action)
    {
        var thread = _thread;
        if (thread is null || !thread.IsAlive || Thread.CurrentThread == thread)
        {
            return action();
        }

        var call = new PendingCall<T>(action);
        _calls.Enqueue(call);
        if (!NativeMethods.PostThreadMessage(_threadId, InvokeMessage, IntPtr.Zero, IntPtr.Zero))
        {
            throw new InvalidOperationException("Could not reach the hotkey thread.");
        }

        if (!call.Done.Wait(TimeSpan.FromSeconds(5)))
        {
            throw new TimeoutException("The hotkey thread did not respond.");
        }

        if (call.Error is not null)
        {
            throw new InvalidOperationException("The hotkey thread failed.", call.Error);
        }

        return call.Result;
    }

    private void DrainPendingCalls()
    {
        while (_calls.TryDequeue(out var call))
        {
            call.Execute();
        }
    }

    private IntPtr WindowProc(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == NativeMethods.WM_HOTKEY)
        {
            try
            {
                HotkeyPressed?.Invoke((int)wParam.ToInt64());
            }
            catch
            {
                // Never let a subscriber break the message loop.
            }

            return IntPtr.Zero;
        }

        if (message == NativeMethods.WM_DESTROY)
        {
            NativeMethods.PostQuitMessage(0);
            return IntPtr.Zero;
        }

        return NativeMethods.DefWindowProc(hWnd, message, wParam, lParam);
    }

    private void CleanupWindow(IntPtr hInstance)
    {
        UnregisterAll();
        if (_window != IntPtr.Zero)
        {
            NativeMethods.DestroyWindow(_window);
            _window = IntPtr.Zero;
        }

        NativeMethods.UnregisterClass(_className, hInstance);
    }

    private abstract class PendingCall
    {
        public ManualResetEventSlim Done { get; } = new(false);

        public Exception? Error { get; protected set; }

        public abstract void Execute();
    }

    private sealed class PendingCall<T> : PendingCall
    {
        private readonly Func<T> _action;

        public PendingCall(Func<T> action) => _action = action;

        public T Result { get; private set; } = default!;

        public override void Execute()
        {
            try
            {
                Result = _action();
            }
            catch (Exception exception)
            {
                Error = exception;
            }
            finally
            {
                Done.Set();
            }
        }
    }
}
