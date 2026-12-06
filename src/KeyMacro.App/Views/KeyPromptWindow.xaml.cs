using System.Windows;
using KeyMacro.App.Controls;
using KeyMacro.App.Localization;
using KeyMacro.Core.Models;

namespace KeyMacro.App.Views;

public partial class KeyPromptWindow : Window
{
    public KeyPromptWindow(string title, string label, HotkeyBinding initial)
    {
        InitializeComponent();
        Title = title;
        HeaderText.Text = title;
        LabelText.Text = label;
        Recorder.Gesture = initial;
        UpdateState();
        Loaded += (_, _) => Recorder.FocusRecorder();
    }

    public HotkeyBinding Binding { get; private set; }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnGestureChanged(object? sender, EventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        UpdateState();
    }

    private void UpdateState() => OkButton.IsEnabled = !Recorder.Gesture.IsEmpty;

    private void OnClearClick(object sender, RoutedEventArgs e)
    {
        Recorder.Clear();
        Recorder.FocusRecorder();
    }

    private void OnValidationRequested(object? sender, HotkeyValidationEventArgs e)
    {
        ErrorText.Text = e.Message;
        ErrorText.Visibility = e.IsError ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        if (Recorder.Gesture.IsEmpty)
        {
            ErrorText.Text = Loc.Get("Hotkey_None");
            ErrorText.Visibility = Visibility.Visible;
            Recorder.FocusRecorder();
            return;
        }

        Binding = Recorder.Gesture;
        DialogResult = true;
    }
}
