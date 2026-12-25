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

namespace DiscUtils.Streams
{
    /// <summary>
    /// Keeps the most recently used blocks in memory.
    /// </summary>
    public class BlockCache<T>
        where T : Block, new()
    {
        private readonly Dictionary<long, T> _blocks = new();
        private readonly LinkedList<T> _lru = new();
        private readonly int _blockSize;
        private readonly int _totalBlocks;

        public BlockCache(int blockSize, int blockCount)
        {
            _blockSize = blockSize;
            _totalBlocks = blockCount;
        }

        /// <summary>
        /// Gets the block for a position.
        /// </summary>
        /// <returns>
        /// If the block isn't in the cache, Available will be -1. It's then up to the caller to fill it with data.
        /// </returns>
        public T GetBlock(long position)
        {
            if (_blocks.TryGetValue(position, out T? block))
            {
                _lru.Remove(block);
                _lru.AddFirst(block);
                return block;
            }

            if (_blocks.Count < _totalBlocks)
            {
                block = new T { Data = new byte[_blockSize] };
            }
            else
            {
                // Reuses the oldest block
                block = _lru.Last!.Value;
                _lru.RemoveLast();
                _blocks.Remove(block.Position);
            }

            block.Position = position;
            block.Available = -1;

            _blocks[position] = block;
            _lru.AddFirst(block);

            return block;
        }
    }
}
