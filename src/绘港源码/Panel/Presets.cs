using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Infrastructure;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    static void CheckAvailable(Window host)
    {
        if(Quiet(host)) throw new InvalidOperationException("请先退出隐私模式或解锁。");
        if(Sunrise.Read<DialogSession>(host,"session").Busy || Sunrise.Read<object?>(host,"recognizing")!=null ||
            Sunrise.Read<bool>(host,"imageBusy") || host.GetType().GetProperty("picture",Instance)!.GetValue(host)!=null)
            throw new InvalidOperationException("请先结束当前对话、听写或待发图片。");
        if(Sunrise.Read<bool>(host,"skinBusy")) throw new InvalidOperationException("正在读取外观，请稍后再试。");
    }

    // 先验证各项资源，再切换现有控制器。聊天权限和密钥不跟随预设。
    static bool Wear(Window host,Wardrobe cabinet,Ensemble target)
    {
        CheckAvailable(host);
        var avatar=AvatarOf(host);
        var before=cabinet.Book;
        var prefs=Sunrise.Read<object>(host,"prefs");
        var selected=target.Outfit;
        var priorChat=Sunrise.Option<ChatOptions>(host,"Chat");
        var nextChat=selected.Chat.Compose(priorChat);
        var priorVoice=Sunrise.Option<object>(host,"Voice");
        var nextVoice=selected.Voice.Compose(priorVoice);
        var priorFace=AvatarPack(avatar);
        LocalPack nextFace;
        try { nextFace=selected.Face.Check(avatar); }
        catch(Exception ex) when(ex.GetBaseException() is IOException or InvalidDataException or ArgumentException or UnauthorizedAccessException)
        {
            throw new InvalidDataException("未切换。读不到「"+selected.Face.Display+"」的形象，请在「外部资源 → 形象与动画」检查原文件。");
        }
        if(selected.Face.Deck!="builtin" && !nextFace.Ready) throw new InvalidDataException("找不到预设里的形象，请重新添加。");
        var oldKey=Sunrise.Option<string?>(host,"SkinKey");
        var oldFolder=Sunrise.Option<string?>(host,"Assets");
        var animation=avatar.GetType().GetProperty("Animator")!.GetValue(avatar)!;
        var voice=Sunrise.Read<object>(host,"voice");
        if(IsLibraryVoice(nextVoice) && (!IsLibraryVoice(priorVoice) || LibraryRoot(priorVoice)!=LibraryRoot(nextVoice) ||
            selected.Voice.Style!=SpeechPick.Capture(priorVoice).Style))
        {
            if(!VoiceConsent(host,"启用本地声库","朗读时会运行以下目录中的 Python 和 CosyVoice：\n"+LibraryRoot(nextVoice),nextVoice)) return false;
            CheckAvailable(host);
        }
        void Pref(string name,object? value)=>prefs.GetType().GetProperty(name)!.SetValue(prefs,value);
        void SetPack(LocalPack pack,string? key,string? path)
        {
            Pref("SkinKey",key);
            Pref("Assets",path);
            WriteField(host,"group",null);
            avatar.GetType().GetProperty("LoadNotice")!.SetValue(avatar,null);
            animation.GetType().GetMethod("Replace")!.Invoke(animation,[pack]);
            avatar.GetType().GetMethod("RefreshPet")!.Invoke(avatar,null);
        }
        void SetSpeech(object pick)
        {
            Pref("Voice",pick);
            voice.GetType().GetMethod("Configure")!.Invoke(voice,[pick]);
        }
        void Save()
        {
            SetPetName(host);
            Sunrise.Read<Action>(host,"persist")();
            RenderSettings(host);
        }
        var entered=selected.Face.Deck==null?before.ChangePack(oldFolder,selected.Face.Folder):before;
        cabinet.Save(entered with {Active=target.Id});
        try
        {
            HideDeskChat(host,true);
            SetPack(nextFace,selected.Face.Deck,selected.Face.Deck==null?selected.Face.Folder:oldFolder);
            if(!priorVoice.Equals(nextVoice)) SetSpeech(nextVoice);
            SetPetName(host);
            if(nextChat!=priorChat) StudioCall(host,"ApplyOptions",nextChat);
            else Save();
            return true;
        }
        catch
        {
            cabinet.Save(before);
            SetPack(priorFace,oldKey,oldFolder);
            if(!priorVoice.Equals(nextVoice)) SetSpeech(priorVoice);
            Pref("Chat",priorChat);
            Save();
            throw;
        }
    }

    static void PresetSetup(Window host,StackPanel list,ResourceView view)
    {
        list.Children.Clear();
        var cabinet=Closet(host);
        if(cabinet.Error.Length>0)
        {
            list.Children.Add(Paper(Text(cabinet.Error,14,"Amber")));
            return;
        }
        var snapshot=cabinet.Book;
        var selected=snapshot.Selected;
        var current=Outfit.Current(AvatarOf(host));
        bool dirty=selected.Outfit!=current;
        var feedback=Text(view.Status,13,"Mint",true,0,9);
        Name(feedback,"预设状态","preset.status");
        feedback.Visibility=view.Status.Length==0?Visibility.Collapsed:Visibility.Visible;
        list.Children.Add(feedback);
        Button Command(string title,string role,Action action,bool primary=false)
        {
            var control=ResourceButton(host,list,title,"preset."+role,()=>
            {
                try
                {
                    if(cabinet.Book!=snapshot) {RenderSettings(host);return;}
                    action();
                }
                catch(Exception ex)
                {
                    feedback.Text=ex.GetBaseException().Message;
                    feedback.SetResourceReference(TextBlock.ForegroundProperty,"Amber");
                    feedback.Visibility=Visibility.Visible;
                    Reveal(host,feedback,false);
                }
            });
            control.Padding=new Thickness(11,6,11,6);
            if(primary) Primary(control);else Secondary(control);
            return control;
        }
        void Return(string message="",string? edit=null,string? check=null,string? remove=null,bool restore=false)
        {
            view.DraftTitle=view.DraftNick=view.DraftNote=null;
            view.EditPreset=edit;
            view.CheckingPreset=check;
            view.RemovePreset=remove;
            view.RestorePreset=restore;
            view.Status=message;
            SetPetName(host);
            RenderSettings(host);
        }
        Button Cancel()=>Command("取消","cancel",()=>Return());
        if(view.EditPreset!=null)
        {
            var prior=snapshot.Entries.FirstOrDefault(x=>x.Id==view.EditPreset);
            bool add=prior==null;
            var nick=ModelField("桌宠昵称","preset.nick",view.DraftNick??prior?.Nick??PetName(host),12);
            var title=ModelField("预设名称","preset.title",view.DraftTitle??prior?.Title??"",24);
            var note=ModelField("备注","preset.note",view.DraftNote??prior?.Note??"",72);
            nick.TextChanged+=(_,_)=>view.DraftNick=nick.Text;
            title.TextChanged+=(_,_)=>view.DraftTitle=title.Text;
            note.TextChanged+=(_,_)=>view.DraftNote=note.Text;
            var accept=Command(add?"保存搭配":"保存名称","save",()=>
            {
                string display=title.Text.Trim(),name=nick.Text.Trim(),description=note.Text.Trim();
                if(display.Length is 0 or >24 || display.Any(char.IsControl)) throw new InvalidDataException("给这套搭配起个名字，最多 24 个字。");
                if(name.Length is 0 or >12 || name.Any(char.IsControl)) throw new InvalidDataException("桌宠昵称需要 1–12 个字。");
                if(description.Length>72 || description.Any(char.IsControl)) throw new InvalidDataException("备注最多 72 个字。");
                if(snapshot.Entries.Any(x=>x.Id!=prior?.Id && string.Equals(x.Title,display,StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("已有同名预设，请换个名字。");
                var item=new Ensemble(prior?.Id??Guid.NewGuid().ToString("N"),display,name,description,prior?.Outfit??current,true);
                if(add && current!=Outfit.Current(AvatarOf(host))) throw new InvalidDataException("当前搭配已更改，请取消后重新核对。");
                cabinet.Save(add?snapshot with {Active=item.Id,Entries=[item,..snapshot.Entries]}:snapshot.Edit(item));
                Return(add?"已保存并使用「"+display+"」。":"已保存「"+display+"」。");
            },true);
            var form=Stack(Text(add?"保存当前搭配":"编辑预设",16,"Ink",true,0,5),
                Text((prior?.Outfit??current).Describe(),13,"Hint",false,0,6),
                Text("预设名称",13,"Ink",true,8,4),title,Text("桌宠昵称",13,"Ink",true,10,4),nick,
                Text("在侧栏和聊天中显示，也会告诉对话模型。",12,"Hint",false,4),
                Text("备注（选填）",13,"Ink",true,10,4),note);
            var actions=Flow(accept,Cancel());
            actions.Margin=new Thickness(0,15,0,0);
            form.Children.Add(actions);
            list.Children.Add(Paper(form,16));
            return;
        }
        if(snapshot.Entries.FirstOrDefault(e=>e.Id==view.CheckingPreset) is { } next)
        {
            bool update=next.Id==snapshot.Active && !view.RestorePreset;
            var outfit=update?current:next.Outfit;
            string subtitle=update?"替换这套预设中的资源，保留名称和备注。":dirty?
                "当前改动还没存为预设。直接切换会丢弃改动，也可取消后另存。":"聊天记录按模型分开，切回原模型后可继续查看。";
            var confirm=Command(update?"确认更新":"确认切换","confirm",()=>
            {
                if(current!=Outfit.Current(AvatarOf(host))) throw new InvalidDataException("当前搭配已更改，请取消后再试。");
                if(update) cabinet.Save(snapshot.Edit(selected with {Outfit=current,Nick=selected.Named?selected.Nick:current.Face.Display}));
                else if(!Wear(host,cabinet,next)) return;
                Return(update?"已更新「"+next.Title+"」。":"已切换到「"+next.Title+"」。");
            },true);
            var review=Stack(Text((update?"更新":"切换到")+"「"+next.Title+"」",16,"Ink",true),
                Text(subtitle,13,dirty && !update?"Amber":"Hint",false,5,10),
                Text("昵称　"+(next.Named?next.Nick:outfit.Face.Display),14,"Ink",true,3,4),
                Text("形象　"+outfit.Face.Describe,14,"Ink",false,3,4),
                Text("朗读　"+outfit.Voice.Describe+(outfit.Voice.Mode=="Off"?"":$" · 语速 {outfit.Voice.Speed}% · 音量 {outfit.Voice.Volume}%"),14,"Ink",false,3,4),
                Text("模型　"+outfit.Chat.Model,14,"Ink",false,3,4));
            if(outfit.Chat.Provider==Backend.Compatible) review.Children.Add(Text(outfit.Chat.Address,12));
            if(outfit.Chat.Provider!=Backend.Offline) review.Children.Add(Text("角色　"+outfit.Chat.Persona,13,"Hint",false,3,4));
            if(outfit.Chat.Provider is Backend.DeepSeek or Backend.Compatible)
                review.Children.Add(Text("切换云端服务时会关闭资料共享。",13,"Hint",false,3,4));
            var footer=Flow(confirm,Cancel());
            footer.Margin=new Thickness(0,14,0,0);
            review.Children.Add(footer);
            list.Children.Add(Paper(review));
            return;
        }
        if(snapshot.Entries.FirstOrDefault(e=>e.Id==view.RemovePreset && e.Id!=snapshot.Active) is { } removing)
        {
            list.Children.Add(Paper(Stack(Text("移除「"+removing.Title+"」？",16,"Ink",true),
                Text("只移除这套搭配。外部文件、手记和聊天记录都保留。",13,"Hint",false,5,12),
                Flow(Command("确认移除","remove.confirm",()=>
                {
                    cabinet.Save(snapshot with {Entries=snapshot.Entries.Where(it=>it.Id!=removing.Id).ToList()});
                    Return("已移除「"+removing.Title+"」。");
                }),Cancel()))));
            return;
        }
        var addNew=Command("保存当前搭配","new",()=>Return(edit:""),true);
        var bar=Flow(addNew);
        if(dirty) Append(bar,Command("更新搭配","update",()=>Return(check:selected.Id)));
        else Append(bar,Command("编辑名称","edit.0",()=>Return(edit:selected.Id)));
        bar.Margin=new Thickness(0,10,0,0);
        var heading=Stack(Text("正在使用　"+(dirty?"":selected.Title+"  ·  ")+PetName(host),15,"Ink",true),Text(current.Describe(),13,"Hint",false,4));
        if(!dirty && !string.IsNullOrWhiteSpace(selected.Note)) heading.Children.Add(Text(selected.Note,13,"Hint",false,3));
        if(dirty) heading.Children.Add(Text("与「"+selected.Title+"」不同，尚未存为预设。",13,"Amber",false,4));
        heading.Children.Add(bar);
        list.Children.Add(Paper(heading,16,"ChatYou"));
        int count=0;
        foreach(var entry in snapshot.Entries.OrderByDescending(x=>x.Id==snapshot.Active))
        {
            bool active=entry.Id==snapshot.Active;
            string key=(count++).ToString();
            if(active && !dirty) continue;
            var card=Stack(Text(entry.Title+"　·　"+entry.Nick,15,"Ink",true),Text(entry.Outfit.Describe(),13,"Hint",false,3));
            if(!string.IsNullOrWhiteSpace(entry.Note)) card.Children.Add(Text(entry.Note,13,"Hint",false,3));
            var actions=Flow();
            if(!active) Append(actions,Command("切换","use."+key,()=>
            {
                if(dirty) {Return(check:entry.Id);return;}
                if(Wear(host,cabinet,entry)) Return("已切换到「"+entry.Title+"」。");
            }));
            else if(dirty) Append(actions,Command("还原搭配","restore",()=>Return(check:entry.Id,restore:true)));
            Append(actions,Command("编辑名称","edit."+key,()=>Return(edit:entry.Id)));
            if(!active) Append(actions,Command("移除","remove."+key,()=>Return(remove:entry.Id)));
            actions.Margin=new Thickness(0,10,0,0);
            card.Children.Add(actions);
            list.Children.Add(Paper(card,15));
        }
        list.Children.Add(Text(Sunrise.Read<bool>(host,"demo")?"体验档退出后不保存搭配。":
            "预设只记录资源位置和配置。原文件留在原处，扩展权限单独管理。",12));
    }
}
