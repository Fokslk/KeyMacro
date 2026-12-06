using System.Diagnostics;
using KeyMacro.Core.Models;

namespace KeyMacro.Core.Recording;

public sealed class MacroRecorder
{
    private readonly object _gate = new();
    private readonly List<MacroStep> _steps = [];
    private readonly Dictionary<int, KeyDownStep> _pressedKeys = [];
    private readonly HashSet<MouseButton> _pressedButtons = [];
    private RecorderOptions _options = new();
    private bool _isRecording;
    private bool _hasLastTimestamp;
    private long _lastTimestamp;
    private long _startedTimestamp;
    private int _lastMouseX;
    private int _lastMouseY;
    private bool _hasMousePosition;
    private int _eventCount;

    public bool IsRecording
    {
        get
        {
            lock (_gate)
            {
                return _isRecording;
            }
        }
    }

    public void Start(RecorderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        lock (_gate)
        {
            _options = options;
            _steps.Clear();
            _pressedKeys.Clear();
            _pressedButtons.Clear();
            _hasLastTimestamp = false;
            _lastTimestamp = 0;
            _startedTimestamp = Stopwatch.GetTimestamp();
            _hasMousePosition = false;
            _eventCount = 0;
            _isRecording = true;
        }
    }

    public Macro Stop(string name)
    {
        lock (_gate)
        {
            if (!_isRecording)
            {
                return new Macro { Name = name };
            }

            foreach (var key in _pressedKeys.Values)
            {
                _steps.Add(new KeyUpStep
                {
                    VirtualKey = key.VirtualKey,
                    ScanCode = key.ScanCode,
                    Extended = key.Extended,
                });
            }

            foreach (var button in _pressedButtons)
            {
                _steps.Add(new MouseButtonUpStep
                {
                    Button = button,
                    X = _lastMouseX,
                    Y = _lastMouseY,
                });
            }

            _pressedKeys.Clear();
            _pressedButtons.Clear();
            _isRecording = false;

            var macro = new Macro
            {
                Name = name,
                Steps = [.. _steps],
            };
            _steps.Clear();
            return macro;
        }
    }

    public RecordingSnapshot Snapshot()
    {
        lock (_gate)
        {
            var elapsed = _isRecording
                ? TimeSpan.FromSeconds(
                    (Stopwatch.GetTimestamp() - _startedTimestamp) / (double)Stopwatch.Frequency)
                : TimeSpan.Zero;
            return new RecordingSnapshot(_isRecording, elapsed, _eventCount);
        }
    }

    public void OnKeyboard(KeyboardInputEvent input)
    {
        lock (_gate)
        {
            if (!_isRecording || input.IsInjected || _options.IgnoredVirtualKeys.Contains(input.VirtualKey))
            {
                return;
            }

            if (input.IsDown && _pressedKeys.ContainsKey(input.VirtualKey))
            {
                return;
            }

            AddDelay(input.Timestamp);
            if (input.IsDown)
            {
                var step = new KeyDownStep
                {
                    VirtualKey = input.VirtualKey,
                    ScanCode = input.ScanCode,
                    Extended = input.Extended,
                };
                _steps.Add(step);
                _pressedKeys[input.VirtualKey] = step;
            }
            else
            {
                _steps.Add(new KeyUpStep
                {
                    VirtualKey = input.VirtualKey,
                    ScanCode = input.ScanCode,
                    Extended = input.Extended,
                });
                _pressedKeys.Remove(input.VirtualKey);
            }

            _eventCount++;
        }
    }

    public void OnMouse(MouseInputEvent input)
    {
        lock (_gate)
        {
            if (!_isRecording || input.IsInjected)
            {
                return;
            }

            switch (input.Kind)
            {
                case MouseInputKind.Move:
                    if (!_options.RecordMouseMovement)
                    {
                        return;
                    }

                    if (_hasMousePosition
                        && Math.Abs(input.X - _lastMouseX) < _options.MouseMoveThresholdPx
                        && Math.Abs(input.Y - _lastMouseY) < _options.MouseMoveThresholdPx)
                    {
                        return;
                    }

                    AddDelay(input.Timestamp);
                    _steps.Add(new MouseMoveStep { X = input.X, Y = input.Y });
                    RememberMouse(input.X, input.Y);
                    _eventCount++;
                    break;

                case MouseInputKind.LeftDown:
                    AddButton(input, MouseButton.Left, isDown: true);
                    break;
                case MouseInputKind.LeftUp:
                    AddButton(input, MouseButton.Left, isDown: false);
                    break;
                case MouseInputKind.RightDown:
                    AddButton(input, MouseButton.Right, isDown: true);
                    break;
                case MouseInputKind.RightUp:
                    AddButton(input, MouseButton.Right, isDown: false);
                    break;
                case MouseInputKind.MiddleDown:
                    AddButton(input, MouseButton.Middle, isDown: true);
                    break;
                case MouseInputKind.MiddleUp:
                    AddButton(input, MouseButton.Middle, isDown: false);
                    break;
                case MouseInputKind.X1Down:
                    AddButton(input, MouseButton.X1, isDown: true);
                    break;
                case MouseInputKind.X1Up:
                    AddButton(input, MouseButton.X1, isDown: false);
                    break;
                case MouseInputKind.X2Down:
                    AddButton(input, MouseButton.X2, isDown: true);
                    break;
                case MouseInputKind.X2Up:
                    AddButton(input, MouseButton.X2, isDown: false);
                    break;

                case MouseInputKind.Wheel:
                case MouseInputKind.HorizontalWheel:
                    AddDelay(input.Timestamp);
                    _steps.Add(new MouseWheelStep
                    {
                        Delta = input.Data,
                        X = input.X,
                        Y = input.Y,
                        Horizontal = input.Kind == MouseInputKind.HorizontalWheel,
                    });
                    RememberMouse(input.X, input.Y);
                    _eventCount++;
                    break;
            }
        }
    }

    private void AddButton(MouseInputEvent input, MouseButton button, bool isDown)
    {
        AddDelay(input.Timestamp);
        if (isDown)
        {
            _steps.Add(new MouseButtonDownStep
            {
                Button = button,
                X = input.X,
                Y = input.Y,
            });
            _pressedButtons.Add(button);
        }
        else
        {
            _steps.Add(new MouseButtonUpStep
            {
                Button = button,
                X = input.X,
                Y = input.Y,
            });
            _pressedButtons.Remove(button);
        }

        RememberMouse(input.X, input.Y);
        _eventCount++;
    }

    private void AddDelay(long timestamp)
    {
        if (!_hasLastTimestamp)
        {
            _hasLastTimestamp = true;
            _lastTimestamp = timestamp;
            return;
        }

        var elapsedMs = (timestamp - _lastTimestamp) * 1000.0 / Stopwatch.Frequency;
        _lastTimestamp = timestamp;
        if (elapsedMs < 1)
        {
            return;
        }

        var milliseconds = (int)Math.Min(_options.MaxDelayMs, Math.Round(elapsedMs));
        if (milliseconds <= 0)
        {
            return;
        }

        if (_steps.Count > 0 && _steps[^1] is DelayStep delay)
        {
            delay.Milliseconds = Math.Min(_options.MaxDelayMs, delay.Milliseconds + milliseconds);
            return;
        }

        _steps.Add(new DelayStep { Milliseconds = milliseconds });
    }

    private void RememberMouse(int x, int y)
    {
        _lastMouseX = x;
        _lastMouseY = y;
        _hasMousePosition = true;
    }
}
