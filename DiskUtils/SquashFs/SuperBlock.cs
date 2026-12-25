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

using DiscUtils.Streams;

namespace DiscUtils.SquashFs
{
    internal sealed class SuperBlock
    {
        public const uint SquashFsMagic = 0x73717368;
        public const int Size = 96;

        public readonly uint Magic;
        public readonly uint BlockSize;
        public readonly uint FragmentsCount;
        public readonly ushort Compression;
        public readonly ushort BlockSizeLog2;
        public readonly ushort MajorVersion;
        public readonly ushort MinorVersion;
        public readonly MetadataRef RootInode;
        public readonly long InodeTableStart;
        public readonly long DirectoryTableStart;
        public readonly long FragmentTableStart;

        public SuperBlock(byte[] buffer)
        {
            Magic = EndianUtilities.ToUInt32LittleEndian(buffer, 0);
            // 4: Number of inodes (4 bytes)
            // 8: Creation time (4 bytes)
            BlockSize = EndianUtilities.ToUInt32LittleEndian(buffer, 12);
            FragmentsCount = EndianUtilities.ToUInt32LittleEndian(buffer, 16);
            Compression = EndianUtilities.ToUInt16LittleEndian(buffer, 20);
            BlockSizeLog2 = EndianUtilities.ToUInt16LittleEndian(buffer, 22);
            // 24: Flags (2 bytes)
            // 26: Number of user and group ids (2 bytes)
            MajorVersion = EndianUtilities.ToUInt16LittleEndian(buffer, 28);
            MinorVersion = EndianUtilities.ToUInt16LittleEndian(buffer, 30);
            RootInode = new MetadataRef(EndianUtilities.ToInt64LittleEndian(buffer, 32));
            // 40: Size of the file system (8 bytes)
            // 48: Start of the user and group id table (8 bytes)
            // 56: Start of the extended attributes table (8 bytes)
            InodeTableStart = EndianUtilities.ToInt64LittleEndian(buffer, 64);
            DirectoryTableStart = EndianUtilities.ToInt64LittleEndian(buffer, 72);
            FragmentTableStart = EndianUtilities.ToInt64LittleEndian(buffer, 80);
            // 88: Start of the export table (8 bytes)
        }

        /// <summary>
        /// Whether this looks like a real superblock, and not just bytes that happen to equal the magic number.
        /// </summary>
        public bool IsValid
        {
            get
            {
                return Magic == SquashFsMagic && MajorVersion == 4 && Compression >= 1 && Compression <= 6
                    && BlockSizeLog2 >= 12 && BlockSizeLog2 <= 20 && BlockSize == 1u << BlockSizeLog2;
            }
        }
    }
}
