namespace KeyMacro.Core.Models;

public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public const string SystemLanguage = "system";
    public const string RussianLanguage = "ru";
    public const string EnglishLanguage = "en";

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public string Language { get; set; } = SystemLanguage;

    public string Theme { get; set; } = "system";

    public bool StartWithWindows { get; set; }

    public bool MinimizeToTray { get; set; } = true;

    public bool RecordMouseMovement { get; set; }

    public int MouseMoveThresholdPx { get; set; } = 4;

    public int RecordingCountdownSeconds { get; set; } = 3;

    public int MaxRecordedDelayMs { get; set; } = 10_000;

    public int DefaultStartDelayMs { get; set; } = 300;

    public double DefaultSpeed { get; set; } = 1.0;

    public HotkeyBinding RecordHotkey { get; set; } =
        new(HotkeyModifiers.Control | HotkeyModifiers.Alt, 0x52);

    public HotkeyBinding PanicHotkey { get; set; } = new(HotkeyModifiers.None, 0x7B);

    public bool CloseToTrayHintShown { get; set; }

    public WindowPlacement? WindowPlacement { get; set; }

    public AppSettings Clone()
    {
        return new AppSettings
        {
            SchemaVersion = SchemaVersion,
            Language = Language,
            Theme = Theme,
            StartWithWindows = StartWithWindows,
            MinimizeToTray = MinimizeToTray,
            RecordMouseMovement = RecordMouseMovement,
            MouseMoveThresholdPx = MouseMoveThresholdPx,
            RecordingCountdownSeconds = RecordingCountdownSeconds,
            MaxRecordedDelayMs = MaxRecordedDelayMs,
            DefaultStartDelayMs = DefaultStartDelayMs,
            DefaultSpeed = DefaultSpeed,
            RecordHotkey = RecordHotkey,
            PanicHotkey = PanicHotkey,
            CloseToTrayHintShown = CloseToTrayHintShown,
            WindowPlacement = WindowPlacement is null
                ? null
                : new WindowPlacement
                {
                    Left = WindowPlacement.Left,
                    Top = WindowPlacement.Top,
                    Width = WindowPlacement.Width,
                    Height = WindowPlacement.Height,
                    Maximized = WindowPlacement.Maximized,
                },
        };
    }
}
