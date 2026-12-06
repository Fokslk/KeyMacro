using KeyMacro.Core.Models;

namespace KeyMacro.App.Services;

public readonly record struct HotkeyPromptResult(bool Accepted, HotkeyBinding Binding);

public interface IDialogService
{
    bool Confirm(string title, string message);

    void ShowError(string title, string message);

    void ShowInfo(string title, string message);

    string? PromptText(string title, string label, string initial);

    int? PromptNumber(string title, string label, int initial, int min, int max);

    HotkeyPromptResult PromptHotkey(string title, string label, HotkeyBinding initial);

    AppSettings? ShowSettings(
        AppSettings settings,
        bool autostartEnabled,
        string dataDirectory,
        string logsDirectory);

    void ShowAbout();

    bool ConfirmRestart();

    string? PickOpenJson(string title);

    string? PickSaveJson(string title, string fileName);
}
