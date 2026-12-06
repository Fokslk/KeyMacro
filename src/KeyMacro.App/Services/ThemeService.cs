using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace KeyMacro.App.Services;

public static class ThemeService
{
    public const string Light = "light";
    public const string Dark = "dark";
    public const string System = "system";

    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmWindowCornerPreference = 33;
    private const int DwmSystemBackdropType = 38;
    private const int DwmMicaEffect = 1029;

    private static string _current = Light;
    private static ResourceDictionary? _highContrast;
    private static bool _windowTrackingEnabled;

    public static void EnableWindowChromeTracking()
    {
        if (_windowTrackingEnabled)
        {
            return;
        }

        _windowTrackingEnabled = true;
        EventManager.RegisterClassHandler(
            typeof(Window),
            FrameworkElement.LoadedEvent,
            new RoutedEventHandler(OnWindowLoaded));
    }

    public static string Resolve(string theme)
    {
        if (SystemParameters.HighContrast)
        {
            return Light;
        }

        if (string.Equals(theme, Light, StringComparison.OrdinalIgnoreCase))
        {
            return Light;
        }

        if (string.Equals(theme, Dark, StringComparison.OrdinalIgnoreCase))
        {
            return Dark;
        }

        return IsSystemDark() ? Dark : Light;
    }

    public static void Apply(string theme)
    {
        EnableWindowChromeTracking();
        var resolved = Resolve(theme);
        _current = resolved;
        var dictionaries = global::System.Windows.Application.Current.Resources.MergedDictionaries;
        if (dictionaries.Count == 0)
        {
            return;
        }

        if (_highContrast is not null)
        {
            dictionaries.Remove(_highContrast);
            _highContrast = null;
        }

        var uri = new Uri(
            resolved == Dark ? "Themes/Dark.xaml" : "Themes/Light.xaml",
            UriKind.Relative);
        dictionaries[FindThemeDictionaryIndex(dictionaries)] = new ResourceDictionary { Source = uri };

        if (SystemParameters.HighContrast)
        {
            _highContrast = CreateHighContrastDictionary();
            dictionaries.Add(_highContrast);
        }

        if (global::System.Windows.Application.Current is { } application)
        {
            foreach (Window window in application.Windows)
            {
                ApplyChrome(window);
            }
        }
    }

    public static void ApplyChrome(Window window)
    {
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
            {
                return;
            }

            var highContrast = SystemParameters.HighContrast;
            var dark = _current == Dark && !highContrast;
            var darkValue = dark ? 1 : 0;
            DwmSetWindowAttribute(handle, DwmUseImmersiveDarkMode, ref darkValue, sizeof(int));

            var corner = 2;
            DwmSetWindowAttribute(handle, DwmWindowCornerPreference, ref corner, sizeof(int));

            if (!highContrast)
            {
                TryEnableBackdrop(handle);
            }

            if (window is MainWindow or Views.SettingsWindow)
            {
                ApplyCustomChromeSurface(window);
            }
        }
        catch
        {
            // Chrome theming is best-effort.
        }
    }

    private static void ApplyCustomChromeSurface(Window window)
    {
        window.Background = global::System.Windows.Application.Current.TryFindResource(
            "WindowBackgroundBrush") as Brush ?? SystemColors.WindowBrush;
    }

    private static bool TryEnableBackdrop(IntPtr handle)
    {
        if (Environment.OSVersion.Version.Build < 22000)
        {
            return false;
        }

        var backdrop = 2;
        if (DwmSetWindowAttribute(handle, DwmSystemBackdropType, ref backdrop, sizeof(int)) == 0)
        {
            return true;
        }

        var legacyMica = 1;
        return DwmSetWindowAttribute(handle, DwmMicaEffect, ref legacyMica, sizeof(int)) == 0;
    }

    private static int FindThemeDictionaryIndex(Collection<ResourceDictionary> dictionaries)
    {
        for (var index = 0; index < dictionaries.Count; index++)
        {
            var source = dictionaries[index].Source?.OriginalString;
            if (source is null)
            {
                continue;
            }

            if (source.EndsWith("Light.xaml", StringComparison.OrdinalIgnoreCase)
                || source.EndsWith("Dark.xaml", StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return 0;
    }

    private static void OnWindowLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is Window window)
        {
            ApplyChrome(window);
        }
    }

    private static ResourceDictionary CreateHighContrastDictionary()
    {
        var resources = new ResourceDictionary();
        resources["WindowBackgroundBrush"] = SystemColors.WindowBrush;
        resources["SurfaceBrush"] = SystemColors.WindowBrush;
        resources["SurfaceRaisedBrush"] = SystemColors.WindowBrush;
        resources["SurfaceAltBrush"] = SystemColors.ControlBrush;
        resources["SurfaceSunkenBrush"] = SystemColors.ControlBrush;
        resources["SurfaceHoverBrush"] = SystemColors.ControlBrush;
        resources["SidebarBrush"] = SystemColors.WindowBrush;
        resources["BorderBrush"] = SystemColors.WindowTextBrush;
        resources["BorderSubtleBrush"] = SystemColors.WindowTextBrush;
        resources["BorderStrongBrush"] = SystemColors.WindowTextBrush;
        resources["TextPrimaryBrush"] = SystemColors.WindowTextBrush;
        resources["TextSecondaryBrush"] = SystemColors.WindowTextBrush;
        resources["TextMutedBrush"] = SystemColors.GrayTextBrush;
        resources["AccentBrush"] = SystemColors.HighlightBrush;
        resources["AccentHoverBrush"] = SystemColors.HighlightBrush;
        resources["AccentPressedBrush"] = SystemColors.HighlightBrush;
        resources["AccentSoftBrush"] = SystemColors.ControlBrush;
        resources["AccentTextBrush"] = SystemColors.HighlightTextBrush;
        resources["FocusRingBrush"] = SystemColors.HighlightBrush;
        resources["SelectionRailBrush"] = SystemColors.HighlightBrush;
        resources["DangerBrush"] = SystemColors.WindowTextBrush;
        resources["DangerHoverBrush"] = SystemColors.WindowTextBrush;
        resources["DangerSoftBrush"] = SystemColors.WindowBrush;
        resources["WarningBrush"] = SystemColors.WindowTextBrush;
        resources["WarningSoftBrush"] = SystemColors.WindowBrush;
        resources["SuccessBrush"] = SystemColors.WindowTextBrush;
        resources["SuccessSoftBrush"] = SystemColors.WindowBrush;
        resources["ChipBackgroundBrush"] = SystemColors.ControlBrush;
        resources["ChipTextBrush"] = SystemColors.WindowTextBrush;
        resources["TitleBarBrush"] = SystemColors.WindowBrush;
        resources["TitleBarBorderBrush"] = SystemColors.WindowTextBrush;
        resources["WindowControlHoverBrush"] = SystemColors.ControlBrush;
        resources["WindowCloseHoverBrush"] = SystemColors.HighlightBrush;
        resources["WindowClosePressedBrush"] = SystemColors.HighlightBrush;
        resources["MenuBackgroundBrush"] = SystemColors.WindowBrush;
        resources["MenuBorderBrush"] = SystemColors.WindowTextBrush;
        resources["ScrollThumbBrush"] = SystemColors.GrayTextBrush;
        resources["ScrollThumbHoverBrush"] = SystemColors.WindowTextBrush;
        resources["InputBackgroundBrush"] = SystemColors.WindowBrush;
        resources["InputBorderBrush"] = SystemColors.WindowTextBrush;
        resources["InputHoverBorderBrush"] = SystemColors.HighlightBrush;
        resources["StatusBarBrush"] = SystemColors.WindowBrush;
        resources["OverlayBrush"] = SystemColors.WindowBrush;
        return resources;
    }

    private static bool IsSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch
        {
            return false;
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int attribute,
        ref int value,
        int size);
}
