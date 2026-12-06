using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace KeyMacro.Infrastructure;

/// <summary>
/// Registers a per-user logon task instead of a Run key entry. The task is
/// created with the interactive token, so it needs no elevation and no stored
/// password. The legacy Run value is removed after the task is registered.
/// </summary>
public sealed class AutostartService
{
    private const string TaskName = "KeyMacro";
    private const int TaskCreateOrUpdate = 6;
    private const int TaskLogonInteractiveToken = 3;
    private const int TaskTriggerLogon = 9;
    private const int TaskActionExec = 0;
    private const string LegacyRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string LegacyValueName = "KeyMacro";

    private readonly string _executablePath;

    public AutostartService(string executablePath)
    {
        _executablePath = executablePath ?? throw new ArgumentNullException(nameof(executablePath));
    }

    public bool IsEnabled
    {
        get
        {
            try
            {
                var service = CreateService();
                try
                {
                    var folder = service.GetFolder("\\");
                    var task = folder.GetTask(TaskName);
                    return (bool)task.Enabled;
                }
                finally
                {
                    Release(service);
                }
            }
            catch
            {
                return false;
            }
        }
    }

    public void Enable()
    {
        if (string.IsNullOrWhiteSpace(_executablePath))
        {
            throw new InvalidOperationException("The executable path is not available.");
        }

        var service = CreateService();
        try
        {
            var root = service.GetFolder("\\");
            dynamic task = service.NewTask(0);
            var user = WindowsIdentity.GetCurrent().Name;
            var workingDirectory = Path.GetDirectoryName(_executablePath) ?? string.Empty;

            task.RegistrationInfo.Description =
                "KeyMacro — keyboard and mouse macro recorder";
            task.RegistrationInfo.Author = user;
            task.Principal.UserId = user;
            task.Principal.LogonType = TaskLogonInteractiveToken;
            task.Principal.RunLevel = 0;

            task.Settings.Enabled = true;
            task.Settings.AllowDemandStart = true;
            task.Settings.StartWhenAvailable = true;
            task.Settings.DisallowStartIfOnBatteries = false;
            task.Settings.StopIfGoingOnBatteries = false;
            task.Settings.ExecutionTimeLimit = "PT0S";
            task.Settings.MultipleInstances = 2;

            dynamic trigger = task.Triggers.Create(TaskTriggerLogon);
            trigger.Enabled = true;
            trigger.UserId = user;
            trigger.Delay = "PT3S";

            dynamic action = task.Actions.Create(TaskActionExec);
            action.Path = _executablePath;
            action.Arguments = "--autostart";
            action.WorkingDirectory = workingDirectory;

            root.RegisterTaskDefinition(
                TaskName,
                task,
                TaskCreateOrUpdate,
                user,
                null,
                TaskLogonInteractiveToken);

            RemoveLegacyRunEntry();
        }
        finally
        {
            Release(service);
        }
    }

    public void Disable()
    {
        try
        {
            var service = CreateService();
            try
            {
                var root = service.GetFolder("\\");
                root.DeleteTask(TaskName, 0);
            }
            finally
            {
                Release(service);
            }
        }
        catch (COMException)
        {
            // The task is already absent or Task Scheduler is unavailable.
        }
        finally
        {
            RemoveLegacyRunEntry();
        }
    }

    private static dynamic CreateService()
    {
        var type = Type.GetTypeFromProgID("Schedule.Service")
            ?? throw new InvalidOperationException("Task Scheduler is unavailable.");
        dynamic service = Activator.CreateInstance(type)
            ?? throw new InvalidOperationException("Task Scheduler is unavailable.");
        service.Connect();
        return service;
    }

    private static void RemoveLegacyRunEntry()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(LegacyRunKeyPath, writable: true);
            key?.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        }
        catch
        {
            // Migration cleanup is best-effort.
        }
    }

    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            Marshal.FinalReleaseComObject(value);
        }
    }
}
