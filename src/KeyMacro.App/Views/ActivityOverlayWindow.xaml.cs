using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using KeyMacro.App.Localization;
using KeyMacro.Core.Playback;
using KeyMacro.Core.Recording;

namespace KeyMacro.App.Views;

public partial class ActivityOverlayWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;
    private const double TopMargin = 22;

    public ActivityOverlayWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ApplyNoActivateStyle();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                PositionWindow();
            }
        };
    }

    public event EventHandler? StopRequested;

    public void ShowCountdown(int seconds)
    {
        TitleText.Text = Loc.Get("Overlay_Recording");
        SubtitleText.Text = Loc.Format("Overlay_Countdown", Math.Max(0, seconds));
        ModeGlyph.Text = "\uE916";
        ModeGlyph.Foreground = (Brush)FindResource("WarningBrush");
        ModeBadge.Background = (Brush)FindResource("WarningSoftBrush");
        Progress.Visibility = Visibility.Collapsed;
        ShowOverlay();
    }

    public void SetCountdown(int seconds)
    {
        SubtitleText.Text = Loc.Format("Overlay_Countdown", seconds);
    }

    public void ShowRecording(RecordingSnapshot snapshot)
    {
        TitleText.Text = Loc.Get("Overlay_Recording");
        ModeGlyph.Text = "\uE7C8";
        ModeGlyph.Foreground = (Brush)FindResource("DangerBrush");
        ModeBadge.Background = (Brush)FindResource("DangerSoftBrush");
        Progress.Visibility = Visibility.Collapsed;
        SetRecording(snapshot);
        ShowOverlay();
    }

    public void SetRecording(RecordingSnapshot snapshot)
    {
        var elapsed = snapshot.Elapsed;
        var time = $"{(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}";
        SubtitleText.Text = Loc.Format(
            "Overlay_RecordingStats",
            time,
            Loc.Plural("Overlay_Actions", snapshot.EventCount));
    }

    public void ShowPlayback(PlaybackProgress progress, int totalPasses)
    {
        TitleText.Text = Loc.Get("Overlay_Playing");
        ModeGlyph.Text = "\uE768";
        ModeGlyph.Foreground = (Brush)FindResource("AccentBrush");
        ModeBadge.Background = (Brush)FindResource("AccentSoftBrush");
        Progress.Visibility = totalPasses > 0 ? Visibility.Visible : Visibility.Collapsed;
        Progress.Maximum = Math.Max(1, totalPasses);
        SetPlayback(progress, totalPasses);
        ShowOverlay();
    }

    public void SetPlayback(PlaybackProgress progress, int totalPasses)
    {
        SubtitleText.Text = totalPasses > 0
            ? Loc.Format("Main_PlaybackPass", progress.CompletedPasses, totalPasses)
            : Loc.Format("Main_PlaybackInfinite", progress.CompletedPasses);
        Progress.Value = Math.Clamp(progress.CompletedPasses, 0, Progress.Maximum);
    }

    public void HideOverlay()
    {
        if (IsVisible)
        {
            Hide();
        }
    }

    private void ShowOverlay()
    {
        var appearing = !IsVisible;
        if (appearing)
        {
            Show();
        }

        PositionWindow();
        if (appearing)
        {
            Card.BeginAnimation(
                OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140))
                {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                });
        }
    }

    private void PositionWindow()
    {
        var area = SystemParameters.WorkArea;
        var width = double.IsNaN(Width) || Width <= 0 ? ActualWidth : Width;
        Left = area.Left + Math.Max(0, (area.Width - width) / 2);
        Top = area.Top + TopMargin;
    }

    private void ApplyNoActivateStyle()
    {
        var handle = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(handle, GwlExStyle);
        SetWindowLong(handle, GwlExStyle, style | WsExNoActivate | WsExToolWindow);
    }

    private void OnStopClick(object sender, RoutedEventArgs e) =>
        StopRequested?.Invoke(this, EventArgs.Empty);

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong(IntPtr hWnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong(IntPtr hWnd, int index, int newStyle);
}
