using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Microsoft.NET.HostModel;
using Microsoft.NET.HostModel.AppHost;

namespace Harbor.Link;

internal static partial class Program
{
    const string BaseHash = "27AE11D13ADD89974BB0BD2BD74A2FDED96E553FED743766F1642410D1BF4616";
    const string ManifestHash = "013C4E3F0EC21F3CE2546A306ED6B0595F65B5EBF93595D1342FE749F4968F61";
    const string FileName = "PetNest.Harbor.dll";
    const string Edition = "0.4.0-beta.1";
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static string Hash(string file) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));

    static void Main(string[] args)
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        if (args.Length != 4) throw new ArgumentException("原发布目录、独立输出目录、绘港模块、指南目录");
        string source = Path.GetFullPath(args[0]);
        string dest = Path.GetFullPath(args[1]);
        string host = Path.Combine(source, "PetNest.dll");
        if (Hash(host) != BaseHash || Hash(Path.Combine(source, "distribution.json")) != ManifestHash)
            throw new InvalidOperationException("仅适配 PetNest 0.34.0 的指定版本。");
        if (Directory.Exists(dest) && Directory.EnumerateFileSystemEntries(dest).Any())
            throw new IOException("输出目录必须为空，原发布目录不可覆盖。");
        Directory.CreateDirectory(dest);
        var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(source, "distribution.json")))!;
        manifest["Version"] = Edition;
        var files = manifest["Files"]!.AsArray();
        foreach (var node in files)
        {
            string name = node!["Name"]!.GetValue<string>();
            string from = Path.GetFullPath(name, source);
            string to = Path.GetFullPath(name, dest);
            if (!from.StartsWith(Path.TrimEndingDirectorySeparator(source) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                !to.StartsWith(Path.TrimEndingDirectorySeparator(dest) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                !Hash(from).Equals(node["Sha256"]!.GetValue<string>(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("发布清单不符：" + name);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            if (name == "PetNest.exe") continue;
            if (name == "PetNest.dll") LinkPanel(host, args[2], to);
            else if (name is "Application.dll" or "Providers.dll" or "Domain.dll" or "Infrastructure.dll") ChimeLibrary(name,from,Rules(args[2]),to);
            else if (name == FileName) File.Copy(args[2], to);
            else if (name == "PetNest.Tides.dll") File.Copy(Rules(args[2]), to);
            else if (name == "PetNest.deps.json") LinkDependency(from, to);
            else if (name is "使用说明.md" or "首日玩法.md" or "小镇玩法.md") File.Copy(Path.Combine(args[3], name), to);
            else if (name.EndsWith(".md", StringComparison.Ordinal) && File.Exists(Path.Combine(args[3], "Guides", name)))
                File.Copy(Path.Combine(args[3], "Guides", name), to);
            else File.Copy(from, to);
        }
        var entry = Path.Combine(dest, "PetNest.dll");
        using (var metadata = new ResourceUpdater(entry))
            metadata.AddResourcesFromPEImage(Path.Combine(AppContext.BaseDirectory, "release.metadata")).Update();
        HostWriter.CreateAppHost(Path.Combine(AppContext.BaseDirectory, "windows.apphost"), Path.Combine(dest, "PetNest.exe"),
            "PetNest.dll", windowsGraphicalUserInterface: true, assemblyToCopyResourcesFrom: entry);
        foreach (var node in files)
        {
            var file = new FileInfo(Path.Combine(dest, node!["Name"]!.GetValue<string>()));
            node["Sha256"] = Hash(file.FullName).ToLowerInvariant();
            node["Bytes"] = file.Length;
        }
        File.WriteAllText(Path.Combine(dest, "distribution.json"), manifest.ToJsonString(Json));
        Console.WriteLine($"PetNest Beta 0.4.0: {dest} ({files.Count} files + manifest)");
    }

    static void LinkDependency(string source, string dest)
    {
        var deps = JsonNode.Parse(File.ReadAllText(source))!;
        var target = deps["targets"]![".NETCoreApp,Version=v10.0"]!;
        foreach (var table in new[] { target.AsObject(), deps["libraries"]!.AsObject() })
        {
            const string key = "PetNest/0.34.0-alpha.1";
            var row = table[key]!;
            table.Remove(key);
            table.Add("PetNest/" + Edition, row);
        }
        if (target["PetNest.Tides/1.0.0"] == null) throw new InvalidDataException("缺少 Tides 依赖。");
        File.WriteAllText(dest, deps.ToJsonString(Json));
    }

    static MethodDefinition Find(TypeDefinition type, string name) => type.Methods.Single(method => method.Name == name);
    static void Save(AssemblyDefinition host, string dest)
    {
        EditPrintedText(host.MainModule);
        host.Write(dest, new WriterParameters { DeterministicMvid = true });
    }

    static void LinkPanel(string source, string layer, string dest)
    {
        using var host = AssemblyDefinition.ReadAssembly(source);
        using var panel = AssemblyDefinition.ReadAssembly(layer);
        host.Name.Version = new Version(0, 4, 0, 0);
        foreach (var attr in host.CustomAttributes)
        {
            var tag = attr.AttributeType.Name switch
            {
                "AssemblyFileVersionAttribute" => "0.4.0.0",
                "AssemblyInformationalVersionAttribute" => Edition,
                _ => null
            };
            if (tag != null) attr.ConstructorArguments[0] = new CustomAttributeArgument(host.MainModule.TypeSystem.String, tag);
        }
        var studio = host.MainModule.GetType("PetNest.Desktop.Studio");
        var render = Find(studio, "Render");
        if (render.Body.Instructions.Count(i => i.Operand is MethodReference { Name: "Compose" }) != 1)
            throw new InvalidDataException("缺少 0.34.0 面板入口。");
        foreach (var i in host.MainModule.GetTypes().Where(t => t == studio || t.FullName.StartsWith("PetNest.Desktop.Studio/") || t.Name == "App" || t.FullName.StartsWith("PetNest.Desktop.App/") || t.FullName == "PetNest.Desktop.WindowChooser" || t.FullName.StartsWith("PetNest.Desktop.WindowChooser/"))
            .SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions))
            if (i.OpCode == OpCodes.Ldstr && Captions.TryGetValue((string)i.Operand, out var replacement))
                i.Operand = replacement;
        if (panel.MainModule.GetType("PetNest.Harbor.HarborPanel")?.Methods.Count(m => m.Name == "Compose" && m.Parameters.Count == 5) != 1)
            throw new InvalidDataException("面板签名不匹配。");
        if (Find(studio, "Connections").Body.Instructions.Count(i => i.Operand is MethodReference { Name: "ReplyForms" }) != 1 ||
            Find(studio, "Hotkey").Body.Instructions.Count(i => i.Operand is MethodReference { Name: "OpenFromShortcut" }) != 1)
            throw new InvalidDataException("缺少泊岸的独立回复设置或快捷键入口。");
        ChimePanel(host.MainModule,panel.MainModule,studio);
        Save(host, dest);
    }

    static readonly Dictionary<string, string> Captions = new()
    {
        ["PetNest · 桌宠 · 潮历 0.34.0 体验档"] = "PetNest · 桌宠 · Beta 0.4.0 体验档",
        ["PetNest 0.34.0 · 潮历"] = "PetNest Beta 0.4.0",
        ["PetNest 0.34.0 · 潮历（体验档）"] = "PetNest Beta 0.4.0（体验档）",
    };
}
