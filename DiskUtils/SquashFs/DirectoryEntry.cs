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
    internal sealed class DirectoryEntry
    {
        private readonly InodeType _type;

        public DirectoryEntry(string name, InodeType type, MetadataRef inodeReference)
        {
            Name = name;
            _type = type;
            InodeReference = inodeReference;
        }

        public string Name { get; }

        public MetadataRef InodeReference { get; }

        public bool IsDirectory
        {
            get { return _type == InodeType.Directory || _type == InodeType.ExtendedDirectory; }
        }

        public bool IsFile
        {
            get { return _type == InodeType.File || _type == InodeType.ExtendedFile; }
        }

        public bool IsSymlink
        {
            get { return _type == InodeType.Symlink || _type == InodeType.ExtendedSymlink; }
        }
    }
}
