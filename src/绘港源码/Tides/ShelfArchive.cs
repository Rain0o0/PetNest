using System.Buffers.Binary;
using System.IO.Compression;

namespace PetNest.Tides;

// 小档案沿用原始格式。长档案整包压缩，解包后仍须通过原有的摘要、表结构和余额校验。
public static class ShelfArchive
{
    const int Packet=64*1024*1024;
    public const int Limit=256*1024*1024;
    static ReadOnlySpan<byte> Magic=>"PetNest-life-2\n"u8;
    public static byte[] Pack(byte[] archive)
    {
        if(archive.Length<60*1024*1024) return archive;
        if(archive.Length>Limit) throw new InvalidDataException("档案展开后超过 256 MiB。");
        using var stream=new MemoryStream();
        stream.Write(Magic);
        Span<byte> size=stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(size,archive.Length);
        stream.Write(size);
        using(var zip=new GZipStream(stream,CompressionLevel.Fastest,true)) zip.Write(archive);
        if(stream.Length>Packet) throw new InvalidDataException("压缩后的备份仍超过 64 MiB。");
        return stream.ToArray();
    }

    public static byte[] Expand(byte[] packet)
    {
        if(packet.Length>Packet) throw new InvalidDataException("备份超过 64 MiB。");
        if(!packet.AsSpan().StartsWith(Magic)) return packet;
        int start=Magic.Length+4;
        if(packet.Length<start+18) throw new InvalidDataException("压缩备份不完整。");
        int expected=BinaryPrimitives.ReadInt32LittleEndian(packet.AsSpan(Magic.Length));
        if(expected is <80 or >Limit || expected!=BinaryPrimitives.ReadInt32LittleEndian(packet.AsSpan(packet.Length-4)))
            throw new InvalidDataException("压缩备份的长度不符。");
        using var source=new MemoryStream(packet,start,packet.Length-start,false);
        using var zip=new GZipStream(source,CompressionMode.Decompress);
        using var output=new MemoryStream(Math.Min(expected,2*1024*1024));
        byte[] block=new byte[65536];
        int n;
        while((n=zip.Read(block))>0)
        {
            if(output.Length+n>expected) throw new InvalidDataException("压缩备份的内容超出声明长度。");
            output.Write(block,0,n);
        }
        if(output.Length!=expected) throw new InvalidDataException("压缩备份不完整。");
        return output.ToArray();
    }
}
