using System.Windows;
using System.Windows.Controls;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    int replyNumber=-1;

    void CrewMail(int actor)
    {
        libraryView=true;
        libraryCrew=actor;
        showing=foldAt=examining=bench=marginPick=replyNumber=-1;
        indexPage=0;
        Refresh();
    }

    void LetterAt(TrekLog log)
    {
        int desk=libraryCrew;
        var who=Trek.Desks[desk];
        int available=Trek.Letters(log.Count(desk));
        int no=replyNumber<0?available-1:Math.Min(replyNumber,available-1);
        var letter=Trek.Letter(desk,no);
        var arr=log.Finished.Where(v=>v.Index%6==desk).ElementAt(Trek.Deliveries[no]-1);
        var stamp=DateTimeOffset.FromUnixTimeMilliseconds(log.When(arr.Index)).ToLocalTime();
        var slip=Text(letter.Lines,15,"Ink",false,11,12);
        slip.LineHeight=25;
        Name(slip,letter.Subject,"crew.text");
        string tally=available<Trek.Deliveries.Length?$"再完成 {Trek.Deliveries[available]-log.Count(desk)} 册可读第 {available+1} 封。":"十二封回信已收齐。";
        var turn=Flow();
        if(available>1)
        {
            void Turn(int n) {replyNumber=Math.Clamp(n,0,available-1);Refresh(true,"form.letter");}
            var prev=Cmd("上一封",()=>Turn(no-1),id:"crew.prev");
            var next=Cmd("下一封",()=>Turn(no+1),id:"crew.next");
            prev.IsEnabled=no>0;
            next.IsEnabled=no<available-1;
            Append(turn,prev);
            Append(turn,next);
        }
        Append(turn,Cmd("翻到这一册",()=>{showing=arr.Index;examining=-1;Refresh();},id:"crew.volume"));
        var name=Entry(who.Key,letter.Subject,$"{who.Name}的回信　{stamp:yyyy.MM.dd}　·　{Trek.Code(arr.Index)}",
            Text($"第 {no+1} / {available} 封",13,"Mint",true));
        var paper=Paper(Stack(name,slip,new Pair(Text(tally,12),turn,160)),17);
        Name(paper,who.Name+"的回信","form.letter");
        Add(paper);
    }

    void JourneyEnd(TrekLog log)
    {
        Add(Paper(Entry("mail","所有委托都已归档","最后一封信也到了。选一个名字读回信，沿途的记录还在原处。",
            Cmd("翻阅归档",()=>Circuits(true),true,"circuit.open"))));
        var shelf=new ActionRows {Margin=new Thickness(-5,0,-5,0)};
        for(int k=0;k<Trek.Desks.Length;k++)
        {
            int desk=k;
            var owner=Trek.Desks[k];
            var last=Trek.Letter(k,Trek.Deliveries.Length-1);
            string subject=owner.Name+" · "+last.Subject;
            var cmd=Cmd(subject,()=>CrewMail(desk),id:"crew.bye."+k);
            var book=log.Finished.Last(x=>x.Index%6==desk).Sheet;
            var lastStop=Trek.Sites[book.Legs[4].Site];
            var view=new Coastline(lastStop.Id,true) {Height=87,Margin=new Thickness(0,0,0,8)};
            var mark=Text("最后一站　"+lastStop.Short,12,"Hint",false,3);
            cmd.Content=Stack(view,Text(subject,15,"Ink",true),mark);
            cmd.HorizontalAlignment=cmd.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            cmd.VerticalAlignment=VerticalAlignment.Stretch;
            cmd.Margin=new Thickness(5,0,5,10);
            cmd.Padding=new Thickness(10);
            cmd.MinWidth=184;
            cmd.SetResourceReference(Control.BackgroundProperty,"Paper");
            cmd.SetResourceReference(Control.BorderBrushProperty,"ButtonLine");
            Name(cmd,subject+"。最后一站："+lastStop.Name,"crew.bye."+k);
            cmd.ToolTip=owner.Series+"　·　十二封回信";
            shelf.Children.Add(cmd);
        }
        Add(shelf);
    }
}
