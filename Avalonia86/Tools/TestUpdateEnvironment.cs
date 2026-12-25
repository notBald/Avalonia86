using Avalonia86.API;
using Avalonia86.Core;
using Avalonia86.Xplat;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Avalonia86.Tools;

/// <summary>
/// Used by the test mode. Nothing is downloaded, and nothing is written to disk or the database.
/// </summary>
/// <remarks>
/// The existing 86Box installation is still read, so that the log shows what would have been
/// archived, overwritten, etc. Changes that would have been made are remembered, so that a file
/// that has been "moved" is no longer there.
/// </remarks>
internal sealed class TestUpdateEnvironment : IUpdateEnvironment
{
    private readonly TimeSpan _delay;
    private readonly HashSet<string> _removed = new();
    private readonly List<string> _changes = new();

    public bool IsTestMode => true;

    /// <summary>
    /// The changes that would have been made, in order.
    /// </summary>
    public IReadOnlyList<string> Changes => _changes;

    /// <param name="delay">Pause between each piece of a simulated download, so that there's time to see the progress bar.</param>
    public TestUpdateEnvironment(TimeSpan delay)
    {
        _delay = delay;
    }

    public string DefaultBoxFolder
    {
        get
        {
            var dir = AppSettings.Settings.EXEdir;
            return string.IsNullOrWhiteSpace(dir) ? Path.Combine(CurrentApp.StartupPath, "86Box") : dir;
        }
    }

    public HttpClient CreateHttpClient() => new(new TestServer(_delay));

    public IVerInfo ReadAppImageInfo(Stream file) => new TestVerInfo();

    public bool FileExists(string path) => !_removed.Contains(path) && File.Exists(path);

    public bool DirectoryExists(string path) => !_removed.Contains(path) && Directory.Exists(path);

    public string[] GetFiles(string folder) => Directory.GetFiles(folder).Where(f => !_removed.Contains(f)).ToArray();

    public string GetUniqueFolderName(string path, string name) => FolderHelper.EnsureUniqueFolderName(path, name);

    public void CreateDirectory(string path) => _changes.Add($"Create folder {path}");

    public void MoveFile(string from, string to)
    {
        _removed.Add(from);
        _changes.Add($"Move {from} to {to}");
    }

    public void MoveDirectory(string from, string to)
    {
        _removed.Add(from);
        _changes.Add($"Move folder {from} to {to}");
    }

    public void DeleteFile(string path)
    {
        _removed.Add(path);
        _changes.Add($"Delete {path}");
    }

    public void WriteFile(string path, MemoryStream data)
    {
        _removed.Remove(path);
        _changes.Add($"Write {path}");
    }

    public bool SetExecutable(string path)
    {
        _changes.Add($"Set executable {path}");
        return true;
    }

    public void AddArchivedExe(string name, string exe_path, string comment, string version, string arch, string build)
    {
        _changes.Add($"Add {name} to database, with path {exe_path}");
    }

    private sealed class TestVerInfo : IVerInfo
    {
        public int FilePrivatePart => TestServer.LATEST_BUILD;
        public int FileMajorPart => 99;
        public int FileMinorPart => 0;
        public int FileBuildPart => 0;
        public string Arch => "x64";
    }

    /// <summary>
    /// Stands in for Jenkins and GitHub. By faking the servers instead of the methods calling them,
    /// the test mode runs the same download, parsing and unzip code as a real update.
    /// </summary>
    private sealed class TestServer : HttpMessageHandler
    {
        //Higher than any real build, so that there's always an update available.
        public const int LATEST_BUILD = 99999;
        private const int NUMBER_OF_BUILDS = 200;

        private readonly TimeSpan _delay;

        public TestServer(TimeSpan delay)
        {
            _delay = delay;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            return Task.FromResult(CreateResponse(request.RequestUri));
        }

        private HttpResponseMessage CreateResponse(Uri uri)
        {
            string path = uri.AbsolutePath;

            if (path.EndsWith("/releases"))
            {
                return Json(new[]
                {
                    CreateRelease("v99.0", LATEST_BUILD - 9, false),
                    CreateRelease("v99.0-beta", LATEST_BUILD - 19, true)
                });
            }

            if (uri.Host == "api.github.com")
                return Json(new[] { new { commit = new { committer = new { date = DateTime.UtcNow } } } });

            //GitHub doesn't always say how large these files are, so test both with and without.
            if (path.StartsWith("/86Box/roms/"))
                return Download(CreateZip("roms-master/", "roms-master/machines/test/bios.bin", "roms-master/video/test/vga.bin"), true);
            if (path.StartsWith("/86Box/assets/"))
                return Download(CreateZip("assets-master/", "assets-master/sounds/test.wav"), false);

            //What remains is Jenkins: /job/86Box/[build]/...
            var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries).Skip(2).ToArray();

            if (parts.Length == 2)
            {
                return Json(new
                {
                    allBuilds = Enumerable.Range(0, NUMBER_OF_BUILDS).Select(c => LATEST_BUILD - c).Concat(OfficialBuilds.Known.Keys)
                        .Select(n => new { number = n, url = uri.ToString(), result = n > 90000 && n % 10 == 4 ? "FAILURE" : "SUCCESS" })
                });
            }

            int build = LATEST_BUILD;
            if (parts.Length < 3 || parts[0] != "lastSuccessfulBuild" && !int.TryParse(parts[0], out build) ||
                (build > LATEST_BUILD || build <= LATEST_BUILD - NUMBER_OF_BUILDS) && !OfficialBuilds.Known.ContainsKey(build))
                return new HttpResponseMessage(HttpStatusCode.NotFound);

            if (parts[1] == "api")
                return Json(CreateBuild(build, uri));

            return path.EndsWith(".zip")
                ? Download(CreateZip("86Box.exe", "test.dll"), true)
                : Download(CreateData(), true);
        }

        private static object CreateRelease(string tag, int build, bool beta)
        {
            return new { tag_name = tag, draft = false, prerelease = beta, assets = new[] { new { name = $"86Box-Windows-64-b{build}.zip" } } };
        }

        private static object CreateBuild(int build, Uri uri)
        {
            //Same names as the real files. Early builds were only for Windows.
            var files = build < 4000
                ? new[]
                {
                    $"86Box-Debug-Windows-32-b{build}.zip",
                    $"86Box-Debug-Windows-64-b{build}.zip",
                    $"86Box-Windows-32-b{build}.zip",
                    $"86Box-Windows-64-b{build}.zip"
                }
                : new[]
                {
                    $"86Box-Linux-x86_64-b{build}.AppImage",
                    $"86Box-macOS-x86_64+arm64-b{build}.zip",
                    $"86Box-NDR-Linux-arm64-b{build}.AppImage",
                    $"86Box-NDR-Windows-64-b{build}.zip",
                    $"86Box-NDR-Windows-ARM64-b{build}.zip",
                    $"86Box-Windows-64-b{build}.zip"
                };

            return new
            {
                number = build,
                url = uri.ToString(),
                artifacts = files.Select(f => new { displayPath = f, fileName = f, relativePath = f }),
                changeSets = new[] { new { items = new[] { new { msg = $"Test change in build {build}", author = new { fullName = "Tester" } } } } }
            };
        }

        private static HttpResponseMessage Json(object data)
        {
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(data)) };
        }

        private HttpResponseMessage Download(byte[] data, bool report_size)
        {
            var content = new StreamContent(new SlowStream(data, _delay));
            if (report_size)
                content.Headers.ContentLength = data.Length;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        /// <param name="names">Names ending with / becomes folders</param>
        private static byte[] CreateZip(params string[] names)
        {
            var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                foreach (var name in names)
                {
                    var entry = zip.CreateEntry(name, CompressionLevel.NoCompression);
                    if (!name.EndsWith('/'))
                    {
                        using var s = entry.Open();
                        s.Write(CreateData());
                    }
                }
            }
            return ms.ToArray();
        }

        private static byte[] CreateData() => new byte[64 * 1024];
    }

    /// <summary>
    /// Hands out the data in 40 pieces, with a pause before each.
    /// </summary>
    private sealed class SlowStream : Stream
    {
        private readonly MemoryStream _data;
        private readonly TimeSpan _delay;
        private readonly int _piece;

        public SlowStream(byte[] data, TimeSpan delay)
        {
            _data = new MemoryStream(data);
            _delay = delay;
            _piece = data.Length / 40 + 1;
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default)
        {
            await Task.Delay(_delay, cancel);
            return _data.Read(buffer.Span.Slice(0, Math.Min(buffer.Length, _piece)));
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancel)
            => ReadAsync(buffer.AsMemory(offset, count), cancel).AsTask();

        public override int Read(byte[] buffer, int offset, int count) => _data.Read(buffer, offset, count);

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
