using System.Diagnostics;
using KeyMacro.Core.Models;

namespace KeyMacro.Core.Playback;

public sealed class MacroPlayer
{
    private readonly IInputSynthesizer _synthesizer;

    public MacroPlayer(IInputSynthesizer synthesizer)
    {
        _synthesizer = synthesizer ?? throw new ArgumentNullException(nameof(synthesizer));
    }

    public Task PlayAsync(
        Macro macro,
        IProgress<PlaybackProgress>? progress,
        CancellationToken cancellationToken)
    {
        var plan = PlaybackPlanBuilder.Build(macro);
        return Task.Factory.StartNew(
            () => PlayCore(plan, progress, cancellationToken),
            cancellationToken,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
    }

    private void PlayCore(
        PlaybackPlan plan,
        IProgress<PlaybackProgress>? progress,
        CancellationToken cancellationToken)
    {
        var pressedKeys = new Dictionary<(int VirtualKey, int ScanCode, bool Extended), KeyDownStep>();
        var pressedButtons = new HashSet<MouseButton>();

        try
        {
            if (!WaitUntil(Stopwatch.GetTimestamp() + ToTicks(plan.StartDelay), cancellationToken))
            {
                return;
            }

            var completedPasses = 0;
            while (!cancellationToken.IsCancellationRequested)
            {
                var passStart = Stopwatch.GetTimestamp();
                foreach (var timed in plan.Steps)
                {
                    if (!WaitUntil(passStart + ToTicks(timed.Offset), cancellationToken))
                    {
                        return;
                    }

                    SendStep(timed.Step, pressedKeys, pressedButtons);
                }

                if (!WaitUntil(passStart + ToTicks(plan.PassDuration), cancellationToken))
                {
                    return;
                }

                completedPasses++;
                progress?.Report(new PlaybackProgress(completedPasses, plan.RepeatCount));

                if (plan.RepeatCount > 0 && completedPasses >= plan.RepeatCount)
                {
                    break;
                }

                if (plan.PassDuration < TimeSpan.FromMilliseconds(1))
                {
                    Thread.Sleep(1);
                }
            }
        }
        finally
        {
            ReleaseAll(pressedKeys, pressedButtons);
        }
    }

    private void SendStep(
        MacroStep step,
        Dictionary<(int VirtualKey, int ScanCode, bool Extended), KeyDownStep> pressedKeys,
        HashSet<MouseButton> pressedButtons)
    {
        switch (step)
        {
            case KeyDownStep keyDown:
                _synthesizer.Send(keyDown);
                pressedKeys[(keyDown.VirtualKey, keyDown.ScanCode, keyDown.Extended)] = keyDown;
                break;
            case KeyUpStep keyUp:
                _synthesizer.Send(keyUp);
                pressedKeys.Remove((keyUp.VirtualKey, keyUp.ScanCode, keyUp.Extended));
                break;
            case MouseButtonDownStep buttonDown:
                _synthesizer.Send(buttonDown);
                pressedButtons.Add(buttonDown.Button);
                break;
            case MouseButtonUpStep buttonUp:
                _synthesizer.Send(buttonUp);
                pressedButtons.Remove(buttonUp.Button);
                break;
            default:
                _synthesizer.Send(step);
                break;
        }
    }

    private void ReleaseAll(
        Dictionary<(int VirtualKey, int ScanCode, bool Extended), KeyDownStep> pressedKeys,
        HashSet<MouseButton> pressedButtons)
    {
        foreach (var key in pressedKeys.Values)
        {
            try
            {
                _synthesizer.ReleaseKey(key);
            }
            catch
            {
                // Best-effort cleanup: never hide the original failure.
            }
        }

        foreach (var button in pressedButtons)
        {
            try
            {
                _synthesizer.ReleaseMouseButton(button);
            }
            catch
            {
                // Best-effort cleanup: never hide the original failure.
            }
        }
    }

    private static bool WaitUntil(long targetTimestamp, CancellationToken cancellationToken)
    {
        while (true)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return false;
            }

            var remaining = targetTimestamp - Stopwatch.GetTimestamp();
            if (remaining <= 0)
            {
                return true;
            }

            var milliseconds = remaining * 1000.0 / Stopwatch.Frequency;
            if (milliseconds >= 20)
            {
                if (cancellationToken.WaitHandle.WaitOne((int)(milliseconds - 15)))
                {
                    return false;
                }
            }
            else if (milliseconds >= 2)
            {
                Thread.Sleep(1);
            }
            else
            {
                Thread.SpinWait(200);
            }
        }
    }

    private static long ToTicks(TimeSpan time) =>
        (long)(time.TotalSeconds * Stopwatch.Frequency);
}
