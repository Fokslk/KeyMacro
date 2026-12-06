using KeyMacro.Core.Models;

namespace KeyMacro.Core.Validation;

public enum MacroValidationError
{
    EmptyName,
    NameTooLong,
    NoSteps,
    NoActionSteps,
    TooManySteps,
    SpeedOutOfRange,
    RepeatCountOutOfRange,
    StartDelayOutOfRange,
    InvalidKey,
    InvalidDelay,
    TextTooLong,
}

public sealed record MacroValidationIssue(MacroValidationError Code, int? Value = null);

public sealed class MacroValidationException : Exception
{
    public MacroValidationException(IReadOnlyList<MacroValidationIssue> issues)
        : base("Macro validation failed.")
    {
        Issues = issues;
    }

    public IReadOnlyList<MacroValidationIssue> Issues { get; }
}

public static class MacroValidator
{
    public const int MaxNameLength = 100;
    public const int MaxSteps = 100_000;
    public const int MaxTextLength = 10_000;
    public const int MaxDelayMs = 3_600_000;
    public const int MinRepeatCount = 1;
    public const int MaxRepeatCount = 9_999;
    public const double MinSpeed = 0.25;
    public const double MaxSpeed = 4.0;

    public static IReadOnlyList<MacroValidationIssue> Validate(Macro macro, bool forPlayback)
    {
        ArgumentNullException.ThrowIfNull(macro);
        var issues = new List<MacroValidationIssue>();

        if (string.IsNullOrWhiteSpace(macro.Name))
        {
            issues.Add(new MacroValidationIssue(MacroValidationError.EmptyName));
        }
        else if (macro.Name.Length > MaxNameLength)
        {
            issues.Add(new MacroValidationIssue(MacroValidationError.NameTooLong, MaxNameLength));
        }

        if (macro.Steps.Count > MaxSteps)
        {
            issues.Add(new MacroValidationIssue(MacroValidationError.TooManySteps, MaxSteps));
        }

        if (macro.Steps.Count == 0)
        {
            issues.Add(new MacroValidationIssue(MacroValidationError.NoSteps));
        }
        else if (forPlayback && macro.Steps.All(step => step is DelayStep))
        {
            issues.Add(new MacroValidationIssue(MacroValidationError.NoActionSteps));
        }

        if (macro.Speed is < MinSpeed or > MaxSpeed)
        {
            issues.Add(new MacroValidationIssue(MacroValidationError.SpeedOutOfRange));
        }

        if (macro.RepeatMode == RepeatMode.Count
            && macro.RepeatCount is < MinRepeatCount or > MaxRepeatCount)
        {
            issues.Add(new MacroValidationIssue(MacroValidationError.RepeatCountOutOfRange, MaxRepeatCount));
        }

        if (macro.StartDelayMs is < 0 or > 60_000)
        {
            issues.Add(new MacroValidationIssue(MacroValidationError.StartDelayOutOfRange, 60_000));
        }

        foreach (var step in macro.Steps)
        {
            switch (step)
            {
                case KeyStep key when key.VirtualKey is < 0 or > 0xFF
                    || key.ScanCode is < 0 or > 0xFFFF
                    || (key.VirtualKey == 0 && key.ScanCode == 0):
                    issues.Add(new MacroValidationIssue(MacroValidationError.InvalidKey));
                    break;
                case DelayStep delay when delay.Milliseconds is < 0 or > MaxDelayMs:
                    issues.Add(new MacroValidationIssue(MacroValidationError.InvalidDelay, MaxDelayMs));
                    break;
                case TextStep text when text.Text is null || text.Text.Length > MaxTextLength:
                    issues.Add(new MacroValidationIssue(MacroValidationError.TextTooLong, MaxTextLength));
                    break;
            }
        }

        return issues;
    }
}
