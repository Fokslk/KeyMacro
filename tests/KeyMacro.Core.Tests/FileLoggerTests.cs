using KeyMacro.Infrastructure;

namespace KeyMacro.Core.Tests;

public sealed class FileLoggerTests : IDisposable
{
    private readonly string _directory;

    public FileLoggerTests()
    {
        _directory = Path.Combine(Path.GetTempPath(), "KeyMacro.Tests", Guid.NewGuid().ToString("N"));
    }

    [Fact]
    public void WritesEntries()
    {
        var logger = new FileLogger(_directory);
        logger.Info("hello");
        logger.Warn("careful");
        logger.Error("broken", new InvalidOperationException("boom"));

        var text = File.ReadAllText(logger.FilePath);
        Assert.Contains("[INFO] hello", text);
        Assert.Contains("[WARN] careful", text);
        Assert.Contains("[ERROR] broken", text);
        Assert.Contains("boom", text);
    }

    [Fact]
    public void DisabledLoggerDoesNotWrite()
    {
        var logger = new FileLogger(_directory) { Enabled = false };
        logger.Info("hello");

        Assert.False(File.Exists(logger.FilePath));
    }

    [Fact]
    public void RotatesWhenFileIsTooLarge()
    {
        Directory.CreateDirectory(_directory);
        var logger = new FileLogger(_directory);
        File.WriteAllText(logger.FilePath, new string('x', 1_100_000));

        logger.Info("after rotation");

        Assert.True(File.Exists(Path.Combine(_directory, "keymacro.1.log")));
        Assert.True(new FileInfo(logger.FilePath).Length < 1_000_000);
        Assert.Contains("after rotation", File.ReadAllText(logger.FilePath));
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
