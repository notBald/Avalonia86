using Avalonia86.Core;
using Avalonia86.Localization;
using Avalonia86.Tools;
using Avalonia86.Xplat;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using DynamicData;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Reactive.Linq;
using System.Runtime.InteropServices;
using static Avalonia86.Tools.JenkinsBase;
using static Avalonia86.Views.dlgUpdaterModel;
using IOPath = System.IO.Path;
using Avalonia86.DialogBox;

namespace Avalonia86.Views;

public partial class dlgUpdater : BaseWindow
{
    private readonly dlgUpdaterModel _m;

    //Start Avalonia86 with this argument to try the updater without downloading or installing anything.
    private readonly Download86Manager _dm = new(Program.Args != null && Array.IndexOf(Program.Args, "--test-updater") != -1);

    public dlgUpdater() : base("update")
    {
        _m = new dlgUpdaterModel(AppSettings.Settings, _dm);
        DataContext = _m;

        InitializeComponent();
        BaseInit();

        if (!Design.IsDesignMode)
            Loaded += DlgUpdater_Loaded;
        Closed += DlgUpdater_Closed;

        _m.UpdateLog.CollectionChanged += UpdateLog_CollectionChanged;
    }

    private void UpdateLog_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        Dispatcher.UIThread.Post(() => UptScrollViewer.ScrollToEnd());
    }

    private void DlgUpdater_Closed(object sender, EventArgs e)
    {
        _m.UpdateLog.CollectionChanged -= UpdateLog_CollectionChanged;
        _m.Dispose();
    }

    private void DlgUpdater_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= DlgUpdater_Loaded;

        var fj = new Download86Manager.FetchJob(_m.CurrentBuild);
        fj.Log += AddToChangeLog;
        fj.ErrorLog += ErrorToChangeLog;
        _dm.FetchMetadata(fj);
    }

    private void AddToChangeLog(string s)
    {
        _m.ChangeLog.Add(new LogEntery() { Entery = s });
    }

    private void ErrorToChangeLog(string s)
    {
        _m.HasCLError = _m.DM.LatestBuild == null;
        _m.ChangeLog.Add(new LogEntery() { Entery = s, IsError = true });
        _m.RaisePropertyChanged(nameof(dlgUpdaterModel.HasCLError));
    }

    private void btnUpdatel_Click(object sender, RoutedEventArgs e)
    {
        _m.TabIndex = 1;
        _m.HasUpdated = true;
        var dj = new Download86Manager.DownloadJob(_m.SelectedArtifact, _dm.SelectedBuild.Value)
        {
            Move86BoxToArchive = !string.IsNullOrWhiteSpace(_m.ArchiveName),
            DownloadExtras = _m.DownloadROMs,
            DownloadROMs = _m.DL_ROMS,
            DownloadAssets = _m.DownloadAssets,
            DownloadUsrSet = _m.DL_ROMs_USER_SET,
            ArchiveName = _m.ArchiveName,
            ArchivePath = _m.ArchivePath,
            PreserveROMs = _m.PreserveROMs,
            ArchiveVersion = _m.ArchiveVersion,
            ArchiveComment = _m.ArchiveComment,
            CurrentExe = _m.CurrentExe,
        };
        dj.Update += () =>
        {
            _m.RomsLastUpdated = _m.DM.LatestRomCommit;
            _m.AssetsLastUpdated = _m.DM.LatestAssetsCommit;
            _m.RaisePropertyChanged(nameof(dlgUpdaterModel.RomsLastUpdated));
            _m.RaisePropertyChanged(nameof(dlgUpdaterModel.AssetsLastUpdated));
        };
        dj.Log += AddToUpdateLog;
        dj.ErrorLog += ErrorToUpdateLog;
        _dm.Update86Box(dj);
        _m.RaisePropertyChanged(nameof(dlgUpdaterModel.HasUpdated));
    }
    private void AddToUpdateLog(string s)
    {
        _m.UpdateLog.Add(new LogEntery() { Entery = s });
    }

    private void ErrorToUpdateLog(string s)
    {
        _m.UpdateLog.Add(new LogEntery() { Entery = s, IsError = true });
    }

    private void btnCancel_Click(object sender, RoutedEventArgs e)
    {
        Close(DialogResult.Cancel);
    }

    private void btnSave_Click(object sender, RoutedEventArgs e)
    {
        var s = AppSettings.Settings;
        using (var t = s.BeginTransaction())
        {
            s.PrefNDR = _m.PrefNDR;
            s.UpdateROMs = _m.UpdateROMs;
            s.PreserveROMs = _m.PreserveROMs;
            s.PreferedOS = _m.SelectedOS.ID;
            s.PreferedCPUArch = _m.SelectedArch.ID;
            s.ArchivePath = _m.ArchivePath;

            t.Commit();
        }

        _m.Commit();
        _m.RaisePropertyChanged(nameof(dlgUpdaterModel.HasChanges));
    }

    private async void btnBrowse_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var text = L.T("Msg.SelectArchiveFolder");

        var fldName = await Dialogs.SelectFolder(_m.CurrentExe.VMExe ?? AppDomain.CurrentDomain.BaseDirectory, text, parent: this);

        if (!string.IsNullOrWhiteSpace(fldName))
        {
            _m.ArchivePath = fldName;

            if (!FolderHelper.IsDirectoryWritable(fldName))
            {
                await new DialogBoxBuilder(this)
                         .WithMessage(L.T("Msg.FolderNotWritable"))
                         .WithIcon(DialogIcon.Warning)
                         .ShowDialog();
            }
        }
    }
}

public class dlgUpdaterModel : ReactiveObject, IDisposable
{
    private dlgUpdaterModel _me;
    private IDtoNAME _sel_os, _sel_arch;
    private Artifact _sel_art;
    bool _pref_ndr, _upt_roms, _save_roms, _dl_roms;
    string _archive_path;

    private readonly Download86Manager _dm;
    private int _tab_idx;
    private readonly IDisposable _subscription;

    public ObservableCollection<LogEntery> ChangeLog { get; } = new();
    public ObservableCollection<LogEntery> UpdateLog { get; } = new();

    public bool Has86BoxFolder { get; private set; }
    public bool Has86BoxExe { get; private set; }
    public bool BoxFolderExist { get; private set; }

    public bool HasUpdated { get; set; }

    public int TabIndex { get => _tab_idx; set => this.RaiseAndSetIfChanged(ref _tab_idx, value); }

    public bool CanUpdate { get => _dm.LatestBuild != null && _dm.LatestBuild > CurrentBuild; }


    internal bool DL_ROMs_USER_SET = false, DL_ROMS;
    public bool DownloadROMs { get => _dl_roms; set { _dl_roms = value; DL_ROMs_USER_SET = true; } }
    public bool DownloadAssets { get; set; }

    public bool CanArchive { get => !string.IsNullOrWhiteSpace(_archive_path); }

    public List<IDtoNAME> Architectures { get; private set; }
    public List<IDtoNAME> OSs { get; private set; }

    public Download86Manager DM => _dm;

    private readonly ReadOnlyObservableCollection<JenkinsBase.Artifact> _artifacts;
    public ReadOnlyObservableCollection<JenkinsBase.Artifact> Artifacts => _artifacts;

    /// <summary>
    /// True if there is an error in the change log
    /// </summary>
    public bool HasCLError { get; set; }

    public DateTime? RomsLastUpdated { get; set; }

    public DateTime? AssetsLastUpdated { get; set; }
    public string RomsLastUpdatedStr
    {
        get
        {
            var d = RomsLastUpdated;
            if (d == null) return "N/A";

            return d.Value.ToString("d", CultureInfo.CurrentCulture);
        }
    }

    public string AssetsLastUpdatedStr
    {
        get
        {
            var d = AssetsLastUpdated;
            if (d == null) return "N/A";

            return d.Value.ToString("d", CultureInfo.CurrentCulture);
        }
    }

    public IDtoNAME SelectedArch
    {
        get => _sel_arch;
        set
        {
            if (!ReferenceEquals(value, _sel_arch))
            {
                this.RaiseAndSetIfChanged(ref _sel_arch, value);
                this.RaisePropertyChanged(nameof(HasChanges));

                if (Artifacts != null)
                    SelectArtifact();
            }
        }
    }
    public IDtoNAME SelectedOS 
    { 
        get => _sel_os;
        set
        {
            if (!ReferenceEquals(value, _sel_os))
            {
                this.RaiseAndSetIfChanged(ref _sel_os, value);
                this.RaisePropertyChanged(nameof(HasChanges));

                if (Artifacts != null)
                    SelectArtifact();
            }
        }
    }
    public bool PrefNDR 
    {
        get => _pref_ndr;
        set
        {
            if (value != _pref_ndr)
            {
                this.RaiseAndSetIfChanged(ref _pref_ndr, value);
                this.RaisePropertyChanged(nameof(HasChanges));

                if (Artifacts != null)
                    SelectArtifact();
            }
        } 
    }
    public bool UpdateROMs
    {
        get => _upt_roms;
        set
        {
            if (value != _upt_roms)
            {
                this.RaiseAndSetIfChanged(ref _upt_roms, value);
                this.RaisePropertyChanged(nameof(HasChanges));
            }
        }
    }

    public bool PreserveROMs
    {
        get => _save_roms;
        set
        {
            if (value != _save_roms)
            {
                this.RaiseAndSetIfChanged(ref _save_roms, value);
                this.RaisePropertyChanged(nameof(HasChanges));
            }
        }
    }

    public string ArchivePath
    {
        get => _archive_path;
        set
        {
            if (value != _archive_path)
            {
                this.RaiseAndSetIfChanged(ref _archive_path, value);
                this.RaisePropertyChanged(nameof(CanArchive));
                this.RaisePropertyChanged(nameof(HasChanges));
            }
        }
    }

    public string ArchiveName { get; set; }
    public string ArchiveVersion { get; set; }
    public string ArchiveComment { get; set; }

    public Artifact SelectedArtifact 
    { 
        get => _sel_art;
        set => this.RaiseAndSetIfChanged(ref _sel_art, value);
    }

    public int CurrentBuild
    {
        get
        {
            int b;
            if (!int.TryParse(CurrentExe.Build, out b))
                b = -1;

            return b;
        }
    }

    public bool HasChanges
    {
        get
        {
            if (_me == null)
                return false;

            return !ReferenceEquals(_me.SelectedArch, SelectedArch) ||
                   !ReferenceEquals(_me.SelectedOS, SelectedOS) ||
                   _me.PrefNDR != PrefNDR ||
                   _me.UpdateROMs != UpdateROMs ||
                   _me.PreserveROMs != PreserveROMs ||
                   !string.Equals(_me.ArchivePath, ArchivePath);
        }
    }

    public ExeModel CurrentExe { get; private set; } = new();

    internal dlgUpdaterModel(AppSettings s, Download86Manager dm)
    {
        _dm = dm;
        Attach();

        Architectures = new List<IDtoNAME> 
        { 
            new IDtoNAME() { ID = "arm", Name = L.T("Msg.Arm64") },
            new IDtoNAME() { ID = "64", Name = L.T("Msg.X64")}
        };

        OSs = new()
        {
            new IDtoNAME() { ID = "linux", Name = L.T("Msg.Linux") },
            new IDtoNAME() { ID = "mac", Name = "macOS" },
            new IDtoNAME() { ID = "windows", Name = L.T("Msg.Windows") },
        };

        if (Design.IsDesignMode)
        {
            Has86BoxFolder = true;

            CurrentExe.Version = "3.11";
            CurrentExe.Arch = "x86";
            CurrentExe.Build = "3110";
            CurrentExe.VMExe = @"c:\86Box\86Box.exe";
            CurrentExe.VMRoms = @"c:\86Box\roms";
            SelectedArch = Architectures[0];
            SelectedOS = OSs[0];
        }
        else
        {
            var name = s.PreferedCPUArch;
            if (name != null)
            {
                foreach (var arch in Architectures)
                {
                    if (string.Equals(name, arch.ID))
                    {
                        SelectedArch = arch;
                        break;
                    }
                }
            }
            name = s.PreferedOS;
            if (name != null)
            {
                foreach (var os in OSs)
                {
                    if (string.Equals(name, os.ID))
                    {
                        SelectedOS = os;
                        break;
                    }
                }
            }
            if (SelectedOS == null)
            {
                if (CurrentApp.IsLinux)
                    SelectedOS = OSs[0];
                else if (CurrentApp.IsWindows)
                    SelectedOS = OSs[2];
                else
                    SelectedOS = OSs[1];
            }
            if (SelectedArch == null)
            {
                if (RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
                    SelectedArch = Architectures[0];
                else
                    SelectedArch = Architectures[1];
            }
            UpdateROMs = s.UpdateROMs;
            PreserveROMs = s.PreserveROMs;
            PrefNDR = s.PrefNDR;
            ArchivePath = s.ArchivePath;

            var exe_fld = s.EXEdir;
            Has86BoxFolder = !string.IsNullOrWhiteSpace(exe_fld) && Directory.Exists(exe_fld);

            if (!Has86BoxFolder)
            {
                bool is_writable = false;
                var dir = CurrentApp.StartupPath;
                if (dm.IsTestMode)
                {
                    //Same folder as below, but without creating it.
                    exe_fld = IOPath.Combine(dir, "86Box");
                    Has86BoxFolder = true;
                    is_writable = true;
                }
                else if (Directory.Exists(dir))
                {
                    dir = IOPath.Combine(dir, "86Box");
                    if (!Directory.Exists(dir))
                    {
                        try
                        {
                            Directory.CreateDirectory(dir);
                            is_writable = true;
                        }
                        catch { }
                    }
                    else
                    {
                        is_writable = FolderHelper.IsDirectoryWritable(dir);
                    }

                    if (is_writable)
                    {
                        try 
                        { 
                            s.EXEdir = dir;
                            exe_fld = dir;
                            Has86BoxFolder = true;
                        }
                        catch { is_writable = false; }
                    }
                }

                if (!is_writable)
                    return;
            }

            CurrentExe.Version = "N/A";
            CurrentExe.Arch = "N/A";
            CurrentExe.Build = "N/A";
            CurrentExe.VMExe = "N/A";
            //CurrentExe.VMRoms = "N/A";

            //We will always have a ROM folder, as the 86Box folder is required to exist. Though, the roms
            //folder might not exist.
            CurrentExe.VMRoms = s.ROMdir;
            if (string.IsNullOrWhiteSpace(CurrentExe.VMRoms) || !FolderHelper.IsValidFilePath(CurrentExe.VMRoms))
                CurrentExe.VMRoms = IOPath.Combine(exe_fld, "roms");
            CurrentExe.VMAssets = s.AssetDir;
            if (string.IsNullOrWhiteSpace(CurrentExe.VMAssets) || !FolderHelper.IsValidFilePath(CurrentExe.VMAssets))
                CurrentExe.VMAssets = IOPath.Combine(exe_fld, "assets");

            //Looks through the files to determine when they were last updated.
            if (Directory.Exists(CurrentExe.VMRoms))
                RomsLastUpdated = FolderHelper.GetAModifiedDate(CurrentExe.VMRoms);
            if (Directory.Exists(CurrentExe.VMAssets))
                AssetsLastUpdated = FolderHelper.GetAModifiedDate(CurrentExe.VMAssets);

            var (exe, info) = VMCenter.GetPathExeInfo();
            if (info != null)
            {
                Has86BoxExe = true;

                if (info.FilePrivatePart > 0)
                    CurrentExe.Build = "" + info.FilePrivatePart;
                if (info.FileMajorPart > 0)
                    CurrentExe.Version = $"{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart}";
                if (!string.IsNullOrWhiteSpace(info.Arch))
                    CurrentExe.Arch = info.Arch;
                CurrentExe.VMExe = exe;

                ArchiveName = $"86Box {CurrentExe.Version} - build {CurrentExe.Build}";
                ArchiveVersion = CurrentExe.Version;
            }

            _subscription = _dm.Artifacts.Connect()
                .Filter(s => !s.FileName.Contains("source", StringComparison.OrdinalIgnoreCase))
                //.ObserveOn(RxApp.MainThreadScheduler) //<-- We switch over to the UI thread.
                .Bind(out _artifacts)
                .Subscribe();
        }

        Commit();
    }

    private void _dm_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        //Note, these are "invoked", meaning the background thread is waiting until we've
        //      done our work. This isn't strickly needed, but I'm being extra safe.
        if (e.PropertyName == nameof(Download86Manager.SelectedBuild))
        {
            //The list of artifacts has been replaced
            SelectArtifact();
            this.RaisePropertyChanged(nameof(DownloadROMs));
        }
        else if (e.PropertyName == nameof(Download86Manager.LatestBuild))
        {
            this.RaisePropertyChanged(nameof(CanUpdate));
        }
    }

    private void SelectArtifact()
    {
        Artifact candidate = null;
        Artifact fallback = null;
        bool has_ndr = false;
        bool dl_roms = false;
        bool dl_assets = false;

        //We adjust the selection to the prefered artifact
        if (Artifacts != null)
        {
            foreach (var art in Artifacts)
            {
                if (art.FileName.Contains(SelectedOS.ID, StringComparison.InvariantCultureIgnoreCase))
                {
                    fallback = art;

                    if (art.FileName.Contains("-" + SelectedArch.ID, StringComparison.InvariantCultureIgnoreCase))
                    {
                        if (candidate == null || has_ndr != PrefNDR)
                        {
                            candidate = art;
                            has_ndr = art.FileName.Contains("-NDR-");
                        }
                    }
                }
            }

            if (candidate == null)
            {
                candidate = fallback;

                if (candidate == null && Artifacts.Count > 0)
                    candidate = Artifacts[0];
            }
            SelectedArtifact = candidate;
        }

        if (UpdateROMs && (RomsLastUpdated == null || _dm.LatestRomCommit != null && (_dm.LatestRomCommit.Value > RomsLastUpdated.Value)))
        {
            dl_roms = true;
        }

        if (UpdateROMs && (AssetsLastUpdated == null || _dm.LatestAssetsCommit != null && (_dm.LatestAssetsCommit.Value > AssetsLastUpdated.Value)))
        {
            dl_assets = true;
        }

        DL_ROMS = dl_roms;
        DownloadROMs = dl_roms || dl_assets;
        DownloadAssets = dl_assets;
        DL_ROMs_USER_SET = false;
    }

    public void Commit()
    {
        _me = (dlgUpdaterModel)MemberwiseClone();
    }

    public void Dispose()
    {
        Detach();
    }

    private void Attach()
    {
        _dm.PropertyChanged += _dm_PropertyChanged;
    }

    private void Detach()
    {
        _dm.PropertyChanged -= _dm_PropertyChanged;
        if (_subscription != null)
            _subscription.Dispose();
    }

    public class LogEntery
    {
        public DateTime Created { get; } = DateTime.Now;

        public string Entery { get; set; }

        public bool IsError { get; set; }
    }

    public class IDtoNAME
    {
        public string ID { get; set; }
        public string Name { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}