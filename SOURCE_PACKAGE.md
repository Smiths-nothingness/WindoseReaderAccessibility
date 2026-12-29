# WindoseReader 源码快照（2026-12-29）

**AI Message｜内部测试源码，请勿公开转载或上传。**

本包是 `windose-a11y/work/windose-reader` 在 2026-12-29 上午整理的自有源码完整快照，对应当前已安装的 `AI-Test-20261228-r2` 读屏构建。目录按 `windose-a11y` 项目根的相对位置摆放，可直接作为项目根使用；另附构建支持文件 `games/windose/02-decide/plan.json`。

## 包内有什么

### 编入或用于验证模组的自有源码

| 文件 | 作用 |
|---|---|
| `Automation.cs` | 仅由环境变量 `WINDOSE_READER_AUTO` 启用的测试探针；普通启动不创建日志 |
| `Focus.cs` | 焦点记忆、导航步进、Shift+R 内存回顾 |
| `GameUI.cs` | 游戏控件与窗口反射适配，包括 JINE、登录、通知、奖励、结局屏、结局收集、开播变身探针 |
| `Loc.cs` | 模组自有提示的本地化资源表，zh-CN/en-US 各 176 键 |
| `Navigator.cs` | 游戏内输入与焦点导航 |
| `Prism.cs` | `prism.dll` 的进程内读屏后端绑定 |
| `Reader.cs` | 富文本清理、摘要、去重与字幕缓冲等纯策略 |
| `Speech.cs` | 就绪提示、朗读、回顾与状态输出 |
| `TransformationDescription.cs` | 开播前 `BankAnimation` 四段口述状态机 |
| `ReaderTests.cs` | 自包含断言与 Prism 初始化/重开测试 |
| `Preview.cs` | 离线 Cecil 引用检查与补丁程序集生成 |

以上均由 `Build.ps1` 实际调用或编译，包内逐字节保留当前源码。

### 维护与构建脚本/说明

- `Build.ps1`：调用 .NET Framework 4.0 x64 `csc.exe`、`ReaderTests.exe`、`Preview.exe` 的严格构建入口。
- `Deploy.ps1`、`Target.ps1`：固定游戏路径/哈希、备份、回滚、安装与 Verify；不会修改存档。
- `HANDOFF.md`：当前交付状态、文件职责、构建前提、已验证与未验证边界。
- `README.md`：玩家操作与维护命令。
- `.gitignore`：仓库忽略项。
- `Map.cs`：辅助只读元数据工具源码，不属于主 DLL，不是构建或运行必需。
- `tools/CodeMap/CodeMap.csproj`、`tools/CodeMap/Program.cs`：辅助只读代码地图工具，独立于主 DLL 构建，不是运行必需；项目内的分析器引用路径来自原作者开发机。

### 构建支持

- `games/windose/02-decide/plan.json`：`Build.ps1` 用于核对六个对话框注入目标名称的计划文件，随包附上以避免缺输入。它不是模组运行时代码。

## 如何重建

详细前提以 `work/windose-reader/HANDOFF.md` 为准。简要步骤：

1. 完整解压本包；将解压得到的工作目录作为 `windose-a11y` 项目根，源码位于 `work/windose-reader`。
2. 自备原版游戏的匹配文件、Windows .NET Framework 4.0 x64、PowerShell 7、NuGet Mono.Cecil 0.11.6。
3. 自备 `work/windose-reader/vendor/prism.dll`（本包因第三方再分发许可未明而**不包含任何二进制**）。从你已有的合法材料取得；`Target.ps1` 会校验固定 SHA-256。
4. 在项目根用 PowerShell 7 运行 `Build.ps1`，先确认测试通过，再按 `HANDOFF.md` 的说明验证与使用 `Deploy.ps1`。`Deploy.ps1` 只用于本机游戏安装，不建议对方为读源码而安装。

本快照没有附带 `out/`、`backup/`、`vendor/`、`tmp/`、`decompiled/`、`code-map/`、游戏程序集或任何密钥/日志。没有这些外部材料时，可阅读和比较**全部自有代码**，但不能单独得到可运行游戏，也不能替代未授权的第三方组件或游戏程序集。

## 完整性核对

- 自检基准构建：126 项自动断言、225 个成员引用、Prism/NVDA 初始化、18 个预期指令变化；当前 r2 的 `WindoseReader.dll` SHA-256 为 `25890C5D397953B446B8544E7FD6B31C404AF8A7027FBDB2BBF392B525929AD4`。
- `SHA256SUMS.txt` 列出包内除自身外每个文件的 SHA-256；解压后可逐项复核。
- 包内源码对应 2026-12-28 19:19 的最新修订和 2026-12-28 19:21 更新的 `README.md`/`HANDOFF.md`；未包含之后任何新的运行期实测结论。

**AI Message｜源码仅供约定对象内部评审与协作。**
