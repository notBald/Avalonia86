using Avalonia86.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Avalonia86.Tools;

/// <summary>
/// Finds out how much memory a machine has when there are ISA memory cards in it.
/// </summary>
/// <remarks>
/// The work is split in three:
///  - IsaMemCards knows the settings of each card, and what memory they result in.
///  - IsaMem (this) finds the cards in 86Box.cfg and reads their settings.
///  - IsaRangeCalculator puts the memory from all the cards together.
/// </remarks>
internal static class IsaMem
{
    private const int MAX_SLOTS = 4;

    /// <summary>
    /// Reads the memory configuration
    /// </summary>
    /// <param name="config">Contents of 86Box.cfg</param>
    /// <param name="board_kb">Memory on the motherboard</param>
    /// <param name="is286">If this is a 286 or better. Older machines can't have extended memory.</param>
    /// <returns>Null if there are no ISA memory cards</returns>
    public static IsaMemorySummary Read(RawConfig config, int board_kb, bool is286)
    {
        if (!config.TryGetValue("Other peripherals", out var other))
            return null;

        var cards = new List<IsaCardMemory>();
        var unknown = new List<string>();

        for (int slot = 0; slot < MAX_SLOTS; slot++)
        {
            if (!other.TryGetValue($"isamem{slot}_type", out string id) || string.IsNullOrWhiteSpace(id) || id == "none")
                continue;

            var card = IsaMemCards.Find(id);
            if (card == null)
            {
                unknown.Add(HWDB.Device.TryGetValue(id, out string name) ? name : id);
                continue;
            }

            var settings = new IsaCardSettings(card, FindSection(config, card, slot + 1));
            if (card.HasNvr && config.NvrFiles.TryGetValue(GetNvrName(card, settings, slot + 1), out var nvr))
                settings.Nvr = nvr;

            var memory = new IsaCardMemory(card.Name, is286);
            card.Layout(settings, memory);
            cards.Add(memory);
        }

        if (cards.Count == 0 && unknown.Count == 0)
            return null;

        return IsaRangeCalculator.Calculate(board_kb, cards, unknown);
    }

    /// <summary>
    /// Reads the nvr files of the ISA memory cards into the config. Safe to call from any thread.
    /// </summary>
    /// <param name="nvr_folder">The machine's nvr folder. Does not have to exist.</param>
    public static void LoadNvrFiles(RawConfig config, string nvr_folder)
    {
        if (!config.TryGetValue("Other peripherals", out var other))
            return;

        for (int slot = 0; slot < MAX_SLOTS; slot++)
        {
            if (!other.TryGetValue($"isamem{slot}_type", out string id) || IsaMemCards.Find(id) is not { HasNvr: true } card)
                continue;

            var settings = new IsaCardSettings(card, FindSection(config, card, slot + 1));
            var name = GetNvrName(card, settings, slot + 1);

            try
            {
                //86Box may have the file open
                using var file = new FileStream(Path.Combine(nvr_folder, name), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var data = new MemoryStream();
                file.CopyTo(data);
                config.NvrFiles[name] = data.ToArray();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                //There's no file until the machine has been started once. The card then has its default settings.
            }
        }
    }

    /// <summary>
    /// If this is one of the files read by LoadNvrFiles
    /// </summary>
    public static bool IsNvrFile(string path)
    {
        var name = Path.GetFileName(path);

        return IsaMemCards.All.Any(c => c.HasNvr &&
            Enumerable.Range(1, MAX_SLOTS).Any(nr => string.Equals(name, GetNvrName(c, nr), StringComparison.OrdinalIgnoreCase)));
    }

    private static string GetNvrName(IsaMemCard card, IsaCardSettings settings, int slot_number)
    {
        return GetNvrName(card, card.NvrNumberSetting != null ? settings[card.NvrNumberSetting] : slot_number);
    }

    private static string GetNvrName(IsaMemCard card, int number) => $"{card.Id}_{number}.nvr";

    /// <summary>
    /// Finds the section with the settings of a card.
    /// </summary>
    /// <remarks>
    /// Old config files may use an older name, or lack the number. 86Box renames the section when the machine is
    /// started, but until then we have to look for these as well.
    /// </remarks>
    /// <returns>Null if all settings are at their default</returns>
    private static Dictionary<string, string> FindSection(RawConfig config, IsaMemCard card, int number)
    {
        foreach (var name in new[] { card.Name, card.OldName })
        {
            if (name != null && (config.TryGetValue($"{name} #{number}", out var section) || config.TryGetValue(name, out section)))
                return section;
        }

        return null;
    }
}

/// <summary>
/// Settings of a card. Those that aren't in 86Box.cfg have their default value.
/// </summary>
internal sealed class IsaCardSettings
{
    private readonly IsaMemCard _card;
    private readonly Dictionary<string, string> _section;

    /// <summary>
    /// Contents of the card's nvr file, or null if there is none
    /// </summary>
    public byte[] Nvr { get; set; }

    /// <param name="section">The card's section in 86Box.cfg, or null if it has none</param>
    public IsaCardSettings(IsaMemCard card, Dictionary<string, string> section)
    {
        _card = card;
        _section = section;
    }

    public int this[string name] => Get(name, NumberStyles.Integer);

    /// <summary>
    /// I/O addresses are stored as hex
    /// </summary>
    public int GetHex(string name) => Get(name, NumberStyles.AllowHexSpecifier);

    private int Get(string name, NumberStyles style)
    {
        //Done first, so that a misspelled name fails right away instead of only when there's no value for it.
        int value = _card[name];

        if (_section != null && _section.TryGetValue(name, out string str))
        {
            if (style == NumberStyles.AllowHexSpecifier && str.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                str = str.Substring(2);

            if (int.TryParse(str, style, CultureInfo.InvariantCulture, out int parsed))
                value = parsed;
        }

        return value;
    }
}

/// <summary>
/// The memory a card adds to the machine
/// </summary>
internal sealed class IsaCardMemory
{
    private readonly List<MemoryRange> _ranges = new();

    public string CardName { get; }

    public bool Is286 { get; }

    /// <summary>
    /// Memory with a fixed address: base, upper and extended memory (XMS)
    /// </summary>
    public IReadOnlyList<MemoryRange> Ranges => _ranges;

    public int EmsKb { get; private set; }

    /// <summary>
    /// Memory that is set up by software on the machine, so we don't know what it's used for.
    /// </summary>
    public int SoftwareConfiguredKb { get; private set; }

    public bool IsEmpty => _ranges.Count == 0 && EmsKb == 0 && SoftwareConfiguredKb == 0;

    public IsaCardMemory(string card_name, bool is286)
    {
        CardName = card_name;
        Is286 = is286;
    }

    /// <summary>
    /// Adds base and/or extended memory, depending on the address.
    /// </summary>
    /// <remarks>
    /// Memory that ends up between 640KB and 1024KB is lost, as that area is used by the video card and BIOS.
    /// So is everything above that on machines older than the 286.
    /// </remarks>
    /// <param name="start">Start address. On most cards, 0 means that this is disabled.</param>
    /// <param name="allow_zero">Set if 0 is an actual address</param>
    public void AddRam(int start, int size, bool allow_zero = false)
    {
        if (start < 0 || start == 0 && !allow_zero)
            return;

        int end = start + size;

        Add(start, Math.Min(end, 640));
        if (Is286)
            Add(Math.Max(start, 1024), end);
    }

    /// <summary>
    /// Adds memory between 640KB and 1024KB (UMB)
    /// </summary>
    public void AddUpperRam(int start, int size) => Add(start, start + size);

    /// <param name="max">The most the card can use for EMS. If there's more it's wasted.</param>
    public void AddEms(int size, int max = 2048)
    {
        EmsKb += Math.Clamp(size, 0, max);
    }

    public void AddSoftwareConfigured(int size)
    {
        SoftwareConfiguredKb += size;
    }

    private void Add(int start, int end)
    {
        if (end > start)
            _ranges.Add(new MemoryRange(start, end));
    }
}
