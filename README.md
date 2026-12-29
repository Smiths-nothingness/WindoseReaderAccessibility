# WindoseReader 源码快照（2026-12-29）

**AI Message｜内部测试源码，请勿公开转载或上传。本仓库为私有仓库，仅供约定对象内部评审与协作。**

本仓库是 `windose-a11y/work/windose-reader` 在 2026-12-29 上午整理的自有源码完整快照。当前内容对应最新输入修订（2026-12-29 10:04，`Nornageste-mh` 提交）：修复 Webcam“按钮1”与 JINE 发送语义，并为密码输入框补全光标、选区、复制、剪切、粘贴反馈及原生剪贴板恢复。已安装 `WindoseReader.dll` 为 81,408 字节，SHA-256 `5BA414742E86CD00A72AE9908BC306BF804765DE4F251487C602B3836A4116CE`。

目录按 `windose-a11y` 项目根的相对位置摆放，可直接作为项目根使用；构建脚本依赖这些相对路径，请勿移动或重命名文件。本快照只做静态构建与安装验证，未启动新版做实机/听感验收。

## 目录索引

| 路径 | 说明 |
| --- | --- |
| `SOURCE_PACKAGE.md` | 当前快照的文件清单、职责、重建前提与验证基准 |
| `SHA256SUMS.txt` | 除自身及本首页外 23 个文件的 SHA-256 清单 |
| `work/windose-reader/` | 模组自有源码（含最新 `TextEditing.cs`）、构建/部署脚本、说明与 `.gitignore` |
| `work/windose-reader/tools/CodeMap/` | 辅助只读代码地图工具（非主 DLL 构建/运行必需） |
| `games/windose/02-decide/plan.json` | `Build.ps1` 核对对话框注入目标所需的构建输入 |

源码职责、构建前提、已验证与未验证边界详见 `work/windose-reader/HANDOFF.md`；玩家操作与维护命令见 `work/windose-reader/README.md`。

## 完整性核对

可在仓库根目录执行：

```bash
python -c "
import hashlib, pathlib
for line in pathlib.Path('SHA256SUMS.txt').read_text(encoding='utf-8-sig').splitlines():
    line = line.strip()
    if not line or line.startswith('AI Message'): continue
    h, rel = line.split(None, 1)
    p = pathlib.Path(rel.strip())
    assert hashlib.sha256(p.read_bytes()).hexdigest().upper() == h.upper(), rel
print('all files OK')
"
```

（`SHA256SUMS.txt` 使用 CRLF 行尾，因此 `sha256sum -c` 需要去除 `\r` 后校验。）

## 验证基准

- 严格离线构建：**162 项 `ReaderTests`、231 个成员引用、Prism/NVDA 初始化、18 个预期指令变化、原游戏程序集哈希未变**；安装后 `Verify` 通过。
- 静态本地化审计：中文/英文各 190 个唯一键、键集一致、源码固定调用无缺失；自有产品源码没有散落的非 ASCII 字面量。
- 本轮未启动游戏，未做真人听感、实体键盘逐键/输入法或真实系统剪贴板往返验收；不能把自动断言当成实机通过。

## 重建前提

1. 将本仓库作为 `windose-a11y` 项目根使用，源码位于 `work/windose-reader`。
2. 自备原版游戏匹配文件、Windows .NET Framework 4.0 x64、PowerShell 7、NuGet Mono.Cecil 0.11.6；游戏库还需包含 `UnityEngine.IMGUIModule.dll`。
3. 自备 `work/windose-reader/vendor/prism.dll`（因第三方再分发许可未明，**本仓库不包含任何二进制**）；`Target.ps1` 会校验固定 SHA-256。
4. 在项目根用 PowerShell 7 运行 `work/windose-reader/Build.ps1`，先确认测试通过，再按 `HANDOFF.md` 验证与使用 `Deploy.ps1`。

本快照不包含 `out/`、`backup/`、`vendor/`、`tmp/`、`decompiled/`、`code-map/`、游戏程序集或任何密钥/日志，无法单独得到可运行游戏。`work/windose-reader/README.md`、`HANDOFF.md` 中指向 `../../docs/modules/...` 的链接属于原作者本地项目文档，本仓库未包含该目录。
