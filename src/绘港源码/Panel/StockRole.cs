using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PetNest.Frames;
using PetNest.Infrastructure;

namespace PetNest.Harbor;

// 发行包只认清单里的三位内置角色。预设保存稳定代号，不记录安装盘符，也不扫描外部素材。
internal sealed class StockRole(string id,string name,string trade)
{
    internal static readonly StockRole[] All=
    [
        new("tide","鲸鱼娘","深海领航员"),
        new("cape","Claude","藏书管理员"),
        new("pear","Gemini","星图绘制员")
    ];
    internal const string Folder="内置角色";
    internal readonly string Id=id,Name=name,Trade=trade;
    internal string Link=>"petnest:companion/"+Id;
    internal static StockRole? Find(string? link)=>All.FirstOrDefault(c=>c.Link==link);
    internal string Installed(string home)=>Path.Combine(home,Folder,Name);
    internal static readonly string Home=AppContext.BaseDirectory;
    internal static readonly string Cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PetNest","Companions");
    string UserFolder(string cache)=>Path.Combine(cache,Id+"-"+Stamp[..16]);
    const string Receipt="companion.id";
    static readonly Lazy<byte[]> ExpectedMenu=new(()=>Encoding.UTF8.GetBytes(Press.MenuText(Repertoire.All)));
    readonly Lazy<Material> material=new(()=>Load(id));
    internal string Stamp=>material.Value.Stamp;
    internal Map Directions=>material.Value.Directions;
    internal Portrait Art=>material.Value.Art;
    sealed record Material(string Stamp,Map Directions,Portrait Art);

    static byte[] Asset(string key,string extension)
    {
        using var file=typeof(StockRole).Assembly.GetManifestResourceStream("Companions."+key+extension)
            ??throw new InvalidDataException("安装文件里缺少内置角色的原画或动作方案。");
        using var buffer=new MemoryStream();
        file.CopyTo(buffer);
        return buffer.ToArray();
    }

    static Material Load(string key)
    {
        var png=Asset(key,".png");
        var json=Asset(key,".json");
        using var digest=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        digest.AppendData("PetNest-Cast-v2-ocean"u8);
        digest.AppendData(png);
        digest.AppendData(json);
        digest.AppendData(Asset(key,".html"));
        return new(Convert.ToHexString(digest.GetHashAndReset()),Direction.Ensure(Encoding.UTF8.GetString(json),"all"),Portrait.Stock(png,key,part=>Asset(key+"-"+part,".png")));
    }

    internal byte[] Still()=>Asset(Id+"-still",".png");

    bool Complete(string root)
    {
        try
        {
            string receipt=Path.Combine(root,"file",Receipt);
            return File.Exists(receipt) && new FileInfo(receipt).Length==Stamp.Length &&
                File.ReadAllText(receipt)==Stamp && ValidIndex(root);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){return false;}
    }

    // 首次加载只对照磁盘目录和逐段字节数，不在界面线程解码几千张 PNG。
    bool ValidIndex(string root)
    {
        var menu=new FileInfo(Path.Combine(root,"file",Press.Menu));
        if(!menu.Exists || menu.Attributes.HasFlag(FileAttributes.ReparsePoint) || menu.Length!=ExpectedMenu.Value.Length ||
           !File.ReadAllBytes(menu.FullName).AsSpan().SequenceEqual(ExpectedMenu.Value))return false;
        var pet=new FileInfo(Path.Combine(root,"pet",Id+".lps"));
        if(!pet.Exists || pet.Attributes.HasFlag(FileAttributes.ReparsePoint) || pet.Length>256 ||
           File.ReadAllText(pet.FullName)!="petname#"+Name)return false;
        var info=new FileInfo(Path.Combine(root,"file","check.json"));
        if(!info.Exists || info.Length>131072 || info.Attributes.HasFlag(FileAttributes.ReparsePoint))return false;
        var rows=JsonSerializer.Deserialize<Series[]>(File.ReadAllBytes(info.FullName),Map.Json);
        if(rows?.Length!=Repertoire.All.Length)return false;
        for(int n=0;n<rows.Length;n++)
        {
            var clip=Repertoire.All[n];
            if(rows[n] is not { } row || row.Id!=clip.Id || row.Count!=clip.Length || row.Ms!=Press.Timing(clip,Directions))return false;
            var folder=new DirectoryInfo(Path.Combine(root,"animations",clip.Id));
            if(!folder.Exists || folder.Attributes.HasFlag(FileAttributes.ReparsePoint))return false;
            var seen=new bool[clip.Length];int count=0;long total=0;
            foreach(var file in folder.EnumerateFiles())
            {
                if(file.Attributes.HasFlag(FileAttributes.ReparsePoint) || file.Length<33 || file.Length>4194304)return false;
                string name=file.Name;
                if(name.Length<12)return false;
                int split=name.IndexOf('_',6);
                if(split<7 || !int.TryParse(name.AsSpan(6,split-6),out int i) || (uint)i>=clip.Length || seen[i] ||
                   name!=$"frame_{i}_{row.Ms}.png")return false;
                seen[i]=true;total+=file.Length;count++;
            }
            if(total!=row.Bytes || count!=clip.Length)return false;
        }
        return true;
    }

    IEnumerable<string> Locations(string home,string cache)
    {
        string local=UserFolder(cache);
        string[] copies=[];
        try
        {
            if(Directory.Exists(local))
                copies=Directory.GetDirectories(local,"ready-*").OrderByDescending(Path.GetFileName).Take(12).ToArray();
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        foreach(string root in copies)yield return root;
        yield return Installed(home);
    }

    internal string Resolve()=>Resolve(Home,Cache);
    internal string Resolve(string home,string cache)=>Locations(home,cache).FirstOrDefault(Complete)??"";

    // 生成时逐段回读；换装时核对全部目录、菜单和待机帧，其余序列由播放器按需加载。
    LocalPack Open(string root,CancellationToken ct,bool verifyFrames=false)
    {
        if(!Complete(root))throw new InvalidDataException("内置角色尚未准备好。");
        var pack=HarborPanel.CheckAnimation(root);
        if(pack.Menu.Count!=Repertoire.All.Length || Repertoire.Main.Any(c=>pack.Binding(c.Cue)!=c.Id))
            throw new InvalidDataException("动作菜单或活动绑定不完整。");
        ct.ThrowIfCancellationRequested();
        if(!verifyFrames)return pack;
        foreach(var clip in Repertoire.All)
        {
            ct.ThrowIfCancellationRequested();
            var series=pack.Read(clip.Id);
            if(series==null || series.Frames.Length!=clip.Length)throw new InvalidDataException($"{clip.Title}缺帧。");
        }
        return pack;
    }

    // 精简安装包也可直接离线使用：只在选择时补齐缺少的成品，不覆盖损坏目录或外部包。
    internal LocalPack Prepare(string home,string cache,IProgress<Meter>? progress,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        foreach(var path in Locations(home,cache))
        {
            try {return Open(path,ct);}
            catch(Exception e) when(e is IOException or InvalidDataException or UnauthorizedAccessException){}
        }
        var folder=UserFolder(cache);
        Directory.CreateDirectory(folder);
        var destination=Path.Combine(folder,"ready-"+DateTime.UtcNow.Ticks+"-"+Guid.NewGuid().ToString("N")[..8]);
        return Bake(destination,progress,ct);
    }

    // 和制作页共用同一个逐帧渲染器。整包验证、实际播放器读取和取消检查都在发布成品前完成。
    internal LocalPack Bake(string destination,IProgress<Meter>? progress,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var parent=Directory.GetParent(destination)??throw new InvalidDataException("角色目录无效。");
        Directory.CreateDirectory(parent.FullName);
        var temp=Path.Combine(parent.FullName,".preparing-"+Guid.NewGuid().ToString("N"));
        try
        {
            var result=Press.Render(Art,Directions,"all",temp,progress,ct);
            if(!result.Blinks || result.Binding?.Actor is not {Paddles:false,Swim:false,Speak:true} ||
               result.Results.Length!=Repertoire.All.Length)
                throw new InvalidDataException(Name+"的手势或表情校验未通过。");
            File.WriteAllBytes(Path.Combine(temp,"原画.png"),Asset(Id,".png"));
            File.WriteAllBytes(Path.Combine(temp,"预览.html"),Asset(Id,".html"));
            Directory.CreateDirectory(Path.Combine(temp,"pet"));
            File.WriteAllText(Path.Combine(temp,"pet",Id+".lps"),"petname#"+Name);
            File.WriteAllText(Path.Combine(temp,"file",Receipt),Stamp);
            _=Open(temp,ct,true);
            ct.ThrowIfCancellationRequested();
            Directory.Move(temp,destination);
            return HarborPanel.CheckAnimation(destination);
        }
        finally
        {
            if(Directory.Exists(temp))
                try {Directory.Delete(temp,true);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
