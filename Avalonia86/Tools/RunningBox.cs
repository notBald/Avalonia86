using Avalonia86.Core;
using Avalonia86.Xplat;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Avalonia86.Tools;

/// <summary>
/// Finds out if 86Box is running, no matter who started it.
/// </summary>
internal static class RunningBox
{
    /// <param name="exe_path">The executable that is about to be replaced</param>
    /// <param name="machines">All machines in Avalonia86</param>
    public static bool IsRunning(string exe_path, IEnumerable<ViewModels.VMVisual> machines)
    {
        //On Windows we can see which executable is running. On Linux an AppImage runs from a temporary folder, so there
        //all we know is that some version of 86Box is running. The name of the process isn't reliable there either, so
        //also check the machines started by us.
        bool exact = CurrentApp.IsWindows;

        return IsProcessRunning(exact ? exe_path : null) || !exact && machines.Any(m => m.IsRunning);
    }

    private static bool IsProcessRunning(string exe_path)
    {
        bool found = false;

        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (!found && Is86Box(process))
                    found = exe_path == null || IsInSameFolder(process, exe_path);
            }
        }

        return found;
    }

    private static bool Is86Box(Process process)
    {
        try
        {
            var name = process.ProcessName;

            return (name.StartsWith("86Box", StringComparison.OrdinalIgnoreCase) || name.StartsWith("PCBox", StringComparison.OrdinalIgnoreCase))
                && !name.StartsWith("86BoxManager", StringComparison.OrdinalIgnoreCase);
        }
        catch (InvalidOperationException) { return false; } //Has exited
    }

    private static bool IsInSameFolder(Process process, string exe_path)
    {
        try
        {
            var path = process.MainModule?.FileName;

            return path == null || string.Equals(Path.GetDirectoryName(path), Path.GetDirectoryName(Path.GetFullPath(exe_path)),
                StringComparison.OrdinalIgnoreCase);
        }
        catch (InvalidOperationException) { return false; } //Has exited
        catch (Win32Exception) { return true; } //No access, for instance because it's running as admin. Better safe than sorry.
    }
}
