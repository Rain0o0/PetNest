using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    string freeTable = "";
    readonly Dictionary<int, CargoRound> cargo = [];
    int dock;
    readonly PierRod rod = new();
    int water;
    readonly int[] casts = new int[3];

    int Caught => Enumerable.Range(0, PierRod.Species.Length).Count(n => book.Tides.HasFish(n));
    int Shipped => Enumerable.Range(0, CargoRound.Docks.Length).Count(n => book.Tides.Records.ContainsKey("cargo." + n));

    void Tables()
    {
        var originals = list.Children.Cast<UIElement>().ToArray();
        list.Children.Clear();
        var pair = new UniformGrid { Columns = 2, Margin = new Thickness(-5, 0, -5, 0) };
        void Table(string kind, string name, string summary, string count)
        {
            var b = Cmd(name, () => { freeTable = kind; Refresh(); }, id: "arcade." + kind);
            var art = new ArcadeArt(kind) { Width = 78, Height = 54, Margin = new Thickness(0, 0, 12, 0) };
            var row = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(art);
            row.Children.Add(Stack(Text(name, 16, "Ink", true), Text(summary, 13, "Hint", false, 2), Text(count, 12, "Mint", true, 3)));
            b.Content = row;
            b.Margin = new Thickness(5, 0, 5, 10);
            b.Padding = new Thickness(13, 11, 13, 11);
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.VerticalAlignment = VerticalAlignment.Stretch;
            b.SetResourceReference(Control.BackgroundProperty, "Paper");
            b.SetResourceReference(Control.BorderBrushProperty, "Line");
            Name(b, name + "。" + summary + count, "arcade." + kind);
            pair.Children.Add(b);
        }
        Table("cargo", "码头调箱", book.Tides.Manifest?.Day == Day ? "今天的货单已送齐。" : "八关练习，可接随机货单。", $"过关 {Shipped}/8　{(cargo.ContainsKey(dock) ? "接着搬" : "去搬箱子")}");
        Table("rod", "潮池手竿", book.Tides.Tide?.Day == Day ? "今日潮汐已完成。" : "实时收线，也能按回合钓。", $"图册 {Caught}/9　{(rod.On ? "接着钓" : "去钓鱼")}");
        Add(pair);
        Add(Paper(Entry("tower","白灯塔航图", $"按顺序收灯，算准潮水和油量。　{PassedCharts}/12 关　{Medals} 颗海星",
            Cmd(training.Count==0?"出航":"接着航行",()=>{freeTable="pilot";Refresh();},id:"arcade.pilot"))));
        OpenTables();
        Races();
        foreach (var element in originals)
        {
            if(ResultCard(element)) continue;
            var puzzle = Arcade.Games.Values.FirstOrDefault(p => Parts<TextBlock>(element).Any(t => t.Text.EndsWith(p.Title, StringComparison.Ordinal)));
            var button = Parts<Button>(element).FirstOrDefault(b => b.Content as string is "玩一局" or "先散步");
            if (puzzle == null || button == null || button.Parent is not Panel parent)
            {
                Add(element);
                continue;
            }
            string label = Parts<TextBlock>(element).First(t => t.Text.EndsWith(puzzle.Title, StringComparison.Ordinal)).Text;
            parent.Children.Remove(button);
            bool locked = button.Content as string == "先散步";
            string verb = locked ? "去旅行" : puzzle.Kind switch
            {
                "palette" => "开始配色", "beats" => "开始打拍", "shelf" => "开始排书",
                "puzzle" => "开始拼图", "sky" => "开始连星", _ => "开始计时"
            };
            ButtonText(button, verb, "timed." + puzzle.Kind);
            Name(button, verb + "：" + puzzle.Title, "timed." + puzzle.Kind);
            string help = locked ? "完成一次旅行，解锁沿途风景拼图。" : puzzle.Prompt;
            if(puzzle.Kind=="beats") help="跟着白点敲两轮，可选三种速度。";
            if(!locked && puzzle.Kind=="puzzle") help="拖动两块交换位置，拼回旅行时带回的景色。";
            if(Plus && !locked)help=Festival.Rule(puzzle.Kind);
            if(BestTimes.TryGetValue(puzzle.Kind,out int ms))
            {
                if(puzzle.Kind=="beats") help+="   "+string.Join("   ",Bars.OrderBy(a=>a.Key).Select(a=>$"{a.Key} 拍：{a.Value}/7"));
                else help+=$"   最快 {ms/1000.0:0.00} 秒";
            }
            if (locked && !pet.Modules.TripsEnabled)
            {
                button.IsEnabled = false;
                help = "恢复旅行并完成一趟行程后就能拼图。";
            }
            button.ToolTip = !button.IsEnabled && pet.Current != null ? "请先结束当前活动。" :
                locked ? help : "点击后立即开始 60 秒计时。";
            ToolTipService.SetShowOnDisabled(button, true);
            var detail = new DockPanel();
            detail.Children.Add(new ArcadeArt(puzzle.Kind) { Width = 76, Height = 51, Margin = new Thickness(0, 0, 14, 0) });
            detail.Children.Add(Stack(Text(label, 15, "Ink", true), Text(help, 13, "Hint", false, 3)));
            Add(Paper(new Pair(detail, button, 252), 13));
        }
    }

    void TimedArt()
    {
        var game = pet.Game;
        foreach(var old in Parts<Button>(list).Where(b=>b.Content as string is "继续游戏" or "暂停游戏" or "跳过这一局"))
            old.Visibility=Visibility.Collapsed;
        if (game == null || pet.Current?.Paused != false)
        {
            if(game?.Kind=="beats") beats?.Break();
            if(game!=null)
            {
                list.Children.Clear();
                Add(Paper(Entry("star","计时已暂停","点上方的「继续」回到这一局。")));
            }
            return;
        }
        var layout = Parts<UniformGrid>(list).FirstOrDefault(g => g.Children.OfType<Button>().Count() == game.Tiles.Length);
        if (layout == null) return;
        Name(layout, Arcade.Games[game.Kind].Title + "操作区", "arena." + game.Kind);
        string? scene = game.Kind == "puzzle" ? pet.Book.Routes.Values.FirstOrDefault(j => game.Theme.Contains(j.Name))?.Id ?? pet.Album().FirstOrDefault()?.Route : null;
        for(int i=0;i<layout.Children.Count;i++)
        {
            int slot=i;
            var original=(Button)layout.Children[i];
            int number = game.Tiles[slot];
            string label = original.Content?.ToString() ?? "";
            if(Plus)label=game.Kind switch
            {
                "palette"=>Festival.Flag(game,number),
                "shelf"=>Festival.Shelf(game,number),
                "puzzle"=>"拼图位置 "+(slot+1),
                _=>label
            };
            var b=Cmd(label,()=>TimedPress(slot),id:"time."+slot);
            b.IsEnabled=original.IsEnabled;
            b.Height=original.Height;
            layout.Children.RemoveAt(slot);
            layout.Children.Insert(slot,b);
            Name(b,label+"，按键 "+(slot+1),"time."+slot);
            b.ToolTip = label+"　["+(slot+1)+"]";
            b.Style = buttonStyle;
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.Padding = new Thickness(2);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.VerticalContentAlignment = VerticalAlignment.Stretch;
            b.Margin = new Thickness(3);
            b.ClearValue(Control.ForegroundProperty);
            b.SetResourceReference(Control.ForegroundProperty, "Ink");
            b.SetResourceReference(Control.BackgroundProperty, b.IsEnabled ? "Frost" : "CanvasFill");
            if (game.Selected == slot)
            {
                b.BorderThickness = new Thickness(3);
                b.SetResourceReference(Control.BorderBrushProperty, "Amber");
            }
            FrameworkElement art=Plus && game.Kind=="palette"?new FlagArt(number,Festival.Sign(game,number)):new ArcadeArt(game.Kind,number,scene,true,Plus);
            art.IsHitTestVisible=false;
            if (game.Kind == "puzzle")
            {
                b.Content = art;
                b.BorderThickness = new Thickness(3);
                if (game.Selected != slot) b.BorderBrush = Brushes.Transparent;
            }
            else
            {
                var face = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
                art.Width = game.Kind=="palette" && Plus?49:59;
                art.Height = 41;
                face.Children.Add(art);
                face.Children.Add(Text((b.IsEnabled || game.Kind=="sky" ? "" : "✓ ") + label.Replace("✧  ", ""), game.Kind=="palette" && Plus?14:16, b.IsEnabled ? "Ink" : "Hint", true));
                var body=new Grid();
                body.Children.Add(new Viewbox{Child=face,StretchDirection=StretchDirection.DownOnly,
                    Margin=new Thickness(16,0,4,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center});
                var key=Text((slot+1).ToString(),11,"Hint",true);
                key.VerticalAlignment=VerticalAlignment.Top;
                key.HorizontalAlignment=HorizontalAlignment.Left;
                key.Margin=new Thickness(4,3,0,0);
                body.Children.Add(key);
                b.Content = body;
            }
        }
        RaceCard(game,layout,scene);
        Conductor(layout,game);
    }

    Button ReturnToHall() => Cmd("回游艺室", () => { freeTable = ""; Refresh(); }, id: "arcade.back");

    int freeSlip=Random.Shared.Next(1,1000000),freeStreak;
    bool claimedSlip;

    void AnotherSlip()
    {
        if(cargo.GetValueOrDefault(-2) is not {Won:true})freeStreak=0;
        dock=-2;
        claimedSlip=false;
        freeSlip=freeSlip==int.MaxValue?1:freeSlip+1;
        cargo.Remove(-2);
        Refresh(false,"cargo.stack.0");
    }
    void Unloaded(CargoRound finished)
    {
        if(finished.Level!=-2){book.FinishCargo(finished,Day);return;}
        if(claimedSlip || !finished.Won)return;
        claimedSlip=true;
        bool exact=!finished.UsedHint && finished.Moves==finished.Puzzle.Par;
        freeStreak=exact?freeStreak+1:0;
        book.SaveRun("cargo",Total("cargo").Add(exact,freeStreak));
    }

    void CargoTable()
    {
        list.Children.Clear();
        title.Text = "码头调箱";
        hint.Text = "每次搬一个顶箱。按图案归位，留空最右侧的中转台。";
        bool manifest = dock == -1,random=dock==-2;
        if (!cargo.TryGetValue(dock, out var round) || manifest && round.Day != Day)
            cargo[dock] = round = random?new CargoRound(Challenges.Cargo(freeSlip)):new CargoRound(dock, manifest ? Day : 0);
        var log = book.Tides.Manifest;
        var table = new WrapPanel();
        for (int i = 0; i < CargoRound.Docks.Length; i++)
        {
            int level = i;
            int record = book.Tides.Records.GetValueOrDefault("cargo." + i);
            var select = Filter((record > 0 ? "✓ " : "") + (level + 1), level == dock, () => { dock = level; Refresh(); }, "cargo.level." + i);
            select.MinWidth = 38;
            select.Padding = new Thickness(8, 5, 8, 5);
            select.ToolTip = CargoRound.Docks[i].Name + (record > 0 ? $" · 最好 {record} 步" : "");
            Name(select, $"第 {i + 1} 关，{select.ToolTip}", "cargo.level." + i);
            table.Children.Add(select);
        }
        table.Children.Add(Filter(log?.Day == Day ? "✓ 今日货单" : "今日货单", manifest,
            () => { dock = -1; Refresh(false, "cargo.daily"); }, "cargo.daily"));
        table.Children.Add(Filter("随机货单",random,()=>{dock=-2;Refresh(false,"cargo.free");},"cargo.free"));
        Add(new Pair(table, ReturnToHall(), 238) { Margin = new Thickness(0, 0, 0, 7) });
        var zone = new UniformGrid { Columns = 4, Margin = new Thickness(-3, 6, -3, 10) };
        string captured=round.Layout;
        int screen=generation;
        string[] piles = captured.Split('|');
        var crates=new Landing[4];
        for (int i = 0; i < piles.Length; i++)
        {
            int index = i;
            bool lifted = round.Selected == index;
            var column = Cmd(CargoRound.Pier[i], () =>
            {
                if (manifest && round.Day != Day)
                {
                    Refresh();
                    Notify("已换成新一天的货单，请重新选箱。");
                    return;
                }
                round.Select(index);
                if (round.Won) Unloaded(round);
                Refresh(true, round.Won ? "cargo.next" : "cargo.stack." + index);
            }, id: "cargo.stack." + i);
            column.HorizontalAlignment = HorizontalAlignment.Stretch;
            column.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            column.Padding = new Thickness(2, 0, 2, 6);
            column.Margin = new Thickness(3);
            column.SetResourceReference(Control.BackgroundProperty, lifted ? "Sand" : "CanvasFill");
            column.SetResourceReference(Control.BorderBrushProperty, lifted ? "Amber" : "Line");
            var name = Text(CargoRound.Pier[index], 13, lifted ? "Amber" : "Ink", true);
            name.TextAlignment = TextAlignment.Center;
            crates[i]=new Landing(piles[index], index, lifted) { Height = 177, IsHitTestVisible = false };
            column.Content = Stack(crates[i],name);
            string contents = piles[index].Length == 0 ? "空台" : "从下到上：" + string.Join("、", piles[index].Select(x => CargoRound.Mark[x - 'A']));
            Name(column, $"{CargoRound.Pier[index]}，{contents}" + (lifted ? "，已吊起" : ""), "cargo.stack." + index);
            column.ToolTip = contents;
            if (round.Won) { column.IsHitTestVisible = false; column.Focusable = false; }
            zone.Children.Add(column);
        }
        int best = manifest ? log?.Day == Day ? log.Best : 0 : book.Tides.Records.GetValueOrDefault("cargo." + dock);
        string score = $"{round.Moves} 步　最短 {round.Puzzle.Par} 步" + (best > 0 ? $"　最好 {best} 步" : "");
        string puzzleName = random?"随机货单":manifest ? $"{DateOnly.FromDayNumber(Day):M 月 d 日}　今日货单" : $"{dock + 1}　{round.Puzzle.Name}";
        var header = new Pair(Text(puzzleName, 16, "Ink", true), Text(score, 13, "Mint", true));
        if (manifest)
        {
            var progress = log?.Progress(Day) ?? "每天 04:00 更新货单";
            Add(Text(progress + (round.UsedHint ? "　看过提示，重摆后可挑战金章。" : "　不看提示，按最短步数送齐可得金章。"), 13, "Mint", false, 0, 9));
        }
        if(random)
        {
            var stats=Total("cargo");
            Add(new Pair(Text($"送达 {stats.Finished} 单　最优 {stats.Gold} 单　连胜 {freeStreak} 单",13,"Mint",true),
                round.Won ? Text(""):Cmd("换一单",AnotherSlip,id:"cargo.swap")){Margin=new Thickness(0,0,0,8)});
        }
        void Reset() { cargo.Remove(dock); Refresh(true, "cargo.stack.0"); }
        var reset = Cmd("重新摆", Reset, id: "cargo.reset");
        if (round.Won)
        {
            string reason = round.Moves == round.Puzzle.Par ? "正好是最短走法！" : "换个先后顺序，还能再少几步。";
            int solo = manifest ? log?.Day == Day ? log.Independent ?? 0 : 0 : book.Tides.Records.GetValueOrDefault("solo." + dock);
            var next = Cmd(random?"下一单":manifest ? "看护照" : dock < 7 ? "下一关" : "随机货单", () =>
            {
                if(random || dock==7)AnotherSlip();
                else if (manifest) OpenPassport();
                else { dock = (dock + 1) % 8; Refresh(); }
            }, true, "cargo.next");
            Add(Paper(Stack(header, zone, Entry("check", "货齐了，可以开船了", reason +
                (random?"":solo > 0 ? $" 不用提示，最少 {solo} 步。" : " 下回试试不看提示。"), Flow(reset, next)))));
        }
        else
        {
            var undo = Cmd("退一步", () => { round.Undo(); Refresh(true); }, id: "cargo.undo");
            undo.IsEnabled = round.Moves > 0;
            var help = Cmd("提示", () => { round.Hint(); Refresh(true); }, id: "cargo.hint");
            var message = Text(round.Status, 14, round.Selected < 0 ? "Ink" : "Amber", true);
            AutomationProperties.SetLiveSetting(message, AutomationLiveSetting.Polite);
            var crane=new GameSurface(zone,(from,to)=>CargoRound.Transfer(piles,from,to)!=null,(from,to)=>
            {
                if(screen!=generation || !pet.Modules.Life || page!=15) return;
                if(manifest && round.Day!=Day) {Refresh();Notify("已换成新一天的货单，请重新选箱。");return;}
                if(!round.Drag(captured,from,to)) return;
                if(round.Won) Unloaded(round);
                Refresh(true,round.Won?"cargo.next":"cargo.stack."+to);
            },piles,crates);
            Name(crane,"拖动最上层的货箱，或用 1 到 4 依次选择两个码头。","cargo.drag");
            BoardKeys(zone,i=>((Button)zone.Children[i]).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));
            Add(Paper(Stack(header, crane, new Pair(message, Flow(undo, reset, help), 245))));
        }
        Add(Text(random?"首次送达计分。连续用最少步数完成且不看提示，可刷新连胜纪录。":"八关都送齐，岬会送你一面船旗。", 12));
    }

    int waveWins;
    bool waveRated;
    void NewWave()
    {
        if(rod.On || pet.Game!=null)return;
        int index=Random.Shared.Next(9);
        if(rod.Tide is {Day:0} was && index==was.Index)index=(index+1)%9;
        slipped=null;
        waveRated=false;
        rod.Cast(index,Challenges.Drift(Random.Shared.Next(),index));
        Refresh();
    }

    void RodTable()
    {
        list.Children.Clear();
        title.Text = "潮池手竿";
        hint.Text = "拉力保持在 1 到 8 之间。鱼线随浪一紧一松，趁鱼钻走前把距离收到零。";
        if(reel!=null) { ReelPage(reel); return; }
        if (rod.Tide is {Day:>0} && rod.Tide.Day != Day)
        {
            rod.Pack();
            Notify("潮水换了，今天的目标已更新。");
        }
        if (rod.Line.Status == LineState.Waiting) { FishBook(); return; }
        var target = rod.Tide;
        bool wild=target is {Day:0};
        int fish = rod.Index;
        string species = rod.Fish.Name;
        var image = new SeaFrame(fish, rod.On ? rod.Line.Distance : -1, true) { Height = 132, Margin = new Thickness(0, 0, 0, 12) };
        var castName = Text(target == null ? $"{PierRod.Water[fish / 3]}　{species}" : wild?$"自由潮　{species}　目标 {target.Par} 回合":$"今日潮汐　{species}　金章 {target.Par} 回合", 17, "Ink", true);
        var top = new Pair(castName, ReturnToHall()) { Margin = new Thickness(0, 0, 0, 10) };
        if (rod.On)
        {
            var waterLine = new UniformGrid { Rows = 1, Columns = 8, Margin = new Thickness(0, 10, 0, 12) };
            for (int i = 1; i <= 8; i++)
            {
                bool marker = rod.Line.Tension == i;
                var digit = Text(i.ToString(), 13, marker ? "White" : i is 1 or 8 ? "Amber" : "Hint", marker);
                digit.TextAlignment = TextAlignment.Center;
                var step = new Border { CornerRadius = new CornerRadius(5), Child = digit, Margin = new Thickness(2), Padding = new Thickness(2) };
                step.SetResourceReference(Border.BackgroundProperty, marker ? "ActionFill" : i is 1 or 8 ? "Sand" : "CanvasFill");
                waterLine.Children.Add(step);
            }
            string forecast = string.Join("   →   ", rod.Fish.Pull.Skip(rod.Turn).Take(3).Select(x => x.ToString("+0;-0;0")));
            var info = new Pair(Text($"还差 {rod.Line.Distance} 格　剩 {rod.Remaining} 回合", 15, "Ink", true),
                Text("拉力 " + rod.Line.Tension + "　浪头 " + forecast, 14, "Mint", true));
            var actions = new UniformGrid { Columns = 3, Margin = new Thickness(-3, 0, -3, 0) };
            for (int i = 0; i < 3; i++)
            {
                int move = i;
                var test = rod.Predict(move);
                var choice = Cmd(PierRod.Move[move], () =>
                {
                    if (target is {Day:>0} && target.Day != Day) { Refresh(); return; }
                    rod.Pull(move);
                    if(wild && !rod.On && !waveRated)
                    {
                        waveRated=true;
                        bool optimal=rod.Line.Status==LineState.Landed && rod.Turn==target!.Par;
                        waveWins=optimal?waveWins+1:0;
                        book.SaveRun("waves",Total("waves").Add(optimal,waveWins));
                    }
                    if (rod.Line.Status == LineState.Landed)
                    {
                        slipped=CatchSlip.Landed(rod);
                        book.FinishFishing(rod, Day);
                    }
                    Refresh(true, rod.On ? "rod.pull." + move : "rod.again");
                }, id: "rod.pull." + move);
                string risk = test.Status switch
                {
                    LineState.Loose => "会脱钩", LineState.Snapped => "会断线", LineState.Escaped => "来不及",
                    LineState.Landed => "能上岸", _ => $"还差 {test.Distance} 格"
                };
                bool danger = test.Status is LineState.Loose or LineState.Snapped or LineState.Escaped;
                var tag = Text(PierRod.Move[move] + new[] { "  +2", "  −1", "  −4" }[move], 14, danger ? "Amber" : "Mint", true);
                var forecastLine = Text($"拉力 {test.Tension} · {risk}", 12, danger ? "Amber" : "Hint");
                tag.TextAlignment = forecastLine.TextAlignment = TextAlignment.Center;
                choice.Content = Stack(tag, forecastLine);
                choice.Margin = new Thickness(3);
                choice.HorizontalAlignment = HorizontalAlignment.Stretch;
                choice.Padding = new Thickness(4, 6, 4, 6);
                if (danger) Warm(choice);
                Name(choice, tag.Text + "，" + forecastLine.Text, "rod.pull." + move);
                actions.Children.Add(choice);
            }
            BoardKeys(actions,i=>((Button)actions.Children[i]).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)));
            Add(Paper(Stack(top, image, info, waterLine, actions), 16));
            var putAway = Cmd("收竿", () => { rod.Pack(); Refresh(); }, id: "rod.end");
            Add(new Pair(Text("拉力先加浪头，再加按钮上的数。按 1、2、3 选动作。", 13), putAway, 230));
        }
        else
        {
            bool landed = rod.Line.Status == LineState.Landed;
            string verdict = rod.Line.Status switch
            {
                LineState.Loose => "线松了，鱼从钩边溜走了。",
                LineState.Snapped => "拉得太紧，线断了。",
                LineState.Escaped => "慢了一步，鱼钻回了石缝。",
                _ when wild=>$"用了 {rod.Turn} 回合，"+(rod.Turn==target!.Par?"正好是最快走法。":$"还能少用 {rod.Turn-target.Par} 回合。"),
                _ when target != null => rod.Turn == target.Par ? $"只用了 {rod.Turn} 回合，拿到今日金章！" :
                    $"用了 {rod.Turn} 回合，比金章多 {rod.Turn - target.Par} 回合。",
                _ => $"用了 {rod.Turn} 回合，{species}入册了。"
            };
            var again = Cmd(landed ? "换个钓点" : "再钓这条", () =>
            {
                if (landed) rod.Pack(); else rod.Cast(fish, target);
                Refresh();
            }, true, "rod.again");
            var back = Cmd(landed ? "再钓这条" : "换个钓点", () =>
            {
                if (landed) rod.Cast(fish, target); else rod.Pack();
                Refresh();
            }, id: "rod.alt");
            string detail = landed ? rod.Fish.Detail : $"刚才拉力是 {rod.Line.Tension}。留意接下来的三道浪，大浪前先松线。";
            Add(Paper(Stack(top, image, Entry(landed ? "shell" : "water", verdict, detail, Flow(back, again)))));
            if(wild)
            {
                var stats=Total("waves");
                Add(new Pair(Text($"首次挑战达标 {stats.Gold}/{stats.Finished}　连胜 {waveWins}　最高 {stats.Best}",13,"Mint",true),Cmd("下一潮",NewWave,true,"waves.next")){Margin=new Thickness(0,0,0,9)});
            }
            if(landed && slipped!=null) FishMarket(slipped);
            if (landed && target is {Day:>0})
                Add(new Pair(Text(book.Tides.Tide?.Progress(Day) ?? "今日潮汐", 13, "Mint", true),
                    Cmd("看护照", OpenPassport, id: "rod.stamps")));
            if (landed && target == null)
                Add(new Pair(Text("把鱼画挂到小屋窗前？", 13),
                    Cmd("摆到窗台", () => { book.DisplayFish(fish); corner = "buddy"; Go(3, "shop", "room"); }, id: "rod.pin")));
        }
    }

    void FishBook()
    {
        hint.Text="实钓用鼠标或空格控网，回合钓按浪头收线。两种钓法都可以换贝壳。";
        Add(new Pair(Text($"潮池图册　{Caught} / 9", 17, "Ink", true), ReturnToHall()) { Margin = new Thickness(0, 0, 0, 10) });
        var today = Challenges.Fishing(Day);
        var record = book.Tides.Tide;
        string status = record?.Day == Day ? $"今日最好 {record.Best} 回合　" : "独立计分　";
        Add(Paper(Entry("water", $"今日潮汐　{today.Fish.Name}", status + $"金章 {today.Par} 回合　每日 04:00 换潮",
            Cmd(record?.Day == Day ? "再试一次" : "挑战今日潮汐", () =>
            {
                if (today.Day == Day) rod.Cast(today.Index, today);
                Refresh();
            }, true, "rod.daily")), 14));
        var free=Total("waves");
        Add(new Pair(Text("自由潮　每局随机换鱼和浪头。"+(free.Best==0?"":$"　最高连胜 {free.Best}"),13,"Ink",true),
            Cmd("挑战自由潮",NewWave,id:"waves.cast")){Margin=new Thickness(2,0,2,10)});
        var zones = new UniformGrid { Columns = 3, Margin = new Thickness(-4, 0, -4, 5) };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            string caption = PierRod.Water[i];
            var turns = Cmd("回合钓", () =>
            {
                water = index;
                int id = index * 3 + casts[index]++ % 3;
                rod.Cast(id);
                Refresh();
            }, id: "rod.depth." + i);
            var b=Cmd(caption+" · 实钓",()=>ReelIn(index*3+liveCasts[index]++%3),id:"reel.zone."+index);
            b.Content = Stack(new SeaFrame(i * 3, -1, true) { Height = 84, Margin = new Thickness(0, 0, 0, 7) },
                Text(caption + " · 实钓", 15, "Ink", true), Text(new[] { "慢游 · 适合试手", "变速 · 留意转向", "急游 · 看准再提" }[i], 12));
            b.HorizontalAlignment = HorizontalAlignment.Stretch;
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            b.Padding = new Thickness(10);
            b.Margin = new Thickness(4);
            b.SetResourceReference(Control.BackgroundProperty, "Paper");
            b.SetResourceReference(Control.BorderBrushProperty, "Line");
            turns.Margin=new Thickness(4,0,4,5);
            turns.HorizontalAlignment=HorizontalAlignment.Stretch;
            Name(turns,caption+" · 回合钓","rod.depth."+index);
            zones.Children.Add(Stack(b,turns));
        }
        Add(zones);
        var tabs = new WrapPanel();
        for (int zone = 0; zone < 3; zone++)
        {
            int n = zone;
            tabs.Children.Add(Filter(PierRod.Water[n] + "图鉴", water == n, () => { water = n; Refresh(true); }, "rod.album." + n));
        }
        Add(tabs);
        var gallery = new UniformGrid { Columns = 3, Margin = new Thickness(-4, 0, -4, 0) };
        for (int i = water * 3; i < water * 3 + 3; i++)
        {
            int index = i;
            int best = book.Tides.Records.GetValueOrDefault(PierRod.Key(i));
            bool known=book.Tides.HasFish(i);
            int time=book.Tides.Reels.GetValueOrDefault(i);
            var label = !known ? "还没见过" : PierRod.Species[i].Name;
            var tile = Cmd(label, () => { if(time>0) ReelIn(index); else {rod.Cast(index);Refresh();} }, id: "rod.fish." + i);
            tile.HorizontalAlignment = HorizontalAlignment.Stretch;
            tile.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            tile.Content = Stack(new SeaFrame(index, -1, false, !known) { Height = 62 },
                Text(label, 14, "Ink", true), Text(!known ? "尚未钓到" : time>0?$"实钓 {time/1000.0:0.0} 秒"+(best>0?$" · {best} 回合":""):$"最快 {best} 回合 · 再钓一次", 12));
            tile.IsHitTestVisible = tile.Focusable = known;
            tile.Margin = new Thickness(4);
            tile.SetResourceReference(Control.BackgroundProperty, !known ? "Paper" : "Frost");
            tile.SetResourceReference(Control.BorderBrushProperty, "Line");
            if (known) tile.ToolTip = PierRod.Species[i].Detail;
            gallery.Children.Add(tile);
        }
        Add(gallery);
        var prints = new WrapPanel { Margin = new Thickness(0, 5, 0, 0) };
        for (int i = water * 3; i < water * 3 + 3; i++)
        {
            int id = i;
            if (!book.Tides.HasFish(i)) continue;
            var b = Filter(PierRod.Species[i].Name, book.Tides.FishSketch == i, () =>
            {
                book.DisplayFish(id);
                Refresh(true);
                Notify("窗台上换成了" + PierRod.Species[id].Name + "。");
            }, "rod.print." + i);
            prints.Children.Add(b);
        }
        if (prints.Children.Count > 0)
        {
            prints.Children.Insert(0, Text("摆到窗台　", 13, "Ink", true, 0, 6));
            Add(prints);
        }
        Add(Text("每个钓点有三种鱼。放生或出售后，图册仍保留记录。", 12, "Hint", false, 5));
    }
}
