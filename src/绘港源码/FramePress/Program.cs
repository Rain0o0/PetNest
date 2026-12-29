using System.Text;
using PetNest.Frames;
Console.OutputEncoding=new UTF8Encoding(false);
using var cancel=new CancellationTokenSource();
Console.CancelKeyPress+=(_,e)=>{e.Cancel=true;cancel.Cancel();};
try
{
    switch(args)
    {
        case ["prepare",var picture,var path]:
            var p=Portrait.Load(picture);
            using(var dest=new FileStream(path,FileMode.CreateNew,FileAccess.Write))dest.Write(p.Reference);
            Console.WriteLine("已保存定位参考图："+Path.GetFullPath(path));break;
        case ["prompt",var folder]:
            Kit.Write(folder,false);
            Console.WriteLine("已保存提示词和动作表："+Path.GetFullPath(folder));break;
        case ["fill",var input,var path]:
            var expanded=Map.Parse(ReadPlan(input)).Extend();
            using(var dest=new FileStream(path,FileMode.CreateNew,FileAccess.Write))dest.Write(Encoding.UTF8.GetBytes(expanded.Save()));
            Console.WriteLine("已用本地模板补齐动作组："+Path.GetFullPath(path));break;
        case ["render",var picture,var plan,var dir,var mode]:
            var m=plan=="local"?Map.Local:Direction.Ensure(ReadPlan(plan),mode);
            var output=Press.Render(Portrait.Load(picture),m,mode,dir,ct:cancel.Token);
            Console.WriteLine("已生成 "+output.Summary);
            if(!output.Blinks)Console.WriteLine(output.Expression);
            Console.WriteLine(Path.Combine(output.Folder,"预览.html"));break;
        case ["check",var dir,var mode]:
            var report=Press.Validate(dir,mode,cancel.Token);
            Console.WriteLine("检查通过 "+report.Summary);break;
        default:
            Console.WriteLine("""
FramePress · PetNest 序列帧工具
  prepare 原画文件 新参考图.png
  prompt 新目录
  fill 单段方案.json 新完整方案.json
  render 原画文件 方案.json或local 新目录 a053或core或all
  check 动画包目录 a053或core或all
按 Ctrl+C 停止。未完成的动画不会替换已有文件。
""");
            return args.Length==0 || args is ["help"]?0:2;
    }
    return 0;
}
catch(OperationCanceledException){Console.Error.WriteLine("已停止。");return 130;}
catch(Exception ex){Console.Error.WriteLine(ex.GetBaseException().Message);return 1;}

static string ReadPlan(string path)
{
    if(new FileInfo(path).Length>131072)throw new InvalidDataException("方案超过 128 KiB，请选择 rig.json。");
    return File.ReadAllText(path,Encoding.UTF8);
}
