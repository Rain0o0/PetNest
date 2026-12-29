using System.IO;
using System.Text.Json;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Desktop;
using PetNest.Harbor;
using PetNest.Tides;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void WhisperPresets()
    {
        string file=Path.Combine(folder,"companion-presets.json");
        string nick()=>Find<TextBlock>("SkinLabel").Text;
        var original=prefs.Chat;
        Require(File.Exists(file) && !File.ReadAllText(file).Contains("CloudMemory"),"profile-only file");
        Go(9);External();Hit("resources.presets");
        Hit("preset.edit.0");
        Box("preset.nick").Text="小舟";
        Box("preset.title").Text="轻装出门";
        Hit("preset.save");
        Require(nick()=="小舟" && Content.Contains("轻装出门"),"rename not reflected: "+nick()+" "+Status);
        Go(5);Settle();
        var input=GetPrivate<TextBox>("editor");
        input.Text="还剩多少钱？";
        string art=ExampleArt(Path.Combine(folder,"pet-art"));
        File.WriteAllText(Path.Combine(art,"pet","sample.lps"),"pet#sample:|petname#墨丸:|path#sample:|");
        HarborPanel.UseAnimation(panel,HarborPanel.CheckAnimation(art));
        Require(avatar.Animator.Pack.Ready && HarborPanel.PetCaption("动画包",panel)=="墨丸","package name");
        string root=SetupVoiceFixture(Path.Combine(folder,"voice-source"));
        prefs.Voice=prefs.Voice with {Mode=SpeechMode.Windows,Volume=49,Speed=105,Timing=SpeechTiming.OnRequest,Root=root};
        var local=LocalChat with {Local="sample-model",Persona="喜欢观星。",Think=false};
        typeof(Studio).GetMethod("ApplyOptions",Private)!.Invoke(panel,[local]);
        Go(9);External();Hit("resources.presets");
        Require(Has("preset.update") && Has("preset.restore"),"dirty state");
        Hit("preset.new");
        Box("preset.title").Text="轻装出门";
        Box("preset.nick").Text="小墨";
        Hit("preset.save");
        Require(Content.Contains("同名") && Has("preset.save"),"accepted duplicate name");
        Box("preset.title").Text="书桌";
        Box("preset.note").Text="晚间阅读";
        Theme();
        Require(Box("preset.title").Text=="书桌" && Box("preset.nick").Text=="小墨" && Box("preset.note").Text=="晚间阅读","theme lost preset draft");
        Theme();
        Hit("preset.save");
        Require(nick()=="小墨" && Has("preset.use.1") && !Has("preset.update"),"save failed: "+Status+" "+nick());
        Picture("two");
        var session=GetPrivate<DialogSession>("session");
        Conversation.Clear(session);
        Conversation.Separate(session,true);
        var messages=Conversation.Build(local,Caps,"早上好。","",[],null,false,"","","",session,false);
        Require(messages[0].Text.Contains("小墨") && !messages[0].Text.Contains(art) && !messages[0].Text.Contains("晚间阅读"),"nickname isolation");
        prefs.Voice=prefs.Voice with {Volume=50};
        Refresh();
        Hit("preset.use.1");
        Require(Has("preset.confirm") && prefs.Chat.Route==local.Route,"switch before consent");
        Picture("review");
        Hit("preset.cancel");
        prefs.Voice=prefs.Voice with {Volume=49};
        Refresh();
        Hit("preset.use.1");
        Require(!Has("preset.confirm"),"unchanged outfit should switch with one click");
        Require(nick()=="小舟" && prefs.Voice.Mode==SpeechMode.Off && prefs.Chat.Route==original.Route &&
            !avatar.Animator.Pack.Ready && prefs.SkinKey=="builtin","switch to built-in: "+Status+" / "+Content);
        Require(GetPrivate<string>("draft")=="还剩多少钱？","draft not restored to first route");
        byte[] snapshot=File.ReadAllBytes(file);
        string frame=Directory.GetFiles(art,"frame_0_100.png",SearchOption.AllDirectories).Single(path=>path.Contains("a057"));
        string held=frame+".detached";
        File.Move(frame,held);
        try
        {
            Hit("preset.use.1");
            Require(Has("preset.use.1") && ReadLabel("preset.status").Text.Length>0 && !avatar.Animator.Pack.Ready &&
                prefs.Voice.Mode==SpeechMode.Off && prefs.Chat.Route==original.Route && File.ReadAllBytes(file).SequenceEqual(snapshot),"partial switch on missing art");
            Picture("blocked");
        }
        finally { File.Move(held,frame); }
        Hit("preset.use.1");
        Require(avatar.Animator.Pack.Ready && prefs.Assets==art && prefs.SkinKey==null && nick()=="小墨" &&
            prefs.Chat.Route==local.Route && prefs.Chat.Persona==local.Persona &&
            prefs.Voice is {Mode:SpeechMode.Windows,Speed:105,Volume:49,Timing:SpeechTiming.OnRequest} && prefs.Voice.Root==root,
            "return from builtin: "+Status+" / "+Content);
        Require(Settings.Read(Path.Combine(folder,"isolated-settings.json")).Chat.Route==local.Route && File.Exists(frame),"preferences not persisted");
        prefs.Voice=prefs.Voice with {Volume=32};
        Refresh();Settle();Hit("preset.update");Hit("preset.confirm");
        Require(!Has("preset.update") && Content.Contains("已更新"),"update did not commit");
        prefs.Voice=prefs.Voice with {Volume=61};
        Refresh();Settle();Hit("preset.restore");Hit("preset.confirm");
        Require(prefs.Voice.Volume==32 && !Has("preset.update"),"restore kept modified values");
        var peer=new PetWindow(pet,prefs,folder);
        var again=new Studio(pet,peer,prefs,false,()=>{},folder);
        Require(HarborPanel.PetCaption("动画包",again)=="小墨","name after reopening");
        again.Exit();peer.Close();
        Hit("preset.remove.1"); Hit("preset.cancel");
        Require(Has("preset.remove.1"),"cancel deleted");
        Hit("preset.remove.1"); Hit("preset.remove.confirm");
        Require(!Has("preset.remove.1") && File.Exists(frame),"remove deleted assets");
        var doc=JsonDocument.Parse(File.ReadAllBytes(file));
        Require(doc.RootElement.GetProperty("Entries").GetArrayLength()==1 &&
            !File.ReadAllText(file).Contains("CloudFacts") && !File.ReadAllText(file).Contains("CloudKey"),"preset data scope");
        string other=Directory.CreateDirectory(Path.Combine(folder,"other-profile")).FullName;
        string damaged=Path.Combine(other,"companion-presets.json");
        File.WriteAllText(damaged,"{");
        var second=new PetWindow(pet,prefs,other);
        var another=new Studio(pet,second,prefs,false,()=>{},other);
        Require(File.ReadAllText(damaged)=="{" && HarborPanel.PetCaption("动画包",another)=="墨丸","corrupt book overwritten or crossed profiles");
        another.Exit();second.Close();
        var direct=avatar.Shelf!.Import(HarborPanel.CheckArtwork(frame,true),SkinInspector.Verify,true,default,SkinInspector.SizeOf(frame));
        Require(!string.IsNullOrEmpty(direct.Skin?.Key),"missing committed artwork");
        typeof(Studio).GetMethod("ActivateLook",Private)!.Invoke(panel,[direct,direct.Skin!.Key]);
        Go(9);External();Hit("resources.presets");Hit("preset.new");
        Box("preset.title").Text="一帧";
        Box("preset.nick").Text="小岛";
        Hit("preset.save");
        Hit("preset.use.1");
        Require(avatar.Animator.Pack.Ready && prefs.SkinKey==null,"animation from still");
        Hit("preset.use.1");
        Require(avatar.Animator.Pack.Skin?.Key==direct.Skin!.Key && nick()=="小岛","still on return: "+Status+" "+Content);
        Console.WriteLine("preset forms: draft across theme switches; still image > animation > still image");
        CheckHidden();
        Console.WriteLine("presets: named=2 external=animated+voice+model consent=true cancel=true restore=true update=true drafts=per-route missing=atomic profile=reopen+isolated corrupt=preserved remove=files-kept");
    }
}
