using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    readonly Dictionary<string,FreeSet> freeSets=[];
    FreeSet? liveSet;
    FreeScore Total(string id)=>book.Tides.Runs.GetValueOrDefault(id)??new();
    void Join(string id)
    {
        if(pet.Game!=null){Go(15);return;}
        daily=null;
        if(!freeSets.TryGetValue(id,out liveSet))freeSets[id]=liveSet=new(id);
        freeTable="free";
        Go(15);
    }

    void OpenTables()
    {
        var rack=new UniformGrid{Columns=3,Margin=new Thickness(-4,2,-4,5)};
        foreach(var place in Letters.Street)
        {
            string id=place.Id;
            var stats=Total(id);
            bool playing=freeSets.TryGetValue(id,out var table) && !table.Board.Won && table.Board.Steps.Count>0;
            string sub=playing?"接着玩":stats.Finished>0?$"{stats.Finished} 局　三星 {stats.Gold}":place.Place;
            var key=Cmd(place.Game,()=>Join(id),id:"free."+id);
            key.HorizontalAlignment=HorizontalAlignment.Stretch;
            key.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            key.Margin=new Thickness(4,0,4,8);
            key.Padding=new Thickness(11,8,11,8);
            key.SetResourceReference(Control.BackgroundProperty,"Paper");
            key.SetResourceReference(Control.BorderBrushProperty,"Line");
            key.Content=Entry(id,place.Game,sub);
            Name(key,place.Game+"，"+sub,"free."+id);
            rack.Children.Add(key);
        }
        Add(Section("街角自由局　每局换题"));
        Add(rack);
    }

    void FreeBoard(FreeSet session)
    {
        list.Children.Clear();
        var r=session.Board;
        var t=r.Ticket;
        var done=Total(t.Id);
        title.Text=t.Place.Game;
        hint.Text=$"{t.Place.Place}　·　自由局 {session.Number}　·　累计完成 {done.Finished} 局，三星 {done.Gold} 局";
        var grades=new WrapPanel();
        for(int n=0;n<FreeSet.Grades.Length;n++)
        {
            int grade=n;
            var choose=Filter(FreeSet.Grades[grade],grade==session.Grade,()=>
            {
                if(session.Grade==grade)return;
                session.Deal(grade);
                Refresh(false,"free.grade."+grade);
            },"free.grade."+grade);
            choose.ToolTip="换一题 · "+FreeSet.Grades[grade];
            grades.Children.Add(choose);
        }
        void Next(){session.Deal(session.Grade);Refresh();}
        var outside=Flow(ReturnToHall());
        if(t.Id=="sound")Append(outside,Cmd("随手弹",()=>{freeTable="piano";Refresh();},id:"key.desk"));
        if(!r.Won)Append(outside,Cmd("换一题",Next,id:"free.skip"));
        Add(new Pair(grades,outside,200){Margin=new Thickness(0,0,0,7)});
        if(r.Won)
        {
            string stars=new string('★',r.Stars)+new string('☆',3-r.Stars);
            string detail=t.Id switch
            {
                "tower"=>$"耗油 {r.UsedFuel} 格，最少 {r.BestFuel} 格",
                "library"=>$"翻了 {r.Moves} 次，最多连中 {r.Longest} 对",
                "sound"=>$"共 {r.Melody.Length} 个音，错了 {r.WrongNotes} 次",
                "kitchen"=>$"两袋共 {r.TotalPacked} 个面包、{r.TotalWeight} 克，用了 {r.Moves} 步",
                _=>$"用了 {r.Moves} 步，目标 {r.Target} 步"
            };
            var picture=new VillageMap(pet.Community.Weather,pet.Now.Hour,
                Letters.Street.Where(a=>Total(a.Id).Gold>0).Select(a=>a.Id).ToHashSet()){Margin=new Thickness(0,0,0,6)};
            var actions=Flow(Cmd("下一局",Next,true,"free.next"));
            if(session.Grade<2)Append(actions,Cmd("提高难度",()=>{session.Deal(session.Grade+1);Refresh();},id:"free.raise"));
            string streak=session.Chain>0?$"连续三星 {session.Chain} 局":"";
            if(done.Best>session.Chain)streak+=(streak.Length>0?"　":"")+$"最长三星连胜 {done.Best} 局";
            var info=r.UsedHelp?"本局用过提示":r.Stars<3?r.Aim:streak;
            Add(Paper(Stack(picture,new Pair(Stack(Text(stars,22,"Amber",true,4),Text(detail,15,"Ink",true,4,3),Text(info,13)),actions,205))));
            Add(Text("地图上的星星标记拿过三星的地点。",12));
            return;
        }
        Puzzle(t,r,false,r.Aim,()=>
        {
            book.SaveRun(t.Id,session.Score(Total(t.Id)));
            Refresh(false,"free.next");
        });
        string note=t.Id=="library"?"　翻牌后撤回或重摆也算提示。":"";
        if(t.Id=="sound")
        {
            Add(Text("一遍弹对得三星。盖谱后重听、弹奏后撤回或重看乐谱，按使用提示计分。",12));
            return;
        }
        Add(Text("不用提示得两星，达标再加一星。"+note,12));
    }
}
