using KeyMacro.App.Localization;
using KeyMacro.Core.Models;

namespace KeyMacro.App.ViewModels;

public static class StepDisplayBuilder
{
    private const string KeyGlyph = "\uE765";
    private const string TextGlyph = "\uE8D2";
    private const string DelayGlyph = "\uE823";
    private const string MouseGlyph = "\uE962";
    private const string WheelGlyph = "\uE7C1";

    public static IReadOnlyList<StepRowViewModel> Build(IReadOnlyList<MacroStep> steps)
    {
        var rows = new List<StepRowViewModel>(steps.Count);
        var index = 0;
        while (index < steps.Count)
        {
            var step = steps[index];
            if (step is KeyDownStep keyDown
                && TryReadKeyPress(steps, index, keyDown, out var keyCount, out var keyDelay))
            {
                rows.Add(new StepRowViewModel(
                    index,
                    keyCount,
                    keyDown,
                    StepRowKind.KeyPress,
                    KeyGlyph,
                    Loc.Get("Step_TypeKey"),
                    Loc.Format("Step_KeyPress", KeyNameService.GetKeyName(keyDown.VirtualKey)),
                    keyDelay > 0 ? keyDelay.ToString() : string.Empty,
                    Loc.Format("Step_KeyPress", KeyNameService.GetKeyName(keyDown.VirtualKey))));
                index += keyCount;
                continue;
            }

            if (step is MouseButtonDownStep buttonDown
                && TryReadClick(steps, index, buttonDown, out var clickCount, out var clickDelay))
            {
                var name = MouseName(buttonDown.Button);
                rows.Add(new StepRowViewModel(
                    index,
                    clickCount,
                    buttonDown,
                    StepRowKind.Click,
                    MouseGlyph,
                    Loc.Get("Step_TypeClick"),
                    Loc.Format("Step_Click", name, buttonDown.X, buttonDown.Y),
                    clickDelay > 0 ? clickDelay.ToString() : string.Empty,
                    Loc.Format("Step_Click", name, buttonDown.X, buttonDown.Y)));
                index += clickCount;
                continue;
            }

            rows.Add(BuildSingle(index, step));
            index++;
        }

        return rows;
    }

    public static string MouseName(MouseButton button) => button switch
    {
        MouseButton.Left => Loc.Get("Step_MouseLeft"),
        MouseButton.Right => Loc.Get("Step_MouseRight"),
        MouseButton.Middle => Loc.Get("Step_MouseMiddle"),
        MouseButton.X1 => Loc.Get("Step_MouseX1"),
        MouseButton.X2 => Loc.Get("Step_MouseX2"),
        _ => button.ToString(),
    };

    public static string Describe(MacroStep step) => step switch
    {
        KeyStep key => Loc.Format(
            step is KeyDownStep ? "Step_KeyDown" : "Step_KeyUp",
            KeyNameService.GetKeyName(key.VirtualKey)),
        TextStep text => Loc.Format("Step_Text", Shorten(text.Text, 80)),
        DelayStep => Loc.Get("Step_Delay"),
        MouseMoveStep move => Loc.Format("Step_MouseMove", move.X, move.Y),
        MouseButtonStep button => Loc.Format(
            step is MouseButtonDownStep ? "Step_MouseDown" : "Step_MouseUp",
            MouseName(button.Button),
            button.X,
            button.Y),
        MouseWheelStep wheel => Loc.Format(
            wheel.Horizontal ? "Step_HWheel" : "Step_Wheel",
            wheel.Delta > 0 ? "+" + wheel.Delta : wheel.Delta.ToString()),
        _ => step.GetType().Name,
    };

    private static StepRowViewModel BuildSingle(int index, MacroStep step)
    {
        var (glyph, type) = step switch
        {
            KeyStep => (KeyGlyph, Loc.Get("Step_TypeKey")),
            TextStep => (TextGlyph, Loc.Get("Step_TypeText")),
            DelayStep => (DelayGlyph, Loc.Get("Step_TypeDelay")),
            MouseMoveStep => (MouseGlyph, Loc.Get("Step_TypeMouse")),
            MouseButtonStep => (MouseGlyph, Loc.Get("Step_TypeMouse")),
            MouseWheelStep => (WheelGlyph, Loc.Get("Step_TypeMouse")),
            _ => (KeyGlyph, Loc.Get("Step_TypeKey")),
        };

        var description = Describe(step);
        return new StepRowViewModel(
            index,
            1,
            step,
            StepRowKind.Single,
            glyph,
            type,
            description,
            step is DelayStep delay ? delay.Milliseconds.ToString() : string.Empty,
            description);
    }

    private static bool TryReadKeyPress(
        IReadOnlyList<MacroStep> steps,
        int index,
        KeyDownStep keyDown,
        out int count,
        out int delay)
    {
        count = 0;
        delay = 0;

        if (index + 1 < steps.Count
            && steps[index + 1] is KeyUpStep up
            && SameKey(keyDown, up))
        {
            count = 2;
            return true;
        }

        if (index + 2 < steps.Count
            && steps[index + 1] is DelayStep pause
            && steps[index + 2] is KeyUpStep delayedUp
            && SameKey(keyDown, delayedUp))
        {
            count = 3;
            delay = pause.Milliseconds;
            return true;
        }

        return false;
    }

    private static bool TryReadClick(
        IReadOnlyList<MacroStep> steps,
        int index,
        MouseButtonDownStep buttonDown,
        out int count,
        out int delay)
    {
        count = 0;
        delay = 0;

        if (index + 1 < steps.Count
            && steps[index + 1] is MouseButtonUpStep up
            && up.Button == buttonDown.Button)
        {
            count = 2;
            return true;
        }

        if (index + 2 < steps.Count
            && steps[index + 1] is DelayStep pause
            && steps[index + 2] is MouseButtonUpStep delayedUp
            && delayedUp.Button == buttonDown.Button)
        {
            count = 3;
            delay = pause.Milliseconds;
            return true;
        }

        return false;
    }

    private static bool SameKey(KeyStep left, KeyStep right) =>
        left.VirtualKey == right.VirtualKey
        && left.ScanCode == right.ScanCode
        && left.Extended == right.Extended;

    private static string Shorten(string? text, int max)
    {
        var value = (text ?? string.Empty)
            .Replace("\r\n", " \u21B5 ", StringComparison.Ordinal)
            .Replace('\n', '\u21B5')
            .Replace('\r', '\u21B5')
            .Replace('\t', ' ');
        return value.Length <= max ? value : value[..max] + "\u2026";
    }
}
