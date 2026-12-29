using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Domain;
using PetNest.Harbor;
using PetNest.Infrastructure;
using PetNest.Providers;

namespace Harbor.Check;

internal sealed partial class Screen
{
    // 在独立桌面执行真实候选流程，模型传输只接内存响应。检查出发和送达两次避让。
    internal static int LiveDelivery(string folder)
    {
        _=PreviewApplication();
        var dispatcher=Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
        using var db=new Store(":memory:");
        var model=new Companion(Handbook.Load(),db,new Clock());
        var prefs=new Settings{GuideDone=true,Top=false,SkinKey="builtin",Chat=CloudFixture,
            Initiative=new InitiativeOptions{Enabled=true,Quiet=false}};
        var pet=new PetWindow(model,prefs,null){ShowActivated=false,ShowInTaskbar=false};
        var host=new Studio(model,pet,prefs,true,()=>{},folder);
        T Field<T>(string name)=>Sunrise.Read<T>(host,name);
        void Set(string name,object value)=>typeof(Studio).GetField(name,Private)!.SetValue(host,value);
        var time=Field<Initiative>("schedule");
        var session=Field<DialogSession>("session");
        var timer=Field<DispatcherTimer>("candidate");
        var mock=new PushHttp();
        var remote=new ModelGateway(mock);
        var old=Field<ModelGateway>("gateway");
        Set("gateway",remote);
        typeof(DialogSession).GetFields(Private).Single(x=>x.FieldType==typeof(IModelGateway)).SetValue(session,remote);
        old.Dispose();
        Task Fire(bool simulate=false)
        {
            if(!simulate)
            {
                timer.Stop();
                typeof(Initiative).GetProperty("Next")!.SetValue(time,DateTimeOffset.Now.AddMilliseconds(-200));
            }
            return (Task)typeof(Studio).GetMethod("Decide",Private)!.Invoke(host,[simulate])!;
        }
        string Wait(Task task)
        {
            var start=Environment.TickCount64;
            while(!task.IsCompleted && Environment.TickCount64-start<7000)
            {
                dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
                Thread.Sleep(3);
            }
            Require(task.IsCompleted,"timed out in Studio.Decide");
            task.GetAwaiter().GetResult();
            return Field<string>("lastDecision");
        }
        void Skip(string why,bool dry=false)
        {
            var requests=mock.Sent.Count;
            var note=Wait(Fire(dry));
            Require(note.Contains(why) && mock.Sent.Count==requests && db.Turns(prefs.Chat.Route).Count==0,"gate: "+why+" got "+note);
        }
        string Reply(string content)=>JsonSerializer.Serialize(new {choices=new[]{new {message=new{role="assistant",content},finish_reason="stop"}}});
        try
        {
            Require(!Field<bool>("allowAutomaticCloud") && !Field<bool>("autoScreen") && prefs.Voice.Mode==SpeechMode.Off,"unsafe launch");
            Skip("已隐藏");
            pet.Show();
            dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
            Skip("尚未填写密钥");
            remote.SetCloudKey(Guid.NewGuid().ToString("N"),prefs.Chat.Endpoint);
            int hour=DateTimeOffset.Now.Hour;
            prefs.Initiative=prefs.Initiative with{Quiet=true,QuietStart=hour,QuietEnd=(hour+2)%24};
            Skip("安静时段");
            prefs.Initiative=prefs.Initiative with{Quiet=false};
            Set("draft","正在输入");
            Skip("正在输入");
            Set("draft","");
            model.StartFocus();
            Skip("专注");
            model.StopFocus();
            model.Start(model.Book.Focus);
            Skip("专注");
            model.Pause();
            model.Stop(model.Current!.Key);
            Skip("满足主动搭话条件",true);
            mock.Pending.Enqueue(new ByteSlice(Reply("[安静]")));
            var silent=Wait(Fire());
            Require(mock.Sent.Count==1 && time.Ignored==0 && db.Turns(prefs.Chat.Route).Count==0 && silent.Contains("安静"),"silence: "+silent);
            var delayed=new PauseAfter("",Reply("一会儿再聊今天的天气。"));
            mock.Pending.Enqueue(delayed);
            var held=Fire();
            Require(!held.IsCompleted && session.Automatic,"mock should pause");
            Set("draft","准备问个问题");
            delayed.Resume.SetResult();
            Wait(held);
            Require(time.Ignored==0 && db.Turns(prefs.Chat.Route).Count==0,"automatic message interrupted a draft");
            Set("draft","");
            delayed=new PauseAfter("",Reply("先聊两句。"));
            mock.Pending.Enqueue(delayed);
            held=Fire();
            model.Start(model.Book.Jobs["runner"]);
            delayed.Resume.SetResult();
            Wait(held);
            Require(time.Ignored==0 && db.Turns(prefs.Chat.Route).Count==0,"automatic message interrupted a job");
            Skip("打工时不打扰");
            model.Pause();
            model.Stop(model.Current!.Key);
            mock.Pending.Enqueue(new ByteSlice(Reply("路过码头时，白帆已经升起来了。")));
            string result=Wait(Fire());
            Require(mock.Sent.Count==4 && time.Ignored==1 && db.Turns(prefs.Chat.Route) is [{Automatic:true,Photo:false,Body:"路过码头时，白帆已经升起来了。"}],"delivery: "+result);
            var messages=mock.Sent[^1].GetProperty("messages");
            var prompt=messages[messages.GetArrayLength()-1];
            Require(!mock.Sent.Any(item=>item.ToString().Contains("image_url")) &&
                messages[0].GetProperty("role").GetString()=="system" &&
                messages[0].GetProperty("content").GetString()!.Contains("主动搭话") &&
                prompt.GetProperty("role").GetString()=="user" && prompt.GetProperty("content").GetString()!.Contains("小镇近况"),"automatic role split");
            Console.WriteLine("PASS Studio.Decide: no extra cloud gate, hidden/key/quiet/draft/solo/shared blocks, dry run and silence, blocked in flight on draft and work, one delivered, system + event user, no screenshot, mock transport.");
            return 0;
        }
        finally {host.Exit();pet.Close();}
    }
}
