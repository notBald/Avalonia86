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

using System.Text;
using DiscUtils.Streams;

namespace DiscUtils.SquashFs
{
    /// <summary>
    /// Reads metadata, which is stored as a series of compressed blocks.
    /// </summary>
    internal sealed class MetablockReader
    {
        private readonly Func<long, Metablock> _readMetaBlock;
        private readonly long _start;

        private long _currentBlockStart;
        private int _currentOffset;

        /// <param name="readMetaBlock">Function that reads the block at the given position</param>
        /// <param name="start">Position of the first block</param>
        public MetablockReader(Func<long, Metablock> readMetaBlock, long start)
        {
            _readMetaBlock = readMetaBlock;
            _start = start;
        }

        public void SetPosition(MetadataRef position)
        {
            SetPosition(position.Block, position.Offset);
        }

        public void SetPosition(long blockStart, int blockOffset)
        {
            if (blockOffset < 0 || blockOffset >= SquashFileSystemReader.MetadataBufferSize)
            {
                throw new IOException("Invalid SquashFS filesystem - bad metadata offset");
            }

            _currentBlockStart = blockStart;
            _currentOffset = blockOffset;
        }

        public void Skip(int count)
        {
            Read(null, count);
        }

        public ushort ReadUShort()
        {
            return EndianUtilities.ToUInt16LittleEndian(ReadBytes(2), 0);
        }

        public uint ReadUInt()
        {
            return EndianUtilities.ToUInt32LittleEndian(ReadBytes(4), 0);
        }

        public long ReadLong()
        {
            return EndianUtilities.ToInt64LittleEndian(ReadBytes(8), 0);
        }

        public string ReadString(int length)
        {
            return Encoding.UTF8.GetString(ReadBytes(length));
        }

        private byte[] ReadBytes(int count)
        {
            byte[] buffer = new byte[count];
            Read(buffer, count);
            return buffer;
        }

        /// <param name="buffer">Where to put the data. Null for skipping past it.</param>
        /// <param name="count">Number of bytes to read</param>
        private void Read(byte[]? buffer, int count)
        {
            Metablock block = _readMetaBlock(_start + _currentBlockStart);

            int totalRead = 0;
            while (totalRead < count)
            {
                if (_currentOffset >= block.Available)
                {
                    // Every block but the last is full, so running dry mid block means that something is wrong.
                    if (block.Available < SquashFileSystemReader.MetadataBufferSize)
                    {
                        throw new EndOfStreamException("Unexpected end of SquashFS metadata");
                    }

                    _currentOffset -= block.Available;
                    block = _readMetaBlock(block.NextBlockStart);
                    _currentBlockStart = block.Position - _start;
                    continue;
                }

                int toRead = Math.Min(count - totalRead, block.Available - _currentOffset);
                if (buffer != null)
                {
                    Array.Copy(block.Data, _currentOffset, buffer, totalRead, toRead);
                }

                totalRead += toRead;
                _currentOffset += toRead;
            }
        }
    }
}
