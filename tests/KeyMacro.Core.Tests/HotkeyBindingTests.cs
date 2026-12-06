using KeyMacro.Core.Models;

namespace KeyMacro.Core.Tests;

public sealed class HotkeyBindingTests
{
    [Theory]
    [InlineData("Ctrl+Alt+1", HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x31, "Ctrl+Alt+1")]
    [InlineData("shift+f12", HotkeyModifiers.Shift, 0x7B, "Shift+F12")]
    [InlineData("Win+Space", HotkeyModifiers.Win, 0x20, "Win+Space")]
    [InlineData("Ctrl+Shift+F5", HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x74, "Ctrl+Shift+F5")]
    [InlineData("Num5", HotkeyModifiers.None, 0x65, "Num5")]
    public void ParsesAndFormats(string text, HotkeyModifiers modifiers, int virtualKey, string expected)
    {
        Assert.True(HotkeyBinding.TryParse(text, out var binding));
        Assert.Equal(modifiers, binding.Modifiers);
        Assert.Equal(virtualKey, binding.VirtualKey);
        Assert.Equal(expected, binding.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+NotAKey")]
    [InlineData("Hyper+A")]
    public void RejectsInvalidText(string text)
    {
        Assert.False(HotkeyBinding.TryParse(text, out _));
    }

    [Fact]
    public void EmptyBindingFormatsAsEmpty()
    {
        Assert.True(HotkeyBinding.None.IsEmpty);
        Assert.Equal(string.Empty, HotkeyBinding.None.ToString());
    }
}
