using KeyMacro.Core.Models;

namespace KeyMacro.App.Services;

public interface IAppCommands
{
    event EventHandler? StateChanged;

    AppSettings Settings { get; }

    bool IsRecording { get; }

    bool IsPlaying { get; }

    string StatusText { get; }

    void StartRecording();

    void StopRecording();

    void PlayMacro(Macro macro);

    void StopPlayback();

    void OpenSettings();

    void ShowAbout();

    void NotifyLibraryChanged();

    bool SaveSettings(AppSettings settings);

    void Restart();

    void Exit();
}
