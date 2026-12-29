namespace PetNest.Harbor;

public sealed partial class HarborPanel
{
    sealed partial class Guide
    {
        Sheet Settings(int page)
        {
            if (CurrentResource(host) is var part && part != ResourcePart.None) return ResourceHelp(part);
            if (page == 5)
            {
                if (Find("#chat.context") != null)
                    return new(Find("选图") == null ? "与当前模型聊天。每个模型单独保存对话。" :
                        "点「选图」、按 Ctrl+V 粘贴，或拖入 JPG、PNG、BMP 图片。上限 20 MiB、4000 万像素。",
                        [S("点气泡，或在桌宠、托盘图标上按中键，就能继续聊。", "#chat.desk"),
                         S("输入框上方可开关语音合成。「上下文」可暂停引用历史。", "#chat.context"),
                         S("Enter 发送，Shift + Enter 换行。开启「按需看屏」后，可在聊天里说“看看屏幕”。", "$input")]);
                return new("用本地手记查询生活记录。",
                    [S("「资料权限」控制能查哪些手记。自由对话需先点「接入模型」。", "#chat.access|#chat.prompts"),
                     S("点气泡，或在桌宠、托盘图标上按中键，可在桌边接着聊。", "#chat.desk"),
                     S("示例和常用问题只填入文字，不会自动发送。按 Enter 发送，Shift + Enter 换行。", "$input")]);
            }
            if (page == 6 && Field<bool>("editGestures"))
                return new("为单击、双击、长按和拖动分配操作。",
                    [S("在下拉框中分别选择操作，填写长按毫秒数。", "$field"),
                     S("点「保存手势」应用到当前档案。", "保存手势")]);
            if (page == 6)
                return new("调整桌宠显示效果、鼠标操作和外观。",
                    [S("拖动滑块调整大小与透明度，即时预览效果。", "#look.size"),
                     S("点击「设置手势」更改鼠标操作。导入立绘和动画请到「外部资源」。", "设置手势")]);
            if (page == 7) return Models();
            if (page == 8)
            {
                return new("分别设置回复朗读、语音输入和主动搭话。",
                    [Find("应用语速和音量") == null ? S("点「开启合成」朗读新回复。语速和音量在「朗读设置」里调整。", "#speech.expand") :
                        S("默认跳过双星号里的动作和独白。切换「跳过旁白」立即生效，语速和音量需点应用。", "应用语速和音量"),
                     S("启用听写后按 F8 开始或结束。发出前可先修改文字。", "#input.enable|按住说话"),
                     S("点「调整」设置间隔和安静时段。选「检查触发条件」可查看未搭话的原因。", "#voice.check")]);
            }
            if (page == 9)
            {
                if (Field<bool>("showPackages"))
                    return new("按档案管理内容包与程序扩展。",
                        [S("先核对来源、版本和所需权限。"), S("只运行已确认的项目，用「返回存档」退出。", "返回存档")]);
                if (Field<object?>("support") != null)
                    return new("预览诊断数据，决定是否保存。",
                        [S("查看当前条件；需要新数据时刷新快照。", "刷新快照"),
                         S("另存为 JSON，或返回存档不保存。", "返回存档")]);
                return new("备份生活进度，检查当前版本和运行状态。",
                    [S("先确认是否包含偏好，再选择「保存备份」。", "保存备份"),
                     S("排查问题时，先预览诊断快照，再决定是否另存。", "诊断快照")]);
            }
            return new("设置专注计时或待办提醒。计时结束不会自动勾选待办。",
                [S("选个人或一起专注，计时 25 分钟。完成一轮后可标记进度。", "个人专注|继续计时|暂停计时"),
                 S("填写待办，选快捷时间或输入日期和时间。重复提醒勾选「每周」。", "#agenda.title"),
                 S("点「记下待办」保存到当前档案。", "记下待办")]);
        }

        Sheet ResourceHelp(ResourcePart part)
        {
            return part switch
            {
                ResourcePart.Presets => new("把喜欢的形象、声线和模型存成一套。",
                    [S("先分别配置各项，再点「保存当前搭配」。昵称会显示在侧栏和对话中。"),
                     S("改过配置后，用「更新搭配」替换旧组合，或另存一套。切换前可核对内容。"),
                     S("移除预设不会删除原文件。", "#resources.back")]),
                ResourcePart.Maker when Has("press.save") => new("连接能读图的模型，定位五官和肢体。聊天设置不变。",
                    [S("填写兼容接口的服务地址和模型 ID。需要验证时再填密钥。","#press.address"),
                     S("保存后先试做一个动作，检查关节位置。","#press.save")]),
                ResourcePart.Maker when Has("press.use") => new("整包已生成，可以先预览再更换形象。",
                    [S("暂停后逐帧查看。位置不对时点「调整定位」，改好再生成。","#press.next"),
                     S("选「换上这套动画」，让桌宠按活动自动切换动作。","#press.use")]),
                ResourcePart.Maker when Has("press.adjust") => new("核对试做效果，再生成整包。",
                    [S("点「下一帧」检查动作。眼睛或手不对位时点「调整定位」。","#press.adjust"),
                     S("选好范围后点「生成整包」。完成后可预览或换上。","#press.build")]),
                ResourcePart.Maker => new("用一张立绘制作桌宠动画。模型负责定位，本机逐帧绘制。",
                    [S("选一张透明 PNG，或把立绘拖进预览框。","#press.image"),
                     S("配置视觉模型，或用本地模板试做。先看打工时的手势和道具。","#press.model"),
                     S("用 Codex 制作时，选「导出工具和提示词」。","#press.export")]),
                ResourcePart.Look when Field<bool>("skinBusy") => new("正在检查外观素材。",
                    [S("检查完成后再决定是否启用。"), S("中途停止可点「取消」。", "取消")]),
                ResourcePart.Look => new("导入外观或从立绘制作动画。",
                    [S("静态形象用透明正方形 PNG。要从单图生成动作，选「制作动画」。", "#look.make"),
                     S("包里有 appearance.json 就选这份清单，配套的 PNG 留在原位。", "#look.manifest"),
                     S("动画包请选包含 animations 或 pet 的文件夹。「目录示例」能核对层级和帧名。", "#look.folder")]),
                ResourcePart.Voice => new("需要本地声线时，在这一页添加声库。",
                    [S("选择同时含 .venv、CosyVoice 和 models 的文件夹。不要只选模型或音频。", "#library.path"),
                     S("保存时只检查文件。切换到「语音与主动」并选用声线后才会请求运行。", "#library.submit")]),
                ResourcePart.Model when Find("#connection.submit") == null => new("接入自己的模型服务。",
                    [S("选择所用服务对应的接口类型。", "#connection.type.Ollama"),
                     S("保存连接后才会切换模型。没有服务时可用本地手记。", "#resources.back")]),
                ResourcePart.Model => new("填写模型服务的连接信息。",
                    [S("填写服务方提供的模型 ID，密钥按服务地址保存。", "#connection.model"),
                     S("点「保存连接」后生效。切换服务后，请在「模型与记忆」核对授权。", "#connection.submit")]),
                ResourcePart.Addons when Find("#extension.import") != null => new("安装或更新自备的扩展。",
                    [S("选择扩展作者提供的 .json 清单，不要选 .exe、卡片进度或外观清单。", "#extension.import"),
                     S("安装后需单独授权。内置内容不需要安装。", "#extension.expand")]),
                ResourcePart.Addons => new("按档案管理内容包与程序扩展。",
                    [S("先核对发布者、版本与权限，安装后需另行授权。"), S("外部程序每次运行都要确认。用「返回外部资源」退出。", "#resources.back")]),
                _ => new("管理自己准备的资源，也可以保存常用搭配。",
                    [S("用「管理预设」给桌宠起名，切换整套搭配。", "#resources.presets"),
                     S("换立绘或动画用「管理外观」，朗读声库单独添加。", "#resources.look"),
                     S("「管理连接」可接入模型。扩展及权限在「管理扩展」中单独设置。", "#resources.model")])
            };
        }

        Sheet Models()
        {
            if (Find("保存回复设置") == null)
                return new("管理本地手记的读取权限与长期偏好。",
                    [S("选择桌宠能否读取手记。选「每轮询问」时，每次发送前单独确认。", "#model.access"),
                     S("通过「新增偏好」记录称呼或习惯。需要模型回复时，请先配置「外部资源」。", "#model.add")]);
            return new("管理模型可用的资料、回复方式与长期偏好。",
                [S("选择可读取的手记范围，按需添加长期偏好。", "#model.access"),
                 S("设置上下文、回复上限等数值，点「保存回复设置」。", "保存回复设置"),
                 S("语气、篇幅和人设单独保存，点「保存角色设定」。", "保存角色设定")]);
        }
    }
}
