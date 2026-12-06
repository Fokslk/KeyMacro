namespace KeyMacro.Core.Models;

public sealed class MacroLibrary
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public List<Macro> Macros { get; set; } = [];
}
