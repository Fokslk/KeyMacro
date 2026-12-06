using KeyMacro.Core.Models;
using KeyMacro.Core.Playback;

namespace KeyMacro.Core.Tests;

public sealed class MacroPlayerTests
{
    [Fact]
    public async Task SendsStepsForEveryPass()
    {
        var synthesizer = new FakeSynthesizer();
        var player = new MacroPlayer(synthesizer);
        var macro = new Macro
        {
            Name = "test",
            RepeatMode = RepeatMode.Count,
            RepeatCount = 2,
            StartDelayMs = 0,
            Steps =
            [
                new KeyDownStep { VirtualKey = 65, ScanCode = 30 },
                new KeyUpStep { VirtualKey = 65, ScanCode = 30 },
            ],
        };

        await player.PlayAsync(macro, null, CancellationToken.None);

        Assert.Equal(4, synthesizer.Sent.Count);
        Assert.Empty(synthesizer.ReleasedKeys);
    }

    [Fact]
    public async Task ReleasesHeldKeyWhenCancelled()
    {
        var synthesizer = new FakeSynthesizer();
        var player = new MacroPlayer(synthesizer);
        var macro = new Macro
        {
            Name = "test",
            StartDelayMs = 0,
            Steps =
            [
                new KeyDownStep { VirtualKey = 65, ScanCode = 30 },
                new DelayStep { Milliseconds = 5_000 },
                new KeyUpStep { VirtualKey = 65, ScanCode = 30 },
            ],
        };

        using var cts = new CancellationTokenSource(100);
        await player.PlayAsync(macro, null, cts.Token);

        Assert.Single(synthesizer.ReleasedKeys);
        Assert.Equal(65, synthesizer.ReleasedKeys[0].VirtualKey);
    }

    [Fact]
    public async Task ReleasesHeldMouseButtonWhenCancelled()
    {
        var synthesizer = new FakeSynthesizer();
        var player = new MacroPlayer(synthesizer);
        var macro = new Macro
        {
            Name = "test",
            StartDelayMs = 0,
            Steps =
            [
                new MouseButtonDownStep { Button = MouseButton.Left, X = 10, Y = 20 },
                new DelayStep { Milliseconds = 5_000 },
            ],
        };

        using var cts = new CancellationTokenSource(100);
        await player.PlayAsync(macro, null, cts.Token);

        Assert.Single(synthesizer.ReleasedButtons);
        Assert.Equal(MouseButton.Left, synthesizer.ReleasedButtons[0]);
    }

    private sealed class FakeSynthesizer : IInputSynthesizer
    {
        public List<MacroStep> Sent { get; } = [];

        public List<(int VirtualKey, int ScanCode, bool Extended)> ReleasedKeys { get; } = [];

        public List<MouseButton> ReleasedButtons { get; } = [];

        public void Send(MacroStep step) => Sent.Add(step);

        public void ReleaseKey(KeyStep key) =>
            ReleasedKeys.Add((key.VirtualKey, key.ScanCode, key.Extended));

        public void ReleaseMouseButton(MouseButton button) => ReleasedButtons.Add(button);
    }
}
