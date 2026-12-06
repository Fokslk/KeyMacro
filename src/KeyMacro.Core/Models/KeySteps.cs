namespace KeyMacro.Core.Models;

public abstract class KeyStep : MacroStep
{
    public int VirtualKey { get; set; }

    public int ScanCode { get; set; }

    public bool Extended { get; set; }
}

public sealed class KeyDownStep : KeyStep
{
    public override MacroStep Clone() => new KeyDownStep
    {
        VirtualKey = VirtualKey,
        ScanCode = ScanCode,
        Extended = Extended,
    };
}

public sealed class KeyUpStep : KeyStep
{
    public override MacroStep Clone() => new KeyUpStep
    {
        VirtualKey = VirtualKey,
        ScanCode = ScanCode,
        Extended = Extended,
    };
}
