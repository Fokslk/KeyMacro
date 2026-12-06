using System.Text.Json;
using KeyMacro.Core.Abstractions;
using KeyMacro.Core.Serialization;
using KeyMacro.Infrastructure.Storage;

namespace KeyMacro.Core.Tests;

public sealed class JsonFileStoreTests : IDisposable
{
    private readonly string _directory;
    private readonly string _path;
    private readonly JsonSerializerOptions _options = JsonDefaults.Create();

    public JsonFileStoreTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "KeyMacro.Tests", Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_directory, "data.json");
    }

    [Fact]
    public void MissingFileReturnsDefault()
    {
        var store = CreateStore();

        var result = store.Load();

        Assert.Equal(LoadStatus.CreatedDefault, result.Status);
        Assert.Equal(string.Empty, result.Value.Value);
    }

    [Fact]
    public void SaveAndLoadRoundTrips()
    {
        var store = CreateStore();
        store.Save(new TestData { Value = "one", Number = 1 });

        var result = store.Load();

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.Equal("one", result.Value.Value);
        Assert.Equal(1, result.Value.Number);
        Assert.True(File.Exists(store.BackupPath) is false);
    }

    [Fact]
    public void SecondSaveCreatesBackup()
    {
        var store = CreateStore();
        store.Save(new TestData { Value = "one" });
        store.Save(new TestData { Value = "two" });

        Assert.True(File.Exists(store.BackupPath));
        var backup = JsonSerializer.Deserialize<TestData>(
            File.ReadAllText(store.BackupPath),
            _options);
        Assert.NotNull(backup);
        Assert.Equal("one", backup.Value);
    }

    [Fact]
    public void CorruptMainFallsBackToBackup()
    {
        var store = CreateStore();
        store.Save(new TestData { Value = "one" });
        store.Save(new TestData { Value = "two" });
        File.WriteAllText(store.FilePath, "{ broken");

        var result = store.Load();

        Assert.Equal(LoadStatus.RecoveredFromBackup, result.Status);
        Assert.Equal("one", result.Value.Value);
        Assert.Contains("one", File.ReadAllText(store.FilePath));
        Assert.NotEmpty(Directory.GetFiles(_directory, "*.corrupt-*"));
    }

    [Fact]
    public void CorruptFilesResetToDefaults()
    {
        var store = CreateStore();
        Directory.CreateDirectory(_directory);
        File.WriteAllText(store.FilePath, "{ broken");
        File.WriteAllText(store.BackupPath, "{ also broken");

        var result = store.Load();

        Assert.Equal(LoadStatus.ResetAfterCorruption, result.Status);
        Assert.Equal(string.Empty, result.Value.Value);
    }

    [Fact]
    public void EmptyMainFallsBackToBackup()
    {
        var store = CreateStore();
        store.Save(new TestData { Value = "one" });
        store.Save(new TestData { Value = "two" });
        File.WriteAllText(store.FilePath, string.Empty);

        var result = store.Load();

        Assert.Equal(LoadStatus.RecoveredFromBackup, result.Status);
        Assert.Equal("one", result.Value.Value);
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

    private JsonFileStore<TestData> CreateStore() =>
        new(_path, _options, NullLogger.Instance);

    private sealed class TestData
    {
        public string Value { get; set; } = string.Empty;

        public int Number { get; set; }
    }
}
