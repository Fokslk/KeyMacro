using KeyMacro.Core.Models;

namespace KeyMacro.Core.Settings;

public static class AppSettingsSanitizer
{
    public static void Normalize(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.Language is not (AppSettings.SystemLanguage
            or AppSettings.RussianLanguage
            or AppSettings.EnglishLanguage))
        {
            settings.Language = AppSettings.SystemLanguage;
        }

        if (settings.Theme is not ("system" or "light" or "dark"))
        {
            settings.Theme = "system";
        }

        settings.MouseMoveThresholdPx = Math.Clamp(settings.MouseMoveThresholdPx, 0, 50);
        settings.RecordingCountdownSeconds = Math.Clamp(settings.RecordingCountdownSeconds, 0, 10);
        settings.MaxRecordedDelayMs = Math.Clamp(settings.MaxRecordedDelayMs, 0, 600_000);
        settings.DefaultStartDelayMs = Math.Clamp(settings.DefaultStartDelayMs, 0, 60_000);
        settings.DefaultSpeed = Math.Clamp(settings.DefaultSpeed, 0.25, 4.0);
    }
}
