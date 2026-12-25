using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SharpCompress.Compressors.Xz;

public class XZIndex
{
    private readonly BinaryReader _reader;
    public long StreamStartPosition { get; private set; }
    public ulong NumberOfRecords { get; private set; }
    public List<XZIndexRecord> Records { get; } = new();

    public XZIndex(BinaryReader reader)
    {
        _reader = reader;

        // The index marker has already been read, by XZBlock
        StreamStartPosition = reader.BaseStream.Position - 1;
    }

    public static XZIndex FromStream(Stream stream)
    {
        var index = new XZIndex(new BinaryReader(stream, Encoding.UTF8, leaveOpen: true));
        index.Process();
        return index;
    }

    public void Process()
    {
        NumberOfRecords = _reader.ReadXZInteger();
        for (ulong i = 0; i < NumberOfRecords; i++)
        {
            Records.Add(XZIndexRecord.FromBinaryReader(_reader));
        }
        SkipPadding();
        VerifyCrc32();
    }

    private void SkipPadding()
    {
        var bytes = (int)(_reader.BaseStream.Position - StreamStartPosition) % 4;
        if (bytes > 0)
        {
            var paddingBytes = _reader.ReadBytes(4 - bytes);
            if (paddingBytes.Any(b => b != 0))
            {
                throw new InvalidDataException("Padding bytes were non-null");
            }
        }
    }

    private void VerifyCrc32()
    {
        var crc = _reader.ReadLittleEndianUInt32();
        // TODO verify this matches
    }
}
