using System.IO;
using System.Text.Json;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    internal readonly record struct LibraryFormat(bool Cute, bool Gentle, string Error)
    {
        public bool Valid => Cute || Gentle;
        public bool Supports(string? style) => style switch { "cute" => Cute, "gentle" => Gentle, _ => false };
    }

    // 仅读取已登记或用户指明的清单，按本机朗读工作进程实际需要的字段检查声线，不启动任何程序。
    internal static LibraryFormat InspectLibrary(string root)
    {
        static LibraryFormat Reject(string message) => new(false, false, message);
        try
        {
            if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root) || new Uri(root).IsUnc)
                return Reject("请填完整的本机目录，或用「浏览文件夹」定位。");
            if (!Directory.Exists(root))
                return Reject(File.Exists(root) ? "请选择安装文件夹，不要选清单、音频或压缩包。" : "找不到这个文件夹。请检查路径。");
            if (new DirectoryInfo(root).Name.ToLowerInvariant() is ".venv" or "cosyvoice" or "models" or "feiyuvoice-cosyvoice3")
            {
                if (!Directory.Exists(Path.Combine(root, "models")))
                    return Reject("选到了声库内部。请返回到同时能看到 .venv、CosyVoice 和 models 的那一层。");
            }
            if (Directory.Exists(Path.Combine(root, "animations")) || Directory.Exists(Path.Combine(root, "pet")))
                if (!Directory.Exists(Path.Combine(root, "models"))) return Reject("这是动画包目录。请到「形象与动画」添加，声库需要独立的安装目录。");
            var missing = new List<string>();
            string runtime = Path.Combine(root, ".venv", "Scripts", "python.exe");
            if (!File.Exists(runtime) || new FileInfo(runtime).Length == 0) missing.Add("Python（.venv/Scripts/python.exe）");
            if (!Directory.Exists(Path.Combine(root, "CosyVoice"))) missing.Add("CosyVoice 文件夹");
            string folder = Path.Combine(root, "models", "FeiyuVoice-CosyVoice3");
            string file = Path.Combine(folder, "manifest.json");
            if (!File.Exists(file)) missing.Add("models/FeiyuVoice-CosyVoice3/manifest.json");
            if (missing.Count > 0) return Reject("所选目录缺少" + string.Join("、", missing) + "。");
            using var stream = File.OpenRead(file);
            if (stream.Length is 0 or > 2097152) return Reject("manifest.json 为空或超过 2 MiB，请核对声库版本。");
            using var reader = new StreamReader(stream);
            using var document = JsonDocument.Parse(reader.ReadToEnd(), new JsonDocumentOptions { MaxDepth = 32 });
            var top = document.RootElement;
            static string? Field(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object &&
                e.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            bool Resource(JsonElement e, string key, bool dir = false)
            {
                string? item = Field(e, key);
                if (string.IsNullOrWhiteSpace(item)) return false;
                string local = Path.GetFullPath(item, folder);
                if (new Uri(local).IsUnc) return false;
                return dir ? Directory.Exists(local) : File.Exists(local) && new FileInfo(local).Length > 0;
            }
            if (top.ValueKind != JsonValueKind.Object || !top.TryGetProperty("styles", out var styles) ||
                styles.ValueKind != JsonValueKind.Object || !top.TryGetProperty("inference", out var inference) ||
                Field(inference, "prompt_prefix") == null)
                return Reject("这不是匹配的声库清单。manifest.json 需要 styles 和 inference.prompt_prefix。");
            if (!Resource(top, "base_model_dir", true)) return Reject("找不到 manifest.json 中 base_model_dir 指向的基础模型文件夹。");
            bool Complete(string style) => styles.TryGetProperty(style, out var s) && Resource(s, "llm_checkpoint") &&
                Resource(s, "reference_audio") && !string.IsNullOrWhiteSpace(Field(s, "reference_text"));
            bool cute = Complete("cute"), gentle = Complete("gentle");
            if (!cute && !gentle) return Reject("缺少可用声线。请检查 cute 或 gentle 的模型权重、参考音频和参考文本。");
            return new(cute, gentle, "");
        }
        catch (JsonException) { return Reject("manifest.json 不是有效的 JSON。请重新解压完整声库。"); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or UriFormatException)
        {
            return Reject("无法读取声库，请核对文件夹权限和清单内的路径。");
        }
    }
}
