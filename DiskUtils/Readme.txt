This is a modified DiskUtils libary from https://github.com/DiscUtils/DiscUtils

The libary is combinded with https://github.com/adamhathcock/sharpcompress
Which again uses ZstdSharp.Port: https://github.com/oleg-st/ZstdSharp
 Also Mit lisenced
Sharpcompress' XZ code is in turn based on XZ.NET: https://github.com/sambott/XZ.NET (Mit lisenced)

Note, someone has already solved the problem of adding more decompression methods:
 - https://github.com/LTRData/DiscUtils/commit/608c43d1c44e819c6e500864e2483ecb0f3f630c (Lz4)
 - For my work see the "OpenDecompressor" method of SquashFileSystemReader.cs (I added xo)

Documentation very usefull in my work:
 https://dr-emann.github.io/squashfs/

Additional documentation:
 https://github.com/AppImage/AppImageSpec/blob/master/draft.md
 https://www.kernel.org/doc/html/latest/filesystems/squashfs.html

Any future work on this libary should be done from the basis of the maintained fork: https://github.com/LTRData/DiscUtils
 (Though TargetPath is not implemented, on the other hand, bugs have been fixed)

Only what's needed for reading AppImages is left of the two libaries:
 - SquashFs: Lists and opens files. DiscUtils' virtual file system is gone, and with it the use of '\'
   as the path separator. SquashFileSystemReader handles symlinks (including to and through directories).
 - Compression: Decoders for lzma, lzma2 and xz, with the x86 and ARM filters. For gzip, .net's own
   ZLibStream is used. For zstd, ZstdSharp.Port. Lzo and lz4 are not supported.

Differences in how SquashFs is read, compared with DiscUtils:
 - File systems with extended attributes are accepted. The attributes are ignored.
 - The "extended" inode types are supported for files, directories and symlinks.
 - Blocks of zeros that aren't stored on the disk (sparse files) are supported.
 - Big directories are listed in full, also when the listing spans more than one metadata block.
