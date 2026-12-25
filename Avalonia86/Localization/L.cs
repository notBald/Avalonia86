using Avalonia;
using Avalonia.Controls;
using Avalonia86.Core;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Avalonia86.Localization;

internal static class L
{
    private static IReadOnlyDictionary<string, string> _strings = En;

    private static readonly IReadOnlyDictionary<string, string> En = new Dictionary<string, string>
    {
        // Tray
        ["Tray.Show"] = "Show Avalonia86",
        ["Tray.Settings"] = "Settings",
        ["Tray.Exit"] = "Exit",

        // Menu
        ["Menu.File"] = "_File",
        ["Menu.NewVm"] = "New Virtual Machine",
        ["Menu.DeleteVm"] = "Delete Virtual Machine",
        ["Menu.Exit"] = "Exit",
        ["Menu.Machine"] = "_Machine",
        ["Menu.StartMachine"] = "Start Machine",
        ["Menu.StopMachine"] = "Stop Machine",
        ["Menu.CtrlAltDel"] = "Send Ctrl-Alt-Del",
        ["Menu.ResetMachine"] = "Reset Machine",
        ["Menu.Configure"] = "Configure",
        ["Menu.Tools"] = "_Tools",
        ["Menu.ProgramSettings"] = "Program Settings",
        ["Menu.EditVmSettings"] = "Edit VM Settings",
        ["Menu.Update86Box"] = "Update 86Box",

        // Toolbar
        ["Toolbar.SortOrder"] = "Sort order",
        ["Toolbar.SortDirection"] = "Direction",
        ["Toolbar.Start"] = "Start",
        ["Toolbar.Stop"] = "Stop",
        ["Toolbar.Resume"] = "Resume",
        ["Toolbar.Settings"] = "Settings",
        ["Toolbar.ExeManager"] = "Exe Manager",

        // Status
        ["Status.AllVms"] = "All VMs:",
        ["Status.Running"] = "Running:",
        ["Status.Stopped"] = "Stopped:",

        // Search
        ["Search.Filter"] = "Filter",

        // Context Menu
        ["Ctx.Pause"] = "Pause",
        ["Ctx.Kill"] = "Kill",
        ["Ctx.WipeConfig"] = "Wipe config",
        ["Ctx.Edit"] = "Edit",
        ["Ctx.Clone"] = "Clone",
        ["Ctx.Remove"] = "Remove",
        ["Ctx.OpenFolder"] = "Open folder in Explorer",
        ["Ctx.OpenConfig"] = "Open config file",
        ["Ctx.CreateShortcut"] = "Create a desktop shortcut",

        // Info Panel
        ["Info.TotalUptime"] = "Total uptime:",
        ["Info.WasLastRun"] = "Was last run:",
        ["Info.WasStarted"] = "Was started:",
        ["Info.PrinterTray"] = "Printer Tray",
        ["Info.Screenshots"] = "Screenshots:",
        ["Info.VmAge"] = "VM Age",
        ["Info.Unknown"] = "Unknown",
        ["Info.Uptime"] = "Uptime",
        ["Info.PlayCount"] = "Play count",
        ["Info.DiskUsage"] = "Disk usage",
        ["Info.Calculating"] = "Calculating...",
        ["Info.None"] = "(None)",
        ["Info.FolderMissing"] = "Failed to find the VM's folder",
        ["Info.HelpBrowse"] = "Give me a helping hand",
        ["Info.SysDesc"] = "System description:",
        ["Info.Notes"] = "Notes:",

        // Dialog common
        ["Dialog.RunningVmsTitle"] = "Virtual machines are still running",
        ["Dialog.RunningVmsBody"] = "Some virtual machines are still running. It's recommended you stop them first before closing Avalonia 86.\n\nDo you want to stop them now?",
        ["Dialog.RunningVmsQ"] = "Do you want to stop them now?",

        // Common dialog buttons
        ["Dlg.Settings"] = "Settings",
        ["Dlg.Defaults"] = "Defaults",
        ["Dlg.OK"] = "OK",
        ["Dlg.Cancel"] = "Cancel",
        ["Dlg.Apply"] = "Apply",
        ["Dlg.Add"] = "Add",
        ["Dlg.Remove"] = "Remove",
        ["Dlg.Edit"] = "Edit",
        ["Dlg.Browse"] = "Browse",
        ["Dlg.BrowseDots"] = "Browse...",
        ["Dlg.Clone"] = "Clone",
        ["Dlg.Close"] = "Close",
        ["Dlg.SaveSettings"] = "Save settings",
        ["Dlg.ImportFolder"] = "Import folder",

        // Tab headers
        ["Tab.General"] = "General",
        ["Tab.Behaviour"] = "Behaviour",
        ["Tab.Executable"] = "Executable",
        ["Tab.Advanced"] = "Advanced",
        ["Tab.About"] = "About",
        ["Tab.Register"] = "Register",
        ["Tab.MassImport"] = "Mass Import",
        ["Tab.Status"] = "Status",
        ["Tab.Update"] = "Update",
        ["Tab.Download"] = "Download",
        ["Tab.Information"] = "Information",
        ["Tab.Settings"] = "Settings",

        // GroupBox headers
        ["Grp.Paths"] = "Paths",
        ["Grp.Appearance"] = "Appearance",
        ["Grp.TrayBehaviour"] = "Tray behaviour",
        ["Grp.Startup"] = "Startup",
        ["Grp.Logging"] = "Logging",
        ["Grp.Miscellaneous"] = "Miscellaneous",
        ["Grp.LocationNew"] = "Location for new or existing files",
        ["Grp.AfterRegister"] = "After registering the VM",
        ["Grp.Fundamentals"] = "Fundamentals",
        ["Grp.CloneMachine"] = "Clone machine",
        ["Grp.Description"] = "Description",
        ["Grp.Comment"] = "Comment",
        ["Grp.InstalledBuild"] = "Installed build",
        ["Grp.LatestBuild"] = "Latest build",
        ["Grp.Changelog"] = "Changelog",
        ["Grp.SelectNewVersion"] = "Select new version",
        ["Grp.SelectBuild"] = "Select a build of 86Box",
        ["Grp.ArchiveCurrent"] = "Archive current build",
        ["Grp.UpdateLog"] = "Update log",
        ["Grp.CurrentBuild"] = "Current build",
        ["Grp.CurrentFirmware"] = "Current Firmware / ROMs",
        ["Grp.PreservingBuild"] = "Preserving current build",
        ["Grp.SelectionNewBuild"] = "Selection of new build",
        ["Grp.AboutVersion"] = "About this version",
        ["Grp.AltExes"] = "Alternative 86Box executables",

        // Settings dialog
        ["Cfg.PathDefaultExe"] = "Path to the default 86Box executable:",
        ["Cfg.ExeVersion"] = "86Box version:",
        ["Cfg.DefaultVmPath"] = "Default destination path for new virtual machines:",
        ["Cfg.PathRoms"] = "Path to roms:",
        ["Cfg.PathAssets"] = "Path to assets:",
        ["Cfg.CompactList"] = "Show a compacted list of machines",
        ["Cfg.Toolbar86"] = "Enable 86Box Settings toolbar button",
        ["Cfg.ToolbarPS"] = "Enable Executable Settings toolbar button",
        ["Cfg.AppTheme"] = "Application theme: ",
        ["Cfg.AppLanguage"] = "UI language: ",
        ["Cfg.TrayIcon"] = "Enable tray icon",
        ["Cfg.MinToTray"] = "Minimize Avalonia86 to tray icon",
        ["Cfg.CloseToTray"] = "Close Avalonia86 to tray icon",
        ["Cfg.AllowInstances"] = "Allow multiple instances of Avalonia86",
        ["Cfg.MinOnStart"] = "Minimize Avalonia86 when a VM is started",
        ["Cfg.PreferDefault"] = "Prefer default executable",
        ["Cfg.EnableLogging"] = "Enable 86Box logging to file",
        ["Cfg.EnableConsole"] = "Enable 86Box console window",
        ["Cfg.RenameFolders"] = "Rename the VM's folder when changing the name of a VM",

        // Add VM dialog
        ["Add.Title"] = "Add a virtual machine",
        ["Add.StartVm"] = "Start the virtual machine",
        ["Add.ConfigVm"] = "Configure the virtual machine",
        ["Add.DoNothing"] = "Do nothing",
        ["Add.Name"] = "Name:",
        ["Add.Category"] = "Category:",
        ["Add.Description"] = "Description:",
        ["Add.ImportFrom"] = "Import VM files from:",
        ["Add.VmsToImport"] = "VMs to import:",

        // Edit VM dialog
        ["Edt.Title"] = "Edit a virtual machine",
        ["Edt.VmPath"] = "VM Path:",

        // Clone VM dialog
        ["Cln.Title"] = "Clone a virtual machine",
        ["Cln.MachineToClone"] = "Machine to clone:",
        ["Cln.NameOfClone"] = "Name of cloned machine will be:",
        ["Cln.CopyInProgress"] = "Copy in progress:",

        // Updater dialog
        ["Upd.Title"] = "86Box Updater",
        ["Upd.UpdateLatest"] = "Update to latest 86Box",
        ["Upd.InstallBuild"] = "Install build {0}",
        ["Upd.FindBuild"] = "Find build:",
        ["Upd.OnlyReleases"] = "Only official releases",
        ["Upd.PickBuild"] = "Use this build",
        ["Upd.SelectArtifact"] = "Select artifact:",
        ["Upd.AlsoDownloadRoms"] = "Also download ROMs / Assets",
        ["Upd.Name"] = "Name:",
        ["Upd.Version"] = "Version:",
        ["Upd.Comment"] = "Comment:",
        ["Upd.ArchiveNote"] = "If you do not want this build archived, leave the name blank.",
        ["Upd.CpuArch"] = "CPU architecture:",
        ["Upd.Executable"] = "Executable:",
        ["Upd.Path"] = "Path:",
        ["Upd.LastUpdated"] = "Last updated:",
        ["Upd.PrefCpuArch"] = "Preferred CPU arch:",
        ["Upd.PrefOS"] = "Preferred OS:",
        ["Upd.PrefNDR"] = "Prefer New Dynamic Recompiler",
        ["Upd.UpdateRoms"] = "Also update ROMs / Firmware",
        ["Upd.PreserveRoms"] = "Also preserve ROMs / Firmware",
        ["Upd.PreserveNote"] = "Note, Avalonia86 will only preserve ROMs when you're both archiving 86Box and downloading new ROMs.",
        ["Upd.RomsNote"] = "If update roms is set, Avalonia86 will check the box if the stored ROMs are older than the last Github commit on the ROMs repository.",
        ["Upd.PreserveBuildText"] = "If you wish to keep the current version of 86Box, set an archive folder:",
        ["Upd.FolderNotSet"] = "Folder for 86Box not set",
        ["Upd.SetPathNote"] = "Please set 86Box path in program settings",
        ["Upd.DownloadNote"] = "(You can then download 86Box from here)",

        // Add Executable dialog
        ["Axe.Title"] = "Add 86Box Executable",
        ["Axe.PathExe"] = "Path to the 86Box executable:",
        ["Axe.ExeVersion"] = "86Box version:",
        ["Axe.PathRoms"] = "Path to roms:",
        ["Axe.PathAssets"] = "Path to assets:",
        ["Axe.DescriptiveName"] = "Descriptive name:",
        ["Axe.CorrectVersion"] = "Correct version:",
        ["Axe.Comment"] = "Comment:",

        // Welcome page
        ["Wel.Title"] = "Welcome to Avalonia 86",
        ["Wel.BasedOn"] = "Based on work by David Simunič and Laci bá'.",
        ["Wel.Intro"] = "This is a front end for 86Box. Note, 86Box now includes a built-in manager.",
        ["Wel.Quickstart"] = "Quickstart",
        ["Wel.Step1"] = " 1. Go to Tools -> Program Settings",
        ["Wel.Step2"] = " 2. Select an 86Box executable and a VM folder",
        ["Wel.Step3"] = " 3. Save settings",
        ["Wel.Step4"] = " 4. Go to Files -> New Virtual Machine",
        ["Wel.Step5"] = " 5. Write \"IBM PC\" as the name",
        ["Wel.Step6"] = " 6. Click the \"Add\" button",
        ["Wel.Step7"] = " 7. Start the VM",
        ["Wel.Questions"] = "Questions",
        ["Wel.Q1"] = " Q. Must all virtual machines reside in the VM folder?",
        ["Wel.A1"] = " A. No, it's just for convenience.",
        ["Wel.Q2"] = " Q. How do I edit a virtual machine?",
        ["Wel.A2"] = " A. Right click on the VM and pick \"Edit\".",
        ["Wel.Q3"] = " Q. How do I add an existing machine?",
        ["Wel.A3"] = " A. Use \"New Virtual Machine\", but set the location to an existing VM folder.",
        ["Wel.Q4"] = " Q. Can I move a VM's folder to a different disk?",
        ["Wel.A4"] = " A. Go right ahead. Avalonia 86 will ask you where the VM is now located, that's all.",

        // Hardware info
        ["HW.System"] = "System",
        ["HW.Display"] = "Display",
        ["HW.Audio"] = "Audio",
        ["HW.Storage"] = "Storage",
        ["HW.InputDevices"] = "Input Devices",
        ["HW.Machine"] = "Machine:",
        ["HW.Type"] = "Type:",
        ["HW.Memory"] = "Memory:",
        ["HW.Mem.Conventional"] = "Conventional: {0}",
        ["HW.Mem.Upper"] = "Upper (UMB): {0}",
        ["HW.Mem.Extended"] = "Extended (XMS): {0}",
        ["HW.Mem.Ems"] = "Expanded (EMS): {0}",
        ["HW.Mem.Software"] = "Set up by software: {0}",
        ["HW.Mem.Unknown"] = "Not supported: {0}",
        ["HW.Mem.Gap"] = "There is no memory between {0} KB and {1} KB",
        ["HW.Mem.Overlap"] = "{2} overlaps with {3} from {0} KB to {1} KB",
        ["HW.Mem.Motherboard"] = "the motherboard",
        ["HW.Mem.Unused"] = "{0} is not set up to add any memory",
        ["HW.CPU"] = "CPU:",
        ["HW.Graphics"] = "Graphics:",
        ["HW.Accelerator"] = "Accelerator:",
        ["HW.Sound"] = "Sound:",
        ["HW.MIDI"] = "MIDI:",
        ["HW.Floppy"] = "Floppy:",
        ["HW.HardDisk"] = "Hard Disk:",
        ["HW.CDDrive"] = "CD-drive:",
        ["HW.Mouse"] = "Mouse:",
        ["HW.Joystick"] = "Joystick:",

        // Executable selector
        ["Exe.PreferredExe"] = "Preferred 86Box executable",
        ["Exe.Version"] = "Version:",
        ["Exe.CpuArch"] = "CPU architecture:",
        ["Exe.ExePath"] = "86Box executable:",
        ["Exe.FirmwareFolder"] = "Firmware folder:",
        ["Exe.AssetsFolder"] = "Assets folder:",
        ["Exe.Comment"] = "Comment:",

        // Column headers
        ["Col.Use"] = "Use",
        ["Col.Name"] = "Name",
        ["Col.Path"] = "Path",
        ["Col.Version"] = "Version",
        ["Col.Import"] = "Import",
        ["Col.Folder"] = "Folder",

        // Watermarks
        ["Wm.EnterName"] = "Enter name",
        ["Wm.EnterDesc"] = "Enter description",
        ["Wm.EnterComment"] = "Enter comment",
        ["Wm.DescribeVm"] = "Describe the virtual machine",
        ["Wm.EnterNotes"] = "Enter notes about the virtual machine",

        // About page
        ["Abt.AppName"] = "Avalonia 86",
        ["Abt.Copyright"] = "Copyright © 2018-2022 David Simunič",
        ["Abt.LicenseContrib"] = "License and contributors:",
        ["Abt.SourceCode"] = "Source code and related projects:",

        // Status strings
        ["Sts.NotSet"] = "Not set",
        ["Sts.Unknown"] = "Unknown",
        ["Sts.DefaultExe"] = "Default 86Box executable",
        ["Sts.ExeNotFound"] = "Executable not found!",

        // Code-behind strings
        ["Msg.SettingsLoadFail"] = "Settings could not be loaded, sorry.",
        ["Msg.Failure"] = "Failure",
        ["Msg.UnsavedChanges"] = "Unsaved changes",
        ["Msg.UnsavedChangesBody"] = "Would you like to save the changes you've made to the settings?",
        ["Msg.SelectLogFile"] = "Select a file where 86Box logs will be saved",
        ["Msg.LogFilter"] = "Log files (*.log)|*.log",
        ["Msg.FileDlgFail"] = "Failed to open file dialog.",
        ["Msg.ResetConfirm"] = "All settings will be reset to their default values. Do you wish to continue?",
        ["Msg.ResetTitle"] = "Settings will be reset",
        ["Msg.Select86BoxFolder"] = "Select a folder where 86Box program files and the roms folder are located",
        ["Msg.SelectVmFolder"] = "Select a folder where your virtual machines (configs, nvr folders, etc.) will be located",
        ["Msg.SelectRomFolder"] = "Select the folder where 86Box can find firmware and bios files",
        ["Msg.SelectAssetFolder"] = "Select the folder where 86Box can find asset files",
        ["Msg.SelectArchiveFolder"] = "Select a folder where 86Box builds will be archived",
        ["Msg.FolderNotWritable"] = "The selected folder is not writable.",
        ["Msg.SelectExeFile"] = "Select an 86Box executable",
        ["Msg.SelectRomFolderShort"] = "Select a ROM folder for 86Box",
        ["Msg.SelectAssetFolderShort"] = "Select a Asset folder for 86Box",
        ["Msg.FileNotExecutable"] = "The file is not executable, do you wish to add it anyway?",
        ["Msg.FileNotProgram"] = "File {0} is not a program.",
        ["Msg.SelectImportFolder"] = "Select a folder that will be searched for virtual machines",
        ["Msg.NoVmFound"] = "Sorry, didn't find any Virtual Machines.",
        ["Msg.SelectVmDestFolder"] = "Select a folder where the 86Box files are (to be) located",
        ["Msg.SelectScanFolder"] = "Select a folder to scan for 86Box executables",
        ["Msg.ImportWarning"] = "Warning: the UI will be unresponsive while importing.",
        ["Msg.VmNotFound"] = "Virtual machine not found",
        ["Msg.VmNotFoundBody"] = "The virtual machine \"{0}\" could not be found. It may have been removed or the specified name is incorrect.",
        ["Msg.DbSaveFail"] = "VMs and Settings will not be saved.",
        ["Msg.DbSaveFailBody"] = "Failed to create DataBase for settings.",
        ["Msg.NoVmFolder"] = "No VM Folder",
        ["Msg.NoVmFolderBody"] = "You need to set a VM folder in settings or select a folder.",
        ["Msg.NoVmFolderSettings"] = "You need to set a VM folder in settings!",
        ["Msg.FolderInUse"] = "Folder already in use",
        ["Msg.FolderInUseBody"] = "The folder you selected is already used by the VM \"{0}\"",
        ["Msg.NoVmSelected"] = "No VM folder",
        ["Msg.NoVmSelectedBody"] = "You must select a default location for virtual machines, do it in settings.",
        ["Msg.CloneCancel"] = "Cloning is in progress, do you really want to cancel it?",
        ["Msg.CloneFatal"] = "Fatal error, failed to find machine that was to be cloned",
        ["Msg.DbReadError"] = "Import failed",
        ["Msg.DbReadErrorBody"] = "There was an error reading from the database, try again.",
        ["Msg.ImportFail"] = "Import failed",
        ["Msg.ImportFailBody"] = "Virtual machine could not be imported: {0}",
        ["Msg.ImportRegFail"] = "Virtual machine was copied but could not be registered: {0}",
        ["Msg.ImportSuccess"] = "Success",
        ["Msg.ImportSuccessBody"] = "Virtual machine \"{0}\" was successfully created, files were copied to the VM folder. Don't forget to configure your config!",
        ["Msg.EditFail"] = "Unable to save edit: {0}",
        ["Msg.SelectFolderDlg"] = "Select the folder where the virtual machine's (configs, nvr folders, etc.) is located",
        ["Msg.VmFolderInUse"] = "Folder already in use",
        ["Msg.VmFolderInUseBody"] = "The folder you selected is already used by the VM \"{0}\"",
        ["Msg.ExeNotCompatible"] = "Unknown - may not be compatible",
        ["Msg.AuthorFileNotLoaded"] = "Author file not loaded.",
        ["Msg.Arm64"] = "ARM64",
        ["Msg.X64"] = "Intel/AMD x64",
        ["Msg.Linux"] = "Linux",
        ["Msg.Windows"] = "Windows",
        ["Msg.ImportNoSelection"] = "You have not selected any virtual machines to import.",
        ["Msg.ImportNoFolder"] = "Please select a folder for imported virtual machines in the program settings.",
    };

    private static readonly IReadOnlyDictionary<string, string> ZhHans = new Dictionary<string, string>
    {
        // Tray
        ["Tray.Show"] = "显示 Avalonia86",
        ["Tray.Settings"] = "设置",
        ["Tray.Exit"] = "退出",

        // Menu
        ["Menu.File"] = "文件(_F)",
        ["Menu.NewVm"] = "新建虚拟机",
        ["Menu.DeleteVm"] = "删除虚拟机",
        ["Menu.Exit"] = "退出",
        ["Menu.Machine"] = "虚拟机(_M)",
        ["Menu.StartMachine"] = "启动虚拟机",
        ["Menu.StopMachine"] = "停止虚拟机",
        ["Menu.CtrlAltDel"] = "发送 Ctrl-Alt-Del",
        ["Menu.ResetMachine"] = "重置虚拟机",
        ["Menu.Configure"] = "配置",
        ["Menu.Tools"] = "工具(_T)",
        ["Menu.ProgramSettings"] = "程序设置",
        ["Menu.EditVmSettings"] = "编辑虚拟机设置",
        ["Menu.Update86Box"] = "更新 86Box",

        // Toolbar
        ["Toolbar.SortOrder"] = "排序方式",
        ["Toolbar.SortDirection"] = "排序方向",
        ["Toolbar.Start"] = "启动",
        ["Toolbar.Stop"] = "停止",
        ["Toolbar.Resume"] = "继续",
        ["Toolbar.Settings"] = "设置",
        ["Toolbar.ExeManager"] = "可执行文件管理",

        // Status
        ["Status.AllVms"] = "虚拟机总数：",
        ["Status.Running"] = "运行中：",
        ["Status.Stopped"] = "已停止：",

        // Search
        ["Search.Filter"] = "筛选",

        // Context Menu
        ["Ctx.Pause"] = "暂停",
        ["Ctx.Kill"] = "强制结束",
        ["Ctx.WipeConfig"] = "清除配置",
        ["Ctx.Edit"] = "编辑",
        ["Ctx.Clone"] = "克隆",
        ["Ctx.Remove"] = "移除",
        ["Ctx.OpenFolder"] = "在资源管理器中打开文件夹",
        ["Ctx.OpenConfig"] = "打开配置文件",
        ["Ctx.CreateShortcut"] = "创建桌面快捷方式",

        // Info Panel
        ["Info.TotalUptime"] = "总运行时长：",
        ["Info.WasLastRun"] = "上次运行：",
        ["Info.WasStarted"] = "启动于：",
        ["Info.PrinterTray"] = "打印托盘",
        ["Info.Screenshots"] = "截图：",
        ["Info.VmAge"] = "虚拟机年龄",
        ["Info.Unknown"] = "未知",
        ["Info.Uptime"] = "运行时长",
        ["Info.PlayCount"] = "运行次数",
        ["Info.DiskUsage"] = "磁盘占用",
        ["Info.Calculating"] = "计算中...",
        ["Info.None"] = "（无）",
        ["Info.FolderMissing"] = "未找到该虚拟机的文件夹",
        ["Info.HelpBrowse"] = "帮我重新定位",
        ["Info.SysDesc"] = "系统描述：",
        ["Info.Notes"] = "备注：",

        // Dialog common
        ["Dialog.RunningVmsTitle"] = "仍有虚拟机在运行",
        ["Dialog.RunningVmsBody"] = "当前仍有虚拟机在运行。建议先停止后再关闭 86Box Manager。\n\n是否现在停止？",
        ["Dialog.RunningVmsQ"] = "是否现在停止？",

        // Common dialog buttons
        ["Dlg.Settings"] = "设置",
        ["Dlg.Defaults"] = "默认",
        ["Dlg.OK"] = "确定",
        ["Dlg.Cancel"] = "取消",
        ["Dlg.Apply"] = "应用",
        ["Dlg.Add"] = "添加",
        ["Dlg.Remove"] = "移除",
        ["Dlg.Edit"] = "编辑",
        ["Dlg.Browse"] = "浏览",
        ["Dlg.BrowseDots"] = "浏览...",
        ["Dlg.Clone"] = "克隆",
        ["Dlg.Close"] = "关闭",
        ["Dlg.SaveSettings"] = "保存设置",
        ["Dlg.ImportFolder"] = "导入文件夹",

        // Tab headers
        ["Tab.General"] = "常规",
        ["Tab.Behaviour"] = "行为",
        ["Tab.Executable"] = "可执行文件",
        ["Tab.Advanced"] = "高级",
        ["Tab.About"] = "关于",
        ["Tab.Register"] = "注册",
        ["Tab.MassImport"] = "批量导入",
        ["Tab.Status"] = "状态",
        ["Tab.Update"] = "更新",
        ["Tab.Download"] = "下载",
        ["Tab.Information"] = "信息",
        ["Tab.Settings"] = "设置",

        // GroupBox headers
        ["Grp.Paths"] = "路径",
        ["Grp.Appearance"] = "外观",
        ["Grp.TrayBehaviour"] = "托盘行为",
        ["Grp.Startup"] = "启动",
        ["Grp.Logging"] = "日志",
        ["Grp.Miscellaneous"] = "其他",
        ["Grp.LocationNew"] = "新建或已有文件的位置",
        ["Grp.AfterRegister"] = "注册虚拟机后",
        ["Grp.Fundamentals"] = "基本信息",
        ["Grp.CloneMachine"] = "克隆虚拟机",
        ["Grp.Description"] = "描述",
        ["Grp.Comment"] = "备注",
        ["Grp.InstalledBuild"] = "已安装版本",
        ["Grp.LatestBuild"] = "最新版本",
        ["Grp.Changelog"] = "更新日志",
        ["Grp.SelectNewVersion"] = "选择新版本",
        ["Grp.SelectBuild"] = "选择 86Box 构建版本",
        ["Grp.ArchiveCurrent"] = "归档当前版本",
        ["Grp.UpdateLog"] = "更新日志",
        ["Grp.CurrentBuild"] = "当前版本",
        ["Grp.CurrentFirmware"] = "当前固件 / ROM",
        ["Grp.PreservingBuild"] = "保留当前版本",
        ["Grp.SelectionNewBuild"] = "选择新版本",
        ["Grp.AboutVersion"] = "关于此版本",
        ["Grp.AltExes"] = "备选 86Box 可执行文件",

        // Settings dialog
        ["Cfg.PathDefaultExe"] = "默认 86Box 可执行文件路径：",
        ["Cfg.ExeVersion"] = "86Box 版本：",
        ["Cfg.DefaultVmPath"] = "新建虚拟机的默认存放路径：",
        ["Cfg.PathRoms"] = "ROM 路径：",
        ["Cfg.PathAssets"] = "资源路径：",
        ["Cfg.CompactList"] = "以紧凑列表显示虚拟机",
        ["Cfg.Toolbar86"] = "启用 86Box 设置工具栏按钮",
        ["Cfg.ToolbarPS"] = "启用可执行文件设置工具栏按钮",
        ["Cfg.AppTheme"] = "应用程序主题：",
        ["Cfg.AppLanguage"] = "界面语言：",
        ["Cfg.TrayIcon"] = "启用托盘图标",
        ["Cfg.MinToTray"] = "最小化 Avalonia86 到托盘图标",
        ["Cfg.CloseToTray"] = "关闭 Avalonia86 到托盘图标",
        ["Cfg.AllowInstances"] = "允许多个 Avalonia86 实例",
        ["Cfg.MinOnStart"] = "启动虚拟机时最小化 Avalonia86",
        ["Cfg.PreferDefault"] = "优先使用默认可执行文件",
        ["Cfg.EnableLogging"] = "启用 86Box 日志写入文件",
        ["Cfg.EnableConsole"] = "启用 86Box 控制台窗口",
        ["Cfg.RenameFolders"] = "重命名虚拟机时同时重命名文件夹",

        // Add VM dialog
        ["Add.Title"] = "新建虚拟机",
        ["Add.StartVm"] = "启动虚拟机",
        ["Add.ConfigVm"] = "配置虚拟机",
        ["Add.DoNothing"] = "不执行任何操作",
        ["Add.Name"] = "名称：",
        ["Add.Category"] = "分类：",
        ["Add.Description"] = "描述：",
        ["Add.ImportFrom"] = "从以下位置导入虚拟机文件：",
        ["Add.VmsToImport"] = "要导入的虚拟机：",

        // Edit VM dialog
        ["Edt.Title"] = "编辑虚拟机",
        ["Edt.VmPath"] = "虚拟机路径：",

        // Clone VM dialog
        ["Cln.Title"] = "克隆虚拟机",
        ["Cln.MachineToClone"] = "要克隆的虚拟机：",
        ["Cln.NameOfClone"] = "克隆虚拟机的名称为：",
        ["Cln.CopyInProgress"] = "正在复制：",

        // Updater dialog
        ["Upd.Title"] = "86Box 更新器",
        ["Upd.UpdateLatest"] = "更新到最新 86Box",
        ["Upd.InstallBuild"] = "安装构建版本 {0}",
        ["Upd.FindBuild"] = "查找构建版本：",
        ["Upd.OnlyReleases"] = "仅显示正式版本",
        ["Upd.PickBuild"] = "使用此版本",
        ["Upd.SelectArtifact"] = "选择构建产物：",
        ["Upd.AlsoDownloadRoms"] = "同时下载 ROM / Assets",
        ["Upd.Name"] = "名称：",
        ["Upd.Version"] = "版本：",
        ["Upd.Comment"] = "备注：",
        ["Upd.ArchiveNote"] = "如果不想归档此版本，请将名称留空。",
        ["Upd.CpuArch"] = "CPU 架构：",
        ["Upd.Executable"] = "可执行文件：",
        ["Upd.Path"] = "路径：",
        ["Upd.LastUpdated"] = "最后更新：",
        ["Upd.PrefCpuArch"] = "首选 CPU 架构：",
        ["Upd.PrefOS"] = "首选操作系统：",
        ["Upd.PrefNDR"] = "优先使用新动态重编译器",
        ["Upd.UpdateRoms"] = "同时更新 ROM / 固件",
        ["Upd.PreserveRoms"] = "同时保留 ROM / 固件",
        ["Upd.PreserveNote"] = "注意，Avalonia86 仅在同时归档 86Box 并下载新 ROM 时才会保留 ROM。",
        ["Upd.RomsNote"] = "如果启用了更新 ROM，Avalonia86 会在存储的 ROM 比 ROM 仓库的最新 Github 提交更旧时自动勾选。",
        ["Upd.PreserveBuildText"] = "如果要保留当前版本的 86Box，请设置归档文件夹：",
        ["Upd.FolderNotSet"] = "未设置 86Box 文件夹",
        ["Upd.SetPathNote"] = "请在程序设置中设置 86Box 路径",
        ["Upd.DownloadNote"] = "（之后可从此处下载 86Box）",

        // Add Executable dialog
        ["Axe.Title"] = "添加 86Box 可执行文件",
        ["Axe.PathExe"] = "86Box 可执行文件路径：",
        ["Axe.ExeVersion"] = "86Box 版本：",
        ["Axe.PathRoms"] = "ROM 路径：",
        ["Axe.PathAssets"] = "资源路径：",
        ["Axe.DescriptiveName"] = "描述性名称：",
        ["Axe.CorrectVersion"] = "正确版本：",
        ["Axe.Comment"] = "备注：",

        // Welcome page
        ["Wel.Title"] = "欢迎使用 Avalonia 86",
        ["Wel.BasedOn"] = "基于 David Simunič 和 Laci bá' 的工作。",
        ["Wel.Intro"] = "这是 86Box 的前端。注意，86Box 现在也内置了管理器。",
        ["Wel.Quickstart"] = "快速入门",
        ["Wel.Step1"] = " 1. 转到 工具 -> 程序设置",
        ["Wel.Step2"] = " 2. 选择 86Box 可执行文件和虚拟机文件夹",
        ["Wel.Step3"] = " 3. 保存设置",
        ["Wel.Step4"] = " 4. 转到 文件 -> 新建虚拟机",
        ["Wel.Step5"] = " 5. 输入 \"IBM PC\" 作为名称",
        ["Wel.Step6"] = " 6. 点击 \"添加\" 按钮",
        ["Wel.Step7"] = " 7. 启动虚拟机",
        ["Wel.Questions"] = "常见问题",
        ["Wel.Q1"] = " 问：所有虚拟机都必须存放在虚拟机文件夹中吗？",
        ["Wel.A1"] = " 答：不是，这只是为了方便。",
        ["Wel.Q2"] = " 问：如何编辑虚拟机？",
        ["Wel.A2"] = " 答：右键点击虚拟机并选择 \"编辑\"。",
        ["Wel.Q3"] = " 问：如何添加已有虚拟机？",
        ["Wel.A3"] = " 答：使用 \"新建虚拟机\"，但将位置设置为已有的虚拟机文件夹。",
        ["Wel.Q4"] = " 问：可以将虚拟机文件夹移动到其他磁盘吗？",
        ["Wel.A4"] = " 答：尽管移动。Avalonia 86 会询问你虚拟机现在的位置，仅此而已。",

        // Hardware info
        ["HW.System"] = "系统",
        ["HW.Display"] = "显示",
        ["HW.Audio"] = "音频",
        ["HW.Storage"] = "存储",
        ["HW.InputDevices"] = "输入设备",
        ["HW.Machine"] = "机型：",
        ["HW.Type"] = "类型：",
        ["HW.Memory"] = "内存：",
        ["HW.Mem.Conventional"] = "常规内存：{0}",
        ["HW.Mem.Upper"] = "上位内存 (UMB)：{0}",
        ["HW.Mem.Extended"] = "扩展内存 (XMS)：{0}",
        ["HW.Mem.Ems"] = "扩充内存 (EMS)：{0}",
        ["HW.Mem.Software"] = "由软件配置：{0}",
        ["HW.Mem.Unknown"] = "不支持：{0}",
        ["HW.Mem.Gap"] = "{0} KB 到 {1} KB 之间没有内存",
        ["HW.Mem.Overlap"] = "{2} 与 {3} 在 {0} KB 到 {1} KB 处重叠",
        ["HW.Mem.Motherboard"] = "主板",
        ["HW.Mem.Unused"] = "{0} 未配置为添加任何内存",
        ["HW.CPU"] = "CPU：",
        ["HW.Graphics"] = "显卡：",
        ["HW.Accelerator"] = "加速器：",
        ["HW.Sound"] = "声卡：",
        ["HW.MIDI"] = "MIDI：",
        ["HW.Floppy"] = "软驱：",
        ["HW.HardDisk"] = "硬盘：",
        ["HW.CDDrive"] = "光驱：",
        ["HW.Mouse"] = "鼠标：",
        ["HW.Joystick"] = "游戏杆：",

        // Executable selector
        ["Exe.PreferredExe"] = "首选 86Box 可执行文件",
        ["Exe.Version"] = "版本：",
        ["Exe.CpuArch"] = "CPU 架构：",
        ["Exe.ExePath"] = "86Box 可执行文件：",
        ["Exe.FirmwareFolder"] = "固件文件夹：",
        ["Exe.AssetsFolder"] = "资源文件夹：",
        ["Exe.Comment"] = "备注：",

        // Column headers
        ["Col.Use"] = "使用",
        ["Col.Name"] = "名称",
        ["Col.Path"] = "路径",
        ["Col.Version"] = "版本",
        ["Col.Import"] = "导入",
        ["Col.Folder"] = "文件夹",

        // Watermarks
        ["Wm.EnterName"] = "输入名称",
        ["Wm.EnterDesc"] = "输入描述",
        ["Wm.EnterComment"] = "输入备注",
        ["Wm.DescribeVm"] = "描述此虚拟机",
        ["Wm.EnterNotes"] = "输入关于此虚拟机的备注",

        // About page
        ["Abt.AppName"] = "Avalonia 86",
        ["Abt.Copyright"] = "Copyright © 2018-2022 David Simunič",
        ["Abt.LicenseContrib"] = "许可证和贡献者：",
        ["Abt.SourceCode"] = "源代码和相关项目：",

        // Status strings
        ["Sts.NotSet"] = "未设置",
        ["Sts.Unknown"] = "未知",
        ["Sts.DefaultExe"] = "默认 86Box 可执行文件",
        ["Sts.ExeNotFound"] = "未找到可执行文件！",

        // Code-behind strings
        ["Msg.SettingsLoadFail"] = "设置无法加载，抱歉。",
        ["Msg.Failure"] = "失败",
        ["Msg.UnsavedChanges"] = "未保存的更改",
        ["Msg.UnsavedChangesBody"] = "是否要保存对设置所做的更改？",
        ["Msg.SelectLogFile"] = "选择 86Box 日志保存的文件",
        ["Msg.LogFilter"] = "日志文件 (*.log)|*.log",
        ["Msg.FileDlgFail"] = "无法打开文件对话框。",
        ["Msg.ResetConfirm"] = "所有设置将重置为默认值。是否继续？",
        ["Msg.ResetTitle"] = "设置将被重置",
        ["Msg.Select86BoxFolder"] = "选择 86Box 程序文件和 roms 文件夹所在的位置",
        ["Msg.SelectVmFolder"] = "选择虚拟机（配置、nvr 文件夹等）的存放位置",
        ["Msg.SelectRomFolder"] = "选择 86Box 查找固件和 BIOS 文件的文件夹",
        ["Msg.SelectAssetFolder"] = "选择 86Box 查找资源文件的文件夹",
        ["Msg.SelectArchiveFolder"] = "选择归档 86Box 构建的文件夹",
        ["Msg.FolderNotWritable"] = "所选文件夹不可写。",
        ["Msg.SelectExeFile"] = "选择 86Box 可执行文件",
        ["Msg.SelectRomFolderShort"] = "选择 86Box 的 ROM 文件夹",
        ["Msg.SelectAssetFolderShort"] = "选择 86Box 的资源文件夹",
        ["Msg.FileNotExecutable"] = "该文件不是可执行文件，是否仍要添加？",
        ["Msg.FileNotProgram"] = "文件 {0} 不是程序。",
        ["Msg.SelectImportFolder"] = "选择要搜索虚拟机的文件夹",
        ["Msg.NoVmFound"] = "抱歉，未找到任何虚拟机。",
        ["Msg.SelectVmDestFolder"] = "选择 86Box 文件所在（或将要存放）的文件夹",
        ["Msg.SelectScanFolder"] = "选择要扫描 86Box 可执行文件的文件夹",
        ["Msg.ImportWarning"] = "警告：导入期间界面将无响应。",
        ["Msg.VmNotFound"] = "未找到虚拟机",
        ["Msg.VmNotFoundBody"] = "找不到虚拟机 \"{0}\"。可能已被移除或指定的名称不正确。",
        ["Msg.DbSaveFail"] = "虚拟机和设置将不会被保存。",
        ["Msg.DbSaveFailBody"] = "无法创建设置数据库。",
        ["Msg.NoVmFolder"] = "无虚拟机文件夹",
        ["Msg.NoVmFolderBody"] = "需要在设置中设置虚拟机文件夹或选择一个文件夹。",
        ["Msg.NoVmFolderSettings"] = "需要在设置中设置虚拟机文件夹！",
        ["Msg.FolderInUse"] = "文件夹已被使用",
        ["Msg.FolderInUseBody"] = "所选文件夹已被虚拟机 \"{0}\" 使用",
        ["Msg.NoVmSelected"] = "无虚拟机文件夹",
        ["Msg.NoVmSelectedBody"] = "必须选择虚拟机的默认位置，请在设置中操作。",
        ["Msg.CloneCancel"] = "正在克隆中，确定要取消吗？",
        ["Msg.CloneFatal"] = "致命错误，找不到要克隆的虚拟机",
        ["Msg.DbReadError"] = "导入失败",
        ["Msg.DbReadErrorBody"] = "读取数据库时出错，请重试。",
        ["Msg.ImportFail"] = "导入失败",
        ["Msg.ImportFailBody"] = "无法导入虚拟机：{0}",
        ["Msg.ImportRegFail"] = "虚拟机已复制但无法注册：{0}",
        ["Msg.ImportSuccess"] = "成功",
        ["Msg.ImportSuccessBody"] = "虚拟机 \"{0}\" 已成功创建，文件已复制到虚拟机文件夹。别忘了配置你的设置！",
        ["Msg.EditFail"] = "无法保存编辑：{0}",
        ["Msg.SelectFolderDlg"] = "选择虚拟机（配置、nvr 文件夹等）所在的文件夹",
        ["Msg.VmFolderInUse"] = "文件夹已被使用",
        ["Msg.VmFolderInUseBody"] = "所选文件夹已被虚拟机 \"{0}\" 使用",
        ["Msg.ExeNotCompatible"] = "未知 - 可能不兼容",
        ["Msg.AuthorFileNotLoaded"] = "作者文件未加载。",
        ["Msg.Arm64"] = "Arm 64",
        ["Msg.X64"] = "Intel/AMD x64",
        ["Msg.Linux"] = "Linux",
        ["Msg.Windows"] = "Windows",
        ["Msg.ImportNoSelection"] = "尚未选择要导入的虚拟机。",
        ["Msg.ImportNoFolder"] = "请在程序设置中选择导入虚拟机的文件夹。",
    };

    private static readonly IReadOnlyDictionary<string, string> ZhHant = new Dictionary<string, string>
    {
        // Tray
        ["Tray.Show"] = "顯示 Avalonia86",
        ["Tray.Settings"] = "設定",
        ["Tray.Exit"] = "離開",

        // Menu
        ["Menu.File"] = "檔案(_F)",
        ["Menu.NewVm"] = "新增虛擬機",
        ["Menu.DeleteVm"] = "刪除虛擬機",
        ["Menu.Exit"] = "離開",
        ["Menu.Machine"] = "虛擬機(_M)",
        ["Menu.StartMachine"] = "啟動虛擬機",
        ["Menu.StopMachine"] = "停止虛擬機",
        ["Menu.CtrlAltDel"] = "傳送 Ctrl-Alt-Del",
        ["Menu.ResetMachine"] = "重置虛擬機",
        ["Menu.Configure"] = "設定",
        ["Menu.Tools"] = "工具(_T)",
        ["Menu.ProgramSettings"] = "程式設定",
        ["Menu.EditVmSettings"] = "編輯虛擬機設定",
        ["Menu.Update86Box"] = "更新 86Box",

        // Toolbar
        ["Toolbar.SortOrder"] = "排序方式",
        ["Toolbar.SortDirection"] = "排序方向",
        ["Toolbar.Start"] = "啟動",
        ["Toolbar.Stop"] = "停止",
        ["Toolbar.Resume"] = "繼續",
        ["Toolbar.Settings"] = "設定",
        ["Toolbar.ExeManager"] = "執行檔管理",

        // Status
        ["Status.AllVms"] = "虛擬機總數：",
        ["Status.Running"] = "執行中：",
        ["Status.Stopped"] = "已停止：",

        // Search
        ["Search.Filter"] = "篩選",

        // Context Menu
        ["Ctx.Pause"] = "暫停",
        ["Ctx.Kill"] = "強制結束",
        ["Ctx.WipeConfig"] = "清除設定",
        ["Ctx.Edit"] = "編輯",
        ["Ctx.Clone"] = "複製",
        ["Ctx.Remove"] = "移除",
        ["Ctx.OpenFolder"] = "在檔案總管中開啟資料夾",
        ["Ctx.OpenConfig"] = "開啟設定檔",
        ["Ctx.CreateShortcut"] = "建立桌面捷徑",

        // Info Panel
        ["Info.TotalUptime"] = "總執行時間：",
        ["Info.WasLastRun"] = "上次執行：",
        ["Info.WasStarted"] = "啟動於：",
        ["Info.PrinterTray"] = "印表機托盤",
        ["Info.Screenshots"] = "截圖：",
        ["Info.VmAge"] = "虛擬機年齡",
        ["Info.Unknown"] = "未知",
        ["Info.Uptime"] = "執行時間",
        ["Info.PlayCount"] = "執行次數",
        ["Info.DiskUsage"] = "磁碟用量",
        ["Info.Calculating"] = "計算中...",
        ["Info.None"] = "（無）",
        ["Info.FolderMissing"] = "找不到該虛擬機資料夾",
        ["Info.HelpBrowse"] = "幫我重新定位",
        ["Info.SysDesc"] = "系統描述：",
        ["Info.Notes"] = "備註：",

        // Dialog common
        ["Dialog.RunningVmsTitle"] = "仍有虛擬機在執行",
        ["Dialog.RunningVmsBody"] = "目前仍有虛擬機在執行。建議先停止後再關閉 86Box Manager。\n\n是否現在停止？",
        ["Dialog.RunningVmsQ"] = "是否現在停止？",

        // Common dialog buttons
        ["Dlg.Settings"] = "設定",
        ["Dlg.Defaults"] = "預設",
        ["Dlg.OK"] = "確定",
        ["Dlg.Cancel"] = "取消",
        ["Dlg.Apply"] = "套用",
        ["Dlg.Add"] = "新增",
        ["Dlg.Remove"] = "移除",
        ["Dlg.Edit"] = "編輯",
        ["Dlg.Browse"] = "瀏覽",
        ["Dlg.BrowseDots"] = "瀏覽...",
        ["Dlg.Clone"] = "複製",
        ["Dlg.Close"] = "關閉",
        ["Dlg.SaveSettings"] = "儲存設定",
        ["Dlg.ImportFolder"] = "匯入資料夾",

        // Tab headers
        ["Tab.General"] = "一般",
        ["Tab.Behaviour"] = "行為",
        ["Tab.Executable"] = "執行檔",
        ["Tab.Advanced"] = "進階",
        ["Tab.About"] = "關於",
        ["Tab.Register"] = "註冊",
        ["Tab.MassImport"] = "批次匯入",
        ["Tab.Status"] = "狀態",
        ["Tab.Update"] = "更新",
        ["Tab.Download"] = "下載",
        ["Tab.Information"] = "資訊",
        ["Tab.Settings"] = "設定",

        // GroupBox headers
        ["Grp.Paths"] = "路徑",
        ["Grp.Appearance"] = "外觀",
        ["Grp.TrayBehaviour"] = "系統匣行為",
        ["Grp.Startup"] = "啟動",
        ["Grp.Logging"] = "記錄",
        ["Grp.Miscellaneous"] = "其他",
        ["Grp.LocationNew"] = "新增或已有檔案的位置",
        ["Grp.AfterRegister"] = "註冊虛擬機後",
        ["Grp.Fundamentals"] = "基本資訊",
        ["Grp.CloneMachine"] = "複製虛擬機",
        ["Grp.Description"] = "描述",
        ["Grp.Comment"] = "備註",
        ["Grp.InstalledBuild"] = "已安裝版本",
        ["Grp.LatestBuild"] = "最新版本",
        ["Grp.Changelog"] = "更新紀錄",
        ["Grp.SelectNewVersion"] = "選擇新版本",
        ["Grp.SelectBuild"] = "選擇 86Box 建構版本",
        ["Grp.ArchiveCurrent"] = "封存目前版本",
        ["Grp.UpdateLog"] = "更新紀錄",
        ["Grp.CurrentBuild"] = "目前版本",
        ["Grp.CurrentFirmware"] = "目前韌體 / ROM",
        ["Grp.PreservingBuild"] = "保留目前版本",
        ["Grp.SelectionNewBuild"] = "選擇新版本",
        ["Grp.AboutVersion"] = "關於此版本",
        ["Grp.AltExes"] = "替代 86Box 執行檔",

        // Settings dialog
        ["Cfg.PathDefaultExe"] = "預設 86Box 執行檔路徑：",
        ["Cfg.ExeVersion"] = "86Box 版本：",
        ["Cfg.DefaultVmPath"] = "新建虛擬機的預設存放路徑：",
        ["Cfg.PathRoms"] = "ROM 路徑：",
        ["Cfg.PathAssets"] = "資源路徑：",
        ["Cfg.CompactList"] = "以精簡列表顯示虛擬機",
        ["Cfg.Toolbar86"] = "啟用 86Box 設定工具列按鈕",
        ["Cfg.ToolbarPS"] = "啟用執行檔設定工具列按鈕",
        ["Cfg.AppTheme"] = "應用程式佈景主題：",
        ["Cfg.AppLanguage"] = "介面語言：",
        ["Cfg.TrayIcon"] = "啟用系統匣圖示",
        ["Cfg.MinToTray"] = "最小化 Avalonia86 到系統匣圖示",
        ["Cfg.CloseToTray"] = "關閉 Avalonia86 到系統匣圖示",
        ["Cfg.AllowInstances"] = "允許多個 Avalonia86 實例",
        ["Cfg.MinOnStart"] = "啟動虛擬機時最小化 Avalonia86",
        ["Cfg.PreferDefault"] = "優先使用預設執行檔",
        ["Cfg.EnableLogging"] = "啟用 86Box 記錄寫入檔案",
        ["Cfg.EnableConsole"] = "啟用 86Box 主控台視窗",
        ["Cfg.RenameFolders"] = "重新命名虛擬機時同時重新命名資料夾",

        // Add VM dialog
        ["Add.Title"] = "新增虛擬機",
        ["Add.StartVm"] = "啟動虛擬機",
        ["Add.ConfigVm"] = "設定虛擬機",
        ["Add.DoNothing"] = "不執行任何操作",
        ["Add.Name"] = "名稱：",
        ["Add.Category"] = "分類：",
        ["Add.Description"] = "描述：",
        ["Add.ImportFrom"] = "從以下位置匯入虛擬機檔案：",
        ["Add.VmsToImport"] = "要匯入的虛擬機：",

        // Edit VM dialog
        ["Edt.Title"] = "編輯虛擬機",
        ["Edt.VmPath"] = "虛擬機路徑：",

        // Clone VM dialog
        ["Cln.Title"] = "複製虛擬機",
        ["Cln.MachineToClone"] = "要複製的虛擬機：",
        ["Cln.NameOfClone"] = "複製虛擬機的名稱為：",
        ["Cln.CopyInProgress"] = "正在複製：",

        // Updater dialog
        ["Upd.Title"] = "86Box 更新器",
        ["Upd.UpdateLatest"] = "更新到最新 86Box",
        ["Upd.InstallBuild"] = "安裝建構版本 {0}",
        ["Upd.FindBuild"] = "尋找建構版本：",
        ["Upd.OnlyReleases"] = "僅顯示正式版本",
        ["Upd.PickBuild"] = "使用此版本",
        ["Upd.SelectArtifact"] = "選擇建構產物：",
        ["Upd.AlsoDownloadRoms"] = "同時下載 ROM / Assets",
        ["Upd.Name"] = "名稱：",
        ["Upd.Version"] = "版本：",
        ["Upd.Comment"] = "備註：",
        ["Upd.ArchiveNote"] = "如果不想封存此版本，請將名稱留空。",
        ["Upd.CpuArch"] = "CPU 架構：",
        ["Upd.Executable"] = "執行檔：",
        ["Upd.Path"] = "路徑：",
        ["Upd.LastUpdated"] = "最後更新：",
        ["Upd.PrefCpuArch"] = "首選 CPU 架構：",
        ["Upd.PrefOS"] = "首選作業系統：",
        ["Upd.PrefNDR"] = "優先使用新動態重編譯器",
        ["Upd.UpdateRoms"] = "同時更新 ROM / 韌體",
        ["Upd.PreserveRoms"] = "同時保留 ROM / 韌體",
        ["Upd.PreserveNote"] = "注意，Avalonia86 僅在同時封存 86Box 並下載新 ROM 時才會保留 ROM。",
        ["Upd.RomsNote"] = "如果啟用了更新 ROM，Avalonia86 會在儲存的 ROM 比 ROM 倉庫的最新 Github 提交更舊時自動勾選。",
        ["Upd.PreserveBuildText"] = "如果要保留目前版本的 86Box，請設定封存資料夾：",
        ["Upd.FolderNotSet"] = "未設定 86Box 資料夾",
        ["Upd.SetPathNote"] = "請在程式設定中設定 86Box 路徑",
        ["Upd.DownloadNote"] = "（之後可從此處下載 86Box）",

        // Add Executable dialog
        ["Axe.Title"] = "新增 86Box 執行檔",
        ["Axe.PathExe"] = "86Box 執行檔路徑：",
        ["Axe.ExeVersion"] = "86Box 版本：",
        ["Axe.PathRoms"] = "ROM 路徑：",
        ["Axe.PathAssets"] = "資源路徑：",
        ["Axe.DescriptiveName"] = "描述性名稱：",
        ["Axe.CorrectVersion"] = "正確版本：",
        ["Axe.Comment"] = "備註：",

        // Welcome page
        ["Wel.Title"] = "歡迎使用 Avalonia 86",
        ["Wel.BasedOn"] = "基於 David Simunič 和 Laci bá' 的工作。",
        ["Wel.Intro"] = "這是 86Box 的前端。注意，86Box 現在也內建了管理器。",
        ["Wel.Quickstart"] = "快速入門",
        ["Wel.Step1"] = " 1. 前往 工具 -> 程式設定",
        ["Wel.Step2"] = " 2. 選擇 86Box 執行檔和虛擬機資料夾",
        ["Wel.Step3"] = " 3. 儲存設定",
        ["Wel.Step4"] = " 4. 前往 檔案 -> 新增虛擬機",
        ["Wel.Step5"] = " 5. 輸入 \"IBM PC\" 作為名稱",
        ["Wel.Step6"] = " 6. 點擊 \"新增\" 按鈕",
        ["Wel.Step7"] = " 7. 啟動虛擬機",
        ["Wel.Questions"] = "常見問題",
        ["Wel.Q1"] = " 問：所有虛擬機都必須存放在虛擬機資料夾中嗎？",
        ["Wel.A1"] = " 答：不是，這只是為了方便。",
        ["Wel.Q2"] = " 問：如何編輯虛擬機？",
        ["Wel.A2"] = " 答：右鍵點擊虛擬機並選擇 \"編輯\"。",
        ["Wel.Q3"] = " 問：如何新增已有虛擬機？",
        ["Wel.A3"] = " 答：使用 \"新增虛擬機\"，但將位置設定為已有的虛擬機資料夾。",
        ["Wel.Q4"] = " 問：可以將虛擬機資料夾移動到其他磁碟嗎？",
        ["Wel.A4"] = " 答：儘管移動。Avalonia 86 會詢問你虛擬機現在的位置，僅此而已。",

        // Hardware info
        ["HW.System"] = "系統",
        ["HW.Display"] = "顯示",
        ["HW.Audio"] = "音訊",
        ["HW.Storage"] = "儲存",
        ["HW.InputDevices"] = "輸入裝置",
        ["HW.Machine"] = "機型：",
        ["HW.Type"] = "類型：",
        ["HW.Memory"] = "記憶體：",
        ["HW.Mem.Conventional"] = "傳統記憶體：{0}",
        ["HW.Mem.Upper"] = "上層記憶體 (UMB)：{0}",
        ["HW.Mem.Extended"] = "延伸記憶體 (XMS)：{0}",
        ["HW.Mem.Ems"] = "擴充記憶體 (EMS)：{0}",
        ["HW.Mem.Software"] = "由軟體設定：{0}",
        ["HW.Mem.Unknown"] = "不支援：{0}",
        ["HW.Mem.Gap"] = "{0} KB 到 {1} KB 之間沒有記憶體",
        ["HW.Mem.Overlap"] = "{2} 與 {3} 在 {0} KB 到 {1} KB 處重疊",
        ["HW.Mem.Motherboard"] = "主機板",
        ["HW.Mem.Unused"] = "{0} 未設定為新增任何記憶體",
        ["HW.CPU"] = "CPU：",
        ["HW.Graphics"] = "顯示卡：",
        ["HW.Accelerator"] = "加速器：",
        ["HW.Sound"] = "音效卡：",
        ["HW.MIDI"] = "MIDI：",
        ["HW.Floppy"] = "軟碟機：",
        ["HW.HardDisk"] = "硬碟：",
        ["HW.CDDrive"] = "光碟機：",
        ["HW.Mouse"] = "滑鼠：",
        ["HW.Joystick"] = "搖桿：",

        // Executable selector
        ["Exe.PreferredExe"] = "首選 86Box 執行檔",
        ["Exe.Version"] = "版本：",
        ["Exe.CpuArch"] = "CPU 架構：",
        ["Exe.ExePath"] = "86Box 執行檔：",
        ["Exe.FirmwareFolder"] = "韌體資料夾：",
        ["Exe.AssetsFolder"] = "資源資料夾：",
        ["Exe.Comment"] = "備註：",

        // Column headers
        ["Col.Use"] = "使用",
        ["Col.Name"] = "名稱",
        ["Col.Path"] = "路徑",
        ["Col.Version"] = "版本",
        ["Col.Import"] = "匯入",
        ["Col.Folder"] = "資料夾",

        // Watermarks
        ["Wm.EnterName"] = "輸入名稱",
        ["Wm.EnterDesc"] = "輸入描述",
        ["Wm.EnterComment"] = "輸入備註",
        ["Wm.DescribeVm"] = "描述此虛擬機",
        ["Wm.EnterNotes"] = "輸入關於此虛擬機的備註",

        // About page
        ["Abt.AppName"] = "Avalonia 86",
        ["Abt.Copyright"] = "Copyright © 2018-2022 David Simunič",
        ["Abt.LicenseContrib"] = "授權條款和貢獻者：",
        ["Abt.SourceCode"] = "原始碼和相關專案：",

        // Status strings
        ["Sts.NotSet"] = "未設定",
        ["Sts.Unknown"] = "未知",
        ["Sts.DefaultExe"] = "預設 86Box 執行檔",
        ["Sts.ExeNotFound"] = "未找到執行檔！",

        // Code-behind strings
        ["Msg.SettingsLoadFail"] = "設定無法載入，抱歉。",
        ["Msg.Failure"] = "失敗",
        ["Msg.UnsavedChanges"] = "未儲存的變更",
        ["Msg.UnsavedChangesBody"] = "是否要儲存對設定所做的變更？",
        ["Msg.SelectLogFile"] = "選擇 86Box 記錄儲存的檔案",
        ["Msg.LogFilter"] = "記錄檔案 (*.log)|*.log",
        ["Msg.FileDlgFail"] = "無法開啟檔案對話框。",
        ["Msg.ResetConfirm"] = "所有設定將重置為預設值。是否繼續？",
        ["Msg.ResetTitle"] = "設定將被重置",
        ["Msg.Select86BoxFolder"] = "選擇 86Box 程式檔案和 roms 資料夾所在的位置",
        ["Msg.SelectVmFolder"] = "選擇虛擬機（設定、nvr 資料夾等）的存放位置",
        ["Msg.SelectRomFolder"] = "選擇 86Box 查找韌體和 BIOS 檔案的資料夾",
        ["Msg.SelectAssetFolder"] = "選擇 86Box 查找資源檔案的資料夾",
        ["Msg.SelectArchiveFolder"] = "選擇封存 86Box 建構的資料夾",
        ["Msg.FolderNotWritable"] = "所選資料夾不可寫入。",
        ["Msg.SelectExeFile"] = "選擇 86Box 執行檔",
        ["Msg.SelectRomFolderShort"] = "選擇 86Box 的 ROM 資料夾",
        ["Msg.SelectAssetFolderShort"] = "選擇 86Box 的資源資料夾",
        ["Msg.FileNotExecutable"] = "該檔案不是執行檔，是否仍要新增？",
        ["Msg.FileNotProgram"] = "檔案 {0} 不是程式。",
        ["Msg.SelectImportFolder"] = "選擇要搜尋虛擬機的資料夾",
        ["Msg.NoVmFound"] = "抱歉，未找到任何虛擬機。",
        ["Msg.SelectVmDestFolder"] = "選擇 86Box 檔案所在（或將要存放）的資料夾",
        ["Msg.SelectScanFolder"] = "選擇要掃描 86Box 執行檔的資料夾",
        ["Msg.ImportWarning"] = "警告：匯入期間介面將無回應。",
        ["Msg.VmNotFound"] = "找不到虛擬機",
        ["Msg.VmNotFoundBody"] = "找不到虛擬機 \"{0}\"。可能已被移除或指定的名稱不正確。",
        ["Msg.DbSaveFail"] = "虛擬機和設定將不會被儲存。",
        ["Msg.DbSaveFailBody"] = "無法建立設定資料庫。",
        ["Msg.NoVmFolder"] = "無虛擬機資料夾",
        ["Msg.NoVmFolderBody"] = "需要在設定中設定虛擬機資料夾或選擇一個資料夾。",
        ["Msg.NoVmFolderSettings"] = "需要在設定中設定虛擬機資料夾！",
        ["Msg.FolderInUse"] = "資料夾已被使用",
        ["Msg.FolderInUseBody"] = "所選資料夾已被虛擬機 \"{0}\" 使用",
        ["Msg.NoVmSelected"] = "無虛擬機資料夾",
        ["Msg.NoVmSelectedBody"] = "必須選擇虛擬機的預設位置，請在設定中操作。",
        ["Msg.CloneCancel"] = "正在複製中，確定要取消嗎？",
        ["Msg.CloneFatal"] = "致命錯誤，找不到要複製的虛擬機",
        ["Msg.DbReadError"] = "匯入失敗",
        ["Msg.DbReadErrorBody"] = "讀取資料庫時出錯，請重試。",
        ["Msg.ImportFail"] = "匯入失敗",
        ["Msg.ImportFailBody"] = "無法匯入虛擬機：{0}",
        ["Msg.ImportRegFail"] = "虛擬機已複製但無法註冊：{0}",
        ["Msg.ImportSuccess"] = "成功",
        ["Msg.ImportSuccessBody"] = "虛擬機 \"{0}\" 已成功建立，檔案已複製到虛擬機資料夾。別忘了設定你的設定！",
        ["Msg.EditFail"] = "無法儲存編輯：{0}",
        ["Msg.SelectFolderDlg"] = "選擇虛擬機（設定、nvr 資料夾等）所在的資料夾",
        ["Msg.VmFolderInUse"] = "資料夾已被使用",
        ["Msg.VmFolderInUseBody"] = "所選資料夾已被虛擬機 \"{0}\" 使用",
        ["Msg.ExeNotCompatible"] = "未知 - 可能不相容",
        ["Msg.AuthorFileNotLoaded"] = "作者檔案未載入。",
        ["Msg.Arm64"] = "Arm 64",
        ["Msg.X64"] = "Intel/AMD x64",
        ["Msg.Linux"] = "Linux",
        ["Msg.Windows"] = "Windows",
        ["Msg.ImportNoSelection"] = "尚未選擇要匯入的虛擬機。",
        ["Msg.ImportNoFolder"] = "請在程式設定中選擇匯入虛擬機的資料夾。",
    };

    internal static void Initialize(IResourceDictionary resources)
    {
        string lang = AppSettings.Settings.UILanguage.Key;
        if (lang.Equals("os-default"))
        {
            _strings = SelectOSDefaultStrings();
        }
        else
        {
            _strings = SelectStrings(lang);
        }

        foreach (var pair in _strings)
        {
            resources[pair.Key] = pair.Value;
        }
    }

    internal static string T(string key)
    {
        if (_strings.TryGetValue(key, out var value))
        {
            return value;
        }
        return key;
    }

    private static IReadOnlyDictionary<string, string> SelectOSDefaultStrings()
    {
        var culture = CultureInfo.CurrentUICulture;
        var name = (culture.Name ?? string.Empty).ToLowerInvariant();
        var script = (culture.TextInfo?.CultureName ?? string.Empty).ToLowerInvariant();

        if (name.StartsWith("zh"))
        {
            if (name.Contains("hant") || name.StartsWith("zh-tw") || name.StartsWith("zh-hk") || name.StartsWith("zh-mo") || script.Contains("hant"))
            {
                return ZhHant;
            }
            return ZhHans;
        }

        return En;
    }

    private static IReadOnlyDictionary<string, string> SelectStrings(string lang)
    {
        switch(lang)
        {
            case "zh-Hans":
                return ZhHans;
            case "zh-Hant":
                return ZhHant;

            case "en-US":
            default:
                return En;
        }
    }
}
