namespace SharpCompress;

internal static class Utility
{
    public static bool ReadFully(this Stream stream, Span<byte> buffer)
    {
        var total = 0;
        int read;
        while ((read = stream.Read(buffer.Slice(total, buffer.Length - total))) > 0)
        {
            total += read;
            if (total >= buffer.Length)
            {
                return true;
            }
        }
        return (total >= buffer.Length);
    }
}
