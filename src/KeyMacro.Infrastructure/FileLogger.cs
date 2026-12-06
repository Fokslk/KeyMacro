using System.Text;
using KeyMacro.Core.Abstractions;

namespace KeyMacro.Infrastructure;

public sealed class FileLogger : ILogger
{
    private const long MaxFileBytes = 1_048_576;
    private const int MaxFiles = 5;

    private readonly object _gate = new();
    private readonly string _directory;
    private readonly string _path;

    public FileLogger(string directory)
    {
        _directory = directory ?? throw new ArgumentNullException(nameof(directory));
        _path = Path.Combine(directory, "keymacro.log");
    }

    public bool Enabled { get; set; } = true;

    public string FilePath => _path;

    public void Info(string message) => Write("INFO", message, null);

    public void Warn(string message) => Write("WARN", message, null);

    public void Error(string message, Exception? exception = null) =>
        Write("ERROR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        if (!Enabled)
        {
            return;
        }

        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(_directory);
                RotateIfNeeded();
                var line = new StringBuilder()
                    .Append(DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"))
                    .Append(" [")
                    .Append(level)
                    .Append("] ")
                    .Append(message);
                if (exception is not null)
                {
                    line.AppendLine().Append(exception);
                }

                File.AppendAllText(_path, line.AppendLine().ToString(), Encoding.UTF8);
            }
            catch
            {
                // Logging must never crash the application.
            }
        }
    }

    private void RotateIfNeeded()
    {
        if (!File.Exists(_path))
        {
            return;
        }

        var info = new FileInfo(_path);
        if (info.Length < MaxFileBytes)
        {
            return;
        }

        for (var index = MaxFiles - 1; index >= 1; index--)
        {
            var source = index == 1 ? _path : Path.Combine(_directory, $"keymacro.{index - 1}.log");
            var target = Path.Combine(_directory, $"keymacro.{index}.log");
            if (!File.Exists(source))
            {
                continue;
            }

            File.Move(source, target, overwrite: true);
        }
    }
}
