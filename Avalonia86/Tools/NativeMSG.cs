using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia86.Xplat;

namespace Avalonia86.Tools;

/// <summary>
/// Intended for use before Avalonia has inizialized, and intends to be a best
/// effort to show an error message to a user. Do not use for any other purpose.
/// </summary>
internal static class NativeMSG
{
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern int MessageBox(IntPtr hWnd, String text, String caption, uint type);

    private static bool IsWindows10 { get => Environment.OSVersion.Version.Major == 10; }

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    [DllImport("DwmApi")] //System.Runtime.InteropServices
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, int[] attrValue, int attrSize);

    /// <summary>
    /// Workaround for this feature being missing from Windows 10
    /// </summary>
    public static void SetDarkMode(Window w)
    {
        if (Design.IsDesignMode)
            return;

        if (CurrentApp.IsWindows && IsWindows10 && App.Current != null)
        {
            var build = Environment.OSVersion.Version.Build;
            var attrib = (build > 18985) ? DWMWA_USE_IMMERSIVE_DARK_MODE : DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1;
            if (build > 17763)
            {
                var hwnd = w.TryGetPlatformHandle();
                if ((hwnd.Handle is { } handle))
                {
                    //The requested theme can be "Default", which means to use the same theme as Windows. The actual theme is always light or dark.
                    int useImmersiveDarkMode = (App.Current.ActualThemeVariant == ThemeVariant.Dark) ? 1 : 0;
                    DwmSetWindowAttribute(handle, attrib, [ useImmersiveDarkMode ], sizeof(int));
                }
            }
        }
    }

#if DEBUG

    /// <summary>
    /// For giving the app a nicer name in the Linux "task manager"
    /// </summary>
    [DllImport("libc")]
    public static extern int prctl(int option, string arg2, IntPtr arg3, IntPtr arg4, IntPtr arg5);
    public const int PR_SET_NAME = 15;
#endif

    /// <summary>
    /// Shows a message, and waits for the user to close it.
    /// </summary>
    /// <remarks>Never throws an exception, as then the user would not see the original error</remarks>
    public static void Msg(string message, string title)
    {
        message ??= "";

        try
        {
            if (CurrentApp.IsWindows)
                MessageBox(IntPtr.Zero, message, title, 0);
            else if (CurrentApp.IsLinux)
                LinuxMsg(message, title);
            else
            {
                //The text is given as arguments to the script, so there's no need to escape it.
                bool shown = Run("osascript",
                    "-e", "on run argv",
                    "-e", "display dialog (item 1 of argv) with title (item 2 of argv) buttons {\"OK\"} default button 1 with icon stop",
                    "-e", "end run",
                    message, title);

                if (!shown)
                    Console.Error.WriteLine($"{title}: {message}");
            }
        }
        catch (Exception e) { Console.Error.WriteLine($"{title}: {message}\n(Failed to show message box: {e.Message})"); }
    }

    #region Linux

    //There's no message box that's always there on Linux. GTK 3 is found on nearly all desktops, as programs such as Firefox
    //depend on it. If it's missing, we try the small programs that desktops have for showing messages from scripts.
    private static void LinuxMsg(string message, string title)
    {
        if (GtkMsg(message, title))
            return;

        if (Run("kdialog", "--title", title, "--error", message) || //KDE
            Run("zenity", "--error", "--no-markup", "--title=" + title, "--text=" + message) || //Gnome
            Run("xmessage", "-center", "-title", title, message)) //X11
            return;

        Console.Error.WriteLine($"{title}: {message}");
    }

    private const string GTK = "libgtk-3.so.0";
    private const int GTK_MESSAGE_ERROR = 3;
    private const int GTK_BUTTONS_OK = 1;

    [DllImport(GTK)]
    private static extern bool gtk_init_check(IntPtr argc, IntPtr argv);

    //This is a C function with a variable number of arguments, which .net does not support. But when the format is null, there
    //are no more arguments.
    [DllImport(GTK)]
    private static extern IntPtr gtk_message_dialog_new(IntPtr parent, int flags, int type, int buttons, IntPtr format);

    [DllImport(GTK)]
    private static extern void gtk_message_dialog_set_markup(IntPtr dialog, [MarshalAs(UnmanagedType.LPUTF8Str)] string text);

    [DllImport(GTK)]
    private static extern void gtk_window_set_title(IntPtr window, [MarshalAs(UnmanagedType.LPUTF8Str)] string title);

    [DllImport(GTK)]
    private static extern int gtk_dialog_run(IntPtr dialog);

    [DllImport(GTK)]
    private static extern void gtk_widget_destroy(IntPtr widget);

    [DllImport(GTK)]
    private static extern bool gtk_events_pending();

    [DllImport(GTK)]
    private static extern bool gtk_main_iteration();

    /// <returns>False if GTK is missing, or can't be used</returns>
    private static bool GtkMsg(string message, string title)
    {
        try
        {
            //Fails when there's no screen. Do not use "gtk_init", as that function closes the app when that happens.
            if (!gtk_init_check(IntPtr.Zero, IntPtr.Zero))
                return false;

            var dialog = gtk_message_dialog_new(IntPtr.Zero, 0, GTK_MESSAGE_ERROR, GTK_BUTTONS_OK, IntPtr.Zero);
            gtk_message_dialog_set_markup(dialog, SecurityElement.Escape(message));
            gtk_window_set_title(dialog, title);

            gtk_dialog_run(dialog);
            gtk_widget_destroy(dialog);

            //Without this the dialog stays on the screen until the app closes
            while (gtk_events_pending())
                gtk_main_iteration();

            return true;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException) { return false; }
    }

    #endregion

    /// <summary>
    /// Runs a program and waits for it to finish
    /// </summary>
    /// <returns>False if the program isn't installed</returns>
    private static bool Run(string program, params string[] args)
    {
        var info = new ProcessStartInfo(program) { UseShellExecute = false };
        foreach (var arg in args)
            info.ArgumentList.Add(arg);

        try
        {
            using var process = Process.Start(info);
            process.WaitForExit();
            return true;
        }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }
}
