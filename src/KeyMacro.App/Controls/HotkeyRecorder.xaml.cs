using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using KeyMacro.App.Localization;
using KeyMacro.Core.Models;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace KeyMacro.App.Controls;

public sealed class HotkeyValidationEventArgs : EventArgs
{
    public HotkeyValidationEventArgs(string message, bool isError)
    {
        Message = message;
        IsError = isError;
    }

    public string Message { get; }

    public bool IsError { get; }
}

public partial class HotkeyRecorder : UserControl
{
    public static readonly DependencyProperty GestureProperty = DependencyProperty.Register(
        nameof(Gesture),
        typeof(HotkeyBinding),
        typeof(HotkeyRecorder),
        new FrameworkPropertyMetadata(
            HotkeyBinding.None,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnGesturePropertyChanged));

    private HotkeyBinding _gestureBeforeEdit;
    private bool _isRecording;

    public HotkeyRecorder()
    {
        InitializeComponent();
        PreviewKeyDown += OnPreviewKeyDown;
        GotKeyboardFocus += (_, _) =>
        {
            _gestureBeforeEdit = Gesture;
            _isRecording = false;
            UpdateFocusVisual();
        };
        LostKeyboardFocus += (_, _) =>
        {
            _isRecording = false;
            UpdateFocusVisual();
        };
        IsEnabledChanged += (_, _) => UpdateFocusVisual();
        UpdateText();
        UpdateFocusVisual();
    }

    public event EventHandler? GestureChanged;

    public event EventHandler<HotkeyValidationEventArgs>? ValidationRequested;

    public HotkeyBinding Gesture
    {
        get => (HotkeyBinding)(GetValue(GestureProperty) ?? HotkeyBinding.None);
        set => SetValue(GestureProperty, value);
    }

    public void Clear() => Gesture = HotkeyBinding.None;

    public void FocusRecorder()
    {
        Focus();
        Keyboard.Focus(this);
    }

    private static void OnGesturePropertyChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs args)
    {
        var recorder = (HotkeyRecorder)dependencyObject;
        recorder.UpdateText();
        recorder.GestureChanged?.Invoke(recorder, EventArgs.Empty);
    }

    private void OnChromeMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        FocusRecorder();
        e.Handled = true;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            _isRecording = true;
            e.Handled = true;
            return;
        }

        if (key == Key.Escape && _isRecording)
        {
            Gesture = _gestureBeforeEdit;
            _isRecording = false;
            e.Handled = true;
            return;
        }

        if (key == Key.Tab && Keyboard.Modifiers == ModifierKeys.None)
        {
            if (_isRecording)
            {
                ValidationRequested?.Invoke(
                    this,
                    new HotkeyValidationEventArgs(Loc.Get("Hotkey_TabInvalid"), isError: true));
                e.Handled = true;
            }

            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.None && key is Key.Back or Key.Delete)
        {
            Gesture = HotkeyBinding.None;
            _isRecording = false;
            e.Handled = true;
            return;
        }

        if (key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            _isRecording = false;
            return;
        }

        var virtualKey = KeyInterop.VirtualKeyFromKey(key);
        if (virtualKey == 0)
        {
            return;
        }

        Gesture = new HotkeyBinding(ToModifiers(Keyboard.Modifiers), virtualKey);
        _isRecording = false;
        e.Handled = true;
    }

    private void UpdateText()
    {
        if (Gesture.IsEmpty)
        {
            GestureText.Text = string.Empty;
            PlaceholderText.Visibility = Visibility.Visible;
            return;
        }

        GestureText.Text = KeyNameService.Format(Gesture);
        PlaceholderText.Visibility = Visibility.Collapsed;
    }

    private void UpdateFocusVisual()
    {
        if (FocusRing is null || Chrome is null)
        {
            return;
        }

        var focused = IsKeyboardFocusWithin && IsEnabled;
        FocusRing.BorderBrush = focused
            ? (Brush)FindResource("FocusRingBrush")
            : Brushes.Transparent;
        Chrome.BorderBrush = focused
            ? (Brush)FindResource("AccentBrush")
            : (Brush)FindResource("InputBorderBrush");
    }

    private static HotkeyModifiers ToModifiers(ModifierKeys keys)
    {
        var modifiers = HotkeyModifiers.None;
        if (keys.HasFlag(ModifierKeys.Control))
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if (keys.HasFlag(ModifierKeys.Alt))
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        if (keys.HasFlag(ModifierKeys.Shift))
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        if (keys.HasFlag(ModifierKeys.Windows))
        {
            modifiers |= HotkeyModifiers.Win;
        }

        return modifiers;
    }
}
