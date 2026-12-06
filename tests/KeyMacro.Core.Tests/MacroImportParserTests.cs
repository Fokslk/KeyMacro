using KeyMacro.Core.Models;
using KeyMacro.Core.Serialization;

namespace KeyMacro.Core.Tests;

public sealed class MacroImportParserTests
{
    [Fact]
    public void EmptyObjectIsNotTreatedAsMacro()
    {
        var result = MacroImportParser.Parse("{}");

        Assert.Equal(MacroImportError.NoMacros, result.Error);
        Assert.Empty(result.Macros);
    }

    [Fact]
    public void EmptyLibraryIsNotTreatedAsSingleMacro()
    {
        var result = MacroImportParser.Parse(
            """{"schemaVersion":1,"macros":[]}""");

        Assert.Equal(MacroImportError.NoMacros, result.Error);
        Assert.Empty(result.Macros);
    }

    [Fact]
    public void ParsesSingleMacro()
    {
        var result = MacroImportParser.Parse(
            """
            {
              "name": "single",
              "steps": [
                { "type": "keyDown", "virtualKey": 65, "scanCode": 30 }
              ]
            }
            """);

        Assert.Null(result.Error);
        var macro = Assert.Single(result.Macros);
        Assert.Equal("single", macro.Name);
        Assert.Single(macro.Steps);
    }

    [Fact]
    public void ParsesLibraryAndSkipsNullEntries()
    {
        var result = MacroImportParser.Parse(
            """
            {
              "schemaVersion": 1,
              "macros": [
                {
                  "name": "kept",
                  "steps": [{ "type": "delay", "milliseconds": 10 }]
                },
                null
              ]
            }
            """);

        Assert.Null(result.Error);
        Assert.Equal(1, result.SkippedEntries);
        var macro = Assert.Single(result.Macros);
        Assert.Equal("kept", macro.Name);
    }

    [Fact]
    public void ParsesBareMacroArray()
    {
        var result = MacroImportParser.Parse(
            """
            [
              {
                "name": "one",
                "steps": [{ "type": "text", "text": "hi" }]
              },
              {
                "name": "two",
                "steps": [{ "type": "text", "text": "there" }]
              }
            ]
            """);

        Assert.Null(result.Error);
        Assert.Equal(2, result.Macros.Count);
    }

    [Fact]
    public void NullCollectionsAreNormalized()
    {
        var result = MacroImportParser.Parse(
            """
            {
              "name": "nulls",
              "steps": null
            }
            """);

        Assert.Null(result.Error);
        var macro = Assert.Single(result.Macros);
        Assert.NotNull(macro.Steps);
        Assert.Empty(macro.Steps);
        Assert.Equal("nulls", macro.Name);
    }

    [Fact]
    public void NullTextStepBecomesEmptyText()
    {
        var macro = MacroNormalizer.Normalize(new Macro
        {
            Name = "text",
            Steps = [new TextStep { Text = null! }],
        });

        var text = Assert.IsType<TextStep>(Assert.Single(macro.Steps));
        Assert.Equal(string.Empty, text.Text);
    }

    [Fact]
    public void NullMacroListBecomesEmptyLibrary()
    {
        var library = MacroNormalizer.Normalize(new MacroLibrary { Macros = null! });

        Assert.NotNull(library.Macros);
        Assert.Empty(library.Macros);
    }

    [Fact]
    public void NullLibraryEntriesAreRemoved()
    {
        var library = MacroNormalizer.Normalize(new MacroLibrary
        {
            Macros = [null!, new Macro { Name = "ok", Steps = [] }],
        });

        Assert.Single(library.Macros);
        Assert.Equal("ok", library.Macros[0].Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{ broken")]
    [InlineData("42")]
    public void InvalidInputReturnsInvalidJson(string? json)
    {
        var result = MacroImportParser.Parse(json);
        Assert.Equal(MacroImportError.InvalidJson, result.Error);
    }
}
