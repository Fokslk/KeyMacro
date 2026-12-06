namespace KeyMacro.Core.Recording;

public readonly record struct KeyboardInputEvent(
    int VirtualKey,
    int ScanCode,
    bool Extended,
    bool IsDown,
    bool IsInjected,
    long Timestamp);

public enum MouseInputKind
{
    Move,
    LeftDown,
    LeftUp,
    RightDown,
    RightUp,
    MiddleDown,
    MiddleUp,
    X1Down,
    X1Up,
    X2Down,
    X2Up,
    Wheel,
    HorizontalWheel,
}

public readonly record struct MouseInputEvent(
    MouseInputKind Kind,
    int X,
    int Y,
    int Data,
    bool IsInjected,
    long Timestamp);
