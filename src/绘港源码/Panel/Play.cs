using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using PetNest.Domain;

namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    readonly Dictionary<string, Round> rounds = new();
    Ticket? visiting;
    Ticket? daily;
    Ticket? openCard;

    void Map()
    {
        visiting = null;
        Go(14, "area", "walk");
    }

    void Begin(Ticket ticket, bool replay = false)
    {
        if (pet.Game != null)
        {
            Notify("先回游艺室结束计时游戏。", true);
            return;
        }
        if (ticket.Day == 0 && ticket.Chapter > book.Earned(ticket.Id)) return;
        if (ticket.Day != 0 && ticket.Day != Day) ticket = Ticket.Daily(Day);
        if (replay || !rounds.ContainsKey(ticket.Key)) rounds[ticket.Key] = new Round(ticket);
        if (ticket.Day != 0) { daily = ticket; Go(15); }
        else { visiting = ticket; Go(14, "area", "walk"); }
    }

    void Walk()
    {
        var day = pet.Community;
        relayLight=()=>hint.Text = LocalSky()+"　选地点解谜。每处 3 张明信片，不限时。";
        var lit = Letters.Street.Where(a => book.Earned(a.Id) > 0).Select(a => a.Id).ToHashSet();
        var map = new VillageMap(day.Weather, pet.Now.Hour, lit) { Margin = new Thickness(0, 2, 0, 11) };
        foreach (var spot in Drawing.Spots)
        {
            var place = Letters.Find(spot.Id);
            var actor = pet.Book.People[spot.Id];
            int done = book.Earned(spot.Id);
            var tab = Cmd(place.Place, () => Begin(book.Next(place.Id)), id: "map." + place.Id);
            tab.Style = mapStyle;
            tab.Foreground = Drawing.B("#FFF7DC");
            tab.Background = Drawing.B(done > 0 ? "#156B60" : "#203F4C");
            tab.BorderBrush = Drawing.B("#FDF5CD");
            tab.Padding = new Thickness(9, 3, 9, 3);
            tab.MinWidth = 80;
            tab.MinHeight = 28;
            tab.FontSize = 12.5;
            tab.Content = $"{place.Place}  {done}/3";
            tab.ToolTip = done >= 3 ? $"已收齐。重玩{actor.Name}的{place.Game}，不会重复发放明信片。" :
                $"{actor.Name} · {place.Game}　{book.Next(spot.Id).Story.Title}";
            Name(tab, $"{place.Place}，{actor.Name}的{place.Game}，已完成 {done} 封", "map." + place.Id);
            map.Children.Add(tab);
        }
        Add(map);
        Add(DeliveryEntry());
        var letter = Ticket.Album.OrderBy(x => x.Chapter).FirstOrDefault(t => book.Score(t) == null);
        if (pet.Game != null)
        {
            Add(Paper(Entry("star", "游艺室还有一局", "先把计时游戏玩完，再来收信。", Cmd("回游艺室", () => Go(15), true))));
        }
        else if (letter.Id != null)
        {
            var name = pet.Book.People[letter.Id].Name;
            var pending = rounds.Values.FirstOrDefault(r => !r.Won && r.Ticket.Day == 0 && r.Steps.Count != 0);
            if (pending != null)
            {
                var t = pending.Ticket;
                Add(Paper(Entry(t.Id, t.Story.Title, $"{t.Place.Place}的{pet.Book.People[t.Id].Name}还在等你。{pending.Status}。",
                    Cmd("接着玩", () => Begin(t), true, "map.resume"))));
            }
            else Add(Paper(Entry(letter.Id, $"{name}的便条　{letter.Story.Title}", letter.Story.Request,
                Cmd(letter.Place.Game, () => Begin(letter), true, "map.suggest"))));
        }
        else
        {
            Add(Paper(Entry("star", "六处灯火都亮了", "十八张明信片收齐了。哪一处风景最想带回家？", Cmd("挑张明信片", Album, true))));
        }
        var actorToday = pet.Book.People[day.Visitor];
        var footer = Flow(Cmd($"明信片  {book.Count}/18", Album, id: "album"),
            Cmd(day.Response == 0 ? $"{actorToday.Name}来串门了" : "今天的来客", () => Go(14, "area", "visit"), id: "map.visit"));
        Add(new Pair(Text(lit.Count == 0 ? "解谜不花贝壳。明信片可换成小屋窗景。" :
            $"已拜访 {lit.Count} / 6 处。有明信片的地方会亮起星星。", 12), footer, 156));
    }

    void Games()
    {
        if (pet.Game != null)
        {
            freeTable = "";
            TimedArt();
            hint.Text = Plus?pet.Game.Kind=="beats"?Festival.Rule("beats"):"进阶　·　点方块或按对应的数字键。":pet.Game.Kind switch
            {
                "beats"=>"点鼓面或按 1–4，按谱敲两轮。音序决定通关，节奏另计分。",
                "puzzle"=>"拼回旅行时带回的风景。",
                _=>"每局 60 秒。点方块或按左上角标出的数字键。"
            };
            return;
        }
        int day = Day;
        if (daily is { } current && current.Day == day)
        {
            list.Children.Clear();
            Play(current);
            return;
        }
        if (daily != null) rounds.Remove(daily.Value.Key);
        daily = null;
        if (freeTable=="free" && liveSet!=null) { FreeBoard(liveSet);return; }
        if(freeTable=="piano" && liveSet?.Board.Ticket.Id=="sound"){KeyDesk();return;}
        if (freeTable == "pilot") { PilotDesk(); return; }
        if (freeTable == "cargo") { CargoTable(); return; }
        if (freeTable == "rod") { RodTable(); return; }
        hint.Text = "每日题、货单和潮汐在 04:00 更新。自由局不限时。";
        Tables();
        var ticket = Ticket.Daily(day);
        var best = book.Score(ticket);
        var row = Entry(ticket.Id, "今日一局　" + ticket.Place.Game,
            best == null ? $"来自{ticket.Place.Place}，不限时。可以中途离开，回来接着玩。" : $"今天最好 {best.Best} 步。换题前可以再试几次。",
            Flow(Cmd("逛小镇", Map, id: "games.walk"), Cmd(best == null ? "试一局" : "再玩一次", () => Begin(ticket, best != null), true, "daily")));
        list.Children.Insert(Parts<Button>(list).Any(b=>AutomationProperties.GetAutomationId(b)=="timed.retry")?1:0, Paper(row));
    }

    void ReturnFrom(Ticket t)
    {
        if (t.Day == 0) Map();
        else { daily = null; Refresh(); }
    }

    void Play(Ticket t)
    {
        if (!rounds.TryGetValue(t.Key, out var round)) rounds[t.Key] = round = new Round(t);
        bool today = t.Day != 0;
        var resident = pet.Book.People[t.Id];
        title.Text = today ? "今日一局" : t.Place.Place;
        hint.Text = today ? $"{DateOnly.FromDayNumber(t.Day):M 月 d 日}　不限时，不消耗贝壳和精力。"
            : $"{resident.Name}  ·  {resident.Role}　　第 {t.Chapter + 1} 封，共 3 封";
        string back = today ? "回游艺室" : "返回街景";
        var menu = Flow(Cmd(back, () => ReturnFrom(t), id: "back"),
            today ? Cmd("收集明信片", Map) : Cmd("居民故事", () => StoryOf(t.Id), id: "game.story"));
        if (round.Won)
        {
            if (!today) Add(Postcard(t, true));
            else
            {
                var score = book.Score(t);
                Add(Paper(Entry(t.Id, $"{t.Place.Game}　用了 {round.Moves} 步",
                    score == null ? "换题了，这一局不再计入今天的成绩。" :
                    $"今天最好 {score.Best} 步。" + (score.Solo is int solo ? $"不用提示时，最好 {solo} 步。" : "不看提示再试试？"))));
            }
            var actions = Flow(Cmd(back, () => ReturnFrom(t), id: "back"), Cmd("再玩一次", () => Begin(t, true), id: "replay"));
            if (!today)
            {
                if (t.Chapter < 2) Append(actions, Cmd("拆下一封", () => Begin(new(t.Id, t.Chapter + 1)), true, "next"));
                else Append(actions, Cmd("翻明信片册", Album, true, "album"));
            }
            Append(actions,Cmd("自由局",()=>Join(t.Id),id:"play.free"));
            Add(actions);
            return;
        }
        var header = new Pair(Text(today ? t.Place.Game : t.Story.Title, 18, "Ink", true), menu, 160)
            { Margin = new Thickness(1, 0, 0, 10) };
        Add(header);
        if (pet.Game != null)
        {
            Add(Paper(Entry("star", "游艺室还有一局", "计时赛结束后可继续解谜。", Cmd("回游艺室", () => Go(15)))));
            return;
        }

        Puzzle(t, round, today, today ? resident.Name + "把新题放在桌上了。" : t.Story.Request, () =>
        {
            book.Finish(round, Day);
            Refresh(false, "back");
        }, !today);
    }

    void Puzzle(Ticket t, Round round, bool today, string request, Action finish, bool showPostcard = false)
    {
        var c = round.Columns;
        bool music=t.Id=="sound";
        Action<int>? strike=null;
        double side = music ? c==2?100:84 : t.Id=="tower" ? (c==4?78:64) : c switch { 5 => 54, 4 => 66, 3 => 82, _ => 96 };
        double span=music?round.Tiles.Length==4?76:64:side;
        int columns=music?round.Tiles.Length:c;
        var board = new UniformGrid { Columns = columns, Width = columns * span, Height = music?151:round.Tiles.Length / c * side,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var progress = Text("", 15, "Mint", true, 8, 3);
        AutomationProperties.SetLiveSetting(progress, AutomationLiveSetting.Polite);
        var order = t.Id == "kitchen" ? new Grid { Margin = new Thickness(0, 8, 0, 4),
            HorizontalAlignment = HorizontalAlignment.Left } : null;
        if (order != null) AutomationProperties.SetLiveSetting(order, AutomationLiveSetting.Polite);
        var reply = Text("", 13, "Amber", true, 4, 7);
        var steps = Text("", 12, "Hint", false, 2, 6);
        var melody = Text("", 16, "Ink", true, 3, 8);
        var keyboardHelp=music?Text("",12,"Hint",false,9):null;
        ProgressBar fuel=null!;
        Button? study = null;
        Button undo = null!, reset = null!, ready = null!, wait=null!, guide=null!;
        undo = Cmd("退一步", Undo, id: "undo");
        reset = Cmd(t.Id == "sound" ? "重看乐谱" : "重摆", Reset, id: "reset");
        guide = Cmd("提示", Help, id: "help");
        ready = Cmd("盖住乐谱", () => Turn(-1), true, "ready");
        ready.Margin = new Thickness(0, 0, 0, 8);
        ready.HorizontalAlignment = HorizontalAlignment.Left;
        fuel=new ProgressBar {Visibility=t.Id=="tower"?Visibility.Visible:Visibility.Collapsed,Height=6,
            Margin=new Thickness(0,5,0,5),Maximum=Math.Max(1,round.Tank),BorderThickness=new Thickness(0)};
        var actions=music?Flow(ready):Flow(undo,reset,guide);
        if (t.Id == "library")
        {
            study = Cmd("记位置", () => { round.Study(); RenderBoard(); }, id: "book.study");
            Append(actions, study);
        }
        wait=Cmd("等潮",()=>Turn(round.Boat),id:"pilot.wait");
        if(round.Tides) Append(actions,wait);
        var instructions=music?Stack():Stack(Text(round.Free?request:today ? t.Place.Place : t.Place.Game, 15, "Mint", true, 0, 5),
            Text(round.Rules, 13),order ?? (FrameworkElement)progress,fuel,steps,reply,actions);
        if(!round.Free && request.Length>0)instructions.Children.Insert(music?0:1,Text(request, 14, "Ink", false, 0, 6));
        for (int i = 0; i < round.Tiles.Length; i++)
        {
            int cell = i;
            var b = Cmd("", () => Turn(cell), id: "tile." + cell);
            b.Width = span - 3;
            b.Height=music?147:side-3;
            if(music)
            {
                b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                b.VerticalContentAlignment=VerticalAlignment.Stretch;
            }
            if(t.Id=="green")
            {
                b.MouseEnter+=(_,_)=>Watering(cell);
                b.MouseLeave+=(_,_)=>Watering(-1);
                b.GotKeyboardFocus+=(_,_)=>Watering(cell);
                b.LostKeyboardFocus+=(_,_)=>Watering(-1);
            }
            b.HorizontalAlignment = HorizontalAlignment.Center;
            b.Padding = new Thickness(0);
            b.BorderThickness = new Thickness(1.5);
            b.Content = new Tile(round, i, side - 7) { IsHitTestVisible = false };
            b.PreviewKeyDown += (_, e) =>
            {
                int next = e.Key switch
                {
                    System.Windows.Input.Key.Left when cell % columns != 0 => cell - 1,
                    System.Windows.Input.Key.Right when cell % columns + 1 != columns => cell + 1,
                    System.Windows.Input.Key.Up => cell - columns,
                    System.Windows.Input.Key.Down => cell + columns,
                    _ => -1
                };
                if (next >= 0 && next < board.Children.Count && board.Children[next].IsEnabled)
                {
                    board.Children[next].Focus();
                    e.Handled = true;
                }
            };
            board.Children.Add(b);
        }
        if(t.Id=="tower")
        {
            instructions.Children.Add(Text(round.Tides?"W A S D 驾船，E 等潮，Z 退一步。":"W A S D 驾船，Z 退一步。",12,"Hint",false,9));
            playKey=key=>
            {
                if(!board.IsVisible || pet.Game!=null) return false;
                if(key==Key.Z) {if(undo.IsEnabled) Undo();return true;}
                int target=key switch
                {
                    Key.W=>round.Boat-c,Key.S=>round.Boat+c,
                    Key.A=>round.Boat-1,Key.D=>round.Boat+1,
                    Key.E when round.Tides=>round.Boat,_=>int.MinValue
                };
                if(target==int.MinValue) return false;
                if((uint)target<board.Children.Count && round.Legal(target)) Turn(target);
                return true;
            };
        }
        var fit = new Viewbox { Child = board, StretchDirection = StretchDirection.DownOnly, VerticalAlignment = VerticalAlignment.Center };
        if(music)
        {
            strike=WirePiano(round,board,actions,Turn,()=>RenderBoard());
            Append(actions,undo);Append(actions,reset);Append(actions,guide);
            actions.HorizontalAlignment=HorizontalAlignment.Center;
            progress.Margin=new Thickness(0,0,0,3);
            instructions.Children.Add(new Pair(progress,steps,185));
            melody.HorizontalAlignment=HorizontalAlignment.Center;
            melody.FontSize=19;
            instructions.Children.Add(melody);
            instructions.Children.Add(fit);
            instructions.Children.Add(reply);
            actions.Margin=new Thickness(0,9,-6,-5);
            instructions.Children.Add(actions);
            instructions.Children.Add(keyboardHelp!);
            Add(Paper(instructions));
        }
        else
        {
            if(t.Id=="kitchen" || t.Id=="ferry" && c==3) BoardKeys(board,Turn);
            Add(Paper(new Pair(instructions, fit, 214, 15, scaleRight: true), 17));
        }
        RenderBoard();
        if (showPostcard)
        {
            string status = book.Score(t) is Stamp old ? $"最好 {old.Best} 步。" : "解开后可把明信片挂在小屋窗前。";
            Add(new Pair(Text(status,12),Cmd("玩自由局",()=>Join(t.Id),id:"play.free")));
        }

        void Watering(int at)
        {
            int affected=at<0?0:round.Nearby(at);
            for(int n=0;n<board.Children.Count;n++)
            {
                var tile=(Tile)((Button)board.Children[n]).Content;
                tile.Down=(affected&(1<<n))!=0;
                tile.InvalidateVisual();
            }
        }
        void Turn(int cell)
        {
            if(pet.Game!=null || round.Won)return;
            strike?.Invoke(cell);
            if (!round.Move(cell)) return;
            if (round.Won)
            {
                finish();
                return;
            }
            RenderBoard();
            if (host.IsVisible && (cell == -1 || !board.Children[cell].IsEnabled))
                board.Children.OfType<Button>().FirstOrDefault(b => b.IsEnabled)?.Focus();
        }
        void Undo() { round.Undo(); haltTune?.Invoke(); RenderBoard(); }
        void Reset() { round.Replay(); haltTune?.Invoke(); RenderBoard(); }
        void Help()
        {
            haltTune?.Invoke();
            var suggestion = round.Hint();
            RenderBoard(suggestion.Text, suggestion.Cell);
        }
        void RenderBoard(string message = "", int glow = -1)
        {
            int litCell = glow;
            if (order == null) progress.Text = round.Status;
            else WeighOrders(round, order);
            steps.Text = (music?round.Playing?$"错音 {round.WrongNotes} 次":"":$"用了 {round.Moves} 步") + (round.UsedHelp ? "　用过提示" : "");
            steps.Visibility=steps.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
            if(t.Id=="tower")
            {
                if(!round.CanFinish && message.Length==0) message="剩下的油不够回塔。退几步，换条航线。";
                fuel.Value=round.RemainingFuel;
                fuel.Foreground=Drawing.B(round.RemainingFuel<=3?"#E48850":"#218875");
                fuel.Background=Drawing.B("#C7DAD7");
                Name(fuel,$"余油 {round.RemainingFuel}/{round.Tank}","pilot.fuel");
                wait.IsEnabled=round.Legal(round.Boat);
                steps.Text+=$"　耗油 {round.UsedFuel} 格";
            }
            if (study != null)
            {
                string caption = round.Studying ? "盖回书签" : "记位置";
                study.Content = caption;
                Name(study, caption, "book.study");
                study.Visibility = round.Moves == 0 ? Visibility.Visible : Visibility.Collapsed;
                undo.Visibility = round.Moves == 0 ? Visibility.Collapsed : Visibility.Visible;
                reset.Visibility = round.Moves == 0 && (round.Free || !round.UsedHelp) ? Visibility.Collapsed : Visibility.Visible;
                guide.IsEnabled = !round.Studying;
                if (round.Chain > 1) steps.Text += $"　连中 {round.Chain} 对";
            }
            if (t.Id == "kitchen" && message == "") message = round.BreadNote();
            reply.Text = message;
            reply.Visibility = message == "" ? Visibility.Collapsed : Visibility.Visible;
            if(music)
            {
                undo.Visibility=round.Playing && round.Moves>0?Visibility.Visible:Visibility.Collapsed;
                reset.Visibility=guide.Visibility=round.Playing?Visibility.Visible:Visibility.Collapsed;
                guide.IsEnabled=round.Playing;
                keyboardHelp!.Text=round.Playing?$"按 1–{round.Tiles.Length} 或点琴键。弹错只重来这一句。":$"按 1–{round.Tiles.Length} 或点琴键试音。"+(round.Melody.Length>4?"竖线隔开乐句。":"");
            }
            undo.IsEnabled = round.Steps.Count > 0 && (!music || round.Moves>0);
            reset.IsEnabled = round.Steps.Count > 0 || !round.Free && round.UsedHelp;
            ready.Visibility = t.Id == "sound" && !round.Playing ? Visibility.Visible : Visibility.Collapsed;
            melody.Visibility = t.Id == "sound" ? Visibility.Visible : Visibility.Collapsed;
            if (t.Id == "sound")
                melody.Text = string.Join("  ", round.Melody.Select((n, i) => (i > 0 && round.PhraseStart(i) == i ? "│  " : "") + (round.Playing && i >= round.Progress ? "—" : Round.Notes[n])));
            for (int i = 0; i < board.Children.Count; i++)
            {
                var button = (Button)board.Children[i];
                var tile = (Tile)button.Content;
                button.IsEnabled = music || round.Legal(i);
                if (study != null) button.Opacity = round.Studying ? 1 : button.IsEnabled ? 1 : .72;
                button.SetResourceReference(Control.BorderBrushProperty, litCell == i ? "Amber" : tile.Selected ? "Mint" : "Line");
                button.SetResourceReference(Control.BackgroundProperty, litCell == i ? "Sand" : tile.Selected ? "Frost" : "CanvasFill");
                if (t.Id == "tower")
                {
                    button.Background = Drawing.B(litCell == i ? "#FFE2A4" : i==round.Boat?"#65B3C8": i==round.NextLight?"#FAE8B7":button.IsEnabled ? "#BAEADB" : "#9AD3D8");
                    ToolTipService.SetShowOnDisabled(button,true);
                    button.BorderBrush = Drawing.B(litCell==i || i==round.NextLight ? "#AF6027" : button.IsEnabled ? "#157766" : "#7FBBC3");
                }
                button.BorderThickness = new Thickness(litCell == i ? 3 : 1.5);
                Name(button, music?$"琴键 {i+1}，{tile.Label}":$"第 {i / c + 1} 行第 {i % c + 1} 列，{tile.Label}", "tile." + i);
                if (t.Id != "library" || round.FaceUp(i)) button.ToolTip = tile.Label;
                else button.ToolTip = null;
                tile.InvalidateVisual();
            }
        }
    }

    Border Postcard(Ticket t, bool result)
    {
        var stamp = book.Score(t)!;
        bool pinned = book.Display == t;
        var name = pet.Book.People[t.Id].Name;
        var art=new PostalPrint(t,stamp.FirstDay,name,book.Seal(t)){Width=468,Height=268};
        Action? turn=null;
        var picture=Cmd("翻到背面",()=>turn?.Invoke(),id:"post.art");
        picture.Content=new Viewbox {Child=art,Stretch=Stretch.Uniform,MaxWidth=365};
        picture.Padding=new Thickness(1);
        picture.Margin=new Thickness(0);
        picture.HorizontalAlignment=HorizontalAlignment.Center;
        var flip=Cmd("翻到背面",()=>turn?.Invoke(),id:"post.flip");
        var inks=new WrapPanel {Margin=new Thickness(0,5,0,0)};
        var postmark=Stack(Text("盖邮戳",13,"Mint",true,11),inks);
        postmark.Visibility=Visibility.Collapsed;
        void Print()
        {
            string label=art.Reverse?"看正面":"翻到背面";
            flip.Content=label;
            Name(flip,label,"post.flip");
            Name(picture,(art.Reverse?art.Note:t.Story.Title)+"。"+label,"post.art");
            picture.ToolTip=art.Reverse?art.Note:"翻到背面看回信，盖上邮戳";
            postmark.Visibility=art.Reverse?Visibility.Visible:Visibility.Collapsed;
            foreach(var b in inks.Children.OfType<Button>())
            {
                int mark=(int)b.Tag;
                bool active=art.Mark==mark;
                b.SetResourceReference(Control.BackgroundProperty,"ButtonSurface");
                b.SetResourceReference(Control.ForegroundProperty,"Ink");
                b.SetResourceReference(Control.BorderBrushProperty,"ButtonLine");
                if(active)
                {
                    b.Background=b.BorderBrush=Drawing.B(PostalPrint.Inks[mark]);
                    b.Foreground=Brushes.White;
                }
                AutomationProperties.SetItemStatus(b,active?"已盖章":"");
            }
        }
        turn=()=>
        {
            art.Turn();
            Print();
        };
        for(int i=0;i<PostalPrint.Labels.Length;i++)
        {
            int mark=i;
            var b=Filter(PostalPrint.Labels[mark],false,()=>
            {
                if(!art.Reverse) return;
                book.Frank(t,mark);
                art.Stamp(book.Seal(t));
                Print();
                if(book.Warning!=null) Notify(book.Warning,true);
            },"post.ink."+i);
            b.Tag=i;
            inks.Children.Add(b);
        }
        Print();
        var from = Text($"{name}寄自{t.Place.Place}　{DateOnly.FromDayNumber(stamp.FirstDay):M 月 d 日}", 13, "Mint", true, 0, 6);
        var body = Text(t.Story.Answer, 14, "Ink", false, 6, 10);
        string record = stamp.Solo == stamp.Best ? $"独立完成，最好 {stamp.Best} 步" :
            $"最好 {stamp.Best} 步" + (stamp.Solo == null ? "（用过提示）" : $"　不用提示 {stamp.Solo} 步");
        var best = Text((result ? $"本次 {rounds[t.Key].Moves} 步　" : "") + record, 12);
        var pin = Cmd(pinned ? "恢复默认窗景" : "换上这幅窗景", () =>
        {
            book.Pin(pinned ? null : t);
            Refresh(true, "pin");
            Notify(book.Warning ?? (pinned ? "窗外又能看见白灯塔了。" : $"小屋和「今天」都换上了{t.Place.Place}的景色。"), book.Warning != null);
        }, !pinned, "pin");
        var line = Flow(pin, flip, Cmd("回到今天", () => Go(0), id: "see.home"),
            Cmd("回小屋", () => { corner = "buddy"; Go(3, "shop", "room"); }, id: "see.room"));
        line.Margin = new Thickness(0, 12, 0, 0);
        return Paper(Stack(new Pair(Stack(from, Text(t.Story.Title, 18, "Ink", true), body, best, postmark), picture, 225, 16, true), line), 20);
    }
}

internal sealed class VillageMap(string weather, int hour, HashSet<string> lit) : Panel
{
    internal bool Night=>PetNest.Tides.Daylight.Night(hour);
    internal void Arrive(int local,string sky)
    {
        hour=local; weather=sky; InvalidateVisual();
    }
    protected override Size MeasureOverride(Size available)
    {
        foreach (UIElement child in Children) child.Measure(new Size(142, 36));
        double w = Math.Min(available.Width, 1200);
        return new Size(w, Math.Clamp(w * 0.39, 206, 318));
    }

    protected override Size ArrangeOverride(Size size)
    {
        for (int i = 0; i < Children.Count; i++)
        {
            var p = Drawing.Spots[i];
            var b = Children[i];
            double width = Math.Max(b.DesiredSize.Width, size.Width * 0.16);
            double x = Math.Clamp(p.X / 720.0 * size.Width - width / 2, 0, Math.Max(0, size.Width - width));
            double y = Math.Min((p.Y + 6) / 280.0 * size.Height, size.Height - b.DesiredSize.Height - 4);
            double top = Math.Max((p.Y - 85) / 280.0 * size.Height, p.Y < 160 ? 2 : size.Height * 0.39 + 30);
            b.Arrange(new Rect(x, top, width, y + b.DesiredSize.Height - top));
        }
        return size;
    }

    protected override void OnRender(DrawingContext context)
    {
        context.PushClip(new RectangleGeometry(new Rect(RenderSize), 14, 14));
        var d = new Drawing(context);
        d.Fit(ActualWidth / 720, ActualHeight / 280);
        d.Village(weather, Night, lit.Contains);
        d.End();
        context.Pop();
    }
}

internal sealed class Tile(Round r, int i, double side) : FrameworkElement
{
    static readonly string[] Names = Round.Bookmarks;
    static readonly string[] Icons = ["ferry", "green", "tower", "kitchen", "sound", "library", "mail", "boat"];
    public bool Down { get; set; }
    public bool Selected => r.Ticket.Id switch
    {
        "library" => r.FaceUp(i), "tower" => i == r.Boat, _ => r.Marked(i)
    };
    public string Label => r.Ticket.Id switch
    {
        "library" => r.FaceUp(i) ? Names[r.Tiles[i]] + (r.Marked(i) ? "，已配对" : "") : "未翻开的书签",
        "tower" => r.Forecast(i),
        "kitchen" => (r.Tag(i)?"全麦 ":"")+r.Tiles[i] + " 克" + (r.Packed(i) ? "，已装入第一袋" : r.Marked(i) ? "，已选" : ""),
        "green" => (r.Marked(i) ? "长叶的花盆" : "干花盆")+(r.Tag(i)?"，目标是保持干燥":""),
        "sound" => Round.Notes[i],
        _ => (r.Tiles[i] switch { 0 => "花坛", 3 => "上右", 6 => "右下", 9 => "左上", 12 => "左下", 10 => "左右", _ => "上下" })
            + (r.Tiles[i] == 0 ? "" : r.Marked(i) ? "，已接通" : "，点一下顺时针转动")
    };
    void DrawKey(Drawing d)
    {
        double w=ActualWidth,h=ActualHeight;
        if(w<=2 || h<=12)return;
        string color = new[] { "#9FE1CF", "#FFDA91", "#FFB1A1", "#BFBEF4", "#AFD8FC", "#F0BBDD", "#D3E790", "#ACE4DE" }[i];
        d.Box(0,0,w,h,"#B0AA9D",6);
        double y=Down?5:0;
        d.Box(0,y,w,h-6,Down?color:"#FFF9ED",6);
        d.Box(0,y,w,8,Drawing.Navy,3);
        if(i is 0 or 1 or 3 or 4 or 5 && i+1<r.Tiles.Length)d.Box(w*.76,y+2,w*.24,h*.38,Drawing.Navy,2);
        if(i is 1 or 2 or 4 or 5 or 6)d.Box(0,y+2,w*.23,h*.38,Drawing.Navy,2);
        d.Caption(w/2,h*.55+y,(i+1).ToString(),13,"#5B6470");
        d.Dot(w/2,h*.77+y,Math.Min(w*.415,20),Down?"#FFF8EA":color,Drawing.Navy,1.1);
        d.Caption(w/2,h*.77+y,Round.Notes[i],i==7?12:17,Drawing.Navy);
    }
    protected override Size MeasureOverride(Size availableSize) => r.Ticket.Id=="sound"?new(32,146):new(side, side);
    protected override void OnRender(DrawingContext context)
    {
        var d = new Drawing(context);
        if(r.Ticket.Id=="sound")
        {
            DrawKey(d);
            return;
        }
        d.Fit(ActualWidth / 48, ActualHeight / 48);
        switch (r.Ticket.Id)
        {
            case "ferry":
                d.Tracks(r.Tiles[i], Selected, i == 0, i == r.Tiles.Length - 1);
                if(i==r.Gap) d.Dot(39,8,4.4,"#FFAC51","#7B431C",1.4);
                break;
            case "green":
                if(Down)d.Box(1.5,1.5,45,45,"#22D69426",7,"#DA9237",2);
                d.Under(4, 3, 0.84, () => d.Symbol(Selected ? "green" : "soil"));
                if(r.Tag(i)){d.Box(.5,.5,15,15,"#FFE0A7",4,Drawing.Navy,1);d.Caption(8,7,"干",10,Drawing.Navy);}
                break;
            case "tower":
                d.Sailing(r,i);
                break;
            case "kitchen":
                d.Under(9, 0, 0.62, () => d.Symbol("kitchen"));
                d.Caption(24, 35, r.Tiles[i] + "g", 10.4, ((SolidColorBrush)FindResource("Ink")).Color.ToString());
                if (r.Packed(i))
                {
                    d.Dot(40,9,7.5,"#C6EFE5",Drawing.Navy,1.2);
                    d.Caption(40,9,"1",10.2,Drawing.Navy);
                }
                else if (Selected) d.Under(33, 0, 0.32, () => d.Symbol("check"));
                if(r.Tag(i))
                {
                    d.Dot(8,9,8,"#FFE2AD",Drawing.Navy,1.1);
                    d.Line(8,14,8,4,"#935018",1.6);
                    for(int j=0;j<3;j++)
                    {
                        d.Line(8,12-j*3,5,10-j*3,"#935018",1.5);
                        d.Line(8,12-j*3,11,10-j*3,"#935018",1.5);
                    }
                }
                break;
            case "library":
                if(r.Tag(i)&&r.FaceUp(i))
                {
                    d.Box(5,3,38,42,Drawing.Cream,4,Drawing.Navy,1.5);
                    d.Line(12,11,36,11,"#C67A42",1.6);
                    d.Caption(24,25,Names[r.Tiles[i]],11.5,Drawing.Navy);
                    d.Line(15,36,33,36,"#C67A42",1.6);
                }
                else d.Under(3, 3, 0.87, () => d.Symbol(r.FaceUp(i) ? Icons[r.Tiles[i]] : "closed"));
                if (r.Marked(i)) d.Under(31, 1, 0.34, () => d.Symbol("check"));
                break;
        }
        d.End();
    }
}
