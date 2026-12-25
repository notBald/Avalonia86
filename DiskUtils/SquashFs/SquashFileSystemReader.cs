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

using System.IO.Compression;
using System.Text;
using DiscUtils.Streams;

namespace DiscUtils.SquashFs
{
    /// <summary>
    /// Implementation of SquashFs file system reader.
    /// </summary>
    /// <remarks>
    /// SquashFs is a read-only file system, it is not designed to be modified
    /// after it is created.
    ///
    /// Paths use '/' as the separator. They're always relative to the root of the
    /// file system, whether or not they start with a separator.
    /// </remarks>
    public class SquashFileSystemReader
    {
        internal const int MetadataBufferSize = 8 * 1024;

        // Same limit as Linux
        private const int MaxSymlinks = 40;

        private readonly Stream _stream;
        private readonly SuperBlock _superBlock;

        // Block caches, used to reduce the amount of I/O and decompression activity.
        private readonly BlockCache<Block> _blockCache;
        private readonly BlockCache<Metablock> _metablockCache;
        private byte[] _ioBuffer = Array.Empty<byte>();

        private readonly MetablockReader _inodeReader;
        private readonly MetablockReader _directoryReader;
        private readonly MetablockReader[] _fragmentTableReaders;

        private readonly Inode _root;

        /// <summary>
        /// Initializes a new instance of the SquashFileSystemReader class.
        /// </summary>
        /// <param name="data">The stream to read the file system image from. It's not closed by this class.</param>
        public SquashFileSystemReader(Stream data)
        {
            _stream = data;
            _superBlock = ReadSuperBlock(data);

            if (_superBlock.Magic != SuperBlock.SquashFsMagic)
            {
                throw new IOException("Invalid SquashFS filesystem - magic mismatch");
            }

            if (_superBlock.MajorVersion != 4)
            {
                throw new IOException("Unsupported file system version: " + _superBlock.MajorVersion + "." +
                                      _superBlock.MinorVersion);
            }

            if (!_superBlock.IsValid)
            {
                throw new IOException("Invalid SquashFS filesystem - bad superblock");
            }

            _blockCache = new BlockCache<Block>((int)_superBlock.BlockSize, 20);
            _metablockCache = new BlockCache<Metablock>(MetadataBufferSize, 20);

            _inodeReader = new MetablockReader(ReadMetaBlock, _superBlock.InodeTableStart);
            _directoryReader = new MetablockReader(ReadMetaBlock, _superBlock.DirectoryTableStart);
            _fragmentTableReaders = LoadFragmentTableReaders();

            _root = ReadInode(_superBlock.RootInode);
        }

        /// <summary>
        /// Detects if the stream contains a SquashFs file system.
        /// </summary>
        /// <param name="stream">The stream to inspect.</param>
        /// <returns><c>true</c> if stream appears to be a SquashFs file system.</returns>
        public static bool Detect(Stream stream)
        {
            return stream.Length >= SuperBlock.Size && ReadSuperBlock(stream).IsValid;
        }

        /// <summary>
        /// Gets the files in a directory, not including those in sub-directories.
        /// </summary>
        /// <param name="path">Path to the directory. Empty for the root.</param>
        /// <returns>Paths that can be used with OpenFile. Symlinks are included if they lead to a file.</returns>
        public List<string> GetFiles(string path)
        {
            if (FindInode(path) is not DirectoryInode dir)
            {
                throw new DirectoryNotFoundException("No such directory: " + path);
            }

            string prefix = path.Length == 0 || path.EndsWith('/') ? path : path + "/";
            var result = new List<string>();

            foreach (DirectoryEntry entry in ReadDirectory(dir))
            {
                string name = prefix + entry.Name;

                if (entry.IsFile || entry.IsSymlink && FindInode(name) is RegularInode)
                {
                    result.Add(name);
                }
            }

            return result;
        }

        /// <summary>
        /// Opens a file for reading.
        /// </summary>
        /// <param name="path">Path to the file, or to a symlink that leads to a file.</param>
        /// <returns>A seekable stream.</returns>
        public Stream OpenFile(string path)
        {
            if (FindInode(path) is not RegularInode file)
            {
                throw new FileNotFoundException("No such file", path);
            }

            return new FileContentStream(this, file);
        }

        /// <summary>
        /// Finds a file or directory, following any symlinks along the way.
        /// </summary>
        /// <returns>Null if it doesn't exist.</returns>
        private Inode? FindInode(string path)
        {
            // The directories leading up to the current one, so that ".." can be handled.
            var parents = new Stack<Inode>();
            var current = _root;

            var remaining = new Stack<string>();
            PushPath(remaining, path);

            int symlinksLeft = MaxSymlinks;

            while (remaining.TryPop(out string? name))
            {
                if (name == ".")
                {
                    continue;
                }

                if (name == "..")
                {
                    // The parent of the root is the root.
                    if (parents.TryPop(out Inode? parent))
                    {
                        current = parent;
                    }

                    continue;
                }

                if (current is not DirectoryInode dir)
                {
                    return null;
                }

                DirectoryEntry? entry = ReadDirectory(dir).Find(e => e.Name == name);
                if (entry == null)
                {
                    return null;
                }

                if (entry.IsSymlink)
                {
                    if (symlinksLeft-- == 0)
                    {
                        return null;
                    }

                    string target = ReadSymlinkTarget(entry.InodeReference);
                    if (target.StartsWith('/'))
                    {
                        parents.Clear();
                        current = _root;
                    }

                    PushPath(remaining, target);
                    continue;
                }

                // Only files and directories are of interest. Not devices, pipes and so on.
                if (!entry.IsFile && !entry.IsDirectory)
                {
                    return null;
                }

                parents.Push(current);
                current = ReadInode(entry.InodeReference);
            }

            return current;
        }

        private static void PushPath(Stack<string> stack, string path)
        {
            string[] elements = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            for (int i = elements.Length - 1; i >= 0; i--)
            {
                stack.Push(elements[i]);
            }
        }

        private List<DirectoryEntry> ReadDirectory(DirectoryInode dir)
        {
            var result = new List<DirectoryEntry>();

            MetablockReader reader = _directoryReader;
            reader.SetPosition(dir.StartBlock, dir.Offset);

            // The size includes 3 bytes for the "." and ".." entries, which aren't actually there.
            long bytesLeft = dir.FileSize - 3;
            while (bytesLeft > 0)
            {
                // Entries are grouped, each group with a header.
                uint count = reader.ReadUInt() + 1;
                uint startBlock = reader.ReadUInt();
                reader.Skip(4); // Inode number
                bytesLeft -= 12;

                if (count > 256)
                {
                    throw new IOException("Invalid SquashFS filesystem - bad directory");
                }

                for (int i = 0; i < count; ++i)
                {
                    ushort offset = reader.ReadUShort();
                    reader.Skip(2); // Inode number, relative to the one in the header
                    InodeType type = (InodeType)reader.ReadUShort();
                    int nameLength = reader.ReadUShort() + 1;
                    string name = reader.ReadString(nameLength);
                    bytesLeft -= 8 + nameLength;

                    result.Add(new DirectoryEntry(name, type, new MetadataRef(startBlock, offset)));
                }
            }

            return result;
        }

        private Inode ReadInode(MetadataRef position)
        {
            _inodeReader.SetPosition(position);
            return Inode.Read(_inodeReader, _superBlock);
        }

        private string ReadSymlinkTarget(MetadataRef position)
        {
            // Layout: Common header, number of links (4 bytes), length (4 bytes), target
            _inodeReader.SetPosition(position);
            _inodeReader.Skip(Inode.HeaderSize + 4);
            uint length = _inodeReader.ReadUInt();

            if (length > 0xFFFF)
            {
                throw new IOException("Invalid SquashFS filesystem - bad symlink");
            }

            return _inodeReader.ReadString((int)length);
        }

        private MetablockReader[] LoadFragmentTableReaders()
        {
            if (_superBlock.FragmentTableStart == -1)
            {
                return Array.Empty<MetablockReader>();
            }

            long tableSize = (long)_superBlock.FragmentsCount * FragmentRecord.RecordSize;
            long numBlocks = (tableSize + MetadataBufferSize - 1) / MetadataBufferSize;

            if (numBlocks * 8 > _stream.Length)
            {
                throw new IOException("Invalid SquashFS filesystem - bad fragment table");
            }

            _stream.Position = _superBlock.FragmentTableStart;
            byte[] tableBytes = StreamUtilities.ReadExact(_stream, (int)numBlocks * 8);
            MetablockReader[] result = new MetablockReader[numBlocks];
            for (int i = 0; i < numBlocks; ++i)
            {
                long block = EndianUtilities.ToInt64LittleEndian(tableBytes, i * 8);
                result[i] = new MetablockReader(ReadMetaBlock, block);
            }

            return result;
        }

        internal int BlockSize => (int)_superBlock.BlockSize;

        /// <summary>
        /// Reads a fragment block. These contains the last part of multiple files, and small files.
        /// </summary>
        internal Block ReadFragment(uint fragmentKey)
        {
            const int RecordsPerBlock = MetadataBufferSize / FragmentRecord.RecordSize;

            if (fragmentKey >= _superBlock.FragmentsCount)
            {
                throw new IOException("Invalid SquashFS filesystem - bad fragment index");
            }

            MetablockReader reader = _fragmentTableReaders[fragmentKey / RecordsPerBlock];
            reader.SetPosition(0, (int)(fragmentKey % RecordsPerBlock) * FragmentRecord.RecordSize);
            FragmentRecord record = FragmentRecord.Read(reader);

            return ReadBlock(record.StartBlock, record.CompressedSize);
        }

        internal Block ReadBlock(long pos, int diskLen)
        {
            Block block = _blockCache.GetBlock(pos);
            if (block.Available >= 0)
            {
                return block;
            }

            int readLen = diskLen & 0x00FFFFFF;
            bool isCompressed = (diskLen & 0x01000000) == 0;

            block.Available = ReadData(pos, readLen, isCompressed, block.Data);

            return block;
        }

        private Metablock ReadMetaBlock(long pos)
        {
            Metablock block = _metablockCache.GetBlock(pos);
            if (block.Available >= 0)
            {
                return block;
            }

            _stream.Position = pos;
            byte[] buffer = StreamUtilities.ReadExact(_stream, 2);

            int readLen = EndianUtilities.ToUInt16LittleEndian(buffer, 0);
            bool isCompressed = (readLen & 0x8000) == 0;
            readLen &= 0x7FFF;
            if (readLen == 0)
            {
                readLen = 0x8000;
            }

            block.NextBlockStart = pos + readLen + 2;
            block.Available = ReadData(pos + 2, readLen, isCompressed, block.Data);

            return block;
        }

        /// <summary>
        /// Reads a block from the disk, and decompresses it if needed.
        /// </summary>
        /// <returns>Number of bytes put in the output buffer</returns>
        private int ReadData(long pos, int readLen, bool isCompressed, byte[] output)
        {
            _stream.Position = pos;

            if (!isCompressed)
            {
                if (readLen > output.Length)
                {
                    throw new IOException("Invalid SquashFS filesystem - block is too large");
                }

                StreamUtilities.ReadExact(_stream, output, 0, readLen);
                return readLen;
            }

            if (readLen > _ioBuffer.Length)
            {
                _ioBuffer = new byte[readLen];
            }

            StreamUtilities.ReadExact(_stream, _ioBuffer, 0, readLen);

            using (Stream decompressor = OpenDecompressor(_ioBuffer, readLen))
            {
                return StreamUtilities.ReadMaximum(decompressor, output, 0, output.Length);
            }
        }

        private Stream OpenDecompressor(byte[] data, int length)
        {
            var input = new MemoryStream(data, 0, length, false);

            //╔═══╦════════════════════╦════════════════════╗
            //║ # ║ Compression Method ║ Compatible Version ║
            //╠═══╬════════════════════╬════════════════════╣
            //║ 1 ║ gzip               ║ 1.0 and newer      ║
            //║ 2 ║ lzma               ║ 4.1 and newer      ║
            //║ 3 ║ lzo                ║ 4.1 and newer      ║
            //║ 4 ║ xz                 ║ 4.2 and newer      ║
            //║ 5 ║ lz4                ║ 4.3 and newer      ║
            //║ 6 ║ zstd               ║ 4.4 and newer      ║
            //╚═══╩════════════════════╩════════════════════╝
            switch (_superBlock.Compression)
            {
                case 1:
                    return new ZLibStream(input, CompressionMode.Decompress);

                case 2: //Lzma
                    // 5 bytes with properties, then the uncompressed size (8 bytes)
                    byte[] header = StreamUtilities.ReadExact(input, 13);
                    return new SharpCompress.Compressors.LZMA.LzmaStream(header, input);

                case 3:
                    //https://github.com/zivillian/lzo.net (Mit lisenced)
                    throw new NotSupportedException("LZO AppImage compression");

                case 4: //xz
                    return new SharpCompress.Compressors.Xz.XZStream(input);

                case 5:
                    //https://github.com/MiloszKrajewski/lz4net
                    throw new NotSupportedException("LZ4 AppImage compression");

                case 6:
                    //https://github.com/oleg-st/ZstdSharp/tree/master
                    return new ZstdSharp.DecompressionStream(input);

                default:
                    throw new NotSupportedException("Compression method: " + _superBlock.Compression);
            }
        }

        private static SuperBlock ReadSuperBlock(Stream stream)
        {
            stream.Position = 0;
            return new SuperBlock(StreamUtilities.ReadExact(stream, SuperBlock.Size));
        }
    }
}
