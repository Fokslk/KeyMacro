using System.Text.Json;
using KeyMacro.Core.Models;

namespace KeyMacro.Core.Serialization;

public enum MacroImportError
{
    InvalidJson,
    NoMacros,
}

public sealed record MacroImportResult(
    IReadOnlyList<Macro> Macros,
    int SkippedEntries,
    MacroImportError? Error)
{
    public bool Success => Error is null && Macros.Count > 0;
}

/// <summary>
/// Reads library exports, single-macro exports and simple arrays of macros.
/// An arbitrary JSON object is never treated as a macro: a macro root must at
/// least carry <c>name</c> or <c>steps</c>, and a library root must carry
/// <c>macros</c>. This keeps an empty library from turning into a blank macro.
/// </summary>
public static class MacroImportParser
{
    public static MacroImportResult Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Failure(MacroImportError.InvalidJson);
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var options = JsonDefaults.Create();
            var root = document.RootElement;
            var macros = new List<Macro>();
            var skipped = 0;

            switch (root.ValueKind)
            {
                case JsonValueKind.Array:
                    ReadArray(root, options, macros, ref skipped);
                    break;

                case JsonValueKind.Object:
                    if (root.TryGetProperty("macros", out var macrosElement))
                    {
                        if (macrosElement.ValueKind == JsonValueKind.Null)
                        {
                            return Failure(MacroImportError.NoMacros);
                        }

                        if (macrosElement.ValueKind != JsonValueKind.Array)
                        {
                            return Failure(MacroImportError.InvalidJson);
                        }

                        ReadArray(macrosElement, options, macros, ref skipped);
                    }
                    else if (root.TryGetProperty("name", out _) || root.TryGetProperty("steps", out _))
                    {
                        ReadMacro(root, options, macros, ref skipped);
                    }
                    else
                    {
                        return Failure(MacroImportError.NoMacros);
                    }

                    break;

                default:
                    return Failure(MacroImportError.InvalidJson);
            }

            return macros.Count == 0
                ? new MacroImportResult([], skipped, MacroImportError.NoMacros)
                : new MacroImportResult(macros, skipped, null);
        }
        catch (JsonException)
        {
            return Failure(MacroImportError.InvalidJson);
        }
        catch (NotSupportedException)
        {
            return Failure(MacroImportError.InvalidJson);
        }
    }

    private static void ReadArray(
        JsonElement array,
        JsonSerializerOptions options,
        List<Macro> macros,
        ref int skipped)
    {
        foreach (var element in array.EnumerateArray())
        {
            ReadMacro(element, options, macros, ref skipped);
        }
    }

    private static void ReadMacro(
        JsonElement element,
        JsonSerializerOptions options,
        List<Macro> macros,
        ref int skipped)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            skipped++;
            return;
        }

        Macro? macro;
        try
        {
            macro = element.Deserialize<Macro>(options);
        }
        catch (JsonException)
        {
            skipped++;
            return;
        }

        if (macro is null)
        {
            skipped++;
            return;
        }

        macros.Add(MacroNormalizer.Normalize(macro));
    }

    private static MacroImportResult Failure(MacroImportError error) =>
        new([], 0, error);
}
