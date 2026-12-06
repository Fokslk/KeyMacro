namespace KeyMacro.Core.Models;

/// <summary>
/// Invariant names for virtual-key codes. The UI localizes display names separately;
/// these names are used for JSON and settings round-trips.
/// </summary>
public static class VirtualKeyCatalog
{
    private static readonly Dictionary<int, string> Names = new()
    {
        [0x08] = "Backspace",
        [0x09] = "Tab",
        [0x0C] = "Clear",
        [0x0D] = "Enter",
        [0x10] = "Shift",
        [0x11] = "Control",
        [0x12] = "Alt",
        [0x13] = "Pause",
        [0x14] = "CapsLock",
        [0x1B] = "Escape",
        [0x20] = "Space",
        [0x21] = "PageUp",
        [0x22] = "PageDown",
        [0x23] = "End",
        [0x24] = "Home",
        [0x25] = "Left",
        [0x26] = "Up",
        [0x27] = "Right",
        [0x28] = "Down",
        [0x29] = "Select",
        [0x2A] = "Print",
        [0x2B] = "Execute",
        [0x2C] = "PrintScreen",
        [0x2D] = "Insert",
        [0x2E] = "Delete",
        [0x2F] = "Help",
        [0x5B] = "LWin",
        [0x5C] = "RWin",
        [0x5D] = "Apps",
        [0x5F] = "Sleep",
        [0x60] = "Num0",
        [0x61] = "Num1",
        [0x62] = "Num2",
        [0x63] = "Num3",
        [0x64] = "Num4",
        [0x65] = "Num5",
        [0x66] = "Num6",
        [0x67] = "Num7",
        [0x68] = "Num8",
        [0x69] = "Num9",
        [0x6A] = "Multiply",
        [0x6B] = "Add",
        [0x6D] = "Subtract",
        [0x6E] = "Decimal",
        [0x6F] = "Divide",
        [0x90] = "NumLock",
        [0x91] = "ScrollLock",
        [0xA0] = "LShift",
        [0xA1] = "RShift",
        [0xA2] = "LControl",
        [0xA3] = "RControl",
        [0xA4] = "LAlt",
        [0xA5] = "RAlt",
        [0xBA] = ";",
        [0xBB] = "Plus",
        [0xBC] = ",",
        [0xBD] = "-",
        [0xBE] = ".",
        [0xBF] = "/",
        [0xC0] = "`",
        [0xDB] = "[",
        [0xDC] = "\\",
        [0xDD] = "]",
        [0xDE] = "'",
    };

    private static readonly Dictionary<string, int> Aliases = BuildAliases();

    public static string GetName(int virtualKey)
    {
        if (Names.TryGetValue(virtualKey, out var name))
        {
            return name;
        }

        if (virtualKey is >= 0x30 and <= 0x39 or >= 0x41 and <= 0x5A)
        {
            return ((char)virtualKey).ToString();
        }

        if (virtualKey is >= 0x70 and <= 0x87)
        {
            return "F" + (virtualKey - 0x6F);
        }

        return "VK" + virtualKey.ToString("X2");
    }

    public static bool TryParse(string text, out int virtualKey)
    {
        virtualKey = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        text = text.Trim();
        if (text.Length == 1 && char.IsLetterOrDigit(text[0]))
        {
            virtualKey = char.ToUpperInvariant(text[0]);
            return true;
        }

        if (text.Length is >= 2 and <= 3 && (text[0] is 'F' or 'f') && int.TryParse(text[1..], out var fn)
            && fn is >= 1 and <= 24)
        {
            virtualKey = 0x6F + fn;
            return true;
        }

        if (Aliases.TryGetValue(text, out virtualKey))
        {
            return true;
        }

        if (text.StartsWith("VK", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(text[2..], System.Globalization.NumberStyles.HexNumber, null, out virtualKey)
            && virtualKey is > 0 and <= 0xFF)
        {
            return true;
        }

        virtualKey = 0;
        return false;
    }

    private static Dictionary<string, int> BuildAliases()
    {
        var aliases = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in Names)
        {
            aliases[pair.Value] = pair.Key;
        }

        aliases["Return"] = 0x0D;
        aliases["Esc"] = 0x1B;
        aliases["PgUp"] = 0x21;
        aliases["PgDn"] = 0x22;
        aliases["Ins"] = 0x2D;
        aliases["Del"] = 0x2E;
        aliases["OemPlus"] = 0xBB;
        aliases["OemMinus"] = 0xBD;
        aliases["OemComma"] = 0xBC;
        aliases["OemPeriod"] = 0xBE;
        aliases["OemSemicolon"] = 0xBA;
        aliases["OemQuestion"] = 0xBF;
        aliases["OemTilde"] = 0xC0;
        aliases["OemOpenBrackets"] = 0xDB;
        aliases["OemPipe"] = 0xDC;
        aliases["OemCloseBrackets"] = 0xDD;
        aliases["OemQuotes"] = 0xDE;
        return aliases;
    }
}
