using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Avalonia86.Tools;

/// <summary>
/// A build that can be downloaded
/// </summary>
public sealed class AvailableBuild
{
    public int Number { get; }

    /// <summary>
    /// Version of the official release (i.e. "v5.3"), or null for ordinary builds.
    /// </summary>
    public string Release { get; }

    public bool IsRelease => Release != null;

    public AvailableBuild(int number, string release)
    {
        Number = number;
        Release = release;
    }

    public override string ToString() => IsRelease ? $"{Number} ({Release})" : Number.ToString();
}

/// <summary>
/// Knows which builds are official releases
/// </summary>
public static class OfficialBuilds
{
    /// <summary>
    /// There's no need to add new releases here, as they are found on GitHub. But it does no harm,
    /// and is needed if a release falls off the list we get from there.
    /// </summary>
    public static readonly IReadOnlyDictionary<int, string> Known = new Dictionary<int, string>
    {
        [12316] = "v7.0 Beta",
        [9001] = "v6.0",
        [8950] = "v6.0 Beta",
        [8200] = "v5.3",
        [8000] = "v5.2",
        [7777] = "v5.1",
        [7600] = "v5.0",
        [6130] = "v4.2.1",
        [6000] = "v4.2",
        [5634] = "v4.1.1",
        [5555] = "v4.1",
        [5111] = "v4.0.1",
        [5000] = "v4.0",
        [4311] = "v3.11",
        [4032] = "v3.7.1",
        [4000] = "v3.7",
        [3850] = "v3.6",
        [3777] = "v3.5",
        [3738] = "v3.4.1",
        [3737] = "v3.4",
        [3700] = "v3.3",
        [3602] = "v3.2.1",
        [3600] = "v3.2",
        [3333] = "v3.0",
        [2008] = "v2.0.7",
        [2007] = "v2.0.6",
        [2006] = "v2.0.5",
        [2005] = "v2.0.4",
        [2004] = "v2.0.3",
        [2003] = "v2.0.2",
        [2000] = "v2.0"
    };

    //Files are named like this: 86Box-Windows-64-b9001.zip
    private static readonly Regex BuildNumber = new(@"-b(\d+)\.", RegexOptions.CultureInvariant);

    /// <summary>
    /// Finds the build number of a release, by looking at the names of its files.
    /// </summary>
    /// <returns>Null if there's no build number, or if this isn't a finished release</returns>
    public static int? FindBuildNumber(GithubRelease release)
    {
        if (release.Draft || release.PreRelease || release.Assets == null)
            return null;

        foreach (var asset in release.Assets)
        {
            var match = BuildNumber.Match(asset.Name ?? "");
            if (match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                return number;
        }

        return null;
    }

    /// <summary>
    /// Combines the known releases with those from GitHub
    /// </summary>
    public static Dictionary<int, string> Merge(IEnumerable<GithubRelease> releases)
    {
        var all = Known.ToDictionary(k => k.Key, k => k.Value);

        foreach (var release in releases)
        {
            if (FindBuildNumber(release) is int number && !string.IsNullOrWhiteSpace(release.TagName))
                all.TryAdd(number, release.TagName);
        }

        return all;
    }
}
