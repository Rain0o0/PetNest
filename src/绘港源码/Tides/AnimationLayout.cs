using System.Buffers.Binary;

namespace PetNest.Tides;

// 只在已选的根目录下一层查找角色。新包直接放 animations，旧包可有任意角色目录。
public static class AnimationLayout
{
    static bool Plain(string path) => Directory.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;

    public static byte[] Manifest(byte[] data) => data.AsSpan().StartsWith(System.Text.Encoding.UTF8.Preamble) ? data[3..] : data;

    static bool AnimationHeader(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.Length is < 33 or > 4194304 || file.Attributes.HasFlag(FileAttributes.ReparsePoint)) return false;
            using var stream = file.OpenRead();
            Span<byte> header = stackalloc byte[24];
            stream.ReadExactly(header);
            return BinaryPrimitives.ReadUInt64BigEndian(header) == 0x89504E470D0A1A0A &&
                header[8..16].SequenceEqual("\0\0\0\rIHDR"u8) &&
                BinaryPrimitives.ReadInt32BigEndian(header[16..]) == 384 && BinaryPrimitives.ReadInt32BigEndian(header[20..]) == 384;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    // 新选目录、重用已保存目录和启动时都按相同的帧约束读取，避免半套素材替换当前外观。
    public static IEnumerable<string> FrameFiles(string path, string pattern)
    {
        foreach (var name in Directory.EnumerateFiles(path, pattern))
        {
            if (!AnimationHeader(name)) throw new IOException("动画帧不可用。");
            yield return name;
        }
    }

    public static string? InvalidIdleFrame(string frames)
    {
        var path = Path.Combine(frames, "a057");
        var file = Directory.EnumerateFiles(path, "frame_*.png").Take(501).FirstOrDefault(f => !AnimationHeader(f));
        return file == null ? null : Path.GetFileName(file);
    }

    public static string Frames(string root) => Resolve(root, out _);

    public static string Resolve(string root, out string issue)
    {
        issue = "";
        try
        {
            if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root) || new Uri(root).IsUnc || !Plain(root))
            {
                issue = "请选择已解压的本机文件夹，不要选压缩包、网络位置或快捷方式。";
                return "";
            }
            var directory = Path.Combine(root, "animations");
            if (Plain(directory) && Plain(Path.Combine(directory, "a057"))) return directory;
            var pets = Path.Combine(root, "pet");
            if (Plain(pets))
            {
                string? found = null;
                int count = 0;
                foreach (var child in Directory.EnumerateDirectories(pets))
                {
                    if (++count > 128)
                    {
                        issue = "pet 里的子目录太多。请直接选择要使用的角色文件夹，里面应有 animations。";
                        return "";
                    }
                    var candidate = Path.Combine(child, "animations");
                    if (!Plain(child) || !Plain(candidate) || !Plain(Path.Combine(candidate, "a057"))) continue;
                    if (found != null)
                    {
                        issue = "pet 里有多个角色。请选其中一个角色的文件夹，打开它能直接看到 animations。";
                        return "";
                    }
                    found = candidate;
                }
                if (found != null) return found;
            }
            string name = new DirectoryInfo(root).Name.ToLowerInvariant();
            issue = File.Exists(Path.Combine(root, "appearance.json")) ? "这个包有 appearance.json。请在「外观清单」中选这个文件，不要选文件夹。" :
                name is "animations" or "pet" or "file" ? $"选到了 {name} 这一层。请返回上一级，选择包含 {name} 的文件夹。" :
                name == "a057" ? "选到了待机动作。请返回两级，选择包含 animations 的文件夹。" :
                Plain(directory) ? "缺少待机目录 animations/a057。里面至少需要一张 frame_0_100.png 这样的序列帧。" :
                Plain(pets) ? "在 pet 里没找到「角色名/animations/a057」。请检查解压后的目录结构。" :
                "这里没有 animations 或 pet 文件夹。请解压动画包，打开到能看到其中一个的位置，选择这一层。";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or UriFormatException)
        {
            issue = "无法读取这个目录，请检查路径和读取权限。";
        }
        return "";
    }

    public static string? MenuFile(string root)
    {
        try
        {
            string folder = Path.Combine(root, "file");
            string menu = Path.Combine(folder, "action-menu.json");
            if (Plain(folder) && File.Exists(menu) && !File.GetAttributes(menu).HasFlag(FileAttributes.ReparsePoint)) return menu;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { }
        return null;
    }
}
