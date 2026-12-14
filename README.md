<h1 align="center">灵隙侦探：露弥娅 | Lumia, the Spirit Detective</h1>

<p align="center">
  <img src="MyCharacter/images/card_portraits/big/ancient_edict.png" alt="露弥娅 - 百灵听令先古卡面" width="320">
</p>

<p align="center">
  <strong>《Slay the Spire 2》自定义角色 Mod —— 灵隙侦探露弥娅</strong><br>
  接案横跨人间与灵界的古灵精怪少女侦探，得知尖塔的存在后，迫不及待地前来探寻未知。
</p>

<p align="center">
  <a href="https://github.com/xiaoxiaolvxing/Lumia-MyCharacter/releases/latest">
    <img alt="下载" src="https://img.shields.io/badge/下载-最新Release-2ea44f?style=for-the-badge">
  </a>
  <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3856047939">
    <img alt="Steam 创意工坊" src="https://img.shields.io/badge/Steam-创意工坊-1b2838?style=for-the-badge">
  </a>
  <img alt="依赖 BaseLib" src="https://img.shields.io/badge/依赖-BaseLib-5865f2?style=for-the-badge">
  <img alt="游戏分支" src="https://img.shields.io/badge/分支-public--beta_v0.115.0-d29922?style=for-the-badge">
</p>

> [!IMPORTANT]
> **【低技术力制作】本人仅提供提示词与指令，剩下全靠 AI 神力。**
> 非官方粉丝作品，与 Mega Crit 无关。仅适用于 public-beta 测试分支（实测 v0.115.0），必须安装最新版 [BaseLib](https://github.com/Alchyr/BaseLib-StS2)（by Alchyr）。

## 内容一览

| 类别 | 数量 | 说明 |
| --- | --- | --- |
| 卡牌 | **98 张** | 含 2 张先古卡（百灵听令 / 翻案），全部配备自定义卡图 |
| 遗物 | **14 件** | 含初始遗物「双面怀表」 |
| 事件 | **5 个** | 委托、无头骑士假案等原创事件 |
| 药水 | **4 种** | 真相灵药等原创药水 |
| 联机 | 已适配 | 多人催促气泡与先古者对白 |

## 核心机制

| 机制 | 玩法 |
| --- | --- |
| **线索（推演）** | 战斗中累积线索，满足门槛触发卡牌的推演效果 |
| **明察** | 战斗内叠查明察次数，强化多项卡牌与能力 |
| **降灵 / 灵术** | 消耗灵能进入降灵姿态；灵术的灵障与灵祟获得量 ×1.5，《百鬼开路》×2（倍率只作用于灵障/灵祟获得量） |
| **先古卡** | 《百灵听令》《翻案》与古老牙齿 / 尘土之书遗物联动 |

## 截图预览

| 角色选择 | 战斗画面 |
| --- | --- |
| ![角色选择](assets/02_character_select.jpg) | ![战斗](assets/03_battle.jpg) |
| **卡牌图鉴** | **事件委托** |
| ![卡牌图鉴](assets/04_card_library.jpg) | ![事件](assets/05_event.jpg) |

## 安装

1. **切分支**：Steam 库右键《Slay the Spire 2》→ 属性 → 测试版 → 选择 `public-beta`
2. **订阅**：[创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3856047939) 订阅本 Mod 与最新版 BaseLib
3. **手动安装**（可选）：从 [Release](https://github.com/xiaoxiaolvxing/Lumia-MyCharacter/releases/latest) 下载 `MyCharacter_v1.0.0.zip`，解压后把 `MyCharacter` 文件夹放入游戏目录 `mods/`
4. **卸载**：先结束或放弃使用本 Mod 的存档，再移除文件夹

> [!WARNING]
> GitHub 的 **Download ZIP 是源码，不是可直接安装的 Mod 包**。手动安装请使用 Release 页的压缩包。

## 说明

- 临时力量 / 敏捷会在回合结束自动回收；旧版本战斗中滞留的数值不会被追溯扣除
- 游戏更新后若加载失败，先确认游戏分支与 BaseLib 版本均为最新
- 反馈问题请开 [Issue](https://github.com/xiaoxiaolvxing/Lumia-MyCharacter/issues)，附上游戏日志（`AppData/Roaming/SlayTheSpire2/logs/godot.log`）与相关卡牌、单人/多人信息

## 开发

C# (.NET 9) + Godot 4.5.1 Mono + BaseLib 框架：

```powershell
dotnet publish ./MyCharacter.csproj -c Release
```

产物（`MyCharacter.dll` / `MyCharacter.pck` / `MyCharacter.json`）会自动输出到游戏 `mods/` 目录。

## 致谢

- [BaseLib](https://github.com/Alchyr/BaseLib-StS2) by Alchyr —— 本角色赖以运行的模组框架
- Mega Crit —— 《Slay the Spire 2》
- 卡图、文案与代码由 AI 辅助生成

---

## English

**Lumia, the Spirit Detective** — a character mod for Slay the Spire 2. A quirky young detective who takes cases from both the mortal world and the spirit realm, rushing off to explore the Spire the moment she learns of it.

- **98 cards** (incl. 2 Ancient cards), **14 relics**, **5 events**, **4 potions**, all with custom art
- **Mechanics**: Clues (Deduction) / Insight / Seance & Spiritcraft (Barrier & Wisp gains ×1.5, ×2 with Baigui Kaiju) / Ancient card synergies
- **Requires**: the `public-beta` branch (tested on v0.115.0) and the latest [BaseLib](https://github.com/Alchyr/BaseLib-StS2) by Alchyr
- **Install**: subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3856047939), or grab the zip from [Releases](https://github.com/xiaoxiaolvxing/Lumia-MyCharacter/releases/latest) and extract into the game's `mods/` folder (the Download ZIP button gives you source code, not the mod)
- Unofficial fan work, not affiliated with Mega Crit. Art, writing and code were AI-assisted.
