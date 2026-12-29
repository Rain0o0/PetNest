using System.IO;
using System.Text.Json;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    public static string ShortProfileName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "未命名";
        var start = System.Globalization.StringInfo.ParseCombiningCharacters(value);
        return start.Length <= 8 ? value : value[..start[8]];
    }

    // 文件选择器的筛选项不是校验。辨认常见误选后仍交回原生导入器完整验证，绝不改名、改写或替用户执行。
    public static string CheckInput(string path, string kind)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (kind == "Import" && extension == ".petlife" || kind == "ImportCards" && extension == ".petcards") return path;
        if (kind == "SelectTrustedProgram")
            return Path.GetFileName(path).Equals("PetNestAddon.exe", StringComparison.OrdinalIgnoreCase) ? path :
                throw new InvalidDataException("请选择与当前扩展版本配套的 PetNestAddon.exe，不要选择安装包或其他程序。");
        if (kind is "Import" or "ImportCards" || extension != ".json")
            throw new InvalidDataException(extension switch
            {
                ".petlife" => "这是生活备份。请在「存档与诊断」中用「选择备份」恢复。",
                ".petcards" => "这是练习进度。请在「内容与扩展」中用「合并进度」读取。",
                ".zip" or ".rar" or ".7z" => "请先完整解压，再选择包里的文件。",
                _ when kind == "Import" => "请选「保存备份」生成的 .petlife 文件。诊断报告不能恢复存档。",
                _ when kind == "ImportCards" => "请选「导出进度」生成的 .petcards 文件，不是扩展清单。",
                ".png" => "只有一张 PNG 时，请在「形象与动画」的「单张立绘」中选择它。",
                _ => "请选择作者提供的 .json 清单文件。"
            });
        bool addon = kind == "InstallAddon";
        try
        {
            var file = new FileInfo(path);
            if (new Uri(file.FullName).IsUnc || (file.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("请将素材完整解压到本机文件夹，再选择清单原件。");
            long limit = addon ? 24576 : 1500000;
            using var stream = file.OpenRead();
            if (stream.Length <= 0) throw new InvalidDataException("这份清单是空的，请重新解压原包。");
            if (stream.Length > 1500000)
                throw new InvalidDataException(addon ? "扩展清单最多 24 KiB。" : "外观清单最多 1,500,000 字节。");
            byte[] data = new byte[(int)stream.Length];
            stream.ReadExactly(data);
            int start = data.AsSpan().StartsWith(System.Text.Encoding.UTF8.Preamble) ? 3 : 0;
            using var json = JsonDocument.Parse(data.AsMemory(start), new JsonDocumentOptions { MaxDepth = 16 });
            var obj = json.RootElement;
            bool Has(string field) => obj.ValueKind == JsonValueKind.Object && obj.EnumerateObject()
                .Any(p => p.Name.Equals(field, StringComparison.OrdinalIgnoreCase));
            bool appearance = Has("clips") && Has("bindings") || Has("renderer") && Has("canvas");
            bool extensionPack = Has("apiRange") && Has("entry");
            if (appearance && addon)
                throw new InvalidDataException("这是外观清单。请到「外部资源 → 管理外观」用「外观清单」打开这个文件。");
            if (extensionPack && !addon)
                throw new InvalidDataException("这是扩展清单。请到「外部资源 → 管理扩展」添加外部扩展。");
            if (Has("categories")) throw new InvalidDataException("这是动作菜单。请在「动画包」中选包含 file 和动画帧的上级文件夹。");
            if (Has("styles") && Has("base_model_dir")) throw new InvalidDataException("这是声库清单。请在「朗读声库」中选整个安装文件夹。");
            if (addon && !extensionPack)
                throw new InvalidDataException("不是扩展清单。请选作者提供的 .json 文件，其中应有 apiRange、entry 和 packageHash。");
            if (!addon && !appearance)
                throw new InvalidDataException("不是外观清单。请选外观包里的 JSON（如 appearance.json），其中应有 clips 和 bindings。");
            if (addon && !Has("packageHash"))
                throw new InvalidDataException("这份清单未打包，缺少 packageHash。请向作者索取正式包，自制内容可用 author/pack_addon.py 生成。");
            if (data.Length > limit) throw new InvalidDataException("扩展清单最多 24 KiB。");
            return path;
        }
        catch (JsonException) { throw new InvalidDataException("文件不是有效的 JSON。请使用原包里的清单，不要把其他文件改成 .json。"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException("无法读取这份清单。请检查文件是否已解压、移动或被其他程序占用。");
        }
    }

    public static string CheckArtwork(string path, bool single)
    {
        if (!single) return CheckInput(path, "SelectSkin");
        if (!Path.GetExtension(path).Equals(".png", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("单张立绘只接受 PNG。已有 appearance.json 时，请改用「外观清单」。");
        var size = new FileInfo(path).Length;
        if (size is < 26 or > 4194304) throw new InvalidDataException("请选择完整的 PNG 文件，单张不超过 4 MiB。");
        return path;
    }
}
