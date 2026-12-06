using KeyMacro.Core.Abstractions;
using KeyMacro.Core.Models;
using KeyMacro.Core.Serialization;
using KeyMacro.Core.Settings;

namespace KeyMacro.Infrastructure.Storage;

public sealed class JsonSettingsStore : ISettingsStore
{
    private readonly JsonFileStore<AppSettings> _store;

    public JsonSettingsStore(string path, ILogger logger)
        : this(path, logger, JsonDefaults.Create())
    {
    }

    public JsonSettingsStore(
        string path,
        ILogger logger,
        System.Text.Json.JsonSerializerOptions options)
    {
        _store = new JsonFileStore<AppSettings>(
            path,
            options,
            logger ?? throw new ArgumentNullException(nameof(logger)));
    }

    public string FilePath => _store.FilePath;

    public LoadResult<AppSettings> Load()
    {
        var result = _store.Load();
        AppSettingsSanitizer.Normalize(result.Value);
        return result;
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        AppSettingsSanitizer.Normalize(settings);
        settings.SchemaVersion = AppSettings.CurrentSchemaVersion;
        _store.Save(settings);
    }
}
