using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Infrastructure;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed record Look(string? Deck,string Folder,string Display)
    {
        internal static Look Capture(Window avatar)
        {
            var pack=AvatarPack(avatar);
            var key=Sunrise.Option<string?>(avatar,"SkinKey");
            var saved=key==null?Sunrise.Option<string?>(avatar,"Assets"):null;
            var folder=StockRole.Find(saved)?.Link??ConfiguredAssets(saved);
            if(string.IsNullOrEmpty(folder) && key==null) key="builtin";
            return new Look(key,folder,DisplayName(pack));
        }
        internal LocalPack Check(Window avatar)
        {
            if(Deck=="builtin") return new LocalPack("");
            if(Deck==null) return CheckAnimation(ConfiguredAssets(Folder));
            var shelf=avatar.GetType().GetProperty("Shelf")!.GetValue(avatar);
            if(shelf==null) throw new InvalidDataException("当前档案里没有这个形象。");
            return (LocalPack)shelf.GetType().GetMethod("Open")!.Invoke(shelf,[Deck])!;
        }
        internal string Describe=>Deck=="builtin"?"内置点点":Display+(StockRole.Find(Folder)!=null?" · 内置":Deck==null?" · 动画":" · 立绘");
    }

    sealed record SpeechPick(string Mode,string Root,string Style,string Timing,int Speed,int Volume,bool Motion)
    {
        internal static SpeechPick Capture(object voice)
        {
            T Read<T>(string s)=>(T)voice.GetType().GetProperty(s)!.GetValue(voice)!;
            return new(Read<object>("Mode").ToString()!,LibraryRoot(voice),Read<string>("Style"),Read<object>("Timing").ToString()!,
                Read<int>("Speed"),Read<int>("Volume"),Read<bool>("Motion"));
        }
        internal object Compose(object basis)
        {
            if(Mode=="Feiyu" && !InspectLibrary(Root).Supports(Style))
                throw new InvalidDataException("这套搭配的本地声线不可用。请先检查声库目录和声线。");
            if(Speed is <75 or >135 || Volume is <0 or >100) throw new InvalidDataException("语速或音量超出范围。");
            var type=basis.GetType();
            var result=type.GetMethod("<Clone>$")!.Invoke(basis,null)!;
            void Set(string field,object value)
            {
                var property=type.GetProperty(field)!;
                if(property.PropertyType.IsEnum)
                {
                    value=Enum.Parse(property.PropertyType,(string)value);
                    if(!Enum.IsDefined(property.PropertyType,value)) throw new InvalidDataException("无法识别这套搭配的语音设置。");
                }
                property.SetValue(result,value);
            }
            Set("Mode",Mode);
            Set("Root",Root);
            Set("Style",Style);
            Set("Timing",Timing);
            Set("Speed",Speed);
            Set("Volume",Volume);
            Set("Motion",Motion);
            return result;
        }
        internal string Describe=>Mode switch
        {
            "Feiyu"=>"本地声库 · "+(Style switch {"cute"=>"可爱","gentle"=>"温柔",_=>Style}),
            "Windows"=>"系统语音",
            _=>"不朗读"
        };
    }

    sealed record ModelPick(Backend Provider,string Model,string Address,bool Vision,bool Tools,bool Think,
        VoiceTone Tone,ReplyLength Length,string Persona,string Avoid)
    {
        internal static ModelPick Capture(ChatOptions c)
        {
            bool custom=c.Provider==Backend.Compatible;
            return new(c.Provider,c.Model,custom?c.Endpoint:"",custom && c.CustomVision,custom && c.CustomTools,c.Think,c.Tone,c.Length,c.Persona,c.Avoid);
        }
        internal ChatOptions Compose(ChatOptions basis)
        {
            if(!Enum.IsDefined(Provider) || string.IsNullOrWhiteSpace(Model)) throw new InvalidDataException("聊天模型未配置完整。");
            var next=basis with {Provider=Provider,Think=Think,Persona=Persona,Avoid=Avoid,Tone=Tone,Length=Length};
            next=Provider switch
            {
                Backend.Ollama=>next with {Local=Model},
                Backend.DeepSeek=>next with {Cloud=Model},
                Backend.Compatible=>next with {Endpoint=ChatOptions.Address(Address),CustomModel=Model,CustomVision=Vision,CustomTools=Tools},
                _=>next
            };
            var ready=next.Normalize();
            if(ready.Route!=next.Route) throw new InvalidDataException("这份模型配置已不可用，请在外部资源中重新保存连接。");
            if(ready.Route!=basis.Route && ready.IsCloud)
                ready=ready with {CloudImages=false,CloudFacts=false,CloudMemory=false,Screen=false};
            return ready;
        }
    }

    sealed record Outfit(Look Face,SpeechPick Voice,ModelPick Chat)
    {
        internal static Outfit Current(Window avatar)=>new(Look.Capture(avatar),SpeechPick.Capture(Sunrise.Option<object>(avatar,"Voice")),
            ModelPick.Capture(Sunrise.Option<ChatOptions>(avatar,"Chat")));
        internal string Describe()=>Face.Describe+"　/　"+Voice.Describe+"　/　"+Chat.Model;
    }
    sealed record Ensemble(string Id,string Title,string Nick,string Note,Outfit Outfit,bool Named);
    sealed record WardrobeBook(int Version,string Active,List<Ensemble> Entries,string? PreviousPack=null)
    {
        internal WardrobeBook ChangePack(string? previous,string? current)
        {
            if(StockRole.Find(current)==null)return this with {PreviousPack=null};
            if(string.IsNullOrWhiteSpace(previous) || !Path.IsPathFullyQualified(previous))return this;
            return this with {PreviousPack=previous};
        }
        internal Ensemble Selected=>Entries.First(x=>x.Id==Active);
        internal WardrobeBook Edit(Ensemble value)=>this with {Entries=Entries.Select(x=>x.Id==value.Id?value:x).ToList()};
    }

    sealed class Wardrobe(string? file,WardrobeBook book)
    {
        internal WardrobeBook Book=book;
        internal string Error="";
        internal void Save(WardrobeBook next)
        {
            if(Error.Length>0) throw new InvalidDataException(Error);
            if(file!=null)
            {
                string temporary=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                try
                {
                    File.WriteAllBytes(temporary,JsonSerializer.SerializeToUtf8Bytes(next));
                    File.Move(temporary,file,true);
                }
                finally { if(File.Exists(temporary)) File.Delete(temporary); }
            }
            Book=next;
        }
        internal static Wardrobe Load(string? file,Outfit initial)
        {
            var first=new Ensemble(Guid.NewGuid().ToString("N"),"日常",initial.Face.Display,"",initial,false);
            var entries=new List<Ensemble>{first};
            if(initial.Face.Deck!="builtin" || initial.Voice.Mode!="Off" || initial.Chat.Provider!=Backend.Offline)
            {
                var plain=new Outfit(new Look("builtin","","点点"),initial.Voice with {Mode="Off",Root=""},
                    ModelPick.Capture(new ChatOptions {Provider=Backend.Offline}));
                entries.Add(new Ensemble(Guid.NewGuid().ToString("N"),"轻装","点点","内置形象，只查本地手记。",plain,false));
            }
            var result=new Wardrobe(file,new WardrobeBook(1,first.Id,entries));
            if(file==null) return result;
            try
            {
                if(!File.Exists(file)) { result.Save(result.Book);return result; }
                if(new FileInfo(file).Length>4*1024*1024) throw new InvalidDataException();
                var book=JsonSerializer.Deserialize<WardrobeBook>(File.ReadAllBytes(file));
                if(book is not {Version:1,Entries.Count:>0} || book.Entries.Any(x=>x is not {Id.Length:>0,Title.Length:>0 and <=24,
                    Nick.Length:>0 and <=12,Note.Length:<=72,Outfit.Face.Display:not null,Outfit.Voice.Mode:not null,Outfit.Chat.Model:not null}
                    || x.Nick.Any(char.IsControl) || x.Title.Any(char.IsControl)) || book.Entries.DistinctBy(x=>x.Id).Count()!=book.Entries.Count ||
                    !book.Entries.Any(x=>x.Id==book.Active)) throw new InvalidDataException();
                result.Book=book;
            }
            catch(Exception ex) when(ex is JsonException or IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException)
            {
                result.Error="无法读写搭配预设，原文件未改动。请检查当前档案的 companion-presets.json。";
            }
            return result;
        }
    }
    static readonly ConditionalWeakTable<Window,Wardrobe> wardrobes=new();
    static readonly ConditionalWeakTable<LocalPack,NameTag> names=new();
    sealed record NameTag(string Text);
    static LocalPack AvatarPack(Window avatar)
    {
        var animator=avatar.GetType().GetProperty("Animator")!.GetValue(avatar)!;
        return (LocalPack)animator.GetType().GetProperty("Pack")!.GetValue(animator)!;
    }

    static string DisplayName(LocalPack pack)=>names.GetValue(pack,source=>new NameTag(ReadName(source))).Text;

    // 外部动画的显示名只读包内声明，不把目录或资源类别当成桌宠名字。
    static string ReadName(LocalPack pack)
    {
        if(!pack.Ready) return "点点";
        if(pack.Skin?.Name is {Length:>0} title) return title.Length<=12?title:"小伙伴";
        try
        {
            string petFolder=Path.Combine(pack.Root,"pet");
            if(Directory.Exists(petFolder))
            {
                foreach(var path in Directory.EnumerateFiles(petFolder,"*.lps").Take(3))
                {
                    var info=new FileInfo(path);
                    if(info.Length>262144 || info.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                    using var reader=File.OpenText(path);
                    string head=reader.ReadLine()??"";
                    var found=Regex.Match(head,@"(?:^|:\|)petname#([\p{L}\p{N}· _-]{1,12})(?:$|:\|)");
                    if(found.Success && found.Groups[1].Value.Trim() is {Length:>0} name) return name;
                }
            }
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException) {}
        return "小伙伴";
    }

    static void PrepareWardrobe(Window avatar,string? profile)
    {
        string? file=string.IsNullOrWhiteSpace(profile)?null:Path.Combine(profile,"companion-presets.json");
        wardrobes.GetValue(avatar,w=>Wardrobe.Load(file,Outfit.Current(w)));
    }
    static Wardrobe Closet(Window host)=>wardrobes.GetValue(AvatarOf(host),w=>Wardrobe.Load(null,Outfit.Current(w)));
    static bool SameFace(Window avatar,Ensemble selected)
    {
        var face=selected.Outfit.Face;
        return face.Deck==Sunrise.Option<string?>(avatar,"SkinKey") && (face.Deck!=null ||
            string.Equals(face.Folder,Sunrise.Option<string?>(avatar,"Assets"),StringComparison.OrdinalIgnoreCase)) ||
            face.Deck=="builtin" && Sunrise.Option<string?>(avatar,"SkinKey")==null && string.IsNullOrEmpty(Sunrise.Option<string?>(avatar,"Assets"));
    }
    static string PetName(Window host)
    {
        var avatar=AvatarOf(host);
        var active=Closet(host).Book.Selected;
        var pack=AvatarPack(avatar);
        return active.Named && SameFace(avatar,active) && (pack.Ready || active.Outfit.Face.Deck=="builtin") ? active.Nick:DisplayName(pack);
    }
    static void NameSwitcher(Window host)
    {
        if(host.FindName("SkinLabel") is not TextBlock {Parent:StackPanel row} name) return;
        int index=row.Children.IndexOf(name);
        row.Children.Remove(name);
        var caption=new DockPanel();
        var action=Text("预设",12,"White",false);
        action.Opacity=0.87;
        action.Margin=new Thickness(6,0,0,0);
        DockPanel.SetDock(action,Dock.Right);
        caption.Children.Add(action);
        name.Margin=new Thickness();
        name.TextTrimming=TextTrimming.CharacterEllipsis;
        name.TextWrapping=TextWrapping.NoWrap;
        name.FontSize=14;
        caption.Children.Add(name);
        var button=ChatButton("切换桌宠预设","profile.presets",()=>ShowResource(host,ResourcePart.Presets));
        button.Content=caption;
        button.MinHeight=31;
        button.Margin=new Thickness(0,5,0,0);
        button.Padding=new Thickness(8,4,8,4);
        button.HorizontalAlignment=HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        button.SetResourceReference(Control.BackgroundProperty,"NameSurface");
        button.SetResourceReference(Control.BorderBrushProperty,"NameBorder");
        button.ToolTip="切换搭配或修改桌宠昵称";
        row.Children.Insert(index,button);
    }

    public static string PetCaption(string native,Window host)
    {
        var name=PetName(host);
        if(host.FindName("SkinLabel") is TextBlock label)
        {
            label.TextTrimming=TextTrimming.CharacterEllipsis;
            if(label.Text!=name || label.ToolTip==null) label.ToolTip=name+" · 切换搭配或修改昵称";
        }
        SetPetName(host);
        return name;
    }
    static void SetPetName(Window host)
    {
        var active=Closet(host).Book.Selected;
        if(Sunrise.Read<DialogSession?>(host,"session") is { } session)
            Conversation.SetNickname(session,active.Named && SameFace(AvatarOf(host),active)?active.Nick:"");
    }
    static string PresetSummary(Window host)
    {
        var cabinet=Closet(host);
        if(cabinet.Error.Length>0) return cabinet.Error;
        var selected=cabinet.Book.Selected;
        string state=selected.Outfit==Outfit.Current(AvatarOf(host))?"":" · 有改动未存为预设";
        return PetName(host)+"  ·  "+selected.Title+state+"。可给桌宠改名或整套切换。";
    }
}
