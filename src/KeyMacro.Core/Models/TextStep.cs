namespace KeyMacro.Core.Models;

public sealed class TextStep : MacroStep
{
    public string Text { get; set; } = string.Empty;

    public override MacroStep Clone() => new TextStep { Text = Text };
}
