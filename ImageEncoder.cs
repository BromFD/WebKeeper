using ImageMagick;

public interface IImageEncoder
{
    // null = не кодировать, оставить оригинал
    byte[]? TryEncode(string? contentType, byte[] src);
}

public class AvifEncoder : IImageEncoder
{
    public byte[]? TryEncode(string? contentType, byte[] src)
    {
        if (contentType is not ("image/png" or "image/jpeg" or "image/webp")) return null;
        try
        {
            using var frames = new MagickImageCollection(src);
            if (frames.Count != 1) return null;          // анимация: не трогаем

            using var img = (MagickImage)frames[0].Clone();
            img.Format = MagickFormat.Avif;
            img.Quality = 60;
            var avif = img.ToByteArray();
            return avif.Length < src.Length * 0.9 ? avif : null;
        }
        catch (MagickException) { return null; }          // битая картинка: храним как есть
    }
}