# WindoseReader third-party notices

Last updated: 2026-12-29. This file is part of the source tree and is also copied into the public player package.

## Scope and project license

The project's own source code, documentation, scripts, `WindoseReader.dll`, and the `Preview.exe` patcher are licensed under **0BSD**; see [LICENSE](LICENSE). That license does **not** apply to Prism, Mono.Cecil, the game, or any other third-party material.

The source tree does not commit binaries. The public player package attached to the integrated `v2026.12.29-integrated` Release includes the following separately identified components. It does **not** include the game assembly, game assets, decompiled game source, saves, NVDA, or a speech engine.

| Component | Version / provenance | Bytes | SHA-256 | License |
|---|---|---:|---|---|
| Prism — `payload/prism.dll` | Native screen-reader bridge supplied unchanged in the original workspace archive; upstream project identified as [ethindp/prism](https://github.com/ethindp/prism), [baseline `b6a9543`](https://github.com/ethindp/prism/tree/b6a9543ac71f46c1cd2a5b6498c0e7fbbd0a9ec1) (`VERSION` = `1.0.0-rc1`) | 1,303,552 | `6D6675346D69670EE96320937248FC4E3845632E4C1A01374DC93BC49BDFA2B3` | **MPL-2.0** for Prism; its NOTICE lists additional components and licenses |
| Mono.Cecil — `payload/Mono.Cecil.dll` | NuGet `Mono.Cecil` 0.11.6; used by the local patcher | 363,008 | `C41BDB9FFD3C5F6E17D2382C1012D73703E035E3F1100245FDD4E08C8DC6EB5B` | **MIT**, Copyright (c) 2008–2015 Jb Evain; 2008–2011 Novell, Inc. |
| Mono.Cecil.Rocks — `payload/Mono.Cecil.Rocks.dll` | Same Cecil 0.11.6 distribution; used by the local patcher | 29,696 | `842E09959084EDA733AAB1A5354D7AF79E29594F4D8B91C8792103E5C755ED9B` | **MIT**, same notice |

Project-owned binaries in that package: `WindoseReader.dll` (81,408 bytes, SHA-256 `80BC1660C029C719A51F35CA26E07BB76B42F99ECEA49444B98AD1801F3CD15B`) and `Preview.exe` (24,576 bytes, SHA-256 `D3352466DB68FCD447B802A5DCD7462BDE95E36E174B51BED21C6ABA5F20B837`), both 0BSD.

## Prism — MPL-2.0

`prism.dll` is a separate, unmodified third-party native library loaded by `WindoseReader.dll`. It is not covered by this project's 0BSD license. The upstream project is [ethindp/prism](https://github.com/ethindp/prism); its root `LICENSE` and SPDX identifiers identify the Covered Software as Mozilla Public License 2.0. The full text is in [licenses/Prism/LICENSE](licenses/Prism/LICENSE), with the upstream [NOTICE](licenses/Prism/NOTICE) and license texts under `licenses/Prism/LICENSES/`.

**Source availability.** The unmodified upstream source snapshot at commit `b6a9543ac71f46c1cd2a5b6498c0e7fbbd0a9ec1` (`VERSION` = `1.0.0-rc1`) is available from [the upstream repository](https://github.com/ethindp/prism/tree/b6a9543ac71f46c1cd2a5b6498c0e7fbbd0a9ec1) and is attached to the integrated public Release as `prism-1.0.0-rc1_upstream-source_b6a9543.tar.gz` (SHA-256 `9C623F2BFDD877B23DDC28541C9C5668AB5B3D5119C15F5E8CD92B8C633958D3`). The upstream baseline was identified from the original archive's exports, bundled version metadata, and the build date immediately following the `1.0.0-rc1` version declaration.

**Provenance limitation, stated plainly.** The project received `prism.dll` in the original workspace archive and the project owner authorized bundling the corresponding third-party component. This release does not claim it was byte-identical to an official upstream release: its SHA-256 differs from the `prism.dll` entries in the official `v1.0.0-rc1` Windows archive. It has not been rebuilt or modified by this project. The attached upstream snapshot is the identified version baseline needed to locate the source; it is not a claim that a private build script or any local patches were recovered. Anyone redistributing a modified Prism build must also make the applicable Source Code Form of those modifications available under MPL-2.0.

**Included upstream components.** Prism's `NOTICE` lists software incorporated by Prism, including `simdutf` (Apache-2.0), Moderncom (MIT), `concurrentqueue` (elected BSD-2-Clause), `{fmt}` (MIT), Google Highway (Apache-2.0 / BSD-3-Clause; some CC0 material), and NVGT-derived utilities (zlib-style). It also records NVDA Controller Client RPC interface definitions that Prism relicensed under MPL-2.0 with permission and retains the original LGPL-2.1 text for attribution. Some listed projects (for example Android Djinni or optional GDExtension dependencies) may not be present in the Windows runtime binary. The upstream `NOTICE`, `AUTHORS.md`, and all supplied license texts are reproduced unmodified under `licenses/Prism/`; those files, not this summary, control. NVDA itself is not bundled or licensed by this project.

## Mono.Cecil — MIT

`Mono.Cecil.dll` and `Mono.Cecil.Rocks.dll` are the unmodified version 0.11.6 package assemblies used only by the local patcher `Preview.exe` to generate a modified copy of the user's own game assembly. NuGet declares the package under the MIT license. The full notice is in [licenses/Mono.Cecil-LICENSE.txt](licenses/Mono.Cecil-LICENSE.txt):

> Copyright (c) 2008 - 2015 Jb Evain  
> Copyright (c) 2008 - 2011 Novell, Inc.

Permission is granted under the MIT terms reproduced in that file; the software is provided without warranty.

## Game and runtime rights

《主播女孩重度依赖》NEEDY GIRL OVERDOSE is © its respective rights holders (developed by WSS playground and xemono; published by WSS playground and Alliance Arts). Nothing here grants a license to the game or its assets. The public package does not contain `Assembly-CSharp.dll` or a pre-patched copy. During installation on a user's own legally installed game, `Preview.exe` reads that original file, produces a temporary `.preview` locally, validates its expected SHA-256, and removes the temporary file afterward. Game updates or unsupported copies are rejected. Users must obtain the game legitimately; do not redistribute game files, saves, dialogue logs, or the locally generated patch.

Windows/.NET Framework is supplied by the operating system, and NVDA is installed separately by the user. Neither is included in the package.
