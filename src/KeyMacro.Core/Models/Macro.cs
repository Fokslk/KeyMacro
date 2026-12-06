namespace KeyMacro.Core.Models;

public sealed class Macro
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    public HotkeyBinding? Hotkey { get; set; }

    public double Speed { get; set; } = 1.0;

    public RepeatMode RepeatMode { get; set; } = RepeatMode.Once;

    public int RepeatCount { get; set; } = 1;

    public int StartDelayMs { get; set; } = 300;

    public List<MacroStep> Steps { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Macro Clone()
    {
        return new Macro
        {
            Id = Guid.NewGuid(),
            Name = Name,
            Enabled = Enabled,
            Hotkey = null,
            Speed = Speed,
            RepeatMode = RepeatMode,
            RepeatCount = RepeatCount,
            StartDelayMs = StartDelayMs,
            Steps = Steps.Select(step => step.Clone()).ToList(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
    }
}
