using PetNest.Application;
using PetNest.Contracts;
using PetNest.Domain;

namespace Harbor.Check;

internal sealed partial class Screen
{
    static readonly string[][] PrimaryDestinations =
    [
        ["更多安排", "活动设置"],
        ["程序设计", "上课", "进阶研习"],
        ["已解锁", "算班次", "上班"],
        ["钱包", "quantity."],
        ["step.", "港湾护照", "练习簿"],
        ["资料权限", "chat.desk", "TextBox"],
        ["look.size", "设置手势"],
        ["允许读取", "新增偏好"],
        ["朗读设置", "启用听写", "检查触发条件"],
        ["保存备份", "诊断快照"],
        ["看短班", "TextBox"],
        ["quote.", "交易"],
        ["circuit.open", "pace.light", "预览行程"],
        ["备料", "craft.", "每日委托"],
        ["map.", "出发投递", "居民故事"],
        ["码头调箱", "潮池手竿", "free.ferry"],
        ["个人专注", "TextBox", "记下待办"]
    ];

    void ConfirmDestinations()
    {
        int checkedCount = 0;
        void Match(string name, params string[] expected)
        {
            var row = stats.Single(r => r.State == name);
            Require(row.Steps == expected.Length && row.Targets.Count == expected.Count(k => k != ""), "steps/targets: " + name);
            for (int i = 0; i < expected.Length; i++)
            {
                var key = expected[i];
                if (key == "") continue;
                var target = row.Targets.Single(x => x.Number == i + 1);
                Require(target.Caption.StartsWith(key, StringComparison.Ordinal) || target.Id.StartsWith(key, StringComparison.Ordinal) ||
                    target.Kind == key, $"{name} step {i + 1}: expected {key}, got {target.Id} {target.Caption}");
                checkedCount++;
            }
        }

        for (int i = 0; i < PrimaryDestinations.Length; i++) Match("主页" + i, PrimaryDestinations[i]);
        Match("外部资源", "resources.presets", "resources.look", "resources.model");
        Match("搭配预设", "", "", "resources.back");
        Match("声库配置", "library.path", "library.submit");
        Match("外观资源", "look.make", "look.manifest", "look.folder");
        Match("制作动画","press.image","press.model","press.export");
        Match("动画模型","press.address","press.save");
        Match("聊天模型", "connection.type.Ollama", "resources.back");
        Match("连接-本机 Ollama", "connection.model", "connection.submit");
        Match("连接-OpenAI 兼容", "connection.model", "connection.submit");
        Match("已接入-Ollama", "model.access", "reply.save", "role.save");
        Match("内容扩展", "", "resources.back");
        Match("动手算","chalk.value","chalk.tab.");
        Match("核算提示","chalk.value","chalk.tab.");
        Match("核算推导","chalk.again","chalk.tab.");
        Match("岗位试算", "已解锁", "job.goal.", "上班");
        Match("背包", "回小铺", "");
        Match("手记-passport", "还可收集", "stamp.go.");
        Match("核对车票", "返回打包", "确认出发");
        Match("五站巡访", "circuit.stop.", "circuit.start", "circuit.manage");
        Match("联签核对", "bench.item.", "bench.site.");
        Match("空归档", "circuit.next", "circuit.back");
        Match("线索打包", "request.resume", "pace.light", "预览行程");
        for (int i = 0; i < 4; i++) Match("寻景" + i, "request.story.", "按线索打包");
        Match("空信箱", "去打包", "沿途剪贴簿");
        Match("等待首封信", "看行程", "沿途剪贴簿");
        Match("旅途中看线索", "request.story.", "回到行程");
        Match("抵达来信", "全部", "翻剪贴簿");
        Match("来信窗景", "换成窗景", "去打包");
        Match("地图续送", "map.", "接着送", "居民故事");
        Match("地图回看", "map.", "查看结局", "居民故事");
        Match("来客已答复", "看居民故事", "来客日历");
        Match("已收明信片", "post.art", "pin");
        Match("街景通关", "post.art", "pin");
        Match("白灯塔航图", "tile.", "pilot.chart.", "");
        Match("航行中", "tile.", "pilot.chart.", "undo");
        Match("潮池图鉴", "reel.zone.", "rod.daily");
        Match("核对委托", "先不接", "确认接下");
        Match("待交付", "交付", "取消");
        Match("工坊材料齐备", "备料", "开始制作", "每日委托");
        Match("银行-term", "TextBox", "", "认购");
        Match("活期可双向", "TextBox", "存入活期", "取到钱包");
        Match("足额定存", "TextBox", "3 天", "认购");
        Match("自定义首页", "layout.letters", "layout.apply");
        Match("随机范围", "skip.", "route-random");
        Match("目标有预留", "TextBox", "解除预留");
        Match("赊购待还", "关闭赊购", "还最早一期");
        Match("证券-open", "成交与分红", "全部行情");
        Match("证券有挂单", "", "撤单");
        foreach (string key in Arcade.Games.Keys) Match("计时-" + key, "arena." + key, "");
        Console.WriteLine($"locator contracts: {checkedCount} expected destinations matched, including all 17 module entrances");
    }

    void ActiveBalances()
    {
        void Post(FinanceOrder order) => pet.ConfirmFunds(pet.PreviewFunds(order));
        Salary();
        foreach (var (item, amount) in pet.Book.Recipes["postcard"].Inputs)
            if (pet.Free(item) < amount) pet.Pay(pet.Basket(item, amount - pet.Free(item)));
        Field("workTab", "make"); Go(13);
        if (Has("material.close")) Hit("material.close");
        ReadPage("工坊材料齐备");
        Post(new FinanceOrder("deposit", 500));
        Field("bankTab", "cash"); Go(10);
        Box("cash.field.0").Text = "5"; ReadPage("活期可双向");
        Field("bankTab", "term"); Go(10); ReadPage("足额定存");
        Post(new FinanceOrder("goal", 1000, "", 10, Buy: true, "短途旅行"));
        Post(new FinanceOrder("earmark", 300));
        Field("bankTab", "goal"); Go(10); ReadPage("目标有预留");
        Require(pet.Town.Reserved == 300, "help released reserve");
        Post(new FinanceOrder("release", 0));
        Post(new FinanceOrder("withdraw", 500));
        Field("marketTab", "open"); Go(11);
        Post(new FinanceOrder("limit", 100, pet.Town.Stocks.First().Company.Id, 1, true));
        Refresh(); ReadPage("证券有挂单");
        Require(pet.Town.Orders.Count == 1 && pet.Town.Held == 101, "help unfroze cash");
        Post(new FinanceOrder("cancel", 0, pet.Town.Orders.Single().Id));
        Field("bankTab", "credit"); Go(10);
        while (pet.Town.Card.Shifts < 5)
        {
            int start = pet.Town.Card.Shifts;
            pet.Start(pet.Book.Jobs["runner"]); Finish();
            Require(pet.Town.Card.Shifts > start, "missing shift");
        }
        Refresh(); ReadPage("已满足赊购条件");
        Post(new FinanceOrder("open", 0));
        var decor = pet.Book.Stock.Values.First(x => Billing.CanDefer(x) && pet.Free(x.Id) == 0 && pet.Offers().TryGetValue(x.Id, out var price) && price <= 3000);
        pet.Pay(pet.Basket(decor.Id, 1, false, "credit", 3));
        long owed = pet.Town.Card.Debt;
        Refresh(); ReadPage("赊购待还");
        Require(owed > 0 && pet.Town.Card.Debt == owed && pet.Town.Card.Enabled, "help repaid a bill");
        Post(new FinanceOrder("repay", owed));
        Post(new FinanceOrder("close", 0));
        Require(pet.Town.Card.Debt == 0 && !pet.Town.Card.Enabled && pet.Town.Held == 0 && pet.Town.Reserved == 0, "wallet not settled");
        Console.WriteLine("guide state: recipe ready, reserve 3, frozen order 1.01, credit due; no unintended transaction");
    }
}
