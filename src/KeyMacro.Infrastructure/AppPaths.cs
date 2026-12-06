namespace KeyMacro.Infrastructure;

public static class AppPaths
{
    public const string ProductDirectoryName = "KeyMacro";

    public static string AppDataDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            ProductDirectoryName);

    public static string LocalDataDirectory =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            ProductDirectoryName);

    public static string ConfigPath => Path.Combine(AppDataDirectory, "config.json");

    public static string MacrosPath => Path.Combine(AppDataDirectory, "macros.json");

    public static string BackupsDirectory => Path.Combine(AppDataDirectory, "backups");

    public static string LogsDirectory => Path.Combine(LocalDataDirectory, "logs");

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(AppDataDirectory);
        Directory.CreateDirectory(BackupsDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }
}
