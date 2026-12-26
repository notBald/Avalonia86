using Avalonia.Controls;
using Avalonia86.Localization;
using System;
using System.Threading.Tasks;

namespace Avalonia86.DialogBox;

/// <summary>
/// Text given to the builder must already be translated. It takes care of the titles and buttons itself.
/// </summary>
public class DialogBoxBuilder
{
    private readonly DialogBoxSettings _settings = new();
    private readonly Window _parent;

    /// <param name="w">Can be null</param>
    public DialogBoxBuilder(Window w) {  _parent = w; }

    public DialogBoxBuilder WithMessage(string message) { _settings.Message = message; return this; }

    /// <summary>
    /// Title of the window. If not set, there will be a title that fits the icon.
    /// </summary>
    public DialogBoxBuilder WithTitle(string title) { _settings.Title = title; return this; }

    /// <summary>
    /// Adds a banner at the top of the dialog. Without it, the icon is shown next to the message.
    /// </summary>
    public DialogBoxBuilder WithHeader(string header, string sub = null) { _settings.Header = header; _settings.Subheader = sub; return this; }

    /// <summary>
    /// Logs the exception, and tells the user what it says. Except when there's a sub header, as then the problem has
    /// already been explained.
    /// </summary>
    public DialogBoxBuilder WithException(Exception err) { _settings.Error = err; return this; }
    public DialogBoxBuilder WithButtons(DialogButtons buttons) { _settings.Buttons = buttons; return this; }
    public DialogBoxBuilder WithIcon(DialogIcon icon) { _settings.Icon = icon; return this; }

    /// <summary>
    /// The button that's pressed by the enter key. It's the first one when not set.
    /// </summary>
    public DialogBoxBuilder WithDefaultButton(DialogResult defaultButton) { _settings.DefaultButton = defaultButton; return this; }
    public DialogBoxBuilder WithCheckbox(string text, bool def_state = false) { _settings.Checkbox = text; _settings.IsChecked = def_state; return this; }

    /// <returns>
    /// What button the user pressed, or "None" if the user closed the dialog without pressing a button.
    /// </returns>
    public async Task<DialogResult> ShowDialog()
    {
        var s = _settings;

        if (s.Error != null)
        {
            Program.AddError(s.Message, "Unknown", s.Error);

            //Some messages already include what the exception says
            if (s.Subheader == null && !s.Message.Contains(s.Error.Message))
                s.Message += "\n\n" + s.Error.Message;
        }

        if (s.Icon == DialogIcon.None)
            s.Icon = DialogIcon.Information;

        s.Title ??= L.T(s.Icon switch
        {
            DialogIcon.Error => "Dialog.Error",
            DialogIcon.Warning => "Dialog.Warning",
            DialogIcon.Question => "Dialog.Question",
            _ => "Dialog.Information"
        });

        if (s.Buttons == DialogButtons.YesNoCancel)
            s.Btn3 = L.T("Dlg.Cancel");

        (s.Btn1, s.Btn2) = s.Buttons switch
        {
            DialogButtons.YesNo or DialogButtons.YesNoCancel => (L.T("Dialog.Yes"), L.T("Dialog.No")),
            DialogButtons.OkCancel => (L.T("Dlg.OK"), L.T("Dlg.Cancel")),
            _ => (L.T("Dlg.OK"), null)
        };

        var dlg = new DialogWindow() { DataContext = s, Icon = (_parent ?? Program.Root)?.Icon };

        //Avalonia throws an exception if the parent isn't visible, which is the case when we're minimized to the tray.
        if (_parent == null || !_parent.IsVisible)
        {
            var closed = new TaskCompletionSource<DialogResult>();

            dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            dlg.Closed += (o, e) => closed.TrySetResult(dlg.Result);
            dlg.Show();

            return await closed.Task;
        }

        dlg.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        await dlg.ShowDialog(_parent);

        return dlg.Result;
    }
}
