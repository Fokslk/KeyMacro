using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using KeyMacro.App.Controls;
using KeyMacro.App.Localization;
using KeyMacro.App.Services;
using KeyMacro.Core.Models;

namespace KeyMacro.App.Views;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings;
    private readonly string _dataDirectory;
    private readonly string _logsDirectory;

    public SettingsWindow(
        AppSettings settings,
        bool autostartEnabled,
        string dataDirectory,
        string logsDirectory)
    {
        _settings = settings?.Clone() ?? new AppSettings();
        _dataDirectory = dataDirectory;
        _logsDirectory = logsDirectory;
        InitializeComponent();

        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(Width, Math.Max(MinWidth, workArea.Width - 48));
        Height = Math.Min(Height, Math.Max(MinHeight, workArea.Height - 48));

        SectionList.SelectedIndex = 0;
        ShowSection(0);

        StartupCheck.IsChecked = autostartEnabled;
        MinimizeCheck.IsChecked = _settings.MinimizeToTray;
        MouseMoveCheck.IsChecked = _settings.RecordMouseMovement;
        ThresholdBox.Text = _settings.MouseMoveThresholdPx.ToString(CultureInfo.CurrentCulture);
        CountdownBox.Text = _settings.RecordingCountdownSeconds.ToString(CultureInfo.CurrentCulture);
        MaxDelayBox.Text = _settings.MaxRecordedDelayMs.ToString(CultureInfo.CurrentCulture);
        StartDelayBox.Text = _settings.DefaultStartDelayMs.ToString(CultureInfo.CurrentCulture);
        SpeedSlider.Value = Math.Clamp(_settings.DefaultSpeed, SpeedSlider.Minimum, SpeedSlider.Maximum);
        UpdateSpeedText();
        RecordRecorder.Gesture = _settings.RecordHotkey;
        PanicRecorder.Gesture = _settings.PanicHotkey;
        SelectByTag(ThemeBox, _settings.Theme);
        SelectByTag(LanguageBox, _settings.Language);
        DataPathText.Text = dataDirectory;
        DataPathText.ToolTip = dataDirectory;
        LogsPathText.Text = logsDirectory;
        LogsPathText.ToolTip = logsDirectory;
        UpdateHotkeyHints();
    }

    public AppSettings? Result { get; private set; }

    private void OnSectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SectionList is null)
        {
            return;
        }

        ShowSection(SectionList.SelectedIndex);
    }

    private void ShowSection(int index)
    {
        if (GeneralPanel is null)
        {
            return;
        }

        GeneralPanel.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        RecordingPanel.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        PlaybackPanel.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
        DataPanel.Visibility = index == 3 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;

        if (!TryReadInt(ThresholdBox, 0, 50, Loc.Get("Settings_MouseThreshold"), out var threshold)
            || !TryReadInt(CountdownBox, 0, 10, Loc.Get("Settings_Countdown"), out var countdown)
            || !TryReadInt(MaxDelayBox, 0, 600_000, Loc.Get("Settings_MaxDelay"), out var maxDelay)
            || !TryReadInt(StartDelayBox, 0, 60_000, Loc.Get("Settings_DefaultStartDelay"), out var startDelay))
        {
            return;
        }

        var record = RecordRecorder.Gesture;
        var panic = PanicRecorder.Gesture;
        if (!record.IsEmpty && !panic.IsEmpty && record == panic)
        {
            ShowError(Loc.Get("Settings_HotkeySame"));
            return;
        }

        var result = _settings.Clone();
        result.StartWithWindows = StartupCheck.IsChecked == true;
        result.MinimizeToTray = MinimizeCheck.IsChecked == true;
        result.RecordMouseMovement = MouseMoveCheck.IsChecked == true;
        result.MouseMoveThresholdPx = threshold;
        result.RecordingCountdownSeconds = countdown;
        result.MaxRecordedDelayMs = maxDelay;
        result.DefaultStartDelayMs = startDelay;
        result.DefaultSpeed = Math.Round(SpeedSlider.Value, 2);
        result.Theme = ThemeBox.SelectedValue as string ?? "system";
        result.Language = LanguageBox.SelectedValue as string ?? AppSettings.SystemLanguage;
        result.RecordHotkey = record;
        result.PanicHotkey = panic;

        Result = result;
        DialogResult = true;
    }

    private void OnSpeedChanged(object sender, RoutedPropertyChangedEventArgs<double> e) =>
        UpdateSpeedText();

    private void UpdateSpeedText()
    {
        if (SpeedValueText is not null)
        {
            SpeedValueText.Text = SpeedSlider.Value.ToString("0.##", CultureInfo.CurrentCulture) + "x";
        }
    }

    private bool TryReadInt(TextBox box, int min, int max, string label, out int value)
    {
        var text = box.Text.Trim();
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value)
            || value < min
            || value > max)
        {
            ShowError($"{label}: {Loc.Format("Settings_InvalidNumber", min, max)}");
            box.Focus();
            box.SelectAll();
            return false;
        }

        return true;
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        ErrorText.BringIntoView();
    }

    private void OnRecordHotkeyChanged(object? sender, EventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        UpdateHotkeyHints();
    }

    private void OnPanicHotkeyChanged(object? sender, EventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        UpdateHotkeyHints();
    }

    private void UpdateHotkeyHints()
    {
        RecordHotkeyHint.Text = Loc.Get("Settings_HotkeyEmptyRecord");
        RecordHotkeyHint.Visibility = RecordRecorder.Gesture.IsEmpty
            ? Visibility.Visible
            : Visibility.Collapsed;

        PanicHotkeyHint.Text = Loc.Get("Settings_HotkeyEmptyPanic");
        PanicHotkeyHint.Visibility = PanicRecorder.Gesture.IsEmpty
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void OnValidationRequested(object? sender, HotkeyValidationEventArgs e)
    {
        if (e.IsError)
        {
            ShowError(e.Message);
        }
    }

    private void OnClearRecordHotkeyClick(object sender, RoutedEventArgs e) =>
        RecordRecorder.Clear();

    private void OnClearPanicHotkeyClick(object sender, RoutedEventArgs e) =>
        PanicRecorder.Clear();

    private void OnOpenDataClick(object sender, RoutedEventArgs e) => OpenFolder(_dataDirectory);

    private void OnOpenLogsClick(object sender, RoutedEventArgs e) => OpenFolder(_logsDirectory);

    private void OnResetDefaultsClick(object sender, RoutedEventArgs e)
    {
        var defaults = new AppSettings();
        StartupCheck.IsChecked = false;
        MinimizeCheck.IsChecked = defaults.MinimizeToTray;
        MouseMoveCheck.IsChecked = defaults.RecordMouseMovement;
        ThresholdBox.Text = defaults.MouseMoveThresholdPx.ToString(CultureInfo.CurrentCulture);
        CountdownBox.Text = defaults.RecordingCountdownSeconds.ToString(CultureInfo.CurrentCulture);
        MaxDelayBox.Text = defaults.MaxRecordedDelayMs.ToString(CultureInfo.CurrentCulture);
        StartDelayBox.Text = defaults.DefaultStartDelayMs.ToString(CultureInfo.CurrentCulture);
        SpeedSlider.Value = defaults.DefaultSpeed;
        RecordRecorder.Gesture = defaults.RecordHotkey;
        PanicRecorder.Gesture = defaults.PanicHotkey;
        SelectByTag(ThemeBox, defaults.Theme);
        SelectByTag(LanguageBox, defaults.Language);
        UpdateHotkeyHints();
    }

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        var window = new AboutWindow { Owner = this };
        window.ShowDialog();
    }

    private static void SelectByTag(ComboBox box, string tag)
    {
        foreach (var item in box.Items)
        {
            if (item is ComboBoxItem { Tag: string value }
                && string.Equals(value, tag, StringComparison.OrdinalIgnoreCase))
            {
                box.SelectedItem = item;
                return;
            }
        }

        if (box.Items.Count > 0)
        {
            box.SelectedIndex = 0;
        }
    }

    private void OpenFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{path}\"",
                UseShellExecute = false,
            });
        }
        catch (Exception exception)
        {
            ShowError(exception.Message);
        }
    }
}
