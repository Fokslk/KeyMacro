namespace KeyMacro.Core.Abstractions;

public enum LoadStatus
{
    Loaded,
    CreatedDefault,
    RecoveredFromBackup,
    ResetAfterCorruption,
}

public sealed record LoadResult<T>(T Value, LoadStatus Status);
