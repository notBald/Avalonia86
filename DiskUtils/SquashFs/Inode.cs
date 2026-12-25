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
    /// Information about a file or directory. The other types aren't needed for getting at the files,
    /// and symlinks are handled by SquashFileSystemReader.
    /// </summary>
    /// <remarks>
    /// The "extended" types have wider fields, along with fields needed for extended attributes and such.
    /// They're used when the basic types won't do, so they can show up anywhere, including the root.
    /// </remarks>
    internal abstract class Inode
    {
        /// <summary>
        /// Size of the fields all types have in common: Type (2 bytes), permissions (2), user (2), group (2),
        /// modification time (4) and inode number (4)
        /// </summary>
        public const int HeaderSize = 16;

        public long FileSize { get; protected set; }

        public static Inode Read(MetablockReader reader, SuperBlock superBlock)
        {
            InodeType type = (InodeType)reader.ReadUShort();
            reader.Skip(HeaderSize - 2);

            switch (type)
            {
                case InodeType.Directory:
                case InodeType.ExtendedDirectory:
                    return new DirectoryInode(reader, type == InodeType.ExtendedDirectory);
                case InodeType.File:
                case InodeType.ExtendedFile:
                    return new RegularInode(reader, type == InodeType.ExtendedFile, superBlock);
                default:
                    throw new IOException("Invalid SquashFS filesystem - unexpected inode type: " + type);
            }
        }
    }
}
