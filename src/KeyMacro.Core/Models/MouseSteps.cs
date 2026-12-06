namespace KeyMacro.Core.Models;

public sealed class MouseMoveStep : MacroStep
{
    public int X { get; set; }

    public int Y { get; set; }

    public override MacroStep Clone() => new MouseMoveStep { X = X, Y = Y };
}

public abstract class MouseButtonStep : MacroStep
{
    public MouseButton Button { get; set; }

    public int X { get; set; }

    public int Y { get; set; }
}

public sealed class MouseButtonDownStep : MouseButtonStep
{
    public override MacroStep Clone() => new MouseButtonDownStep
    {
        Button = Button,
        X = X,
        Y = Y,
    };
}

public sealed class MouseButtonUpStep : MouseButtonStep
{
    public override MacroStep Clone() => new MouseButtonUpStep
    {
        Button = Button,
        X = X,
        Y = Y,
    };
}

public sealed class MouseWheelStep : MacroStep
{
    public int Delta { get; set; }

    public int X { get; set; }

    public int Y { get; set; }

    public bool Horizontal { get; set; }

    public override MacroStep Clone() => new MouseWheelStep
    {
        Delta = Delta,
        X = X,
        Y = Y,
        Horizontal = Horizontal,
    };
}
