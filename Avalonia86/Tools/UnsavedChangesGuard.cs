using Avalonia.Controls;
using Avalonia.Input;
using Avalonia86.DialogBox;
using Avalonia86.Localization;
using System;
using System.Threading.Tasks;

namespace Avalonia86.Tools;

/// <summary>
/// Asks the user what to do when a window with unsaved changes is about to close.
/// </summary>
internal sealed class UnsavedChangesGuard
{
    private readonly Window _window;
    private readonly Func<bool> _has_changes;
    private readonly Func<Task<bool>> _save;

    private bool _can_close, _is_asking;

    /// <param name="save">Must return false if the changes were not saved. The window will then stay open.</param>
    public UnsavedChangesGuard(Window window, Func<bool> has_changes, Func<Task<bool>> save)
    {
        _window = window;
        _has_changes = has_changes;
        _save = save;

        window.Closing += Window_Closing;
    }

    /// <summary>
    /// Makes the escape key work like closing the window. For windows where the cancel button discards the changes without
    /// asking. That button must not have IsCancel set.
    /// </summary>
    public UnsavedChangesGuard CloseOnEscape()
    {
        _window.KeyDown += (s, e) =>
        {
            if (!e.Handled && e.Key == Key.Escape)
            {
                e.Handled = true;
                _window.Close();
            }
        };

        return this;
    }

    /// <summary>
    /// Closes the window without asking
    /// </summary>
    public void Close(DialogResult result)
    {
        _can_close = true;
        _window.Close(result);
    }

    private async void Window_Closing(object sender, WindowClosingEventArgs e)
    {
        if (_can_close || !_has_changes())
            return;

        //Must be done before the first await, otherwise the window will close.
        e.Cancel = true;

        if (_is_asking)
            return;
        _is_asking = true;

        try
        {
            var result = await new DialogBoxBuilder(_window)
                .WithHeader(L.T("Msg.UnsavedChanges"))
                .WithMessage(L.T("Msg.UnsavedChangesBody"))
                .WithIcon(DialogIcon.Question)
                .WithButtons(DialogButtons.YesNoCancel)
                .ShowDialog();

            if (result == DialogResult.No)
                Close(DialogResult.Cancel);
            else if (result == DialogResult.Yes && await _save())
                Close(DialogResult.Ok);
        }
        finally { _is_asking = false; }
    }
}
