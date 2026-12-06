using KeyMacro.App.Localization;
using KeyMacro.App.Mvvm;
using KeyMacro.Core.Models;
using KeyMacro.Core.Validation;

namespace KeyMacro.App.ViewModels;

public sealed class MacroEditorViewModel : ObservableObject
{
    private readonly Action<MacroEditorViewModel, bool> _changed;

    public MacroEditorViewModel(Macro macro, Action<MacroEditorViewModel, bool> changed)
    {
        Macro = macro ?? throw new ArgumentNullException(nameof(macro));
        _changed = changed;
    }

    public Macro Macro { get; }

    public Guid Id => Macro.Id;

    public string Name
    {
        get => Macro.Name;
        set
        {
            var normalized = value ?? string.Empty;
            if (Macro.Name == normalized)
            {
                return;
            }

            Macro.Name = normalized;
            Macro.UpdatedAt = DateTimeOffset.UtcNow;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DisplayName));
            _changed(this, false);
        }
    }

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Macro.Name) ? Loc.Get("Main_UntitledMacro") : Macro.Name;

    public bool Enabled
    {
        get => Macro.Enabled;
        set
        {
            if (Macro.Enabled == value)
            {
                return;
            }

            Macro.Enabled = value;
            Macro.UpdatedAt = DateTimeOffset.UtcNow;
            OnPropertyChanged();
            _changed(this, true);
        }
    }

    public HotkeyBinding Hotkey
    {
        get => Macro.Hotkey ?? HotkeyBinding.None;
        set
        {
            HotkeyBinding? next = value.IsEmpty ? null : value;
            if (Nullable.Equals(Macro.Hotkey, next))
            {
                return;
            }

            Macro.Hotkey = next;
            Macro.UpdatedAt = DateTimeOffset.UtcNow;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HotkeyText));
            OnPropertyChanged(nameof(HasHotkey));
            _changed(this, true);
        }
    }

    public string HotkeyText => KeyNameService.Format(Hotkey);

    public bool HasHotkey => !Hotkey.IsEmpty;

    public double Speed
    {
        get => Macro.Speed;
        set
        {
            var normalized = Math.Round(Math.Clamp(value, MacroValidator.MinSpeed, MacroValidator.MaxSpeed), 2);
            if (Math.Abs(Macro.Speed - normalized) < 0.001)
            {
                return;
            }

            Macro.Speed = normalized;
            Macro.UpdatedAt = DateTimeOffset.UtcNow;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SpeedText));
            _changed(this, false);
        }
    }

    public string SpeedText => Macro.Speed.ToString("0.##") + "x";

    public RepeatMode RepeatMode
    {
        get => Macro.RepeatMode;
        set
        {
            if (Macro.RepeatMode == value)
            {
                return;
            }

            Macro.RepeatMode = value;
            Macro.UpdatedAt = DateTimeOffset.UtcNow;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsRepeatCountEnabled));
            _changed(this, false);
        }
    }

    public bool IsRepeatCountEnabled => Macro.RepeatMode == RepeatMode.Count;

    public int RepeatCount
    {
        get => Macro.RepeatCount;
        set
        {
            var normalized = Math.Clamp(value, MacroValidator.MinRepeatCount, MacroValidator.MaxRepeatCount);
            if (Macro.RepeatCount == normalized)
            {
                return;
            }

            Macro.RepeatCount = normalized;
            Macro.UpdatedAt = DateTimeOffset.UtcNow;
            OnPropertyChanged();
            _changed(this, false);
        }
    }

    public int StartDelayMs
    {
        get => Macro.StartDelayMs;
        set
        {
            var normalized = Math.Clamp(value, 0, 60_000);
            if (Macro.StartDelayMs == normalized)
            {
                return;
            }

            Macro.StartDelayMs = normalized;
            Macro.UpdatedAt = DateTimeOffset.UtcNow;
            OnPropertyChanged();
            _changed(this, false);
        }
    }

    public int StepCount => Macro.Steps.Count;

    public string StepCountText => Loc.Plural("Main_StepsCount", Macro.Steps.Count);

    public bool HasSteps => Macro.Steps.Count > 0;

    public bool HasNoSteps => Macro.Steps.Count == 0;

    public string StatusText => Macro.Enabled ? Loc.Get("Main_Enabled") : Loc.Get("Main_Disabled");

    public void NotifyStepsChanged()
    {
        OnPropertyChanged(nameof(StepCount));
        OnPropertyChanged(nameof(StepCountText));
        OnPropertyChanged(nameof(HasSteps));
        OnPropertyChanged(nameof(HasNoSteps));
    }

    public void NotifyLanguageChanged()
    {
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StepCountText));
        OnPropertyChanged(nameof(HotkeyText));
    }
}
