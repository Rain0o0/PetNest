using System.Windows;
using System.Windows.Controls;
using PetNest.Contracts;
using PetNest.Tides;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    string corner = "buddy";
    string? roomReply;

    void Room()
    {
        var current = pet.Room;
        var stamp = book.Display;
        int hour = pet.Now.Hour;
        var herb = pet.Garden;
        long time = pet.Now.ToUnixTimeMilliseconds();
        bool travel = pet.Trip != null;
        if (pet.Now >= replyUntil || travel) roomReply = null;
        var view = new RoomView(current, book.Tides.Landscape ?? stamp?.Id ?? "tower", hour,
            pet.Community.Weather, PetNest.Tides.Daylight.Night(hour), travel, roomReply != null, pet.State.Skills.Values.Sum() > 0,
            book.Data.Practice.Count >= 4, Letters.Street.All(a => book.Earned(a.Id) > 0),
            herb == null ? 0 : time >= herb.End ? 3 : time >= herb.Start + 900000 ? 2 : 1, pet.Exhibits().Count, book.Tides.FishSketch, Shipped == 8);
        var map = new InteriorMap(view) { Margin = new Thickness(0, 0, 0, 10) };
        if (!travel) Follow(map);
        title.Text = "窗边小屋";
        hint.Text = $"已摆放 {current.Items.Count} / 7 件　点位置换摆件，点桌宠查看状态。";
        string ItemName(string id) => id == "lamp" && pet.State.Lamp.Length != 0 ? pet.State.Lamp : pet.Book.Stock[id].Name;
        foreach (var spot in Drawing.Corners)
        {
            string key = spot.Key;
            string? item = current.Items.GetValueOrDefault(key);
            bool selected = corner == key;
            string label = key == "buddy" ? travel ? "在旅途" : "陪一会儿" : (item != null ? "" : "＋") + DailyLife.Corners[key];
            var b = Cmd(label, () =>
            {
                corner = key;
                roomReply = null;
                Refresh(true, "room.choices");
            }, id: "room." + key);
            b.Style = mapStyle;
            b.MinHeight = 25;
            b.MinWidth = 58;
            b.Padding = new Thickness(7, 3, 7, 3);
            b.FontSize = 12;
            b.Foreground = Drawing.B(selected ? "#223E43" : "#FFFCE9");
            b.Background = Drawing.B(selected ? "#FFDC7F" : item != null || key == "buddy" ? "#175E59" : "#614738");
            b.BorderBrush = Drawing.B(selected ? "#80502E" : "#FFF2CC");
            b.ToolTip = item == null ? key == "buddy" ? "查看桌宠的状态" : "选择" + DailyLife.Corners[key] + "的摆件" : ItemName(item);
            map.Children.Add(b);
        }
        var remainder = list.Children.Cast<UIElement>().Skip(2).ToList();
        if (remainder.FirstOrDefault() is WrapPanel or TextBlock) remainder.RemoveAt(0);
        list.Children.RemoveRange(1, list.Children.Count - 1);
        Add(map);
        bool showShop = true;
        if (corner == "buddy") Care(view);
        else
        {
            string? now = current.Items.GetValueOrDefault(corner);
            var slot = DailyLife.Corners[corner];
            string key = corner == "wall2" ? "wall" : corner;
            var allowed = pet.Book.Stock.Values.Where(g => g.Use.Id == "place" && g.Use.Slot == key).ToArray();
            var names = string.Join("、", allowed.Select(g => g.Name));
            string note = now switch
            {
                "lamp" => "每天 19:00 亮灯，早上 6:00 熄灯。",
                "pot" => view.Plant switch { 0 => "花盆空着，种一包花种吧。", 1 => "花种刚埋进土里。", 2 => "小叶子已经冒头了。", _ => "香草长成了，能收两份。" },
                "frame" => current.Photo == null ? "在下面的相框栏里选一张旅行卡。" : "收起相框会摘下卡片，原信还在信箱里。",
                "bell" => "海风吹过来，两颗珠子碰在了一起。",
                "album" => "左一张，右一张，给下回旅行留着中间的位置。",
                "lantern" => "薄纸透着橘色的光，晚上从街口就能认出这扇窗。",
                "house" => "码头只有手掌大，连塔上的窗都看得清。",
                "prints"=>"画纸上的叶脉是白色的，洗出来的底色像深海。",
                "skymap"=>"从那七颗亮星往北，能找到北极星。",
                "starclock"=>"表盘下半截是海水的颜色。",
                "pennants"=>"从旧船帆上剪下的三角旗，最边上那面留着一小块帆号。",
                "globe"=>"从这里一直往东绕，最后又回到港口。",
                "jukebox"=>"唱针抬起来了，唱片还在惯性里转。",
                "greenbox"=>"玻璃上结了一层薄雾，最里面的蕨叶刚好冒头。",
                _ => $"可摆放：{names}。"
            };
            var panel = Stack(Text(slot + "　" + (now == null ? "空着" : ItemName(now)), 15, "Ink", true),
                Text(note, 13, "Hint", false, 3, 9));
            var choices = new WrapPanel();
            void Choice(string label, string id, Action action, bool main = false)
            {
                var b = Cmd(label, action, main, "room." + id);
                b.Margin = new Thickness(0, 0, 6, 4);
                choices.Children.Add(b);
            }
            if (now != null) Choice("收起" + pet.Book.Stock[now].Name, "hide", () =>
            {
                if (pet.Room.Items.GetValueOrDefault(corner) != now) { Refresh(true); return; }
                pet.Use(now);
                Refresh(true);
            });
            foreach (var item in allowed.Where(g => g.Id != now))
            {
                if (pet.Free(item.Id) > 0)
                {
                    bool move = current.Items.ContainsValue(item.Id);
                    Choice((move ? "移来" : "放上") + item.Name, "put." + item.Id, () =>
                    {
                        var latest = pet.Room;
                        var slots = latest.Items.Where(kv => kv.Value != item.Id).ToDictionary();
                        slots[corner] = item.Id;
                        pet.Furnish(latest with { Items = slots });
                        Refresh(true);
                    }, true);
                }
                else if (pet.Book.Recipes.ContainsKey(item.Id))
                {
                    Choice("看" + item.Name + "做法", "recipe." + item.Id, () => RecipePage(item.Id));
                }
            }
            if (corner == "sill") Choice("去窗台花园", "garden", () => Go(13, "workTab", "plant"), now == "pot");
            if (corner == "lamp" && now != null) Choice("给灯取名", "name", () =>
            {
                shelfTab = "";
                QueueTarget(host, "shelf.lamp.name");
                Go(3, "shop", "bag");
            });
            showShop = choices.Children.Count > 0;
            if (!showShop) Choice("挑摆件", "decor", () => Go(3, "shop", "decor"));
            panel.Children.Add(choices);
            Add(Paper(panel));
        }
        if (list.Children[^1] is Border choicesCard)
            Name(choicesCard, corner == "buddy" ? "桌宠状态与照料" : DailyLife.Corners[corner] + "的摆放操作", "room.choices");
        var gallery = Flow(Cmd($"纪念展  {view.Gifts}/3", () => Go(3, "shop", "exhibit")), Cmd("换窗景", Album));
        if (showShop) Append(gallery, Cmd("挑摆件", () => Go(3, "shop", "decor")));
        string next = !view.Books ? "上完第一课，桌上就会多一摞书。" :
            !view.Pencils ? $"再答对 {4 - book.Data.Practice.Count} 道练习，桌上就有一只笔筒了。" :
            !view.Flags ? "六位街坊各寄来一张明信片，窗沿就能挂满彩旗。" : "六位街坊捎来的彩旗，都挂在窗边了。";
        Add(new Pair(Text(next, 12), gallery, 200) { Margin = new Thickness(0, 0, 0, 12) });
        if (book.Tides.Landscape is string landscape)
        {
            var coast = pet.Book.Routes[landscape];
            string previous = book.Data.Pin == null ? "白灯塔" : "原来的明信片";
            Add(Paper(Postmark(coast, "窗外是" + coast.Name, $"收起这幅画，窗外就能再看到{previous}。", Cmd("收起风景", () =>
            {
                book.Window(null);
                Refresh(true);
            }, id: "room.unpin-view"))));
        }
        if (book.Tides.FishSketch is int fish)
            Add(Paper(Entry("water", $"窗台小画　{PierRod.Species[fish].Name}", PierRod.Species[fish].Detail,
                Cmd("收起小画", () => { book.DisplayFish(null); Refresh(true); }, id: "room.unpin-fish"))));
        if (view.DockFlag) Add(Text("八趟货都送齐了，岬带来一面星港的船旗，插在窗台上。", 13, "Mint", false, 0, 10));
        foreach (var row in remainder)
        {
            if (!pet.Modules.TripsEnabled)
                foreach (var b in Parts<Button>(row).Where(b => b.Content as string == "去旅行")) b.Visibility = Visibility.Collapsed;
            Add(row);
        }
    }

    void Care(RoomView view)
    {
        if (view.Away)
        {
            Add(Paper(Entry("boat", "桌宠出门了", "等它回家，再一起吃点东西。", Cmd("看行程", () => Go(12, "journeyTab", "plan")))));
            return;
        }
        var current = pet.State;
        var snack = new WrapPanel();
        void AddChoice(Button b)
        {
            b.Margin = new Thickness(0, 0, 7, 4);
            snack.Children.Add(b);
        }
        if (current.Satiety < 35) AddChoice(Meal("meal.room"));
        var pat = Cmd("摸摸头", Pat, current.Satiety >= 35, "room.pat");
        AddChoice(pat);
        var stock = pet.Book.Stock.Values.Where(g => g.Kind is "food" or "toy" && pet.Free(g.Id) > 0).ToArray();
        foreach (var g in stock)
        {
            string label=PierMarket.Verb(g)+g.Name+(g.Use.Consume?" × 1":"");
            var use = Cmd(label, () =>
            {
                if (pet.Trip != null) return;
                var before=pet.State;
                pet.Use(g.Id);
                string reaction = g.Id switch
                {
                    "fruit" => "咔嚓一声，苹果只剩个小核。",
                    "riceball" => "最后一粒米粘在嘴角了。",
                    "bento" => "打开盒盖，先挑走了苹果。",
                    "tea" => "捧着杯子喝了一小口，眼睛亮了。",
                    "ball" => "转了半天，终于拼出一整面颜色。",
                    "kite" => "小风筝在窗边兜了一圈。",
                    "cracker"=>"饼干屑全留在空袋底下了。",
                    "eggroll"=>"卷得很紧，咬开才闻到紫菜香。",
                    "corn"=>"玉米尖上烤得最焦的那块先被吃掉了。",
                    "soymilk"=>"杯壁上挂着一层薄薄的豆皮。",
                    "lime"=>"最后一串气泡也破了。",
                    "peach"=>"杯底还藏着两粒果干。",
                    "sandwich"=>"切开的那一面，蛋黄还热着。",
                    "porridge"=>"粥晾了片刻，刚好入口。",
                    "plum"=>"第一口酸，第二口就喝出茶香来了。",
                    "miso"=>"汤泡进饭里，碗里一粒米也没剩。",
                    "cocoa"=>"搅拌棒上还粘着些可可。",
                    "noodle"=>"最后一点酱也拌进了面里。",
                    "chowder"=>"汤里还吃得到整粒玉米。",
                    "salmon"=>"外皮煎得正脆。",
                    "pilaf"=>"饭焖得松软，坚果还是脆的。",
                    "picnic"=>"篮子清空了，正好装回餐具。",
                    "spin"=>"陀螺转到桌沿，打了个圈又回来了。",
                    "ring"=>"最后一只圈在杆上晃了两下，没掉下来。",
                    "drum"=>"这一小节把重拍留在了最后。",
                    "maze"=>"钢珠在死路里来回滚了两次，终于找对了岔口。",
                    "hoop"=>"球擦着篮板落进了网里。",
                    "blocks"=>"积木搭到了窗沿那么高。",
                    "chess"=>"借着对面的棋子连跳了三步。",
                    "whistle"=>"窗外的鸟也跟着叫了一声。",
                    "train"=>"发条刚好够小火车绕书架跑一圈。",
                    "hammock"=>"吊床越晃越慢，差点睡着。",
                    _ => g.Name+"。"
                };
                replyUntil = pet.Now.AddMinutes(3);
                var after=pet.State;
                var gains=new[]{("饱腹",after.Satiety-before.Satiety),("心情",after.Mood-before.Mood),("精力",after.Energy-before.Energy)};
                roomReply = reaction + string.Join("，",gains.Where(k=>k.Item2>0).Select(k=>k.Item1+" +"+k.Item2))+"。";
                Refresh(true);
            }, id: "care." + g.Id);
            WatchItem(use,g,label,true);
            if (current.Satiety < 35 && g.Use.Stat == "satiety") Warm(use);
            AddChoice(use);
        }
        if (!stock.Any(g => g.Kind == "food")) AddChoice(Cmd("挑点吃的", () => Go(3, "shop", "food")));
        if (!stock.Any(g => g.Kind == "toy")) AddChoice(Cmd("挑件玩具", () => Go(3, "shop", "toy")));
        string Message() => pet.Now<replyUntil && roomReply!=null ? roomReply :
            pet.State.Satiety<35 ? "饿了 · "+Sunrise.Explain(host,pet) : pet.State.Energy<35 ? "有点累，歇一会儿吧。" :
            pet.Community.Weather=="阵雨" ? "听，雨滴落在窗台上。" : pet.Community.Weather=="海雾" ? "窗玻璃上起雾了。" :
            PetNest.Tides.Daylight.Night(pet.Now.Hour) ? "岸边的灯亮了，坐一会儿吧。" :
            PetNest.Tides.Daylight.Glow(pet.Now.Hour) ? "窗框的影子一直伸到地板上。" : "窗边留了个位置，过来坐一会儿吧。";
        var message=Text(Message(),14,"Ink",true);
        Name(message,message.Text,"room.message");
        relayLight=()=>{
            message.Text=Message();
            Name(message,message.Text,"room.message");
        };
        Add(Paper(Stack(new Pair(message,
            Text($"精力 {current.Energy}　饱腹 {current.Satiety}　心情 {current.Mood}", 13, "Mint", true), 190)
            { Margin = new Thickness(0, 0, 0, 9) }, snack)));
    }
}
