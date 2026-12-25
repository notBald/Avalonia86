using Avalonia86.Core;
using DynamicData;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Avalonia86.Tools;

internal sealed record ResolvedCardMemorySpec(
    int TotalSizeKb,
    int StartKb,
    int LengthKb,
    bool EmsEnabled,
    IsaMemCardDefaults Defaults
);

internal enum MemoryAllocationMode
{
    StandardLinearAndRemainderEms,
    ZeroStartLinearAndRemainderEms,
    LimitedLinearAndRemainderEms,
    LimitedLinearXMSAndRemainderEms,
    FixedBasePlusExpansion,
    VariableBasePlusExtended,
    SoftwareConfigured,
    DedicatedEmsOnly,
    TwoUMBBanks,
}

/// <summary>
/// Default memory configuration and allocation rules for an ISA memory expansion card
/// when settings are omitted from the 86Box configuration file.
/// </summary>
/// <param name="CardType">Internal 86Box card identifier (e.g. "brat", "rampageat").</param>
/// <param name="DefaultTotalSizeKb">
/// Default total onboard memory capacity in KB ("size" in config / Memory size in the property pane).
/// </param>
/// <param name="DefaultStartKb">
/// Default memory start address in KB ("start" in config / Start Address in the property pane),
/// or null if the card has no configurable start address.
/// </param>
/// <param name="DefaultLengthKb">
/// Default non-EMS / linear / contiguous byte size in KB ("length" in config; in the UI property pane
/// this often appears as "Contiguous Size" or similar).
/// </param>
/// <param name="LengthRangeMinKb">
/// Inclusive lower bound of "start" (in KB) for which "length" (e.g., Contiguous Size) is honored;
/// null if no range guard applies.
/// </param>
/// <param name="LengthRangeMaxKb">
/// Exclusive upper bound of "start" (in KB) for which "length" (e.g., Contiguous Size) is honored;
/// null if no range guard applies.
/// </param>
/// <param name="SupportsEms">True if the card hardware/86Box device supports EMS memory.</param>
/// <param name="DefaultEmsEnabled">
/// True if EMS is active by default when not explicitly toggled in the config.
/// </param>
/// <param name="RequiresBaseKeyToEnable">
/// True if the card remains inactive unless a specific enabling key (such as "base") is present in config.
/// </param>
/// <param name="AllocationMode">
/// Controls how total memory, start address, and length/EMS split into base ranges vs. EMS memory.
/// </param>
/// <param name="FixedLowBankKb">
/// Optional fixed low-memory / backfill bank size in KB (e.g., conventional backfill below 640 KB).
/// </param>
/// <param name="FixedLowBankStartKb">
/// Optional start address in KB for <see cref="FixedLowBankKb"/> (e.g., 512 KB).
/// </param>
/// <param name="IsKnownIncomplete">
/// Marks entries whose defaults or special-case routing still need verification against 86Box source/behavior.
/// </param>
internal sealed record IsaMemCardDefaults(
    string CardType,
    int? DefaultTotalSizeKb,
    int? DefaultStartKb,
    int? DefaultLengthKb = null,
    int? LengthRangeMinKb = null,
    int? LengthRangeMaxKb = null,
    bool SupportsEms = false,
    bool DefaultEmsEnabled = false,
    bool RequiresBaseKeyToEnable = false,
    MemoryAllocationMode AllocationMode = MemoryAllocationMode.StandardLinearAndRemainderEms,
    int? FixedLowBankKb = null,
    int? FixedLowBankStartKb = null,
    bool IsKnownIncomplete = false
);

internal static class IsaMemDefaultsDb
{
    internal static readonly IReadOnlyDictionary<string, IsaMemCardDefaults> ByCardType =
        new Dictionary<string, IsaMemCardDefaults>(StringComparer.OrdinalIgnoreCase)
        {
            ["brat"] = new(
                CardType: "brat", // BocaRAM/AT
                DefaultTotalSizeKb: 512,
                DefaultStartKb: 0,
                DefaultLengthKb: 0,
                LengthRangeMinKb: 512,
                LengthRangeMaxKb: 4096,
                SupportsEms: true,
                DefaultEmsEnabled: true,
                AllocationMode: MemoryAllocationMode.ZeroStartLinearAndRemainderEms
            ),
            ["a6pak286"] = new(
                CardType: "a6pak286", //AST SixPak 286 (memory)
                DefaultTotalSizeKb: 2048,
                DefaultStartKb: 0,
                AllocationMode: MemoryAllocationMode.SoftwareConfigured
            ),
            ["a6pakprem"] = new(
                CardType: "a6pakprem", //AST SixPakPremium
                DefaultTotalSizeKb: 1024,
                DefaultStartKb: 0,
                LengthRangeMinKb: 0,
                LengthRangeMaxKb: 768,
                SupportsEms: true,
                DefaultEmsEnabled: false,
                AllocationMode: MemoryAllocationMode.LimitedLinearAndRemainderEms
            ),
            ["rampageat"] = new(
                CardType: "rampageat", //AST RAMpage AT
                DefaultTotalSizeKb: 512,
                DefaultStartKb: 1024,
                DefaultLengthKb: 0,
                LengthRangeMinKb: 0,
                LengthRangeMaxKb: 2048,
                SupportsEms: true,
                DefaultEmsEnabled: true,
                AllocationMode: MemoryAllocationMode.StandardLinearAndRemainderEms
            ),
            ["rampage"] = new(
                CardType: "rampage", //AST RAMpage/XT
                DefaultTotalSizeKb: 640,
                DefaultStartKb: 256,
                DefaultLengthKb: 0,
                LengthRangeMinKb: 0,
                LengthRangeMaxKb: 640,
                SupportsEms: true,
                DefaultEmsEnabled: true,
                AllocationMode: MemoryAllocationMode.StandardLinearAndRemainderEms
            ),
            ["rampagev1"] = new(
                CardType: "rampagev1", //AST RAMpage/XT v1
                DefaultTotalSizeKb: 640,
                DefaultStartKb: 256,
                DefaultLengthKb: 0,
                LengthRangeMinKb: 0,
                LengthRangeMaxKb: 640,
                SupportsEms: true,
                DefaultEmsEnabled: true,
                AllocationMode: MemoryAllocationMode.StandardLinearAndRemainderEms
            ),
            ["ibmat_640k"] = new(
                CardType: "ibmat_640k",
                DefaultTotalSizeKb: 640,
                DefaultStartKb: 1024,
                SupportsEms: false,
                AllocationMode: MemoryAllocationMode.FixedBasePlusExpansion,
                FixedLowBankKb: 128,
                FixedLowBankStartKb: 512
            ),
            ["lotechems"] = new(
                CardType: "lotechems",
                DefaultTotalSizeKb: 2048,
                DefaultStartKb: null,
                SupportsEms: true,
                DefaultEmsEnabled: true,
                AllocationMode: MemoryAllocationMode.DedicatedEmsOnly
            ),
            ["brxt"] = new(
                CardType: "brxt", // BocaRAM/XT
                DefaultTotalSizeKb: 512,
                DefaultStartKb: null,
                SupportsEms: true,
                DefaultEmsEnabled: true,
                AllocationMode: MemoryAllocationMode.DedicatedEmsOnly
            ),
            ["ems5150"] = new(
                CardType: "ems5150",
                DefaultTotalSizeKb: 256,
                DefaultStartKb: null,
                SupportsEms: true,
                DefaultEmsEnabled: false,
                RequiresBaseKeyToEnable: true,
                AllocationMode: MemoryAllocationMode.StandardLinearAndRemainderEms
            ),
            ["ev158a"] = new(
                CardType: "ev158a", // Everex EV-158A 
                DefaultTotalSizeKb: 2048,
                DefaultStartKb: 1024,
                DefaultLengthKb: 0,
                LengthRangeMinKb: 0,
                LengthRangeMaxKb: 640,
                SupportsEms: true,
                DefaultEmsEnabled: true,
                AllocationMode: MemoryAllocationMode.LimitedLinearXMSAndRemainderEms,
                FixedLowBankKb: 0
            ),
            ["ev159"] = new(
                CardType: "ev159", // Everex EV-159 RAM 3000 Deluxe
                DefaultTotalSizeKb: 512,
                DefaultStartKb: 0,
                LengthRangeMinKb: 0,
                LengthRangeMaxKb: 16384,
                SupportsEms: true,
                DefaultEmsEnabled: false,
                AllocationMode: MemoryAllocationMode.StandardLinearAndRemainderEms
            ),
            ["ev165a"] = new(
                CardType: "ev165a", // Everex Maxi Magic EV-165A
                DefaultTotalSizeKb: 256,
                DefaultStartKb: 64,
                AllocationMode: MemoryAllocationMode.StandardLinearAndRemainderEms
            ),
            ["ev178"] = new(
                CardType: "ev178", // Everex EV-178
                DefaultTotalSizeKb: 2048,
                DefaultStartKb: 1024,
                DefaultLengthKb: 0,
                LengthRangeMinKb: 0,
                LengthRangeMaxKb: 640,
                SupportsEms: true,
                DefaultEmsEnabled: true,
                AllocationMode: MemoryAllocationMode.LimitedLinearXMSAndRemainderEms,
                FixedLowBankKb: 0
            ),
            ["genericat"] = new(CardType: "genericat", DefaultTotalSizeKb: 512, DefaultStartKb: 1024), // Generic PC/AT Memory Expansion
            ["ibmat"] = new(
                CardType: "ibmat", // IBM PC/AT Memory Expansion
                DefaultTotalSizeKb: 512, 
                DefaultStartKb: 1024, 
                AllocationMode: MemoryAllocationMode.VariableBasePlusExtended,
                FixedLowBankStartKb: 512,
                FixedLowBankKb: 640 //basemem
               ), 
            ["ibmat_512k"] = new(CardType: "ibmat_512k", DefaultTotalSizeKb: 512, DefaultStartKb: 1024), //IBM PC/AT 512KB Memory Expansion Option
            ["ibmat_2mb"] = new(CardType: "ibmat_2mb", DefaultTotalSizeKb: 512, DefaultStartKb: 1024), //IBM PC/AT 512KB/2MB Memory Expansion Option
            ["ibmat_128k"] = new(CardType: "ibmat_128k", DefaultTotalSizeKb: 128, DefaultStartKb: 512), //IBM PC/AT 128KB Memory Expansion Option
            ["ibmat_640k"] = new(
                CardType: "ibmat_640k", //IBM PC/AT 128KB/640KB Memory Expansion Option
                DefaultTotalSizeKb: 640, 
                DefaultStartKb: 1024,
                FixedLowBankKb: 128,
                FixedLowBankStartKb: 512,
                AllocationMode: MemoryAllocationMode.VariableBasePlusExtended
            ), 
            ["p5pak"] = new(CardType: "p5pak", DefaultTotalSizeKb: 128, DefaultStartKb: 512),
            ["ibmxt"] = new(CardType: "ibmxt", DefaultTotalSizeKb: 128, DefaultStartKb: 256), // IBM PC/XT 64/256K Memory Expansion Option
            ["mplus2"] = new(CardType: "mplus2", DefaultTotalSizeKb: 64, DefaultStartKb: 256), // AST MegaPlus II
            ["a6pak"] = new(CardType: "a6pak", DefaultTotalSizeKb: 64, DefaultStartKb: 256),  // AST SixPakPlus
            ["ibmxt_64k"] = new(CardType: "ibmxt_64k", DefaultTotalSizeKb: 64, DefaultStartKb: 64), // IBM PC/XT 64K Memory Expansion Option
            ["msramcard"] = new(CardType: "msramcard", DefaultTotalSizeKb: 64, DefaultStartKb: 0),
            ["mssystemcard"] = new(CardType: "mssystemcard", DefaultTotalSizeKb: 64, DefaultStartKb: 0),
            ["ibmxt_32k"] = new(CardType: "ibmxt_32k", DefaultTotalSizeKb: 32, DefaultStartKb: 64), // IBM PC/XT 32K Memory Expansion Option
            ["genericxt"] = new(CardType: "genericxt", DefaultTotalSizeKb: 16, DefaultStartKb: 0), // Generic PC/XT Memory Expansion
            ["genericumb"] = new(
                CardType: "genericumb", // Generic PC/UMB Memory Expansion
                DefaultTotalSizeKb: 160, 
                DefaultStartKb: 800,
                FixedLowBankStartKb: 704,
                FixedLowBankKb: 0,
                AllocationMode: MemoryAllocationMode.TwoUMBBanks
             ),
            ["ibm_xma_isa_2mb"] = new(
                CardType: "ibm_xma_isa_2mb", // IBM XMA ISA 2MB
                DefaultTotalSizeKb: 2048,
                DefaultStartKb: 1024,
                DefaultLengthKb: 2048,
                AllocationMode: MemoryAllocationMode.LimitedLinearXMSAndRemainderEms //XMS only
            )
        };
}

public sealed class IsaMem
{
    private const int MaxIsaMemSlots = 4;

    private IDictionary<string, string> _other => _config["Other peripherals"];
    private readonly IDictionary<string, Dictionary<string, string>> _config;
    private readonly bool _is286;
    private readonly int _baseSystemMemoryKb;

    private readonly List<(int startKb, int sizeKb)> _baseRanges = new();
    private readonly List<uint> _emsSizesKb = new();

    public IReadOnlyList<(int startKb, int sizeKb)> BaseRanges => _baseRanges;
    public IReadOnlyList<uint> EmsSizesKb => _emsSizesKb;
    public bool HasAnyCards => _baseRanges.Count > 0 || _emsSizesKb.Count > 0;

    public IsaMem(
        uint baseSystemMemoryKb,
        IDictionary<string, Dictionary<string, string>> config,
        bool is286)
    {
        _baseSystemMemoryKb = (int) baseSystemMemoryKb;
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _is286 = is286;

        if (_other != null)
            CollectAllSlots();
    }

    internal static ResolvedCardMemorySpec? ResolveCardSpec(
        string memCard,
        IDictionary<string, string>? cfg,
        bool is286)
    {
        if (!IsaMemDefaultsDb.ByCardType.TryGetValue(memCard, out var defaults))
            return null;

        if (defaults.RequiresBaseKeyToEnable && !cfg.ContainsKey("base"))
            return null;

        int totalSize = ParseIntOrDefault(cfg, "size", defaults.DefaultTotalSizeKb ?? 0);
        if (totalSize <= 0)
            return null;

        int start = ParseIntOrDefault(cfg, "start", defaults.DefaultStartKb ?? 0);

        int length = 0;
        bool inLengthRange =
            defaults.LengthRangeMinKb is int minKb &&
            defaults.LengthRangeMaxKb is int maxKb &&
            start >= minKb &&
            start < maxKb;

        if (inLengthRange)
        {
            length = ParseIntOrDefault(cfg, "length", defaults.DefaultLengthKb ?? 0);
        }
        else if (defaults.FixedLowBankKb != null)
        {
            length = ParseIntOrDefault(cfg, "basemem", defaults.FixedLowBankKb ?? 0);
        }

        bool emsEnabled = cfg.TryGetValue("ems", out var emsRaw)
            ? emsRaw == "1"
            : defaults.DefaultEmsEnabled;

        // Extended memory (>= 1024 KB) requires a 286+ machine to map as non-EMS RAM
        if (!is286 && start >= 1024 && defaults.AllocationMode == MemoryAllocationMode.StandardLinearAndRemainderEms)
        {
            start = 0;
        }

        return new ResolvedCardMemorySpec(totalSize, start, length, emsEnabled, defaults);
    }

    private static int ParseIntOrDefault(IDictionary<string, string> cfg, string key, int fallback)
    {
        if (cfg.TryGetValue(key, out string? raw) &&
            int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
        {
            return parsed;
        }
        return fallback;
    }

    /// <summary>
    /// Checks up to 4 ISA memory slots. Returns null if no ISA memory cards are configured.
    /// </summary>
    public static IsaMemorySummary? TryCalculateFromConfig(
        RawConfig config,
        uint baseSystemMemoryKb,
        bool is286)
    {
        config.TryGetValue("Other peripherals", out Dictionary<string, string> other);

        if (!HasConfiguredIsaMemCard(other, MaxIsaMemSlots))
            return null;

        var isaMem = new IsaMem(baseSystemMemoryKb, config, is286);
        if (!isaMem.HasAnyCards)
            return null;

        return RangeCalculator.Calculate(baseSystemMemoryKb, isaMem.BaseRanges, isaMem.EmsSizesKb);
    }

    public static bool HasConfiguredIsaMemCard(Dictionary<string, string> config, int maxSlots = MaxIsaMemSlots)
    {
        if (config is null)
            return false;

        for (int slot = 0; slot < maxSlots; slot++)
        {
            if (config.TryGetValue($"isamem{slot}_type", out string? cardType) &&
                !string.IsNullOrWhiteSpace(cardType))
            {
                return true;
            }
        }

        return false;
    }

    private void CollectAllSlots()
    {
        for (int slot = 0; slot < MaxIsaMemSlots; slot++)
        {
            if (!_other.TryGetValue($"isamem{slot}_type", out string? memCard) ||
                string.IsNullOrWhiteSpace(memCard))
            {
                continue;
            }

            // 86Box.cfg keys per-card sections by UI/display name (e.g. "[AST Rampage AT #1]")
            // rather than the internal card ID, so we have to look up the name used in the UI to find he section.
            Dictionary<string, string>? cfg = null;
            if (HWDB.Device.TryGetValue(memCard, out string? fullName) && fullName is not null)
            {
                _config.TryGetValue($"{fullName} #{slot + 1}", out cfg);
            }

            AddCardFromSpec(memCard, cfg);
        }
    }

    private void AddCardFromSpec(string memCard, IDictionary<string, string>? cfg)
    {
        cfg ??= new Dictionary<string, string>();

        ResolvedCardMemorySpec? spec = ResolveCardSpec(memCard, cfg, _is286);
        if (spec is null)
            return;

        var defaults = spec.Defaults;
        int total = spec.TotalSizeKb;
        int start = spec.StartKb;
        int length = spec.LengthKb;

        switch (defaults.AllocationMode)
        {
            case MemoryAllocationMode.TwoUMBBanks: //Two upper memory blocks
                {
                    var umb_start = ParseIntOrDefault(cfg, "umb1_start", defaults.DefaultStartKb ?? 0);
                    var umb_size = ParseIntOrDefault(cfg, "umb1_size", defaults.DefaultTotalSizeKb ?? 0);
                    if (umb_size > 0 && umb_start < 1024)
                    {
                        _baseRanges.Add((umb_start, umb_size));
                    }

                    umb_start = ParseIntOrDefault(cfg, "umb2_start", defaults.FixedLowBankStartKb ?? 0);
                    umb_size = ParseIntOrDefault(cfg, "umb2_size", defaults.FixedLowBankKb ?? 0);
                    if (umb_size > 0 && umb_start < 1024)
                    {
                        _baseRanges.Add((umb_start, umb_size));
                    }
                }
                break;

            case MemoryAllocationMode.DedicatedEmsOnly:
                if (spec.EmsEnabled && total > 0)
                {
                    _emsSizesKb.Add((uint)total);
                }
                break;

            case MemoryAllocationMode.FixedBasePlusExpansion:
                {
                    // Example: ibmat_640k fixed low bank (e.g., 512..640) + expansion range
                    if (defaults.FixedLowBankKb is > 0 && defaults.FixedLowBankStartKb is int lowStart)
                    {
                        _baseRanges.Add((lowStart, defaults.FixedLowBankKb.Value));
                    }

                    if (start > 0 && total > 0)
                    {
                        int extSize = (defaults.FixedLowBankKb is > 0 && start < 1024)
                            ? Math.Max(0, total - defaults.FixedLowBankKb.Value)
                            : total;

                        if (extSize > 0)
                        {
                            _baseRanges.Add((start, extSize));
                        }
                    }
                }
                break;

            case MemoryAllocationMode.VariableBasePlusExtended:
                {
                    // Example: ibmat_640k fixed low bank (e.g., 512..640) + expansion range
                    if (length is > 0 && defaults.FixedLowBankStartKb is int lowStart)
                    {
                        _baseRanges.Add((lowStart, length));
                    }

                    if (start > 0 && total > 0)
                    {
                        int extSize = (length > 0 && start >= 1024)
                            ? Math.Max(0, total - length)
                            : total;

                        if (extSize > 0)
                        {
                            _baseRanges.Add((start, extSize));
                        }
                    }
                }
                break;

            case MemoryAllocationMode.SoftwareConfigured:
                //This is a guess. We do not know how this card is actually configured.
                _baseRanges.Add((_baseSystemMemoryKb, total));
                break;

            case MemoryAllocationMode.LimitedLinearXMSAndRemainderEms:
                {
                    //Gets the amount of memory that can be added to the base memory.
                    var base_size = ParseIntOrDefault(cfg, "conv_start", defaults.FixedLowBankKb ?? 0);
                    if (base_size > 0)
                    {
                        _baseRanges.Add((_baseSystemMemoryKb, base_size));
                    }

                    //Gets the amount of memory that is to be XMS memory.
                    var xms_size = ParseIntOrDefault(cfg, "ext_size", defaults.DefaultLengthKb ?? 0);
                    if (xms_size > 0)
                    {
                        var pos = ParseIntOrDefault(cfg, "ext_start", defaults.DefaultStartKb ?? 0);
                        if (pos > 0)
                        {
                            _baseRanges.Add((pos, xms_size));
                        }
                    }

                    total -= base_size + xms_size;

                    //Rest gets added to EMS memory.
                    if (total > 0)
                    {
                        _emsSizesKb.Add((uint)total);
                    }
                }
                break;

            case MemoryAllocationMode.LimitedLinearAndRemainderEms:
                if (length > 0)
                {
                    //Adds up to 640KB.
                    int max = 640 - _baseSystemMemoryKb;
                    length = Math.Min(length, max);
                    start = _baseSystemMemoryKb;
                }
                goto case MemoryAllocationMode.StandardLinearAndRemainderEms;

            case MemoryAllocationMode.ZeroStartLinearAndRemainderEms:
                {
                    int nonEmsKb = 0;
                    if (length > 0)
                    {
                        nonEmsKb = Math.Min(total, length);
                        if (nonEmsKb > 0)
                        {
                            _baseRanges.Add((start, nonEmsKb));
                        }
                    }

                    if (spec.EmsEnabled)
                    {
                        int emsRemainder = Math.Max(0, total - nonEmsKb);
                        if (emsRemainder > 0)
                        {
                            _emsSizesKb.Add((uint)emsRemainder);
                        }
                    }
                }
                break;

            case MemoryAllocationMode.StandardLinearAndRemainderEms:
            default:
                {
                    int nonEmsKb = 0;
                    if (start > 0)
                    {
                        nonEmsKb = length > 0 ? Math.Min(total, length) : total;
                        if (nonEmsKb > 0)
                        {
                            _baseRanges.Add((start, nonEmsKb));
                        }
                    }

                    if (spec.EmsEnabled)
                    {
                        int emsRemainder = Math.Max(0, total - nonEmsKb);
                        if (emsRemainder > 0)
                        {
                            _emsSizesKb.Add((uint)emsRemainder);
                        }
                    }
                }
                break;
        }
    }
}
