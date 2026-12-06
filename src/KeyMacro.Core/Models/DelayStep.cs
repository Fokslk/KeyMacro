namespace KeyMacro.Core.Models;

public sealed class DelayStep : MacroStep
{
    public int Milliseconds { get; set; }

    public override MacroStep Clone() => new DelayStep { Milliseconds = Milliseconds };
}
