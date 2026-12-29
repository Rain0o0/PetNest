using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using PetNest.Desktop;
using PetNest.Contracts;
using PetNest.Domain;
using PetNest.Application;

namespace Harbor.Check;

internal sealed partial class Screen
{
    readonly HashSet<string> grouped = [];
    int formMeasurements;
    void CheckForm(string key, string save, int inputs)
    {
        Settle();
        var frame = All<Border>(body).SingleOrDefault(x => Id(x) == "form." + key);
        if (frame == null) throw new Exception("missing form " + key + " " + TitleNow);
        var button = All<Button>(frame).SingleOrDefault(b => Caption(b) == save);
        if (button == null) throw new Exception("detached action " + key + "/" + save);
        var fields = All<TextBox>(frame).Where(t => VisibleIn(t, frame) && t.TemplatedParent == null).ToArray();
        Require(fields.Length == inputs, $"fields {key} {fields.Length} != {inputs}");
        foreach (var (w, h) in new[] { (916,694), (690,540), (520,360), (360,218) })
        {
            Arrange(w,h);
            var boundary = BoundsOf(frame);
            var rect = BoundsOf(button);
            boundary.Inflate(1, 1);
            Require(boundary.Contains(rect) && HitAt(button,body), $"button outside group {key} {w}");
            foreach (var field in fields)
                Require(boundary.Contains(BoundsOf(field)) && HitAt(field,body) && ElementName(field).Length > 0, $"input outside group {key} {w} {Id(field)}");
            if (key == "reply")
            {
                double gap = rect.Top - fields.Max(t => BoundsOf(t).Bottom);
                Require(gap >= -1 && gap < 72, $"reply gap {gap} at {w}");
            }
            formMeasurements++;
        }
        grouped.Add(key);
        Settle();
        Console.WriteLine($"FORM {key}: {inputs} text inputs + {save} share border; 4 sizes");
    }

    internal void BridgeForms()
    {
        Settings Saved() => Settings.Read(Path.Combine(folder, "isolated-settings.json"));
        prefs.Chat = prefs.Chat with { Provider = Backend.DeepSeek };
        Go(7);
        Settle();
        CheckForm("reply", "保存回复设置", 5);
        CheckForm("role", "保存角色设定", 2);
        var initial = prefs.Chat;
        var invalid = new (string key, string value)[]
        {
            ("window","2047"),("window","32769"),("window",""),("max","95"),("max","4097"),("max","4096"),
            ("temp","NaN"),("temp","0,5"),("temp","1.51"),("temp","-1"),("timeout","9"),("timeout","301"),
            ("quota","-1"),("quota","50001"),("max","2.5")
        };
        foreach (var (key, value) in invalid)
        {
            var field = Box("reply." + key);
            string saved = field.Text;
            field.Text = value;
            Hit("reply.save");
            Require(prefs.Chat == initial && Box("reply." + key).Text == value && !string.IsNullOrEmpty(Status) &&
                ReadLabel("reply.status").Text == "未保存", "invalid field applied " + key + value);
            field.Text = saved;
        }
        Box("reply.window").Text = "2048";
        Box("reply.max").Text = "4096";
        Hit("reply.save");
        Require(Status.Contains("1024") && initial == prefs.Chat, "context reservation");
        Via("model.jump.reply",7);
        Picture("invalid-reply");
        var stale = Button("reply.save");
        Box("role.persona").Text = "按事件时间排序，金额注明单位。";
        Box("role.avoid").Text = "不加外号";
        All<ComboBox>(body).Single(x => Id(x) == "role.tone").SelectedIndex = 3;
        All<ComboBox>(body).Single(x => Id(x) == "role.length").SelectedIndex = 2;
        Hit("role.save");
        var role = Saved().Chat;
        Require(role.Persona == "按事件时间排序，金额注明单位。" && role.Avoid == "不加外号" && (int)role.Tone == 3 && (int)role.Length == 2 &&
            role.MaxReply == initial.MaxReply && role.Window == initial.Window && Box("reply.max").Text == "4096" && Box("reply.window").Text == "2048", "independent role");
        Click(stale);
        Require(prefs.Chat == role, "old reply button applied");
        Box("reply.max").Text = "1024";
        Box("reply.temp").Text = "1.5";
        Box("reply.timeout").Text = "300";
        Box("reply.quota").Text = "0";
        Box("role.persona").Text = "   ";
        Hit("role.save");
        Require(prefs.Chat == role && Status.Contains("人设"), "empty role saved");
        Hit("reply.save");
        var reply = Saved().Chat;
        Require(reply.Persona == role.Persona && reply.Avoid == role.Avoid && reply.Temperature == 1.5 && reply.Window == 2048 &&
            reply.MaxReply == 1024 && reply.Timeout == 300 && reply.MonthlyCalls == 0 && Box("role.persona").Text == "   ", "independent limits");
        Hit("role.undo");
        Require(prefs.Chat == reply && Box("role.persona").Text == role.Persona, "undo role");
        Box("reply.window").Text = "32768";
        Box("reply.max").Text = "4096";
        Box("reply.temp").Text = "0";
        Box("reply.timeout").Text = "10";
        Box("reply.quota").Text = "50000";
        Box("role.avoid").Text = "不用昵称";
        Theme(); Press("每轮询问"); Go(8); Go(7); Settle();
        Require(Box("reply.max").Text == "4096" && Box("role.avoid").Text == "不用昵称", "draft lost on navigation/permission");
        Hit("reply.save");
        Require(prefs.Chat is { Window:32768, MaxReply:4096, Timeout:10, Temperature:0, MonthlyCalls:50000, Reading:ReadMode.Ask } &&
            prefs.Chat.Avoid == role.Avoid && Saved().Chat == prefs.Chat, "bounds/permission lost");
        Hit("role.save");
        Require(Saved().Chat.Avoid == "不用昵称" && prefs.Chat.MaxReply == 4096, "later role save reverted limits");
        Press("允许读取");
        Hit("model.manage"); Press("本机 Ollama");
        Box("connection.model").Text = "first-local"; Hit("connection.submit"); Hit("connection.preferences");
        CheckForm("reply", "保存回复设置", 4);
        Require(prefs.Chat.MonthlyCalls == 50000 && !All<TextBox>(body).Any(x => Id(x) == "reply.quota"), "cloud fields on local model");
        string previous = prefs.Chat.Model;
        Box("reply.max").Text = "512";
        Box("role.avoid").Text = "只给出标准单位";
        Hit("reply.save");
        Require(prefs.Chat.Model == previous && prefs.Chat.MaxReply == 512, "reply changed model");
        Require(Content.Contains("思考计入回复上限") && Content.Contains("1024 或更高"), "thinking allowance guidance");
        Hit("model.manage");
        CheckForm("connection", "保存连接", 1);
        Box("connection.model").Text = "local-ui-test";
        Theme(); Theme();
        Require(Box("connection.model").Text == "local-ui-test" && prefs.Chat.Model == previous, "connection draft lost on theme");
        Hit("connection.submit"); Hit("connection.preferences");
        Require(prefs.Chat.Model == "local-ui-test" && prefs.Chat.MaxReply == 512 && prefs.Chat.Avoid == "不用昵称" && Box("role.avoid").Text == "只给出标准单位", "provider save scope");
        Hit("role.undo");
        Box("reply.temp").Text = "bad";
        Hit("reply.undo");
        Require(Box("reply.temp").Text == "0", "undo limits");
        Box("reply.max").Text = "768";
        Hit("model.manage"); Press("OpenAI 兼容"); CheckForm("connection", "保存连接", 2);
        Require(All<PasswordBox>(body).Count() == 1 && !Has("reply.save"), "secret and unrelated settings share a form");
        var secret = All<PasswordBox>(body).Single();
        secret.Password = Guid.NewGuid().ToString("N");
        Press("本机 Ollama"); Press("OpenAI 兼容");
        Require(prefs.Chat.MaxReply == 512 && prefs.Chat.Model == "local-ui-test" && All<PasswordBox>(body).Single().SecurePassword.Length == 0, "provider draft applied or temporary key reused");
        Hit("connection.preferences");
        Require(Box("reply.max").Text == "768", "reply draft lost");
        Hit("reply.save");
        Require(prefs.Chat.MaxReply == 768 && Saved().Chat == prefs.Chat, "reply did not persist");
        Go(6); Press("设置手势");
        CheckForm("gestures", "保存手势", 1);
        Press("取消");
        Go(8); Settle();
        Hit("speech.expand"); Hit("input.expand"); Hit("gpu.expand"); Settle();
        CheckForm("voice", "应用语速和音量", 2);
        CheckForm("vram", "设置显存上限", 1);
        double cloudBefore = prefs.Initiative.CloudGiB;
        Box("voice.field.0").Text = "111";
        Box("voice.field.1").Text = "48";
        Box("vram.local").Text = "6.5";
        Require(!All<TextBox>(body).Any(x => Id(x) == "vram.cloud"), "inactive VRAM preset exposed");
        Press("免按住");
        CheckForm("dictation", "保存听写参数", 1);
        Box("dictation.silence").Text = "1510";
        Press("声音打断 · 关");
        CheckForm("dictation", "保存听写参数", 2);
        Box("dictation.threshold").Text = "36";
        Hit("vram.submit");
        Require(prefs.Initiative.LocalGiB == 6.5 && prefs.Initiative.CloudGiB == cloudBefore && Box("voice.field.0").Text == "111" &&
            Box("dictation.silence").Text == "1510" && Box("dictation.threshold").Text == "36", "voice draft scopes");
        Hit("voice.submit");
        Require(prefs.Voice.Speed == 111 && prefs.Voice.Volume == 48 && prefs.Dictation.SilenceMs != 1510, "voice speed affected dictation");
        Hit("dictation.submit");
        Require(Saved().Dictation is { Threshold:36, SilenceMs:1510 }, "dictation not saved");
        Box("vram.local").Text = "300";
        Hit("vram.submit");
        Require(prefs.Initiative.LocalGiB == 6.5 && Status.Contains("0.1"), "invalid vram accepted");
        Box("vram.local").Text = "6.5";
        Hit("vram.submit");
        SetOffset(double.MaxValue);
        Picture("voice-dark");
        Go(9); CheckForm("backup","保存备份",0);
        Require(Content.Contains("生活进度") && Content.Contains("附上明信片、旅行护照、研习和游戏纪录") && Has("backup.books") &&
            HasCaption("版本中心") && HasCaption("重启程序") && !Content.Contains("可按版本安装"), "backup scope or version controls");
        Hit("backup.notes");
        Require(GetPrivate<bool>("includeNotes") && HasCaption("包含长期偏好 · 开") && Content.Contains("生活进度和已确认的偏好"), "include notes");
        Hit("backup.notes"); Require(!GetPrivate<bool>("includeNotes") && HasCaption("包含长期偏好 · 关"), "remove notes");
        Go(0); Press("活动设置"); Press("只看建议"); CheckForm("schedule","应用时段",3);
        Box("schedule.field.0").Text = "9";
        Box("schedule.field.1").Text = "19";
        Box("schedule.field.2").Text = "46";
        Press("自动学习 · 关");
        Hit("schedule.submit");
        Require(Saved().Daily is { StartHour:9, StopHour:19, Floor:46, AutoStudy:true }, "schedule fields lost");
        Press("改为手动"); Press("收起设置");
        Go(1); Press("自定义课题"); CheckForm("subject","登记课题",5);
        Go(16); CheckForm("agenda","记下待办",2);
        Go(10); CheckForm("cash","存入活期",1);
        Press("目标罐"); CheckForm("goal","保存目标罐",3);
        Press("每月提醒"); CheckForm("renew","记下提醒",2);
        Press("月结与预算"); CheckForm("budget","设置月预算",1);
        Press("定存与小镇券"); CheckForm("deposit","3 天 · 0.6%",1);
        Go(11); Hit("quote." + pet.Town.Stocks.First().Company.Id); CheckForm("trade","现价买入",2);
        Require(pet.Town.Wallet == 0 && pet.Town.Orders.Count == 0, "checking forms charged funds");
        Salary();
        pet.ConfirmFunds(pet.PreviewFunds(new FinanceOrder("goal", 1800, "", 20, Buy: true, "测试预留")));
        Go(10); Press("目标罐"); CheckForm("earmark", "存入目标罐", 1);
        foreach (string item in new[] { "lamp", "pot", "fruit", "ball", "seed", "boat", "bag", "leaf" }) pet.Pay(pet.Basket(item,1));
        Go(3); Press("房间"); CheckForm("room","保存方案",1);
        Via("room.lamp",3,"room.name"); Via("room.name",3,"shelf.lamp.name"); OnScreen("shelf.lamp.name");
        CheckForm("lamp","改名",1);
        Picture("lamp-dark");
        Press("纪念展"); CheckForm("boat","放纸船",1);
        Console.WriteLine($"FORMS groups={grouped.Count} measurements={formMeasurements} invalidLimits={invalid.Length + 1} persisted=True revokedStale=True drafts=True");
        Require(grouped.Count == 21 && formMeasurements >= grouped.Count * 4, "incomplete form map");
        CheckHidden();
    }
}
