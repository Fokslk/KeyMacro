using KeyMacro.Core.Abstractions;
using KeyMacro.Core.Models;
using KeyMacro.Core.Serialization;

namespace KeyMacro.Infrastructure.Storage;

public sealed class JsonMacroStore : IMacroStore
{
    private readonly JsonFileStore<MacroLibrary> _store;
    private readonly ILogger _logger;

    public JsonMacroStore(string path, ILogger logger)
        : this(path, logger, JsonDefaults.Create())
    {
    }

    public JsonMacroStore(string path, ILogger logger, System.Text.Json.JsonSerializerOptions options)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _store = new JsonFileStore<MacroLibrary>(path, options, logger);
    }

    public string FilePath => _store.FilePath;

    public LoadResult<MacroLibrary> Load()
    {
        var result = _store.Load();
        var library = MacroNormalizer.Normalize(result.Value);
        if (library.SchemaVersion > MacroLibrary.CurrentSchemaVersion)
        {
            _logger.Warn(
                $"Macro file schema {library.SchemaVersion} is newer than supported "
                + $"{MacroLibrary.CurrentSchemaVersion}; keeping data as-is.");
        }
        else if (library.SchemaVersion < MacroLibrary.CurrentSchemaVersion)
        {
            library.SchemaVersion = MacroLibrary.CurrentSchemaVersion;
        }

        return result with { Value = library };
    }

    public void Save(MacroLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        MacroNormalizer.Normalize(library);
        library.SchemaVersion = MacroLibrary.CurrentSchemaVersion;
        _store.Save(library);
    }
}
