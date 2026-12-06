using KeyMacro.Core.Models;

namespace KeyMacro.Core.Abstractions;

public interface IMacroStore
{
    string FilePath { get; }

    LoadResult<MacroLibrary> Load();

    void Save(MacroLibrary library);
}
