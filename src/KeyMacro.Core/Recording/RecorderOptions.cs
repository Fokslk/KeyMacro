namespace KeyMacro.Core.Recording;

public sealed class RecorderOptions
{
    public bool RecordMouseMovement { get; init; }

    public int MouseMoveThresholdPx { get; init; } = 4;

    public int MaxDelayMs { get; init; } = 10_000;

    public IReadOnlySet<int> IgnoredVirtualKeys { get; init; } = new HashSet<int>();
}
