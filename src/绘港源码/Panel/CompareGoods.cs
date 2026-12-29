using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Domain;
using PetNest.Tides;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    readonly Dictionary<string,string> shelfMetric=[];

    // 排序时复用商品行和原来的购买控件，数量、单价和付款方式不变。
    void CompareHeader(string group,StockRow[] rows,StackPanel box,bool bag,
        Dictionary<string,long> offers,Action changed)
    {
        var metrics=new List<(string Key,string Label)>();
        if(group is "food" or "toy" or "gift" && rows.Length>1)
        {
            foreach(var pair in new[]{("satiety","饱腹"),("energy","精力"),("mood","心情")})
                if(rows.Any(row=>PierMarket.Effect(pet.Book.Stock[row.Id],pair.Item1)>0))metrics.Add(pair);
        }
        if(group is "material" or "gear" && rows.Any(x=>x.More.Length>0))metrics.Add(("use",group=="gear"?"适用路线":"能做什么"));
        if(metrics.Count==0)return;
        var natural=rows.ToArray();
        var bar=new WrapPanel();
        var options=new Dictionary<string,Button>();
        var heading=(FrameworkElement)box.Children[0];
        box.Children.RemoveAt(0);
        box.Children.Insert(0,new Pair(heading,bar,210,8));
        var key=shelfMetric.GetValueOrDefault(group,"");
        if(metrics.All(m=>m.Key!=key))key="";
        int Gain(StockRow row)=>PierMarket.Recovered(pet.Book.Stock[row.Id],pet.State,key);
        void Sync()
        {
            foreach(var (item,button) in options)
            {
                if(key==item)Primary(button);else Secondary(button);
                AutomationProperties.SetItemStatus(button,key==item?"已选中":"");
            }
            var order=key=="" || key=="use"?natural:natural.OrderByDescending(Gain)
                .ThenBy(x=>bag?0:offers.GetValueOrDefault(x.Id)).ToArray();
            if(!rows.SequenceEqual(order))
            {
                box.Children.RemoveRange(1,rows.Length);
                order.CopyTo(rows,0);
                foreach(var row in rows)box.Children.Add(row.Container);
            }
            var label=metrics.FirstOrDefault(m=>m.Key==key).Label;
            foreach(var row in rows)
            {
                var item=pet.Book.Stock[row.Id];
                string extra="";
                if(key=="use")extra=row.More;
                else if(key!="")
                {
                    int actual=Gain(row);
                    if(actual>0)
                    {
                        extra=$"现在用：{label} +{actual}";
                        if(!bag && group=="food" && offers.TryGetValue(row.Id,out var unit))
                            extra+=$"　每点 {unit/100m/actual:0.##} 贝壳";
                    }
                    else if(PierMarket.Effect(item,key)>0)
                        extra=PierMarket.Value(item,pet.State)>=100?PierMarket.Preview(item,pet.State)+"，暂不能用":label+"已满";
                }
                if(row.Recipes!=null)row.Recipes.Visibility=key=="use"?Visibility.Visible:Visibility.Collapsed;
                row.Extra.Text=extra;
                row.Extra.Visibility=extra.Length>0?Visibility.Visible:Visibility.Collapsed;
            }
        }
        foreach(var (kind,label) in metrics)
        {
            var button=Filter(kind=="use"?label:label+" ↓",key==kind,()=>
            {
                if(!list.IsAncestorOf(box))return;
                key=key==kind?"":kind;
                shelfMetric[group]=key;
                Sync();changed();
            },"shelf.sort."+group+"."+kind);
            button.ToolTip=kind=="use"?"展开或收起物品的具体用途":$"按现在实际能恢复的{label}从多到少排列，再点一次恢复原顺序。";
            button.FontSize=12;
            button.Padding=new Thickness(8,3,8,3);
            button.MinHeight=27;
            button.Margin=new Thickness(4,0,0,3);
            bar.Children.Add(button);
            options[kind]=button;
        }
        Sync();
    }
}
