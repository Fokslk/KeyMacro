using KeyMacro.App.Localization;
using KeyMacro.Core.Validation;

namespace KeyMacro.App.ViewModels;

public static class ValidationText
{
    public static string Describe(IReadOnlyList<MacroValidationIssue> issues)
    {
        var lines = new List<string>(issues.Count);
        foreach (var issue in issues)
        {
            var key = "Validation_" + issue.Code;
            lines.Add(issue.Value is { } value
                ? Loc.Format(key, value)
                : Loc.Get(key));
        }

        return string.Join(Environment.NewLine, lines.Distinct());
    }

    public static string Describe(MacroValidationException exception) =>
        Describe(exception.Issues);
}
