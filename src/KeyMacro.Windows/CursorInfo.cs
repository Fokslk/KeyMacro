namespace KeyMacro.Windows;

public static class CursorInfo
{
    public static (int X, int Y) GetPosition()
    {
        return NativeMethods.GetCursorPos(out var point)
            ? (point.X, point.Y)
            : (0, 0);
    }
}
