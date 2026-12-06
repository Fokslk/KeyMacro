using System.Windows.Markup;

namespace KeyMacro.App.Localization;

/// <summary>
/// XAML helper for localized text: <c>Text="{loc:Loc Main_SearchHint}"</c>.
/// </summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension : MarkupExtension
{
    public LocExtension()
    {
    }

    public LocExtension(string key) => Key = key;

    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider) => Loc.Get(Key);
}
