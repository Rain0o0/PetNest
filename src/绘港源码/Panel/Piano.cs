using System.IO;
using System.Media;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Media;

namespace PetNest.Harbor;

// 按键音效只合成单个琴音。音高、音头、弦振衰减相互独立，不加载乐曲或语音资源。
internal sealed class KeyTone : IDisposable
{
    internal const int Rate=32000;
    internal static readonly double[] Pitch=[261.6255653,293.664768,329.627557,391.995436,440,523.25113,120,184,252,325,277.18263,311.12698,349.22823,369.99442,415.30470,466.16376,493.88330];
    internal static readonly int[] Natural=[0,1,2,12,3,4,16,5];
    static readonly Lazy<byte[][]> tones=new(()=>Enumerable.Range(0,Pitch.Length).Select(Synthesize).ToArray());
    internal static Action<int,byte[]>? Listen {get;set;}
    readonly SoundPlayer?[] players=new SoundPlayer?[Pitch.Length];

    internal static byte[] Synthesize(int key)
    {
        bool drum=key is >=6 and <10;
        double frequency=Pitch[key];
        int length=drum?Rate/6:Rate*55/100;
        using var data=new MemoryStream();
        using var w=new BinaryWriter(data,Encoding.ASCII,true);
        w.Write("RIFF"u8);w.Write(36+length*2);w.Write("WAVEfmt "u8);w.Write(16);
        w.Write((short)1);w.Write((short)1);w.Write(Rate);w.Write(2*Rate);w.Write((short)2);w.Write((short)16);
        w.Write("data"u8);w.Write(length*2);
        for(int n=0;n<length;n++)
        {
            double t=(double)n/Rate;
            double angle=2*Math.PI*frequency*t;
            double envelope=(1-Math.Exp(-t*(drum?1100:480)))*Math.Min(1,(length-n)/560.0);
            double sound=drum?
                Math.Exp(-26*t)*(.74*Math.Sin(angle+2.4*(1-Math.Exp(-90*t)))+.21*Math.Sin(1.59*angle)+.14*Math.Sin(3.36*angle)):
                Math.Exp(-5*t)*(.57*Math.Sin(angle)+.16*Math.Sin(1.003*angle))+
                Math.Exp(-8*t)*(.24*Math.Sin(angle*2.001)+.09*Math.Sin(angle*3.009))+
                Math.Exp(-20*t)*(.063*Math.Sin(angle*4.03)+.045*Math.Sin(angle*6.05));
            w.Write((short)(envelope*sound*(drum?8900:8100)));
        }
        return data.ToArray();
    }

    public bool Play(int key)
    {
        var clip=tones.Value[key];
        if(Listen is {} sink){sink(key,clip);return true;}
        try
        {
            if(players[key] is not {} player)
            {
                players[key]=player=new SoundPlayer(new MemoryStream(clip,false));
                player.Load();
            }
            player.Play();
            return true;
        }
        catch(Exception e) when(e is IOException or InvalidOperationException or TimeoutException or System.ComponentModel.Win32Exception){return false;}
    }

    public void Dispose()
    {
        foreach(var player in players)
        {
            if(player==null)continue;
            player.Stream?.Dispose();
            player.Dispose();
        }
        Array.Clear(players);
    }
}

public sealed partial class HarborPanel
{
    readonly KeyTone piano=new();
    Action? haltTune;

    void Ping(int key)
    {
        if(book.Tides.QuietKeys || KeyTone.Listen==null && !host.IsVisible)return;
        if(!piano.Play(key))Notify("音频设备不可用，仍可按亮起的琴键练习。",true);
    }

    Button KeySwitch(Action? changed=null)
    {
        Button toggle=null!;
        string Caption()=>book.Tides.QuietKeys?"音效 · 关":"音效 · 开";
        toggle=Cmd(Caption(),()=>
        {
            book.MuteKeys(!book.Tides.QuietKeys);
            ButtonText(toggle,Caption(),"key.sound");
            changed?.Invoke();
        },id:"key.sound");
        toggle.ToolTip="旧琴房和节奏游戏的按键声";
        return toggle;
    }

    // 示范和手动演奏共用按键。翻页、重置、窗口隐藏或用户接管都会停止示范。
    Action<int> WirePiano(Round r,UniformGrid board,WrapPanel notes,Action<int> turn,Action redraw)
    {
        var pulse=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(505)};
        var fade=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(218)};
        int position=-1,lit=-1;
        int screen=generation;
        Button listen=null!;
        string Caption()=>book.Tides.QuietKeys?r.Playing?"再看一遍":"看示范":r.Playing?"再听一遍":"听一遍";
        void Release()
        {
            fade.Stop();
            if(lit>=0)
            {
                var tile=(Tile)((Button)board.Children[lit]).Content;
                tile.Down=false;
                tile.InvalidateVisual();
                lit=-1;
            }
        }
        void Strike(int i)
        {
            Release();
            Ping(KeyTone.Natural[i]);
            lit=i;
            var tile=(Tile)((Button)board.Children[i]).Content;
            tile.Down=true;
            tile.InvalidateVisual();
            fade.Start();
        }
        void Stop()
        {
            pulse.Stop();
            position=-1;
            Release();
            ButtonText(listen,Caption(),"key.listen");
        }
        void Beat()
        {
            if(position<0 || position>=r.Melody.Length || screen!=generation || !host.IsVisible && KeyTone.Listen==null){Stop();return;}
            Strike(r.Melody[position++]);
        }
        void Start()
        {
            if(position>=0){Stop();return;}
            r.ListenAgain();
            redraw();
            position=0;
            ButtonText(listen,"停止示范","key.listen");
            pulse.Start();
            Beat();
        }
        fade.Tick+=(_,_)=>Release();
        pulse.Tick+=(_,_)=>Beat();
        haltTune=Stop;
        board.Unloaded+=(_,_)=>Stop();
        listen=Cmd(Caption(),Start,id:"key.listen");
        listen.ToolTip="盖住乐谱后再看示范，记作使用提示。";
        Append(notes,listen);Append(notes,KeySwitch(Stop));
        playKey=key=>
        {
            int i=Slot(key);
            if(!board.IsVisible || i<0 || i>=r.Tiles.Length || pet.Game!=null)return false;
            turn(i);
            return true;
        };
        return i=>
        {
            Stop();
            if(i>=0)Strike(i);
            else ButtonText(listen,book.Tides.QuietKeys?"再看一遍":"再听一遍","key.listen");
        };
    }
}
