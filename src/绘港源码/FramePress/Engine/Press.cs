using System.Drawing;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Globalization;

namespace PetNest.Frames;

internal sealed record Meter(int Done,int Total,string Action);
internal sealed record Series(string Id,string Title,int Count,int Ms,long Bytes,double Peak,double Join);
internal sealed record Output(string Folder,Series[] Results)
{
    internal Map? Applied {get;init;}
    internal bool Blinks {get;init;}
    internal Skeleton? Binding {get;init;}
    internal string Style=>Binding?.Actor?.Kind??"轻动态";
    internal string Expression=>Blinks?"":Applied?.Eyes is {Length:0}?"已关闭眨眼。":"没有识别出完整的双眼，保留原画表情。";
    internal int Total=>Results.Sum(x=>x.Count);
    internal string Summary=>$"{Results.Length} 个动作 · {Total:N0} 帧 · {Results.Sum(x=>x.Bytes)/(1024d*1024):0.0} MiB";
}

internal static partial class Press
{
    internal const string Work="a053";
    internal const string PlanName="rig.json";
    internal const string Menu="action-menu.json";
    internal static int Timing(Clip clip,Map plan)=>(int)Math.Round(clip.Ms/plan.Tune(clip).Speed);
    internal static string MenuText(IEnumerable<Clip> clips)
    {
        var menu=new{categories=clips.GroupBy(x=>x.Group).Select(g=>new{name=g.Key,actions=g.Select(a=>new{id=a.Id,name=a.Title})})};
        return JsonSerializer.Serialize(menu,Map.Json);
    }
    internal static string Destination(string path)
    {
        string result=Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if(File.Exists(result)||Directory.Exists(result))throw new IOException("输出位置已存在，请另起一个文件夹名。");
        if(Path.GetDirectoryName(result) is not string parent||!Directory.Exists(parent))throw new DirectoryNotFoundException("请选择已有的上级目录。");
        if(new Uri(result).IsUnc)throw new IOException("请先保存到本机磁盘。");
        return result;
    }

    // 一个动作一个独立绑定器，帧号始终按时间递增。只有全部回读通过后才把临时目录改为成品名。
    internal static Output Render(Portrait portrait,Map map,string mode,string dest,IProgress<Meter>? progress=null,CancellationToken ct=default)
    {
        Clip[] clips=Repertoire.Select(mode);
        string final=Destination(dest);
        string temp=Path.Combine(Path.GetDirectoryName(final)!,".petnest-"+Guid.NewGuid().ToString("N"));
        int completed=0,total=clips.Sum(c=>c.Length);
        ct.ThrowIfCancellationRequested();
        Directory.CreateDirectory(temp);
        try
        {
            var binding=new Skeleton(portrait,map);
            if(map.Stage=="hands" && (map.Hands?.Length!=2 || binding.Actor==null || binding.Actor.Paddles || binding.Actor.Swim))
                throw new InvalidDataException("双手需要自然垂在身体两侧。请框住手掌而不是袖口；双手交叠或拿着东西时，选「轻动态」。");
            map=binding.Plan with {Stage=binding.Plan.Stage??"auto"};
            var options=new ParallelOptions{MaxDegreeOfParallelism=MinThreads(),CancellationToken=ct};
            Parallel.ForEach(clips,options,clip=>
            {
                string where=Path.Combine(temp,"animations",clip.Id);
                Directory.CreateDirectory(where);
                var skin=new Rig(binding);
                int time=Timing(clip,map);
                for(int i=0;i<clip.Length;i++)
                {
                    ct.ThrowIfCancellationRequested();
                    byte[] frame;
                    try
                    {
                        using var image=skin.Frame(clip,i);
                        frame=Portrait.Png(image);
                    }
                    catch(System.Runtime.InteropServices.ExternalException ex)
                    {
                        throw new InvalidDataException($"{clip.Key} 第 {i} 帧绘制失败：{ex.Message}",ex);
                    }
                    File.WriteAllBytes(Path.Combine(where,$"frame_{i}_{time}.png"),frame);
                    int current=Interlocked.Increment(ref completed);
                    if(current==total || current%Math.Max(1,total/150)==0)
                        progress?.Report(new Meter(current,total,clip.Title));
                }
            });
            ct.ThrowIfCancellationRequested();
            string folder=Path.Combine(temp,"file");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,Menu),MenuText(clips));
            File.WriteAllText(Path.Combine(folder,PlanName),map.Save());
            progress?.Report(new Meter(total,total,"检查动作与接缝"));
            var report=Validate(temp,mode,ct);
            File.WriteAllText(Path.Combine(folder,"check.json"),JsonSerializer.Serialize(report.Results,Map.Json));
            File.WriteAllText(Path.Combine(temp,"预览.html"),Preview.Html(report,clips));
            ct.ThrowIfCancellationRequested();
            Directory.Move(temp,final);
            return report with {Folder=final,Applied=map,Binding=binding,Blinks=binding.Masks.Length==2};
        }
        catch(AggregateException e) when(e.Flatten().InnerExceptions.Count>0)
        {System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.Flatten().InnerExceptions[0]).Throw();throw;}
        finally
        {
            if(Directory.Exists(temp) && Path.GetDirectoryName(temp)==Path.GetDirectoryName(final) &&
               Path.GetFileName(temp).StartsWith(".petnest-",StringComparison.Ordinal))
                try {Directory.Delete(temp,true);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    static int MinThreads()=>Math.Clamp(Environment.ProcessorCount/3,1,3);

    internal static Output Validate(string dir,string mode,CancellationToken ct=default)
    {
        var clips=Repertoire.Select(mode);
        var idSet=clips.Select(c=>c.Id).ToHashSet();
        var frames=Path.Combine(dir,"animations");
        if(!Directory.Exists(frames))throw new InvalidDataException("找不到 animations。请选择动画包根目录。");
        var paths=Directory.GetDirectories(frames);
        if(paths.Length!=clips.Length || !idSet.SetEquals(paths.Select(x=>Path.GetFileName(x)!)))
            throw new InvalidDataException("动作目录与所选范围不符。试做请用对应编号检查，整包需含 a057。");
        string menu=Path.Combine(dir,"file",Menu);
        if(!File.Exists(menu) || new FileInfo(menu).Length>2000000)throw new InvalidDataException("点播菜单缺失或太大。");
        using var doc=JsonDocument.Parse(File.ReadAllBytes(menu));
        var all=doc.RootElement.GetProperty("categories").EnumerateArray().SelectMany(c=>
            c.GetProperty("actions").EnumerateArray().Select(a=>(id:a.GetProperty("id").GetString(),name:a.GetProperty("name").GetString(),group:c.GetProperty("name").GetString()))).ToArray();
        if(all.Length!=clips.Length || !clips.All(c=>all.Count(a=>a.id==c.Id && a.name==c.Title && a.group==c.Group)==1))
            throw new InvalidDataException("菜单里有缺失、重名或错配的动作。");
        string planFile=Path.Combine(dir,"file",PlanName);
        if(!File.Exists(planFile) || new FileInfo(planFile).Length>131072)throw new InvalidDataException("缺少定位方案，或 rig.json 超过 128 KiB。");
        var plan=Direction.Ensure(File.ReadAllText(planFile),mode);
        if(plan.Stage==null)clips=clips.Select(c=>Repertoire.Legacy.Single(x=>x.Id==c.Id)).ToArray();
        var result=new Series[clips.Length];
        Parallel.For(0,clips.Length,new ParallelOptions{CancellationToken=ct,MaxDegreeOfParallelism=MinThreads()},i=>
            result[i]=CheckSeries(Path.Combine(frames,clips[i].Id),clips[i],Timing(clips[i],plan),ct));
        return new Output(dir,result);
    }

    [GeneratedRegex(@"\Aframe_([0-9]{1,5})_([0-9]{2,4})\.png\z")]
    private static partial Regex Numbered();
    static Series CheckSeries(string dir,Clip clip,int expected,CancellationToken ct)
    {
        InvalidDataException Issue(string reason)=>new($"{clip.Key}：{reason}");
        if(File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint))throw Issue("动作目录不能是快捷链接。");
        string?[] files=new string[clip.Length];int duration=0;long size=0;
        foreach(string file in Directory.EnumerateFiles(dir))
        {
            Match m=Numbered().Match(Path.GetFileName(file));
            if(!m.Success)throw Issue("文件名不符合 frame_序号_毫秒.png。");
            int n=int.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture),ms=int.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture);
            if(n>=files.Length || files[n]!=null || ms<10 || duration!=0 && ms!=duration || Path.GetFileName(file)!=$"frame_{n}_{ms}.png")
                throw Issue("帧号或时长不符。");
            files[n]=file;duration=ms;
        }
        if(files.Any(x=>x==null))throw Issue("缺少帧。");
        if(duration!=expected)throw Issue("帧时长与定位方案不符。");
        int[]? last=null,first=null;double peak=0;var changes=new double[files.Length];
        for(int n=0;n<files.Length;n++)
        {
            ct.ThrowIfCancellationRequested();
            var info=new FileInfo(files[n]!);
            if(info.Length is <33 or >4194304 || info.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw Issue($"第 {n} 帧不是有效文件。");
            size+=info.Length;
            using var stream=info.OpenRead();
            var header=new byte[24];stream.ReadExactly(header);stream.Position=0;
            if(!header.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) ||
               !header.AsSpan(16,8).SequenceEqual(new byte[]{0,0,1,128,0,0,1,128}))
                throw Issue($"第 {n} 帧需为 384 × 384 PNG。");
            using var bitmap=new Bitmap(stream);
            if(bitmap.Width!=384 || bitmap.Height!=384)throw Issue($"第 {n} 帧尺寸有误。");
            var px=Portrait.Read(bitmap);
            int visible=0,transparent=0;
            for(int j=0;j<px.Length;j++)
            {
                int a=(int)((uint)px[j]>>24);
                if(a>40)visible++;
                if(a==0)transparent++;
            }
            if(visible<120 || transparent<2000)throw Issue($"第 {n} 帧没有主体或透明背景。");
            if(last!=null)peak=Math.Max(peak,changes[n]=Delta(last,px));
            first??=px;last=px;
        }
        double join=Delta(last!,first!);
        changes[0]=join;
        var typical=changes.Order().ElementAt(changes.Length*3/4);
        if(peak>Math.Max(.095,typical*5.2))throw Issue($"第 {Array.IndexOf(changes,peak)} 帧变化过大，请检查是否混入其他动作。");
        if(peak<.00001)throw Issue("整段动作静止。请检查原图和定位。");
        if(join>Math.Max(.035,peak*1.9))throw Issue("首尾变化过大，请减小动作幅度。");
        return new Series(clip.Id,clip.Title,files.Length,duration,size,Math.Round(peak,5),Math.Round(join,5));
    }

    static double Delta(int[] a,int[] b)
    {
        long diff=0;
        for(int i=0;i<a.Length;i+=3)
        {
            int p=a[i],q=b[i];if(p==q)continue;
            diff+=Math.Abs((p&255)-(q&255))+Math.Abs((p>>8&255)-(q>>8&255))+
                Math.Abs((p>>16&255)-(q>>16&255))+Math.Abs((p>>24&255)-(q>>24&255));
        }
        return diff/(a.Length/3d*1020);
    }
}
