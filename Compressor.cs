using System.IO.Compression;

class Compressor
{
    public static byte[] Brotli(byte[] src)
    {
        using var ms = new MemoryStream();
        using (var bs = new BrotliStream(ms, CompressionLevel.Optimal)) bs.Write(src);
        return ms.ToArray();
    }
    public static byte[] Unbrotli(byte[] src)
    {
        using var bs = new BrotliStream(new MemoryStream(src), CompressionMode.Decompress);
        using var o = new MemoryStream(); bs.CopyTo(o); return o.ToArray();
    }
}