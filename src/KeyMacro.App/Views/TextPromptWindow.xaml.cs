using System.Windows;
using KeyMacro.App.Localization;

namespace KeyMacro.App.Views;

public partial class TextPromptWindow : Window
{
    public TextPromptWindow(string title, string label, string initial)
    {
        InitializeComponent();
        Title = title;
        HeaderText.Text = title;
        LabelText.Text = label;
        InputBox.Text = initial;
        Loaded += (_, _) =>
        {
            InputBox.Focus();
            InputBox.CaretIndex = InputBox.Text.Length;
            InputBox.SelectAll();
        };
    }

    public string Value { get; private set; } = string.Empty;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(InputBox.Text))
        {
            ErrorText.Text = Loc.Get("Prompt_EmptyText");
            ErrorText.Visibility = Visibility.Visible;
            InputBox.Focus();
            return;
        }

        Value = InputBox.Text;
        DialogResult = true;
    }
}
