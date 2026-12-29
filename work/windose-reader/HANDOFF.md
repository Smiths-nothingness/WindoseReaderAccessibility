# WindoseReader 交接说明

更新：2026-12-29（Asia/Shanghai）；对象：Steam Windows《NEEDY GIRL OVERDOSE》读屏模组。非正式发行版。

## 1. 交付状态

- 最新严格构建（2026-12-29，Webcam/JINE 命名与密码编辑修订）：**162 项 `ReaderTests` 通过、231 个成员引用可解析、Prism 初始化 NVDA、18 个方法指令数变化符合预期**；构建不改动原主程序集。
- 公开玩家包 `v2026.12.29-player.1`（`Release v2026.12.29-integrated`）：从公开源码在干净原件副本上重建，`WindoseReader.dll` SHA-256 `80BC1660C029C719A51F35CA26E07BB76B42F99ECEA49444B98AD1801F3CD15B`，`Preview.exe` 生成 `9372D7A4232D7F40FE67C256F8741DD8322030B7523D77219E780EF93E194BC8`。从最终 ZIP 解压到隔离目录，用假游戏目录与临时 `LOCALAPPDATA` 实测两轮安装→卸载，并验证重复安装零写入；每次安装都从原件生成并校验后删除暂存 `.preview`，卸载恢复原件 `2AEAD7CAF7AA003F7C3FE68988FC7BEFD989B29E1BA74F65305BCBE65456901D` 并移除两库。**这是离线构建/文件级隔离验证，未启动游戏本体，不是实机朗读证据。**
- 构建产物 `WindoseReader.dll`（81,408 字节）；`Deploy.ps1 -Action Verify` 通过。**此最新构建尚未启动游戏或做人耳/实体键盘/剪贴板实测。** 更早几版只完成构建/安装验证，同样未实机；其中两个更早版本已有玩家使用。12-29 只改输入/交流映射与编辑提示，未改游戏状态或存档。
- `vendor/prism.dll` 为第三方桥接件，已确认上游为 [ethindp/prism](https://github.com/ethindp/prism)、本体按 **MPL-2.0** 分发；许可原文、NOTICE、上游源码获取方式与固定构建件的来源边界见根目录 [THIRD-PARTY-NOTICES.md](../../THIRD-PARTY-NOTICES.md)。它不在源码树/源码归档中，但未修改的二进制随公开玩家 Release 整合包分发；不再写“许可未明”或“Release 不含第三方二进制”。
- **上一构建的历史实机记录**：经模组自己的 Navigator/角色焦点与 Prism/NVDA 真实操作，从原始 Day1 存档玩到正式坏结局 **Ending_Jine / Crossing the line / GAME OVER**；模组自身读出结局屏、Staffroll、致谢，并操作“继续”。这是文本后端证据，不是人耳听感，也不等于 30 天好结局或全成就；不能当作最新构建的实机结果。

## 2. 包内文件（仅自有源码）

| 文件 | 职责 |
|---|---|
| `Prism.cs` | 进程内绑定 `prism.dll`，按 NVDA→其他读屏候选初始化，只使用读屏后端，不请求 SAPI/OneCore。 |
| `Loc.cs` | 模组自有提示的唯一资源表：zh-CN／en-US 各 190 键，读取游戏 `CurrentLanguage`；游戏原文不复制。 |
| `Reader.cs` | 纯策略：清理富文本，去重消息/提示/选项；选项与提示只返回正文；推文、状态、直播摘要、印章语义名、JINE 行格式与密码框状态、直播 CaptionBuffer。 |
| `Speech.cs` | Ready 启动与简短就绪提示、朗读/回顾路径、固定格式状态输出、可选测试事件旁路；不保存游戏正文到正式状态文件。 |
| `Focus.cs` | 按控件实例身份记忆每页焦点、导航步进、快捷方式名称、Shift+R 内存回顾；当前项和回顾只输出名称/文本，不附位置或总数。 |
| `GameUI.cs` | 反射适配游戏控件与窗口：JINE/JINE2D、主题、登录、通知、奖励、EndingScreen、`EndingOmake` 结局收集、`BankAnimation` 状态探针；Webcam 只暴露 `AmeHead._button`→“摸摸糖糖”。 |
| `Navigator.cs` | 游戏内 `DontDestroyOnLoad` 输入/焦点导航；只读控件并调用真实 Button/事件；文字输入时让原生 TMP 处理按键，并桥接编辑态反馈/剪贴板恢复。 |
| `TransformationDescription.cs` | `BankAnimation` 四段口述的纯状态机；按真实秒数、亮/暗变体、复位管理一次投递。 |
| `TextEditing.cs` | 纯状态反馈器：保存上一帧文本/选区/剪贴板，为光标、选择、全选、复制、剪切、粘贴与实际输入生成中英文提示；供 `Navigator` 恢复被 TMP Password 分支清空的剪贴板。 |
| `Automation.cs` | 仅当环境变量 `WINDOSE_READER_AUTO` 指向本地目录时启用的测试探针；普通启动不创建日志。 |
| `ReaderTests.cs` | 自包含严格断言与 Prism 初始化/重开检查。 |
| `Preview.cs` | 离线 Cecil 引用检查并生成 `out\ngo-prism\Assembly-CSharp.dll.preview`；不直接写游戏目录。 |
| `Map.cs` | 辅助只读元数据地图工具，不编入主 DLL；非游玩必需。 |
| `Build.ps1` | 调用 Windows .NET Framework csc、ReaderTests、Preview 的严格构建入口。 |
| `Target.ps1` / `Deploy.ps1` | 目标路径固定、回滚/安装/Verify 安全流程。 |
| `README.md` | 用户操作说明与验证命令。 |

本源码包**有意不包含**：反编译的游戏源码/地图数据与游戏 DLL、`vendor/prism.dll`、构建产物、服务器/QQ 桥凭据、聊天日志、游戏存档、测试探针日志。许可原文与第三方声明是文本，位于根目录 `THIRD-PARTY-NOTICES.md` 和 `licenses/`。源码包不能作为完整游戏或独立可运行安装包；另发的公开玩家 Release 整合包含有编译产物、`prism.dll` 与补丁工具依赖，仍不含游戏程序集。

## 3. 构建与部署前提

1. 源码必须放回可用的 `windose-a11y` 工作树：`work\windose-reader\`，并保留 `games\windose\02-decide\plan.json`（构建用于核对6个对话框注入目标名称）。
2. 本机 Steam 原版安装；`Target.ps1` 默认 `D:\Steam\steamapps\common\NEEDY GIRL OVERDOSE`，可用 `WINDOSE_GAME_DIR` 覆盖。
3. Windows .NET Framework 4.0 x64 `csc.exe`、PowerShell 7、NuGet Mono.Cecil 0.11.6（默认 `%USERPROFILE%\.nuget\packages\mono.cecil\0.11.6\lib\net40`）。
4. `vendor\prism.dll`：已确认上游与 **MPL-2.0**，公开玩家整合包可在许可声明与许可原文随附的前提下分发该未修改固定件；没有它不能编译/运行实际发声。源码构建者可原样取整合包 `payload\prism.dll` 或从上游取得。详细归属、源码可用性与来源限制见根目录 `THIRD-PARTY-NOTICES.md`，不要再将状态写为“许可未明”或“未证明可再分发”。
5. 游戏内相关 Unity 模块与本机原版 `Assembly-CSharp.dll` 需为匹配版本。

在项目根 `windose-a11y` 用 PowerShell 7：

```powershell
$p = '.\work\windose-reader'
& "$p\Deploy.ps1" -Action Rollback   # 仅有旧安装时；必须先正常关闭游戏
pwsh -NoProfile -File "$p\Build.ps1"
& "$p\Deploy.ps1" -Action Install
& "$p\Deploy.ps1" -Action Verify
```

`Build.ps1` 写出 `out\ngo-prism\WindoseReader.dll`、`Assembly-CSharp.dll.preview`、`build.json` 等。`Preview.exe` 检查游戏运行库引用/注入形状；若改写运行时调用须确保裁剪后的 mscorlib/Unity 模块确实有该成员。不要直接替换游戏 DLL 或存档；`Deploy.ps1` 负责备份、安装、回滚与运行状态核对。

## 4. 最新版变化与既有能力

- **本地化里程碑（2026-12-28 18:42；12-29 增至各 190 键）**：`Loc.cs` 集中 zh-CN/en-US 词条，按游戏 `Settings.CurrentLanguage.Value` 选 EN→en-US、其他→zh-CN，资源表仅模组自有文本；游戏原文仍取 TMP/状态。`Reader.TweetLabel`/状态/直播/回顾/表单/通知/收集/口述/输入反馈均迁入。无 CJK 产品提示字面量残留；12-29 审计 zh/en 190/190、键集一致、169 个固定调用键均命中；待实机切换语言听测。
- **开播前变身口述**：19:19 仅改词句；`GameUI.BankPlaying` 反射只读活跃 `App_BankView._anim` 与裁剪运行库实际字段 `m_Length`/`m_NormalizedTime`；`TransformationDescription` 在 0／2.25／7.50／12.17 秒四段提交，亮暗 `_B` 分流、失焦/结束/重播复位，走 `Speech.Caption` 非打断队列。文案已明确称呼糖糖→超天酱并纠正动作/配色；MIMO Flash 的误读与采纳边界见 `docs/modules/audio-description-bank.md`；未实机听测。
- **12-29 最新：Webcam/JINE 按钮与密码框**：`GameUI.Window` 先识别 `App_Webcam`，只加入原生快捷键使用的 `AmeHead._button`（实际回调 `Nade()` 并递增 `NadeCount`），读“摸摸糖糖/ Pet Ame”；JINE/JINE2D 的 `_submit` 实际调用 `sendMessage(_inputField.text)`，是不同对象/动作，读“发送消息/ Send message”。此前源码已命名的印章、回复、ToBottom 保留。密码框继续由原生 `TMP_InputField` 处理真实按键；`TextEditFeedback`+`Navigator` 保存上一帧 text/anchor/focus/clipboard，逐帧播报输入/删除、光标位置、选区、全选、复制、剪切、粘贴。已核对 TMP 的 `InputType.Password` 分支会把 Ctrl+C/X 的剪贴板写为空串，现从上一选区恢复到 `GUIUtility.systemCopyBuffer`，空选区则保留旧剪贴板；粘贴仍由 TMP `Append(clipboard)` 执行。编辑中 F1 读完整键位。仍明文回显，复制/剪切会把文字留在系统剪贴板；未新增撤销/重做/自动清空，未做实体键盘、IME 或真实系统剪贴板往返实测。详见 `docs/modules/input-controls.md`。
- **最新版：结局收集**：`EndingOmake` 专用 `EndingCollection`/`ChooseZip`，列30项（第N号 可开启/已开启），Enter 原按钮；打开 `_open` 时读组号、张数、原生图片标题和继续。未改存档。见 `docs/modules/ending-collection.md`；未实机。
- **输入与题材页修订（2026-12-28 17:21，12-29 继续扩展）**：`GameUI.Window` 识别 `NetachipChooser`，按原生 `SelectableObjects` 顺序读取题材按钮；名称来自 `NetaChipAlpha.genre` 与 `label`，只列 `IsChoosable` 项；返回/开始沿用原按钮。纯策略 `Reader.TopicLabel` 合并可见类别与题材名（相同不重复）。密码框的进入/退出回读保留，编辑反馈见上条；未删任何旧功能，未做隐私屏蔽。
- **最新版：按新版 Framework 收敛播报（2026-12-28）**：`Focus.Describe` 仅返回当前项名称；`Reader.Add` 仅返回选项正文、`Reader.Dialog` 仅返回正文；`Navigator` 不再自动拼接 `ActionHint`、缺省不重复播 `Prompt` 以外长说明，`Speech.Ready` 简化为“读屏已就绪。按 F1 听操作说明。”。F1 帮助、F2/F3 主动查询、自动字幕、Prism 后端与游戏动作链未改。删除了 `ActionHint` 及 7 个旧辅助断言，替换为 7 个简洁输出断言，总检查数 99→98。只过静态/安装验证。详见项目内 `docs/modules/reader-voice.md`。

以下为此前构建累计、仍保留在最新版代码中的能力与根因修复：

- **JINE 2D/3D 专用面板**：历史 `JineCell2D/JineCell` 不是 Selectable，旧通用扫描看不到；现在只读浏览历史、发送者/表情/分隔文字。印章 `Button2D` 只有 Sprite，按游戏的固定印章顺序映射为中文语义名（OK、太棒了、难过、无所谓、对不起、我死了、永远爱你、就是说啊），实际发送走原按钮。回复选项用 `Button2D` 真实按钮，实际选择了“阿P？”“可以的”“沐浴球”。3D/自由输入仍未完整实机验收。
- **登录窗口**：旧扫描只剩关闭窗口；现在读密码框空/已输入、登录按钮禁用/可执行，回车激活原生 `TMP_InputField`；输入后游戏自己的值变更回调驱动按钮启用。测试用探针 `TEXT` 仅供脚本验证，不是正常输入路径；实体键盘/IME与 Esc 退出未真测。
- **ActionButton 行动**：睡眠选项 `Button + ActionButton` 的 `onClick.Invoke` 不触发动作；`Panel.Add` 检测到 `ActionButton` 且 `actionStatus=Executable` 时调用公开 `OnCommand()`。实际出现“这样做会导致错过晚上的直播，确定/取消”。
- **通知与时间推进**：`NotificationManager` 不在窗口树，且通知按钮走 PointerDown。`GameUI.Current` 将活动通知追加为“通知：…”条目并调用其公开 `clickedAction`。实际读到/点击“前往翌日”，也读新推文/未读消息通知；没有通知时点击无从谈起。
- **新素材奖励**：`ChipGetCover` 是独立覆盖层，`isChipGetting=True` 会挡 `TimePass`。新增 `Reward` 面板，只在实际领取界面活动时读“发现新素材！确定”，调用真实 `_next`；确认后 `isChipGetting=False` 才继续时间通知。
- **结束屏**：`EndingBlue(Clone)` 不是 Window。新增 `Ending` 面板，标题取 `EndingManager._summary`，提示 GAME OVER，逐项读当前激活的 TMP（感谢语/Staffroll/ENDING），真实根 Button 为“继续（进入结局收集）”。实际点击后进入下一场景异步加载。
- **探针**：环境变量门控；`SNAP/TREE` 导出面板与 MainPanel 树，诊断含 `EventManager.nowEnding/executingAction/midokumushi/isEventing/isChipGetting` 等只读值，`TEXT` 是测试专用输入注入。不要将探针日志当正式发行数据；若发布正式版建议移除或仅在内部构建保留。

## 5. 已验证 / 未验证（必须如实对外）

**上一构建已实际验证（Prism/NVDA 接受请求；不是最新朗读收敛版）**

- 启动到桌面、JINE 历史/印章/选项、首播 `▶SKIP` 与结算推文、F3 直播摘要与自动字幕多句、F2 状态。
- 真实操作到 `Ending_Jine`：`midokumushi=5, DayIndex=7, ending=Ending_Jine`；从 Day1 起同一实玩进度链，为修复分阶段重装；最终构建加载该链 Day7 存档完成并复验结局段。结局屏标题 `Crossing the line`、`GAME OVER`、Staffroll/致谢/继续已由模组自身朗读。
- 存档恢复：交付前游戏与监控已停止，原始 Day1/Settings 已从测试前备份恢复。

**未验证/已知缺口**

- 最新修订尚无实机运行证据；Webcam“摸摸糖糖”是否替换原“按钮1”并实际触发摸头、JINE“发送消息”是否与它区分、真实键盘的光标/选区/全选/复制/剪切/粘贴播报与系统剪贴板往返、IME 组合均待复测。此前未完成的本/中切换、四段口述时点音质、收集页30项与开箱标题也仍待复测。更早版本已有玩家深度游玩到 Day10，后续版本也观察到游戏继续运行并写入新进度，但未有新的逐项听感反馈。
- 尚未迁移新版 Framework 的其他架构约束：`Navigator.LateUpdate` 仍逐帧读输入/字幕并约每 0.2 秒扫描界面，Prism 失败仍有 3 秒重试；不是事件驱动、无轮询架构。只读记录在 `docs/modules/reader-voice.md`，不能声称全面合规。
- 只有后端接受，没有真人听感/语速/打断验收；没有验证其他读屏器。
- “通关”是坏结局 Crossing the line；没有通关30天好结局或全收集。`ChooseZip/BiosToLoad` 的专用适配已构建安装，但未实机复测。
- `webcam` 已改为专用“摸摸糖糖”映射但未实机；房租邮件长正文不可逐条浏览；任务管理器四项只有名称，数值靠 F2；JINE 自由输入控件本身未新增编辑专用适配、3D JINE/其他自由输入/小游戏未完整验收。
- `Automation` 的 `SNAP/TREE`也不应作为普通用户功能宣传；环境变量不存在时保持惰性。

## 6. 证据与后续入口

原始项目内有 `reports/runtime-e2e-ending-jine-20261228.md`、`reports/evidence-ending-jine-20261228/`（结局快照、accepted 语音日志、MainPanel树）。已外发的 `WindoseReader_AI-Test_20261228-r2` 与 `WindoseReader_Source_AI-Test_20261229` 是本次输入修订前的归档/源码，不含 `TextEditing.cs` 与 Webcam/JINE 最新修改；`Release v2026.12.29` 是旧的单独 `WindoseReader.dll` 与源码归档。当前公开的 `Release v2026.12.29-integrated` 提供玩家整合包、同步后的源码归档与 Prism 上游源码快照；整合包含 `prism.dll` 和离线补丁工具依赖，但不含游戏程序集，详见根目录 `THIRD-PARTY-NOTICES.md`。接手后先读 `docs/task-ledger.md` 与相关模块；下一步玩家实机复测 Webcam/JINE 与密码编辑，再回归本地化、口述、收集三模块，之后处理事件驱动迁移、邮件正文等。
