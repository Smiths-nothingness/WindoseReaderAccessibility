# WindoseReader 源码快照（2026-12-29）

**AI Message｜内部测试源码，请勿公开转载或上传。本仓库为私有仓库，仅供约定对象内部评审与协作。**

本仓库是 `windose-a11y/work/windose-reader` 在 2026-12-29 上午整理的自有源码完整快照，对应 `AI-Test-20261228-r2` 读屏构建。目录按 `windose-a11y` 项目根的相对位置摆放，可直接作为项目根使用；构建脚本依赖这些相对路径，请勿移动或重命名包内文件。

## 目录索引

| 路径 | 说明 |
| --- | --- |
| `SOURCE_PACKAGE.md` | 原始包说明、文件清单、重建步骤与完整性基准 |
| `SHA256SUMS.txt` | 包内除自身外 22 个文件的 SHA-256 校验清单 |
| `work/windose-reader/` | 模组自有源码、构建/部署脚本、说明文档与 `.gitignore` |
| `work/windose-reader/tools/CodeMap/` | 辅助只读代码地图工具（非主 DLL 构建/运行必需） |
| `games/windose/02-decide/plan.json` | `Build.ps1` 核对对话框注入目标所需的构建输入 |

源码与脚本职责、构建前提、已验证与未验证边界，详见 `work/windose-reader/HANDOFF.md`；玩家操作与维护命令见 `work/windose-reader/README.md`。

## 完整性核对

本仓库保留的原始 22 个文件与原包逐字节一致。可在仓库根目录执行：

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

## 重建前提

1. 将本仓库作为 `windose-a11y` 项目根使用，源码位于 `work/windose-reader`。
2. 自备原版游戏匹配文件、Windows .NET Framework 4.0 x64、PowerShell 7、NuGet Mono.Cecil 0.11.6。
3. 自备 `work/windose-reader/vendor/prism.dll`（本包因第三方再分发许可未明，**不包含任何二进制**）；`Target.ps1` 会校验固定 SHA-256。
4. 在项目根用 PowerShell 7 运行 `Build.ps1`，先确认测试通过，再按 `HANDOFF.md` 验证与使用 `Deploy.ps1`。

本快照不包含 `out/`、`backup/`、`vendor/`、`tmp/`、`decompiled/`、`code-map/`、游戏程序集或任何密钥/日志，无法单独得到可运行游戏。`work/windose-reader/README.md` 中指向 `../../docs/modules/...` 的链接属于原项目文档，本快照未包含该目录。
