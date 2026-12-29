# WindoseReader

**状态：进行中**（已发布 [Release v2026.12.29-integrated](../../releases/tag/v2026.12.29-integrated)：玩家整合包、更新后的源码归档与 Prism 上游源码快照；源码构建已通过严格构建与离线验证，玩家整合包已通过隔离安装/卸载验证，Webcam/JINE、密码编辑、本地化、结局收集与开播前口述仍待玩家实机复测。此前的 [v2026.12.29](../../releases/tag/v2026.12.29) 是不含第三方桥接件的历史 DLL＋源码发布）。

本仓库是**专门针对 Steam 游戏《主播女孩重度依赖》（NEEDY GIRL OVERDOSE，AppID 1451940）** 的屏幕阅读器辅助补丁 —— 一个 Unity（Mono）游戏的进程内读屏模组：构建时用 Mono.Cecil 改写 `Assembly-CSharp.dll` 的 6 个对话框注入点，安装 `WindoseReader.dll` 与 `prism.dll`，通过 Prism 让 NVDA 朗读当前菜单、设置、对白和选项。

**第一次使用？** 先看[操作说明](work/windose-reader/README.md)。启动后听到「读屏已就绪。按 F1 听操作说明。」，可随时按 `F1` 听当前页面的操作。

> ## 🎮 关于本作
>
> - 中文名：**主播女孩重度依赖**
> - 英文名：NEEDY GIRL OVERDOSE
> - 开发：**WSS playground、xemono**
> - 发行：**WSS playground、Alliance Arts**
> - Steam：[AppID 1451940 · 简体中文商店页](https://store.steampowered.com/app/1451940/?l=schinese) · [English](https://store.steampowered.com/app/1451940/)
> - 发售：**2022 年 1 月 21 日**
> - 类型：冒险、独立；多结局 ADV
> - 商店特性：单人游戏 · Steam 成就 · 家庭共享
> - 引擎：Unity（Mono）；启动程序 `Windose.exe`
> - 语言：英语、日语、简体中文、韩语、繁体中文、法语、意大利语、德语、西班牙语、越南语、俄语。主要测试环境是简体中文和 NVDA。
>
> **这个补丁是玩家自制的第三方工具，与游戏开发商、发行商没有任何隶属关系，
> 也不代表他们的意见。** 游戏的著作权归原权利人所有。
>
> 脚注（哪些是本仓库亲自核实的）：
>
> - **游戏名与商店资料**：2026 年 12 月 29 日核对 Steam 商店页，确认开发者、发行商、发售日期、商店特性与支持语言。
> - **引擎与运行环境**：来自本机游戏程序集与构建验证（`Windose_Data/Managed/Assembly-CSharp.dll` 与 Unity 托管模块）。
> - **兼容性**：上述资料是商店信息，不是版本兼容证明。构建与安装需要匹配版本的游戏程序集（本版按 2026-12-29 的游戏程序集适配，游戏更新后可能失效）。

> ## ⚠️ 郑重警告（请务必阅读）
>
> - 本项目是 **AI 辅助生成**的**非官方**第三方读屏补丁，**非正式发行版**。
> - **请务必支持正版：本辅助仅面向已合法取得《主播女孩重度依赖》的玩家。** 请勿传播游戏副本。
> - 本项目**不保证可用、不保证稳定**。安装前请备份重要数据，并保留 `backups` 目录与恢复收据。
> - 构建与安装前请确认游戏版本与 `prism.dll` 匹配；出现异常时请停下，不要强行覆盖。
> - 本仓库源码树不含二进制；[玩家 Release](../../releases/tag/v2026.12.29-integrated) 的整合包提供编译好的 `WindoseReader.dll`、第三方 `prism.dll` 与离线补丁工具，**不含游戏程序集**。自行从源码构建时仍需自备游戏库和 `prism.dll`，没有它无法编译或发声。
> - 快进会跳过尚未听过的对白；读屏依赖 NVDA，没有真人听感验收。

---

## 说明

本辅助的作用：让使用读屏软件的玩家，也能浏览《主播女孩重度依赖》的菜单、跟随剧情、自己做选择。

- **标题和设置**：按当前焦点读出名称、状态和设置值；设置里调整音量会朗读新百分比。
- **普通对白**：按当前显示的内容朗读；自动字幕会缓冲直播字幕并在整句稳定后提交一次。
- **剧情选项**：读出提问和选项状态，方向键选择、回车确认。
- **JINE / JINE 2D**：已显示的历史消息按顺序成为只读条目，表情/印章读语义名；回复控件排在历史之后。自由输入的 `_submit` 是独立发送按钮，读「发送消息」（英文 Send message）。
- **Webcam 摄像头**：窗口里真正与糖糖互动的 `AmeHead._button` 读「摸摸糖糖」（英文 Pet Ame），回车走游戏原生 `Nade()` 并保留计数；不再读「按钮1」。
- **登录与密码输入**：读出账号、密码框状态和登录按钮是否可用，回车后由原生 `TMP_InputField` 接管输入；编辑时播报光标位置、选区、全选、复制、剪切、粘贴与输入/删除后的内容，并修复 TMP 在 Password 类型下清空剪贴板的问题。
- **直播题材 / 行动按钮 / 通知 / 新素材奖励**：题材按钮取原生类别与题材名；行动按钮识别 `ActionButton`；通知列在当前面板末尾并可用回车触发。
- **结局与结局收集**：朗读结局标题、`GAME OVER`、制作名单与「继续」；继续后列出第 1–30 号收集项。
- **开播前变身口述**：`BankAnimation` 期间按真实时点自动读四段短口述。
- **F2 状态摘要 / F3 直播摘要 / Shift+R 回顾**：随时主动查询，只读游戏状态。

逐界面判定与遗留问题见[操作说明](work/windose-reader/README.md)；验证范围与未验证缺口见 [HANDOFF.md](work/windose-reader/HANDOFF.md)。

---

## 安装（仅限正版玩家）

本仓库源码树不含二进制。想直接安装的玩家请下载 [Release v2026.12.29-integrated](../../releases/tag/v2026.12.29-integrated) 的玩家整合包：解压到普通可写目录后双击 `INSTALL.cmd`，安装器会在你合法安装的游戏上调用随包离线工具，从**你本机的原件**生成本机补丁并校验安装，还提供 `UNINSTALL.cmd` 恢复。整合包含自有 `WindoseReader.dll`、上游 Prism 的未修改 `prism.dll`（MPL-2.0）及补丁工具依赖 Mono.Cecil（MIT），**不含游戏程序集**；完整声明见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。

下面的步骤是**从源码构建并部署**的开发路线，不是玩家整合包的安装前提；它仍需按下面的前提自备游戏依赖、`prism.dll` 并执行 `Deploy.ps1`。

前提：

1. 把本仓库作为 `windose-a11y` 项目根使用，源码位于 `work/windose-reader/`，并保留 `games/windose/02-decide/plan.json`（`Build.ps1` 用它核对 6 个对话框注入目标名称）。
2. 本机装有匹配版本的正版游戏（`Target.ps1` 默认 `D:\Steam\steamapps\common\NEEDY GIRL OVERDOSE`，可用环境变量 `WINDOSE_GAME_DIR` 覆盖）。
3. Windows .NET Framework 4.0 x64 `csc.exe`、PowerShell 7、NuGet Mono.Cecil 0.11.6；游戏库还需包含 `UnityEngine.IMGUIModule.dll`。
4. 自备 `work/windose-reader/vendor/prism.dll`（第三方桥接件，**MPL-2.0**；源码树不含二进制，可将玩家整合包 `payload/prism.dll` 原样放到该路径，或从上游取得）。许可见[第三方声明](THIRD-PARTY-NOTICES.md)。

在项目根用 PowerShell 7 执行（先正常关闭游戏）：

```powershell
$p = '.\work\windose-reader'
pwsh -NoProfile -File "$p\Build.ps1"
& "$p\Deploy.ps1" -Action Install
& "$p\Deploy.ps1" -Action Verify
```

迭代旧版时先 `Rollback` 恢复干净原件，再 `Build`、`Install`、`Verify`；启动游戏后用 `-Action VerifyRuntime`、进入有可用控件的页面后用 `-Action VerifyMenu` 验证。`Deploy.ps1` 只动必要文件并保留备份，不修改存档；详细命令与卸载步骤见[操作说明](work/windose-reader/README.md)。

> 再次提醒：请购买正版[《主播女孩重度依赖》](https://store.steampowered.com/app/1451940/?l=schinese)后再使用本辅助。

---

## 主要快捷键

**通用**

- `↑` / `↓`：上一项、下一项。普通按钮上也可以使用 `←` / `→`。首尾循环，每次只读一项。
- `Home` / `End`：跳到第一项、最后一项。
- `Enter` / 小键盘 `Enter` / `空格` / `Z`：执行当前项。移动焦点本身不点击按钮。
- `Esc`：使用当前页面的取消、返回或关闭按钮；没有安全返回项时不会代替你确认。
- `R`：重读当前页面标题、必要的提示正文和焦点项，不附加位置或总数。
- `F1`：听本页的按键说明。
- `F2`：播报状态摘要：日期、粉丝数及压力、好感度、阴暗度的当前值/上限。只读游戏状态，不修改数值或存档。
- `F3`：直播页按需播报当前可见的直播标题、观看信息、速度或提示、评论模式、进度与正在显示的字幕；非直播页提示没有直播页面。
- `Tab`：普通应用窗口与桌面之间切换。
- `Shift+R`：回顾本次运行最近 40 条新消息，只在内存中保留，不读写存档。

**密码输入**（在登录密码框条目上回车后）

- `←` / `→` 移动光标，`Ctrl+←/→` 按词移动，`Home` / `End` 到行首行尾；`Shift+方向键` 选择，`Ctrl+A` 全选。
- `Ctrl+C` / `Ctrl+X` / `Ctrl+V` 复制、剪切、粘贴；`Backspace` / `Delete` 编辑。移动光标会读位置与总字数，有选区时读选中文字；输入、删除与剪贴板操作后读结果。
- `Esc` 结束输入并回读最终状态；编辑中按 `F1` 听全部按键。

> 模组自有提示提供简体中文与英文，运行中读取游戏 `Settings.CurrentLanguage`；游戏原文直接读当前显示的本地化文本，不在模组里复制。

---

## 已知问题 / 注意事项

- **游戏更新后可能失效**。本版按 2026-12-29 的游戏程序集适配；构建与部署脚本不做哈希校验，更新游戏后请自行确认兼容性。
- 最新 Release 构建（81,408 字节，2026-12-29）只完成严格构建与离线验证，**尚无实机运行证据**；Webcam 点按、JINE 发送、密码编辑与实体键盘/输入法/系统剪贴板往返、本地化切换、四段变身口述、结局收集页均待玩家复测。
- 密码框内容仍明文播报；复制/剪切后明文会留在系统剪贴板直到被覆盖。没有新增撤销/重做或自动清空剪贴板。
- 只有读屏后端接受请求的记录，没有真人听感、语速或打断验收；也没有验证 NVDA 以外的读屏器。
- 尚未迁移到事件驱动、无轮询架构（仍有逐帧输入读取、约 0.2 秒界面扫描与 3 秒重试）。
- 「通关」证据只到坏结局 `Crossing the line`（来自更早构建）；没有通关 30 天好结局或全收集。
- 房租邮件长正文不可逐条浏览；任务管理器四项只有名称（数值看 F2）；自由输入控件未新增专用编辑适配，3D JINE / 其他小游戏未完整验收。
- 测试探针只在环境变量 `WINDOSE_READER_AUTO` 指向本地目录时启用，普通启动不创建日志，不是普通用户功能。
- 本版没有读屏后端切换、数字键代选或自动存档功能。
- `work/windose-reader/README.md` 中指向 `../../docs/modules/...` 的链接属于原项目文档，本仓库未包含该目录，点击会失效；其余命令与操作说明照常可用。

---

## 构建

在项目根目录用 PowerShell 7 执行：

```powershell
pwsh -NoProfile -File .\work\windose-reader\Build.ps1
```

`Build.ps1` 会检查 `prism.dll` 与 6 个对话框注入目标，调用 .NET Framework 4.0 x64 `csc.exe`（`/optimize+`，Release 优化构建）编译 `WindoseReader.dll`、`ReaderTests.exe`、`Preview.exe`，先跑断言，再由 `Preview.exe` 做离线引用检查并生成 `out\ngo-prism\Assembly-CSharp.dll.preview` 与 `build.json`。**不会安装或启动游戏，也不会改动游戏目录。**

### 目录结构

```text
.
├─ README.md                    项目说明（本文件）
├─ LICENSE                      0BSD 许可全文
├─ THIRD-PARTY-NOTICES.md       Prism（MPL-2.0）、Mono.Cecil（MIT）与游戏权利声明
├─ licenses/                    上游 Prism LICENSE / NOTICE / LICENSES 与 Cecil MIT 原文
├─ SOURCE_PACKAGE.md            快照说明、文件清单与重建步骤
├─ games/windose/02-decide/plan.json   Build.ps1 核对 6 个对话框注入目标
└─ work/windose-reader/
   ├─ .gitignore                仓库忽略项
   ├─ README.md                 玩家操作说明与验证命令
   ├─ HANDOFF.md                交付状态、文件职责与验证边界
   ├─ Build.ps1                 严格构建入口
   ├─ Deploy.ps1                预检、备份、安装、验证与回滚
   ├─ Target.ps1                目标路径与项目常量
   ├─ Prism.cs                  prism.dll 的进程内读屏后端绑定
   ├─ Loc.cs                    模组自有提示的本地化资源表
   ├─ Reader.cs                 富文本清理、摘要、去重与字幕缓冲
   ├─ Speech.cs                 就绪提示、朗读、回顾与状态输出
   ├─ Focus.cs                  焦点记忆、导航步进与 Shift+R 回顾
   ├─ GameUI.cs                 游戏控件与窗口反射适配
   ├─ Navigator.cs              游戏内输入与焦点导航
   ├─ TextEditing.cs            密码框编辑反馈与剪贴板恢复状态机
   ├─ TransformationDescription.cs  开播前变身四段口述状态机
   ├─ Automation.cs             环境变量门控的测试探针
   ├─ ReaderTests.cs            自包含严格断言与 Prism 初始化检查
   ├─ Preview.cs                离线 Cecil 引用检查与补丁生成
   ├─ Map.cs                    辅助只读元数据工具（非必需）
   └─ tools/CodeMap/            辅助只读代码地图工具（非必需）
```

### 模组做了什么

- **读屏后端**：`Prism.cs` 在进程内绑定 `prism.dll`，按 NVDA → 其他读屏候选初始化，只使用读屏后端。
- **本地化**：`Loc.cs` 集中 zh-CN / en-US 各 190 键，读取游戏 `Settings.CurrentLanguage`；游戏原文不复制。
- **纯策略**：`Reader.cs` 负责富文本清理、去重、摘要、印章语义名、JINE 行格式、密码框状态与直播字幕缓冲。
- **焦点与导航**：`Focus.cs` 按控件实例记忆每页焦点；`Navigator.cs` 只读控件并调用真实按钮/事件，文字输入时把按键交给原生 `TMP_InputField`。
- **编辑反馈**：`TextEditing.cs` 保存上一帧文本/选区/剪贴板，为光标、选区、全选、复制、剪切、粘贴与输入/删除生成中英文提示，并恢复被 TMP Password 分支清空的剪贴板。
- **反射适配**：`GameUI.cs` 适配 Webcam（仅 `AmeHead._button` 读「摸摸糖糖」）、JINE（`_submit` 读「发送消息」）、题材、登录、通知、奖励、结局屏、结局收集与 `BankAnimation` 状态。
- **口述状态机**：`TransformationDescription.cs` 按真实秒数、亮/暗变体与复位管理一次投递。
- **构建与验证**：`Build.ps1` 调 `csc`、`ReaderTests`、`Preview`；`Deploy.ps1` 负责备份、安装、回滚与运行状态核对。

### 几条踩过的坑（改之前请先读）

- **JINE 2D 的 `JineCell2D` / `JineCell` 不是 Selectable**，通用扫描看不到，需要专用面板；印章 `Button2D` 只有 Sprite，按固定顺序映射语义名。
- **`ActionButton` 的 `onClick.Invoke` 不触发动作**，检测到 `ActionButton` 且 `actionStatus=Executable` 时要调用公开的 `OnCommand()`。
- **`NotificationManager` 不在窗口树里**，且通知按钮走 `PointerDown`；要把活动通知追加为条目并调用其公开的 `clickedAction`。
- **`ChipGetCover` 是独立覆盖层**，`isChipGetting=True` 会挡住时间推进；`EndingBlue(Clone)` 也不是 Window，都要单独建面板。
- **TMP 密码框的 Ctrl+C / Ctrl+X 会把系统剪贴板写空**（`InputType.Password` 分支），要在下一帧从上一选区恢复 `GUIUtility.systemCopyBuffer`，空选区则保留旧剪贴板。
- **Webcam 的 `AmeHead._button` 与 JINE 的 `_submit` 是两个不同对象/动作**：前者调 `Nade()` 并递增 `NadeCount`，后者调 `sendMessage(_inputField.text)`；不要合并命名。新增编辑反馈用到 `UnityEngine.IMGUIModule`，`Preview.exe` 已解析该引用。
- **不要直接替换游戏 DLL 或存档**；`Deploy.ps1` 负责备份与回滚，`Target.ps1` 固定项目路径。

---

## 如何复现分析

准备自己合法取得的对应游戏版本，把本仓库作为 `windose-a11y` 项目根，按[安装](#安装仅限正版玩家)一节的前提放好游戏与 `prism.dll`，然后执行 `Build.ps1` 即可复现构建。

构建自带离线验证（不需要 Node.js，也不联网）：

- `Build.ps1` 会运行 `ReaderTests.exe`（162 项断言、Prism 初始化/重开检查）与 `Preview.exe`（231 个成员引用、18 个预期指令变化）。
- 本地化静态审计：zh-CN / en-US 各 190 键、键集一致，169 个固定 `Loc.T` 调用键均可命中。
- 通过只说明离线断言与引用检查符合预期，**不能证明玩家实际听到了什么**。

---

## 合规说明

**《主播女孩重度依赖》的游戏程序、美术、音乐、文字与其他内容归相应权利人所有。**
本仓库的源码树与源码归档只包含模组自有源码、构建/部署脚本与文档，以及第三方许可原文；不含游戏程序集、反编译产物、二进制、日志、存档或个人配置。这个“源码树不含二进制”的边界不等于 Release 没有第三方组件：玩家整合包另含编译好的自有 `WindoseReader.dll`、未修改的第三方 `prism.dll` 和补丁工具依赖，并逐项声明许可。

- 从源码构建与部署会生成 `out/`、`backup/`、`reports/` 等本地文件；玩家整合包在你的游戏目录内只写 `WindoseReader.dll`、`prism.dll` 与由原件生成本机补丁的 `Assembly-CSharp.dll`，备份和状态在 `%LOCALAPPDATA%\WindoseReader\PlayerPackage`。不要把备份、游戏目录、本机生成的补丁、存档、截图或含对白的日志上传到仓库或问题附件。
- `prism.dll` 是第三方桥接件，按 **MPL-2.0** 分发；在玩家整合包中作为独立文件原样提供，本项目自有部分的 0BSD 不适用于它。来源、二进制哈希、附随的 `LICENSE`／`NOTICE` 与上游源码获取方式见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。`Mono.Cecil.dll`、`Mono.Cecil.Rocks.dll` 仅作为随包离线补丁工具的依赖，按 MIT 分发。
- **再次请求：请购买正版。**
- `SOURCE_PACKAGE.md` 与 `work/windose-reader/HANDOFF.md` 已按当前仓库状态同步（源码构建脚本不做哈希校验；包内 `SHA256SUMS.txt` 仅用于玩家核对 Release 解压件）；授权与使用条件以本 README、[LICENSE](LICENSE) 与[第三方声明](THIRD-PARTY-NOTICES.md)为准。

---

## 许可

本项目自有部分（自有源码、文档与脚本）采用 **0BSD（Zero-Clause BSD）** 许可，全文见 [LICENSE](LICENSE)：可以为任何目的使用、复制、修改和分发，无需署名，也无需保留版权声明。

以下内容**不在**本项目 0BSD 许可范围内，版权归各自权利人：

- 游戏原作内容与游戏程序集（本仓库不含）。
- Prism 及随包的 `prism.dll`（第三方桥接件，按 MPL-2.0 分发；其 NOTICE 所列组件保留各自许可）。
- Mono.Cecil（随玩家整合包作补丁工具依赖，按 MIT 分发）。
- 原始包中的第三方模板或参考材料（如有）。

### 发布包里的第三方组件

**源码树与源码归档**不含二进制。公开的**玩家整合包**（Release 资产 `WindoseReader_v2026.12.29_PlayerPackage.zip`）包含：

| 组件 | 发布形式 | 许可 |
|---|---|---|
| `payload/WindoseReader.dll`、`payload/Preview.exe` | 本项目代码编译的自有二进制 | 0BSD |
| `payload/prism.dll` | 原始归档提供的未修改第三方屏幕阅读器桥接件 | MPL-2.0；上游 NOTICE 另列随附组件 |
| `payload/Mono.Cecil.dll`、`payload/Mono.Cecil.Rocks.dll` | NuGet Mono.Cecil 0.11.6 原样依赖，仅供本机补丁工具使用 | MIT |

整合包**不含游戏程序集或预先制作的补丁**。安装器调用 `Preview.exe`，只在玩家本机从合法安装的原件生成暂时补丁、核验后写入并删除暂存件；游戏、Unity 运行时、NVDA 与 PowerShell 由玩家环境提供。第三方的完整许可原文、上游源码快照及来源限制见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。不要将历史 `v2026.12.29` 发布中“不含任何第三方二进制”的旧说明套用到 `v2026.12.29-integrated`。

### 一条容易记反的事

**使用 NVDA 朗读，不等于本仓库带有 NVDA 的 DLL 或语音库。** 文本通过 `prism.dll` 桥接交给读屏后端。

### 与第三方许可的关系

`prism.dll` 是独立的 MPL-2.0 文件，`Mono.Cecil.dll`／`Mono.Cecil.Rocks.dll` 是独立的 MIT 文件；本项目自有代码仍按 0BSD 提供。MPL-2.0 的源码提供要求、上游 NOTICE 对 `simdutf`、Moderncom、`concurrentqueue`、`fmt`、Highway、NVGT 等组件的许可说明，以及固定构建件的来源边界，均记录在 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) 与 `licenses/`。请不要将其他项目的二进制、分发条件或许可结论直接套用到本仓库。

### 我们不分发的东西

- 游戏本体、游戏程序集、反编译源码、剧本表、图片、配音和音乐文件。
- 源码树与源码归档中的第三方二进制（含 `prism.dll`）、Cecil、构建产物；玩家 Release 整合包按上表明确列出的第三方组件除外。
- 游戏程序集、本机生成的补丁、运行日志、截图、存档、凭据与个人配置；这些也绝不作为 Release 附件。
