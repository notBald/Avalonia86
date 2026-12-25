using Avalonia86.API;
using Avalonia86.Core;
using Avalonia86.Xplat;
using System;
using System.IO;
using System.Net.Http;

namespace Avalonia86.Tools;

/// <summary>
/// Everything Download86Manager does to the outside world goes through here: network, disk
/// and the database. That's what makes the test mode possible, so don't call File, Directory
/// or AppSettings directly from the manager.
/// </summary>
internal interface IUpdateEnvironment
{
    bool IsTestMode { get; }

    /// <summary>
    /// Where 86Box is stored when there's no existing installation
    /// </summary>
    string DefaultBoxFolder { get; }

    HttpClient CreateHttpClient();

    /// <summary>
    /// Reads version info out of an AppImage.
    /// </summary>
    /// <returns>Null if the AppImage is invalid</returns>
    /// <remarks>Throws on platforms that can't read AppImages</remarks>
    IVerInfo ReadAppImageInfo(Stream file);

    bool FileExists(string path);
    bool DirectoryExists(string path);

    /// <summary>
    /// Full path of all files directly in the folder
    /// </summary>
    string[] GetFiles(string folder);

    void CreateDirectory(string path);
    void MoveFile(string from, string to);
    void MoveDirectory(string from, string to);

    /// <summary>
    /// Does nothing if there's something in the folder, or if it does not exist
    /// </summary>
    void DeleteEmptyDirectory(string path);

    void DeleteFile(string path);

    /// <summary>
    /// Writes a file, replacing any existing file and creating the folder if needed.
    /// </summary>
    void WriteFile(string path, MemoryStream data);

    bool SetExecutable(string path);

    /// <summary>
    /// Adds an archived 86Box to the list of executables. Must be called on the UI thread.
    /// </summary>
    void AddArchivedExe(string name, string exe_path, string comment, string version, string arch, string build);
}

/// <summary>
/// The real thing
/// </summary>
internal sealed class LiveUpdateEnvironment : IUpdateEnvironment
{
    public bool IsTestMode => false;

    public string DefaultBoxFolder => AppSettings.Settings.EXEdir;

    public HttpClient CreateHttpClient()
    {
        var h = new HttpClient();
        h.DefaultRequestHeaders.Add("User-Agent", "Avalonia86");
        return h;
    }

    public IVerInfo ReadAppImageInfo(Stream file) => Platforms.Manager.Get86BoxInfo(file);

    public bool FileExists(string path) => File.Exists(path);

    public bool DirectoryExists(string path) => Directory.Exists(path);

    public string[] GetFiles(string folder) => Directory.GetFiles(folder);

    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public void MoveFile(string from, string to) => File.Move(from, to);

    public void MoveDirectory(string from, string to)
    {
        //Unlike files, .net can't move folders to a different drive. On Linux and Mac the path does not tell us
        //if it's a different drive, so there we have to try.
        if (Path.GetPathRoot(Path.GetFullPath(from)).Equals(Path.GetPathRoot(Path.GetFullPath(to)), StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                Directory.Move(from, to);
                return;
            }
            catch (IOException) when (!CurrentApp.IsWindows && Directory.Exists(from) && !Directory.Exists(to)) { }
        }

        try { CopyDirectory(from, to); }
        catch
        {
            //Don't leave half a copy behind
            if (Directory.Exists(to))
                Directory.Delete(to, true);
            throw;
        }

        Directory.Delete(from, true);
    }

    private static void CopyDirectory(string from, string to)
    {
        Directory.CreateDirectory(to);

        foreach (var file in Directory.GetFiles(from))
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        foreach (var folder in Directory.GetDirectories(from))
            CopyDirectory(folder, Path.Combine(to, Path.GetFileName(folder)));
    }

    public void DeleteEmptyDirectory(string path)
    {
        if (Directory.Exists(path) && Directory.GetFileSystemEntries(path).Length == 0)
            Directory.Delete(path);
    }

    public void DeleteFile(string path) => File.Delete(path);

    public void WriteFile(string path, MemoryStream data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if (File.Exists(path))
            File.Delete(path);

        data.Position = 0;
        using var file = File.Create(path);
        data.CopyTo(file);
    }

    public bool SetExecutable(string path) => Platforms.Shell.SetExecutable(path);

    public void AddArchivedExe(string name, string exe_path, string comment, string version, string arch, string build)
    {
        using var t = AppSettings.Settings.BeginTransaction();
        AppSettings.Settings.AddExe(name, exe_path, null, null, comment, version, arch, build, false);
        t.Commit();
    }
}
