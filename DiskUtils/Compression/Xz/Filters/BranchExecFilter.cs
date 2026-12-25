/*
 * BranchExecFilter.cs -- Converters for executable
 * <Contribution by Louis-Michel Bergeron, on behalf of aDolus Technolog Inc., 2022>
 * @TODO Encoding
 */

using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace SharpCompress.Compressors.Filters;

internal static class BranchExecFilter
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool X86TestByte(byte b) => b == 0x00 || b == 0xFF;

    //Replaced X86Converter with bcj_x86() - https://github.com/torvalds/linux/blob/master/lib/xz/xz_dec_bcj.c
    //This was to fix an issue decoding a Test zip made with WinZip (that 7zip was also able to read).
    //The previous version of the code would corrupt 2 bytes in the Test.exe at 0x6CF9 (3D6D - should be 4000) - Test zip: WinZip27.Xz.zipx
    public static void X86Converter(Span<byte> buf, uint ip, ref uint state)
    {
        var mask_to_allowed_status = new[] { true, true, true, false, true, false, false, false };

        var mask_to_bit_num = new byte[] { 0, 1, 2, 2, 3, 3, 3, 3 };

        int i;
        var prev_pos = -1;
        var prev_mask = state & 7;
        uint src;
        uint dest;
        uint j;
        byte b;
        var pos = ip;

        var size = (uint)buf.Length;

        if (size <= 4)
            return;

        size -= 4;
        for (i = 0; i < size; ++i)
        {
            if ((buf[i] & 0xFE) != 0xE8)
                continue;

            prev_pos = i - prev_pos;
            if (prev_pos > 3)
            {
                prev_mask = 0;
            }
            else
            {
                prev_mask = (prev_mask << (prev_pos - 1)) & 7;
                if (prev_mask != 0)
                {
                    b = buf[i + 4 - mask_to_bit_num[prev_mask]];
                    if (!mask_to_allowed_status[prev_mask] || X86TestByte(b))
                    {
                        prev_pos = i;
                        prev_mask = (prev_mask << 1) | 1;
                        continue;
                    }
                }
            }

            prev_pos = i;

            if (X86TestByte(buf[i + 4]))
            {
                src =
                    ((uint)buf[i + 4] << 24)
                    | ((uint)buf[i + 3] << 16)
                    | ((uint)buf[i + 2] << 8)
                    | buf[i + 1];

                while (true)
                {
                    dest = src - (pos + (uint)i + 5);
                    if (prev_mask == 0)
                        break;

                    j = mask_to_bit_num[prev_mask] * 8u;
                    b = (byte)(dest >> (24 - (int)j));
                    if (!X86TestByte(b))
                        break;

                    src = dest ^ ((1u << (32 - (int)j)) - 1u);
                }

                dest &= 0x01FFFFFF;
                dest |= 0 - (dest & 0x01000000);
                buf[i + 1] = (byte)dest;
                buf[i + 2] = (byte)(dest >> 8);
                buf[i + 3] = (byte)(dest >> 16);
                buf[i + 4] = (byte)(dest >> 24);
                i += 4;
            }
            else
            {
                prev_mask = (prev_mask << 1) | 1;
            }
        }
        prev_pos = i - prev_pos;
        prev_mask = prev_pos > 3 ? 0 : prev_mask << (prev_pos - 1);
        state = prev_mask;
        return;
    }

    public static void ARMConverter(Span<byte> data, uint ip)
    {
        int i = 0;
        int size = data.Length;
        size &= ~3;
        ip += 4;

        for (; ; ) // infinite loop
        {
            for (; ; ) // infinite loop
            {
                if (i >= size)
                {
                    return;
                }

                i += 4;
                if (data[i - 1] == 0xEB)
                {
                    break;
                }
            }

            var inst = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(i - 4));
            inst <<= 2;
            inst -= (uint)(ip + i);
            inst >>= 2;
            inst &= 0x00FFFFFF;
            inst |= 0xEB000000;

            BinaryPrimitives.WriteUInt32LittleEndian(data.Slice(i - 4), inst);
        }
    }

    public static void ARMTConverter(Span<byte> data, uint ip)
    {
        int i = 0;
        int size = data.Length;
        size &= ~1;
        var lim = size - 4;

        for (; ; )
        {
            uint b1;
            for (; ; )
            {
                uint b3;
                if (i > lim)
                {
                    return;
                }

                b1 = data[i + 1];
                b3 = data[i + 3];
                i += 2;
                b1 ^= 8;
                if ((b3 & b1) >= 0xF8)
                {
                    break;
                }
            }

            var inst =
                (b1 << 19)
                + (((uint)data[i + 1] & 0x7) << 8)
                + (((uint)data[i - 2] << 11))
                + (data[i]);

            i += 2;

            var cur = ((uint)(ip + i)) >> 1;
            inst -= cur;

            data[i - 4] = (byte)(inst >> 11);
            data[i - 3] = (byte)(0xF0 | ((inst >> 19) & 0x7));
            data[i - 2] = (byte)inst;
            data[i - 1] = (byte)(0xF8 | (inst >> 8));
        }
    }
}
