using System;

namespace Avalonia86.Tools;

/// <summary>
/// Layout for the AST SixPak 286 (isamem_sixpak286.c in 86Box)
/// </summary>
/// <remarks>
/// This card is set up by running AST's SMART6 on the machine. Until that has been done it does nothing at all.
///
/// The settings are stored on the card, which 86Box keeps in a nvr file. The file has a list of records, where each
/// is an address of 2 bytes (high byte first) followed by 16 bytes of data. We need the record at address 0677h.
/// </remarks>
internal static class SixPak286
{
    private const int RECORD_ADDRESS = 0x0677, RECORD_SIZE = 18, MAX_RECORDS = 16;

    //The memory is split in two halves, each with its own I/O address
    private const int HALF_SIZE = 2048;

    public static void Layout(IsaCardSettings s, IsaCardMemory mem)
    {
        int size = s["size"];
        int linear = 0;
        bool first_enabled = false, second_enabled = false;

        if (ReadSettings(s.Nvr) is ulong bits)
        {
            first_enabled = IsPort(field(10, 4));
            second_enabled = field(5, 1) == 1 && size > HALF_SIZE && IsPort(field(6, 4));

            bool has_linear = field(29, 1) == 0;
            if (has_linear)
            {
                //All sizes and addresses are in steps of 128KB
                int start = Reverse(field(30, 6), 6) * 128;
                linear = (Reverse(field(18, 4), 4) + 1) * 128;

                //The second half can only be used when all of the first half is.
                bool has_second = field(22, 7) != 0x7f;
                if (has_second && linear == HALF_SIZE && second_enabled)
                    linear += (Reverse(field(14, 4), 4) + 1) * 128;

                linear = Math.Min(linear, size);
                AddLinear(mem, start, linear);
            }

            int field(int position, int length) => (int)(bits >> position) & (1 << length) - 1;
        }

        //What's left is EMS, but only if that half of the memory has an I/O address
        int first_size = Math.Min(size, HALF_SIZE);
        int first_left = Math.Max(0, first_size - linear);
        int second_left = size - linear - first_left;
        mem.AddEms((first_enabled ? first_left : 0) + (second_enabled ? second_left : 0), size);

        if (linear == 0 && !first_enabled && !second_enabled)
            mem.AddSoftwareConfigured(size);
    }

    /// <summary>
    /// Adds base memory from the start address and up to 640KB. The rest is extended memory.
    /// </summary>
    private static void AddLinear(IsaCardMemory mem, int start, int size)
    {
        if (start < 640)
        {
            int low = Math.Min(640 - start, size);
            mem.AddRam(start, low, true);
            mem.AddRam(1024, size - low);
        }
        else
        {
            //The start address does not count the hole between 640KB and 1024KB
            mem.AddRam(start + 384, size);
        }
    }

    /// <summary>
    /// Finds the settings, which are 36 bits spread over byte 7 to 2, with 6 in each.
    /// </summary>
    /// <remarks>
    /// Position and length of the bits we need. Sizes and addresses are stored with the bits in reverse order.
    ///   5, 1: The second half has an I/O address
    ///   6, 4: I/O address of the second half
    ///  10, 4: I/O address of the first half
    ///  14, 4: Size of the linear (base and extended) memory in the second half
    ///  18, 4: Size of the linear memory in the first half
    ///  22, 7: Start of linear memory in the second half. All bits are set if there is none, otherwise it always follows the first half.
    ///  29, 1: Set if there is no linear memory
    ///  30, 6: Start of linear memory
    /// </remarks>
    /// <returns>Null if the card hasn't been set up</returns>
    private static ulong? ReadSettings(byte[] nvr)
    {
        if (nvr == null)
            return null;

        for (int nr = 0; nr < MAX_RECORDS && (nr + 1) * RECORD_SIZE <= nvr.Length; nr++)
        {
            var record = nvr.AsSpan(nr * RECORD_SIZE, RECORD_SIZE);
            if ((record[0] << 8 | record[1]) != RECORD_ADDRESS)
                continue;

            var data = record.Slice(2);

            //The card ignores the settings without this tag
            if (data[8] != 0x06 || data[9] != 0x77)
                return null;

            ulong bits = 0;
            for (int c = 0; c < 6; c++)
                bits |= (ulong)(data[7 - c] & 0x3f) << c * 6;
            return bits;
        }

        return null;
    }

    /// <summary>
    /// If this is one of the I/O addresses the card supports: 208h, 218h, 258h, 268h, 2A8h, 2B8h and 2E8h
    /// </summary>
    /// <param name="code">The middle digit of the address, with the bits in reverse order</param>
    private static bool IsPort(int code) => Reverse(code, 4) is 0x0 or 0x1 or 0x5 or 0x6 or 0xa or 0xb or 0xe;

    private static int Reverse(int value, int length)
    {
        int result = 0;
        for (int c = 0; c < length; c++)
            result |= (value >> c & 1) << length - 1 - c;
        return result;
    }
}
