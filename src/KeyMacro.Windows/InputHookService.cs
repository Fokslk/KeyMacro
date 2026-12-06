using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using KeyMacro.Core.Recording;

namespace KeyMacro.Windows;

public sealed class InputHookService : IDisposable
{
    private readonly ManualResetEventSlim _started = new(false);
    private readonly object _gate = new();
    private Thread? _thread;
    private uint _threadId;
    private IntPtr _keyboardHook;
    private IntPtr _mouseHook;
    private NativeMethods.HookProc? _keyboardProc;
    private NativeMethods.HookProc? _mouseProc;
    private Channel<HookEvent>? _events;
    private Task? _dispatchTask;
    private Exception? _startException;
    private volatile bool _running;

    public event Action<KeyboardInputEvent>? KeyboardInput;

    public event Action<MouseInputEvent>? MouseInput;

    public bool IsRunning => _running;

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
            var events = Channel.CreateUnbounded<HookEvent>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false,
            });
            _events = events;
            _dispatchTask = Task.Run(() => DispatchLoopAsync(events.Reader));

            _thread = new Thread(HookThread)
            {
                IsBackground = true,
                Name = "KeyMacro.InputHook",
            };
            _thread.Start();
        }

        if (!_started.Wait(TimeSpan.FromSeconds(5)))
        {
            Stop();
            throw new TimeoutException("The input hook thread did not start.");
        }

        if (_startException is not null)
        {
            Stop();
            throw new InvalidOperationException("Could not install input hooks.", _startException);
        }
    }

    public void Stop()
    {
        Thread? thread;
        uint threadId;
        lock (_gate)
        {
            thread = _thread;
            threadId = _threadId;
            _thread = null;
        }

        if (thread is not null)
        {
            if (threadId != 0)
            {
                NativeMethods.PostThreadMessage(threadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            }

            thread.Join(TimeSpan.FromSeconds(2));
        }

        _running = false;
        _threadId = 0;
        StopDispatcher();
    }

    public void Dispose()
    {
        Stop();
        _started.Dispose();
    }

    private async Task DispatchLoopAsync(ChannelReader<HookEvent> reader)
    {
        try
        {
            while (await reader.WaitToReadAsync().ConfigureAwait(false))
            {
                while (reader.TryRead(out var hookEvent))
                {
                    try
                    {
                        if (hookEvent.IsKeyboard)
                        {
                            KeyboardInput?.Invoke(hookEvent.Keyboard);
                        }
                        else
                        {
                            MouseInput?.Invoke(hookEvent.Mouse);
                        }
                    }
                    catch
                    {
                        // A subscriber must never break the dispatch loop.
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The channel was completed during shutdown.
        }
    }

    private void StopDispatcher()
    {
        var events = Interlocked.Exchange(ref _events, null);
        var task = Interlocked.Exchange(ref _dispatchTask, null);
        events?.Writer.TryComplete();

        if (task is null || task.IsCompleted)
        {
            return;
        }

        try
        {
            task.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // The dispatch loop already handles subscriber failures.
        }
    }

    private void HookThread()
    {
        _threadId = NativeMethods.GetCurrentThreadId();
        try
        {
            _keyboardProc = KeyboardProc;
            _mouseProc = MouseProc;
            var module = NativeMethods.GetModuleHandle(null);

            _keyboardHook = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_KEYBOARD_LL,
                _keyboardProc,
                module,
                0);
            if (_keyboardHook == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not hook the keyboard.");
            }

            _mouseHook = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_MOUSE_LL,
                _mouseProc,
                module,
                0);
            if (_mouseHook == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not hook the mouse.");
            }

            _running = true;
        }
        catch (Exception exception)
        {
            _startException = exception;
            _started.Set();
            CleanupHooks();
            return;
        }

        _started.Set();
        try
        {
            while (NativeMethods.GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
            {
                NativeMethods.TranslateMessage(ref message);
                NativeMethods.DispatchMessage(ref message);
            }
        }
        finally
        {
            _running = false;
            CleanupHooks();
        }
    }

    private IntPtr KeyboardProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                var data = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
                var isDown = (data.flags & NativeMethods.LLKHF_UP) == 0;
                var injected = (data.flags & NativeMethods.LLKHF_INJECTED) != 0;
                var extended = (data.flags & NativeMethods.LLKHF_EXTENDED) != 0;
                var hookEvent = new HookEvent(
                    true,
                    new KeyboardInputEvent(
                        (int)data.vkCode,
                        (int)data.scanCode,
                        extended,
                        isDown,
                        injected,
                        Stopwatch.GetTimestamp()),
                    default);
                _events?.Writer.TryWrite(hookEvent);
            }
            catch
            {
                // The hook must never crash the message loop.
            }
        }

        return NativeMethods.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                var message = (uint)wParam.ToInt64();
                var data = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
                var kind = MapMouseKind(message, data.mouseData);
                if (kind is not null)
                {
                    var injected = (data.flags & NativeMethods.LLMHF_INJECTED) != 0;
                    var delta = kind is MouseInputKind.Wheel or MouseInputKind.HorizontalWheel
                        ? (short)((data.mouseData >> 16) & 0xFFFF)
                        : 0;
                    var hookEvent = new HookEvent(
                        false,
                        default,
                        new MouseInputEvent(
                            kind.Value,
                            data.pt.X,
                            data.pt.Y,
                            delta,
                            injected,
                            Stopwatch.GetTimestamp()));
                    _events?.Writer.TryWrite(hookEvent);
                }
            }
            catch
            {
                // The hook must never crash the message loop.
            }
        }

        return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private static MouseInputKind? MapMouseKind(uint message, uint mouseData)
    {
        var xButton = (mouseData >> 16) & 0xFFFF;
        return message switch
        {
            NativeMethods.WM_MOUSEMOVE => MouseInputKind.Move,
            NativeMethods.WM_LBUTTONDOWN => MouseInputKind.LeftDown,
            NativeMethods.WM_LBUTTONUP => MouseInputKind.LeftUp,
            NativeMethods.WM_RBUTTONDOWN => MouseInputKind.RightDown,
            NativeMethods.WM_RBUTTONUP => MouseInputKind.RightUp,
            NativeMethods.WM_MBUTTONDOWN => MouseInputKind.MiddleDown,
            NativeMethods.WM_MBUTTONUP => MouseInputKind.MiddleUp,
            NativeMethods.WM_XBUTTONDOWN when xButton == NativeMethods.XBUTTON2 => MouseInputKind.X2Down,
            NativeMethods.WM_XBUTTONDOWN => MouseInputKind.X1Down,
            NativeMethods.WM_XBUTTONUP when xButton == NativeMethods.XBUTTON2 => MouseInputKind.X2Up,
            NativeMethods.WM_XBUTTONUP => MouseInputKind.X1Up,
            NativeMethods.WM_MOUSEWHEEL => MouseInputKind.Wheel,
            NativeMethods.WM_MOUSEHWHEEL => MouseInputKind.HorizontalWheel,
            _ => null,
        };
    }

    private void CleanupHooks()
    {
        if (_keyboardHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_keyboardHook);
            _keyboardHook = IntPtr.Zero;
        }

        if (_mouseHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
        }
    }

    private readonly record struct HookEvent(
        bool IsKeyboard,
        KeyboardInputEvent Keyboard,
        MouseInputEvent Mouse);
}
