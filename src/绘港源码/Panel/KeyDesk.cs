using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed record Stroke(int Key,int Gap);
    readonly List<Stroke> tape=[];
    List<Stroke>? rewindTape;
    bool loopTape;

    // 桌面的独奏区只记录用户按过的键与相邻时间，不采集麦克风，也不参与解谜计分。
    void KeyDesk()
    {
        list.Children.Clear();
        title.Text="旧琴房";
        hint.Text="用鼠标或键盘弹奏。选「录一段」后，从第一个音开始计时。";
        string[] notes=["哆","升哆","来","升来","咪","发","升发","嗦","升嗦","啦","升啦","西","高哆"];
        int[] tones=[0,10,1,11,2,12,13,3,14,4,15,16,5];
        int[] white=[0,2,4,5,7,9,11,12];
        int[] black=[1,3,6,8,10];
        Key[] letters=[Key.Q,Key.W,Key.E,Key.R,Key.T];
        const int limit=48;
        int lit=-1, at=-1, seen=generation;
        long last=0;
        bool playing=false,recording=false;
        var face=new Button[notes.Length];
        var manual=new Canvas{Width=544,Height=175,Background=Drawing.B("#294752")};
        var pulse=new DispatcherTimer(DispatcherPriority.Input);
        var fade=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(184)};
        var length=Text("",13,"Mint",true);
        Name(length,"已记录的琴键数","studio.length");
        var track=Text("",16,"Ink",true,6,6);
        Name(track,"按键记录","studio.line");
        Button begin=null!,listen=null!,loop=null!,undo=null!,clear=null!;
        begin=Cmd("录一段",Record,true,"studio.record");
        listen=Cmd("回放",Listen,id:"studio.play");
        loop=Cmd("循环播放",()=>SetLoop(),id:"studio.loop");
        undo=Cmd("退一个音",()=>{Stop();if(tape.Count>0)tape.RemoveAt(tape.Count-1);Sync();},id:"studio.undo");
        clear=Cmd("清空",Erase,id:"studio.clear");

        void Sync()
        {
            bool saved=tape.Count!=0;
            bool restore=!saved && rewindTape!=null;
            ButtonText(begin,recording?"结束录制":!saved?"录一段":"接着录","studio.record");
            ButtonText(listen,playing?"停止回放":"回放","studio.play");
            ButtonText(clear,restore?"恢复上一段":"清空","studio.clear");
            ButtonText(loop,loopTape?"循环 · 开":"循环 · 关","studio.loop");
            begin.IsEnabled=recording || tape.Count<limit;
            listen.IsEnabled=saved;
            undo.IsEnabled=saved;
            clear.IsEnabled=saved || restore;
            int right=playing?Math.Min(at+7,tape.Count):tape.Count;
            int left=Math.Max(0,right-13);
            length.Text=playing?$"回放　{at+1} / {tape.Count}":(recording?"录制中　":"")+$"{tape.Count} / {limit} 个音";
            track.Text=!saved?recording?"等你按下第一个键":"":(left==0?"":"…　")+
                string.Join("　",tape.Skip(left).Take(right-left).Select((v,n)=>playing && left+n==at?"["+notes[v.Key]+"]":notes[v.Key]))+(right<tape.Count?"　…":"");
            track.Visibility=track.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
        }
        void SetLoop(){loopTape=!loopTape;Sync();}
        void Erase()
        {
            Stop();
            if(tape.Count>0){rewindTape=[..tape];tape.Clear();}
            else if(rewindTape!=null){tape.AddRange(rewindTape);rewindTape=null;}
            Sync();
        }
        void Release()
        {
            fade.Stop();
            if(lit>=0)face[lit].Background=Drawing.B(black.Contains(lit)?"#233643":"#FFF9E8");
            lit=-1;
        }
        void Strike(int note)
        {
            Release();
            Ping(tones[note]);
            lit=note;
            face[note].Background=Drawing.B(black.Contains(note)?"#037875":"#FFCD77");
            fade.Start();
        }
        void Play(int note)
        {
            if(pet.Game!=null || seen!=generation)return;
            if(playing)Stop();
            Strike(note);
            if(recording && tape.Count<limit)
            {
                long now=Environment.TickCount64;
                int gap=last==0?tape.Count==0?0:430:(int)Math.Clamp(now-last,70,4000);
                last=now;
                tape.Add(new Stroke(note,gap));
                if(tape.Count>=limit)recording=false;
            }
            Sync();
        }
        void Stop()
        {
            recording=playing=false;
            at=-1;
            pulse.Stop();
            Release();
            Sync();
        }
        void Record()
        {
            bool next=!recording;
            Stop();
            last=0;
            recording=next && tape.Count<limit;
            Sync();
        }
        void Beat()
        {
            pulse.Stop();
            if(!playing || seen!=generation || !host.IsVisible && KeyTone.Listen==null || tape.Count==0){Stop();return;}
            if(++at>=tape.Count)
            {
                if(!loopTape){Stop();return;}
                at=0;
            }
            Strike(tape[at].Key);
            Sync();
            pulse.Interval=TimeSpan.FromMilliseconds(at+1<tape.Count?tape[at+1].Gap:540);
            pulse.Start();
        }
        void Listen()
        {
            bool next=!playing;
            Stop();
            playing=next && tape.Count>0;
            if(playing)Beat();
        }
        void Keycap(int note,double x,bool sharp,string hot)
        {
            var key=Cmd((sharp?"":notes[note]+"\n")+hot,()=>Play(note),id:"studio.tap."+note);
            key.Content=new TextBlock{Text=key.Content.ToString(),TextAlignment=TextAlignment.Center};
            key.Width=sharp?39:66;
            key.Height=sharp?98:173;
            key.VerticalContentAlignment=VerticalAlignment.Bottom;
            key.HorizontalContentAlignment=HorizontalAlignment.Center;
            key.FontSize=15;
            key.Padding=new Thickness(0,0,0,sharp?10:15);
            key.Margin=new Thickness();
            key.Background=Drawing.B(sharp?"#233643":"#FFF9E8");
            key.Foreground=Drawing.B(sharp?"#FFFFFF":"#233643");
            key.BorderBrush=Drawing.B(sharp?"#102630":"#BDAC94");
            key.BorderThickness=new Thickness(1,1,1,sharp?5:7);
            key.ToolTip=notes[note]+"　"+hot;
            Name(key,notes[note]+"，按 "+hot,"studio.tap."+note);
            Canvas.SetLeft(key,x);Canvas.SetTop(key,1);
            manual.Children.Add(key);
            face[note]=key;
        }
        for(int i=0;i<white.Length;i++)Keycap(white[i],1+68*i,false,(i+1).ToString());
        for(int i=0;i<black.Length;i++)Keycap(black[i],68*(i<2?i+1:i+2)-19.5,true,letters[i].ToString());
        var keyboard=new Viewbox{Child=manual,StretchDirection=StretchDirection.DownOnly};
        var strip=new Border{Child=keyboard,Background=Drawing.B("#294752"),CornerRadius=new CornerRadius(11),Padding=new Thickness(8,10,8,9),Margin=new Thickness(0,7,0,11)};
        var back=Cmd("回到记谱",()=>{freeTable="free";Refresh(false,"key.listen");},id:"studio.back");
        Add(new Pair(Flow(back,ReturnToHall()),KeySwitch(),206));
        Add(strip);
        Add(Paper(Stack(new Pair(length,Flow(begin,listen,loop),145,8),track,Flow(undo,clear))));
        pulse.Tick+=(_,_)=>Beat();
        fade.Tick+=(_,_)=>Release();
        manual.Unloaded+=(_,_)=>Stop();
        haltTune=Stop;
        playKey=key=>
        {
            if(!manual.IsVisible || pet.Game!=null)return false;
            int i=Slot(key),extra=Array.IndexOf(letters,key);
            if(i>=0 && i<white.Length)Play(white[i]);
            else if(extra>=0)Play(black[extra]);
            else return false;
            return true;
        };
        Sync();
    }
}
