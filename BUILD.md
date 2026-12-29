# 从源码构建 PetNest

Windows x64，PowerShell 7，.NET 10 SDK。定版使用 SDK 10.0.401。首次构建通过 NuGet 获取 Mono.Cecil 0.11.6。

在仓库根目录运行：

```powershell
pwsh -NoProfile -File ./src/绘港源码/Build.ps1 -Compact -Output "$PWD/out/standard"
```

打开 `out/standard/PetNest.exe`。生成预渲染版时，改用另一个空路径：

```powershell
pwsh -NoProfile -File ./src/绘港源码/Build.ps1 -Output "$PWD/out/prerendered"
```

输出目录由脚本创建。每次构建都会核对发行清单并运行无窗口启动检查。追加 `-Test` 可执行界面与玩法测试。

## 项目结构

Beta 0.4.0 采用增量构建。`src/0.34-潮历` 是固定的历史二进制基座，`src/绘港源码` 是参与本次构建的源代码和资源。早期宿主以已编译的程序集提供。

| 目录 | 内容 |
| --- | --- |
| Panel、Tides | 界面、交互、活动与玩法规则 |
| Link、ReleaseStamp | 组装宿主、写入版本和发行清单 |
| Content、Guides | 角色原画、动作方案、小镇内容和使用指南 |
| FramePress | 动画渲染与独立制作工具 |
| Check | 兼容性、交互及游戏规则测试 |

构建中间文件写入 `src/.folio-build`。命令行快速检查：

```powershell
& ./out/standard/PetNest.exe --dev-check | Write-Output
```
