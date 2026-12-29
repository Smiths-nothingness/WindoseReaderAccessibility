# WindoseReader 源码快照（2026-12-29，输入修订）

**AI Message｜内部测试源码，请勿公开转载或上传。**

本快照由 `windose-a11y/work/windose-reader` 于 2026-12-29 上午更新，包含当前最新自有源码：在 r2 本地化/口述/结局收集基础上，加入 Webcam/JINE 按钮语义、密码输入框原生编辑反馈与剪贴板修复。对应开发机已安装的 `WindoseReader.dll` 为 81,408 字节，SHA-256 `5BA414742E86CD00A72AE9908BC306BF804765DE4F251487C602B3836A4116CE`。目录按 `windose-a11y` 项目根的相对位置摆放，可直接作为项目根使用；另附构建支持 `games/windose/02-decide/plan.json`。

## 源码清单

### 编入或用于验证模组的自有源码

| 文件 | 作用 |
|---|---|
| `Automation.cs` | 仅由环境变量 `WINDOSE_READER_AUTO` 启用的测试探针；普通启动不创建日志 |
| `Focus.cs` | 焦点记忆、导航步进、Shift+R 内存回顾 |
| `GameUI.cs` | 游戏控件与窗口反射适配：Webcam 仅把 `AmeHead._button` 命名为“摸摸糖糖”，JINE `_submit` 为“发送消息”；含历史、登录、通知、奖励、结局屏、收集、口述探针 |
| `Loc.cs` | 模组自有提示本地化资源表，zh-CN/en-US 各 190 键；含编辑反馈与按钮文案 |
| `Navigator.cs` | 游戏内输入/焦点导航；编辑态保留原生 TMP 输入，跟踪文本、选区、剪贴板并提交反馈 |
| `Prism.cs` | `prism.dll` 的进程内读屏后端绑定 |
| `Reader.cs` | 富文本清理、摘要、去重与字幕缓冲等纯策略 |
| `Speech.cs` | 就绪提示、朗读、回顾与状态输出 |
| `TextEditing.cs` | **本次新增**：`TextEditFeedback` 纯状态反馈器；光标、选区、全选、复制、剪切、粘贴与输入/删除反馈 |
| `TransformationDescription.cs` | 开播前 `BankAnimation` 四段口述状态机 |
| `ReaderTests.cs` | 自包含断言与 Prism 初始化/重开测试（162 项） |
| `Preview.cs` | 离线 Cecil 引用检查与补丁程序集生成 |

以上源码由 `Build.ps1` 实际调用或编译；`Preview` 已解析新增 `UnityEngine.IMGUIModule` 引用。

### 维护与构建脚本/说明

- `Build.ps1`：调用 .NET Framework 4.0 x64 `csc.exe`、`ReaderTests.exe`、`Preview.exe` 的严格构建入口。
- `Deploy.ps1`、`Target.ps1`：固定游戏路径/哈希、备份、回滚、安装与 Verify；不会修改存档。
- `HANDOFF.md`：当前交付状态、文件职责、构建前提、已修复项与未验证边界。
- `README.md`：玩家按键与维护命令，包含 Webcam 与密码编辑说明。
- `.gitignore`：仓库忽略项。
- `Map.cs`：辅助只读元数据工具源码，不属于主 DLL，不是构建或运行必需。
- `tools/CodeMap/CodeMap.csproj`、`tools/CodeMap/Program.cs`：辅助代码地图工具，不是主 DLL 运行必需；分析器引用路径来自原作者开发机。

### 构建支持

- `games/windose/02-decide/plan.json`：`Build.ps1` 用于核对六个对话框注入目标名称的计划文件，随仓库附上以避免缺输入。它不是模组运行时代码。

## 如何重建

详细前提以 `work/windose-reader/HANDOFF.md` 为准。简要步骤：

1. 将本仓库克隆到一个普通目录，把它作为 `windose-a11y` 项目根，源码位于 `work/windose-reader`。
2. 自备原版游戏匹配文件、Windows .NET Framework 4.0 x64、PowerShell 7、NuGet Mono.Cecil 0.11.6。
3. 自备 `work/windose-reader/vendor/prism.dll`（因第三方再分发许可未明，**本仓库不包含任何二进制**）。从已有合法材料取得；`Target.ps1` 会校验固定 SHA-256。
4. 在项目根用 PowerShell 7 运行 `Build.ps1`，先确认测试通过，再按 `HANDOFF.md` 验证与使用 `Deploy.ps1`。`Deploy.ps1` 只应用于匹配的本机游戏安装，不建议为阅读源码而安装。

本快照没有附带 `out/`、`backup/`、`vendor/`、`tmp/`、`decompiled/`、`code-map/`、游戏程序集或任何密钥/日志。仅凭本仓库可阅读和比较全部自有代码，但不能单独得到可运行游戏，也不能替代未授权的第三方组件或游戏程序集。

## 完整性核对

- 最新严格离线构建：**162 项自动断言、231 个成员引用、Prism/NVDA 初始化、18 个预期指令变化、原主程序集哈希未变**；开发机安装后 `Verify` 通过。
- 本地化静态审计：zh/en 190/190 键、无重复、键集一致；169 个固定 `Loc.T` 调用键均可命中；除 `Loc.cs`、测试外没有非 ASCII 产品字符串字面量。
- `SHA256SUMS.txt` 列出除自身及仓库根 `README.md` 外每个 tracked 文件的 SHA-256，共 23 项；可用根 README 的脚本复核。
- 快照源码对应 2026-12-29 10:04 最新修订及 10:07 更新的 `README.md`/`HANDOFF.md`；未包含之后任何运行期实测结论。
- 本轮**未启动游戏**，未做真人听感、实体键盘逐键/输入法、真实系统剪贴板复制粘贴往返、Webcam/JINE 点按复测；所有新功能仍待实机验收。此前已外发的 `AI-Test-20261228-r2` 测试包与较早源码包不含本次输入修订。

**AI Message｜源码仅供约定对象内部评审与协作。**
