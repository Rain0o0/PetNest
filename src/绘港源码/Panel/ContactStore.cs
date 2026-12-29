using System.IO;
using System.Security.Cryptography;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Application;
using PetNest.Contracts;
using PetNest.Providers;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    internal sealed record ContactPrefs(bool Dictation=false,string LastEngine="Windows",string KnownLibrary="",
        int Recent=20,int Idle=120,bool Chat=true,bool Finish=true,bool Care=true,bool OnlyRecent=false,
        bool DuringWork=false,bool Detached=false,bool Multiple=false,bool LocalPlanner=false,
        int Misses=0,string? LastActivity=null);

    sealed class ContactState
    {
        internal ContactPrefs Options=new();
        internal bool Unreadable;
        internal string? FileName;
        internal string? KeyOrigin;
        internal string? LastReceipt;
        internal string? PendingReceipt;
        internal string? Reason;
        internal string? Current;
        internal int Wave;
        internal string Draft="";
        internal Action<string>? Show;
        internal string? KeyIssue;
        internal bool DecisionNotSaved;
    }
    static readonly ConditionalWeakTable<Window,ContactState> contact=new();
    static ContactState Contact(Window host)=>contact.GetOrCreateValue(host);
    internal static ContactPrefs GetContact(Window host)=>Contact(host).Options;
    static readonly JsonSerializerOptions chatFile=new(){WriteIndented=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};

    // 图标与程序自身的 Badge 来自同一张矢量图，不依赖当前皮肤目录。
    static void BadgeIcon(Window w)
    {
        if(w.TryFindResource("Badge") is not ImageSource source) return;
        var drawing=new DrawingVisual();
        using(var dc=drawing.RenderOpen()) dc.DrawImage(source,new Rect(0,0,64,64));
        var bitmap=new RenderTargetBitmap(64,64,96,96,PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        bitmap.Freeze();
        w.Icon=bitmap;
    }

    internal static void AtomicBytes(string path,byte[] data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                file.Write(data);
                file.Flush(true);
            }
            File.Move(temp,path,true);
        }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }

    public static void BeginContact(Window host)
    {
        var state=Contact(host);
        if(!Sunrise.Read<bool>(host,"demo"))
        {
            var file=state.FileName=Path.Combine(Sunrise.Read<string>(host,"profile"),"chat-controls.json");
            if(File.Exists(file)) try
            {
                var config=JsonSerializer.Deserialize<ContactPrefs>(File.ReadAllBytes(file),chatFile);
                if(config==null || config.Recent is <5 or >1440 || config.Idle is <5 or >1440 ||
                   config.LastEngine is not ("Feiyu" or "Windows") ||
                   config.Misses is <0 or >3 || config.KnownLibrary==null) throw new InvalidDataException();
                state.Options=config;
            }
            catch(Exception ex) when(ex is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
            {
                state.Unreadable=true;
            }
        }
        state.LastReceipt=state.Options.LastActivity;
        var schedule=Sunrise.Read<Initiative>(host,"schedule");
        typeof(Initiative).GetProperty("Ignored")!.SetValue(schedule,state.Options.Misses);
        WriteField(host,"enableMic",state.Options.Dictation);
        PetNest.Tides.Conversation.Separate(Sunrise.Read<DialogSession>(host,"session"),state.Options.Detached);
        Gallery(host).SetMultiple(state.Options.Multiple);
        RestoreKey(host);
    }

    static void RememberContact(Window host,ContactPrefs prefs)
    {
        var state=Contact(host);
        if(state.Unreadable) throw new ChatIssue("无法读取聊天设置。请检查档案中的 chat-controls.json。");
        if(state.FileName is string file)
        {
            try { AtomicBytes(file,JsonSerializer.SerializeToUtf8Bytes(prefs,chatFile)); }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
            { throw new ChatIssue("无法写入聊天设置，请检查档案目录。"); }
        }
        state.Options=prefs;
    }

    public static void ReopenShelf(Window host)=>Gallery(host).SetMultiple(GetContact(host).Multiple);

    public static void SaveShelf(PictureShelf shelf,bool enabled,Window host)
    {
        RememberContact(host,GetContact(host) with {Multiple=enabled});
        shelf.SetMultiple(enabled);
    }

    public static void ResumePlanner(Window host)
    {
        var chat=Sunrise.Option<ChatOptions>(host,"Chat");
        var enabled=GetContact(host).LocalPlanner && chat.Provider==Backend.Ollama && chat.Reading==ReadMode.Allow &&
            Sunrise.Daily(host).Enabled && !Quiet(host);
        WriteField(host,"askLocal",enabled);
    }

    public static void SavePlanner(Window host,bool enabled)
    {
        RememberContact(host,GetContact(host) with {LocalPlanner=enabled});
        ResumePlanner(host);
    }

    public static void SaveDictation(Window host,bool enabled)
    {
        RememberContact(host,GetContact(host) with {Dictation=enabled});
        WriteField(host,"enableMic",enabled);
    }

    // 每个档案、每个标准化端点单独保存，系统账户保护的内容不进预设和快照。
    internal static string Origin(ChatOptions model)=>model.Provider switch
    {
        Backend.Compatible=>ChatOptions.Address(model.Endpoint),
        Backend.DeepSeek=>"https://api.deepseek.com/chat/completions",
        _=>""
    };
    static byte[] Entropy(string origin)=>SHA256.HashData(Encoding.UTF8.GetBytes("PetNest/connection/v1\n"+origin));
    internal static string? KeyPath(Window host,string origin)=>Contact(host).FileName==null || origin.Length==0 ? null :
        Path.Combine(Sunrise.Read<string>(host,"profile"),"credentials",Convert.ToHexString(Entropy(origin)).ToLowerInvariant()+".bin");

    internal static string ReadKey(Window host,string origin)
    {
        if(KeyPath(host,origin) is not string file || !File.Exists(file)) return "";
        if(new FileInfo(file).Length>8192) throw new InvalidDataException();
        var bytes=ProtectedData.Unprotect(File.ReadAllBytes(file),Entropy(origin),DataProtectionScope.CurrentUser);
        try {return Encoding.UTF8.GetString(bytes);}
        finally {CryptographicOperations.ZeroMemory(bytes);}
    }

    public static void RestoreKey(Window host)
    {
        ResumePlanner(host);
        var model=Sunrise.Option<ChatOptions>(host,"Chat");
        var state=Contact(host);
        var gateway=Sunrise.Read<ModelGateway>(host,"gateway");
        string origin=Origin(model);
        if(state.KeyOrigin==origin && gateway.HasCloudKey) return;
        state.KeyOrigin=origin;
        state.KeyIssue=null;
        gateway.SetCloudKey("");
        if(!model.IsCloud) return;
        try
        {
            var value=ReadKey(host,origin);
            if(value.Length>0) gateway.SetCloudKey(value,origin);
        }
        catch(Exception e) when(e is CryptographicException or IOException or InvalidDataException or ChatIssue or UnauthorizedAccessException)
        { state.KeyIssue="读不到已保存的密钥，请重新填写。"; }
    }

    internal static void StoreKey(Window host,ChatOptions model,string value)
    {
        string origin=Origin(model);
        if(!model.IsCloud || value.Length>512 || value.Any(c=>c is <'!' or >'~'))
            throw new ChatIssue("请填写有效的单行 API 密钥。");
        if(KeyPath(host,origin) is string file)
        {
            try
            {
                if(value.Length==0) File.Delete(file);
                else
                {
                    byte[] bytes=Encoding.UTF8.GetBytes(value);
                    try {AtomicBytes(file,ProtectedData.Protect(bytes,Entropy(origin),DataProtectionScope.CurrentUser));}
                    finally {CryptographicOperations.ZeroMemory(bytes);}
                }
            }
            catch(Exception e) when(e is IOException or CryptographicException or UnauthorizedAccessException)
            { throw new ChatIssue("密钥未更新，请检查当前档案的写入权限。"); }
        }
        if(Origin(Sunrise.Option<ChatOptions>(host,"Chat"))!=origin) return;
        Contact(host).KeyIssue=null;
        Contact(host).KeyOrigin=origin;
        Sunrise.Read<ModelGateway>(host,"gateway").SetCloudKey(value,origin);
    }
}
