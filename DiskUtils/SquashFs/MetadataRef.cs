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
    /// <summary>
    /// Position of something in a metadata table
    /// </summary>
    internal readonly struct MetadataRef
    {
        public MetadataRef(long value)
        {
            Block = (value >> 16) & 0xFFFFFFFFFFFF;
            Offset = (int)(value & 0xFFFF);
        }

        public MetadataRef(long block, int offset)
        {
            Block = block;
            Offset = offset;
        }

        /// <summary>
        /// Position of the compressed block, relative to the start of the table
        /// </summary>
        public long Block { get; }

        /// <summary>
        /// Offset into the uncompressed block
        /// </summary>
        public int Offset { get; }
    }
}
