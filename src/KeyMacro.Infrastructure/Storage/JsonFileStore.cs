using System.Text;
using System.Text.Json;
using KeyMacro.Core.Abstractions;

namespace KeyMacro.Infrastructure.Storage;

public sealed class JsonFileStore<T>
    where T : class, new()
{
    private readonly JsonSerializerOptions _options;
    private readonly ILogger _logger;

    public JsonFileStore(string path, JsonSerializerOptions options, ILogger logger)
    {
        FilePath = path ?? throw new ArgumentNullException(nameof(path));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public string FilePath { get; }

    public string BackupPath => FilePath + ".bak";

    public LoadResult<T> Load()
    {
        var mainExists = File.Exists(FilePath);
        var backupExists = File.Exists(BackupPath);

        if (!mainExists && !backupExists)
        {
            return new LoadResult<T>(new T(), LoadStatus.CreatedDefault);
        }

        if (mainExists && TryLoad(FilePath, out var value))
        {
            return new LoadResult<T>(value, LoadStatus.Loaded);
        }

        if (mainExists)
        {
            _logger.Warn($"Failed to read {FilePath}; trying {BackupPath}.");
        }

        if (backupExists && TryLoad(BackupPath, out var backup))
        {
            Quarantine(FilePath);
            TryRestoreBackup();
            _logger.Warn($"Recovered {FilePath} from {BackupPath}.");
            return new LoadResult<T>(backup, LoadStatus.RecoveredFromBackup);
        }

        if (mainExists || backupExists)
        {
            Quarantine(FilePath);
            Quarantine(BackupPath);
            _logger.Error($"Both {FilePath} and {BackupPath} are unreadable; starting with defaults.");
            return new LoadResult<T>(new T(), LoadStatus.ResetAfterCorruption);
        }

        return new LoadResult<T>(new T(), LoadStatus.CreatedDefault);
    }

    public void Save(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryPath = FilePath + ".tmp";
        var json = JsonSerializer.Serialize(value, _options);
        using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
        {
            writer.Write(json);
            writer.Flush();
            stream.Flush(flushToDisk: true);
        }

        if (File.Exists(FilePath))
        {
            File.Replace(temporaryPath, FilePath, BackupPath, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(temporaryPath, FilePath);
        }
    }

    private bool TryLoad(string path, out T value)
    {
        value = new T();
        try
        {
            var json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            var result = JsonSerializer.Deserialize<T>(json, _options);
            if (result is null)
            {
                return false;
            }

            value = result;
            return true;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or JsonException
            or NotSupportedException)
        {
            _logger.Warn($"Could not read {path}: {exception.Message}");
            return false;
        }
    }

    private void TryRestoreBackup()
    {
        try
        {
            File.Copy(BackupPath, FilePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.Warn($"Could not restore {FilePath} from backup: {exception.Message}");
        }
    }

    private void Quarantine(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        var target = path + ".corrupt-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff");
        try
        {
            File.Move(path, target);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.Warn($"Could not quarantine {path}: {exception.Message}");
        }
    }
}
