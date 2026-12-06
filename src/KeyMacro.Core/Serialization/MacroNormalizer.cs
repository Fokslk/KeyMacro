using KeyMacro.Core.Models;

namespace KeyMacro.Core.Serialization;

/// <summary>
/// Repairs values that can arrive as JSON <c>null</c> or as null list entries.
/// The editor and the playback planner assume non-null collections, so this is
/// applied once at the data boundary instead of scattering null checks through
/// the UI.
/// </summary>
public static class MacroNormalizer
{
    public static MacroLibrary Normalize(MacroLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);

        library.Macros ??= [];

        for (var index = library.Macros.Count - 1; index >= 0; index--)
        {
            var macro = library.Macros[index];
            if (macro is null)
            {
                library.Macros.RemoveAt(index);
                continue;
            }

            Normalize(macro);
        }

        return library;
    }

    public static Macro Normalize(Macro macro)
    {
        ArgumentNullException.ThrowIfNull(macro);

        macro.Name ??= string.Empty;
        macro.Steps ??= [];

        for (var index = macro.Steps.Count - 1; index >= 0; index--)
        {
            var step = macro.Steps[index];
            if (step is null)
            {
                macro.Steps.RemoveAt(index);
            }
        }

        foreach (var step in macro.Steps)
        {
            if (step is TextStep text)
            {
                text.Text ??= string.Empty;
            }
        }

        return macro;
    }
}
