using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows.Data;
using System.Windows.Threading;
using KeyMacro.App.Localization;
using KeyMacro.App.Mvvm;
using KeyMacro.App.Services;
using KeyMacro.Core.Models;
using KeyMacro.Core.Serialization;
using KeyMacro.Core.Validation;
using KeyMacro.Infrastructure;
using KeyMacro.Windows;

namespace KeyMacro.App.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly AppController _controller;
    private readonly IDialogService _dialogs;
    private readonly ObservableCollection<MacroEditorViewModel> _macros = [];
    private readonly List<RelayCommand> _commands = [];
    private readonly ICollectionView _macrosView;
    private readonly DispatcherTimer _saveTimer;
    private MacroEditorViewModel? _selectedMacro;
    private StepRowViewModel? _selectedStep;
    private string _searchText = string.Empty;
    private string _saveStateText;
    private string _statusText;
    private bool _isDirty;
    private bool _disposed;

    public MainViewModel(AppController controller, IDialogService dialogs)
    {
        _controller = controller ?? throw new ArgumentNullException(nameof(controller));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _statusText = controller.StatusText;
        _saveStateText = Loc.Get("Main_AllSaved");

        foreach (var macro in controller.Library.Macros)
        {
            _macros.Add(CreateEditor(macro));
        }

        _macrosView = CollectionViewSource.GetDefaultView(_macros);
        _macrosView.Filter = FilterMacro;

        _saveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(650),
        };
        _saveTimer.Tick += (_, _) => SaveNow();

        RecordCommand = CreateCommand(ToggleRecording);
        PlayCommand = CreateCommand(PlaySelected, CanPlaySelected);
        StopCommand = CreateCommand(_controller.StopAll, () => IsRecording || IsPlaying);
        NewMacroCommand = CreateCommand(NewMacro, () => !IsRecording && !IsPlaying);
        DuplicateCommand = CreateCommand(DuplicateMacro, CanEditSelected);
        DeleteCommand = CreateCommand(DeleteMacro, CanEditSelected);
        SaveCommand = CreateCommand(SaveNow);
        SettingsCommand = CreateCommand(OpenSettings, () => !IsRecording);
        AboutCommand = CreateCommand(() => _dialogs.ShowAbout());
        AddDelayCommand = CreateCommand(AddDelay, CanEditSelected);
        AddTextCommand = CreateCommand(AddText, CanEditSelected);
        AddKeyCommand = CreateCommand(AddKey, CanEditSelected);
        AddLeftClickCommand = CreateCommand(() => AddClick(MouseButton.Left), CanEditSelected);
        AddRightClickCommand = CreateCommand(() => AddClick(MouseButton.Right), CanEditSelected);
        AddMiddleClickCommand = CreateCommand(() => AddClick(MouseButton.Middle), CanEditSelected);
        RemoveStepCommand = CreateCommand(RemoveStep, () => CanEditSelected() && SelectedStep is not null);
        MoveStepUpCommand = CreateCommand(() => MoveStep(-1), () => CanEditSelected() && CanMove(-1));
        MoveStepDownCommand = CreateCommand(() => MoveStep(1), () => CanEditSelected() && CanMove(1));
        EditStepCommand = CreateCommand(EditStep, () => CanEditSelected() && SelectedStep is not null);
        ExportCommand = CreateCommand(ExportLibrary, () => !IsRecording && !IsPlaying);
        ExportMacroCommand = CreateCommand(ExportSelectedMacro, () => CanEditSelected());
        ImportCommand = CreateCommand(ImportLibrary, () => !IsRecording && !IsPlaying);
        ClearSearchCommand = CreateCommand(() => SearchText = string.Empty);
        OpenDataFolderCommand = CreateCommand(() => OpenFolder(AppPaths.AppDataDirectory));
        OpenLogsCommand = CreateCommand(() => OpenFolder(AppPaths.LogsDirectory));

        controller.StateChanged += OnControllerStateChanged;
        controller.StatusChanged += OnControllerStatusChanged;
        controller.MacroRecorded += OnMacroRecorded;
        controller.LibraryChanged += OnLibraryChanged;

        SelectedMacro = _macros.FirstOrDefault();
        RefreshSummary();
    }

    public ObservableCollection<MacroEditorViewModel> Macros => _macros;

    public ICollectionView MacrosView => _macrosView;

    public ObservableCollection<StepRowViewModel> Steps { get; } = [];

    public RelayCommand RecordCommand { get; }

    public RelayCommand PlayCommand { get; }

    public RelayCommand StopCommand { get; }

    public RelayCommand NewMacroCommand { get; }

    public RelayCommand DuplicateCommand { get; }

    public RelayCommand DeleteCommand { get; }

    public RelayCommand SaveCommand { get; }

    public RelayCommand SettingsCommand { get; }

    public RelayCommand AboutCommand { get; }

    public RelayCommand AddDelayCommand { get; }

    public RelayCommand AddTextCommand { get; }

    public RelayCommand AddKeyCommand { get; }

    public RelayCommand AddLeftClickCommand { get; }

    public RelayCommand AddRightClickCommand { get; }

    public RelayCommand AddMiddleClickCommand { get; }

    public RelayCommand RemoveStepCommand { get; }

    public RelayCommand MoveStepUpCommand { get; }

    public RelayCommand MoveStepDownCommand { get; }

    public RelayCommand EditStepCommand { get; }

    public RelayCommand ExportCommand { get; }

    public RelayCommand ExportMacroCommand { get; }

    public RelayCommand ImportCommand { get; }

    public RelayCommand ClearSearchCommand { get; }

    public RelayCommand OpenDataFolderCommand { get; }

    public RelayCommand OpenLogsCommand { get; }

    public AppSettings Settings => _controller.Settings;

    public string Version { get; } =
        "v" + (Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0");

    public MacroEditorViewModel? SelectedMacro
    {
        get => _selectedMacro;
        set
        {
            if (ReferenceEquals(_selectedMacro, value))
            {
                return;
            }

            if (_isDirty)
            {
                SaveNow();
            }

            _selectedMacro = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelection));
            OnPropertyChanged(nameof(HasNoSelection));
            RebuildSteps();
            RaiseCommandStates();
        }
    }

    public StepRowViewModel? SelectedStep
    {
        get => _selectedStep;
        set
        {
            if (ReferenceEquals(_selectedStep, value))
            {
                return;
            }

            _selectedStep = value;
            OnPropertyChanged();
            RaiseCommandStates();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (!SetProperty(ref _searchText, value ?? string.Empty))
            {
                return;
            }

            _macrosView.Refresh();
            OnPropertyChanged(nameof(IsSearchEmpty));
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string SaveStateText
    {
        get => _saveStateText;
        private set => SetProperty(ref _saveStateText, value);
    }

    public string HotkeyWarning => _controller.HotkeyWarning;

    public bool HasHotkeyWarning => !string.IsNullOrWhiteSpace(HotkeyWarning);

    public string StatusHint => Settings.PanicHotkey.IsEmpty
        ? Loc.Get("Main_StatusHintNoPanic")
        : Loc.Format(
            "Main_StatusHintFormat",
            KeyNameService.Format(Settings.PanicHotkey));

    public bool IsRecording => _controller.IsRecording;

    public bool IsPlaying => _controller.IsPlaying;

    public bool IsBusy => IsRecording || IsPlaying;

    public bool CanEdit => !IsBusy;

    public bool HasSelection => SelectedMacro is not null;

    public bool HasNoSelection => SelectedMacro is null;

    public bool IsSearchEmpty =>
        _macros.Count > 0
        && !string.IsNullOrWhiteSpace(SearchText)
        && _macrosView.IsEmpty;

    public bool IsLibraryEmpty => _macros.Count == 0;

    public string MacrosSummary { get; private set; } = string.Empty;

    public string RecordButtonText => IsRecording ? Loc.Get("Main_Stop") : Loc.Get("Main_Record");

    public string PlayButtonText => Loc.Get("Main_Play");

    public bool IsIdle => !IsBusy;

    public void SaveNow()
    {
        _saveTimer.Stop();
        if (!_isDirty)
        {
            return;
        }

        try
        {
            _controller.SaveLibrary();
            _isDirty = false;
            SaveStateText = Loc.Get("Main_AllSaved");
        }
        catch (Exception exception)
        {
            SaveStateText = Loc.Get("Main_SaveFailed");
            _dialogs.ShowError(Loc.Get("Common_Error"), exception.Message);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _saveTimer.Stop();
        _controller.StateChanged -= OnControllerStateChanged;
        _controller.StatusChanged -= OnControllerStatusChanged;
        _controller.MacroRecorded -= OnMacroRecorded;
        _controller.LibraryChanged -= OnLibraryChanged;
    }

    private RelayCommand CreateCommand(Action execute, Func<bool>? canExecute = null)
    {
        var command = new RelayCommand(execute, canExecute);
        _commands.Add(command);
        return command;
    }

    private MacroEditorViewModel CreateEditor(Macro macro) => new(macro, OnMacroChanged);

    private bool FilterMacro(object item)
    {
        if (item is not MacroEditorViewModel macro)
        {
            return false;
        }

        return string.IsNullOrWhiteSpace(SearchText)
            || macro.DisplayName.Contains(SearchText.Trim(), StringComparison.CurrentCultureIgnoreCase);
    }

    private void OnControllerStateChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsRecording));
        OnPropertyChanged(nameof(IsPlaying));
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(IsIdle));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(RecordButtonText));
        OnPropertyChanged(nameof(HotkeyWarning));
        OnPropertyChanged(nameof(HasHotkeyWarning));
        OnPropertyChanged(nameof(StatusHint));
        RaiseCommandStates();
    }

    private void OnControllerStatusChanged(object? sender, string status) => StatusText = status;

    private void OnMacroRecorded(object? sender, Macro macro)
    {
        var editor = CreateEditor(macro);
        _macros.Add(editor);
        _isDirty = false;
        SaveStateText = Loc.Get("Main_AllSaved");
        SelectedMacro = editor;
        _macrosView.Refresh();
        RefreshSummary();
        OnPropertyChanged(nameof(IsLibraryEmpty));
        OnPropertyChanged(nameof(IsSearchEmpty));
    }

    private void OnLibraryChanged(object? sender, EventArgs e)
    {
        var selectedId = SelectedMacro?.Id;
        _macros.Clear();
        foreach (var macro in _controller.Library.Macros)
        {
            _macros.Add(CreateEditor(macro));
        }

        _macrosView.Refresh();
        SelectedMacro = _macros.FirstOrDefault(item => item.Id == selectedId) ?? _macros.FirstOrDefault();
        _isDirty = false;
        SaveStateText = Loc.Get("Main_AllSaved");
        RefreshSummary();
        OnPropertyChanged(nameof(IsLibraryEmpty));
        OnPropertyChanged(nameof(IsSearchEmpty));
    }

    private void OnMacroChanged(MacroEditorViewModel editor, bool hotkeyChanged)
    {
        _macrosView.Refresh();
        MarkDirty();
        RefreshSummary();
        OnPropertyChanged(nameof(IsSearchEmpty));
        if (hotkeyChanged)
        {
            _controller.RefreshMacroHotkeys();
        }
    }

    private void MarkDirty()
    {
        _isDirty = true;
        SaveStateText = Loc.Get("Main_Unsaved");
        _saveTimer.Stop();
        _saveTimer.Start();
        RaiseCommandStates();
    }

    private void ToggleRecording()
    {
        SaveNow();
        _controller.ToggleRecording();
    }

    private bool CanPlaySelected() =>
        SelectedMacro is { Macro.Steps.Count: > 0 } && !IsRecording && !IsPlaying;

    private bool CanEditSelected() => SelectedMacro is not null && !IsRecording && !IsPlaying;

    private void PlaySelected()
    {
        if (SelectedMacro is not { } editor)
        {
            return;
        }

        SaveNow();
        _controller.PlayMacro(editor.Macro);
    }

    private void NewMacro()
    {
        if (IsBusy)
        {
            return;
        }

        var name = UniqueName(Loc.Get("Main_NewMacroName"));
        var macro = new Macro
        {
            Name = name,
            Speed = _controller.Settings.DefaultSpeed,
            StartDelayMs = _controller.Settings.DefaultStartDelayMs,
        };

        _controller.Library.Macros.Add(macro);
        var editor = CreateEditor(macro);
        _macros.Add(editor);
        SelectedMacro = editor;
        _macrosView.Refresh();
        MarkDirty();
        RefreshSummary();
        OnPropertyChanged(nameof(IsLibraryEmpty));
    }

    private void DuplicateMacro()
    {
        if (!CanEditSelected() || SelectedMacro is not { } source)
        {
            return;
        }

        var clone = source.Macro.Clone();
        clone.Name = UniqueName(Loc.Format("Main_CopyName", source.DisplayName));
        var index = _macros.IndexOf(source) + 1;
        _controller.Library.Macros.Insert(index, clone);
        var editor = CreateEditor(clone);
        _macros.Insert(index, editor);
        SelectedMacro = editor;
        _macrosView.Refresh();
        MarkDirty();
        RefreshSummary();
    }

    private void DeleteMacro()
    {
        if (!CanEditSelected() || SelectedMacro is not { } editor)
        {
            return;
        }

        if (!_dialogs.Confirm(
                Loc.Get("Main_ConfirmDeleteTitle"),
                Loc.Format("Main_ConfirmDeleteText", editor.DisplayName)))
        {
            return;
        }

        var index = _macros.IndexOf(editor);
        _macros.Remove(editor);
        _controller.Library.Macros.Remove(editor.Macro);
        _controller.RefreshMacroHotkeys();
        SelectedMacro = _macros.Count == 0
            ? null
            : _macros[Math.Clamp(index, 0, _macros.Count - 1)];
        _macrosView.Refresh();
        _isDirty = true;
        MarkDirty();
        RefreshSummary();
        OnPropertyChanged(nameof(IsLibraryEmpty));
        OnPropertyChanged(nameof(IsSearchEmpty));
    }

    private void RebuildSteps(int? selectStart = null)
    {
        var previousStart = selectStart ?? SelectedStep?.StartIndex;
        Steps.Clear();
        if (SelectedMacro is not { } editor)
        {
            SelectedStep = null;
            return;
        }

        foreach (var row in StepDisplayBuilder.Build(editor.Macro.Steps))
        {
            Steps.Add(row);
        }

        SelectedStep = previousStart is { } start
            ? Steps.FirstOrDefault(row => row.StartIndex <= start && start < row.StartIndex + row.Count)
                ?? Steps.FirstOrDefault(row => row.StartIndex >= start)
                ?? Steps.LastOrDefault()
            : null;
        RaiseCommandStates();
    }

    private void AddDelay()
    {
        if (!CanEditSelected())
        {
            return;
        }

        var value = _dialogs.PromptNumber(
            Loc.Get("Prompt_DelayTitle"),
            Loc.Get("Prompt_DelayLabel"),
            100,
            0,
            MacroValidator.MaxDelayMs);
        if (value is null)
        {
            return;
        }

        InsertSteps([new DelayStep { Milliseconds = value.Value }]);
    }

    private void AddText()
    {
        if (!CanEditSelected())
        {
            return;
        }

        var text = _dialogs.PromptText(
            Loc.Get("Prompt_TextTitle"),
            Loc.Get("Prompt_TextLabel"),
            string.Empty);
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        InsertSteps([new TextStep { Text = text }]);
    }

    private void AddKey()
    {
        if (!CanEditSelected())
        {
            return;
        }

        var result = _dialogs.PromptHotkey(
            Loc.Get("Prompt_KeyTitle"),
            Loc.Get("Prompt_KeyLabel"),
            HotkeyBinding.None);
        if (!result.Accepted || result.Binding.IsEmpty)
        {
            return;
        }

        InsertSteps(CreateKeySequence(result.Binding));
    }

    private void AddClick(MouseButton button)
    {
        if (!CanEditSelected())
        {
            return;
        }

        var (x, y) = CursorInfo.GetPosition();
        InsertSteps(
        [
            new MouseButtonDownStep { Button = button, X = x, Y = y },
            new DelayStep { Milliseconds = 60 },
            new MouseButtonUpStep { Button = button, X = x, Y = y },
        ]);
    }

    private void InsertSteps(IReadOnlyList<MacroStep> steps)
    {
        if (!CanEditSelected() || SelectedMacro is not { } editor)
        {
            return;
        }

        var insertAt = SelectedStep is { } row
            ? row.StartIndex + row.Count
            : editor.Macro.Steps.Count;
        editor.Macro.Steps.InsertRange(insertAt, steps);
        editor.Macro.UpdatedAt = DateTimeOffset.UtcNow;
        editor.NotifyStepsChanged();
        RebuildSteps(insertAt);
        MarkDirty();
        RefreshSummary();
    }

    private void RemoveStep()
    {
        if (!CanEditSelected()
            || SelectedMacro is not { } editor
            || SelectedStep is not { } row)
        {
            return;
        }

        editor.Macro.Steps.RemoveRange(row.StartIndex, row.Count);
        editor.Macro.UpdatedAt = DateTimeOffset.UtcNow;
        editor.NotifyStepsChanged();
        RebuildSteps(row.StartIndex);
        MarkDirty();
        RefreshSummary();
    }

    public bool MoveStepRow(StepRowViewModel source, StepRowViewModel target, bool after)
    {
        if (!CanEditSelected()
            || SelectedMacro is not { } editor
            || ReferenceEquals(source, target))
        {
            return false;
        }

        var sourceStart = source.StartIndex;
        var block = editor.Macro.Steps.GetRange(sourceStart, source.Count);
        editor.Macro.Steps.RemoveRange(sourceStart, source.Count);

        var targetStart = target.StartIndex;
        if (targetStart > sourceStart)
        {
            targetStart -= source.Count;
        }

        var insertAt = targetStart + (after ? target.Count : 0);
        editor.Macro.Steps.InsertRange(insertAt, block);
        editor.Macro.UpdatedAt = DateTimeOffset.UtcNow;
        editor.NotifyStepsChanged();
        RebuildSteps(insertAt);
        MarkDirty();
        return true;
    }

    private bool CanMove(int direction)
    {
        if (SelectedStep is not { } row)
        {
            return false;
        }

        var index = Steps.IndexOf(row);
        return direction < 0 ? index > 0 : index >= 0 && index < Steps.Count - 1;
    }

    private void MoveStep(int direction)
    {
        if (!CanEditSelected()
            || SelectedMacro is not { } editor
            || SelectedStep is not { } row)
        {
            return;
        }

        var index = Steps.IndexOf(row);
        if (direction < 0 && index > 0)
        {
            var target = Steps[index - 1].StartIndex;
            var block = editor.Macro.Steps.GetRange(row.StartIndex, row.Count);
            editor.Macro.Steps.RemoveRange(row.StartIndex, row.Count);
            editor.Macro.Steps.InsertRange(target, block);
            RebuildSteps(target);
        }
        else if (direction > 0 && index >= 0 && index < Steps.Count - 1)
        {
            var next = Steps[index + 1];
            var target = next.StartIndex + next.Count;
            var block = editor.Macro.Steps.GetRange(row.StartIndex, row.Count);
            editor.Macro.Steps.RemoveRange(row.StartIndex, row.Count);
            editor.Macro.Steps.InsertRange(target - row.Count, block);
            RebuildSteps(target - row.Count);
        }
        else
        {
            return;
        }

        editor.Macro.UpdatedAt = DateTimeOffset.UtcNow;
        editor.NotifyStepsChanged();
        MarkDirty();
    }

    private void EditStep()
    {
        if (!CanEditSelected()
            || SelectedMacro is not { } editor
            || SelectedStep is not { } row)
        {
            return;
        }

        switch (row.Primary)
        {
            case DelayStep delay:
            {
                var value = _dialogs.PromptNumber(
                    Loc.Get("Prompt_DelayTitle"),
                    Loc.Get("Prompt_DelayLabel"),
                    delay.Milliseconds,
                    0,
                    MacroValidator.MaxDelayMs);
                if (value is null)
                {
                    return;
                }

                delay.Milliseconds = value.Value;
                break;
            }

            case TextStep text:
            {
                var value = _dialogs.PromptText(
                    Loc.Get("Prompt_TextTitle"),
                    Loc.Get("Prompt_TextLabel"),
                    text.Text);
                if (value is null)
                {
                    return;
                }

                text.Text = value;
                break;
            }

            case KeyStep key when row.Kind == StepRowKind.KeyPress:
            {
                var result = _dialogs.PromptHotkey(
                    Loc.Get("Prompt_KeyTitle"),
                    Loc.Get("Prompt_KeyLabel"),
                    new HotkeyBinding(HotkeyModifiers.None, key.VirtualKey));
                if (!result.Accepted || result.Binding.IsEmpty)
                {
                    return;
                }

                editor.Macro.Steps.RemoveRange(row.StartIndex, row.Count);
                editor.Macro.Steps.InsertRange(row.StartIndex, CreateKeySequence(result.Binding));
                break;
            }

            case KeyStep key:
            {
                var result = _dialogs.PromptHotkey(
                    Loc.Get("Prompt_KeyTitle"),
                    Loc.Get("Prompt_KeyLabel"),
                    new HotkeyBinding(HotkeyModifiers.None, key.VirtualKey));
                if (!result.Accepted || result.Binding.IsEmpty)
                {
                    return;
                }

                key.VirtualKey = result.Binding.VirtualKey;
                key.ScanCode = 0;
                key.Extended = false;
                break;
            }

            default:
                _dialogs.ShowInfo(Loc.Get("Common_Information"), Loc.Get("Main_EditClickHint"));
                return;
        }

        editor.Macro.UpdatedAt = DateTimeOffset.UtcNow;
        editor.NotifyStepsChanged();
        RebuildSteps(row.StartIndex);
        MarkDirty();
    }

    private void RefreshSummary()
    {
        var steps = _macros.Sum(macro => macro.StepCount);
        MacrosSummary = Loc.Format(
            "Main_Summary",
            Loc.Plural("Main_MacrosCount", _macros.Count),
            Loc.Plural("Main_StepsCount", steps));
        OnPropertyChanged(nameof(MacrosSummary));
    }

    private string UniqueName(string desired)
    {
        var baseName = string.IsNullOrWhiteSpace(desired) ? Loc.Get("Main_UntitledMacro") : desired.Trim();
        if (!_macros.Any(macro => string.Equals(macro.Name, baseName, StringComparison.CurrentCultureIgnoreCase)))
        {
            return baseName;
        }

        for (var index = 2; ; index++)
        {
            var candidate = $"{baseName} {index}";
            if (!_macros.Any(macro =>
                    string.Equals(macro.Name, candidate, StringComparison.CurrentCultureIgnoreCase)))
            {
                return candidate;
            }
        }
    }

    private void RaiseCommandStates()
    {
        foreach (var command in _commands)
        {
            command.RaiseCanExecuteChanged();
        }
    }

    private static IReadOnlyList<MacroStep> CreateKeySequence(HotkeyBinding binding)
    {
        var steps = new List<MacroStep>(12);
        var modifiers = new List<KeyStep>(4);
        if (binding.Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            modifiers.Add(new KeyDownStep { VirtualKey = 0xA2 });
        }

        if (binding.Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            modifiers.Add(new KeyDownStep { VirtualKey = 0xA4 });
        }

        if (binding.Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            modifiers.Add(new KeyDownStep { VirtualKey = 0xA0 });
        }

        if (binding.Modifiers.HasFlag(HotkeyModifiers.Win))
        {
            modifiers.Add(new KeyDownStep { VirtualKey = 0x5B });
        }

        foreach (var modifier in modifiers)
        {
            steps.Add(modifier.Clone());
        }

        if (modifiers.Count > 0)
        {
            steps.Add(new DelayStep { Milliseconds = 20 });
        }

        steps.Add(new KeyDownStep { VirtualKey = binding.VirtualKey });
        steps.Add(new DelayStep { Milliseconds = 60 });
        steps.Add(new KeyUpStep { VirtualKey = binding.VirtualKey });
        if (modifiers.Count > 0)
        {
            steps.Add(new DelayStep { Milliseconds = 20 });
        }

        for (var index = modifiers.Count - 1; index >= 0; index--)
        {
            steps.Add(new KeyUpStep { VirtualKey = modifiers[index].VirtualKey });
        }

        return steps;
    }

    private void OpenSettings()
    {
        if (IsRecording)
        {
            return;
        }

        var previousLanguage = _controller.Settings.Language;
        var result = _dialogs.ShowSettings(
            _controller.Settings.Clone(),
            _controller.IsAutostartEnabled,
            AppPaths.AppDataDirectory,
            AppPaths.LogsDirectory);
        if (result is null)
        {
            return;
        }

        _controller.ApplySettings(result);
        StatusText = Loc.Get("Settings_Saved");
        if (!string.Equals(previousLanguage, result.Language, StringComparison.OrdinalIgnoreCase)
            && _dialogs.ConfirmRestart())
        {
            _controller.RequestRestart();
        }
    }

    private void ExportLibrary()
    {
        var path = _dialogs.PickSaveJson(
            Loc.Get("Main_ExportTitle"),
            "keymacro-library.json");
        if (path is null)
        {
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(_controller.Library, JsonDefaults.Create());
            File.WriteAllText(path, json, new UTF8Encoding(false));
            StatusText = Loc.Format("Main_ExportDone", path);
        }
        catch (Exception exception)
        {
            _dialogs.ShowError(Loc.Get("Common_Error"), exception.Message);
        }
    }

    private void ExportSelectedMacro()
    {
        if (SelectedMacro is not { } editor)
        {
            return;
        }

        var safeName = SanitizeFileName(editor.DisplayName);
        var path = _dialogs.PickSaveJson(
            Loc.Get("Main_ExportMacroTitle"),
            safeName + ".json");
        if (path is null)
        {
            return;
        }

        try
        {
            var library = new MacroLibrary { Macros = [editor.Macro] };
            var json = JsonSerializer.Serialize(library, JsonDefaults.Create());
            File.WriteAllText(path, json, new UTF8Encoding(false));
            StatusText = Loc.Format("Main_ExportDone", path);
        }
        catch (Exception exception)
        {
            _dialogs.ShowError(Loc.Get("Common_Error"), exception.Message);
        }
    }

    private void ImportLibrary()
    {
        var path = _dialogs.PickOpenJson(Loc.Get("Main_ImportTitle"));
        if (path is null)
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(path);
            var parsed = MacroImportParser.Parse(json);
            if (parsed.Error == MacroImportError.InvalidJson)
            {
                _dialogs.ShowError(Loc.Get("Common_Error"), Loc.Get("Main_ImportInvalid"));
                return;
            }

            if (!parsed.Success)
            {
                _dialogs.ShowError(Loc.Get("Common_Error"), Loc.Get("Main_ImportEmpty"));
                return;
            }

            var imported = parsed.Macros;
            var importedText = Loc.Plural("Main_ImportCount", imported.Count);
            if (!_dialogs.Confirm(
                    Loc.Get("Main_ImportTitle"),
                    Loc.Format("Main_ImportConfirm", importedText)))
            {
                return;
            }

            foreach (var macro in imported)
            {
                macro.Id = Guid.NewGuid();
                macro.Name = UniqueName(macro.Name);
                macro.CreatedAt = DateTimeOffset.UtcNow;
                macro.UpdatedAt = DateTimeOffset.UtcNow;
                _controller.Library.Macros.Add(macro);
            }

            _isDirty = true;
            SaveNow();
            _controller.RefreshMacroHotkeys();
            OnLibraryChanged(this, EventArgs.Empty);
            StatusText = Loc.Format("Main_ImportDone", importedText);
            if (parsed.SkippedEntries > 0)
            {
                StatusText += " " + Loc.Format("Main_ImportSkipped", parsed.SkippedEntries);
            }
        }
        catch (Exception exception)
        {
            _dialogs.ShowError(Loc.Get("Common_Error"), exception.Message);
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
            _dialogs.ShowError(Loc.Get("Common_Error"), exception.Message);
        }
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var builder = new StringBuilder(name.Length);
        foreach (var character in name)
        {
            builder.Append(invalid.Contains(character) ? '_' : character);
        }

        var result = builder.ToString().Trim();
        return string.IsNullOrEmpty(result) ? "macro" : result;
    }
}
