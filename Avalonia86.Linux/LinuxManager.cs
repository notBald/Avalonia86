using Avalonia86.API;
using Avalonia86.Common;
using Avalonia86.Unix;
using Mono.Unix.Native;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
//using X11;

namespace Avalonia86.Linux;

public sealed class LinuxManager : UnixManager
{
    public LinuxManager() : base(GetTmpDir()) { }

    public override IVerInfo Get86BoxInfo(Stream file)
    {
        return AppImageChecker.TryGetAppInfo(file, out var info) ? ToVerInfo(info) : null;
    }

    private static CommonVerInfo ToVerInfo(AppImageInfo info)
    {
        if (info.Version == null)
            return null;

        var version = AppImageInfo.ParseVersion(info.Version);
        return new CommonVerInfo()
        {
            FilePrivatePart = version[3],
            FileMajorPart = version[0],
            FileMinorPart = version[1],
            FileBuildPart = version[2],
            Arch = info.Arch
        };
    }

    /// <summary>
    /// Gets the build number from names such as "86Box-Linux-x86_64-b5000.AppImage"
    /// </summary>
    private static bool TryGetBuildFromFileName(string path, out int build_nr)
    {
        build_nr = 0;

        var split = Path.GetFileNameWithoutExtension(path).Split('-');
        var build = split[^1];

        return split.Length > 1 && build.StartsWith('b') && build.Length > 2 && int.TryParse(build.AsSpan(1), out build_nr);
    }

    public override IVerInfo Get86BoxInfo(string path, out bool bad_image)
    {
        bad_image = false;

        CommonVerInfo ei = null;
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            if (AppImageChecker.TryGetAppInfo(path, out var info))
                ei = ToVerInfo(info);

            //We try getting it from the filename
            if (ei == null && TryGetBuildFromFileName(path, out int build_nr))
            {
                ei = new CommonVerInfo
                {
                    FilePrivatePart = build_nr,

                    // We can't read the info
                    FileMinorPart = -1,
                    FileMajorPart = -1,
                    FileBuildPart = -1
                };
            }
        }
        return ei;
    }

    public override IVerInfo GetBoxVersion(string exeDir)
    {
        if (string.IsNullOrWhiteSpace(exeDir) || !Directory.Exists(exeDir))
        {
            // Not found!
            return null;
        }

        var info = new CommonVerInfo();
        var exe_name = LinuxShell.DetermineExe(exeDir, ["86Box"]);
        var appImage = Directory.GetFiles(exeDir, exe_name).FirstOrDefault();
        if (appImage != null)
        {
            var app_ver = AppImageChecker.TryGetAppInfo(appImage, out var app_info) ? ToVerInfo(app_info) : null;

            if (app_ver != null && app_ver.FileMajorPart != -1 && app_ver.FilePrivatePart != -1)
            {
                info = app_ver;
            }
            else if (TryGetBuildFromFileName(appImage, out int build_nr))
            {
                info.FilePrivatePart = build_nr;

                // HACK: Set version because we can't read the ELF version
                info.FileMinorPart = 11;
                info.FileMajorPart = 3;
                info.FileBuildPart = 0;
            }
        }
        return info;
    }

    public static string GetTmpDir() => "/tmp";
}