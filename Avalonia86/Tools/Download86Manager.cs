using Avalonia86.Views;
using Avalonia.Threading;
using DynamicData;
using Avalonia86.ViewModels;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Avalonia86.Tools;

/// <summary>
/// The stages of an update. See Download86Manager.CreateProgressPlan for the order they are done in.
/// </summary>
public enum UpdateStage
{
    Download86Box,
    VerifyExtract86Box,
    Move86BoxToArchive,
    MoveROMsToArchive,
    MoveAssetsToArchive,
    Store86BoxToDisk,
    DownloadROMs,
    ExtractROMs,
    WriteROMsToDisk,
    DownloadAssets,
    ExtractAssets,
    WriteAssetsToDisk
}

/// <summary>
/// Downloads 86Box, ROMs and assets.
/// </summary>
/// <remarks>
/// How to use:
///  - FetchMetadata finds the latest build.
///  - FetchBuildList finds all builds that can be downloaded. (Optional)
///  - FetchBuild selects a specific build, instead of the latest. (Optional)
///  - Update86Box downloads and installs an artifact from any build.
///
/// All public methods must be called from the UI thread. They return at once, with the work being
/// done on a background thread. Only one job can run at a time, with one exception: Update86Box can
/// be called while a fetch is still running, so that one don't have to wait for the changelog.
/// </remarks>
public class Download86Manager : ModelBase
{
    private const string JENKINS_BASE_URL = "https://ci.86box.net/job/86Box";
    private const string JENKINS_LASTBUILD = JENKINS_BASE_URL + "/lastSuccessfulBuild";
    private const string JENKINS_ALL_BUILDS = JENKINS_BASE_URL + "/api/json?tree=allBuilds[number,url,result]";

    private const string GITHUB_URL = "https://api.github.com/repos/86Box/";

    //Only the newest is needed, as older releases are in OfficialBuilds.
    private const string GITHUB_RELEASES = GITHUB_URL + "86Box/releases?per_page=10";

    //Used when the server doesn't tell how large a file is
    private const long BOX_SIZE_ESTIMATE = 40 * 1024 * 1024;
    private const long EXTRAS_SIZE_ESTIMATE = 90 * 1024 * 1024;

    //Limit on how many builds we fetch the changelog for
    private const int MAX_CHANGELOG_BUILDS = 50;

    //The latest build is never older than this, so if it is then something is wrong with the response.
    private const int MIN_LATEST_BUILD = 12140;

    //How long a download can go without receiving any data
    private static readonly TimeSpan DOWNLOAD_TIMEOUT = TimeSpan.FromSeconds(60);

    /// <summary>
    /// ROMs and assets are downloaded in the same way. We always get the latest of these, regardless
    /// of what build of 86Box is being downloaded, as they remain compatible with earlier builds.
    /// </summary>
    private sealed record Extras(
        string Name, string LogName, string CommitsUrl, string ZipUrl,
        UpdateStage Download, UpdateStage Extract, UpdateStage Write);

    private static readonly Extras ROMs = new(
        "ROMs", "ROMs", $"{GITHUB_URL}roms/commits", "https://github.com/86Box/roms/archive/refs/heads/master.zip",
        UpdateStage.DownloadROMs, UpdateStage.ExtractROMs, UpdateStage.WriteROMsToDisk);

    private static readonly Extras Assets = new(
        "Assets", "Asset files", $"{GITHUB_URL}assets/commits", "https://github.com/86Box/assets/archive/refs/heads/master.zip",
        UpdateStage.DownloadAssets, UpdateStage.ExtractAssets, UpdateStage.WriteAssetsToDisk);

    private readonly IUpdateEnvironment _env;

    private double _current_progress;
    private bool _is_fetching_log, _is_updating;
    private int? _latest_build, _selected_build;
    private DateTime? _last_rom_commit, _last_asset_commit;
    private IReadOnlyList<AvailableBuild> _available_builds = Array.Empty<AvailableBuild>();

    /// <param name="test_mode">
    /// Simulates everything. Nothing is downloaded, and nothing is written to disk or the database.
    /// </param>
    public Download86Manager(bool test_mode = false)
        : this(test_mode ? new TestUpdateEnvironment(TimeSpan.FromMilliseconds(50)) : new LiveUpdateEnvironment())
    { }

    internal Download86Manager(IUpdateEnvironment env)
    {
        _env = env;
    }

    #region State

    public bool IsTestMode => _env.IsTestMode;

    /// <summary>
    /// Download manager is running
    /// </summary>
    public bool IsWorking => _is_fetching_log || _is_updating;

    /// <remarks>
    /// Note how we don't dispatch. That's important. The implementation depends
    /// on this not being set from a background thread. If you need to change
    /// this from a background thread, make sure to use "invoke" instead of post.
    /// </remarks>
    public bool IsFetching
    {
        get => _is_fetching_log;
        private set
        {
            this.RaiseAndSetIfChanged(ref _is_fetching_log, value);
            this.RaisePropertyChanged(nameof(IsWorking));
        }
    }

    /// <remarks>Only set this on the UI thread. See IsFetching.</remarks>
    public bool IsUpdating
    {
        get => _is_updating;
        private set
        {
            this.RaiseAndSetIfChanged(ref _is_updating, value);
            this.RaisePropertyChanged(nameof(IsWorking));
        }
    }

    public int? LatestBuild
    {
        get => _latest_build;
        private set
        {
            //Invoke isn't strictly needed, but avoids potential race conditions.
            Dispatcher.UIThread.Invoke(() => this.RaiseAndSetIfChanged(ref _latest_build, value));
        }
    }

    /// <summary>
    /// The build that Artifacts belongs to. This is the latest build, unless FetchBuild has been used.
    /// </summary>
    public int? SelectedBuild => _selected_build;

    public DateTime? LatestRomCommit
    {
        get => _last_rom_commit;
        private set
        {
            //Invoke isn't strictly needed, but avoids potential race conditions.
            Dispatcher.UIThread.Invoke(() => this.RaiseAndSetIfChanged(ref _last_rom_commit, value));
        }
    }

    public DateTime? LatestAssetsCommit
    {
        get => _last_asset_commit;
        private set
        {
            //Invoke isn't strictly needed, but avoids potential race conditions.
            Dispatcher.UIThread.Invoke(() => this.RaiseAndSetIfChanged(ref _last_asset_commit, value));
        }
    }

    /// <summary>
    /// Progress of the current update, from 0 to 100
    /// </summary>
    public double Progress
    {
        get => _current_progress;
        private set => Dispatcher.UIThread.Post(() => this.RaiseAndSetIfChanged(ref _current_progress, value));
    }

    /// <summary>
    /// Files that can be downloaded from SelectedBuild
    /// </summary>
    public SourceCache<JenkinsBase.Artifact, string> Artifacts { get; } = new(s => s.FileName);

    /// <summary>
    /// Builds that can be given to FetchBuild, newest first. Empty until FetchBuildList has been called.
    /// </summary>
    public IReadOnlyList<AvailableBuild> AvailableBuilds
    {
        get => _available_builds;
        private set => Dispatcher.UIThread.Invoke(() => this.RaiseAndSetIfChanged(ref _available_builds, value));
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Fetches the latest build, its changelog, and when ROMs and assets were last changed.
    /// </summary>
    public void FetchMetadata(FetchJob fjob)
    {
        StartFetch(fjob, async httpClient =>
        {
            var date = await FetchLastCommit(fjob, httpClient, ROMs);
            if (date != null)
                LatestRomCommit = date;

            fjob.AddLog("");

            date = await FetchLastCommit(fjob, httpClient, Assets);
            if (date != null)
                LatestAssetsCommit = date;

            fjob.AddLog("");

            var build = await FetchBuildInfo(fjob, httpClient, JENKINS_LASTBUILD);
            if (build.Number < MIN_LATEST_BUILD)
                throw new InvalidDataException("Parsing failed, invalid response");

            SelectBuild(build);

            //Note, must be done after updating Artifacts.
            LatestBuild = build.Number;

            await FetchChangelog(build, fjob, httpClient);
        });
    }

    /// <summary>
    /// Fetches the list of builds that can be downloaded into AvailableBuilds. If this fails, only
    /// the official releases are listed.
    /// </summary>
    public void FetchBuildList(FetchJob fjob)
    {
        StartFetch(fjob, async httpClient =>
        {
            var releases = await FetchReleases(fjob, httpClient);

            try
            {
                fjob.AddLog("Connecting to: " + JENKINS_ALL_BUILDS);
                var list = await FetchJson<JenkinsBuildList>(httpClient, JENKINS_ALL_BUILDS);

                //Failed, aborted and unfinished builds have nothing to download.
                var numbers = list?.AllBuilds?
                    .Where(b => b.Result == "SUCCESS" || b.Result == "UNSTABLE")
                    .Select(b => b.Number).ToList();
                if (numbers == null || numbers.Count == 0)
                    throw new InvalidDataException("Parsing failed, invalid response");

                AvailableBuilds = CreateBuildList(numbers, releases);
                fjob.AddLog($"Found {numbers.Count} builds");
            }
            catch (Exception e)
            {
                AvailableBuilds = CreateBuildList(releases.Keys, releases);
                fjob.Error($"Could not fetch the full list of builds, only showing releases: {e.Message}");
            }
        });
    }

    /// <summary>
    /// Selects a specific build, by fetching its artifacts and changelog. If this fails, the
    /// existing selection is kept.
    /// </summary>
    /// <param name="build_number">Any build on the server, older or newer than what's installed</param>
    public void FetchBuild(int build_number, FetchJob fjob)
    {
        StartFetch(fjob, async httpClient =>
        {
            var build = await FetchBuildInfo(fjob, httpClient, $"{JENKINS_BASE_URL}/{build_number}");

            SelectBuild(build);

            await FetchChangelog(build, fjob, httpClient);
        });
    }

    /// <summary>
    /// Downloads and installs 86Box, optionally along with the latest ROMs and assets.
    /// </summary>
    /// <remarks>
    /// Some of the stages can in theory be done in parallel.
    /// </remarks>
    public void Update86Box(DownloadJob job)
    {
        if (IsUpdating)
            throw new InvalidOperationException("Can't do two jobs");

        //CurrentExe isn't thread safe, so what we need is collected before starting the background thread.
        var install = GetInstallation(job.CurrentExe);

        IsUpdating = true;
        Progress = 0;

        RunInBackground(job, httpClient => DoUpdate(job, install, httpClient), () => IsUpdating = false);
    }

    #endregion

    #region Running jobs

    private void StartFetch(FetchJob fjob, Func<HttpClient, Task> work)
    {
        if (IsWorking)
            throw new InvalidOperationException("Can't do two jobs");

        IsFetching = true;

        RunInBackground(fjob, work, () => IsFetching = false);
    }

    /// <summary>
    /// Runs a job on a background thread. A job stops by throwing, with the message being shown to the user.
    /// </summary>
    /// <param name="finished">Always called when the job ends, on the UI thread</param>
    private void RunInBackground(LogJob job, Func<HttpClient, Task> work, Action finished)
    {
        if (IsTestMode)
            job.AddLog(" -- TEST MODE: Nothing will be downloaded or written to disk --");

        _ = Task.Run(async () =>
        {
            try
            {
                using var httpClient = _env.CreateHttpClient();
                await work(httpClient);
            }
            catch (Exception e)
            {
                job.Error(e.Message);
            }
            finally
            {
                //Since IsFetching and IsUpdating are only flipped on the
                //UI thread, this is thread safe to do.
                Dispatcher.UIThread.Post(finished);
            }
        });
    }

    #endregion

    #region Update

    /// <summary>
    /// Where the current 86Box is stored. A snapshot, so it's safe to use from any thread.
    /// </summary>
    private sealed record Installation(string ExePath, string StoreFolder, string RomFolder, string AssetFolder, string Arch, string Build);

    private Installation GetInstallation(ExeModel exe)
    {
        string store = _env.FileExists(exe.VMExe) ? Path.GetDirectoryName(exe.VMExe) : _env.DefaultBoxFolder;

        return new Installation(exe.VMExe, store, exe.VMRoms, exe.VMAssets, exe.Arch, exe.Build);
    }

    /// <summary>
    /// Creates the plan for the progress bar. Stages must be added in the order they are actually done.
    /// </summary>
    /// <remarks>
    /// Note, this isn't perfect. The update might decide to skip a stage for one reason or another. But, this is
    /// what it hopes to do.
    /// </remarks>
    private static List<(UpdateStage, double)> CreateProgressPlan(DownloadJob job)
    {
        var plan = new List<(UpdateStage, double)>
        {
            (UpdateStage.Download86Box, 26),
            (UpdateStage.VerifyExtract86Box, 3)
        };

        if (job.WillArchive)
        {
            plan.Add((UpdateStage.Move86BoxToArchive, 1));

            if (job.WillArchiveROMs)
                plan.Add((UpdateStage.MoveROMsToArchive, 1));
            if (job.WillArchiveAssets)
                plan.Add((UpdateStage.MoveAssetsToArchive, 1));
        }

        plan.Add((UpdateStage.Store86BoxToDisk, 1));

        if (job.WillDownloadROMs)
        {
            plan.Add((UpdateStage.DownloadROMs, 29));
            plan.Add((UpdateStage.ExtractROMs, 7));
            plan.Add((UpdateStage.WriteROMsToDisk, 7));
        }

        if (job.WillDownloadAssets)
        {
            plan.Add((UpdateStage.DownloadAssets, 14));
            plan.Add((UpdateStage.ExtractAssets, 5));
            plan.Add((UpdateStage.WriteAssetsToDisk, 5));
        }

        return plan;
    }

    private async Task DoUpdate(DownloadJob job, Installation install, HttpClient httpClient)
    {
        var progress = new ProgressCalculator(CreateProgressPlan(job), p => Progress = p);

        //Nothing on disk is touched until the download has been verified.
        var files = await Download86Box(job, httpClient, progress);

        if (job.WillArchive)
            ArchiveCurrent(job, install, progress);

        Store86Box(job, install, files, progress);

        if (job.WillDownloadROMs)
            await UpdateExtras(job, httpClient, progress, ROMs, install.RomFolder);

        if (job.WillDownloadAssets)
            await UpdateExtras(job, httpClient, progress, Assets, install.AssetFolder);

        progress.CompleteAll();
        job.AddLog(" -- Job done -- ");
    }

    private async Task<List<ExtractedFile>> Download86Box(DownloadJob job, HttpClient httpClient, ProgressCalculator progress)
    {
        string url = $"{JENKINS_BASE_URL}/{job.Number}/artifact/{job.Build.RelativePath}";

        job.AddLog($"Downloading artifact: {job.Build.FileName}");
        var data = await DownloadFile(job, httpClient, url, BOX_SIZE_ESTIMATE, progress, UpdateStage.Download86Box);
        job.AddLog("Finished downloading 86Box artifact - Verifying");

        if (HasExtension(job.Build, ".zip"))
            return ExtractFilesFromZip(data, progress, UpdateStage.VerifyExtract86Box);

        if (HasExtension(job.Build, ".AppImage"))
        {
            VerifyAppImage(job, data);
            progress.Complete(UpdateStage.VerifyExtract86Box);

            return new List<ExtractedFile> { new() { FilePath = job.Build.FileName, FileData = data } };
        }

        throw new NotSupportedException($"Unknown file type: {job.Build.FileName}");
    }

    private void VerifyAppImage(DownloadJob job, MemoryStream data)
    {
        API.IVerInfo vi;

        try { vi = _env.ReadAppImageInfo(data); }
        catch
        {
            job.AddLog(" - Skipping validation");
            return;
        }

        if (vi == null)
            throw new InvalidDataException(" - AppImage is not valid");

        job.AddLog($" - 86Box version {vi.FileMajorPart}.{vi.FileMinorPart}.{vi.FileBuildPart} - Build: {vi.FilePrivatePart}");
    }

    /// <summary>
    /// The folder a build will be archived to
    /// </summary>
    /// <returns>Null if the name can't be used for a folder</returns>
    internal static string GetArchiveFolder(string archive_path, string name)
    {
        if (string.IsNullOrWhiteSpace(archive_path) || string.IsNullOrWhiteSpace(name))
            return null;

        name = FolderHelper.RemoveProblematicPathCharacters(name.Trim());

        return string.IsNullOrWhiteSpace(name) ? null : Path.Combine(archive_path, name);
    }

    /// <summary>
    /// Moves the current 86Box to the archive, along with ROMs and assets if they are going to be replaced.
    /// </summary>
    /// <remarks>
    /// It's all or nothing. If something goes wrong, what has been moved is moved back.
    /// </remarks>
    private void ArchiveCurrent(DownloadJob job, Installation install, ProgressCalculator progress)
    {
        string path = null;
        var moved_files = new List<(string From, string To)>();
        var moved_folders = new List<(string From, string To)>();

        try
        {
            path = GetArchiveFolder(job.ArchivePath, job.ArchiveName)
                ?? throw new IOException($"\"{job.ArchiveName}\" can't be used as the name of a folder");

            //The dialog checks this too, so this only happens if the folder has been created in the meantime.
            if (_env.DirectoryExists(path) || _env.FileExists(path))
            {
                var existing = path;
                path = null; //<-- Not ours, so don't clean it up
                throw new IOException($"{existing} already exists");
            }

            job.AddLog($"Archiving to: {path}");

            //Move files
            _env.CreateDirectory(path);
            var files = _env.GetFiles(Path.GetDirectoryName(install.ExePath));
            for (int c = 0; c < files.Length; c++)
            {
                var name = Path.GetFileName(files[c]);
                _env.MoveFile(files[c], Path.Combine(path, name));
                moved_files.Add((files[c], Path.Combine(path, name)));
                job.AddLog($" - {name}");

                progress.Report(UpdateStage.Move86BoxToArchive, c + 1, files.Length);
            }

            //If we're not downloading new ROMs or assets, the current ones stay where they are.
            if (job.WillArchiveROMs && ArchiveFolder(job, "ROMs", install.RomFolder, Path.Combine(path, "roms")))
                moved_folders.Add((install.RomFolder, Path.Combine(path, "roms")));
            progress.Complete(UpdateStage.MoveROMsToArchive);

            if (job.WillArchiveAssets && ArchiveFolder(job, "Assets", install.AssetFolder, Path.Combine(path, "assets")))
                moved_folders.Add((install.AssetFolder, Path.Combine(path, "assets")));
            progress.Complete(UpdateStage.MoveAssetsToArchive);

            //Adds a new entry
            var exe_path = Path.Combine(path, Path.GetFileName(install.ExePath));
            Dispatcher.UIThread.Invoke(() =>
                _env.AddArchivedExe(job.ArchiveName, exe_path, job.ArchiveComment, job.ArchiveVersion, install.Arch, install.Build));

            job.AddLog($"Entry for {job.ArchiveName} created");
            job.AddLog("");
        }
        catch (Exception e)
        {
            job.Error("Error: " + e.Message);

            if (path != null)
                UndoArchive(job, path, moved_files, moved_folders);

            throw new IOException("Failed to archive current version - stopping.", e);
        }
    }

    /// <summary>
    /// Puts everything back where it was
    /// </summary>
    private void UndoArchive(DownloadJob job, string path, List<(string From, string To)> files, List<(string From, string To)> folders)
    {
        if (files.Count + folders.Count > 0)
            job.AddLog("Moving the files back");

        //Does as much as possible, even if there are more errors.
        foreach (var (from, to) in files)
            undo(() => _env.MoveFile(to, from), from);
        foreach (var (from, to) in folders)
            undo(() => _env.MoveDirectory(to, from), from);

        undo(() => _env.DeleteEmptyDirectory(path), path);

        void undo(Action action, string what)
        {
            try { action(); }
            catch (Exception e) { job.Error($"Failed to restore {what}: {e.Message}"); }
        }
    }

    /// <summary>
    /// Failing to archive ROMs or assets isn't considered serious enough to stop the update.
    /// </summary>
    /// <returns>True if it was moved</returns>
    private bool ArchiveFolder(DownloadJob job, string what, string source, string dest)
    {
        if (!_env.DirectoryExists(source))
            return false;

        try
        {
            job.AddLog($"Moving {what} to archive");
            job.AddLog(" - Source: " + source);
            job.AddLog(" - Dest: " + dest);
            _env.MoveDirectory(source, dest);
            return true;
        }
        catch (Exception e)
        {
            job.Error($"Failed to archive {what}: {e.Message}");
            return false;
        }
    }

    private void Store86Box(DownloadJob job, Installation install, List<ExtractedFile> files, ProgressCalculator progress)
    {
        bool is_app_image = HasExtension(job.Build, ".AppImage");

        job.AddLog($"Writing new 86Box to: {install.StoreFolder}");

        for (int c = 0; c < files.Count; c++)
        {
            var file = files[c];
            var dest = Path.Combine(install.StoreFolder, file.FilePath);

            job.AddLog($" - {Path.GetFileName(dest)}");
            _env.WriteFile(dest, file.FileData);

            if (is_app_image && !_env.SetExecutable(dest))
                job.Error($"Failed to set {file.FilePath} executable.");

            progress.Report(UpdateStage.Store86BoxToDisk, c + 1, files.Count);
        }

        job.AddLog("86Box has been updated.");

        Dispatcher.UIThread.Invoke(() =>
        {
            var exe = job.CurrentExe;
            exe.Build = job.Number.ToString();
            exe.RaisePropertyChanged(nameof(ExeModel.Build));
            exe.Version = "Unknown";
            exe.RaisePropertyChanged(nameof(ExeModel.Version));
            exe.Name = job.Number == LatestBuild ? "Latest" : $"Build {job.Number}";
            exe.RaisePropertyChanged(nameof(ExeModel.Name));
        });

        //Removes the old app image. They have the build number in the name, so it won't have been overwritten.
        if (is_app_image && job.Build.FileName != Path.GetFileName(install.ExePath) && _env.FileExists(install.ExePath))
        {
            job.AddLog("Removing: " + Path.GetFileName(install.ExePath));
            _env.DeleteFile(install.ExePath);
        }
    }

    private async Task UpdateExtras(DownloadJob job, HttpClient httpClient, ProgressCalculator progress, Extras extras, string folder)
    {
        job.AddLog("");
        job.AddLog($"Downloading latest {extras.Name}");
        var data = await DownloadFile(job, httpClient, extras.ZipUrl, EXTRAS_SIZE_ESTIMATE, progress, extras.Download);

        job.AddLog($"Finished downloading {extras.LogName} - Verifying");
        var files = ExtractFilesFromZip(data, progress, extras.Extract);

        //A failure here is reported, but does not stop the rest of the update.
        try
        {
            job.AddLog($"Writing {files.Count} {extras.Name} to: {folder}");
            _env.CreateDirectory(folder);

            for (int c = 0; c < files.Count; c++)
            {
                //GitHub puts everything inside a folder (i.e. "roms-master/"), which we don't want.
                var name = files[c].FilePath;
                name = name.Substring(name.IndexOf('/') + 1);

                _env.WriteFile(Path.Combine(folder, name), files[c].FileData);

                progress.Report(extras.Write, c + 1, files.Count);
            }

            job.AddLog($"{extras.Name} has been updated.");
            job.FireUpdate();
        }
        catch (Exception e) { job.Error($"Failed to update {extras.Name}: {e.Message}"); }
    }

    #endregion

    #region Download and unzip

    /// <summary>
    /// Downloads a file into memory
    /// </summary>
    /// <param name="size_estimate">Used for the progress bar if the server doesn't supply the size</param>
    /// <returns>A new stream, positioned at the start. (Do not reuse memory streams. Linux fails to unzip.)</returns>
    private static async Task<MemoryStream> DownloadFile(
        LogJob job, HttpClient httpClient, string url, long size_estimate,
        ProgressCalculator progress, UpdateStage stage)
    {
        job.AddLog("Connecting to: " + url);

        using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
        EnsureSuccess(response);

        var size = response.Content.Headers.ContentLength;
        job.AddLog(size != null
            ? $"Downloading {FolderSizeCalculator.ConvertBytesToReadableSize(size.Value)}"
            : "Downloading (unknown size)");

        var data = new MemoryStream();
        using var source = await response.Content.ReadAsStreamAsync();
        using var timeout = new CancellationTokenSource();
        var buffer = new byte[81920];

        while (true)
        {
            //HttpClient's own timeout only covers the headers, so without this a dead connection hangs forever.
            timeout.CancelAfter(DOWNLOAD_TIMEOUT);

            int bytes_read;
            try { bytes_read = await source.ReadAsync(buffer, timeout.Token); }
            catch (OperationCanceledException e) { throw new TimeoutException("The server stopped responding", e); }

            if (bytes_read == 0)
                break;

            data.Write(buffer, 0, bytes_read);
            progress.Report(stage, data.Length, size ?? size_estimate);
        }

        progress.Complete(stage);
        data.Position = 0;
        return data;
    }

    /// <summary>
    /// Extracts all files into memory. Folders and empty files are left out.
    /// </summary>
    private static List<ExtractedFile> ExtractFilesFromZip(MemoryStream zip, ProgressCalculator progress, UpdateStage stage)
    {
        var files = new List<ExtractedFile>();

        using var archive = new ZipArchive(zip, ZipArchiveMode.Read, true);

        int nr = 0;
        foreach (var entry in archive.Entries)
        {
            //Never write outside the destination folder
            if (Path.IsPathRooted(entry.FullName) || entry.FullName.Split('/', '\\').Contains(".."))
                throw new InvalidDataException($"Zip file contains an invalid path: {entry.FullName}");

            if (entry.Length > 0)
            {
                using var source = entry.Open();
                var data = new MemoryStream();
                source.CopyTo(data);
                data.Position = 0; // Reset the position to the beginning

                files.Add(new ExtractedFile { FilePath = entry.FullName, FileData = data });
            }

            progress.Report(stage, ++nr, archive.Entries.Count);
        }

        if (files.Count == 0)
            throw new InvalidDataException("Zip file is empty");

        progress.Complete(stage);
        return files;
    }

    private static bool HasExtension(JenkinsBase.Artifact artifact, string extension)
    {
        return artifact.FileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase);
    }

    #endregion

    #region Jenkins and GitHub

    /// <summary>
    /// Makes this the selected build
    /// </summary>
    private void SelectBuild(JenkinsBuild build)
    {
        //Both are changed in one go, so that the UI never sees artifacts from one build and the number of another.
        Dispatcher.UIThread.Invoke(() =>
        {
            Artifacts.Clear();
            Artifacts.AddOrUpdate(build.Artifacts);

            //Always raised, as Artifacts has been replaced even if the number is the same.
            _selected_build = build.Number;
            this.RaisePropertyChanged(nameof(SelectedBuild));
        });
    }

    /// <param name="build_url">URL to the build, without /api/json</param>
    private static async Task<JenkinsBuild> FetchBuildInfo(FetchJob fjob, HttpClient httpClient, string build_url)
    {
        string url = $"{build_url}/api/json";

        fjob.AddLog("Connecting to: " + url);
        var build = await FetchJson<JenkinsBuild>(httpClient, url);

        if (build == null || build.Number < 1 || build.Url == null)
            throw new InvalidDataException("Parsing failed, invalid response");

        if (build.Artifacts == null || build.Artifacts.Count == 0)
            throw new InvalidDataException($"Build {build.Number} has no files to download");

        return build;
    }

    private static List<AvailableBuild> CreateBuildList(IEnumerable<int> numbers, Dictionary<int, string> releases)
    {
        return numbers.Distinct().OrderByDescending(n => n)
            .Select(n => new AvailableBuild(n, releases.GetValueOrDefault(n))).ToList();
    }

    /// <summary>
    /// Finds which builds are official releases.
    /// </summary>
    /// <remarks>We already know of most releases, so it isn't considered an error if GitHub can't be reached.</remarks>
    private static async Task<Dictionary<int, string>> FetchReleases(FetchJob fjob, HttpClient httpClient)
    {
        GithubRelease[] releases = null;

        try
        {
            fjob.AddLog("Connecting to: " + GITHUB_RELEASES);
            releases = await FetchJson<GithubRelease[]>(httpClient, GITHUB_RELEASES);
        }
        catch (Exception e) { fjob.AddLog("Could not check for new releases: " + e.Message); }

        return OfficialBuilds.Merge(releases ?? Array.Empty<GithubRelease>());
    }

    /// <summary>
    /// Finds when ROMs or assets were last changed.
    /// </summary>
    /// <returns>Null if this can't be determined. That's not fatal, so the problem is just logged.</returns>
    private static async Task<DateTime?> FetchLastCommit(FetchJob fjob, HttpClient httpClient, Extras extras)
    {
        fjob.AddLog("Connecting to: " + extras.CommitsUrl);

        try { return await FetchLastCommitImpl(fjob, httpClient, extras); }
        catch (Exception e)
        {
            fjob.Error(e.Message);
            return null;
        }
    }

    private static async Task<DateTime?> FetchLastCommitImpl(FetchJob fjob, HttpClient httpClient, Extras extras)
    {
        using var response = await httpClient.GetAsync($"{extras.CommitsUrl}?per_page=1");

        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode == HttpStatusCode.Forbidden &&
                response.Headers.TryGetValues("X-RateLimit-Remaining", out var values) && values.Contains("0"))
                fjob.Error("GitHub rate limit exceeded for your IP address. Please try again later.");
            else
                fjob.Error($"Failed to contact server, {extras.Name} download feature will likely not function");

            return null;
        }

        using var json = await response.Content.ReadAsStreamAsync();
        var commits = await JsonSerializer.DeserializeAsync<GithubCommit[]>(json);
        var date = commits?.FirstOrDefault()?.Commit?.Committer?.Date;

        if (date == null)
            fjob.Error("Parsing failed, invalid response");
        else
            fjob.AddLog($"{extras.Name} last updated: " + date.Value.ToString("d", CultureInfo.CurrentCulture));

        return date;
    }

    /// <summary>
    /// Logs the changes between the installed build and the given build
    /// </summary>
    private static async Task FetchChangelog(JenkinsBuild build, FetchJob fjob, HttpClient httpClient)
    {
        int from = fjob.BuildNr;

        if (from == -1)
            from = build.Number - 1;

        if (build.Number < from)
        {
            fjob.AddLog("Skipping fetching changelog: local build newer than server build");
            return;
        }

        if (build.Number == from)
        {
            fjob.AddLog("Skipping fetching changelog: local build is same as server build");
            return;
        }

        //Limit how many we fetch
        from = Math.Max(from, build.Number - MAX_CHANGELOG_BUILDS);

        fjob.AddLog($"Fetching changelog going from {from} to {build.Number}");
        fjob.AddLog(" -- Changelog start --");

        int count = 0;
        for (int c = from + 1; c <= build.Number; c++)
        {
            try { count += await FetchChanges(c, httpClient, fjob); }
            catch
            {
                fjob.Error($"Fetching of changelog for build {c} failed, aborting");
                break;
            }
        }

        if (count == 0)
            fjob.AddLog(" -- There were no entries in the changelog --");
        else if (count == 1)
            fjob.AddLog(" -- There was 1 entry in the changelog --");
        else
            fjob.AddLog($" -- Changelog has {count} entries --");
    }

    /// <summary>
    /// Logs the changes in a single build
    /// </summary>
    /// <returns>Number of changes</returns>
    private static async Task<int> FetchChanges(int build, HttpClient httpClient, FetchJob fjob)
    {
        var run = await FetchJson<JenkinsRun>(httpClient, $"{JENKINS_BASE_URL}/{build}/api/json");

        if (run?.ChangeSets == null)
            throw new InvalidDataException("Parsing failed, invalid response");

        //Some builds have no changes
        var changes = run.ChangeSets.FirstOrDefault()?.Items;
        if (changes == null)
            return 0;

        int count = 0;
        foreach (var change in changes)
        {
            if (!string.IsNullOrWhiteSpace(change.Msg))
            {
                fjob.AddLog($"{change.Author?.FullName ?? "Unknown"}: {change.Msg}");
                count++;
            }
        }

        return count;
    }

    private static async Task<T> FetchJson<T>(HttpClient httpClient, string url)
    {
        using var response = await httpClient.GetAsync(url);
        EnsureSuccess(response);

        using var json = await response.Content.ReadAsStreamAsync();
        return await JsonSerializer.DeserializeAsync<T>(json);
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new HttpRequestException("Not found on the server");

        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Failed to contact server (error {(int)response.StatusCode})");
    }

    #endregion

    #region Types

    public abstract class LogJob
    {
        public event Action<string> Log;
        public event Action<string> ErrorLog;

        public void AddLog(string s)
        {
            Dispatcher.UIThread.Post(() => Log?.Invoke(s));
        }

        public void Error(string s)
        {
            Dispatcher.UIThread.Post(() => ErrorLog?.Invoke(s));
        }
    }

    public sealed class DownloadJob : LogJob
    {
        public JenkinsBase.Artifact Build { get; }

        /// <summary>
        /// The build number that the artifact belongs to
        /// </summary>
        public int Number { get; }

        public bool Move86BoxToArchive { get; set; }

        //There is 1 checkbox for both ROMs and Assets. If it has been set by the user, we download both. If it has
        //been set programmatically, we only download the one that has been set.
        public bool DownloadExtras { get; set; }
        public bool DownloadAssets { get; set; }
        public bool DownloadROMs { get; set; }
        public bool DownloadUsrSet { get; set; }

        public string ArchiveName { get; set; }
        public string ArchivePath { get; set; }

        /// <summary>
        /// Archive ROMs and assets too, if they are going to be replaced
        /// </summary>
        public bool PreserveROMs { get; set; }
        public string ArchiveVersion { get; set; }
        public string ArchiveComment { get; set; }

        //Beware. Not a thread safe object
        public ExeModel CurrentExe { get; set; }

        //What the settings above adds up to
        internal bool WillDownloadROMs => DownloadExtras && (DownloadUsrSet || DownloadROMs);
        internal bool WillDownloadAssets => DownloadExtras && (DownloadUsrSet || DownloadAssets);
        internal bool WillArchive => Move86BoxToArchive && !string.IsNullOrWhiteSpace(ArchivePath) && !string.IsNullOrWhiteSpace(ArchiveName);
        internal bool WillArchiveROMs => WillArchive && PreserveROMs && WillDownloadROMs;
        internal bool WillArchiveAssets => WillArchive && PreserveROMs && WillDownloadAssets;

        /// <summary>
        /// Fired when ROMs or assets have been updated
        /// </summary>
        public event Action Update;

        public void FireUpdate()
        {
            Dispatcher.UIThread.Invoke(() => Update?.Invoke());
        }

        /// <param name="build">The file to download</param>
        /// <param name="build_number">The build the file belongs to</param>
        public DownloadJob(JenkinsBase.Artifact build, int build_number)
        {
            Build = build;
            Number = build_number;
        }
    }

    public sealed class FetchJob : LogJob
    {
        /// <summary>
        /// The installed build, or -1 if there is none. The changelog starts from here.
        /// </summary>
        public int BuildNr { get; }

        public FetchJob(int buildNr)
        {
            BuildNr = buildNr;
        }
    }

    public sealed class JenkinsRun : JenkinsBase
    {
        // Additional properties specific to JenkinsRun can be added here
    }

    public sealed class JenkinsBuild : JenkinsBase
    {
        // Additional properties specific to JenkinsBuild can be added here
    }

    private sealed class JenkinsBuildList
    {
        [JsonPropertyName("allBuilds")]
        public List<ListedBuild> AllBuilds { get; set; }
    }

    private sealed class ListedBuild : JenkinsBase.BuildReference
    {
        [JsonPropertyName("result")]
        public string Result { get; set; }
    }

    public class ExtractedFile
    {
        public string FilePath { get; set; }
        public MemoryStream FileData { get; set; }

        public override string ToString()
        {
            return FilePath;
        }
    }

    #endregion
}
