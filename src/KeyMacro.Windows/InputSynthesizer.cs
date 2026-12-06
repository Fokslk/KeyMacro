using System.Runtime.InteropServices;
using KeyMacro.Core.Models;
using KeyMacro.Core.Playback;

namespace KeyMacro.Windows;

public sealed class InputSynthesizer : IInputSynthesizer
{
    public void Send(MacroStep step)
    {
        ArgumentNullException.ThrowIfNull(step);
        switch (step)
        {
            case KeyDownStep key:
                SendKey(key, isDown: true);
                break;
            case KeyUpStep key:
                SendKey(key, isDown: false);
                break;
            case TextStep text:
                SendText(text.Text);
                break;
            case MouseMoveStep move:
                SendMouseMove(move.X, move.Y);
                break;
            case MouseButtonDownStep button:
                SendMouseButton(button.Button, isDown: true, button.X, button.Y);
                break;
            case MouseButtonUpStep button:
                SendMouseButton(button.Button, isDown: false, button.X, button.Y);
                break;
            case MouseWheelStep wheel:
                SendMouseWheel(wheel);
                break;
            case DelayStep:
                break;
            default:
                throw new ArgumentException($"Unsupported step type: {step.GetType().Name}", nameof(step));
        }
    }

    public void ReleaseKey(KeyStep key)
    {
        ArgumentNullException.ThrowIfNull(key);
        SendKey(key, isDown: false);
    }

    public void ReleaseMouseButton(MouseButton button)
    {
        var input = new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE };
        input.u.mi = new NativeMethods.MOUSEINPUT
        {
            mouseData = button is MouseButton.X1 or MouseButton.X2
                ? button == MouseButton.X1
                    ? NativeMethods.XBUTTON1
                    : NativeMethods.XBUTTON2
                : 0,
            dwFlags = ButtonFlag(button, isDown: false),
        };
        Send([input]);
    }

    private static void SendKey(KeyStep key, bool isDown)
    {
        var useScanCode = key.ScanCode > 0;
        var flags = (isDown ? 0u : NativeMethods.KEYEVENTF_KEYUP)
            | (useScanCode ? NativeMethods.KEYEVENTF_SCANCODE : 0u)
            | (key.Extended ? NativeMethods.KEYEVENTF_EXTENDEDKEY : 0u);

        var input = new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD };
        input.u.ki = new NativeMethods.KEYBDINPUT
        {
            wVk = useScanCode ? (ushort)0 : (ushort)key.VirtualKey,
            wScan = (ushort)key.ScanCode,
            dwFlags = flags,
        };
        Send([input]);
    }

    private static void SendText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var inputs = new NativeMethods.INPUT[text.Length * 2];
        var index = 0;
        foreach (var character in text)
        {
            inputs[index++] = UnicodeInput(character, isDown: true);
            inputs[index++] = UnicodeInput(character, isDown: false);
        }

        Send(inputs);
    }

    private static NativeMethods.INPUT UnicodeInput(char character, bool isDown)
    {
        var input = new NativeMethods.INPUT { type = NativeMethods.INPUT_KEYBOARD };
        input.u.ki = new NativeMethods.KEYBDINPUT
        {
            wVk = 0,
            wScan = character,
            dwFlags = NativeMethods.KEYEVENTF_UNICODE
                | (isDown ? 0u : NativeMethods.KEYEVENTF_KEYUP),
        };
        return input;
    }

    private static void SendMouseMove(int x, int y)
    {
        var (normalizedX, normalizedY) = Normalize(x, y);
        var input = new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE };
        input.u.mi = new NativeMethods.MOUSEINPUT
        {
            dx = normalizedX,
            dy = normalizedY,
            dwFlags = NativeMethods.MOUSEEVENTF_MOVE
                | NativeMethods.MOUSEEVENTF_ABSOLUTE
                | NativeMethods.MOUSEEVENTF_VIRTUALDESK,
        };
        Send([input]);
    }

    private static void SendMouseButton(MouseButton button, bool isDown, int x, int y)
    {
        var (normalizedX, normalizedY) = Normalize(x, y);
        var input = new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE };
        input.u.mi = new NativeMethods.MOUSEINPUT
        {
            dx = normalizedX,
            dy = normalizedY,
            mouseData = button is MouseButton.X1 or MouseButton.X2
                ? button == MouseButton.X1
                    ? NativeMethods.XBUTTON1
                    : NativeMethods.XBUTTON2
                : 0,
            dwFlags = NativeMethods.MOUSEEVENTF_MOVE
                | NativeMethods.MOUSEEVENTF_ABSOLUTE
                | NativeMethods.MOUSEEVENTF_VIRTUALDESK
                | ButtonFlag(button, isDown),
        };
        Send([input]);
    }

    private static void SendMouseWheel(MouseWheelStep wheel)
    {
        var (normalizedX, normalizedY) = Normalize(wheel.X, wheel.Y);
        var input = new NativeMethods.INPUT { type = NativeMethods.INPUT_MOUSE };
        input.u.mi = new NativeMethods.MOUSEINPUT
        {
            dx = normalizedX,
            dy = normalizedY,
            mouseData = unchecked((uint)wheel.Delta),
            dwFlags = NativeMethods.MOUSEEVENTF_MOVE
                | NativeMethods.MOUSEEVENTF_ABSOLUTE
                | NativeMethods.MOUSEEVENTF_VIRTUALDESK
                | (wheel.Horizontal
                    ? NativeMethods.MOUSEEVENTF_HWHEEL
                    : NativeMethods.MOUSEEVENTF_WHEEL),
        };
        Send([input]);
    }

    private static uint ButtonFlag(MouseButton button, bool isDown)
    {
        return (button, isDown) switch
        {
            (MouseButton.Left, true) => NativeMethods.MOUSEEVENTF_LEFTDOWN,
            (MouseButton.Left, false) => NativeMethods.MOUSEEVENTF_LEFTUP,
            (MouseButton.Right, true) => NativeMethods.MOUSEEVENTF_RIGHTDOWN,
            (MouseButton.Right, false) => NativeMethods.MOUSEEVENTF_RIGHTUP,
            (MouseButton.Middle, true) => NativeMethods.MOUSEEVENTF_MIDDLEDOWN,
            (MouseButton.Middle, false) => NativeMethods.MOUSEEVENTF_MIDDLEUP,
            (MouseButton.X1 or MouseButton.X2, true) => NativeMethods.MOUSEEVENTF_XDOWN,
            (MouseButton.X1 or MouseButton.X2, false) => NativeMethods.MOUSEEVENTF_XUP,
            _ => throw new ArgumentOutOfRangeException(nameof(button)),
        };
    }

    private static (int X, int Y) Normalize(int x, int y)
    {
        var virtualX = NativeMethods.GetSystemMetrics(NativeMethods.SM_XVIRTUALSCREEN);
        var virtualY = NativeMethods.GetSystemMetrics(NativeMethods.SM_YVIRTUALSCREEN);
        var width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXVIRTUALSCREEN);
        var height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYVIRTUALSCREEN);

        var normalizedX = width <= 1
            ? 0
            : (int)Math.Round((x - virtualX) * 65535.0 / (width - 1));
        var normalizedY = height <= 1
            ? 0
            : (int)Math.Round((y - virtualY) * 65535.0 / (height - 1));

        return (Math.Clamp(normalizedX, 0, 65535), Math.Clamp(normalizedY, 0, 65535));
    }

    private static void Send(NativeMethods.INPUT[] inputs)
    {
        if (inputs.Length == 0)
        {
            return;
        }

        var sent = NativeMethods.SendInput(
            (uint)inputs.Length,
            inputs,
            Marshal.SizeOf<NativeMethods.INPUT>());
        if (sent != inputs.Length)
        {
            throw new InputSynthesisException(
                "SendInput did not accept every input event.",
                Marshal.GetLastWin32Error());
        }
    }
}
