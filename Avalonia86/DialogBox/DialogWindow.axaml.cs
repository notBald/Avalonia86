using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia86.Tools;

namespace Avalonia86.DialogBox;

public partial class DialogWindow : Window
{
    public DialogBoxSettings Settings { get => (DialogBoxSettings)DataContext; }

    /// <summary>
    /// "None" unless the user presses a button
    /// </summary>
    public DialogResult Result { get; private set; }

    public DialogWindow()
    {
        InitializeComponent();

        //Windows 10 workarround
        NativeMSG.SetDarkMode(this);

        Loaded += DialogWindow_Loaded;
    }

    private void DialogWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= DialogWindow_Loaded;

        var btn = Settings?.IsBtn2Default == true ? btn2 : Settings?.IsBtn3Default == true ? btn3 : btn1;
        btn.Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        //Same as closing the window. "No" isn't always the safe choice, so the button does not have IsCancel set.
        if (!e.Handled && e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }
    }

    private void btn1_Click(object sender, RoutedEventArgs e)
    {
        if (Settings.Buttons is DialogButtons.YesNo or DialogButtons.YesNoCancel)
            Result = Settings.IsChecked ? DialogResult.YesChecked : DialogResult.Yes;
        else
            Result = Settings.IsChecked ? DialogResult.OkChecked : DialogResult.Ok;

        Close();
    }

    private void btn2_Click(object sender, RoutedEventArgs e)
    {
        Result = Settings.Btn2Result;

        Close();
    }

    private void btn3_Click(object sender, RoutedEventArgs e)
    {
        Result = DialogResult.Cancel;

        Close();
    }
}
