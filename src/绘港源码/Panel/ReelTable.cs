using System.Windows;
using System.Windows.Controls;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    Angler? reel;
    CatchSlip? slipped;
    readonly int[] liveCasts=new int[3];

    void ReelIn(int id)
    {
        if(pet.Game!=null) return;
        slipped=null;
        water=id/3;
        reel=new Angler(id,Random.Shared.Next());
        Refresh();
    }

    void ReelPage(Angler game)
    {
        string fish=game.Species.Name;
        string where=PierRod.Water[game.Id/3];
        hint.Text="按住水面或空格提网，松开下沉。鱼留在网里就会收线，拉力过刻度时松手。";
        void Leave()
        {
            game.Pause();
            reel=null;slipped=null;
            Refresh();
        }
        var back=Cmd("回钓点",Leave,id:"reel.leave");
        Add(new Pair(Text(where+"　/　"+fish,17,"Ink",true),back){Margin=new Thickness(0,0,0,10)});
        if(!game.Finished)
        {
            var sea=new ReelWater(game,pet.Now.Hour,()=>
            {
                if(game!=reel) return;
                if(game.Phase==ReelPhase.Caught)
                {
                    slipped=CatchSlip.Landed(game);
                    book.RecordReel(game);
                }
                if(page==15 && freeTable=="rod") Refresh();
            });
            Name(sea,"实钓水域。按住鼠标或空格上提，松开下沉，按 Esc 暂停。","reel.area");
            relayLight=()=>sea.Sun(pet.Now.Hour);
            var stop=Cmd(sea.ActionName,sea.Toggle,id:"reel.pause");
            sea.ButtonChanged=caption=>{stop.Content=caption;Name(stop,caption,"reel.pause");};
            stop.PreviewMouseLeftButtonDown+=(_,e)=>
            {
                if(game.Phase!=ReelPhase.Playing) return;
                e.Handled=true;
                sea.Pause();
            };
            var line=new Pair(Text(game.Habit.Habit,14,"Ink",true),stop);
            sea.Margin=new Thickness(0,9,0,0);
            Add(Paper(Stack(line,sea)));
            Add(new Pair(Text("越靠近网心，收线越快。稳住一秒再加 4%，每局最多三次。Esc 暂停。",12),Cmd("重新下竿",()=>ReelIn(game.Id),id:"reel.reset")));
            return;
        }
        bool caught=game.Phase==ReelPhase.Caught;
        var image=new SeaFrame(game.Id,-1,true){Height=142,Margin=new Thickness(0,0,0,10)};
        int tracking=(int)Math.Round(100*game.Tracked/Math.Max(0.001,game.Time));
        string outcome=caught?$"{game.Time:0.0} 秒收网　·　在网内 {tracking}%　·　稳网 {game.Poise} 次":game.Direction;
        string detail=caught?$"{game.Species.Detail}　个人最快 {book.Tides.Reels[game.Id]/1000.0:0.0} 秒。" :
            game.Phase==ReelPhase.Snapped?"线一直绷着。松手能卸掉拉力，鱼还在绿网里时也能收线。":"鱼在网外太久，进度退回去了。"+game.Habit.Habit;
        var actions=Flow(Cmd("再钓一次",()=>ReelIn(game.Id),true,"reel.retry"),
            Cmd("换条鱼",()=>ReelIn(water*3+(game.Id%3+1)%3),id:"reel.switch"));
        Add(Paper(Stack(image,Entry(null,outcome,detail,actions))));
        if(caught && slipped!=null)
        {
            FishMarket(slipped);
            Add(new Pair(Text("鱼谱已收录，可以把这幅鱼画摆在窗台上。",13),
                Cmd("摆到窗台",()=>{book.DisplayFish(game.Id);corner="buddy";Go(3,"shop","room");},id:"reel.pin")));
        }
    }

    void FishMarket(CatchSlip trade)
    {
        if(trade.Done)
        {
            Add(Paper(Entry("shell",trade.Paid>0 ? $"换得 {Rules.Money(trade.Paid)} 贝壳" : "已放回潮池","鱼谱和最快纪录都在。")));
            return;
        }
        long price=trade.Offer(pet);
        var release=Cmd("放回潮池",()=>{trade.Release();Refresh(true);},id:"fish.release");
        var exchange=Cmd(price>0?$"换 {Rules.Money(price)} 贝壳":"今天已收满",()=>
        {
            long paid=trade.Sell(pet);
            Refresh(true);
            if(paid==0) Notify("鱼市今天已经收满了。");
        },price>0,"fish.trade");
        exchange.IsEnabled=price>0;
        Add(Paper(Entry("shell","码头鱼市","两种钓法每天合计最多换 3 贝壳，04:00 重置。",Flow(exchange,release))));
    }
}
