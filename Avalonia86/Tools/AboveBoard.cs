using System;

namespace Avalonia86.Tools;

/// <summary>
/// Layouts for the Intel Above Board family (isamem_iab.c and iab_core.h in 86Box)
/// </summary>
/// <remarks>
/// The early boards are set up with switches, meaning 86Box.cfg has all the settings.
///
/// The later boards are set up by running Intel's SETBOARD on the machine, which stores the settings in an EEPROM on
/// the board. 86Box keeps this in a nvr file. The settings in 86Box.cfg is only what the EEPROM starts out with, and
/// are ignored once there is a nvr file.
///
/// On all boards, memory that isn't used for anything else is EMS.
/// </remarks>
internal static class AboveBoard
{
    /// <summary>
    /// Above Board/PC and PS/PC. Can only fill in base memory.
    /// </summary>
    public static void PC(IsaCardSettings s, IsaCardMemory mem)
    {
        int size = Math.Min(s["size"], 2048);
        int start = s["conv_start"];

        //86Box turns the board off if it's set up wrong
        bool valid = start == 0 || start >= 256 && start <= 640 && start % 64 == 0;
        int low = start > 0 ? 640 - start : 0;
        if (!valid || low > size)
            return;

        mem.AddRam(start, low);
        mem.AddEms(size - low);
    }

    /// <summary>
    /// Above Board/AT and PS/AT
    /// </summary>
    public static void AT(IsaCardSettings s, IsaCardMemory mem)
    {
        const int MAX_ADDRESS = 7680;

        int size = Math.Min(s["size"], 4096);
        int start = s["conv_start"];
        int ext_start = s["ext_start"];
        int ext_size = s["ext_size"];

        //86Box turns the board off if it's set up wrong
        bool valid = start is 0 or 512;
        if (ext_size != 0)
            valid &= ext_start >= 1024 && ext_start % 512 == 0 && ext_size % 512 == 0 && ext_start + ext_size <= MAX_ADDRESS;
        int low = start > 0 ? 640 - start : 0;
        if (!valid || low + ext_size > size)
            return;

        mem.AddRam(start, low);
        mem.AddRam(ext_start, ext_size);
        mem.AddEms(size - low - ext_size, size);
    }

    /// <summary>
    /// Above Board 286 and PS/286
    /// </summary>
    public static void Model286(IsaCardSettings s, IsaCardMemory mem) => FromEeprom(s, mem, 8192, false, false);

    /// <summary>
    /// Above Board Plus and Plus I/O
    /// </summary>
    public static void Plus(IsaCardSettings s, IsaCardMemory mem) => FromEeprom(s, mem, 8192, true, s["revision"] == 2);

    /// <summary>
    /// Above Board Plus 8 and Plus 8 I/O
    /// </summary>
    public static void Plus8(IsaCardSettings s, IsaCardMemory mem) => FromEeprom(s, mem, s["piggyback"] != 0 ? 14336 : 8192, true, true);

    /// <summary>
    /// Matched Memory Classic
    /// </summary>
    public static void Classic(IsaCardSettings s, IsaCardMemory mem) => FromEeprom(s, mem, 8192, true, true);

    /// <param name="is_plus">If this is a Plus, or one of the later boards</param>
    /// <param name="fine">If extended memory is set in steps of 128KB, instead of 512KB</param>
    private static void FromEeprom(IsaCardSettings s, IsaCardMemory mem, int max_size, bool is_plus, bool fine)
    {
        int size = Math.Min(s["size"], max_size);
        var eeprom = Eeprom.Load(s.Nvr) ?? Eeprom.Create(s, fine);

        var (low_start, low_end) = eeprom.BaseMemory;
        int low = low_end - low_start;

        if (is_plus)
        {
            //What goes below 512KB is taken from 256KB and up on the board, so small boards can't fill all of it.
            mem.AddRam(low_start, Math.Min(low_end, Math.Min(size, 512)) - low_start);
            if (low_end == 640)
                mem.AddRam(512, 128);
        }
        else if (low <= size)
            mem.AddRam(low_start, low);
        else
            low = 0;

        //Boards set to 8-bit don't have extended memory
        int high = 0;
        if (s["width"] == 16)
        {
            var (ext_start, ext_end) = eeprom.GetExtendedMemory(fine);

            if (ext_start >= 1024 && ext_end > ext_start && ext_end - ext_start <= size)
            {
                high = ext_end - ext_start;
                mem.AddRam(ext_start, high);
            }
        }

        mem.AddEms(size - low - high, size);
    }

    /// <summary>
    /// The settings stored on the board
    /// </summary>
    /// <remarks>
    /// There are 64 words of 16 bits, but only three matters to us:
    ///  Word 1: Bits 15-14 is base memory. Bits 9-5 and 4-0 is the first and last 512KB block of extended memory.
    ///  Word 3: Bits 14-13 and 12-11 is the first and last 128KB block, inside the 512KB blocks above.
    ///  Word 6: Word 3 is only used when bit 0 is zero.
    /// </remarks>
    private readonly record struct Eeprom(int Word1, int Word3, int Word6)
    {
        private const int FILE_SIZE = 128;

        /// <returns>Null if there's nothing stored, in which case 86Box makes a new one.</returns>
        public static Eeprom? Load(byte[] nvr)
        {
            if (nvr == null || nvr.Length < FILE_SIZE)
                return null;

            //The last word tells if the board has been programmed
            bool is_programmed = word(0x3f) >> 8 == 0xaa;
            if (!is_programmed && word(0) == 0)
                return null;

            return new Eeprom(word(1), word(3), word(6));

            int word(int nr) => nvr[nr * 2] | nvr[nr * 2 + 1] << 8;
        }

        /// <summary>
        /// Creates what the board starts out with
        /// </summary>
        public static Eeprom Create(IsaCardSettings s, bool fine)
        {
            int word1 = (s["conv"] & 3) << 14;
            int word3 = 0;

            int start = s["ext_start"];
            int end = start + s["ext_size"];

            if (start >= 1024 && end > start)
            {
                if (!fine)
                    end = (end + 511) / 512 * 512;
                int last = end - 128;

                word1 |= (start / 512 & 0x1f) << 5 | last / 512 & 0x1f;
                word3 = (start % 512 / 128) << 13 | (last % 512 / 128) << 11;
            }

            return new Eeprom(word1, word3, fine ? 0 : 1);
        }

        public (int Start, int End) BaseMemory => (Word1 >> 14) switch
        {
            1 => (256, 640),
            2 => (256, 512),
            3 => (512, 640),
            _ => (0, 0)
        };

        /// <returns>Zero if there's none</returns>
        public (int Start, int End) GetExtendedMemory(bool fine)
        {
            int first = Word1 >> 5 & 0x1f;
            int last = Word1 & 0x1f;

            if (first == 0 || last == 0)
                return (0, 0);

            if (fine && (Word6 & 1) == 0)
                return (first * 512 + (Word3 >> 13 & 3) * 128, last * 512 + ((Word3 >> 11 & 3) + 1) * 128);

            return (first * 512, (last + 1) * 512);
        }
    }
}
