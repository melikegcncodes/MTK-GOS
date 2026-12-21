using System.Drawing.Imaging;
using System.IO;

namespace MTKGOS.WinForms.Appearance;

public static class LogoImages
{
    public static Image Load(string path)
    {
        if (new FileInfo(path).Length > 5 * 1024 * 1024) throw new ArgumentException("Logo dosyası en fazla 5 MB olabilir.");
        using var stream = File.OpenRead(path);
        using var image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
        if (image.RawFormat.Guid != ImageFormat.Png.Guid && image.RawFormat.Guid != ImageFormat.Jpeg.Guid)
            throw new ArgumentException("PNG veya JPG biçiminde bir logo seçiniz.");
        if (image.Width > 4096 || image.Height > 4096 || (long)image.Width * image.Height > 12_000_000)
            throw new ArgumentException("Logo en fazla 4096 × 4096 ve 12 milyon piksel olabilir.");
        return new Bitmap(image); // Kaynak dosyaya kilit bırakmaz.
    }

    public static byte[] EncodePng(Image image)
    {
        using var memory = new MemoryStream();
        image.Save(memory, ImageFormat.Png);
        return memory.ToArray();
    }
}
