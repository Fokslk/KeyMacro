using System.Globalization;
using System.Text;

namespace KeyMacro.Infrastructure;

public sealed class BackupService
{
    private readonly string _sourceFile;
    private readonly string _backupDirectory;
    private readonly int _maxBackups;

    public BackupService(string sourceFile, string backupDirectory, int maxBackups = 20)
    {
        _sourceFile = sourceFile ?? throw new ArgumentNullException(nameof(sourceFile));
        _backupDirectory = backupDirectory ?? throw new ArgumentNullException(nameof(backupDirectory));
        _maxBackups = Math.Max(1, maxBackups);
    }

    public string? CreateBackup(string reason)
    {
        if (!File.Exists(_sourceFile))
        {
            return null;
        }

        Directory.CreateDirectory(_backupDirectory);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var suffix = Sanitize(reason);
        var fileName = string.IsNullOrEmpty(suffix)
            ? $"macros-{stamp}.json"
            : $"macros-{stamp}-{suffix}.json";
        var target = Path.Combine(_backupDirectory, fileName);

        var attempt = 1;
        while (File.Exists(target))
        {
            target = Path.Combine(_backupDirectory, $"macros-{stamp}-{attempt++}.json");
        }

        File.Copy(_sourceFile, target);
        Trim();
        return target;
    }

    private void Trim()
    {
        var files = new DirectoryInfo(_backupDirectory)
            .GetFiles("macros-*.json")
            .OrderByDescending(file => file.CreationTimeUtc)
            .ToList();

        foreach (var file in files.Skip(_maxBackups))
        {
            try
            {
                file.Delete();
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    private static string Sanitize(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        foreach (var character in reason.Trim().ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                builder.Append(character);
            }
            else if (character is '-' or '_' && builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        var result = builder.ToString().Trim('-');
        return result.Length > 32 ? result[..32] : result;
    }
}
