using System.Reflection;
using System.Windows;
using KeyMacro.App.Localization;
using KeyMacro.Infrastructure;

namespace KeyMacro.App.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0";
        VersionText.Text = $"{Loc.Get("About_Version")} {version}";
        DataPathText.Text = AppPaths.AppDataDirectory;
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
