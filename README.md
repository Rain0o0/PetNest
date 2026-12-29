# PetNest · 住在桌面上的港湾镇

在 Windows 桌面养一个会聊天的 AI 桌宠。你忙的时候，任它去上课、打工、坐车旅行。等你回来，看看它把今天的贝壳花在了哪儿。

[下载标准版 · 7.23 MiB](https://github.com/Rain0o0/PetNest/releases/download/v0.4.0-beta.1/PetNest-Beta0.4.0-win-x64-compact.zip)　·　[下载预渲染版 · 1.22 GiB](https://github.com/Rain0o0/PetNest/releases/download/v0.4.0-beta.1/PetNest-Beta0.4.0-win-x64.zip)　·　[版本记录](https://github.com/Rain0o0/PetNest/releases)

![汐禾、南屿、棠梨在桌面上打招呼、弹琴、敲键盘和记手账](docs/petnest.gif)

唱片店的汐禾、检修灯塔的南屿、开茶馆的棠梨。每人 106 个动作。也可以画一个自己的。

## 先让它住下来

Windows x64 · [.NET 10 桌面运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)

解压整个文件夹，双击 `PetNest.exe`。按住 Ctrl 拖动桌宠，把它安顿在屏幕一角。

| 你想做的事 | 入口 |
| --- | --- |
| 聊两句 | 鼠标中键点桌宠。点「接入模型」选 Ollama、DeepSeek 或 OpenAI 兼容服务。 |
| 选个角色 | 双击桌宠打开面板，进「设置 → 外部资源 → 管理外观」。 |
| 让它自己安排一天 | 在「今天 → 活动设置」里选自动照料或安排工作。 |
| 只想聊天 | 「今天 → 玩法设置 → 切到纯陪伴」。 |

两个版本的功能和角色相同。标准版第一次选用角色时在本机生成动画，预渲染版解压后就能直接用。

## 「今天这班怎么少赚了几枚？」

本地手记能查养成进度。想聊别的，接上聊天模型，桌边的小窗就能接着聊。按 Ctrl+V 贴一张图，或者让支持看图的模型读一眼屏幕。腾不出手打字时，可以听写，也可以让它把回复念出来。

[接入模型](src/绘港源码/Guides/陪伴版指南.md) · [附图和看屏](src/绘港源码/Guides/20-pictures.md) · [语音和主动搭话](src/绘港源码/Guides/21-speaking.md) · [对话与记忆](src/绘港源码/Guides/28-chat.md)

## 一盘面包，两张订单

第一袋刚好装够，给第二位客人留的全麦包却少了一个。把刚才那只换回来试试。

港湾镇有六处能反复玩的街景。白灯塔要算着油量和潮水收齐浮灯；旧琴房可以听一遍再凭记忆弹回来，也能录一段自己的曲子。想换个地方，去码头钓鱼，或者挑张车票出门。

学堂的 12 门学科共 96 课。你可以跟着做题，桌宠学会的本事也能用来解锁新工作。

[第一天怎么玩](src/绘港源码/首日玩法.md) · [小镇与游艺室](src/绘港源码/小镇玩法.md) · [课程与打工](src/绘港源码/Guides/14-routine.md)

## 从一张立绘开始

在「管理外观 → 制作动画」拖入单人立绘，先试做「伏案打工」。看看眨眼时眉毛的位置、敲键盘时手掌落在哪儿。调好再生成整套，桌宠换了活动，动作也跟着换。

可以用本地模板、单独配置视觉模型，或把制作工具和提示词导出来交给 Codex。配好外观、声线和人设后，点面板左下角的名字保存预设。

[动画制作与导入](src/绘港源码/Guides/13-looks.md) · [备份和恢复](src/绘港源码/Guides/16-workspace.md) · [从源码构建](BUILD.md) · [反馈问题](https://github.com/Rain0o0/PetNest/issues)

---

PetNest is a Windows AI desktop pet with Ollama support, voice chat, a seaside town to explore and a built-in animation workshop. Turn a single illustration into a companion with 106 actions. [Download for Windows x64](https://github.com/Rain0o0/PetNest/releases/tag/v0.4.0-beta.1)
