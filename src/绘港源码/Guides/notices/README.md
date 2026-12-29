# PetNest 运行依赖与素材边界

本页按本地锁文件和包元数据列出随包的外部 NuGet 组件。版本来自 Desktop.Wpf/packages.lock.json；可用源码中相应锁文件复核内容哈希。下列声明属于各自组件，不是 PetNest 主项目的授权声明。

| 包 | 锁定版本 | 包声明 | 版权信息 |
|---|---|---|---|
| System.Speech | 10.0.8 | MIT | © Microsoft Corporation. All rights reserved. |
| Microsoft.Data.Sqlite.Core | 10.0.8 | MIT | © Microsoft Corporation. All rights reserved. |
| SQLitePCLRaw.core | 2.1.11 | Apache-2.0 | Copyright 2014-2024 SourceGear, LLC |
| SQLitePCLRaw.provider.winsqlite3 | 2.1.11 | Apache-2.0 | Copyright 2014-2024 SourceGear, LLC |

随本清单提供 Microsoft-MIT.md、Apache-2.0.md、Speech-NOTICES.md。前两份是上述依赖对应的许可文本，最后一份为 System.Speech 包附带的通知。保留文本，统一 UTF-8 与行尾空白。

- .NET 10 桌面运行时和 Windows 系统组件使用本机安装项，没有内嵌运行时。
- 动画包由用户自行提供，选定目录后只读加载；没有附带原作角色图片、原游戏 DLL、语音权重、参考音频、Ollama 或聊天档案。点点用内置几何图形绘制。
- 内置短卡与示例清单的声明仅针对相应示例内容，不替用户导入的内容授权。第三方模型、声音与用户内容各自管理。
- PetNest 主项目尚未指定公开许可，本件为本机测试包，没有上传或发布。
