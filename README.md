<h1 align="center">灵隙侦探：露弥娅 | Lumia, the Spirit Detective</h1>

<p align="center">
  <img src="MyCharacter/images/card_portraits/big/ancient_edict.png" alt="露弥娅 - 百灵听令先古卡面" width="320">
</p>

<p align="center">
  <strong>人间查案，灵界问鬼。</strong><br>
  《Slay the Spire 2》自定义角色 Mod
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
> 非官方粉丝作品，与 Mega Crit 无关。仅适用于 `public-beta` 测试分支（实测 v0.115.0），必须安装最新版 [BaseLib](https://github.com/Alchyr/BaseLib-StS2)（by Alchyr）。

露弥娅是往返人间与灵界的少女侦探。她带着一只双面怀表和一群热心过头的幽灵助手，专接别人不敢碰的怪谈委托。听说尖塔里藏着从未结案的真相后，她带上怀表和笔记本，顺着委托留下的地址出发了。

## 为什么玩露弥娅

- **两套资源，两条路线**：线索支付【推演】，灵能支付【灵术】；明察偏进攻，降灵偏灵障/灵祟。
- **每回合都有取舍**：先攒线索进明察，还是先降灵拿灵障/灵祟？
- **完整角色内容**：92 张可打出卡牌 + 6 个 Token 选项、14 件遗物、5 个事件、4 种药水。
- **全套自定义美术**：卡图、立绘、动画；多人催促气泡与先古者对白已适配。

## 核心机制

| 机制 | 说明 |
| --- | --- |
| **线索 / 推演** | 用线索支付卡牌上的【推演 X】；线索到 8 点自动进入【明察】 |
| **明察** | 花 4 线索换 1 能量；本回合攻击无视格挡和虚弱。每回合一次 |
| **降灵 / 灵术** | 灵能支付【灵术 X】；3 点可打《降灵敕令》进入【降灵】，灵术的灵障/灵祟获得量 ×1.5 |
| **先古卡** | 《百灵听令》《翻案》与古老牙齿 / 尘土之书遗物联动 |

## 内容一览

| 类别 | 数量 | 说明 |
| --- | --- | --- |
| 卡牌 | **92 张可打出 + 6 个 Token 选项** | 90 张常规牌、2 张先古替换牌（百灵听令 / 翻案）与 6 个选择用 Token，共 98 个可本地化模型；全部配备自定义卡图 |
| 遗物 | **14 件** | 含初始遗物「双面怀表」 |
| 事件 | **5 个** | 委托、无头骑士假案等原创事件 |
| 药水 | **4 种** | 真相灵药等原创药水 |
| 联机 | 已适配 | 多人催促气泡与先古者对白 |

## 截图预览

| 角色选择 | 战斗画面 |
| --- | --- |
| ![角色选择](assets/02_character_select.jpg) | ![战斗](assets/03_battle.jpg) |
| **卡牌图鉴** | **事件委托** |
| ![卡牌图鉴](assets/04_card_library.jpg) | ![事件](assets/05_event.jpg) |

## 安装

1. **切分支**：Steam 库右键《Slay the Spire 2》→ 属性 → 测试版 → 选择 `public-beta`
2. **订阅**：[创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3856047939) 订阅本 Mod 与最新版 BaseLib
3. **手动安装**（可选）：从 [Release](https://github.com/xiaoxiaolvxing/Lumia-MyCharacter/releases/latest) 下载 `MyCharacter_v1.2.0.zip`，解压到游戏目录 `mods/MyCharacter/`（压缩包内为 `.dll`、`.pck`、`.json` 三个文件）
4. **卸载**：先结束或放弃使用本 Mod 的存档，再移除文件夹

> [!WARNING]
> GitHub 的 **Download ZIP 是源码，不是可直接安装的 Mod 包**。手动安装请使用 Release 页的压缩包。

## 说明

- 免费推演/灵术：免费推演计消耗；《紧急预案》的免费灵术计消耗；《翻案》与降灵生成牌的免费灵术不计消耗
- 临时力量 / 敏捷会在回合结束自动回收；旧版本战斗中滞留的数值不会被追溯扣除
- 游戏更新后若加载失败，先确认游戏分支与 BaseLib 版本均为最新
- 版本更新与完整改动见 [GitHub Releases](https://github.com/xiaoxiaolvxing/Lumia-MyCharacter/releases)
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

**Lumia, the Spirit Detective** — a character mod for Slay the Spire 2. A young detective who works between the mortal and spirit realms. With a double-faced pocket watch and a few overenthusiastic ghostly assistants, she takes the hauntings others refuse to touch. When a rumor says the Spire holds an unsolved truth, she packs her watch and notebook and follows the address on the commission.

### Why play Lumia

- **Two resources, two lines**: Clue pays for Predict, Spirit pays for Spiritcraft; Insight leans offense, Seance leans Barrier and Haunting.
- **A choice every turn**: build Clue for Insight, or enter Seance first for Barrier and Haunting?
- **Full character content**: 92 playable cards + 6 Token options, 14 relics, 5 events, and 4 potions.
- **Custom art throughout**: card art, portraits, and animation; multiplayer pings and Ancient banter are supported.

### Core mechanics

| Mechanic | Description |
| --- | --- |
| **Clue / Predict** | Spend Clue to pay card costs of Predict X; at 8 Clue, enter Insight automatically |
| **Insight** | Spend 4 Clue for 1 Energy; this turn your attacks ignore Block and Weak. Once per turn |
| **Seance / Spiritcraft** | Spend Spirit to pay Spiritcraft X; at 3 Spirit, play Summoning Edict to enter Seance, where Spiritcraft Barrier and Haunting gains are ×1.5 |
| **Ancient cards** | Ancient Edict and Reopen the Case synergize with Ancient Tooth and Dusty Tome |

### Content

- **92 playable cards + 6 choice Tokens** (98 localizable models total), **14 relics**, **5 events**, **4 potions**, all with custom art
- **Requires**: the `public-beta` branch (tested on v0.115.0) and the latest [BaseLib](https://github.com/Alchyr/BaseLib-StS2) by Alchyr
- **Install**: subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3856047939), or grab the zip from [Releases](https://github.com/xiaoxiaolvxing/Lumia-MyCharacter/releases/latest) and extract it into `mods/MyCharacter/` (the zip contains the `.dll`, `.pck`, and `.json` files; the Download ZIP button on the repo gives you source code, not the mod)
- **Notes**: free Predict counts as spent; Contingency Plan's free Spiritcraft counts too, while Reopen the Case and Seance-generated free Spiritcraft do not. See [Releases](https://github.com/xiaoxiaolvxing/Lumia-MyCharacter/releases) for full changes.
- Unofficial fan work, not affiliated with Mega Crit. Art, writing and code were AI-assisted.
