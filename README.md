[![PetNest · 让角色走出聊天框](docs/assets/cover.png?v=4)](https://rain0o0.github.io/PetNest/)

# PetNest · Windows AI 桌宠

用自己的立绘制作桌宠，配上常用的语音和对话模型。按下鼠标中键，就能在桌面发消息、贴截图，或直接说话。

**[在线预览角色](https://rain0o0.github.io/PetNest/)**　·　[试玩白灯塔](https://rain0o0.github.io/PetNest/?level=tide#play)　·　[下载 Beta 0.4.0](https://github.com/Rain0o0/PetNest/releases/tag/v0.4.0-beta.1)　·　[从源码构建](BUILD.md)

[三人合演](docs/petnest.gif?v=4)　·　[鲸鱼娘 · 掌心小鲸](https://rain0o0.github.io/PetNest/?pet=tide&act=special)　·　[Claude · 打字机](https://rain0o0.github.io/PetNest/?pet=cape&act=special)　·　[Gemini · 接星星](https://rain0o0.github.io/PetNest/?pet=pear&act=special)

## 一张立绘，106 个动作

导入 PNG 或 JPEG，先试做一段「伏案打工」。拖动进度条检查眨眼和手势，调好位置，再生成整套动画。可以用本地模板，也可以让视觉模型辅助定位。每一帧都在本机合成。

[![Claude 的原画与调试程序动作，点击可逐帧查看](docs/assets/motion.png?v=4)](https://rain0o0.github.io/PetNest/?pet=cape&act=code#life)

[逐帧预览](https://rain0o0.github.io/PetNest/?pet=cape&act=code#life)　·　[制作与导入动画](src/绘港源码/Guides/13-looks.md)　·　[配置声库](src/绘港源码/Guides/27-speech.md)

## 在桌面继续上次的对话

在角色身上按中键打开聊天。接入能看图的模型后，可以直接粘贴截图提问。打开语音，回复里的动作描写默认跳过，只读台词。

- **模型**：可用本机 Ollama、DeepSeek 或 OpenAI 兼容接口。形象、声线和聊天配置可以存成一套预设。
- **记忆**：较早的对话在本机整理成摘要，原文保留。点回复下的「依据」，查看本轮引用的记录。
- **纯陪伴**：只想聊天，在「今天 → 玩法设置」切换模式，省去进食和排班。

[连接模型](src/绘港源码/Guides/陪伴版指南.md)　·　[附图与看屏](src/绘港源码/Guides/20-pictures.md)　·　[听写与朗读](src/绘港源码/Guides/21-speaking.md)　·　[管理记忆](src/绘港源码/Guides/28-chat.md)

## 小镇里的时间怎么花

在花房值一班，底薪是 8 贝壳。学一级园艺，同一班多拿 2 贝壳。镇上有 12 门课、54 个岗位。你可以自己排课、接班、规划旅行，也可以交给角色安排。

码头能钓鱼，旧琴房能录下自己的演奏。喜欢解谜，可以直接在浏览器玩一局[白灯塔](https://rain0o0.github.io/PetNest/?level=tide#play)：22 格油，按顺序收齐 4 盏浮灯，再驶回港口。每走一步，潮水都会变。

[小镇玩法](src/绘港源码/小镇玩法.md)　·　[课程与工作](src/绘港源码/Guides/14-routine.md)　·　[自动安排](src/绘港源码/Guides/17-autonomy.md)

## 下载 · Windows x64

两个版本功能相同，都包含鲸鱼娘、Claude 和 Gemini。每位角色有 106 个动作。

| Beta 0.4.0 | 角色动画 |
| --- | --- |
| [标准版 · 23.49 MiB](https://github.com/Rain0o0/PetNest/releases/download/v0.4.0-beta.1/PetNest-Beta0.4.0-win-x64-compact.zip) | 首次选择角色时，在本机离线生成 |
| [预渲染版 · 1.76 GiB](https://github.com/Rain0o0/PetNest/releases/download/v0.4.0-beta.1/PetNest-Beta0.4.0-win-x64.zip) | 已包含三位角色的 16,572 帧动画 |

安装 [.NET 10 桌面运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)，解压后双击 `PetNest.exe`。按住 Ctrl 拖动角色，双击打开面板。在「设置 → 外部资源 → 形象与动画 → 管理外观」切换角色。

[SHA-256 校验值](https://github.com/Rain0o0/PetNest/releases/download/v0.4.0-beta.1/SHA256SUMS.txt)　·　[首次设置](src/绘港源码/首日玩法.md)　·　[备份与恢复](src/绘港源码/Guides/16-workspace.md)　·　[反馈问题](https://github.com/Rain0o0/PetNest/issues)

---

**PetNest** is an AI desktop pet for Windows. Turn a single illustration into 106 animations, choose a voice, and connect Ollama, DeepSeek or an OpenAI-compatible model. Middle-click the character to chat or share a screenshot. [Live demo](https://rain0o0.github.io/PetNest/) · [Windows downloads](https://github.com/Rain0o0/PetNest/releases)
