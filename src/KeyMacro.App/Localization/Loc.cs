using System.Globalization;
using System.Resources;
using System.Threading;

namespace KeyMacro.App.Localization;

public static class Loc
{
    public const string System = "system";
    public const string Russian = "ru";
    public const string English = "en";

    private static readonly ResourceManager Manager =
        new("KeyMacro.App.Resources.Strings", typeof(Loc).Assembly);

    public static CultureInfo Culture { get; private set; } = new("ru-RU");

    public static bool IsRussian => Culture.TwoLetterISOLanguageName == "ru";

    public static void Apply(string? language)
    {
        var resolved = Resolve(language);
        Culture = resolved == Russian ? new CultureInfo("ru-RU") : new CultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentCulture = Culture;
        CultureInfo.DefaultThreadCurrentUICulture = Culture;
        Thread.CurrentThread.CurrentCulture = Culture;
        Thread.CurrentThread.CurrentUICulture = Culture;
    }

    public static string Resolve(string? language)
    {
        if (string.Equals(language, Russian, StringComparison.OrdinalIgnoreCase))
        {
            return Russian;
        }

        if (string.Equals(language, English, StringComparison.OrdinalIgnoreCase))
        {
            return English;
        }

        var system = CultureInfo.InstalledUICulture.TwoLetterISOLanguageName;
        return string.Equals(system, Russian, StringComparison.OrdinalIgnoreCase)
            ? Russian
            : English;
    }

    public static string Get(string key) => TryGet(key) ?? key;

    public static string? TryGet(string key) => Manager.GetString(key, Culture);

    public static string Format(string key, params object?[] arguments) =>
        string.Format(Culture, Get(key), arguments);

    /// <summary>
    /// Selects the plural form for <paramref name="count"/> and formats the matching
    /// resource. Keys use the <c>Key_One</c>, <c>Key_Few</c> and <c>Key_Many</c> suffixes.
    /// </summary>
    public static string Plural(string key, int count)
    {
        var form = PluralForm(count);
        var text = TryGet($"{key}_{form}")
            ?? TryGet($"{key}_Many")
            ?? key;
        return string.Format(Culture, text, count);
    }

    private static string PluralForm(int count)
    {
        var absolute = Math.Abs(count);
        if (IsRussian)
        {
            var mod10 = absolute % 10;
            var mod100 = absolute % 100;
            if (mod10 == 1 && mod100 != 11)
            {
                return "One";
            }

            if (mod10 is >= 2 and <= 4 && mod100 is < 12 or > 14)
            {
                return "Few";
            }

            return "Many";
        }

        return absolute == 1 ? "One" : "Many";
    }
}
