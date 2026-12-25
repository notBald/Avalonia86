using DiscUtils.SquashFs;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Text.RegularExpressions;

namespace Avalonia86.Linux;

/// <summary>
/// Reads version information out of 86Box AppImages and plain 86Box executables.
/// </summary>
/// <remarks>
/// A type 2 AppImage is an ordinary ELF executable (the "runtime") with a SquashFS file system
/// appended to it. The information we're after is in the .desktop file at the root of that file system.
///
/// See: https://github.com/AppImage/AppImageSpec/blob/master/draft.md
/// </remarks>
public class AppImageChecker
{
    // Enough for the ELF header, 32 and 64-bit.
    private const int ElfHeaderSize = 64;

    // How far to look for the file system when the ELF header doesn't tell where it is.
    // The runtimes in use are all below 1MB.
    private const int MaxRuntimeSize = 4 * 1024 * 1024;

    private const ushort ElfMachineAmd64 = 62;
    private const ushort ElfMachineAArch64 = 183;

    private static ReadOnlySpan<byte> ElfMagic => new byte[] { 0x7F, (byte)'E', (byte)'L', (byte)'F' };
    private static ReadOnlySpan<byte> Type2Magic => new byte[] { (byte)'A', (byte)'I', 0x02 };
    private static ReadOnlySpan<byte> SquashFsMagic => new byte[] { (byte)'h', (byte)'s', (byte)'q', (byte)'s' }; // "sqsh" in little-endian

    /// <summary>
    /// Reads the information from an AppImage, or from a plain 86Box executable.
    /// </summary>
    /// <returns>
    /// False if it's neither, or if it's an AppImage that can't be read.
    /// </returns>
    public static bool TryGetAppInfo(string path, out AppImageInfo info)
    {
        using (var fs = File.OpenRead(path))
        {
            var header = ReadStart(fs, ElfHeaderSize);

            if (!IsELF(header))
            {
                info = new AppImageInfo(null, null, null);
                return false;
            }

            try
            {
                if (TryGetAppInfo(fs, out info))
                    return true;
            }
            catch (NotSupportedException)
            {
                info = new AppImageInfo(null, null, null);
                return false;
            }

            // An AppImage that can't be read must not be mistaken for a plain executable. All
            // we'd find is the AppImage runtime, which has no 86Box version in it.
            if (HasType2Magic(header))
                return false;

            var architecture = GetMachine(header) switch
            {
                ElfMachineAmd64 => "x86-64",
                ElfMachineAArch64 => "AArch64",
                _ => "Unknown architecture",
            };

            fs.Position = 0;
            var res = ExtractVersionAndBuild(fs);

            // Executables that aren't built by 86Box's build server lack the build number.
            var version = res.Version != null ? res.Version + "-b" + res.Build : "4.2-b5000";
            info = new AppImageInfo(architecture, Path.GetFileName(path), version);

            return true;
        }
    }

    private static (string Version, string Build) ExtractVersionAndBuild(Stream stream)
    {
        using (StreamReader reader = new StreamReader(stream))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                var match = Regex.Match(line, @"(\d+\.\d+) \[build (\d+)\]");
                if (match.Success)
                {
                    string version = match.Groups[1].Value;
                    string build = match.Groups[2].Value;
                    return (version, build);
                }
            }
        }
        return (null, null);
    }

    /// <summary>
    /// Reads the information from an AppImage.
    /// </summary>
    /// <param name="s">A seekable stream. It's read from the start, regardless of the current position.</param>
    /// <returns>
    /// False if this isn't an AppImage, or if it's damaged.
    /// Note that info.Version is null when there's no 86Box in it.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// The AppImage may be fine, but it uses something we can't read (such as LZO compression).
    /// </exception>
    public static bool TryGetAppInfo(Stream s, out AppImageInfo info)
    {
        try { return ReadAppInfo(s, out info); }
        catch (NotSupportedException) { throw; }
        catch (NotImplementedException e) { throw new NotSupportedException(e.Message, e); }
        catch (Exception)
        {
            // The decompressors throw all sorts of exceptions when given bad data.
            info = new AppImageInfo(null, null, null);
            return false;
        }
    }

    private static bool ReadAppInfo(Stream s, out AppImageInfo info)
    {
        string exe_name = null, version = null, arch = null;

        if (!TryOpenAppImage(s, out var squash))
        {
            info = new AppImageInfo(null, null, null);
            return false;
        }

        foreach (var name in squash.GetFiles(""))
        {
            if (!name.EndsWith("86Box.desktop", StringComparison.OrdinalIgnoreCase))
                continue;

            using (var sr = new StreamReader(squash.OpenFile(name), System.Text.Encoding.UTF8))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    int split = line.IndexOf('=');
                    if (split == -1)
                        continue;

                    var value = line.Substring(split + 1).Trim();
                    switch (line.Substring(0, split).Trim())
                    {
                        case "X-AppImage-Arch": arch = value; break;
                        case "X-AppImage-Version": version = value; break;
                        case "X-AppImage-Name": exe_name = value; break;
                    }
                }
            }

            if (version != null)
                break;
        }

        info = new AppImageInfo(arch, exe_name, version);
        return true;
    }

    private static bool TryOpenAppImage(Stream stream, out SquashFileSystemReader squash)
    {
        squash = null;

        var header = ReadStart(stream, ElfHeaderSize);
        if (!IsELF(header))
            return false;

        // The file system starts right after the ELF file, which is also how the AppImage runtime finds it.
        if (TryOpenSquashFs(stream, GetELFSize(header), out squash))
            return true;

        if (!HasType2Magic(header))
            return false;

        // Falling back to searching for it. The runtime can contain the magic number too, in
        // the code that looks for it, so there can be false hits.
        var data = ReadStart(stream, MaxRuntimeSize);
        int pos = 0;
        while (true)
        {
            int hit = data.AsSpan(pos).IndexOf(SquashFsMagic);
            if (hit == -1)
                return false;

            pos += hit;
            if (TryOpenSquashFs(stream, pos, out squash))
                return true;

            pos += SquashFsMagic.Length;
        }
    }

    private static bool TryOpenSquashFs(Stream stream, long position, out SquashFileSystemReader squash)
    {
        squash = null;

        if (position <= 0 || position >= stream.Length)
            return false;

        var os = new OffsetStream(stream, position);
        if (!SquashFileSystemReader.Detect(os))
            return false;

        try { squash = new SquashFileSystemReader(os); }
        catch (IOException) { return false; }

        return true;
    }

    /// <summary>
    /// Reads up to "count" bytes from the start of the stream.
    /// </summary>
    private static byte[] ReadStart(Stream stream, int count)
    {
        var buffer = new byte[(int)Math.Min(count, stream.Length)];
        int total = 0, read;

        stream.Position = 0;
        while (total < buffer.Length && (read = stream.Read(buffer, total, buffer.Length - total)) > 0)
            total += read;

        return buffer;
    }

    // Big-endian is ignored. There's no 86Box for such machines.
    private static bool IsELF(byte[] header) => header.Length == ElfHeaderSize && header.AsSpan().StartsWith(ElfMagic);

    // The magic number is placed in the unused bytes of the ELF header.
    private static bool HasType2Magic(byte[] header) => header.AsSpan(8).StartsWith(Type2Magic);

    private static ushort GetMachine(byte[] header) => BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(18));

    /// <summary>
    /// The section header table is the last thing in an ELF file, so the size is where that table ends.
    /// </summary>
    private static long GetELFSize(byte[] header)
    {
        var h = header.AsSpan();
        bool is64bit = h[4] == 2;

        long table_offset = is64bit ? BinaryPrimitives.ReadInt64LittleEndian(h.Slice(40)) : BinaryPrimitives.ReadUInt32LittleEndian(h.Slice(32));
        int entry_size = BinaryPrimitives.ReadUInt16LittleEndian(h.Slice(is64bit ? 58 : 46));
        int num_entries = BinaryPrimitives.ReadUInt16LittleEndian(h.Slice(is64bit ? 60 : 48));

        return table_offset + entry_size * num_entries;
    }
}
