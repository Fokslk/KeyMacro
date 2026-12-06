using System.Windows.Input;
using System.Windows.Threading;
using KeyMacro.App.Controls;
using KeyMacro.App.Localization;
using KeyMacro.App.ViewModels;
using KeyMacro.App.Views;
using KeyMacro.Core.Abstractions;
using KeyMacro.Core.Models;
using KeyMacro.Core.Playback;
using KeyMacro.Core.Recording;
using KeyMacro.Core.Settings;
using KeyMacro.Core.Validation;
using KeyMacro.Infrastructure;
using KeyMacro.Windows;

namespace KeyMacro.App.Services;

public sealed record AppNotification(string Title, string Message, bool IsError);

public sealed class AppController : IDisposable
{
    private const int PanicHotkeyId = 1;
    private const int RecordHotkeyId = 2;
    private const int MacroHotkeyBase = 100;

    private readonly ISettingsStore _settingsStore;
    private readonly IMacroStore _macroStore;
    private readonly ILogger _logger;
    private readonly AutostartService _autostart;
    private readonly InputHookService _hooks;
    private readonly HotkeyService _hotkeys;
    private readonly MacroRecorder _recorder;
    private readonly MacroPlayer _player;
    private readonly ActivityOverlayWindow _overlay;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _recordingTimer;
    private readonly Dictionary<int, Guid> _macroHotkeys = [];
    private CancellationTokenSource? _countdownCts;
    private CancellationTokenSource? _playCts;
    private Task? _playTask;
    private RecordingPhase _phase;
    private bool _recordingFlowActive;
    private bool _playActive;
    private bool _hotkeysStarted;
    private int _playVersion;
    private string _statusText;
    private string _hotkeyWarning = string.Empty;

    public AppController(
        AppSettings settings,
        MacroLibrary library,
        ISettingsStore settingsStore,
        IMacroStore macroStore,
        ILogger logger,
        AutostartService autostart,
        InputHookService hooks,
        HotkeyService hotkeys,
        MacroRecorder recorder,
        MacroPlayer player,
        ActivityOverlayWindow overlay)
    {
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Library = library ?? throw new ArgumentNullException(nameof(library));
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _macroStore = macroStore ?? throw new ArgumentNullException(nameof(macroStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _autostart = autostart ?? throw new ArgumentNullException(nameof(autostart));
        _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));
        _recorder = recorder ?? throw new ArgumentNullException(nameof(recorder));
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _overlay = overlay ?? throw new ArgumentNullException(nameof(overlay));
        _dispatcher = Dispatcher.CurrentDispatcher;
        _statusText = Loc.Get("Main_StatusReady");

        _overlay.StopRequested += (_, _) => StopAll();
        _recordingTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(250),
        };
        _recordingTimer.Tick += (_, _) => _overlay.SetRecording(_recorder.Snapshot());
    }

    public event EventHandler? StateChanged;

    public event EventHandler<string>? StatusChanged;

    public event EventHandler<Macro>? MacroRecorded;

    public event EventHandler? LibraryChanged;

    public event EventHandler? ShowMainWindowRequested;

    public event EventHandler? RestartRequested;

    public event EventHandler? ExitRequested;

    public event EventHandler<AppNotification>? NotificationRequested;

    public AppSettings Settings { get; private set; }

    public MacroLibrary Library { get; }

    public string StatusText => _statusText;

    public string HotkeyWarning => _hotkeyWarning;

    public bool IsRecording => _phase != RecordingPhase.Idle;

    public bool IsPlaying => _playActive;

    public bool IsAutostartEnabled
    {
        get
        {
            try
            {
                return _autostart.IsEnabled;
            }
            catch
            {
                return false;
            }
        }
    }

    public void Initialize()
    {
        _hooks.KeyboardInput += _recorder.OnKeyboard;
        _hooks.MouseInput += _recorder.OnMouse;

        try
        {
            _hooks.Start();
        }
        catch (Exception exception)
        {
            _logger.Error("Could not start input hooks", exception);
            Notify(
                Loc.Get("Common_Warning"),
                Loc.Format("Main_HookFailed", exception.Message),
                isError: false);
        }

        try
        {
            _hotkeys.HotkeyPressed += OnHotkeyPressed;
            _hotkeys.Start();
            _hotkeysStarted = true;
        }
        catch (Exception exception)
        {
            _logger.Error("Could not start the hotkey service", exception);
            Notify(
                Loc.Get("Common_Warning"),
                Loc.Format("Main_HotkeyServiceFailed", exception.Message),
                isError: false);
        }

        if (Settings.StartWithWindows)
        {
            try
            {
                _autostart.Enable();
            }
            catch (Exception exception)
            {
                _logger.Warn("Could not refresh the autostart entry: " + exception.Message);
            }
        }

        RefreshHotkeys();
    }

    public void ToggleRecording()
    {
        if (_phase != RecordingPhase.Idle)
        {
            StopRecording();
            return;
        }

        _ = BeginRecordingAsync();
    }

    public void StartRecording()
    {
        if (_phase == RecordingPhase.Idle)
        {
            _ = BeginRecordingAsync();
        }
    }

    public void StopRecording()
    {
        if (_phase == RecordingPhase.Countdown)
        {
            _countdownCts?.Cancel();
            _phase = RecordingPhase.Idle;
            _overlay.HideOverlay();
            SetStatus(Loc.Get("Main_StatusReady"));
            RaiseState();
            return;
        }

        if (_phase != RecordingPhase.Recording)
        {
            return;
        }

        _recordingTimer.Stop();
        var name = NextRecordingName();
        var macro = _recorder.Stop(name);
        _phase = RecordingPhase.Idle;
        _overlay.HideOverlay();
        TrimHotkeyArtifacts(macro);

        if (macro.Steps.Count == 0)
        {
            _logger.Info("Recording stopped without input events.");
            SetStatus(Loc.Get("Main_RecordEmpty"));
            RaiseState();
            ShowMainWindowRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        macro.Speed = Settings.DefaultSpeed;
        macro.StartDelayMs = Settings.DefaultStartDelayMs;
        Library.Macros.Add(macro);
        try
        {
            _macroStore.Save(Library);
        }
        catch (Exception exception)
        {
            _logger.Error("Could not save the recorded macro", exception);
            Notify(
                Loc.Get("Common_Error"),
                Loc.Format("Data_SaveError", exception.Message),
                isError: true);
        }

        _logger.Info($"Recorded macro '{macro.Name}' with {macro.Steps.Count} steps.");
        SetStatus(Loc.Format("Main_RecordSaved", macro.Name));
        MacroRecorded?.Invoke(this, macro);
        RaiseState();
        ShowMainWindowRequested?.Invoke(this, EventArgs.Empty);
    }

    public void PlayMacro(Macro macro)
    {
        if (macro is null)
        {
            return;
        }

        _ = PlayMacroAsync(macro);
    }

    public void StopPlayback()
    {
        if (!_playActive)
        {
            return;
        }

        _playCts?.Cancel();
        _overlay.HideOverlay();
        SetStatus(Loc.Get("Main_StatusPlaybackStopped"));
    }

    public void StopAll()
    {
        if (_phase != RecordingPhase.Idle)
        {
            StopRecording();
        }

        if (IsPlaying)
        {
            StopPlayback();
        }
    }

    public void SaveLibrary()
    {
        _macroStore.Save(Library);
    }

    public void ApplySettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var next = settings.Clone();
        AppSettingsSanitizer.Normalize(next);
        Settings = next;

        try
        {
            _settingsStore.Save(next);
        }
        catch (Exception exception)
        {
            _logger.Error("Could not save settings", exception);
            Notify(
                Loc.Get("Common_Error"),
                Loc.Format("Settings_SaveError", exception.Message),
                isError: true);
        }

        ThemeService.Apply(next.Theme);

        try
        {
            if (next.StartWithWindows)
            {
                _autostart.Enable();
            }
            else
            {
                _autostart.Disable();
            }
        }
        catch (Exception exception)
        {
            _logger.Warn("Could not change autostart: " + exception.Message);
            Notify(
                Loc.Get("Common_Warning"),
                Loc.Format("Settings_AutostartError", exception.Message),
                isError: false);
        }

        RefreshHotkeys();
        RaiseState();
    }

    public void RefreshMacroHotkeys() => RefreshHotkeys();

    public void RequestRestart() => RestartRequested?.Invoke(this, EventArgs.Empty);

    public void RequestExit() => ExitRequested?.Invoke(this, EventArgs.Empty);

    public void NotifyLibraryChanged() => LibraryChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        _countdownCts?.Cancel();
        _playCts?.Cancel();
        _recordingTimer.Stop();
        _hooks.KeyboardInput -= _recorder.OnKeyboard;
        _hooks.MouseInput -= _recorder.OnMouse;
        _hooks.Dispose();
        _hotkeys.Dispose();
        try
        {
            _overlay.Close();
        }
        catch
        {
            // The window may never have been shown.
        }
    }

    private async Task BeginRecordingAsync()
    {
        if (_recordingFlowActive)
        {
            return;
        }

        _recordingFlowActive = true;
        try
        {
            if (_playActive)
            {
                StopPlayback();
                if (_playTask is { } running)
                {
                    try
                    {
                        await running;
                    }
                    catch
                    {
                        // Playback errors are reported by its own flow.
                    }
                }
            }

            if (_phase != RecordingPhase.Idle)
            {
                return;
            }

            _countdownCts = new CancellationTokenSource();
            var token = _countdownCts.Token;
            _phase = RecordingPhase.Countdown;
            _overlay.ShowCountdown(Settings.RecordingCountdownSeconds);
            SetStatus(Loc.Get("Main_StatusRecording"));
            RaiseState();

            for (var remaining = Settings.RecordingCountdownSeconds; remaining > 0; remaining--)
            {
                _overlay.SetCountdown(remaining);
                await Task.Delay(1000, token);
            }

            token.ThrowIfCancellationRequested();
            if (_phase != RecordingPhase.Countdown)
            {
                return;
            }

            _recorder.Start(new RecorderOptions
            {
                RecordMouseMovement = Settings.RecordMouseMovement,
                MouseMoveThresholdPx = Settings.MouseMoveThresholdPx,
                MaxDelayMs = Settings.MaxRecordedDelayMs,
            });

            _phase = RecordingPhase.Recording;
            _recordingTimer.Start();
            _overlay.ShowRecording(_recorder.Snapshot());
            SetStatus(Loc.Get("Main_StatusRecording"));
            RaiseState();
            _logger.Info("Recording started.");
        }
        catch (OperationCanceledException)
        {
            // The countdown was cancelled from the overlay, tray or hotkey.
        }
        catch (Exception exception)
        {
            _logger.Error("Could not start recording", exception);
            _phase = RecordingPhase.Idle;
            _recordingTimer.Stop();
            _overlay.HideOverlay();
            SetStatus(Loc.Format("Main_RecordingError", exception.Message));
            RaiseState();
        }
        finally
        {
            _countdownCts?.Dispose();
            _countdownCts = null;
            _recordingFlowActive = false;
        }
    }

    private async Task PlayMacroAsync(Macro macro)
    {
        var version = ++_playVersion;
        if (_playTask is { } existing)
        {
            _playCts?.Cancel();
            try
            {
                await existing;
            }
            catch
            {
                // The previous run reports its own errors.
            }
        }

        if (version != _playVersion)
        {
            return;
        }

        if (_phase != RecordingPhase.Idle)
        {
            StopRecording();
        }

        var issues = MacroValidator.Validate(macro, forPlayback: true);
        if (issues.Count > 0)
        {
            Notify(
                Loc.Get("Common_Error"),
                Loc.Get("Main_PlaybackValidation") + Environment.NewLine + ValidationText.Describe(issues),
                isError: true);
            return;
        }

        _playCts = new CancellationTokenSource();
        var token = _playCts.Token;
        _playActive = true;
        var totalPasses = macro.RepeatMode switch
        {
            RepeatMode.Once => 1,
            RepeatMode.Count => macro.RepeatCount,
            _ => 0,
        };

        _overlay.ShowPlayback(new PlaybackProgress(0, totalPasses), totalPasses);
        SetStatus(Loc.Get("Main_StatusPlaying"));
        RaiseState();

        var progress = new Progress<PlaybackProgress>(value =>
        {
            _overlay.SetPlayback(value, totalPasses);
            SetStatus(value.TotalPasses > 0
                ? Loc.Format("Main_PlaybackPass", value.CompletedPasses, value.TotalPasses)
                : Loc.Format("Main_PlaybackInfinite", value.CompletedPasses));
        });

        try
        {
            _playTask = _player.PlayAsync(macro, progress, token);
            await _playTask;

            if (token.IsCancellationRequested)
            {
                SetStatus(Loc.Get("Main_StatusPlaybackStopped"));
            }
            else
            {
                _logger.Info($"Played macro '{macro.Name}'.");
                SetStatus(Loc.Get("Main_StatusPlaybackDone"));
            }
        }
        catch (OperationCanceledException)
        {
            SetStatus(Loc.Get("Main_StatusPlaybackStopped"));
        }
        catch (MacroValidationException exception)
        {
            Notify(
                Loc.Get("Common_Error"),
                Loc.Get("Main_PlaybackValidation") + Environment.NewLine
                    + ValidationText.Describe(exception),
                isError: true);
        }
        catch (InputSynthesisException exception)
        {
            _logger.Error("Input synthesis failed", exception);
            Notify(
                Loc.Get("Common_Error"),
                exception.ErrorCode == 5
                    ? Loc.Get("Main_PlaybackAccessDenied")
                    : Loc.Format("Main_PlaybackError", exception.Message),
                isError: true);
        }
        catch (Exception exception)
        {
            _logger.Error("Playback failed", exception);
            Notify(
                Loc.Get("Common_Error"),
                Loc.Format("Main_PlaybackError", exception.Message),
                isError: true);
        }
        finally
        {
            if (version == _playVersion)
            {
                _playActive = false;
                _playTask = null;
                _overlay.HideOverlay();
                _playCts?.Dispose();
                _playCts = null;
                RaiseState();
            }
        }
    }

    private void OnHotkeyPressed(int id)
    {
        _dispatcher.BeginInvoke(() =>
        {
            if (Keyboard.FocusedElement is HotkeyRecorder)
            {
                return;
            }

            if (id == PanicHotkeyId)
            {
                StopAll();
                return;
            }

            if (id == RecordHotkeyId)
            {
                ToggleRecording();
                return;
            }

            if (IsRecording || IsPlaying)
            {
                return;
            }

            if (_macroHotkeys.TryGetValue(id, out var macroId))
            {
                var macro = Library.Macros.FirstOrDefault(item => item.Id == macroId);
                if (macro is { Enabled: true })
                {
                    PlayMacro(macro);
                }
            }
        });
    }

    private void RefreshHotkeys()
    {
        _macroHotkeys.Clear();
        if (!_hotkeysStarted)
        {
            return;
        }

        _hotkeys.UnregisterAll();
        var warnings = new List<string>();

        if (!Settings.PanicHotkey.IsEmpty)
        {
            var result = _hotkeys.Register(PanicHotkeyId, Settings.PanicHotkey);
            if (!result.Success)
            {
                warnings.Add(Loc.Format(
                    "Main_HotkeyConflict",
                    KeyNameService.Format(Settings.PanicHotkey)));
            }
        }

        if (!Settings.RecordHotkey.IsEmpty)
        {
            var result = _hotkeys.Register(RecordHotkeyId, Settings.RecordHotkey);
            if (!result.Success)
            {
                warnings.Add(Loc.Format(
                    "Main_HotkeyConflict",
                    KeyNameService.Format(Settings.RecordHotkey)));
            }
        }

        var used = new HashSet<string>(StringComparer.Ordinal);
        if (!Settings.RecordHotkey.IsEmpty)
        {
            used.Add(Canonical(Settings.RecordHotkey));
        }

        if (!Settings.PanicHotkey.IsEmpty)
        {
            used.Add(Canonical(Settings.PanicHotkey));
        }

        var nextId = MacroHotkeyBase;
        foreach (var macro in Library.Macros)
        {
            if (!macro.Enabled || macro.Hotkey is not { IsEmpty: false } binding)
            {
                continue;
            }

            var key = Canonical(binding);
            if (!used.Add(key))
            {
                warnings.Add(Loc.Format(
                    "Main_MacroHotkeyConflict",
                    macro.Name,
                    KeyNameService.Format(binding)));
                continue;
            }

            var result = _hotkeys.Register(nextId, binding);
            if (result.Success)
            {
                _macroHotkeys[nextId] = macro.Id;
                nextId++;
            }
            else
            {
                warnings.Add(Loc.Format(
                    "Main_MacroHotkeyConflict",
                    macro.Name,
                    KeyNameService.Format(binding)));
            }
        }

        var warning = string.Join(" ", warnings.Distinct(StringComparer.Ordinal));
        if (!string.Equals(warning, _hotkeyWarning, StringComparison.Ordinal))
        {
            _hotkeyWarning = warning;
            if (!string.IsNullOrEmpty(warning))
            {
                _logger.Warn("Hotkey registration issues: " + warning);
            }

            RaiseState();
        }
    }

    private void TrimHotkeyArtifacts(Macro macro)
    {
        TrimArtifactTail(macro, Settings.RecordHotkey);
        TrimArtifactTail(macro, Settings.PanicHotkey);
    }

    private static void TrimArtifactTail(Macro macro, HotkeyBinding hotkey)
    {
        if (hotkey.IsEmpty)
        {
            return;
        }

        var modifierKeys = new HashSet<int>();
        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            modifierKeys.Add(0x11);
            modifierKeys.Add(0xA2);
            modifierKeys.Add(0xA3);
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            modifierKeys.Add(0x12);
            modifierKeys.Add(0xA4);
            modifierKeys.Add(0xA5);
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            modifierKeys.Add(0x10);
            modifierKeys.Add(0xA0);
            modifierKeys.Add(0xA1);
        }

        if (hotkey.Modifiers.HasFlag(HotkeyModifiers.Win))
        {
            modifierKeys.Add(0x5B);
            modifierKeys.Add(0x5C);
        }

        var hotkeyIndex = -1;
        for (var index = macro.Steps.Count - 1; index >= 0; index--)
        {
            if (macro.Steps[index] is KeyStep key && key.VirtualKey == hotkey.VirtualKey)
            {
                hotkeyIndex = index;
                break;
            }

            var step = macro.Steps[index];
            if (step is DelayStep)
            {
                continue;
            }

            if (step is KeyStep modifierKey && modifierKeys.Contains(modifierKey.VirtualKey))
            {
                continue;
            }

            break;
        }

        if (hotkeyIndex < 0)
        {
            return;
        }

        var start = hotkeyIndex;
        while (start > 0)
        {
            var previous = macro.Steps[start - 1];
            if (previous is DelayStep
                || (previous is KeyStep key && modifierKeys.Contains(key.VirtualKey)))
            {
                start--;
                continue;
            }

            break;
        }

        macro.Steps.RemoveRange(start, macro.Steps.Count - start);
    }

    private string NextRecordingName()
    {
        for (var index = 1; ; index++)
        {
            var name = Loc.Format("Main_RecordName", index);
            if (!Library.Macros.Any(macro =>
                    string.Equals(macro.Name, name, StringComparison.CurrentCultureIgnoreCase)))
            {
                return name;
            }
        }
    }

    private void SetStatus(string text)
    {
        if (string.Equals(_statusText, text, StringComparison.Ordinal))
        {
            return;
        }

        _statusText = text;
        StatusChanged?.Invoke(this, text);
    }

    private void RaiseState() => StateChanged?.Invoke(this, EventArgs.Empty);

    private void Notify(string title, string message, bool isError) =>
        NotificationRequested?.Invoke(this, new AppNotification(title, message, isError));

    private static string Canonical(HotkeyBinding binding) =>
        $"{(int)binding.Modifiers}:{binding.VirtualKey}";

    private enum RecordingPhase
    {
        Idle,
        Countdown,
        Recording,
    }
}
