using KeyMacro.Core.Models;
using KeyMacro.Core.Validation;

namespace KeyMacro.Core.Tests;

public sealed class MacroValidationTests
{
    [Fact]
    public void AcceptsValidMacro()
    {
        var macro = new Macro
        {
            Name = "test",
            Steps = [new KeyDownStep { VirtualKey = 65, ScanCode = 30 }],
        };

        Assert.Empty(MacroValidator.Validate(macro, forPlayback: true));
    }

    [Fact]
    public void RejectsEmptyName()
    {
        var macro = new Macro { Name = " ", Steps = [new DelayStep()] };
        Assert.Contains(
            MacroValidator.Validate(macro, forPlayback: false),
            issue => issue.Code == MacroValidationError.EmptyName);
    }

    [Fact]
    public void RejectsOutOfRangeValues()
    {
        var macro = new Macro
        {
            Name = "test",
            Speed = 5,
            RepeatMode = RepeatMode.Count,
            RepeatCount = 0,
            StartDelayMs = -1,
            Steps = [new DelayStep { Milliseconds = -5 }],
        };

        var issues = MacroValidator.Validate(macro, forPlayback: false);
        Assert.Contains(issues, issue => issue.Code == MacroValidationError.SpeedOutOfRange);
        Assert.Contains(issues, issue => issue.Code == MacroValidationError.RepeatCountOutOfRange);
        Assert.Contains(issues, issue => issue.Code == MacroValidationError.StartDelayOutOfRange);
        Assert.Contains(issues, issue => issue.Code == MacroValidationError.InvalidDelay);
    }

    [Fact]
    public void RejectsInvalidKey()
    {
        var macro = new Macro
        {
            Name = "test",
            Steps = [new KeyDownStep { VirtualKey = 0, ScanCode = 0 }],
        };

        Assert.Contains(
            MacroValidator.Validate(macro, forPlayback: true),
            issue => issue.Code == MacroValidationError.InvalidKey);
    }

    [Fact]
    public void CloneClearsHotkeyAndDeepCopiesSteps()
    {
        var original = new Macro
        {
            Name = "test",
            Hotkey = new HotkeyBinding(HotkeyModifiers.Control, 0x41),
            Steps = [new KeyDownStep { VirtualKey = 65, ScanCode = 30 }],
        };

        var clone = original.Clone();

        Assert.NotEqual(original.Id, clone.Id);
        Assert.Null(clone.Hotkey);
        Assert.NotSame(original.Steps[0], clone.Steps[0]);
        Assert.Equal("test", clone.Name);
    }
}
