using System.Windows;
using KeyMacro.App.Localization;
using KeyMacro.App.Views;
using KeyMacro.Core.Models;
using Microsoft.Win32;

namespace KeyMacro.App.Services;

public sealed class DialogService : IDialogService
{
    private static Window? Owner => System.Windows.Application.Current?.MainWindow;

    public bool Confirm(string title, string message)
    {
        var owner = Owner;
        return owner is null
            ? MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
                == MessageBoxResult.Yes
            : MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
                == MessageBoxResult.Yes;
    }

    public void ShowError(string title, string message)
    {
        var owner = Owner;
        if (owner is null)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
        else
        {
            MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void ShowInfo(string title, string message)
    {
        var owner = Owner;
        if (owner is null)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show(owner, message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    public string? PromptText(string title, string label, string initial)
    {
        var window = new TextPromptWindow(title, label, initial)
        {
            Owner = Owner,
        };

        return window.ShowDialog() == true ? window.Value : null;
    }

    public int? PromptNumber(string title, string label, int initial, int min, int max)
    {
        var window = new NumberPromptWindow(title, label, initial, min, max)
        {
            Owner = Owner,
        };

        return window.ShowDialog() == true ? window.Value : null;
    }

    public HotkeyPromptResult PromptHotkey(
        string title,
        string label,
        HotkeyBinding initial)
    {
        var window = new KeyPromptWindow(title, label, initial)
        {
            Owner = Owner,
        };

        return window.ShowDialog() == true
            ? new HotkeyPromptResult(true, window.Binding)
            : new HotkeyPromptResult(false, HotkeyBinding.None);
    }

    public AppSettings? ShowSettings(
        AppSettings settings,
        bool autostartEnabled,
        string dataDirectory,
        string logsDirectory)
    {
        var window = new SettingsWindow(settings, autostartEnabled, dataDirectory, logsDirectory)
        {
            Owner = Owner,
        };

        return window.ShowDialog() == true ? window.Result : null;
    }

    public void ShowAbout()
    {
        var window = new AboutWindow
        {
            Owner = Owner,
        };

        window.ShowDialog();
    }

    public bool ConfirmRestart()
    {
        var owner = Owner;
        var result = owner is null
            ? MessageBox.Show(
                Loc.Get("Settings_RestartText"),
                Loc.Get("Settings_RestartTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question)
            : MessageBox.Show(
                owner,
                Loc.Get("Settings_RestartText"),
                Loc.Get("Settings_RestartTitle"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
        return result == MessageBoxResult.Yes;
    }

    public string? PickOpenJson(string title)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            CheckFileExists = true,
            Multiselect = false,
            Filter = Loc.Get("Common_JsonFilter"),
        };

        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public string? PickSaveJson(string title, string fileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            FileName = fileName,
            AddExtension = true,
            DefaultExt = ".json",
            Filter = Loc.Get("Common_JsonFilter"),
            OverwritePrompt = true,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        };

        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }
}
