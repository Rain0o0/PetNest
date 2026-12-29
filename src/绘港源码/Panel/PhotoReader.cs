using System.Buffers.Binary;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Contracts;
using Gdi = System.Drawing;

namespace PetNest.Harbor;

// 从用户粘贴或拖放的单个对象取图，复用本机选图的白底、缩放和 JPEG 编码。
internal static class PhotoReader
{
    const int Limit = 20 * 1024 * 1024;
    static readonly string[] encoded = ["PNG", "image/png", "image/jpeg", "JFIF"];
    static readonly string[] bitmap = [DataFormats.Bitmap, "System.Drawing.Bitmap"];
    static readonly string[] dib = [DataFormats.Dib, "Format17", "DeviceIndependentBitmapV5"];

    internal static bool HasPicture(IDataObject data) =>
        data.GetDataPresent(DataFormats.FileDrop, true) ||
        encoded.Concat(bitmap).Concat(dib).Any(key => data.GetDataPresent(key, false)) ||
        data.GetDataPresent(DataFormats.Bitmap, true);

    internal static Task<byte[]> Read(Window host, IDataObject data, CancellationToken token)
    {
        var pictures = host.GetType().Assembly.GetType("PetNest.Desktop.Pictures", true)!;
        var convert = pictures.GetMethod("ConvertImage", BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<Func<Gdi.Image,byte[]>>();
        token.ThrowIfCancellationRequested();
        if (data.GetDataPresent(DataFormats.FileDrop, true) && data.GetData(DataFormats.FileDrop, true) is string[] paths)
        {
            if (paths.Length != 1) throw new ChatIssue("每次只能附一张图。请只选一个图片文件。");
            string path = paths[0];
            if (!Path.IsPathFullyQualified(path) || Path.GetExtension(path).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg" or ".bmp"))
                throw new ChatIssue("请选一张 JPG、PNG 或 BMP 图片。");
            var load = pictures.GetMethod("Load")!.CreateDelegate<Func<string,byte[]>>();
            return Task.Run(() => load(path), token);
        }
        foreach (var key in encoded)
        {
            if (!data.GetDataPresent(key, false)) continue;
            if (Bytes(data.GetData(key, false)) is not { Length: > 0 } bytes) continue;
            return Task.Run(() => Decode(bytes, convert), token);
        }
        foreach (var key in bitmap)
        {
            if (!data.GetDataPresent(key, true)) continue;
            object? value;
            try { value = data.GetData(key, true); }
            catch (Exception) when (dib.Any(k => data.GetDataPresent(k,false))) { continue; }
            if (value is BitmapSource pixels)
            {
                CheckPixels(pixels.PixelWidth,pixels.PixelHeight);
                BitmapSource frozen = pixels.IsFrozen ? pixels : pixels.Clone();
                if (!frozen.IsFrozen) frozen.Freeze();
                return Task.Run(() => ConvertBitmap(frozen, convert), token);
            }
            if (value is Gdi.Image image)
            {
                CheckPixels(image.Width, image.Height);
                var copy = (Gdi.Image)image.Clone();
                return Task.Run(() =>
                {
                    using (copy)
                    {
                        token.ThrowIfCancellationRequested();
                        return convert(copy);
                    }
                });
            }
        }
        foreach (var key in dib)
        {
            if (!data.GetDataPresent(key, false)) continue;
            if (Bytes(data.GetData(key, false)) is not { Length: > 0 } bytes) continue;
            return Task.Run(() => Decode(BmpFile(bytes), convert), token);
        }
        throw new ChatIssue("没有找到图片。请重新复制，或点「选图」。");
    }

    static void CheckPixels(int width, int height)
    {
        if (width < 1 || height < 1 || (long)width * height > 40_000_000)
            throw new ChatIssue("图片尺寸不合适。请缩小到 4000 万像素以内。");
    }

    static byte[]? Bytes(object? value)
    {
        if (value is byte[] array) return array.Length <= Limit ? array : throw new ChatIssue("图片超过 20 MiB，请先缩小。");
        if (value is not Stream input) return null;
        long start = input.CanSeek ? input.Position : 0;
        try
        {
            if (input.CanSeek) input.Position = 0;
            using var output = new MemoryStream();
            var buffer = new byte[81920];
            while (input.Read(buffer,0,buffer.Length) is int n && n > 0)
            {
                if (n + output.Length > Limit) throw new ChatIssue("图片超过 20 MiB，请先缩小。");
                output.Write(buffer,0,n);
            }
            return output.ToArray();
        }
        finally { if (input.CanSeek) input.Position = start; }
    }

    static byte[] ConvertBitmap(BitmapSource source, Func<Gdi.Image,byte[]> convert)
    {
        var rgba = source.Format == PixelFormats.Bgra32 ? source : new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
        int w = rgba.PixelWidth, h = rgba.PixelHeight;
        using var image = new Gdi.Bitmap(w,h,Gdi.Imaging.PixelFormat.Format32bppArgb);
        var rect = new Gdi.Rectangle(0,0,w,h);
        var block = image.LockBits(rect,Gdi.Imaging.ImageLockMode.WriteOnly,image.PixelFormat);
        try { rgba.CopyPixels(Int32Rect.Empty, block.Scan0, checked(h * block.Stride), block.Stride); }
        finally { image.UnlockBits(block); }
        return convert(image);
    }

    static byte[] Decode(byte[] bytes, Func<Gdi.Image,byte[]> convert)
    {
        using var stream = new MemoryStream(bytes,false);
        using var image = Gdi.Image.FromStream(stream,false,false);
        CheckPixels(image.Width, image.Height);
        return convert(image);
    }

    static byte[] BmpFile(byte[] bytes)
    {
        if (bytes.Length < 40) throw new InvalidDataException();
        uint head = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
        if (head is not (40 or 52 or 56 or 108 or 124) || head > bytes.Length) throw new InvalidDataException();
        int width = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(4));
        int height = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8));
        CheckPixels(width, Math.Abs(height));
        int bits = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(14));
        uint compression = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(16));
        if (bits is not (1 or 4 or 8 or 16 or 24 or 32) || compression is not (0 or 3 or 6)) throw new InvalidDataException();
        uint colors = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(32));
        if (colors == 0 && bits <= 8) colors = 1u << bits;
        uint masks = head == 40 && compression != 0 ? (compression == 3 ? 12u : 16u) : 0u;
        long offset = head + masks + 4L * colors;
        long stride = ((width * (long)bits + 31) / 32) * 4;
        if (offset + stride * Math.Abs(height) > bytes.Length) throw new InvalidDataException();
        var file = new byte[bytes.Length + 14];
        file[0] = (byte)'B'; file[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(2), file.Length);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(10), (int)offset + 14);
        bytes.CopyTo(file,14);
        return file;
    }
}
