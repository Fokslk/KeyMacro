using System.Text.Json;
using KeyMacro.Core.Models;
using KeyMacro.Core.Serialization;

namespace KeyMacro.Core.Tests;

public sealed class JsonSerializationTests
{
    [Fact]
    public void RoundTripsLibraryWithAllStepKinds()
    {
        var options = JsonDefaults.Create();
        var library = new MacroLibrary
        {
            Macros =
            [
                new Macro
                {
                    Name = "Тест",
                    Hotkey = new HotkeyBinding(HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x31),
                    Speed = 1.5,
                    RepeatMode = RepeatMode.Count,
                    RepeatCount = 3,
                    Steps =
                    [
                        new KeyDownStep { VirtualKey = 0x11, ScanCode = 29 },
                        new DelayStep { Milliseconds = 250 },
                        new TextStep { Text = "Привет" },
                        new MouseMoveStep { X = 100, Y = 200 },
                        new MouseButtonDownStep { Button = MouseButton.Left, X = 100, Y = 200 },
                        new MouseButtonUpStep { Button = MouseButton.Left, X = 100, Y = 200 },
                        new MouseWheelStep { Delta = 120, X = 100, Y = 200, Horizontal = true },
                        new KeyUpStep { VirtualKey = 0x11, ScanCode = 29 },
                    ],
                },
            ],
        };

        var json = JsonSerializer.Serialize(library, options);
        Assert.Contains("\"hotkey\": \"Ctrl+Alt+1\"", json);
        Assert.Contains("\"type\": \"keyDown\"", json);
        Assert.Contains("\"repeatMode\": \"count\"", json);

        var roundTrip = JsonSerializer.Deserialize<MacroLibrary>(json, options);
        Assert.NotNull(roundTrip);
        var macro = Assert.Single(roundTrip.Macros);
        Assert.Equal("Тест", macro.Name);
        Assert.Equal(8, macro.Steps.Count);
        Assert.IsType<KeyDownStep>(macro.Steps[0]);
        Assert.IsType<DelayStep>(macro.Steps[1]);
        Assert.IsType<TextStep>(macro.Steps[2]);
        Assert.IsType<MouseMoveStep>(macro.Steps[3]);
        Assert.IsType<MouseButtonDownStep>(macro.Steps[4]);
        Assert.IsType<MouseButtonUpStep>(macro.Steps[5]);
        Assert.IsType<MouseWheelStep>(macro.Steps[6]);
        Assert.IsType<KeyUpStep>(macro.Steps[7]);
        var wheel = Assert.IsType<MouseWheelStep>(macro.Steps[6]);
        Assert.True(wheel.Horizontal);
    }

    [Fact]
    public void RoundTripsSettingsHotkeys()
    {
        var options = JsonDefaults.Create();
        var settings = new AppSettings
        {
            PanicHotkey = new HotkeyBinding(HotkeyModifiers.Control, 0x7B),
            RecordHotkey = new HotkeyBinding(HotkeyModifiers.None, 0x70),
        };

        var json = JsonSerializer.Serialize(settings, options);
        Assert.Contains("\"panicHotkey\": \"Ctrl+F12\"", json);
        Assert.Contains("\"recordHotkey\": \"F1\"", json);

        var roundTrip = JsonSerializer.Deserialize<AppSettings>(json, options);
        Assert.NotNull(roundTrip);
        Assert.Equal(new HotkeyBinding(HotkeyModifiers.Control, 0x7B), roundTrip.PanicHotkey);
        Assert.Equal(new HotkeyBinding(HotkeyModifiers.None, 0x70), roundTrip.RecordHotkey);
    }

    [Fact]
    public void OmitsNullMacroHotkey()
    {
        var options = JsonDefaults.Create();
        var macro = new Macro { Name = "Без хоткея", Hotkey = null, Steps = [new DelayStep()] };
        var json = JsonSerializer.Serialize(macro, options);
        Assert.DoesNotContain("hotkey", json);
    }
}
