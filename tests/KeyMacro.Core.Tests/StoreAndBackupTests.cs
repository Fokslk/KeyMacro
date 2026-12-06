using System.Text.Json;
using KeyMacro.Core.Abstractions;
using KeyMacro.Core.Models;
using KeyMacro.Infrastructure;
using KeyMacro.Infrastructure.Storage;

namespace KeyMacro.Core.Tests;

public sealed class StoreAndBackupTests : IDisposable
{
    private readonly string _directory;

    public StoreAndBackupTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "KeyMacro.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void MacroStoreWritesCurrentSchemaVersion()
    {
        var path = Path.Combine(_directory, "macros.json");
        var store = new JsonMacroStore(path, NullLogger.Instance);
        store.Save(new MacroLibrary
        {
            SchemaVersion = 0,
            Macros = [new Macro { Name = "test", Steps = [new DelayStep()] }],
        });

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        Assert.Equal(
            MacroLibrary.CurrentSchemaVersion,
            document.RootElement.GetProperty("schemaVersion").GetInt32());
    }

    [Fact]
    public void SettingsStoreClampsInvalidValues()
    {
        var path = Path.Combine(_directory, "config.json");
        File.WriteAllText(
            path,
            """
            {
              "language": "de",
              "theme": "neon",
              "defaultSpeed": 99,
              "recordingCountdownSeconds": 99
            }
            """);

        var result = new JsonSettingsStore(path, NullLogger.Instance).Load();

        Assert.Equal(AppSettings.SystemLanguage, result.Value.Language);
        Assert.Equal("system", result.Value.Theme);
        Assert.Equal(4.0, result.Value.DefaultSpeed);
        Assert.Equal(10, result.Value.RecordingCountdownSeconds);
    }

    [Fact]
    public void BackupServiceCreatesAndTrimsBackups()
    {
        var source = Path.Combine(_directory, "macros.json");
        var backupDirectory = Path.Combine(_directory, "backups");
        File.WriteAllText(source, "{}");
        var service = new BackupService(source, backupDirectory, maxBackups: 2);

        var first = service.CreateBackup("manual");
        var second = service.CreateBackup("manual");
        var third = service.CreateBackup("manual");

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotNull(third);
        Assert.Equal(2, Directory.GetFiles(backupDirectory, "macros-*.json").Length);
    }

    [Fact]
    public void MacroStoreNormalizesNullCollections()
    {
        var path = Path.Combine(_directory, "macros-null.json");
        File.WriteAllText(
            path,
            """
            {
              "schemaVersion": 1,
              "macros": [
                { "name": "null steps", "steps": null }
              ]
            }
            """);

        var result = new JsonMacroStore(path, NullLogger.Instance).Load();

        Assert.Equal(LoadStatus.Loaded, result.Status);
        var macro = Assert.Single(result.Value.Macros);
        Assert.Equal("null steps", macro.Name);
        Assert.NotNull(macro.Steps);
        Assert.Empty(macro.Steps);
    }

    [Fact]
    public void BackupServiceIgnoresMissingSource()
    {
        var service = new BackupService(
            Path.Combine(_directory, "missing.json"),
            Path.Combine(_directory, "backups"));

        Assert.Null(service.CreateBackup("manual"));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
        }
    }
}
