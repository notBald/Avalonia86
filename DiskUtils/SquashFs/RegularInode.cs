//
// Copyright (c) 2008-2011, Kenneth Bell
//
// Permission is hereby granted, free of charge, to any person obtaining a
// copy of this software and associated documentation files (the "Software"),
// to deal in the Software without restriction, including without limitation
// the rights to use, copy, modify, merge, publish, distribute, sublicense,
// and/or sell copies of the Software, and to permit persons to whom the
// Software is furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
// FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
// DEALINGS IN THE SOFTWARE.
//

namespace DiscUtils.SquashFs
{
    internal sealed class RegularInode : Inode
    {
        private const uint NoFragment = 0xFFFFFFFF;

        /// <summary>
        /// Position of the first block. The others follow.
        /// </summary>
        public long StartBlock { get; }

        /// <summary>
        /// Index into the fragment table
        /// </summary>
        public uint FragmentKey { get; }

        /// <summary>
        /// Offset into the uncompressed fragment
        /// </summary>
        public uint FragmentOffset { get; }

        /// <summary>
        /// The size each block has on the disk. Bit 24 is set for uncompressed blocks.
        /// </summary>
        public int[] BlockLengths { get; }

        public RegularInode(MetablockReader reader, bool extended, SuperBlock superBlock)
        {
            if (!extended)
            {
                StartBlock = reader.ReadUInt();
                FragmentKey = reader.ReadUInt();
                FragmentOffset = reader.ReadUInt();
                FileSize = reader.ReadUInt();
            }
            else
            {
                StartBlock = reader.ReadLong();
                FileSize = reader.ReadLong();
                reader.Skip(8 + 4); // Number of bytes in omitted blocks, number of links
                FragmentKey = reader.ReadUInt();
                FragmentOffset = reader.ReadUInt();
                reader.Skip(4); // Index into the extended attributes table
            }

            long numBlocks = FileSize / superBlock.BlockSize;
            if (FileSize % superBlock.BlockSize != 0 && FragmentKey == NoFragment)
            {
                ++numBlocks;
            }

            // Each block takes up four bytes in the inode table.
            if (numBlocks < 0 || numBlocks > int.MaxValue / 4)
            {
                throw new IOException("Invalid SquashFS filesystem - bad file size");
            }

            // Not trusting the size enough to allocate the array up front.
            var lengths = new List<int>();
            for (long i = 0; i < numBlocks; ++i)
            {
                lengths.Add((int)reader.ReadUInt());
            }

            BlockLengths = lengths.ToArray();
        }
    }
}
