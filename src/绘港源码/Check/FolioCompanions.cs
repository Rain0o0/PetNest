using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Frames;
using PetNest.Harbor;
using PetNest.Application;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal static int BakeCharacters(string output)
    {
        string home=Path.GetFullPath(output);
        if(Directory.Exists(Path.Combine(home,StockRole.Folder)))throw new IOException("内置角色目录已存在。");
        foreach(var role in StockRole.All)
        {
            var test=role.Bake(role.Installed(home),null,CancellationToken.None);
            Require(test.Menu.Count==Repertoire.All.Length,"incomplete pack");
            var original=Portrait.Load(Path.Combine(test.Root,"原画.png"));
            var saved=Map.Parse(File.ReadAllText(Path.Combine(test.Root,"file","rig.json")));
            Require(new Skeleton(original,saved).Plan.Save()==saved.Save(),"reusable rig "+role.Id);
            foreach(var c in Repertoire.Main)Require(test.Binding(c.Cue)==c.Id,"cue "+c.Key);
            Console.WriteLine($"PASS {role.Name} · {role.Link} · {test.Menu.Count} clips · {Repertoire.All.Sum(c=>c.Length)} frames · {role.Stamp}");
        }
        return 0;
    }

    internal static int CheckCharacters(string folder,bool dark)
    {
        _=PreviewApplication();
        using var screen=new Screen(folder,dark:dark,demo:false,writeSettings:true);
        screen.TryCharacters(dark);
        return 0;
    }

    void TryCharacters(bool dark)
    {
        var dispatcher=Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
        void Shot(string title,int width,int height)
        {
            Viewport.ScrollToTop();Settle(width,height);
            Picture(title,width,height);
        }
        string path=ExampleArt(Path.Combine(folder,"独立外观"));
        prefs.Assets=path;
        prefs.SkinKey=null;
        avatar.Animator.Replace(HarborPanel.CheckAnimation(path));
        var originalChat=prefs.Chat;
        var originalVoice=prefs.Voice;
        Go(6);External();Hit("resources.look");
        Shot("roles",970,830);
        Shot("roles-narrow",820,650);
        void Interrupted(bool leave)
        {
            var button=Button("look.stock.tide");
            Click(button);
            Require(!button.IsEnabled && Has("look.stock.cancel"),"switch did not start");
            Click(Button(leave?"resources.back":"look.stock.cancel"));
            var time=System.Diagnostics.Stopwatch.StartNew();
            while(!button.IsEnabled && time.Elapsed.TotalSeconds<12)
            {
                dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));Thread.Sleep(7);
            }
            Require(button.IsEnabled && prefs.Assets==path && avatar.Animator.Pack.Root==path,"interrupt changed active outfit");
            if(leave)Hit("resources.look");
        }
        Interrupted(false);
        Interrupted(true);
        Console.WriteLine("PASS cancel and leave during switch; still on external pack");
        foreach(var role in StockRole.All)
        {
            Require(Has("look.stock."+role.Id) && Content.Contains(role.Name) && Content.Contains(role.Trade),"inaccessible "+role.Name);
            var box=Button("look.stock."+role.Id);
            Require(VisibleIn(box,shell) && HitAt(box,shell),"clipped or obscured "+role.Id);
            var skeleton=new Skeleton(role.Art,role.Directions);
            Require(skeleton.Actor is {Speak:true,Swim:false,Paddles:false} && skeleton.Blinks && skeleton.Actor.IsCassia,"face, hands or speech "+role.Id);
            var manual=new Skeleton(role.Art,role.Directions with {Eyes=[]});
            Require(manual.Actor!=null && manual.Masks.Length==0 && !manual.Blinks,"hands depend on blink");
            Require(new Skeleton(role.Art,role.Directions with {Stage="soft"}).Actor==null,"soft mode lost");
            Require(new Skeleton(role.Art,role.Directions with {Hands=role.Directions.Eyes}).Actor==null,"face accepted as hand");
            Require(new Skeleton(role.Art,skeleton.Plan).Plan.Save()==skeleton.Plan.Save(),"landmark drift "+role.Id);
            var nap=Repertoire.One("a017");
            var eyelid=new Act(skeleton.Actor!,nap,Pose.At(nap,skeleton.Plan,.5));
            eyelid.BindBook();
            var disabled=new Act(manual.Actor!,nap,Pose.At(nap,manual.Plan,.5));
            disabled.BindBook();
            Require(eyelid.Close>.78 && disabled.Close==0,"eyelid track "+role.Id);
            Require(!string.IsNullOrEmpty(role.Resolve()),"run bake-companions in the test folder first");
            if(SystemParameters.ClientAreaAnimation)
            {
                var thumbnail=All<System.Windows.Controls.Image>(box).Single();
                var resting=thumbnail.Source;
                var hover=System.Diagnostics.Stopwatch.StartNew();
                box.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0)
                    {RoutedEvent=System.Windows.Input.Mouse.MouseEnterEvent});
                while(thumbnail.Source==resting && hover.Elapsed.TotalSeconds<4)
                {
                    dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));Thread.Sleep(7);
                }
                Require(thumbnail.Source!=resting && thumbnail.Source.IsFrozen,"no hover preview "+role.Id);
                box.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0)
                    {RoutedEvent=System.Windows.Input.Mouse.MouseLeaveEvent});
                Require(thumbnail.Source==resting && prefs.Assets!=role.Link,"hover changed outfit "+role.Id);
                Console.WriteLine("PASS hover and leave "+role.Name);
            }
            var began=System.Diagnostics.Stopwatch.StartNew();
            Hit("look.stock."+role.Id);
            while(prefs.Assets!=role.Link && began.Elapsed.TotalSeconds<12)
            {
                dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));Thread.Sleep(7);
            }
            var switchMs=began.ElapsedMilliseconds;
            Settle();
            Require(prefs.Assets==role.Link && prefs.SkinKey==null && Has("look.resume"),
                "switch "+role.Id+" failed "+Status+" State: "+Content[..Math.Min(Content.Length,280)]);
            var pack=avatar.Animator.Pack;
            Require(pack.Menu.Count==106 && pack.Root==role.Resolve(),"wrong pack");
            Require(Find<TextBlock>("SkinLabel").Text==role.Name,"wrong companion name: "+Find<TextBlock>("SkinLabel").Text);
            Require(originalVoice==prefs.Voice && originalChat==prefs.Chat,"switch changed chat or speech");
            string Resolve()=>(string)avatar.Animator.GetType().GetMethod("Resolve",Private)!.Invoke(avatar.Animator,null)!;
            foreach(var clip in Repertoire.Main)
            {
                avatar.Animator.SetCue(clip.Cue);
                Require(Resolve()==clip.Id,clip.Key+" "+Resolve());
            }
            foreach(var clip in Repertoire.All)
            {
                var frames=pack.Read(clip.Id);
                Require(frames?.Frames.Length==clip.Length && avatar.Animator.Preview(clip.Id) && Resolve()==clip.Id,"menu "+clip.Key);
                avatar.Animator.Preview(null);
            }
            using(var daily=new Screen(Path.Combine(folder,"day-"+role.Id),dark:dark,demo:false))
            {
                daily.avatar.Animator.Replace(pack);
                daily.VerifyActivityChain(pack);
            }
            avatar.Animator.SetCue("idle");
            var store=Path.Combine(folder,"settings.json");
            var saved=Settings.Read(store);
            Require(saved.Assets==role.Link && saved.SkinKey==null,$"persistent link {role.Id} {(File.Exists(store)?"saved":"absent")} {saved.Assets} {saved.SkinKey}");
            var restart=new PetWindow(pet,saved,folder);
            Require(restart.Animator.Pack.Ready && restart.Animator.Pack.Root==pack.Root && restart.Animator.Pack.Menu.Count==106,"restart "+role.Id);
            restart.Close();
            Shot("selected-"+role.Id,916,730);
            Console.WriteLine($"PASS {role.Name}: switch + 18 cues + 106 previews + restart; external retained; voice and chat unchanged (switch {switchMs} ms, test {began.ElapsedMilliseconds} ms)");
        }
        Hit("resources.back");Hit("resources.presets");
        Hit("preset.new");
        Box("preset.title").Text="茶馆";
        Box("preset.nick").Text="Gemini";
        Hit("preset.save");
        var pear=StockRole.All[2];
        Require(File.ReadAllText(Path.Combine(folder,"companion-presets.json")).Contains(pear.Link),"preset stored absolute folder");
        Hit("preset.use.1");
        Require(!avatar.Animator.Pack.Ready && prefs.SkinKey=="builtin","preset to builtin");
        Hit("preset.use.1");
        Require(avatar.Animator.Pack.Root==pear.Resolve() && prefs.Assets==pear.Link && prefs.SkinKey==null,"role preset restore");
        Console.WriteLine("PASS preset switched back to stable companion link");
        Hit("resources.back");Hit("resources.look");
        Hit("look.builtin");
        Require(!avatar.Animator.Pack.Ready && prefs.SkinKey=="builtin" && Has("look.resume"),"restore original");
        Hit("look.resume");
        Require(avatar.Animator.Pack.Root==path && prefs.Assets==path && prefs.SkinKey==null,"resume external");
        Shot("restored-external",916,730);
        Console.WriteLine("PASS original and external restored; voice, chat and source unchanged");
        CheckHidden();
    }
}
