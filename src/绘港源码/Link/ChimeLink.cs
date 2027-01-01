using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text;
using System.Text.Json.Nodes;

namespace Harbor.Link;

internal static partial class Program
{
    static MethodDefinition MachineFor(TypeDefinition parent,string name) =>
        Find(parent.NestedTypes.Single(t=>t.Name.StartsWith("<"+name+">d__")),"MoveNext");

    static MethodReference PanelCall(ModuleDefinition target,ModuleDefinition panel,string name)=>
        target.ImportReference(Find(panel.GetType("PetNest.Harbor.HarborPanel"),name));

    static Instruction CallPanel(MethodDefinition site,ModuleDefinition panel,string name) =>
        Instruction.Create(OpCodes.Call,PanelCall(site.Module,panel,name));

    static void ReplaceOp(Instruction i,OpCode code,object? operand=null)
    {
        i.OpCode=code;
        i.Operand=operand;
    }

    static Instruction ByText(MethodDefinition site,string text) =>
        site.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldstr && (string)i.Operand==text);

    static void ClearOps(Instruction first,Instruction excluded)
    {
        for(var op=first;op!=excluded;op=op.Next) ReplaceOp(op,OpCodes.Nop);
    }

    // 只消除已在入口明确表达意图的额外一步；保留销毁数据、执行外部程序和逐轮读取授权。
    static void SkipChoice(MethodDefinition site,string title)
    {
        var name=ByText(site,title);
        var confirm=site.Body.Instructions.SkipWhile(i=>i!=name).First(i=>i.Operand is MethodReference {Name:"Confirm"});
        var next=confirm.Next;
        if(next.OpCode.Code is not (Code.Brtrue or Code.Brtrue_S or Code.Brfalse or Code.Brfalse_S)) throw new InvalidDataException(title);
        ReplaceOp(name,OpCodes.Ldstr,"");
        ReplaceOp(confirm,OpCodes.Pop);
        Before(site,next,Instruction.Create(OpCodes.Pop),Instruction.Create(OpCodes.Pop),Instruction.Create(OpCodes.Ldc_I4_1));
    }

    static void ChimePanel(ModuleDefinition m,ModuleDefinition panel,TypeDefinition studio)
    {
        var avatar=m.GetType("PetNest.Desktop.PetWindow");
        var refresh=Find(avatar,"RefreshPet");
        var lampSetter=refresh.Body.Instructions.Single(i=>i.Operand is MethodReference {Name:"set_Visibility"});
        var il=refresh.Body.GetILProcessor();
        Wide(refresh);
        lampSetter.OpCode=OpCodes.Ldarg_0;
        lampSetter.Operand=null;
        var fallback=Instruction.Create(OpCodes.Ldfld,avatar.Fields.Single(f=>f.Name=="Pebble"));
        il.InsertAfter(lampSetter,fallback);
        il.InsertAfter(fallback,Instruction.Create(OpCodes.Call,PanelCall(m,panel,"SyncDeskLamp")));
        foreach(string action in new[]{"ExportTo","CaptureLife"})
        {
            var call=Target(MachineFor(studio,action),"Studio","ReadLife");
            ReplaceOp(call,OpCodes.Call,PanelCall(m,panel,"CarryLife"));
        }
        var restore=studio.NestedTypes.SelectMany(t=>t.Methods).Single(x=>x.Name.StartsWith("<RestoreLife>b__"));
        ReplaceOp(Target(restore,"Store","ImportLife"),OpCodes.Call,PanelCall(m,panel,"SettleLife"));
        var support=Find(m.GetType("PetNest.Desktop.SupportSnapshot"),"Explain");
        ByText(support,"只允许手动截图。本次运行尚未开启本机主动观察。").Operand="可以手动截屏，或在聊天里要求查看主屏。主动截屏未开启。";
        ByText(support,"允许主动观察，但每轮仍需通过时段、显存、空闲及视觉能力检查。").Operand="本机主动截屏已开启。搭话前会检查时段、显存、忙闲和模型的识图能力。";
        var clock=Find(studio,"UpdatePersonalClock");
        Before(clock,clock.Body.Instructions[0],Instruction.Create(OpCodes.Ldarg_0),CallPanel(clock,panel,"ItemClock"),
            Instruction.Create(OpCodes.Ldarg_0),CallPanel(clock,panel,"SharedClock"));
        var clear=Find(studio,"ClearPicture");
        Before(clear,clear.Body.Instructions.Last(),Instruction.Create(OpCodes.Ldarg_0),CallPanel(clear,panel,"ReopenShelf"));
        var voice=Find(studio,"SetVoice");
        var approve=Target(voice,"Studio","Confirm");
        Before(voice,approve,Instruction.Create(OpCodes.Ldarg_1));
        ReplaceOp(approve,OpCodes.Call,PanelCall(m,panel,"VoiceConsent"));
        var submit=MachineFor(studio,"Submit");
        var confirm=ByText(submit,"确认发送给当前云端服务");
        var first=submit.Body.Instructions[submit.Body.Instructions.IndexOf(confirm)-10];
        if(first.OpCode!=OpCodes.Ldarg_0 || first.Next.Next.Operand is not MethodReference {Name:"get_IsCloud"} ||
            confirm.Next.Next.Operand is not MethodReference {Name:"Confirm"} ||
            first.Next.Next.Next.Operand is not Instruction dest || dest!=confirm.Next.Next.Next.Next.Next) throw new InvalidDataException("附图分支不匹配");
        ClearOps(first,dest);
        var send=Target(submit,"DialogSession","SendAsync");
        Before(submit,send,Instruction.Create(OpCodes.Ldloc_1));
        ReplaceOp(send,OpCodes.Call,PanelCall(m,panel,"PostRequest"));
        var shop=studio.NestedTypes.SelectMany(t=>t.Methods).Single(t=>t.Name.StartsWith("<Shop>g__Submit|"));
        var check=Target(shop,"Studio","Confirm");
        if(shop.Body.Variables[0].VariableType.Name!="Purchase") throw new InvalidDataException("小铺报价");
        Before(shop,check,Instruction.Create(OpCodes.Ldloc_0));
        ReplaceOp(check,OpCodes.Call,PanelCall(m,panel,"ShopApproval"));
        var toggle=Find(studio,"Connections");
        foreach(var op in toggle.Body.Instructions)
            if(op.OpCode==OpCodes.Ldstr && op.Next.Operand is MethodReference r && r.Name.StartsWith("<Connections>g__Toggle|"))
                ReplaceOp(op,OpCodes.Ldnull);
        foreach(var name in new[]{"ApplyPrivacy","SessionLock","SetDay"})
        {
            var reset=Find(studio,name);
            Before(reset,reset.Body.Instructions.Last(),Instruction.Create(OpCodes.Ldarg_0),CallPanel(reset,panel,"ResumePlanner"));
        }
        var init=Find(studio,"InitInitiative");
        Before(init,init.Body.Instructions[0],Instruction.Create(OpCodes.Ldarg_0),CallPanel(init,panel,"BeginContact"));
        var apply=Find(studio,"ApplyOptions");
        Before(apply,Target(apply,"Settings","set_Chat").Next,Instruction.Create(OpCodes.Ldarg_0),CallPanel(apply,panel,"RestoreKey"));
        var schedule=Find(studio,"ScheduleNext");
        Before(schedule,Target(schedule,"Initiative","Schedule").Next,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldloc_0),
            Instruction.Create(OpCodes.Ldarg_1),CallPanel(schedule,panel,"NextContact"));
        var reject=Find(studio,"RejectNow");
        var gate=reject.Body.Instructions.Single(i=>i.Operand is FieldReference {Name:"allowAutomaticCloud"});
        ReplaceOp(gate.Previous,OpCodes.Nop);
        ReplaceOp(gate,OpCodes.Ldc_I4_1);
        var delivery=Target(reject,"Initiative","Reject").Next;
        Before(reject,delivery,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg_1),CallPanel(reject,panel,"DeliveryGuard"));
        var controls=Find(studio,"InitiativePanel");
        var test=Target(controls,"ChatOptions","get_IsCloud");
        ClearOps(test.Previous.Previous.Previous,(Instruction)test.Next.Operand);
        var decide=MachineFor(studio,"Decide");
        var instruction=ByText(decide,"你可以主动跟用户聊一句具体、有新意的短话，不要重复前文。没有合适话题就仅返回 [安静]。");
        ReplaceOp(instruction,OpCodes.Ldloc_1);
        Before(decide,instruction.Next,CallPanel(decide,panel,"ContactQuestion"));
        foreach(var site in m.GetTypes().Where(t=>t==studio || t.FullName.StartsWith(studio.FullName+"/")).SelectMany(t=>t.Methods).Where(d=>d.HasBody))
        {
            foreach(var op in site.Body.Instructions.ToArray())
            {
                if(op.OpCode==OpCodes.Stfld && op.Operand is FieldReference {Name:"askLocal"} && site.Name.StartsWith("<Rhythm>"))
                    ReplaceOp(op,OpCodes.Call,PanelCall(m,panel,"SavePlanner"));
                if(op.OpCode==OpCodes.Stfld && op.Operand is FieldReference {Name:"enableMic"})
                {
                    if(site.Name is "SessionLock" or "ApplyPrivacy")
                    {
                        ReplaceOp(op,OpCodes.Pop);
                        Before(site,op.Next,Instruction.Create(OpCodes.Pop));
                    }
                    else if(site.Name.Contains("DictationSetup") || site.DeclaringType.Name.Contains("DisplayClass"))
                        ReplaceOp(op,OpCodes.Call,PanelCall(m,panel,"SaveDictation"));
                }
                if(op.Operand is MethodReference {Name:"SetMultiple",DeclaringType.Name:"PictureShelf"})
                {
                    Before(site,op,Instruction.Create(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,site.DeclaringType.Fields.Single(f=>f.Name=="<>4__this")));
                    ReplaceOp(op,OpCodes.Call,PanelCall(m,panel,"SaveShelf"));
                }
                if(op.OpCode!=OpCodes.Ldstr) continue;
                var original=(string)op.Operand;
                if(site.Name!="GamePage" && original is "启用主动互动" or "加入活动队列" or "跳过这一局" or "停止独立计时" or "消耗 1 只纸船" or "仅当前模型、本次运行" or "启用这个外观？" or "换成「" or "用户确认" or "单次授权" or "让本机模型帮忙挑活动？")
                {
                    SkipChoice(site,original);
                    continue;
                }
                op.Operand=original switch
                {
                    "正在合成语音。声库未预热时最多等 2 分钟，已就绪时最多等 15 秒。" or "正文已送达，语音正在合成。" or "正在合成这条回复，Ctrl+M 可停止。" => "准备朗读…",
                    "正在朗读，Ctrl+M 可停播。" => "正在朗读",
                    "下次候选 " => "下次检查 ",
                    "主动计时暂停" => "主动搭话暂停",
                    "候选时还会检查忙碌、静音和显存。" => "在「语音与主动」调整搭话频率和安静时段。",
                    "跨时段或错过候选，已重排。" => "已根据当前时间调整下次检查。",
                    "25 分钟  ·  每日前四次各获得 20 贝壳" => "陪你专心做事 25 分钟，结束后增加亲密度",
                    "共同专注 +2，某地第一件纪念物 +3，给居民送礼 +1。没有连续签到要求。" => "一起专注 +2，首次带回当地纪念物 +3，送礼 +1。",
                    "专注只记时长，不发奖励，也不占每日次数。提醒仍可用。" => "专注 25 分钟，或安排一次提醒。",
                    "可在宠物上课或旅行期间独立计时。专注奖励与共同专注共享每日四次上限，不能与打工叠加。" => "个人专注只为你计时，不影响桌宠的活动。",
                    "本段与工作或共同专注重叠，保留时长但不重复奖励。" => "个人专注计时中。",
                    "提前结束会记录本段时长，不计专注奖励。" => "结束本次计时。",
                    "填好内容和时间，点击「记下待办」。锁屏或安静时段错过的提醒可以在这里查看。" => "错过的提醒也会留在这里。",
                    "还没有共同专注记录。" => "还没有一起专注过。",
                    "最近三次共同专注的时间与完成情况" => "最近三次一起专注的时间与完成情况",
                    "开启五图暂存（仅本次）" => "暂存最近 5 张图",
                    "已允许本次五图暂存。" => "图片在内存保留 30 分钟。",
                    "清空暂存并恢复单图" => "清空并改回单图",
                    "对话按模型分开保存。可在输入框上方调整本次会话使用的历史记录。"=>"对话按模型分开保存。输入框上方的「上下文」可调整历史记录的使用范围。",
                    "手动截屏设置…"=>"按需看屏设置…",
                    "仅当前本机视觉模型。候选时会显示提示，4 秒后截一次主屏并提交给本机模型。图像不写盘。隐藏桌宠、切换模型或打开隐私模式可停止。"=>"搭话前会提示 4 秒，再把当时的主屏交给本机模型。隐藏桌宠即可取消。",
                    "本地模型 / 云端配本地声库（GiB）。只减可确认的自有进程；共享 Ollama 保守计入。纯云文字不查显存。夜间安静为 23:00–08:00。"=>"本机模型 / 云端模型配本地声库（GiB）。共享的 Ollama 计入显存，纯云文字不检查显存。",
                    "默认仅在本次运行保留未发送的输入；开启后切页或关闭面板会在本档保存。发送中断的原文可恢复。生活备份不含聊天和草稿。"=>"开启后，下次启动仍可接着写。关闭时，草稿只保留到退出。",
                    "清除本档所有模型当前保存的草稿？已发布聊天不受影响，本次运行输入还在。"=>"清除这份档案中已保存的草稿？已发送的消息和当前输入不受影响。",
                    "在内存暂存最多五张附图（含待发图片和已成功回复的本机主动观察）。每张自取得起至多 30 分钟，重用不延期。不会自动附给下一条。" => "",
                    "仅本次运行允许自动开始「" => "临时安排「",
                    "只允许下次启动这一项" => "下次只安排这一项",
                    "条件满足后执行一次，退出程序后失效。" => "满足条件后自动执行一次。",
                    "本次运行允许主动观察？" => "允许本机模型主动看屏？",
                    "仅手动截屏" => "按需看屏",
                    "25 分钟 · 每日最多四次奖励" => "一起专注 25 分钟",
                    "默认安静。只有聊天回复参与朗读，学习和工作完成仅显示文字。" => "朗读、听写和搭话频率",
                    "体验进度仅在本次运行有效，退出即清除。" => "体验档 · 退出不保存",
                    "仅本次运行有效。启用不录音，开始听写时才使用 Windows 识别器。" => "按 F8 开始听写。",
                    "本次麦克风入口已关闭。" => "听写已关闭",
                    "已启用入口，麦克风尚未打开。" => "听写已开启",
                    "最近一小时聊过天时约 10–30 分钟一次；久未互动时约 1–3 小时一次。截图和云端主动请求仍需单独许可。" => "",
                    "请先在「设置 → 外部资源 → 聊天模型」填写本次运行的密钥。" => "请在「外部资源 → 聊天模型」填写 API 密钥。",
                    "密钥已填 · 留空保留，仅本次运行有效" => "已保存密钥，留空保留",
                    "API 密钥 · 仅本次运行有效" => "API 密钥",
                    "本次运行允许主动云请求？" or "可能产生费用。只发送当前配置允许的文字上下文，不主动上传屏幕。" or
                        "主动云请求 · 开" or "主动云请求 · 关" or "最近一小时聊过天时约 10–30 分钟一次；久未互动时约 1–3 小时一次。截图和云端主动请求仍需单独许可。"=>"",
                    "学习、打工、手作和休息会从上次进度继续。手动暂停、专注和小游戏不会自动开始，旅行照常计时。临时密钥需重新填写。"=>"学习、打工、手作和休息会接着进行，旅行照常计时。专注、小游戏和手动暂停的活动需要手动继续。",
                    "图片正在处理，确认待发内容后再发送。" => "图片还在处理。",
                    "请先在模型与记忆页开启手动截屏。" => "请在「模型与记忆」开启「按需看屏」。",
                    _=>original
                };
            }
        }
    }

    static void ChimeLibrary(string name,string from,string rules,string to)
    {
        using var host=AssemblyDefinition.ReadAssembly(from);
        using var layer=AssemblyDefinition.ReadAssembly(rules);
        var m=host.MainModule;
        var core=layer.MainModule;
        if(name=="Domain.dll")
        {
            PierCatalog(m,core);
            var book=Find(m.GetType("PetNest.Domain.Handbook"),".ctor");
            ByText(book,"-alpha1").Operand="-beta.1";
            var tap=Find(m.GetType("PetNest.Domain.Arcade"),"Tap");
            var miss=Target(tap,"Board","set_Slips");
            var finishMiss=tap.Body.Instructions.Last();
            if(finishMiss.OpCode!=OpCodes.Ret || finishMiss.Previous.Operand is not MethodReference { Name:"set_Progress" } ||
                tap.Body.Instructions.SkipWhile(i=>i!=miss).Count(i=>i.OpCode==OpCodes.Ret)!=1)
                throw new InvalidDataException("计时赛失误分支不匹配。");
            Before(tap,finishMiss,Instruction.Create(OpCodes.Call,Hook(m,core,"MatchFlow","AfterMiss")));
            var pay=ByText(book,"一起专注").Next.Next.Next.Next;
            if(pay.OpCode!=OpCodes.Ldc_I4_S || (sbyte)pay.Operand!=20) throw new InvalidDataException("focus pay");
            ReplaceOp(pay,OpCodes.Ldc_I4_0);
            ByText(book,"25 分钟 · 每日最多四次奖励").Operand="桌宠陪你专心做事，完成后增加亲密度";
            ByText(book,"完成了一次共同专注").Operand="一起专注了 25 分钟";
            var finish=Find(m.GetType("PetNest.Domain.Rules"),"Settle");
            var shared=finish.Body.Instructions.Last(i=>i.Operand is MethodReference {Name:"get_Pay"});
            ReplaceOp(shared.Previous,OpCodes.Nop);
            ReplaceOp(shared,OpCodes.Ldc_I4_0);
            ByText(finish,"专注完成 · 今日奖励次数已满").Operand="一起专注了 25 分钟";
            Save(host,to);
            return;
        }
        if(name=="Infrastructure.dll")
        {
            PierStore(m,core);
            var check=Find(m.GetType("PetNest.Infrastructure.Store"),"ValidateSubject");
            Before(check,Target(check,"DailyLife","Session").Next,Instruction.Create(OpCodes.Ldarg_1),
                Instruction.Create(OpCodes.Call,Hook(m,core,"StoryNotes","ExpectedStudy")));
            var bill=Find(m.GetType("PetNest.Infrastructure.Store"),"ActOnBill");
            void Amend(string literal,string target)
            {
                var site=ByText(bill,literal);
                Before(bill,site.Next,Instruction.Create(OpCodes.Ldarg_2),Instruction.Create(OpCodes.Call,Hook(m,core,"RenewalEdit",target)));
            }
            Amend("已添加每月提醒 · ","Caption");
            Amend("INSERT OR IGNORE INTO renewals VALUES($0,$1,$2,$3)","Statement");
            ByText(bill,"已有提醒，请先取消旧的提醒。").Operand="提醒内容未变或已在别处修改，请刷新后再试。";
            var end=Find(m.GetType("PetNest.Infrastructure.Store"),"EndFocus");
            var final=end.DeclaringType.NestedTypes.SelectMany(t=>t.Methods).Single(d=>d.Name=="<EndFocus>b__0");
            var minutes=ByText(final," 分钟 · ");
            minutes.Operand=" 分钟";
            var suffix=minutes.Next.Next;
            if(suffix.Next.Next.Operand is not MethodReference {Name:"AppendFormatted"}) throw new InvalidDataException("计时结果");
            ClearOps(suffix,suffix.Next.Next.Next);
            var rewards=end.Body.Instructions.Single(i=>i.Operand is FieldReference {Name:"rewards"});
            ReplaceOp(rewards.Previous,OpCodes.Ldc_I4_0);
            foreach(var i in m.GetTypes().SelectMany(t=>t.Methods).Where(m=>m.HasBody).SelectMany(m=>m.Body.Instructions).Where(i=>i.OpCode==OpCodes.Ldstr))
                i.Operand=(string)i.Operand switch
                {
                    "已有独立计时器。"=>"已经在计时了。",
                    "没有独立计时器。"=>"当前没有计时。",
                    "未发奖励"=>"提前结束",
                    "纯陪伴 · 只计时，不发放贝壳" or "和工作或共同专注重叠，保留时长不重复发钱" or "获得 20 贝壳" or "今日已领满四次"=>"本轮完成",
                    "贝壳还不够，先上一班或一起专注吧。"=>"贝壳不足，可以先接一班工作。",
                    _=>i.Operand
                };
            Save(host,to);
            return;
        }
        if(name=="Providers.dll")
        {
            var gateway=m.GetType("PetNest.Providers.ModelGateway");
            var stream=ByText(MachineFor(gateway,"Complete"),"stream").Next;
            if(stream.OpCode!=OpCodes.Ldc_I4_0) throw new InvalidDataException("stream");
            ReplaceOp(stream,OpCodes.Call,Hook(m,core,"LiveWire","get_Enabled"));
            var request=MachineFor(gateway,"Send");
            ReplaceOp(Target(request,"HttpMessageInvoker","SendAsync"),OpCodes.Call,Hook(m,core,"LiveWire","Transport"));
            ByText(request,"认证未通过，请核对本次会话密钥和权限。").Operand="认证未通过，请核对密钥和模型权限。";
            Save(host,to);
            return;
        }
        if(name=="Application.dll")
        {
            PierCare(m,core);
            foreach(var line in m.GetType("PetNest.Application.Companion").Methods.Where(t=>t.HasBody).SelectMany(t=>t.Body.Instructions).Where(i=>i.OpCode==OpCodes.Ldstr))
                line.Operand=(string)line.Operand switch
                {
                    "已有独立计时器。"=>"已经在计时了。",
                    "另有本轮共同专注 "=>"这次一起专注了 ",
                    "独立计时本轮 "=>"个人计时已进行 ",
                    "今日 04:00 起结算的共同专注共 "=>"从小镇日开始（04:00）算起，和你一起专注了 ",
                    " 秒，独立完成 "=>" 秒。你还完成了 ",
                    " 轮（每轮 25 分钟）。两种计时可能重叠，不合并。"=>" 轮个人专注，每轮 25 分钟。",
                    _=>line.Operand
                };
            var reject=Find(m.GetType("PetNest.Application.Initiative"),"Reject");
            ByText(reject,"本次会话未填密钥").Operand="当前模型尚未填写密钥";
            ByText(reject,"未允许本次运行主动调用云端").Operand="主动搭话已关闭";
            Save(host,to);
            return;
        }
        File.Copy(from,to);
    }
}
