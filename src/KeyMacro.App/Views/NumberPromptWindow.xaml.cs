using System.Globalization;
using System.Windows;
using System.Windows.Input;
using KeyMacro.App.Localization;

namespace KeyMacro.App.Views;

public partial class NumberPromptWindow : Window
{
    private readonly int _minimum;
    private readonly int _maximum;

    public NumberPromptWindow(string title, string label, int initial, int min, int max)
    {
        InitializeComponent();
        Title = title;
        HeaderText.Text = title;
        LabelText.Text = label;
        _minimum = min;
        _maximum = max;
        InputBox.Text = initial.ToString(CultureInfo.CurrentCulture);
        RangeText.Text = Loc.Format("Prompt_Range", min, max);
        Loaded += (_, _) =>
        {
            InputBox.Focus();
            InputBox.SelectAll();
        };
    }

    public int Value { get; private set; }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(InputBox.Text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var value)
            || value < _minimum
            || value > _maximum)
        {
            ErrorText.Text = Loc.Format("Settings_InvalidNumber", _minimum, _maximum);
            ErrorText.Visibility = Visibility.Visible;
            InputBox.Focus();
            InputBox.SelectAll();
            return;
        }

        Value = value;
        DialogResult = true;
    }

    private void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = e.Text.Any(character => !char.IsDigit(character));
    }
}
