using System.Diagnostics;
using KeyMacro.Core.Models;
using KeyMacro.Core.Recording;

namespace KeyMacro.Core.Tests;

public sealed class MacroRecorderTests
{
    private static readonly long T0 = 1_000_000;

    [Fact]
    public void RecordsKeysAndDelays()
    {
        var recorder = new MacroRecorder();
        recorder.Start(new RecorderOptions());

        recorder.OnKeyboard(new KeyboardInputEvent(0x41, 30, false, true, false, T0));
        recorder.OnKeyboard(new KeyboardInputEvent(0x41, 30, false, false, false, T0 + Stopwatch.Frequency / 10));

        var macro = recorder.Stop("test");

        Assert.Equal(3, macro.Steps.Count);
        Assert.IsType<KeyDownStep>(macro.Steps[0]);
        Assert.IsType<DelayStep>(macro.Steps[1]);
        Assert.IsType<KeyUpStep>(macro.Steps[2]);
        Assert.InRange(Assert.IsType<DelayStep>(macro.Steps[1]).Milliseconds, 95, 105);
    }

    [Fact]
    public void IgnoresInjectedEvents()
    {
        var recorder = new MacroRecorder();
        recorder.Start(new RecorderOptions());

        recorder.OnKeyboard(new KeyboardInputEvent(0x41, 30, false, true, true, T0));
        recorder.OnKeyboard(new KeyboardInputEvent(0x41, 30, false, false, true, T0 + 1000));

        var macro = recorder.Stop("test");
        Assert.Empty(macro.Steps);
    }

    [Fact]
    public void IgnoresAutoRepeat()
    {
        var recorder = new MacroRecorder();
        recorder.Start(new RecorderOptions());

        recorder.OnKeyboard(new KeyboardInputEvent(0x41, 30, false, true, false, T0));
        recorder.OnKeyboard(new KeyboardInputEvent(0x41, 30, false, true, false, T0 + 100));
        recorder.OnKeyboard(new KeyboardInputEvent(0x41, 30, false, false, false, T0 + 200));

        var macro = recorder.Stop("test");
        Assert.Single(macro.Steps.OfType<KeyDownStep>());
        Assert.Single(macro.Steps.OfType<KeyUpStep>());
    }

    [Fact]
    public void FiltersMouseMovementByThreshold()
    {
        var recorder = new MacroRecorder();
        recorder.Start(new RecorderOptions
        {
            RecordMouseMovement = true,
            MouseMoveThresholdPx = 4,
        });

        recorder.OnMouse(new MouseInputEvent(MouseInputKind.Move, 100, 100, 0, false, T0));
        recorder.OnMouse(new MouseInputEvent(MouseInputKind.Move, 102, 102, 0, false, T0 + 10));
        recorder.OnMouse(new MouseInputEvent(MouseInputKind.Move, 110, 110, 0, false, T0 + 20));

        var macro = recorder.Stop("test");
        Assert.Equal(2, macro.Steps.OfType<MouseMoveStep>().Count());
    }

    [Fact]
    public void ReleasesHeldKeysAndButtonsOnStop()
    {
        var recorder = new MacroRecorder();
        recorder.Start(new RecorderOptions());

        recorder.OnKeyboard(new KeyboardInputEvent(0x11, 29, false, true, false, T0));
        recorder.OnMouse(new MouseInputEvent(MouseInputKind.LeftDown, 10, 20, 0, false, T0 + 10));

        var macro = recorder.Stop("test");

        Assert.Contains(macro.Steps, step => step is KeyUpStep);
        Assert.Contains(macro.Steps, step => step is MouseButtonUpStep);
    }

    [Fact]
    public void CapsRecordedDelay()
    {
        var recorder = new MacroRecorder();
        recorder.Start(new RecorderOptions { MaxDelayMs = 100 });

        recorder.OnKeyboard(new KeyboardInputEvent(0x41, 30, false, true, false, T0));
        recorder.OnKeyboard(new KeyboardInputEvent(0x41, 30, false, false, false, T0 + Stopwatch.Frequency * 5));

        var macro = recorder.Stop("test");
        var delay = macro.Steps.OfType<DelayStep>().Single();
        Assert.Equal(100, delay.Milliseconds);
    }

    [Fact]
    public void IgnoresIgnoredVirtualKeys()
    {
        var recorder = new MacroRecorder();
        recorder.Start(new RecorderOptions { IgnoredVirtualKeys = new HashSet<int> { 0x7B } });

        recorder.OnKeyboard(new KeyboardInputEvent(0x7B, 88, false, true, false, T0));
        recorder.OnKeyboard(new KeyboardInputEvent(0x7B, 88, false, false, false, T0 + 100));

        var macro = recorder.Stop("test");
        Assert.Empty(macro.Steps);
    }
}
