using KeyMacro.Core.Models;
using KeyMacro.Core.Settings;

namespace KeyMacro.Core.Tests;

public sealed class AppSettingsSanitizerTests
{
    [Fact]
    public void NormalizesOutOfRangeValues()
    {
        var settings = new AppSettings
        {
            Language = "de",
            Theme = "neon",
            MouseMoveThresholdPx = -5,
            RecordingCountdownSeconds = 20,
            MaxRecordedDelayMs = -1,
            DefaultStartDelayMs = 100_000,
            DefaultSpeed = 10,
        };

        AppSettingsSanitizer.Normalize(settings);

        Assert.Equal(AppSettings.SystemLanguage, settings.Language);
        Assert.Equal("system", settings.Theme);
        Assert.Equal(0, settings.MouseMoveThresholdPx);
        Assert.Equal(10, settings.RecordingCountdownSeconds);
        Assert.Equal(0, settings.MaxRecordedDelayMs);
        Assert.Equal(60_000, settings.DefaultStartDelayMs);
        Assert.Equal(4.0, settings.DefaultSpeed);
    }

    [Fact]
    public void KeepsValidValues()
    {
        var settings = new AppSettings
        {
            Language = AppSettings.RussianLanguage,
            Theme = "dark",
            MouseMoveThresholdPx = 8,
            RecordingCountdownSeconds = 2,
            MaxRecordedDelayMs = 5_000,
            DefaultStartDelayMs = 500,
            DefaultSpeed = 2,
        };

        AppSettingsSanitizer.Normalize(settings);

        Assert.Equal(AppSettings.RussianLanguage, settings.Language);
        Assert.Equal("dark", settings.Theme);
        Assert.Equal(8, settings.MouseMoveThresholdPx);
        Assert.Equal(2, settings.RecordingCountdownSeconds);
        Assert.Equal(5_000, settings.MaxRecordedDelayMs);
        Assert.Equal(500, settings.DefaultStartDelayMs);
        Assert.Equal(2, settings.DefaultSpeed);
    }
}
