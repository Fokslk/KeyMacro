using KeyMacro.Core.Models;
using KeyMacro.Core.Playback;
using KeyMacro.Core.Validation;

namespace KeyMacro.Core.Tests;

public sealed class PlaybackPlanTests
{
    [Fact]
    public void ScalesDelaysAndComputesPassDuration()
    {
        var macro = new Macro
        {
            Name = "test",
            Speed = 2.0,
            Steps =
            [
                new KeyDownStep { VirtualKey = 65, ScanCode = 30 },
                new DelayStep { Milliseconds = 100 },
                new KeyUpStep { VirtualKey = 65, ScanCode = 30 },
                new DelayStep { Milliseconds = 50 },
            ],
        };

        var plan = PlaybackPlanBuilder.Build(macro);

        Assert.Equal(2, plan.Steps.Count);
        Assert.Equal(TimeSpan.Zero, plan.Steps[0].Offset);
        Assert.Equal(TimeSpan.FromMilliseconds(50), plan.Steps[1].Offset);
        Assert.Equal(TimeSpan.FromMilliseconds(75), plan.PassDuration);
        Assert.Equal(1, plan.RepeatCount);
    }

    [Theory]
    [InlineData(RepeatMode.Once, 1, 1)]
    [InlineData(RepeatMode.Count, 5, 5)]
    [InlineData(RepeatMode.Infinite, 1, 0)]
    public void MapsRepeatMode(RepeatMode mode, int count, int expected)
    {
        var macro = new Macro
        {
            Name = "test",
            RepeatMode = mode,
            RepeatCount = count,
            Steps = [new KeyDownStep { VirtualKey = 65, ScanCode = 30 }],
        };

        var plan = PlaybackPlanBuilder.Build(macro);
        Assert.Equal(expected, plan.RepeatCount);
    }

    [Fact]
    public void RejectsMacroWithoutActionSteps()
    {
        var macro = new Macro
        {
            Name = "test",
            Steps = [new DelayStep { Milliseconds = 100 }],
        };

        var exception = Assert.Throws<MacroValidationException>(() => PlaybackPlanBuilder.Build(macro));
        Assert.Contains(
            exception.Issues,
            issue => issue.Code == MacroValidationError.NoActionSteps);
    }
}
