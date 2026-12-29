using System.Buffers.Binary;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using PetNest.Domain;
using PetNest.Infrastructure;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed class BookChoice { public bool Carry=true; }
    static readonly ConditionalWeakTable<Window,BookChoice> carry=new();
    static bool WithBooks(Window host)=>carry.GetOrCreateValue(host).Carry;

    static Button BookSwitch(Window host,StackPanel list)
    {
        bool active=WithBooks(host);
        var toggle=ResourceButton(host,list,active?"附上手册 · 开":"附上手册 · 关","backup.books",()=>
        {
            carry.GetOrCreateValue(host).Carry=!active;
            StudioCall(host,"Render",true);
        });
        toggle.ToolTip="附上两本手册里的明信片、旅行护照、研习进度和游戏纪录。";
        AutomationProperties.SetItemStatus(toggle,active?"已选中":"未选中");
        return toggle;
    }

    // 在界面线程定格手册，数据库仍由原读事务生成，体验档只读取自己的内存库。
    public static async Task<byte[]> CarryLife(Window host,bool notes)
    {
        bool active=WithBooks(host);
        var extras=active?TravelCase.Capture(Ledger(host)):default;
        var db=Path.Combine(Sunrise.Read<string>(host,"profile"),"harbor.sqlite3");
        byte[]? demo=Sunrise.Read<bool>(host,"demo")?((Store)Sunrise.Read<PetNest.Application.Companion>(host,"pet").Dialog).ExportLife(notes):null;
        return await Task.Run(()=>
        {
            var bytes=demo??Store.ReadLife(db,notes);
            return active?TravelCase.Pack(bytes,extras):bytes;
        });
    }

    public static void SettleLife(byte[] file,string destination,Handbook book)=>TravelCase.Restore(file,destination,book);
}

internal static class TravelCase
{
    static ReadOnlySpan<byte> Family=>"PetNest-life-1\n"u8;
    static ReadOnlySpan<byte> Tag=>"PetNest-books-1\n"u8;
    const int MaxBook=128*1024,MaxFile=64*1024*1024;
    static readonly JsonSerializerOptions Strict=new(){UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow,MaxDepth=16,AllowDuplicateProperties=false};
    static InvalidDataException Invalid()=>new("备份中的手册损坏或版本不匹配，未恢复。");

    static (byte[] Harbor,byte[] Tide) Normalize(ReadOnlySpan<byte> harbor,ReadOnlySpan<byte> tide)
    {
        if(harbor.Length is <2 or >MaxBook || tide.Length is <2 or >MaxBook)throw Invalid();
        try
        {
            var cards=JsonSerializer.Deserialize<Pages>(harbor,Strict);
            var pages=JsonSerializer.Deserialize<TidePages>(tide,Strict);
            if(cards==null || pages==null || !Notebook.Valid(cards) || !pages.Valid())throw Invalid();
            pages.Provision=pages.Circuit=pages.QuietKeys=pages.Festival=false;
            var a=JsonSerializer.SerializeToUtf8Bytes(cards);
            var b=JsonSerializer.SerializeToUtf8Bytes(pages);
            if(a.Length>MaxBook || b.Length>MaxBook)throw Invalid();
            return(a,b);
        }
        catch(Exception e) when(e is JsonException or ArgumentException or OverflowException or NullReferenceException or IndexOutOfRangeException)
        { throw Invalid(); }
    }

    internal static (byte[] Harbor,byte[] Tide) Capture(Notebook ledger)
    {
        if(ledger.Warning!=null)throw new InvalidDataException("有手册无法读取或保存。可关闭「附上手册」，单独备份生活进度。");
        return Normalize(JsonSerializer.SerializeToUtf8Bytes(ledger.Data),JsonSerializer.SerializeToUtf8Bytes(ledger.Tides));
    }

    // 固定长度字段，不解包用户提供的路径。外层校验覆盖两本手册和完整的原版档案。
    internal static byte[] Pack(byte[] original,(byte[] Harbor,byte[] Tide) books)
    {
        var (a,b)=books;
        int start=Family.Length+65;
        int count=checked(start+Tag.Length+8+a.Length+b.Length+original.Length);
        if(count>MaxFile)throw new InvalidDataException("加上手册后超过 64 MiB。可关闭「附上手册」重试。");
        var blob=new byte[count];
        Family.CopyTo(blob);
        blob[start-1]=10;
        var data=blob.AsSpan(start);
        Tag.CopyTo(data);
        var size=data[Tag.Length..];
        BinaryPrimitives.WriteInt32LittleEndian(size,a.Length);
        BinaryPrimitives.WriteInt32LittleEndian(size[4..],b.Length);
        a.CopyTo(size[8..]);
        b.CopyTo(size[(8+a.Length)..]);
        original.CopyTo(size[(8+a.Length+b.Length)..]);
        Encoding.ASCII.GetBytes(Convert.ToHexString(SHA256.HashData(data)),blob.AsSpan(Family.Length,64));
        return blob;
    }

    static void SaveNew(string file,byte[] data,List<string> owned)
    {
        using var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        owned.Add(file);
        output.Write(data);
        output.Flush(true);
    }

    internal static void Restore(byte[] file,string destination,Handbook book)
    {
        if(file.Length>MaxFile || !Path.IsPathFullyQualified(destination) || File.Exists(destination))throw Invalid();
        int start=Family.Length+65;
        if(file.Length<start+Tag.Length || !file.AsSpan(start).StartsWith(Tag))
        {
            Store.ImportLife(file,destination,book);
            return;
        }
        var span=file.AsSpan();
        var source=span[(start+Tag.Length)..];
        if(!span.StartsWith(Family) || span[start-1]!=10 || source.Length<8 ||
            Convert.ToHexString(SHA256.HashData(span[start..]))!=Encoding.ASCII.GetString(file,Family.Length,64))throw Invalid();
        int a=BinaryPrimitives.ReadInt32LittleEndian(source),b=BinaryPrimitives.ReadInt32LittleEndian(source[4..]);
        if(a is <2 or >MaxBook || b is <2 or >MaxBook || source.Length<8+a+b+80)throw Invalid();
        var books=Normalize(source.Slice(8,a),source.Slice(8+a,b));
        var directory=Path.GetDirectoryName(destination)!;
        if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0)throw Invalid();
        var owned=new List<string>(2);
        try
        {
            SaveNew(Path.Combine(directory,"harbor-notebook.json"),books.Harbor,owned);
            SaveNew(Path.Combine(directory,"tide-notebook.json"),books.Tide,owned);
            Store.ImportLife(source[(8+a+b)..].ToArray(),destination,book);
        }
        catch
        {
            foreach(string fileName in owned)File.Delete(fileName);
            throw;
        }
    }
}
