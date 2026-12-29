using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows.Controls;
using System.Windows.Threading;
using PetNest.Frames;
using PetNest.Harbor;
using RigMap=PetNest.Frames.Map;

namespace Harbor.Check;

internal sealed partial class Screen
{
    sealed class DirectorStub : HttpMessageHandler
    {
        internal int Sent;
        internal bool Hold,Fail,Truncate;
        internal string Secret="";
        internal int Single,Full;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message,CancellationToken ct)
        {
            Sent++;
            Require(message.Method==HttpMethod.Post && message.RequestUri!.AbsoluteUri=="https://example.invalid/v1/chat/completions","route");
            Require(message.Headers.Authorization?.Parameter==Secret,"key routing");
            var s=await message.Content!.ReadAsStringAsync(ct);
            using var body=JsonDocument.Parse(s);
            var data=body.RootElement;var prompt=data.GetProperty("messages");
            Require(data.GetProperty("model").GetString()=="test-vision" && !s.Contains(Secret) && !s.Contains("角色私有") && prompt.GetArrayLength()==2,"model boundary");
            var first=prompt[0];var second=prompt[1];
            Require(first.GetProperty("role").GetString()=="system" && second.GetProperty("role").GetString()=="user" && first.GetProperty("content").GetString()==Direction.System,"role");
            var parts=second.GetProperty("content");
            Require(parts.GetArrayLength()==2 && parts[1].GetProperty("image_url").GetProperty("url").GetString()!.StartsWith("data:image/png;base64,"),"image");
            Require(data.GetProperty("max_tokens").GetInt32()==16384,"animation limit");
            bool single=parts[0].GetProperty("text").GetString()==Direction.Task("a053");
            if(single)Single++;else Full++;
            if(Hold)await Task.Delay(Timeout.Infinite,ct);
            if(Fail)return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            var plan=RigMap.Parse(SampleRig);
            if(single)
            {
                Require(parts[0].GetProperty("text").GetString()==Direction.Task("a053"),"wrong sample");
                plan=plan with {Motions=new(){{"work",plan.Motions["work"]}}};
            }
            else
            {
                Require(parts[0].GetProperty("text").GetString()==Direction.Task("core"),"wrong scope");
                plan=plan with{Head=[.6,.32,.31,.24]};
            }
            var json=JsonSerializer.Serialize(new{choices=new[]{new {message=new{content="<think>定位</think>\n\x60\x60\x60json\n"+plan.Save()+"\n\x60\x60\x60"},finish_reason=Truncate?"length":"stop"}}});
            return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json,Encoding.UTF8,"application/json")};
        }
    }
    internal static int WorkshopTest(string folder,bool dark)
    {
        _=PreviewApplication();
        using var screen=new Screen(folder,dark:dark,demo:false,writeSettings:true);
        screen.FolioStudio();
        return 0;
    }
    void FolioStudio()
    {
        var dispatcher=Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
        var state=HarborPanel.WorkshopFor(panel);
        var handler=new DirectorStub{Secret=Guid.NewGuid().ToString("N")};
        state.Transport=handler;
        void Wait(bool success=true)
        {
            var until=DateTime.UtcNow.AddSeconds(95);
            while(!state.Running.IsCompleted && DateTime.UtcNow<until)
            {
                dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));Thread.Sleep(6);
            }
            Require(state.Running.IsCompleted,"job stuck");
            state.Running.GetAwaiter().GetResult();
            Require(state.Failed!=success && state.Active==null,"result "+state.Message);
            Settle();
        }
        void Shot(string name,int w=968,int h=824)
        {
            Viewport.ScrollToTop();Settle(w,h);
            Picture(name,w,h);
        }
        Go(6);External();Hit("resources.look");Shot("looks");
        Hit("look.make");
        Require(Has("press.sample") && Has("press.build") && Has("press.model") && !Button("press.sample").IsEnabled,"empty studio");
        Shot("start");
        string art=Path.Combine(folder,"柚灯.png");
        File.WriteAllBytes(art,Finch());
        state.SelectImage(art);Wait();
        Require(state.Photo!=null && state.Local && state.Plan==null,"portrait");
        Hit("press.model");
        Box("press.address").Text="https://example.invalid/v1";
        Box("press.name").Text="test-vision";
        Settle(956,745);Viewport.ScrollToEnd();Picture("director",956,745);
        All<PasswordBox>(body).Single(b=>Id(b)=="press.key").Password=handler.Secret;
        var savedChat=prefs.Chat;
        Hit("press.save");
        Require(!state.Local && HarborPanel.LoadDirector(panel)==state.Model && !File.ReadAllText(Path.Combine(folder,"frame-press.json")).Contains(handler.Secret),"model not persisted");
        Require(FrameModel.Create(state.Model,"http://127.0.0.1:11434/v1","x","",false).Token=="","key crossed origin");
        Require(savedChat==prefs.Chat,"switched chat");
        handler.Fail=true;
        Hit("press.sample");Wait(false);Require(state.Output==null && state.Message.Contains("授权"),"auth failure");
        handler.Fail=false;handler.Truncate=true;
        Hit("press.sample");Wait(false);Require(state.Output==null && state.Message.Contains("上限"),"truncated plan");
        handler.Truncate=false;handler.Hold=true;
        Hit("press.sample");Hit("press.cancel");Wait();handler.Hold=false;
        Require(state.Output==null && handler.Sent==3,"cancelled call");
        Hit("press.sample");Wait();
        Require(state.Output?.Total==80 && !Has("press.use") && handler.Sent==4 && handler.Single==4,"single");
        Require(Has("press.fill"),"no template choice");
        var singlePlan=Path.Combine(state.Output!.Folder,"file","rig.json");
        state.SelectImage(art);Wait();
        Require(!state.Request("a053") && state.Output!=null && handler.Sent==4,"same art reset");
        Shot("test");Shot("small",772,602);Hit("press.next");Require(state.Stopped && state.Position==1,"step");
        var solo=All<CheckBox>(body).Single(b=>Id(b)=="press.solo");
        solo.IsChecked=true;solo.RaiseEvent(new System.Windows.RoutedEventArgs(CheckBox.ClickEvent));
        Require(handler.Sent==4 && state.Position==1 && !state.Failed,"solo preview");
        var seek=All<Slider>(body).Single(b=>Id(b)=="press.seek");
        seek.Value=80;
        Require(state.Position==79 && state.Stopped,"last frame");
        Hit("press.next");
        Require(state.Position==0 && seek.Value==1 && state.Stopped,"frame wrap");
        seek.Value=37;
        solo.IsChecked=false;solo.RaiseEvent(new System.Windows.RoutedEventArgs(CheckBox.ClickEvent));
        Require(state.Position==36 && handler.Sent==4 && !state.Failed,"restore props");
        Hit("press.face");Require(state.Stopped && state.Position==70,"blink frame");Shot("face");
        Hit("press.face");Hit("press.backdrop");Hit("press.adjust");Require(Has("press.accept"),"no editor");Shot("map");
        Hit("press.discard");Hit("press.sample");Wait();
        Require(handler.Sent==4,"retry spent tokens after successful tryout");
        var scope=All<ComboBox>(body).Single(b=>Id(b)=="press.scope");scope.SelectedIndex=1;
        Hit("press.build");Wait();
        Require(handler.Sent==5 && handler.Full==1 && state.Plan!.Head![0]==.438 && state.Output!.Results.Length==18 &&
            Has("press.use") && prefs.Assets==null,"failed full scope or anchor drift");
        Shot("done");
        Hit("press.use");Wait();
        Require(avatar.Animator.Pack.Ready && avatar.Animator.Pack.Menu.Count==18 && prefs.Assets==state.Output!.Folder,"not switched");
        var existing=state.Output!.Folder;
        if(!Has("press.local")){Go(6);External();Hit("resources.look");Hit("look.make");}
        Hit("press.local");
        state.Import(Path.Combine(existing,"file","rig.json"));
        Require(state.External && state.Complete,"manual plan");
        Hit("press.sample");Wait();Require(handler.Sent==5 && state.Output!.Total==80,"import sent HTTP");
        Hit("press.adjust");
        var check=All<CheckBox>(body).Single(b=>Id(b)=="press.blink");
        Require(check.IsChecked==true,"eyes default");
        check.IsChecked=false;check.RaiseEvent(new System.Windows.RoutedEventArgs(CheckBox.ClickEvent));
        Hit("press.accept");Hit("press.sample");Wait();
        Require(handler.Sent==5 && !Has("press.face") && !state.Output!.Blinks && state.Plan!.Eyes is {Length:0},"expression lock");
        Shot("locked");
        Hit("press.adjust");
        var style=All<ComboBox>(body).Single(b=>Id(b)=="press.style");
        Require(style.SelectedIndex==0,"automatic mode");
        style.SelectedIndex=2;
        Hit("press.accept");Hit("press.sample");Wait();
        Require(state.Output!.Style=="轻动态" && state.Output.Binding!.Actor==null && handler.Sent==5,"gentle mode");
        Hit("press.adjust");
        style=All<ComboBox>(body).Single(b=>Id(b)=="press.style");
        Require(style.SelectedIndex==2,"retained mode");
        style.SelectedIndex=0;
        Hit("press.accept");
        Hit("press.adjust");
        check=All<CheckBox>(body).Single(b=>Id(b)=="press.blink");
        Require(check.IsChecked==false,"locked form");
        check.IsChecked=true;check.RaiseEvent(new System.Windows.RoutedEventArgs(CheckBox.ClickEvent));
        Hit("press.accept");Hit("press.sample");Wait();
        Require(state.Output!.Blinks && Has("press.face") && handler.Sent==5,"resume blink");
        state.Import(singlePlan);Settle();
        Require(!Button("press.build").IsEnabled && Has("press.fill") && state.Ready("a053"),"partial import");
        Hit("press.fill");
        Require(!Has("press.fill") && state.Extended && state.Complete && Button("press.build").IsEnabled,"partial plan extend");
        Hit("press.build");Wait();
        Require(state.Output!.Results.Length==18 && handler.Sent==5,"offline extension sent extra request");
        string originalFolder=Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(singlePlan))!,"animations","a053");
        foreach(var file in Directory.GetFiles(originalFolder))Require(File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(Path.Combine(state.Output.Folder,"animations","a053",Path.GetFileName(file)))),"filled gesture drift");
        File.WriteAllBytes(Path.Combine(folder,"纯色底.png"),Finch(true));
        state.SelectImage(Path.Combine(folder,"纯色底.png"));Wait();
        Require(state.Local && !state.External && !state.Extended && state.Output==null && state.Plan==null,"new picture uploaded under an imported plan");
        Hit("press.model");Hit("press.clearKey");
        Require(HarborPanel.LoadDirector(panel).Token=="" && savedChat==prefs.Chat,"clear");
        Hit("press.back");Require(Has("look.make"),"back");
        Console.WriteLine("PASS workshop: offline mock service · one request/sample, 1 more for 18 actions, no extra fetch after tryout, JSON import or local fill, same pose, real activation, key isolation, 401, truncation, cancellation, seek, solo, wrap, blink, gentle mode.");
    }
}
