using System;
using System.Collections.Generic;
using System.Linq;

namespace Avalonia86.Tools;

/// <summary>
/// An ISA memory card, as defined in the source code of 86Box
/// </summary>
/// <remarks>
/// 86Box does not write settings that are at their default value to 86Box.cfg. That's why each card lists
/// all the settings that matters, by the name used in 86Box.cfg, along with their default value.
/// </remarks>
internal sealed class IsaMemCard
{
    private readonly Dictionary<string, int> _defaults = new();

    /// <summary>
    /// The id 86Box uses for the card, i.e. "isamem0_type = ibmxt"
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Full name of the card. The settings are stored in a section with this name, i.e. "[AST SixPakPlus #1]"
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// What the card used to be called, if it has been renamed (see section_migrations in 86Box's device.c)
    /// </summary>
    public string OldName { get; init; }

    /// <summary>
    /// Set if the card stores settings in a nvr file, named "[id]_[number].nvr"
    /// </summary>
    public bool HasNvr { get; init; }

    /// <summary>
    /// Name of the setting with the number used in the name of the nvr file. If null, it's the slot number.
    /// </summary>
    public string NvrNumberSetting { get; init; }

    /// <summary>
    /// Works out what memory the card adds
    /// </summary>
    public Action<IsaCardSettings, IsaCardMemory> Layout { get; }

    /// <summary>
    /// Default value of a setting
    /// </summary>
    public int this[string setting]
    {
        get => _defaults.TryGetValue(setting, out int value) ? value
            : throw new KeyNotFoundException($"The card {Id} has no setting named {setting}");
        init => _defaults[setting] = value;
    }

    public IsaMemCard(string id, string name, Action<IsaCardSettings, IsaCardMemory> layout)
    {
        Id = id;
        Name = name;
        Layout = layout;
    }
}

/// <summary>
/// All the ISA memory cards we know of.
/// </summary>
/// <remarks>
/// How to add a card:
///  1. Find its device_config_t in 86Box (src/device/isamem*.c), and copy the name and default_int of the settings
///     that affects where memory ends up. Settings for speed, bus width, etc. isn't needed.
///  2. Find a layout below that does the same as the card's init function, or make a new one.
///
/// Sizes and addresses are in KB, just like in 86Box.cfg.
/// </remarks>
internal static class IsaMemCards
{
    private static readonly Dictionary<string, IsaMemCard> _cards = new IsaMemCard[]
    {
        // ---- PCjr sidecars
        new("ibmpcjr_mem", "IBM PCjr 128KB Memory Expansion", (s, mem) => mem.AddRam(s["start"], 128)) { ["start"] = 128 },
        new("genericpcjr_mem", "Generic PCjr Memory Expansion", Linear) { ["size"] = 128, ["start"] = 128 },
        new("jride_mem", "jr-IDE", (s, mem) => mem.AddRam(128, 512)),

        // ---- PC/XT memory
        new("ibmxt_32k", "IBM PC/XT 32K Memory Expansion Option", Linear) { ["size"] = 32, ["start"] = 64 },
        new("ibmxt_64k", "IBM PC/XT 64K Memory Expansion Option", Linear) { ["size"] = 64, ["start"] = 64 },
        new("ibmxt", "IBM PC/XT 64/256K Memory Expansion Option", Linear) { ["size"] = 128, ["start"] = 256 },
        new("genericxt", "Generic PC/XT Memory Expansion", GenericXT) { ["size"] = 16, ["start"] = 0, ["uma_to_rom"] = 0 },
        new("msramcard", "Microsoft RAMCard", Linear) { OldName = "Microsoft RAMCard for IBM PC", ["size"] = 64, ["start"] = 0 },
        new("mssystemcard", "Microsoft SystemCard", Linear) { ["size"] = 64, ["start"] = 0 },
        new("p5pak", "Paradise Systems 5-PAK", Linear) { ["size"] = 128, ["start"] = 512 },
        new("a6pak", "AST SixPakPlus", Linear) { ["size"] = 64, ["start"] = 256 },
        new("mplus2", "AST MegaPlus II", Linear) { ["size"] = 64, ["start"] = 256 },

        // ---- PC/AT memory
        new("ibmat_128k", "IBM PC/AT 128KB Memory Expansion Option", (s, mem) => mem.AddRam(512, 128)),
        new("ibmat_512k", "IBM PC/AT 512KB Memory Expansion Option", (s, mem) => mem.AddRam(s["start"], 512)) { ["start"] = 1024 },
        new("ibmat_640k", "IBM PC/AT 128KB/640KB Memory Expansion Option", IbmAT640) { ["start"] = 1024 },
        new("ibmat_2mb", "IBM PC/AT 512KB/2MB Memory Expansion Option", IbmAT2MB) { ["size"] = 512, ["start"] = 1024 },
        new("ibmat", "IBM PC/AT Memory Expansion", IbmAT) { ["size"] = 512, ["start"] = 1024, ["basemem"] = 640 },
        new("genericat", "Generic PC/AT Memory Expansion", Linear) { ["size"] = 512, ["start"] = 1024 },

        // ---- Upper memory
        new("genericumb", "Generic UMB Expansion", TwoUpperBlocks) { ["umb1_start"] = 800, ["umb1_size"] = 160, ["umb2_start"] = 704, ["umb2_size"] = 0 },

        // ---- Only EMS
        new("lotechems", "Lo-tech EMS Board", (s, mem) => mem.AddEms(s["size"], 4096)) { ["size"] = 2048 },
        new("brxt", "BocaRAM/XT", (s, mem) => mem.AddEms(s["size"])) { ["size"] = 512 },
        new("xtmax_ems", "XTMax (EMS)", (s, mem) => mem.AddEms(s["size"], 32768)) { ["size"] = 16384 },
        new("ems5150", "Micro Mainframe EMS-5150(T)", Ems5150) { ["size"] = 256, ["base"] = 0 },

        // ---- Mix of ordinary memory and EMS
        new("rampage", "AST RAMpage/XT", RampageXT) { ["size"] = 256, ["start"] = 640, ["length"] = 0 },
        new("rampagev1", "AST RAMpage/XT (/V=1)", RampageXT) { ["size"] = 256, ["start"] = 640, ["length"] = 0 },
        new("a6pakprem", "AST SixPakPremium", RampageXT) { ["size"] = 1024, ["start"] = 640, ["length"] = 0 },
        new("rampageat", "AST Rampage AT", RampageAT) { ["size"] = 512, ["start"] = 1024, ["length"] = 0 },
        new("brat", "BocaRAM/AT", BocaRamAT) { ["size"] = 512, ["start"] = 0, ["length"] = 0 },
        new("ev159", "Everex EV-159 RAM 3000 Deluxe", EverexEV159) { ["size"] = 512, ["start"] = 0, ["length"] = 0, ["ems"] = 0 },
        new("ev165a", "Everex Maxi Magic EV-165A", EverexEV165A) { ["size"] = 256, ["start"] = 64, ["length"] = 0, ["ems"] = 0 },
        new("ev158a", "Everex EV-158A", EverexEV158A) { ["size"] = 2048, ["conv_start"] = -1, ["ext_start"] = 1024, ["ext_size"] = 0, ["base"] = 0x258 },
        new("ev178", "Everex EV-178", EverexEV178) { ["size"] = 2048, ["conv_start"] = -1, ["ext_start"] = 1024, ["ext_size"] = 0 },
        new("ibm_xma_isa_2mb", "IBM 2MB Expanded Memory Adapter (XMA)", IbmXma),

        // ---- Intel Above Boards, set up with switches
        new("iabpc", "Intel Above Board/PC", AboveBoard.PC) { ["size"] = 2048, ["conv_start"] = 640 },
        new("iabpspc", "Intel Above Board PS/PC", AboveBoard.PC) { ["size"] = 1536, ["conv_start"] = 640 },
        new("iabat", "Intel Above Board/AT", AboveBoard.AT) { ["size"] = 2048, ["conv_start"] = 0, ["ext_start"] = 1024, ["ext_size"] = 0 },
        new("iabpsat", "Intel Above Board PS/AT", AboveBoard.AT) { ["size"] = 1536, ["conv_start"] = 0, ["ext_start"] = 1024, ["ext_size"] = 0 },

        // ---- Intel Above Boards, set up by software. We can read the result from the nvr file.
        new("iab286", "Intel Above Board 286 / PS/286", AboveBoard.Model286)
            { HasNvr = true, ["size"] = 2048, ["width"] = 16, ["conv"] = 0, ["ext_start"] = 0, ["ext_size"] = 512 },
        new("iabplus", "Intel Above Board Plus / Plus I/O", AboveBoard.Plus)
            { HasNvr = true, ["size"] = 2048, ["width"] = 16, ["conv"] = 0, ["ext_start"] = 0, ["ext_size"] = 512, ["revision"] = 2 },
        new("iabplus8", "Intel Above Board Plus 8 / Plus 8 I/O", AboveBoard.Plus8)
            { HasNvr = true, ["size"] = 8192, ["width"] = 16, ["conv"] = 0, ["ext_start"] = 0, ["ext_size"] = 512, ["piggyback"] = 0 },
        new("iabmmc", "Intel Matched Memory Classic", AboveBoard.Classic)
            { HasNvr = true, ["size"] = 8192, ["width"] = 16, ["conv"] = 0, ["ext_start"] = 0, ["ext_size"] = 512 },

        // ---- AST card set up by software. Like above, but the nvr file has the board number instead of the slot number.
        new("a6pak286", "AST SixPak 286 (memory)", SixPak286.Layout)
            { HasNvr = true, NvrNumberSetting = "board", ["size"] = 2048, ["board"] = 1 },

        // ---- Controlled by software running on the machine, and nothing is stored that tells what it's used for
        new("ec1834_mem", "Robotron EC 1834 Second Memory Expansion (K3575.10)", (s, mem) => mem.AddSoftwareConfigured(384)),
    }.ToDictionary(c => c.Id);

    public static IReadOnlyCollection<IsaMemCard> All => _cards.Values;

    /// <returns>Null if we don't know the card</returns>
    public static IsaMemCard Find(string id) => _cards.GetValueOrDefault(id);

    #region Layouts

    /// <summary>
    /// One block of memory
    /// </summary>
    private static void Linear(IsaCardSettings s, IsaCardMemory mem)
    {
        mem.AddRam(s["start"], s["size"]);
    }

    /// <summary>
    /// One block of memory, that can also be placed in upper memory
    /// </summary>
    private static void GenericXT(IsaCardSettings s, IsaCardMemory mem)
    {
        int start = s["start"];

        if (start >= 640 && start < 1024)
        {
            int top = s["uma_to_rom"] != 0 ? 1024 : 960;
            mem.AddUpperRam(start, Math.Min(s["size"], top - start));
        }
        else
            mem.AddRam(start, s["size"]);
    }

    /// <summary>
    /// The first 128KB is always at 512KB, the rest is extended memory.
    /// </summary>
    private static void IbmAT640(IsaCardSettings s, IsaCardMemory mem)
    {
        mem.AddRam(512, 128);
        mem.AddRam(s["start"], 512);
    }

    /// <summary>
    /// One block of memory, that stays below 15.5MB
    /// </summary>
    private static void IbmAT2MB(IsaCardSettings s, IsaCardMemory mem)
    {
        mem.AddRam(s["start"], Math.Min(s["size"], 15872 - s["start"]));
    }

    /// <summary>
    /// Fills up base memory first, with "basemem" being what the motherboard has. The rest is extended memory.
    /// </summary>
    private static void IbmAT(IsaCardSettings s, IsaCardMemory mem)
    {
        int start = s["start"];
        int size = Math.Min(s["size"], 15872 - start);
        int low = Math.Min(640 - s["basemem"], size);

        mem.AddRam(s["basemem"], low);
        mem.AddRam(start, size - low);
    }

    private static void TwoUpperBlocks(IsaCardSettings s, IsaCardMemory mem)
    {
        var (start1, end1) = get_block("umb1");
        var (start2, end2) = get_block("umb2");

        //If they overlap, the second block is cut short. A block with no size is disabled.
        if (start1 < end1 && start2 < end1 && start1 < end2)
        {
            if (start2 >= start1)
                start2 = end1;
            else
                end2 = start1;
        }

        mem.AddUpperRam(start1, end1 - start1);
        mem.AddUpperRam(start2, end2 - start2);

        //Moves the block into upper memory, and rounds down to 4KB
        (int start, int end) get_block(string name)
        {
            int start = Math.Max(s[name + "_start"] & ~3, 640);
            int size = s[name + "_size"] & ~3;
            return (start, Math.Max(start, Math.Min(start + size, 1024)));
        }
    }

    /// <summary>
    /// Disabled unless it has been given an I/O address
    /// </summary>
    private static void Ems5150(IsaCardSettings s, IsaCardMemory mem)
    {
        if (s.GetHex("base") != 0)
            mem.AddEms(s["size"]);
    }

    /// <summary>
    /// "length" is how much to use for base memory. The rest is EMS.
    /// </summary>
    private static void RampageXT(IsaCardSettings s, IsaCardMemory mem)
    {
        int start = s["start"];
        int length = start < 640 ? Math.Min(s["length"], 640 - start) : 0;

        mem.AddEms(s["size"] - AddLength(s, mem, length));
    }

    /// <summary>
    /// "length" is how much to use for base or extended memory. The rest is EMS.
    /// </summary>
    private static void RampageAT(IsaCardSettings s, IsaCardMemory mem)
    {
        int start = s["start"];
        bool use_length = start < 640 || start >= 1024 && start < 15360;

        mem.AddEms(s["size"] - AddLength(s, mem, use_length ? s["length"] : 0));
    }

    /// <summary>
    /// "length" is how much to use for either base or extended memory, but never both. The rest is EMS.
    /// </summary>
    private static void BocaRamAT(IsaCardSettings s, IsaCardMemory mem)
    {
        int start = s["start"];
        int length = 0;

        if (start < 640)
            length = Math.Min(s["length"], 640 - start);
        else if (start >= 1024 && start < 14336)
            length = s["length"];

        mem.AddEms(s["size"] - AddLength(s, mem, length));
    }

    /// <summary>
    /// "length" is how much to use for base and extended memory. The rest is EMS, if enabled.
    /// </summary>
    /// <remarks>640 is a special start address, where 128KB goes to base memory and the rest to 1536KB</remarks>
    private static void EverexEV159(IsaCardSettings s, IsaCardMemory mem)
    {
        int start = s["start"];
        int length = start > 0 ? Math.Min(s["length"], s["size"]) : 0;

        if (start == 640)
        {
            int low = Math.Min(128, length);
            mem.AddRam(512, low);
            mem.AddRam(1536, length - low);
        }
        else if (start < 640)
        {
            //Unlike other cards, nothing is lost to the hole between 640KB and 1024KB
            int low = Math.Min(640 - start, length);
            mem.AddRam(start, low);
            mem.AddRam(1024, length - low);
        }
        else
            mem.AddRam(start, length);

        if (s["ems"] != 0)
            mem.AddEms(s["size"] - length, 3072);
    }

    /// <summary>
    /// "length" is how much to use for base memory, but only if start is 256KB or more. The rest is EMS, if enabled.
    /// </summary>
    private static void EverexEV165A(IsaCardSettings s, IsaCardMemory mem)
    {
        int start = s["start"];
        int used = AddLength(s, mem, start >= 256 && start < 640 ? s["length"] : 0);

        if (s["ems"] != 0)
            mem.AddEms(s["size"] - used);
    }

    private static void EverexEV158A(IsaCardSettings s, IsaCardMemory mem)
    {
        int left = AddEverexRam(s, mem, s["size"], int.MaxValue);

        //Every 2MB of EMS needs an I/O address, starting with "base" and continuing with the next on this list.
        int[] ports = { 0x208, 0x218, 0x258, 0x268, 0x2a8, 0x2b8, 0x2e8 };
        int first = Math.Max(0, Array.IndexOf(ports, s.GetHex("base")));

        mem.AddEms(left, Math.Min(4, ports.Length - first) * 2048);
    }

    private static void EverexEV178(IsaCardSettings s, IsaCardMemory mem)
    {
        int size = Math.Min(s["size"], 8192);

        mem.AddEms(AddEverexRam(s, mem, size, 16384), size);
    }

    /// <summary>
    /// Base memory from "conv_start" and up to 640KB (-1 is disabled), then "ext_size" extended memory from "ext_start".
    /// </summary>
    /// <returns>How much memory is left on the card</returns>
    private static int AddEverexRam(IsaCardSettings s, IsaCardMemory mem, int size, int max_address)
    {
        int conv_start = s["conv_start"];
        int low = conv_start >= 0 && conv_start < 640 ? Math.Min(640 - conv_start, size) : 0;
        int high = mem.Is286 ? Math.Min(s["ext_size"], size - low) : 0;
        high = Math.Min(high, Math.Max(0, max_address - s["ext_start"]));

        //When there's too little memory it's placed right below 640KB
        if (low > 0)
            mem.AddRam(640 - low, low, true);
        mem.AddRam(s["ext_start"], high);

        return size - low - high;
    }

    /// <summary>
    /// Fills base memory from 256KB, and is meant for motherboards with 256KB. The rest is EMS (with the right driver).
    /// </summary>
    private static void IbmXma(IsaCardSettings s, IsaCardMemory mem)
    {
        mem.AddRam(256, 384);
        mem.AddEms(2048 - 384);
    }

    /// <summary>
    /// Adds the memory set aside by "length"
    /// </summary>
    /// <returns>How much of the card's memory this used</returns>
    private static int AddLength(IsaCardSettings s, IsaCardMemory mem, int length)
    {
        //A start address of 0 means that this is disabled
        if (s["start"] <= 0)
            return 0;

        length = Math.Min(length, s["size"]);
        mem.AddRam(s["start"], length);
        return length;
    }

    #endregion
}
