# 图片资产与生图工具链

图标 + 事件宽幅配图 + 角色 UI **已全部完成**。生图工具链在 `tools/artgen/`。

## 工具文档

| 文件 | 用途 |
|---|---|
| `ICON_素材清单.md` | 图标全量 slug + 中文名 + 机制 + 风味文案（数据源） |
| `ICON_多会话操作指南.md` | 图标批次流程（预览→挑选→采用） |
| `CHARACTER_ASSETS_角色本体资源清单.md` | **★ 角色本体资源主文档**（约 9.5k tok，按章节取） |
| `characters.json` / `character.json` | 角色外观锚点（生立绘用） |
| `gen_icons.py` | 图标生图脚本（`--preview` / `--accept`） |
| `gen_select_and_marker.py` | 选人框图 + 地图标记（`--candidates N` / `--accept`） |
| `_regen_f2_wide.py` | 宽幅事件图重画脚本（3440×1616） |

## 提示词策略（用户明确要求）

- **锚点按需挑 2~3 个，不要全量堆** —— 全量同步会丧失创造性（用户否过）。
- 怀表**不出镜**（用户："看着太怪"）。
- 选人框图定稿方向：**正常姿势 + 自然微笑**，俏皮感靠眼神传达，不靠夸张肢体。

## 事件宽幅图工作流（2026-12-09 实测有效）

1. 提示词在 `prompts/F.json`（构图锚定：露弥娅在画面左 1/3，其余元素在右）。
2. `python _regen_f2_wide.py <slug> --candidates N` → 出图到
   `art/preview/F2/<slug>_v1..N.png`（API 返回 3456×1611/1616，中心裁到 3440×1616）。
3. 用户挑选后直接覆盖 `MyCharacter/images/events/<slug>.png`，删同目录 `.import`。
4. `dotnet publish`（**游戏必须关闭**）。

## 选人框图工作流

```powershell
cd D:\STS2Mods\MyCharacter\tools\artgen
# 出候选
python gen_select_and_marker.py --candidates 3
# 挑选后采纳（生成 locked 版 + 预览图）
python gen_select_and_marker.py --accept "art\preview\select_marker\sel_X.png" "art\preview\select_marker\marker_v1.png"
# 清 .import 后 publish
Get-ChildItem D:\STS2Mods\MyCharacter\MyCharacter\images\charui -Filter *.import | Remove-Item -Force
cd D:\STS2Mods\MyCharacter; dotnet publish .\MyCharacter.csproj -c Release
```

## API 与约束

**中转 API**：endpoint `https://guanglianai.pro/v1`（旧文档写的 `api.starryapi.com` 已弃用），
key 走环境变量 `RELAY_API_KEY`（**绝不写进文件**）。
生图请求尺寸必须是 **16 的倍数**、宽高比 1:3~3:1、最长边 ≤3840。

**Python**：`D:\软件\dsh-data\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe`
（运行前设 `$env:PYTHONIOENCODING='utf-8'`）

## 当前图片总量

```
card_portraits 226   relics 45    powers 56
potions 10           events 5(宽幅)   charui 6
```

> `charui` 只有 6 张是**正常的**（资源图标改用代码自绘，不再走图片）。
