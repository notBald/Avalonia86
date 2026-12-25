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
    /// <summary>
    /// The content of a file. Consists of zero or more blocks, with the remainder stored in
    /// a "fragment" that is shared with other files.
    /// </summary>
    internal sealed class FileContentStream : Stream
    {
        private readonly SquashFileSystemReader _fileSystem;
        private readonly RegularInode _inode;
        private long _position;

        public FileContentStream(SquashFileSystemReader fileSystem, RegularInode inode)
        {
            _fileSystem = fileSystem;
            _inode = inode;
        }

        public override bool CanRead => true;

        public override bool CanSeek => true;

        public override bool CanWrite => false;

        public override long Length => _inode.FileSize;

        public override long Position
        {
            get => _position;
            set
            {
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _position = value;
            }
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            ValidateBufferArguments(buffer, offset, count);

            // Reads from one block at a time. Callers must be prepared to get less than they asked for.
            int blockSize = _fileSystem.BlockSize;
            int blockOffset = (int)(_position % blockSize);
            int toRead = (int)Math.Min(Math.Min(count, blockSize - blockOffset), _inode.FileSize - _position);
            if (toRead <= 0)
            {
                return 0;
            }

            long blockIndex = _position / blockSize;
            int[] blockLengths = _inode.BlockLengths;
            Block block;

            if (blockIndex >= blockLengths.Length)
            {
                block = _fileSystem.ReadFragment(_inode.FragmentKey);
                blockOffset += (int)_inode.FragmentOffset;
            }
            else if ((blockLengths[blockIndex] & 0x00FFFFFF) == 0)
            {
                // Blocks containing nothing but zeros aren't stored on the disk
                Array.Clear(buffer, offset, toRead);
                _position += toRead;
                return toRead;
            }
            else
            {
                long blockDiskStart = _inode.StartBlock;
                for (int i = 0; i < blockIndex; ++i)
                {
                    blockDiskStart += blockLengths[i] & 0x00FFFFFF;
                }

                block = _fileSystem.ReadBlock(blockDiskStart, blockLengths[blockIndex]);
            }

            if (blockOffset < 0 || block.Available - blockOffset < toRead)
            {
                throw new IOException("Invalid SquashFS filesystem - data block is too short");
            }

            Array.Copy(block.Data, blockOffset, buffer, offset, toRead);
            _position += toRead;
            return toRead;
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => _position + offset,
                SeekOrigin.End => Length + offset,
                _ => throw new ArgumentException("Invalid seek origin", nameof(origin)),
            };

            return _position;
        }

        public override void Flush() { }

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
