# PetNest 0.17 ｜ 可编程扩展和日程草稿

Windows x64 需要 .NET 10 桌面运行时。先自行退出旧版，完整解压，双击 PetNest.exe。右键桌宠打开面板，托盘可以找回。默认离线，不要求安装任何扩展。手势、窗口图、听写和人设看 24-interaction.md；养成开关看 23-play.md；安装与恢复看 19-deploy.md。

## 普通用户

在「存档与诊断 → 打开工坊」可以体验现有日历、电台和学习卡。API 1 内容包只选择内置处理器。只想加入几道题时请继续使用 18-addons.md 的内容包，无需编写或运行程序。

「练习卡进度」只读写卡片编号和位置。正式档可导出 .petcards 文件，在另一档合并前会提示重复项。卸载后仍可导出原进度。导入进度不安装扩展、不授予权限、不读取聊天。

## 只运行你自己编写或确认可信的程序

程序扩展是**真实的外部程序，不是安全沙箱**。权限清单限制的是 PetNest 主动给出的内容，不限制这个程序在 Windows 里自行读取文件、联网或启动其他程序的能力。摘要用于检查文件是否变化，不证明来源。请勿运行陌生人提供的程序。

1. 在正式档「安装或更新」选择清单 JSON。此步骤只安装清单，不复制或运行程序。体验档不提供这个入口。
2. 先检查发布者、版本和请求的内容，再按「授权」。新版本需要重新授权。
3. 点「选择程序…」，手动选择该版本独立目录内的 PetNestAddon.exe。再次核对文件来源和整个目录后确认。不会记住程序路径、自动发现程序或在后台定时运行。
4. 结果只出现在工坊。若程序提供提醒建议，点「填入日程草稿」，检查标题、日期和时间后点「记下待办」。原来有草稿时不会覆盖。无需采纳时返回即可。
5. 可取消本轮，也可离开工坊；禁止权限后不能再次使用。卸载清单不会删除外部目录。私密模式和锁屏不接受新请求或迟到结果。

## 用源码中的示例开始

开发环境：Windows x64、.NET 10 SDK、Python 3.11 以上。下列命令在源码根目录执行，只生成样例，不启动程序。输出目录必须是新的。

~~~powershell
dotnet publish examples/RestBell -c Release -o artifacts/restbell/payload -p:RestoreLockedMode=true
python examples/pack_program.py examples/RestBell/manifest.json artifacts/restbell/payload artifacts/restbell/bell.json
~~~

示例不引用 PetNest 程序集。它按本地时间返回 10 或 25 分钟后舒展身体的建议，不读取生活档。清单与配套文件在源码中，外部 EXE 不打入桌宠发布包。重新构建若产生新摘要，需提升清单版本再打包。

## API 2 的数据边界

| 字段或动作 | 规则 |
|---|---|
| 清单 | 在 API 1 的基础上使用 apiRange=2、entry=program，items 仅一行公开参数。programHash 是程序目录摘要；packageHash 覆盖清单及程序摘要 |
| 能力 | 按顺序列出 panel.show（必须）、focus.summary（可选）、reminder.draft（可选）。不接受其他组合 |
| 目录 | 本机普通独立目录，只允许单个 PetNestAddon.exe，或示例生成的同名 exe、dll、deps.json、runtimeconfig.json 四个文件，合计至多 32 MiB |
| 调用 | 固定参数 --petnest-api-2，标准输入、输出各一份 UTF-8 JSON，以流结束为界，各不超过 4096 字节。约 5 秒超时，连续 3 次错误暂停本次会话，取消不计失败 |
| 请求 | Id 是 32 位十六进制请求号，Entry 是 program，Item 是公开参数。Summary 默认 null；获准时仅有最近三次共同专注的时间和完成状态 |
| 响应 | 原样回传 Id，Text 是 1–480 字的单行面板文字。获得提醒权限后可附 Reminder，其 Title 为 1–100 字，Minutes 为 1–1440 的整数。不接受命令、脚本、路径或任意其他字段作为动作 |

执行前重新核对文件摘要，宿主不提供聊天、图片、账户、密钥、环境配置或私人日程。示例进程可独立升级，不改变生活数据库和其他内容包。
