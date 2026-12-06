using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using KeyMacro.App.Controls;
using KeyMacro.App.Localization;
using KeyMacro.App.Services;
using KeyMacro.App.ViewModels;
using KeyMacro.Core.Models;

namespace KeyMacro.App;

public partial class MainWindow : Window
{
    private const int WmGetMinMaxInfo = 0x0024;
    private const int WmSysCommand = 0x0112;
    private const int MonitorDefaultToNearest = 0x00000002;
    private const uint TpmLeftAlign = 0x0000;
    private const uint TpmReturnCmd = 0x0100;
    private const string StepDragFormat = "KeyMacro.StepRow";
    private bool _placementRestored;
    private bool _stepDragArmed;
    private Point _stepDragOrigin;
    private StepRowViewModel? _stepDragRow;

    public MainWindow()
    {
        InitializeComponent();
        RootLayout.Opacity = 0;

        // Fit the initial window into the usable area of the current display.
        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(Width, Math.Max(MinWidth, workArea.Width - 24));
        Height = Math.Min(Height, Math.Max(MinHeight, workArea.Height - 24));

        Loaded += OnLoaded;
        SourceInitialized += OnSourceInitialized;
    }

    public event EventHandler? HiddenToTray;

    public event EventHandler? ExitRequested;

    public bool AllowClose { get; set; }

    private MainViewModel? Vm => DataContext as MainViewModel;

    public void ShowAndActivate()
    {
        if (!IsVisible)
        {
            Show();
        }

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        Topmost = true;
        Topmost = false;
        SearchBox.Focus();
        Keyboard.Focus(SearchBox);
        SearchBox.SelectAll();
    }

    public void HideToTray()
    {
        Hide();
        HiddenToTray?.Invoke(this, EventArgs.Empty);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (ClickMenu is not null)
        {
            ClickMenu.DataContext = DataContext;
        }

        if (!_placementRestored && Vm is { } vm)
        {
            _placementRestored = true;
            ApplyPlacement(vm.Settings.WindowPlacement);
        }

        UpdateMaximizeButton();
        RootLayout.BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            });
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        ThemeService.ApplyChrome(this);
        var handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(handle)?.AddHook(WindowProc);
    }

    private static IntPtr WindowProc(
        IntPtr hwnd,
        int message,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (message == WmGetMinMaxInfo)
        {
            ApplyMaximizedWorkArea(hwnd, lParam);
            handled = true;
        }

        return IntPtr.Zero;
    }

    private static void ApplyMaximizedWorkArea(IntPtr hwnd, IntPtr lParam)
    {
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero)
        {
            return;
        }

        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(monitor, ref info))
        {
            return;
        }

        var work = info.Work;
        var bounds = info.Monitor;
        var minMax = Marshal.PtrToStructure<MinMaxInfo>(lParam);
        minMax.MaxPosition.X = work.Left - bounds.Left;
        minMax.MaxPosition.Y = work.Top - bounds.Top;
        minMax.MaxSize.X = work.Right - work.Left;
        minMax.MaxSize.Y = work.Bottom - work.Top;
        Marshal.StructureToPtr(minMax, lParam, fDeleteOld: false);
    }

    private void ApplyPlacement(WindowPlacement? placement)
    {
        if (placement is null)
        {
            return;
        }

        if (!double.IsNaN(placement.Left)
            && !double.IsNaN(placement.Top)
            && IsVisibleOnScreen(placement.Left, placement.Top, placement.Width))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = placement.Left;
            Top = placement.Top;
        }

        var maxWidth = Math.Max(MinWidth, SystemParameters.VirtualScreenWidth - 24);
        var maxHeight = Math.Max(MinHeight, SystemParameters.VirtualScreenHeight - 24);
        if (placement.Width >= MinWidth)
        {
            Width = Math.Min(placement.Width, maxWidth);
        }

        Height = placement.Height >= MinHeight
            ? Math.Min(placement.Height, maxHeight)
            : Math.Min(760, maxHeight);

        var virtualBottom = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight;
        if (Top + Height > virtualBottom)
        {
            Top = Math.Max(
                SystemParameters.VirtualScreenTop + 12,
                virtualBottom - Height - 12);
        }

        if (placement.Maximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    private static bool IsVisibleOnScreen(double left, double top, double width)
    {
        return left + 80 >= SystemParameters.VirtualScreenLeft
            && left + width - 80
                <= SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth
            && top >= SystemParameters.VirtualScreenTop - 10
            && top <= SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 80;
    }

    private void StorePlacement()
    {
        if (Vm is not { } vm)
        {
            return;
        }

        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;

        vm.Settings.WindowPlacement ??= new WindowPlacement();
        var placement = vm.Settings.WindowPlacement;
        placement.Left = bounds.Left;
        placement.Top = bounds.Top;
        placement.Width = bounds.Width;
        placement.Height = bounds.Height;
        placement.Maximized = WindowState == WindowState.Maximized;
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        Vm?.SaveNow();
        StorePlacement();

        if (AllowClose)
        {
            return;
        }

        e.Cancel = true;
        if (Vm?.Settings.MinimizeToTray != false)
        {
            HideToTray();
        }
        else
        {
            ExitRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        UpdateMaximizeButton();

        if (WindowState == WindowState.Minimized && Vm?.Settings.MinimizeToTray != false)
        {
            HideToTray();
            WindowState = WindowState.Normal;
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnMaximizeRestoreClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnTitleBarRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        ShowSystemMenu(e.GetPosition(this));
        e.Handled = true;
    }

    private void ShowSystemMenu(Point position)
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var menu = GetSystemMenu(handle, revert: false);
        if (menu == IntPtr.Zero)
        {
            return;
        }

        var point = PointToScreen(position);
        SetForegroundWindow(handle);
        var command = TrackPopupMenuEx(
            menu,
            TpmLeftAlign | TpmReturnCmd,
            (int)point.X,
            (int)point.Y,
            handle,
            IntPtr.Zero);
        if (command != 0)
        {
            SendMessage(handle, WmSysCommand, (IntPtr)command, IntPtr.Zero);
        }
    }

    private void UpdateMaximizeButton()
    {
        if (MaximizeButton is null || MaximizeGlyph is null)
        {
            return;
        }

        var maximized = WindowState == WindowState.Maximized;
        MaximizeGlyph.Text = maximized ? "\uE923" : "\uE922";
        var label = Loc.Get(maximized ? "Window_Restore" : "Window_Maximize");
        MaximizeButton.ToolTip = label;
        AutomationProperties.SetName(MaximizeButton, label);
    }

    private void OnAddClickClick(object sender, RoutedEventArgs e)
    {
        if (Vm is not { CanEdit: true } || ClickMenu is null)
        {
            return;
        }

        ClickMenu.DataContext = DataContext;
        ClickMenu.PlacementTarget = AddClickButton;
        ClickMenu.Placement = PlacementMode.Bottom;
        ClickMenu.IsOpen = true;
    }

    private void OnClearMacroHotkeyClick(object sender, RoutedEventArgs e)
    {
        if (Vm is not { CanEdit: true })
        {
            return;
        }

        MacroHotkeyRecorder.Clear();
        MacroHotkeyRecorder.FocusRecorder();
    }

    private void OnStepsDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Vm is { SelectedStep: not null, CanEdit: true } vm)
        {
            vm.EditStepCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnStepsPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _stepDragRow = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject)?.DataContext
            as StepRowViewModel;
        _stepDragOrigin = e.GetPosition(StepsList);
        _stepDragArmed = _stepDragRow is not null && Vm is { CanEdit: true };
    }

    private void OnStepsPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _stepDragArmed = false;
        _stepDragRow = null;
    }

    private void OnStepsPreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_stepDragArmed
            || _stepDragRow is not { } row
            || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var position = e.GetPosition(StepsList);
        if (Math.Abs(position.X - _stepDragOrigin.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(position.Y - _stepDragOrigin.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        _stepDragArmed = false;
        DragDrop.DoDragDrop(StepsList, new DataObject(StepDragFormat, row), DragDropEffects.Move);
        _stepDragRow = null;
    }

    private void OnStepsDragOver(object sender, DragEventArgs e)
    {
        e.Effects = Vm is { CanEdit: true } && e.Data.GetDataPresent(StepDragFormat)
            ? DragDropEffects.Move
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnStepsDrop(object sender, DragEventArgs e)
    {
        if (Vm is not { CanEdit: true } vm
            || e.Data.GetData(StepDragFormat) is not StepRowViewModel source
            || FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject)?.DataContext
                is not StepRowViewModel target
            || ReferenceEquals(source, target))
        {
            return;
        }

        var container = StepsList.ItemContainerGenerator.ContainerFromItem(target) as ListBoxItem;
        var after = container is not null && e.GetPosition(container).Y > container.ActualHeight / 2;
        if (vm.MoveStepRow(source, target, after))
        {
            e.Handled = true;
        }
    }

    private void OnMacrosRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject) is { } item)
        {
            item.IsSelected = true;
            item.Focus();
        }
    }

    private void OnStepsRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject) is { } item)
        {
            item.IsSelected = true;
            item.Focus();
        }
    }

    private static T? FindAncestor<T>(DependencyObject? current)
        where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
            {
                return match;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Vm is not { } vm)
        {
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Space && Keyboard.Modifiers == ModifierKeys.Alt)
        {
            ShowSystemMenu(new Point(8, 44));
            e.Handled = true;
            return;
        }

        if (key == Key.Escape)
        {
            if (Keyboard.FocusedElement is HotkeyRecorder)
            {
                return;
            }

            HideToTray();
            e.Handled = true;
            return;
        }

        if (key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
            return;
        }

        if (key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (vm.NewMacroCommand.CanExecute(null))
            {
                vm.NewMacroCommand.Execute(null);
                e.Handled = true;
            }

            return;
        }

        if (key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
        {
            vm.SaveNow();
            e.Handled = true;
            return;
        }

        if (key == Key.F5)
        {
            if (vm.PlayCommand.CanExecute(null))
            {
                vm.PlayCommand.Execute(null);
                e.Handled = true;
            }

            return;
        }

        var inTextInput = Keyboard.FocusedElement is TextBox
            or PasswordBox
            or ComboBox
            or HotkeyRecorder;

        if (key == Key.Delete && !inTextInput && vm.CanEdit)
        {
            if (StepsList.IsKeyboardFocusWithin
                && vm.RemoveStepCommand.CanExecute(null))
            {
                vm.RemoveStepCommand.Execute(null);
                e.Handled = true;
            }
            else if (MacrosList.IsKeyboardFocusWithin
                && vm.DeleteCommand.CanExecute(null))
            {
                vm.DeleteCommand.Execute(null);
                e.Handled = true;
            }

            return;
        }

        if (key == Key.F2 && vm.CanEdit && StepsList.IsKeyboardFocusWithin)
        {
            if (vm.EditStepCommand.CanExecute(null))
            {
                vm.EditStepCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    private static extern IntPtr GetSystemMenu(IntPtr hwnd, [MarshalAs(UnmanagedType.Bool)] bool revert);

    [DllImport("user32.dll")]
    private static extern uint TrackPopupMenuEx(
        IntPtr menu,
        uint flags,
        int x,
        int y,
        IntPtr hwnd,
        IntPtr parameters);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hwnd);
}
