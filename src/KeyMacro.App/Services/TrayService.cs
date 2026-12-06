using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeyMacro.App.Localization;
using Drawing = System.Drawing;

namespace KeyMacro.App.Services;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _recordItem;
    private readonly ToolStripMenuItem _stopItem;
    private readonly TrayMessageWindow _messageWindow;
    private readonly System.Windows.Forms.Timer _restoreTimer;
    private bool _disposed;
    private int _restoreAttempt;

    public TrayService()
    {
        _menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            Font = new Drawing.Font("Segoe UI", 9f),
        };

        var openItem = new ToolStripMenuItem(Loc.Get("Tray_Open"))
        {
            Font = new Drawing.Font("Segoe UI", 9f, Drawing.FontStyle.Bold),
        };
        openItem.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);

        _recordItem = new ToolStripMenuItem(Loc.Get("Tray_Record"));
        _recordItem.Click += (_, _) => RecordRequested?.Invoke(this, EventArgs.Empty);

        _stopItem = new ToolStripMenuItem(Loc.Get("Tray_Stop"))
        {
            Enabled = false,
        };
        _stopItem.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);

        var settingsItem = new ToolStripMenuItem(Loc.Get("Tray_Settings"));
        settingsItem.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);

        var aboutItem = new ToolStripMenuItem(Loc.Get("Tray_About"));
        aboutItem.Click += (_, _) => AboutRequested?.Invoke(this, EventArgs.Empty);

        var exitItem = new ToolStripMenuItem(Loc.Get("Tray_Exit"));
        exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        _menu.Items.Add(openItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_recordItem);
        _menu.Items.Add(_stopItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(settingsItem);
        _menu.Items.Add(aboutItem);
        _menu.Items.Add(exitItem);

        _icon = new NotifyIcon
        {
            Icon = TryLoadIcon(),
            Text = "KeyMacro",
            Visible = true,
            ContextMenuStrip = _menu,
        };
        _icon.DoubleClick += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        _icon.MouseClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
            {
                OpenRequested?.Invoke(this, EventArgs.Empty);
            }
        };
        _icon.BalloonTipClicked += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);

        _restoreTimer = new System.Windows.Forms.Timer { Interval = 1500 };
        _restoreTimer.Tick += (_, _) =>
        {
            _restoreTimer.Stop();
            RestoreIcon();
        };

        _messageWindow = new TrayMessageWindow(TrayMessageWindow.TaskbarCreatedMessage, OnTaskbarCreated);
    }

    public event EventHandler? OpenRequested;

    public event EventHandler? RecordRequested;

    public event EventHandler? StopRequested;

    public event EventHandler? SettingsRequested;

    public event EventHandler? AboutRequested;

    public event EventHandler? ExitRequested;

    public void UpdateState(bool recording, bool playing, int macroCount)
    {
        _recordItem.Text = recording ? Loc.Get("Tray_StopRecord") : Loc.Get("Tray_Record");
        _stopItem.Enabled = recording || playing;
        var text = Loc.Format("Tray_Tooltip", macroCount);
        UpdateTooltip(text);
    }

    public void ShowBalloon(string title, string message, bool warning = false)
    {
        try
        {
            _icon.BalloonTipTitle = title;
            _icon.BalloonTipText = message;
            _icon.BalloonTipIcon = warning ? ToolTipIcon.Warning : ToolTipIcon.Info;
            _icon.ShowBalloonTip(4000);
        }
        catch
        {
            // Balloons are best-effort on older shells.
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _restoreTimer.Stop();
        _restoreTimer.Dispose();
        _messageWindow.DestroyHandle();
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }

    private void UpdateTooltip(string text)
    {
        try
        {
            _icon.Text = text.Length <= 120 ? text : text[..120];
        }
        catch (ArgumentException)
        {
            // NotifyIcon rejects overly long tooltips on older shells.
        }
    }

    private void OnTaskbarCreated()
    {
        _restoreAttempt = 0;
        RestoreIcon();
    }

    private void RestoreIcon()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            _icon.Visible = false;
            _icon.Visible = true;
            _restoreAttempt = 0;
        }
        catch
        {
            _restoreAttempt++;
            if (_restoreAttempt < 3)
            {
                _restoreTimer.Start();
            }
        }
    }

    private static Drawing.Icon TryLoadIcon()
    {
        try
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(path))
            {
                var icon = Drawing.Icon.ExtractAssociatedIcon(path);
                if (icon is not null)
                {
                    return icon;
                }
            }
        }
        catch
        {
            // Fall back to the generic icon.
        }

        return Drawing.SystemIcons.Application;
    }

    private sealed class TrayMessageWindow : NativeWindow
    {
        public static readonly int TaskbarCreatedMessage = RegisterWindowMessage("TaskbarCreated");

        private readonly int _message;
        private readonly Action _callback;

        public TrayMessageWindow(int message, Action callback)
        {
            _message = message;
            _callback = callback;
            CreateHandle(new CreateParams
            {
                Caption = "KeyMacro.TrayListener",
                X = 0,
                Y = 0,
                Width = 0,
                Height = 0,
                Style = 0,
                ExStyle = 0,
                Parent = IntPtr.Zero,
            });
        }

        protected override void WndProc(ref Message message)
        {
            if (_message != 0 && message.Msg == _message)
            {
                _callback();
            }

            base.WndProc(ref message);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterWindowMessage(string text);
    }
}
