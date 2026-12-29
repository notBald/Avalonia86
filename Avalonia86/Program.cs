using Avalonia;
using Avalonia.Threading;
using Avalonia86.Core;
using Avalonia86.Tools;
using Avalonia86.Views;
using Avalonia86.Xplat;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reactive.Concurrency;
using static System.Net.Mime.MediaTypeNames;

namespace Avalonia86;

internal static class Program
{
    //Get command line arguments
    public static string[] Args;

    //For grouping windows together in Win7+ taskbar
    private static readonly string AppId = "Avalonia.86Box";

    public static readonly string LogFile = GetLogFile();
    private static string GetLogFile()
    {
        const string appName = "Avalonia86";

        if (AppSettings.Settings.EnableLogging) 
        {
            var p = AppSettings.Settings.LogPath;

            if (Directory.Exists(p))
            {
                return Path.Combine(p, appName + ".log");
            }

            if (OperatingSystem.IsWindows())
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), appName, "app.log");

            if (OperatingSystem.IsMacOS())
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "Library", "Logs", appName, "app.log");

            if (OperatingSystem.IsLinux())
            {
                string stateHome = Environment.GetEnvironmentVariable("XDG_STATE_HOME");

                if (!string.IsNullOrEmpty(stateHome))
                {
                    return Path.Combine(stateHome, appName, "app.log");
                }
                else
                {
                    return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), ".local", "state", appName, "app.log");
                }
            }

        }

        return null;
    }

    internal static frmMain Root;

    public readonly static List<ErrorMsg> ErrorLog = new List<ErrorMsg>();

    public class ErrorMsg
    {
        public string Msg { get; private set; }
        public string Method { get; private set; }
        public Exception Ex { get; private set; }

        public ErrorMsg(string msg, string met, Exception ex)
        {
            Msg = msg;
            Method = met;
            Ex = ex;
        }
    }

    public static void AddError(string message, string method, Exception ex)
    {
        if (message == null || method == null || ex == null)
            throw new ArgumentNullException();

        ErrorLog.Add(new ErrorMsg(message, method, ex));
    }

    public static void WriteLog(string message)
    {
        if (LogFile != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogFile)!);
            File.AppendAllText(LogFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}\n");
        }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        WriteLog("App started");

        //Causes current app to determine startup path
        if (CurrentApp.IsLinux)
        {
#if DEBUG
            // Set the process name on Linux
            NativeMSG.prctl(NativeMSG.PR_SET_NAME, "Avalonia86", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
#endif
        }

        try
        {
            //Causes the databases to load.
            if (!Core.DBStore.HasDatabase || !Tools.HWDB.HasDatabase)
            {
                //System.IO.File.AppendAllText("/tmp/avalonia86_debug.log", "Leaving the app because of DB.\n");
                return -1;
            }
        }
        catch (TypeInitializationException e)
        {
            Exception ex = e.InnerException ?? e;

            Console.WriteLine(ex.Message);

            NativeMSG.Msg(ex.Message, "Database init failed");

            return -1;
        }

        //System.IO.File.AppendAllText("/tmp/avalonia86_debug.log", "DB is GO.\n");

        try
        {

            Args = args;

            Platforms.Shell.PrepareAppId(AppId);
            var startIt = BuildAvaloniaApp(args);

            //Check if it is the very first and only instance running.
            //If it's not, we need to restore and focus the existing window, 
            //as well as pass on any potential command line arguments
            if (CheckRunningManagerAndAbort(args, frmMain.WindowTitle))
            {
                //System.IO.File.AppendAllText("/tmp/avalonia86_debug.log", "Instance check.\n");
                return -1;
            }

            //System.IO.File.AppendAllText("/tmp/avalonia86_debug.log", "Starting.\n");

            //Note, If you wish to do anything on application exit, do it in App.axaml.cs
            return startIt.StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);

            NativeMSG.Msg(ex.Message, "App init failed");
            NativeMSG.Msg(ex.StackTrace, "Stacktrace");

            return -1;
        }
        finally
        {
            try { Core.DBStore.CloseDatabase(); } catch { /* Sometimes the database fails to close. This is likely a bug in external code. */ }
            try { Tools.HWDB.CloseDatabase(); } catch { }
        }
    }


    /// <summary>
    /// Used by visual designer
    /// </summary>
    public static AppBuilder BuildAvaloniaApp()
        => BuildAvaloniaApp(Args, false);

    private static AppBuilder BuildAvaloniaApp(string[] args, bool withLife = true)
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace()
            .AfterSetup(_ =>
            {
                //This is what "UseReactiveUI()" did in Avalonia 11.

                //Stops ReactiveUI from looking for WPF, Winforms, etc. That's harmless, but gives a lot of exceptions in the
                //debug window. Must be done before anything else from ReactiveUI is used.
                PlatformRegistrationManager.SetRegistrationNamespaces(RegistrationNamespace.Avalonia);

                //Without this, ReactiveUI does not know about the UI thread, and will do its work on a background thread.
                RxApp.MainThreadScheduler = new SynchronizationContextScheduler(new AvaloniaSynchronizationContext(DispatcherPriority.Default));
            });
    }

    private static bool CheckRunningManagerAndAbort(string[] args, string window_title)
    {
        const string name = "86Box Manager";
        const string handleName = "86Box Manager Secret";
        if (DBStore.HasDatabase && AppSettings.Settings.AllowInstances)
            return false;


        var firstInstance = Platforms.Manager.IsFirstInstance(name);
        if (!firstInstance)
        {
            var hWnd = Platforms.Manager.RestoreAndFocus(window_title, handleName);

            // If this second instance comes from a VM shortcut, we need to pass on the
            // command line arguments so the VM will start in the existing instance.
            // NOTE: This code will have to be modified in case more
            // command line arguments are added in the future.
            if (GetVmArg(args, out var message))
            {
                var sender = Platforms.Manager.GetSender();
                sender.DoManagerStartVm(hWnd, message);
            }
            return true;
        }
        return false;
    }

    internal static bool GetVmArg(string[] args, out string vmName)
    {
        if (args != null && args.Length == 2 && args[0] == "-S" && args[1] != null)
        {
            vmName = args[1];
            return true;
        }
        vmName = default;
        return false;
    }
}