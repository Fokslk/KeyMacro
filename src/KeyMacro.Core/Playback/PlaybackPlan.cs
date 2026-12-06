using KeyMacro.Core.Models;
using KeyMacro.Core.Validation;

namespace KeyMacro.Core.Playback;

public sealed record TimedStep(MacroStep Step, TimeSpan Offset);

public sealed class PlaybackPlan
{
    public PlaybackPlan(
        IReadOnlyList<TimedStep> steps,
        TimeSpan passDuration,
        int repeatCount,
        TimeSpan startDelay)
    {
        Steps = steps;
        PassDuration = passDuration;
        RepeatCount = repeatCount;
        StartDelay = startDelay;
    }

    public IReadOnlyList<TimedStep> Steps { get; }

    public TimeSpan PassDuration { get; }

    /// <summary>Zero means infinite repetition.</summary>
    public int RepeatCount { get; }

    public TimeSpan StartDelay { get; }

    public bool IsInfinite => RepeatCount == 0;
}

public static class PlaybackPlanBuilder
{
    public static PlaybackPlan Build(Macro macro)
    {
        ArgumentNullException.ThrowIfNull(macro);
        var issues = MacroValidator.Validate(macro, forPlayback: true);
        if (issues.Count > 0)
        {
            throw new MacroValidationException(issues);
        }

        var steps = new List<TimedStep>(macro.Steps.Count);
        var currentMs = 0.0;
        foreach (var step in macro.Steps)
        {
            if (step is DelayStep delay)
            {
                currentMs += delay.Milliseconds / macro.Speed;
                continue;
            }

            steps.Add(new TimedStep(step, TimeSpan.FromMilliseconds(currentMs)));
        }

        var repeatCount = macro.RepeatMode switch
        {
            RepeatMode.Once => 1,
            RepeatMode.Count => macro.RepeatCount,
            RepeatMode.Infinite => 0,
            _ => 1,
        };

        return new PlaybackPlan(
            steps,
            TimeSpan.FromMilliseconds(currentMs),
            repeatCount,
            TimeSpan.FromMilliseconds(macro.StartDelayMs));
    }
}
