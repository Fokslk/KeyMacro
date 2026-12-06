using KeyMacro.Core.Models;

namespace KeyMacro.App.Localization;

public static class KeyNameService
{
    public static string Format(HotkeyBinding binding)
    {
        if (binding.IsEmpty)
        {
            return Loc.Get("Hotkey_None");
        }

        var parts = new List<string>(5);
        if (binding.Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add(Loc.Get("Key_Ctrl"));
        }

        if (binding.Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add(Loc.Get("Key_Alt"));
        }

        if (binding.Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add(Loc.Get("Key_Shift"));
        }

        if (binding.Modifiers.HasFlag(HotkeyModifiers.Win))
        {
            parts.Add(Loc.Get("Key_Win"));
        }

        parts.Add(GetKeyName(binding.VirtualKey));
        return string.Join("+", parts);
    }

    public static string GetKeyName(int virtualKey)
    {
        var name = VirtualKeyCatalog.GetName(virtualKey);
        return Loc.TryGet("Key_" + name) ?? name;
    }
}
