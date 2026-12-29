using System.IO;
using System.Text;
using System.Reflection;

namespace PetNest.Frames;

internal static class Kit
{
    internal const string Brief="""
请把我提供的一张角色原画做成 PetNest 可用的透明序列帧动画包。请实际生成和验证文件，不要只给建议。

输入：本次附上的单角色 PNG 或 JPEG，优先用透明底全身正面像。使用本目录的 FramePress，不打开桌宠，不用聊天配置、不调用生图模型。原图只读。输出写入不存在的新目录，保留原件和已有动画。
默认先做一段「伏案打工」a053 给我看。若我已明确要求整包，复用定位并继续生成整包；否则停在样片，避免白做。若指定动作，按 动作表.tsv 更换编号、动作名和动作组。

一、准备
1. Windows 上在工具目录打开 PowerShell。执行 dotnet --list-runtimes，确认有 Microsoft.WindowsDesktop.App 10.x。优先使用 .\FramePress.exe。只有源码时，先检查 dotnet --list-sdks，需 .NET 10 SDK；把下文的 .\FramePress.exe 换为 dotnet run --project .\FramePress.csproj -c Release -- 。不需要安装桌宠或 Python 库。
2. 执行 .\FramePress.exe prepare "原画.png" "定位参考.png"。它只去除边缘连通的纯色背景并裁掉空白。查看定位参考图，确认没有误删角色。如果原图含多个姿势或场景且无法分离，请明确告诉我需要透明单角色立绘。不能把整个场景或正方形背景做成桌宠。
3. 直接看定位参考图，按「单动作提示词.txt」为伏案打工输出 rig.json。若要整包则按「模型提示词.txt」操作。坐标相对于裁切后的角色，不是 384 画布。先判断可见的眼睛、嘴、肢体和可摆动的末端。没有手或脚的角色不要硬加。用 version 2，按 [左,上,右,下] 标出边界。图像宽、高分别按 1000 换算。不要套用其他角色的定位数字。
4. 若你只能输出文本，直接返回完整 JSON，告诉我把它保存为 rig.json；我可在 PetNest「制作动画」选择同一张原画后导入方案。

二、制作和查看
- 试做：.\FramePress.exe render "原画.png" "rig.json" "试做" a053
- 复核：.\FramePress.exe check "试做" a053
- 打开「试做/预览.html」。正面人形应能看到先后抬腕、左右落指、抬眼核对和收手。检查按下的键是否跟着指尖，再检查眼睛、衣饰、手爪、脚底是否漂移，确认没有拉丝、跳变、穿帮、底色残留或停顿。对照睁眼和闭眼帧，确认闭眼时虹膜已被遮住，头发上没有新线条。若定位不可靠，设 eyes 为 [] 以保持原画表情。用新目录重试。不要反复重画整张图。
- 正面人形的手没有抬起或位置不准时，在试做所得的 file/rig.json 副本中精确标出左右手掌。保持 version 1 的 [中心横坐标,中心纵坐标,横半径,纵半径]（0–1），在顶层设 "stage":"hands"。两手应在身体两侧，掌心清楚，不能把袖口当手掌。侧身、交叉手臂或大面积遮挡时用 "stage":"soft"。其余情况沿用 "stage":"auto"。用新目录再试做一次。
- 做整包前补齐 motions 的 rest、work、talk、move、play、eat 六类，保留试做确认过的定位和动作。需要逐段调整时，以 a053 等具体编号作为 motions 的额外键，覆盖同组参数。
- 若不再请求模型，用 .\FramePress.exe fill "rig.json" "补齐.json" 保留试做定位，为缺少的组添加基础动作。下面的制作命令中使用「补齐.json」。
- 完整包：.\FramePress.exe render "原画.png" "rig.json" "我的动画包" all
- 复核：.\FramePress.exe check "我的动画包" all
- 省时版把两处 all 都换为 core，含 18 个直接绑定的动作。all 含 106 段，另有情绪、天气与点播。不要把单段样片当成整包。

三、交付
返回输出目录、预览页、角色定位文件、检查结果和帧数。打包时保留目录层级，不能只交一张精灵图。告诉我进入「设置 → 外部资源 → 管理外观 → 动画包」，选择直接包含 animations 和 file 的那一层。程序从原位置读取，导入后不要再移动该目录。试过哪些动作就列哪些，不声称测试未运行的环境。
""";
    internal const string Layout="""
# PetNest 动画包

把原画和《给 Codex 的制作指令.txt》一起交给能看图、能运行代码的助手，工作目录选此文件夹。只用视觉模型时，把《单动作提示词.txt》或《模型提示词.txt》和去底后的原画交给模型，将返回的 JSON 保存为 rig.json，选好同一张原画后在制作页点「导入方案」。先试打工，确认关节和表情合适再展开。

## 直接运行

打开 PowerShell，切到工具目录。运行 .\FramePress.exe help 查看参数。以下命令只用本机模板，不向模型发请求，适合检查环境。模板会在本机尝试识别双眼和前肢。

    .\FramePress.exe render "角色.png" local "本地试做" a053
    .\FramePress.exe check "本地试做" a053

将 local 换成 rig.json 可使用你的定位。只有单段方案时，运行 .\FramePress.exe fill "rig.json" "补齐.json" ，用补齐后的方案制作整包，不再请求模型。仅有源码时，用 .NET 10 SDK 运行 dotnet run --project .\FramePress.csproj -c Release -- help。独立程序需要 Windows 和 .NET 10 桌面运行时。

## 画面与动作

模型按 version 2 返回边界框 [左,上,右,下]，横纵坐标各用 0–1000 表示。head 是一个框，eyes、hands、feet、tail、mouth 是框的数组。工具将定位换算成原有的 version 1，即 [中心横坐标,中心纵坐标,横半径,纵半径]（0–1）。成品 file/rig.json 和示例定位.json 均为 version 1。两种方案都能直接导入，不要只改版本号。

默认按原画识别动作方式。正面人形可分开控制肩、肘、腕和指尖；前肢或尾鳍清晰的角色有各自的动作。每一帧都从同一份原图和定位计算姿势，再按接触点合成道具。

在 version 1 文件的顶层设置 stage：auto 自动识别，hands 按两个掌心绑定人形手臂，soft 保留原画手臂、只做小幅动作。两手要自然垂在身体两侧，眨眼与手臂分开判断。先试做 a053，检查左右手是否交替敲键。

正面人形还可在顶层添加 manner 来选择问候动作：lilt 打拍子挥手，salute 比出 V 字，bow 拱手行礼。省略时沿用普通挥手。

眨眼前会在本机核对两只眼睛。侧脸、遮挡或反光过弱时可能保留原表情。将 eyes 写成 [] 可关闭眨眼；省略 eyes 让工具自动查找。要修正旧包，使用原立绘和旧包 file/rig.json 在新目录试做，不需要重新请求模型。

- 角色为单人或单只，保留完整轮廓。透明 PNG 最稳妥。纯色底可自动去底，背景复杂请先抠图。
- 每张 384 × 384 RGBA PNG，最大 4 MiB。frame_0_100.png 表示序号 0，显示 100 毫秒。序号从 0 连续增长；时长 10–9999 毫秒；每段最多 500 帧。工具为每段选一个固定帧时长，不在末尾重复起点。
- 文件夹名称和菜单 ID 一致。a057 是必需的待机，a053 是打工，a103 是记录，a054 是学习思考，a055 是整理，a012 是编程，a050 是演奏，a056 是奖励。切换动作看事件和编号，不靠文件夹中文名。运行时的穿插动作还受省电、静止和动作变化选项影响。
- 预览页的打工连播便于核对衔接，不代替实际调度。程序按岗位选择主动作，间歇穿插其他动作。具体对应关系见 动作表.tsv，自动绑定一栏为 - 的是附加动作，可点播，其中部分会由天气和聊天表情触发。
- file/check.json 中 count 是帧数，ms 是每帧毫秒数。peak 是相邻帧最大像素变化，join 是末帧到首帧的变化。工具检查命名、透明度、尺寸、时长、菜单、静止和接缝突变。定位是否准确请看实际播放。

我的动画包/
  animations/
    a057/
      frame_0_100.png
      frame_1_100.png
      …
    a053/
      frame_0_64.png
      …
  file/
    action-menu.json
    rig.json
    check.json
  预览.html

菜单示例（UTF-8）：
{"categories":[{"name":"日常","actions":[{"id":"a057","name":"待机"}]},{"name":"当班","actions":[{"id":"a053","name":"伏案打工"}]}]}

若用自己的逐帧工具，仍以动作表为准。固定画幅、脚底、配色和道具接触点。每段先定起势、受力、跟随和回落，再补中间帧；核对首尾衔接。check 按本工具的帧数、固定帧时长和菜单逐项核对，不是通用旧包的校验器。
""";

    internal static void Write(string folder,bool source)
    {
        directory(folder);
        void Save(string name,string body)
        {
            var path=Path.Combine(folder,name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write);
            using var writer=new StreamWriter(file,new UTF8Encoding(name.EndsWith(".tsv",StringComparison.Ordinal)));
            writer.Write(body);
        }
        Save("给 Codex 的制作指令.txt",Brief);
        Save("模型提示词.txt",Direction.System+"\n\n"+Direction.Task("all"));
        Save("单动作提示词.txt",Direction.System+"\n\n"+Direction.Task(Press.Work));
        Save("制作说明.md",Layout);
        Save("动作表.tsv",Repertoire.Tsv());
        Save("示例定位.json",Map.Local.Save());
        if(!source)return;
        var assembly=typeof(Kit).Assembly;
        var items=assembly.GetManifestResourceNames().Where(x=>x.StartsWith("FrameKit.",StringComparison.Ordinal)).ToArray();
        if(items.Length<4)throw new InvalidDataException("缺少制作工具源码。");
        foreach(var n in items)
        {
            using var reader=new StreamReader(assembly.GetManifestResourceStream(n)!);
            var name=n["FrameKit.".Length..];
            Save(name is "Program.cs" or "FramePress.csproj" or "Directory.Build.props"?name:"Engine/"+name,reader.ReadToEnd());
        }
        foreach(var n in assembly.GetManifestResourceNames().Where(x=>x.StartsWith("FrameTool.",StringComparison.Ordinal)))
        {
            using var stream=assembly.GetManifestResourceStream(n)!;
            using var file=new FileStream(Path.Combine(folder,n["FrameTool.".Length..]),FileMode.CreateNew,FileAccess.Write);
            stream.CopyTo(file);
        }
        static void directory(string dir)
        {
            Press.Destination(dir);
            Directory.CreateDirectory(dir);
        }
    }
}
