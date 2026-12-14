# Project Instructions

This project is a C# character mod generated from Alchyr's character template. Keep the template gameplay unchanged until the user asks to design or implement changes. For C# and game APIs, verify uncertain names and signatures against the installed game assemblies and BaseLib package. The project skill at `.agents/skills/sts2-character-mod/SKILL.md` contains the verified workflow.

## Verified Environment

- Game: Slay the Spire 2 `v0.114.0`, Steam build `26909018`
- Game directory: `D:/steam/steamapps/common/Slay the Spire 2`
- Godot: `4.5.1.stable.mono.official.f62fdbde1`
- Godot executable: `../Godot451/Godot_v4.5.1-stable_mono_win64/Godot_v4.5.1-stable_mono_win64.exe`
- .NET SDK: `9.0.321`
- Target framework: `net9.0`
- BaseLib: `3.4.9`, installed from Steam Workshop item `3737335127`
- Generated manifest: `MyCharacter.json`, with `BaseLib` minimum version `3.4.9`
- Minimum game version in the manifest: `0.114.0`, the game version used for this project's initial verification

## Build

Run commands from this directory. `NuGet.Config` provides the Godot SDK packages bundled with the matching Godot installation.

```powershell
dotnet restore .\MyCharacter.csproj
dotnet build .\MyCharacter.csproj
dotnet publish .\MyCharacter.csproj
```

Build copies the DLL and manifest to `D:/steam/steamapps/common/Slay the Spire 2/mods/MyCharacter`. Publish also exports `MyCharacter.pck` with the `BasicExport` preset.

The same-directory `MyCharacter.sln` is required for Godot's C# export integration. The game assembly references use MSBuild Copy Local so Godot's C# scanner can inspect template types during PCK export. The template's deployment target copies only the mod assembly, manifest, and symbols to the game Mods folder.

## Template Placeholders

For character Mod design and implementation, also follow the project skill at `.agents/skills/sts2-character-mod/SKILL.md`. It records API verification and build/deploy procedures for this project.

- `MyCharacter.json` uses `Author` as a temporary author name.
- `MyCharacter/localization/eng/characters.json` and `ancients.json` contain placeholder English text to satisfy the template localization analyzer. Replace it when the character concept is defined.
- The starter deck, Burning Blood, character assets, and model pools are template content. Do not treat them as the final design.

## 发布流程（Handoff：用户说"可以发布了"之后执行）

> 触发纪律：**只在用户明确说"可以发布 / 发布"之后**执行本节。平时只改代码、修 bug、做内容，不主动发布。
> 发布前提：用户要求的工作（修 bug / 做内容）已完成且用户确认。**编译成功 ≠ 实测通过**，游戏内验收由用户进行，汇报时不得把编译冒充实测。

### 1. 构建发布包

```bash
cd /d/STS2Mods/MyCharacter && dotnet publish ./MyCharacter.csproj -c Release
```

- 成功标志：输出含 `savepack [DONE]`。Godot 无头导出的退出码 `-1` 是噪音（瞬时怪癖，重跑即 0），以 `[DONE]` 为准。
- 产物自动写入游戏目录 `D:/Steam/steamapps/common/Slay the Spire 2/mods/MyCharacter/`（json + pck + dll）。
- 若用户要求改版本号，先更新 `MyCharacter.json` 的 `version` 字段再构建。

### 2. 同步工坊发布物

```bash
cp "/d/Steam/steamapps/common/Slay the Spire 2/mods/MyCharacter/MyCharacter.json" \
   "/d/Steam/steamapps/common/Slay the Spire 2/mods/MyCharacter/MyCharacter.pck" \
   "/d/Steam/steamapps/common/Slay the Spire 2/mods/MyCharacter/MyCharacter.dll" \
   /d/STS2Mods/MyCharacter/dist/workshop/MyCharacter/
```

- 更新 `dist/workshop/workshop_upload.vdf` 的 `changenote`（版本号 + 本次改动摘要）；`title` / `description` / `previewfile` 平时不动。
- `publishedfileid` 已锁定为 `3856047939`（物品已创建，勿删改此行）。
- 更新 GitHub Release zip：PowerShell `Compress-Archive -Path "dist\workshop\MyCharacter\*" -DestinationPath dist\MyCharacter_vX.Y.Z.zip`（先删旧 zip）。

### 3. 更新 GitHub 仓库与 Release

```bash
# 推送（仓库级已配置 http.proxy=http://127.0.0.1:7897；若代理未开，git push 会 502，让用户开 Clash 后重试）
git -C /d/STS2Mods/MyCharacter add -A && git -C /d/STS2Mods/MyCharacter commit -m "..." && git -C /d/STS2Mods/MyCharacter push

# Release（gh 便携版在 D:\gh\bin\gh.exe，走代理前缀；写 release notes 到 dist/release_notes_vX.Y.Z.md）
HTTPS_PROXY=http://127.0.0.1:7897 HTTP_PROXY=http://127.0.0.1:7897 \
  /d/gh/bin/gh.exe release create vX.Y.Z --repo xiaoxiaolvxing/Lumia-MyCharacter \
  --title "露弥娅（Lumia）- 灵隙侦探 vX.Y.Z" --notes-file "D:/STS2Mods/MyCharacter/dist/release_notes_vX.Y.Z.md" \
  "D:/STS2Mods/MyCharacter/dist/MyCharacter_vX.Y.Z.zip"
```

- gh 登录态已缓存（账号 `xiaoxiaolvxing`），无需重新 auth。
- 仓库 README.md 会随推送自动更新，无需单独处理。

### 4. 更新 Steam 创意工坊

```bash
cd /d/steamcmd && ./steamcmd.exe +login cxzqq10091 +workshop_build_item "D:\STS2Mods\MyCharacter\dist\workshop\workshop_upload.vdf" +quit
```

- 凭据已缓存（Steam 账号 `cxzqq10091`），正常无需输密码；若提示重新验证，让用户手动跑一次 `steamcmd.exe +login cxzqq10091 +quit` 完成登录即可。
- 成功标志：`Committing update...Success` 且 Exit Code 0。
- steamcmd 必须装在**纯 ASCII 路径**（`D:\steamcmd`）；用户目录含中文（`独自旅行`），Steam 工具不可用。
- 工坊封面/介绍由 vdf 管理（封面=先古卡面，双语 BBCode 文案）；详情页多图只能用户在网页编辑器手动挂，AI 无法代办。

### 5. 发布后汇报（必含）

- 工坊链接：https://steamcommunity.com/sharedfiles/filedetails/?id=3856047939
- Release 链接：https://github.com/xiaoxiaolvxing/Lumia-MyCharacter/releases
- 本次构建的 pck 体积与版本号、changenote 内容。
- 工作日志记入 `.workbuddy/memory/` 当日文件。

### 已知环境坑（勿误判为 Mod 问题）

- Harmony 补丁前缀方法必须返回 `void`/`bool`，返回 `Task` 会在游戏启动时报错且被 BaseLib 吞掉——只在 `godot.log` 留一条 `[ERROR]`，编译期完全无感知。
- 游戏日志：`C:\Users\独自旅行\AppData\Roaming\SlayTheSpire2\logs\godot.log`。
- 与本 Mod 无关的既有报错：DualRoleAdventure、VoiceModFramework 与 v0.115 的兼容错误、mcp_server manifest 报错。
- 环境默认代理（127.0.0.1:53792）对 github.com 返回 502，只允许 api.github.com；直连被重置。git 推送用仓库级代理 7897（用户 Clash），gh 命令用环境变量前缀指定 7897。
