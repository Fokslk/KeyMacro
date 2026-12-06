using KeyMacro.Core.Models;

namespace KeyMacro.Core.Abstractions;

public interface ISettingsStore
{
    string FilePath { get; }

    LoadResult<AppSettings> Load();

    void Save(AppSettings settings);
}
