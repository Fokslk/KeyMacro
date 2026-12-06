using KeyMacro.Core.Models;

namespace KeyMacro.App.ViewModels;

public enum StepRowKind
{
    Single,
    KeyPress,
    Click,
}

public sealed class StepRowViewModel
{
    public StepRowViewModel(
        int startIndex,
        int count,
        MacroStep primary,
        StepRowKind kind,
        string glyph,
        string typeText,
        string actionText,
        string delayText,
        string toolTip)
    {
        StartIndex = startIndex;
        Count = count;
        Primary = primary;
        Kind = kind;
        Glyph = glyph;
        TypeText = typeText;
        ActionText = actionText;
        DelayText = delayText;
        ToolTip = toolTip;
    }

    public int StartIndex { get; }

    public string Number => Count > 1
        ? $"{StartIndex + 1}\u2013{StartIndex + Count}"
        : (StartIndex + 1).ToString();

    public int Count { get; }

    public MacroStep Primary { get; }

    public StepRowKind Kind { get; }

    public string Glyph { get; }

    public string TypeText { get; }

    public string ActionText { get; }

    public string DelayText { get; }

    public string ToolTip { get; }

    public string AutomationName => string.IsNullOrEmpty(DelayText)
        ? $"{Number}. {ActionText}"
        : $"{Number}. {ActionText}. {DelayText}";

    public bool HasDelay => !string.IsNullOrEmpty(DelayText);

    public bool IsDelay => Primary is DelayStep;

    public bool IsText => Primary is TextStep;

    public bool IsKey => Primary is KeyStep;

    public bool IsClick => Kind == StepRowKind.Click;
}
