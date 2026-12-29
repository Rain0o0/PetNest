using System.IO;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Net.Http;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Text.Json;
using Microsoft.Win32;
using PetNest.Frames;
using RigMap=PetNest.Frames.Map;
using FrameOutput=PetNest.Frames.Output;
using FramePress=PetNest.Frames.Press;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static readonly ConditionalWeakTable<Window,FrameStudio> studios=new();
    internal static FrameStudio WorkshopFor(Window host)=>studios.GetValue(host,w=>new FrameStudio(w));

    // 制作页属于当前窗口。任务只读一张已选立绘，成功后也要由用户另行启用。
    internal sealed partial class FrameStudio
    {
        readonly Window host;
        internal FrameModel Model=new();
        internal PetNest.Frames.Portrait? Photo;
        internal RigMap? Plan;
        internal HttpMessageHandler? Transport { get; set; }
        internal FrameOutput? Output;
        internal string Destination;
        internal string Message="",FileLabel="";
        internal string ClipId="a053";
        internal string? Tested;
        internal bool FromModel,Complete,External,Extended,Local=true,ShowModel,Failed,Short,Editing;
        internal CancellationTokenSource? Active;
        internal Task Running=Task.CompletedTask;
        internal bool DarkCanvas;
        internal int Position;
        internal bool Stopped;
        internal string Address="",ModelName="";
        Meter? meter;
        Action? report;
        Action? stopPlay;
        bool Here=>CurrentResource(host)==ResourcePart.Maker && !Sunrise.Read<bool>(host,"disposed");
        internal FrameStudio(Window w)
        {
            host=w;
            string profile=Sunrise.Read<string>(w,"profile");
            Destination=Sunrise.Read<bool>(w,"demo")?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PetNest","画室"):Path.Combine(profile,"画室");
            try{Model=LoadDirector(w);Local=!Model.Configured;}
            catch(InvalidDataException ex){Notice(ex.Message,true);}
            w.Closed+=(_,_)=>Leave();
        }
        internal void Leave()
        {
            Active?.Cancel();stopPlay?.Invoke();stopPlay=null;report=null;
            ShowModel=false;Editing=false;draft=null;
        }
        internal void Notice(string text,bool error=false)
        {
            Message=text;Failed=error;report?.Invoke();
        }
        internal void Show()
        {
            if(Here)RenderSettings(host);
        }
        internal void Start(Func<CancellationToken,Task> work)
        {
            if(Active!=null)return;
            Running=Run(work);
        }
        static string Problem(Exception ex)
        {
            if(ex is AggregateException all)ex=all.Flatten().InnerExceptions[0];
            return ex switch
            {
                InvalidDataException=>ex.Message,
                UnauthorizedAccessException=>"无法访问这个位置。请选择本机可读写的文件夹。",
                FileNotFoundException or DirectoryNotFoundException=>"找不到文件。请检查原画或输出目录是否已移动。",
                IOException=>"读写文件失败。请检查文件是否被占用，以及磁盘是否还有空间。",
                _=>"制作未完成。请检查立绘和定位文件，再试做一个动作。"
            };
        }
        async Task Run(Func<CancellationToken,Task> work)
        {
            using var cancel=new CancellationTokenSource();
            Active=cancel;meter=null;Failed=false;Message="";
            try
            {
                Show();
                await work(cancel.Token);
            }
            catch(OperationCanceledException){Notice("已停止。");}
            catch(Exception ex){Notice(Problem(ex),true);}
            finally{Active=null;meter=null;Show();}
        }
        internal void InvalidatePlan()
        {
            Plan=null;Output=null;Tested=null;draft=null;Extended=External=FromModel=Complete=false;Position=0;Stopped=false;Editing=false;
        }
        internal void SelectImage(string path)
        {
            Start(async ct=>{
                Notice("正在读取立绘…");
                var portrait=await Task.Run(()=>PetNest.Frames.Portrait.Load(path),ct);
                ct.ThrowIfCancellationRequested();
                if(Photo?.Id==portrait.Id)
                {
                    FileLabel=Path.GetFileName(path);Photo=portrait;
                    Notice(Plan==null?"": "图片未变，沿用现有定位。");return;
                }
                if(External)Local=true;
                InvalidatePlan();FileLabel=Path.GetFileName(path);Photo=portrait;
                Notice(portrait.Removed?"已去掉纯色背景，请核对轮廓。":"");
            });
        }
        internal void Import(string path)
        {
            if(Photo==null){Notice("请先选定位方案对应的立绘。",true);return;}
            try
            {
                if(new FileInfo(path).Length>131072)throw new InvalidDataException("方案超过 128 KiB。请选择 rig.json，不要选点播菜单。");
                var setup=RigMap.Parse(File.ReadAllText(path));
                InvalidatePlan();External=true;Local=false;Plan=setup;
                Complete=RigMap.Groups.All(setup.Motions.ContainsKey);
                if(!Complete && !Ready(ClipId))
                {
                    var first=Repertoire.All.FirstOrDefault(c=>setup.Motions.ContainsKey(c.Id))??Repertoire.All.FirstOrDefault(c=>setup.Motions.ContainsKey(RigMap.Group(c)));
                    if(first!=null)ClipId=first.Id;
                }
                Notice(Complete?"已导入定位和六组动作。":"只导入了部分动作。可用模板补齐，保留试做效果。");Show();
            }
            catch(Exception ex){Notice(Problem(ex),true);}
        }
        internal void FillMotions()
        {
            if(Active!=null || Plan==null || Complete)return;
            Plan=Plan.Extend();Extended=Complete=External=true;FromModel=false;Local=false;
            Notice("已补齐其余动作，生成整包不再请求模型。");Show();
        }
        internal bool Ready(string scope)
        {
            if(Plan==null)return false;
            if(Complete)return true;
            if(scope is "all" or "core")return false;
            return Plan.Motions.ContainsKey(RigMap.Group(Repertoire.One(scope))) || Plan.Motions.ContainsKey(scope);
        }
        internal bool Request(string scope)=>!Local && !External && !Ready(scope);
        internal void Commit(FrameModel model)
        {
            SaveDirector(host,model);
            if(Model!=model || Local || External)InvalidatePlan();
            Model=model;Local=!model.Configured;ShowModel=false;
            Notice(Local?"已切换到本地模板。":"动画模型已保存。");Show();
        }
        internal void Produce(bool sample)
        {
            if(Active!=null || ShowModel || Editing)return;
            string mode=sample?ClipId:Short?"core":"all";
            if(Photo is not { } img){Notice("先选一张立绘。",true);return;}
            if(External && !Ready(mode)){Notice("这份方案没有所需的动作参数。请重新导入，或换用本地模板。",true);return;}
            if(Request(mode) && !Model.Configured){EditModel();return;}
            if(Quiet(host)){Notice("锁屏或隐私模式下已暂停制作。",true);return;}
            Start(async ct=>
            {
                string goal=Path.Combine(Destination,(sample?"试做-"+mode:"动画包")+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..6]);
                Directory.CreateDirectory(Destination);
                _=FramePress.Destination(goal);
                string probe=Path.Combine(Destination,".write-"+Guid.NewGuid().ToString("N"));
                using(var check=new FileStream(probe,FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose))check.WriteByte(1);
                ct.ThrowIfCancellationRequested();
                var oldPlan=Plan;
                var setup=Plan??RigMap.Local;
                if(Request(mode))
                {
                    Notice("正在定位角色…");
                    var fresh=await Model.Ask(img,mode,ct,Transport);
                    ct.ThrowIfCancellationRequested();
                    if(oldPlan!=null && FromModel)
                    {
                        var merged=new Dictionary<string,Acting>(fresh.Motions);
                        foreach(var pair in oldPlan.Motions)merged[pair.Key]=pair.Value;
                        setup=oldPlan with {Motions=merged};
                    }
                    else setup=fresh;
                    Plan=setup;FromModel=true;
                    Complete=RigMap.Groups.All(setup.Motions.ContainsKey);
                }
                else if(Local){Plan=setup;Complete=true;}
                if(Quiet(host))throw new OperationCanceledException();
                Notice("正在绘制序列帧…");
                var callback=new Progress<Meter>(m=>{
                    if(Active?.Token!=ct || ct.IsCancellationRequested || meter!=null && meter.Done>m.Done)return;
                    meter=m;report?.Invoke();
                });
                var made=await Task.Run(()=>FramePress.Render(img,setup,mode,goal,callback,ct),ct);
                Plan=made.Applied??setup;
                Output=made;Tested=mode;Position=0;Stopped=false;
                if(!made.Results.Any(s=>s.Id==ClipId))ClipId=FramePress.Work;
                Notice(made.Style+"　"+made.Summary+(made.Blinks?"":"　"+made.Expression));
            });
        }
        internal void EditModel()
        {
            ShowModel=true;Address=Model.Endpoint;ModelName=Model.Name;Notice("");Show();
        }
        internal void Use()
        {
            if(Output==null || Tested is not ("core" or "all") || Active!=null || Quiet(host))return;
            var made=Output;
            string mode=Tested;
            Start(async ct=>
            {
                Notice("正在检查整包…");
                var pack=await Task.Run(()=>{
                    FramePress.Validate(made.Folder,mode,ct);
                    return CheckAnimation(made.Folder);
                },ct);
                ct.ThrowIfCancellationRequested();
                if(!Here || Quiet(host))throw new OperationCanceledException();
                UseAnimation(host,pack);
                Notice("已换上新动画。");
            });
        }
        internal void Export(string parent)
        {
            string path=Path.Combine(parent,"PetNest 动画工具-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Kit.Write(path,true);
            Notice("工具和提示词已保存到 "+path);
        }
        void Folder(bool kit)
        {
            var choose=new OpenFolderDialog {Title=kit?"选择保存工具和提示词的位置":"选择输出目录",AddToRecent=false};
            if(choose.ShowDialog(host)!=true || !Here)return;
            if(kit)Export(choose.FolderName);
            else {Destination=choose.FolderName;Notice("");Show();}
        }
        void Open(bool plan)
        {
            var choose=new OpenFileDialog{Title=plan?"选择模型给出的定位方案":"选择单张角色立绘",Filter=plan?"动作方案|*.json":"PNG 或 JPEG|*.png;*.jpeg;*.jpg",AddToRecent=false};
            if(choose.ShowDialog(host)!=true || !Here)return;
            if(plan)Import(choose.FileName);else SelectImage(choose.FileName);
        }
        void Browse()
        {
            string folder=Output?.Folder??Destination;
            if(!Directory.Exists(folder)){Notice("找不到动画目录。请检查文件是否已移动。",true);return;}
            Process.Start(new ProcessStartInfo(Path.GetFullPath(folder)){UseShellExecute=true});
        }
    }
}
