using System;
using Avalonia;
using Avalonia.Controls;

namespace Avalonia86.DialogBox;
public class DialogBoxSettings
{
    public string Message { get; set; }
    public string Title { get; set; }
    public string Header { get; set; }
    public string Subheader { get; set; }
    public DialogButtons Buttons { get; set; }
    public DialogIcon Icon { get; set; }
    public DialogResult DefaultButton { get; set; }
    public string Btn1 { get; set; }
    public string Btn2 { get; set; }
    public string Btn3 { get; set; }
    public bool IsChecked { get; set; }
    public string Checkbox { get; set; }
    public Exception Error { get; set; }

    public bool Banner => Header != null;
    public bool ShowBtn2 => Btn2 != null;
    public bool ShowBtn3 => Btn3 != null;
    public bool IsBtn1Default => !IsBtn2Default && !IsBtn3Default;
    public bool IsBtn2Default => ShowBtn2 && DefaultButton == Btn2Result;
    public bool IsBtn3Default => ShowBtn3 && DefaultButton == DialogResult.Cancel;
    public DialogResult Btn2Result => Buttons == DialogButtons.OkCancel ? DialogResult.Cancel : DialogResult.No;

    public Thickness Border
    {
        get
        {
            if (Banner)
                return new Thickness(0, 1);
            return new Thickness(0, 0, 0, 1);
        }
    }

#if DEBUG
    public DialogBoxSettings()
    {
        if (Design.IsDesignMode)
        {
            Title = "Information";
            Header = "Main header";
            Subheader = "Sub header";
            Message = "Hello world, here is a sentence of text.";
            Btn1 = "OK";
            Btn2 = "Cancel";
            Checkbox = "Be nice";
        }
    }
#endif
}
