using System.IO;
using System.Windows;
using System.Windows.Threading;
using KeyMacro.App.Localization;
using KeyMacro.App.Services;
using KeyMacro.App.ViewModels;
using KeyMacro.App.Views;
using KeyMacro.Core.Abstractions;
using KeyMacro.Core.Models;
using KeyMacro.Core.Playback;
using KeyMacro.Core.Recording;
using KeyMacro.Infrastructure;
using KeyMacro.Infrastructure.Storage;
using KeyMacro.Windows;
using Microsoft.Win32;

namespace KeyMacro.App;

public partial class App : System.Windows.Application
{
    private FileLogger _logger = null!;
    private JsonSettingsStore _settingsStore = null!;
    private JsonMacroStore _macroStore = null!;
    private AppSettings _settings = null!;
    private MacroLibrary _library = null!;
    private SingleInstanceGuard _guard = null!;
    private AppController _controller = null!;
    private MainViewModel _viewModel = null!;
    private MainWindow _window = null!;
    private TrayService _tray = null!;
    private DialogService _dialogs = null!;
    private bool _autostart;
    private bool _forceShow;
    private bool _shuttingDown;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        ParseArguments(e.Args);
        Loc.Apply(Loc.System);

        _guard = new SingleInstanceGuard("KeyMacro");
        if (!_guard.IsFirstInstance)
        {
            _guard.Dispose();
            Shutdown();
            return;
        }

        _guard.ShowRequested += (_, _) =>
            Dispatcher.BeginInvoke(ShowMainWindow);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            _logger?.Error("Unhandled AppDomain exception", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            _logger?.Error("Unobserved task exception", args.Exception);
            args.SetObserved();
        };

        try
        {
            Initialize();
        }
        catch (Exception exception)
        {
            _logger?.Error("Fatal startup failure", exception);
            MessageBox.Show(
                Loc.Format("App_StartFailed", exception.Message),
                Loc.Get("Main_Title"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            if (!_shuttingDown && _viewModel is not null)
            {
                _viewModel.SaveNow();
                _settingsStore?.Save(_controller.Settings);
            }
        }
        catch (Exception exception)
        {
            _logger?.Error("Failed to save data on exit", exception);
        }

        _logger?.Info("KeyMacro exited.");
        base.OnExit(e);
    }

    private void Initialize()
    {
        AppPaths.EnsureDirectories();
        _logger = new FileLogger(AppPaths.LogsDirectory);
        _logger.Info("KeyMacro starting.");

        _settingsStore = new JsonSettingsStore(AppPaths.ConfigPath, _logger);
        _macroStore = new JsonMacroStore(AppPaths.MacrosPath, _logger);
        var settingsResult = _settingsStore.Load();
        _settings = settingsResult.Value;
        var macroResult = _macroStore.Load();
        _library = macroResult.Value;
        _logger.Info(
            $"Loaded {_library.Macros.Count} macros; settings status {settingsResult.Status}.");

        Loc.Apply(_settings.Language);
        ThemeService.Apply(_settings.Theme);
        EnsureDailyBackup();

        _dialogs = new DialogService();
        var autostart = new AutostartService(Environment.ProcessPath ?? string.Empty);
        var hooks = new InputHookService();
        var hotkeys = new HotkeyService();
        var recorder = new MacroRecorder();
        var player = new MacroPlayer(new InputSynthesizer());
        var overlay = new ActivityOverlayWindow();

        _controller = new AppController(
            _settings,
            _library,
            _settingsStore,
            _macroStore,
            _logger,
            autostart,
            hooks,
            hotkeys,
            recorder,
            player,
            overlay);

        _viewModel = new MainViewModel(_controller, _dialogs);
        _window = new MainWindow
        {
            DataContext = _viewModel,
        };
        MainWindow = _window;
        _window.HiddenToTray += OnHiddenToTray;
        _window.ExitRequested += (_, _) => ShutdownApplication();

        _tray = new TrayService();
        _tray.OpenRequested += (_, _) => Dispatcher.BeginInvoke(ShowMainWindow);
        _tray.RecordRequested += (_, _) => Dispatcher.BeginInvoke(() => _controller.ToggleRecording());
        _tray.StopRequested += (_, _) => Dispatcher.BeginInvoke(_controller.StopAll);
        _tray.SettingsRequested += (_, _) => Dispatcher.BeginInvoke(OpenSettings);
        _tray.AboutRequested += (_, _) => Dispatcher.BeginInvoke(() => _dialogs.ShowAbout());
        _tray.ExitRequested += (_, _) => Dispatcher.BeginInvoke(ShutdownApplication);

        _controller.StateChanged += (_, _) => UpdateTray();
        _controller.StatusChanged += (_, _) => UpdateTray();
        _controller.NotificationRequested += OnNotificationRequested;
        _controller.ShowMainWindowRequested += (_, _) =>
            Dispatcher.BeginInvoke(ShowMainWindow);
        _controller.RestartRequested += (_, _) => Dispatcher.BeginInvoke(RestartApplication);
        _controller.ExitRequested += (_, _) => Dispatcher.BeginInvoke(ShutdownApplication);

        _controller.Initialize();
        UpdateTray();

        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        if (!_autostart || _forceShow)
        {
            _window.Show();
        }

        ShowStartupNotifications(settingsResult.Status, macroResult.Status);
        _logger.Info("KeyMacro ready.");
    }

    private void ParseArguments(IReadOnlyList<string> args)
    {
        foreach (var argument in args)
        {
            switch (argument.ToLowerInvariant())
            {
                case "--autostart":
                    _autostart = true;
                    break;
                case "--show":
                    _forceShow = true;
                    break;
            }
        }
    }

    private void ShowStartupNotifications(LoadStatus settingsStatus, LoadStatus macroStatus)
    {
        if (settingsStatus == LoadStatus.RecoveredFromBackup
            || macroStatus == LoadStatus.RecoveredFromBackup)
        {
            _tray.ShowBalloon(
                Loc.Get("Tray_BalloonTitle"),
                Loc.Get("Tray_DataRecovered"),
                warning: true);
        }
        else if (settingsStatus == LoadStatus.ResetAfterCorruption
            || macroStatus == LoadStatus.ResetAfterCorruption)
        {
            _tray.ShowBalloon(
                Loc.Get("Tray_BalloonTitle"),
                Loc.Get("Tray_DataReset"),
                warning: true);
        }

        if (!string.IsNullOrWhiteSpace(_controller.HotkeyWarning))
        {
            _tray.ShowBalloon(
                Loc.Get("Tray_BalloonTitle"),
                Loc.Format("Tray_HotkeyConflicts", _controller.HotkeyWarning),
                warning: true);
        }
    }

    private void EnsureDailyBackup()
    {
        try
        {
            if (!File.Exists(AppPaths.MacrosPath))
            {
                return;
            }

            var hasToday = Directory.Exists(AppPaths.BackupsDirectory)
                && Directory.GetFiles(AppPaths.BackupsDirectory, "macros-*.json")
                    .Any(file => File.GetCreationTime(file).Date == DateTime.Today);
            if (hasToday)
            {
                return;
            }

            var service = new BackupService(AppPaths.MacrosPath, AppPaths.BackupsDirectory);
            var path = service.CreateBackup("daily");
            if (path is not null)
            {
                _logger.Info("Daily backup created: " + path);
            }
        }
        catch (Exception exception)
        {
            _logger.Warn("Could not create the daily backup: " + exception.Message);
        }
    }

    private void OnNotificationRequested(object? sender, AppNotification notification)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (notification.IsError)
            {
                if (_window is { IsVisible: true })
                {
                    MessageBox.Show(
                        _window,
                        notification.Message,
                        notification.Title,
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
                else
                {
                    MessageBox.Show(
                        notification.Message,
                        notification.Title,
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
            else
            {
                _tray.ShowBalloon(notification.Title, notification.Message, warning: true);
            }
        });
    }

    private void UpdateTray()
    {
        if (_controller is null || _tray is null)
        {
            return;
        }

        _tray.UpdateState(
            _controller.IsRecording,
            _controller.IsPlaying,
            _controller.Library.Macros.Count);
    }

    private void OpenSettings()
    {
        ShowMainWindow();
        _viewModel.SettingsCommand.Execute(null);
    }

    private void ShowMainWindow()
    {
        if (_shuttingDown)
        {
            return;
        }

        _window.ShowAndActivate();
    }

    private void OnHiddenToTray(object? sender, EventArgs e)
    {
        if (_shuttingDown || _controller.Settings.CloseToTrayHintShown)
        {
            return;
        }

        _controller.Settings.CloseToTrayHintShown = true;
        try
        {
            _settingsStore.Save(_controller.Settings);
        }
        catch (Exception exception)
        {
            _logger.Warn("Could not save the tray hint flag: " + exception.Message);
        }

        _tray.ShowBalloon(
            Loc.Get("Tray_CloseToTrayTitle"),
            Loc.Get("Tray_CloseToTrayText"));
    }

    private void OnSystemParametersChanged(
        object? sender,
        System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (!string.Equals(
                e.PropertyName,
                nameof(SystemParameters.HighContrast),
                StringComparison.Ordinal))
        {
            return;
        }

        Dispatcher.BeginInvoke(() => ThemeService.Apply(_controller.Settings.Theme));
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is not (UserPreferenceCategory.General or UserPreferenceCategory.Color)
            || Dispatcher.HasShutdownStarted)
        {
            return;
        }

        Dispatcher.BeginInvoke(() => ThemeService.Apply(_controller.Settings.Theme));
    }

    private void ShutdownApplication()
    {
        if (_shuttingDown)
        {
            return;
        }

        _shuttingDown = true;
        _logger.Info("KeyMacro shutting down.");

        try
        {
            _controller.StopAll();
            _viewModel.SaveNow();
        }
        catch (Exception exception)
        {
            _logger.Error("Could not stop activity before shutdown", exception);
        }

        _window.AllowClose = true;
        _window.Close();

        try
        {
            _settingsStore.Save(_controller.Settings);
        }
        catch (Exception exception)
        {
            _logger.Error("Could not save settings on shutdown", exception);
        }

        ReleaseResources();
        Shutdown();
    }

    private void RestartApplication()
    {
        if (_shuttingDown)
        {
            return;
        }

        _shuttingDown = true;
        _logger.Info("KeyMacro restarting.");

        try
        {
            _controller.StopAll();
            _viewModel.SaveNow();
        }
        catch (Exception exception)
        {
            _logger.Error("Could not stop activity before restart", exception);
        }

        _window.AllowClose = true;
        _window.Close();

        try
        {
            _settingsStore.Save(_controller.Settings);
        }
        catch (Exception exception)
        {
            _logger.Error("Could not save settings before restart", exception);
        }

        // Release the mutex, hooks and hotkeys before the new process starts.
        // Otherwise the new instance can see the old mutex as taken and exit.
        ReleaseResources();

        try
        {
            var executable = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(executable))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = "--show",
                    UseShellExecute = true,
                    WorkingDirectory = AppContext.BaseDirectory,
                });
            }
        }
        catch (Exception exception)
        {
            _logger.Error("Could not start a new instance", exception);
            MessageBox.Show(
                Loc.Format("App_StartFailed", exception.Message),
                Loc.Get("Main_Title"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        Shutdown();
    }

    private void ReleaseResources()
    {
        try
        {
            SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            _controller?.Dispose();
            _tray?.Dispose();
            _guard?.Dispose();
            _viewModel?.Dispose();
        }
        catch (Exception exception)
        {
            _logger?.Error("Could not release resources", exception);
        }
    }

    private void OnDispatcherUnhandledException(
        object sender,
        DispatcherUnhandledExceptionEventArgs e)
    {
        _logger?.Error("Unhandled UI exception", e.Exception);
        MessageBox.Show(
            Loc.Format("App_UnexpectedError", e.Exception.Message),
            Loc.Get("Main_Title"),
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }
}
