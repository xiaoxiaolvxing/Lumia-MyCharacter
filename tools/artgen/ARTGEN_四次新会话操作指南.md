# 露弥娅卡牌生图：四次新会话全量重生成指南

## 目标与范围

本指南按用户指定的提示词手册，重新生成 **全部 90 张职业卡牌图**。已有图不作为完成项：四次会话必须覆盖全部 #01–#90，并覆盖对应原图及工程目录中的大图/小图。不要重生成或改动遗物、药水、事件图片。

提示词唯一来源：

`C:\Users\独自旅行\Documents\Codex\2026-12-06\2-mod-c-2-mod-alchyr\outputs\01_露弥娅_75张卡牌生图提示词手册.md`

尽管文件名含“75张”，手册正文和工程清单实际覆盖 #01–#90，共 90 张。当前图像数量/文件存在性仅作基线，不得作为跳过依据。按顺序开四次新会话，每次只运行自己的批次；不能并发跑批。

## 提示词规则

1. 每张卡的正向提示词都包含手册的**通用画质底座**：
   `masterpiece, best quality, 2D game card illustration, strong storytelling composition, distinctive visual silhouette, no text, no watermark, no card frame,`
2. 每张卡都使用手册中对应编号的**单卡提示词原文**，不得使用现有 `cards.json` 的旧版提示词替代或自行概括。
3. 只有手册卡名标签明确标注 `[含人物]`，才将手册中的**露弥娅人物外观锚点**拼到该卡正向提示词。
4. `[纯静物]`、`[局部分镜]`、`[纯怪物]`、`[纯念灵]`、`[纯场景]` 及相似明确的非人物标签，正向提示词只能用“单卡提示词 + 通用画质底座”。不得拼人物锚点、角色参考图、`character.json` 的 anchor/style/composition/ref_instruction，也不得以其它措辞隐性加入露弥娅外观。
5. 对 `[含人物]` 卡，可在已验证 API 支持 edits 后附加角色参考图；提示词仍必须拼上手册人物锚点。参考图不得用于任何非 `[含人物]` 卡。若 edits 不可用，人物卡用文字提示词生成，不得静默换成未验证方案。
6. 手册的通用反向提示词只有在 API/脚本有明确独立 negative-prompt 参数时才能单独传入；不得把它混入正向提示词。

## 首次会话的前置工作

当前 artgen 流程不符合上述规则：它会将全局角色构图/风格/锚点放入所有卡提示词，且角色参考图存在时会给所有卡走参考图；当前 `cards.json` 里多条提示词也不是手册原文。因此**会话一必须先修好生图流程，再生成第一批**。会话二至四只确认规则仍有效，不重复改流程。

会话一必须：

1. 读取 `D:\STS2Mods\MyCharacter\HANDOFF.md`、本指南、提示词手册、`tools/artgen/README.md`、`artgen.py`、`sync_cards_from_manual.py`、`character.json` 与 `cards.json`。
2. 保留目前的 C# 类名和 snake_case slug 映射；把手册 #01–#90 的原文提示词及卡牌标签同步进清单，确认总数 90、编号无遗漏、slug 唯一。原有图片不删。
3. 最小调整 artgen，使每张卡按其标签逐条构造提示词并选择是否传参考图；禁止全局角色 anchor/style/composition 自动进入所有卡。保留现有成功时写出 `art/raw/<slug>.txt`、原始 PNG、大图与小图的流程。
4. 生图前验证：至少抽查一个 `[含人物]` 样例和一个非人物标签样例。人物样例有手册单卡原文、画质底座和人物锚点；非人物样例只有单卡原文和画质底座，且请求不带角色参考图。
5. 检查 StarryAPI endpoint、模型、图片尺寸与接口。运行 `probe` 或等效的最小测试确认需要的接口；避免用全量图片试接口。
6. 完成准备后，仅生成批次一。不要修改游戏代码，不要自行启动其它批次。

## 四次会话分工

下列分组按手册卡号覆盖完整 90 张，不依赖现有图是否存在。每组 slug 必须与 `cards.json` 实际映射一致；发出 API 请求前确认 `--only` 匹配数准确。各批次使用 `--force`，因为本任务明确要求全部重生成。

### 会话一：流程修正 + #01–#23（23 张）

```text
cane_strike,coat_cover,scene_sketch,careless_pursuit,summoning_edict,clue_chain,evidence_lockdown,true_culprit,magnifier_focus,footprint_tracing,cross_examination,case_filing,ghostly_roll_call,paper_talisman_ward,soul_lantern,spirit_talisman_bolt,chilling_wind_ward,haunting_erosion,soul_calming_strike,thought_spirit_message,bright_idea,flailing_about,rummage_around
```

新会话启动提示：

```text
请在 D:\STS2Mods\MyCharacter 继续露弥娅卡牌生图。目标是按用户给定的提示词手册重新生成全部 90 张卡图，不是补缺图。先读 HANDOFF.md 和 tools\artgen\ARTGEN_四次新会话操作指南.md。你负责指南里的首次会话前置工作，并仅生成会话一的 #01–#23。严格按手册逐卡提示词与标签处理：只有 [含人物] 才拼人物外观锚点/可用角色参考图；其它标签只用单卡提示词+通用画质底座。检查并验证提示词流程后，对本批 23 个 slug 使用 --only 和 --force 覆盖旧图。运行前确认匹配恰为 23 张。结束后核对提示词文件和新图，报告成功/失败 slug、批次时间和检查结果。不要运行其它批次，也不要修改游戏代码。
```

### 会话二：#24–#46（23 张）

```text
bitter_coffee,sudden_turn,casual_mark,faceplant,hypothesis_check,dead_angle_snipe,alibi,follow_the_thread,flaw_insight,recreate_scene,chain_interrogation,sealed_room_breaker,closing_argument,overnight_files,logic_loop,lantern_of_shadows,exorcist_blow,spirit_realm_detour,spirit_linked_slashes,soul_barrier_stack,death_warrant,shikigami_guard,spirit_vein_surge
```

新会话启动提示：

```text
请在 D:\STS2Mods\MyCharacter 继续全量重生成露弥娅卡牌图。先读 HANDOFF.md 和 tools\artgen\ARTGEN_四次新会话操作指南.md，确认会话一已将手册原文/标签接入 artgen，且抽查符合规则。只负责 #24–#46 这 23 张，逐卡按手册标签拼提示词；不要对其它批次发请求。使用本组 slug 的 --only 与 --force 覆盖旧图，开始前确认命中 23 张。生成后核对本批提示词、PNG 和输出尺寸，报告成功/失败 slug、批次时间与检查结果。
```

### 会话三：#47–#68（22 张）

```text
grudge_resonance,barrier_detonation,medium_constitution,dual_world_echo,accidental_hit,interleaved_worlds,clumsy_assistant,gut_guess,borrowed_summon,spirit_sight_evidence,rift_stealth,contingency_plan,ghost_story_column,sole_truth,omniscient_deduction,perfect_recreation,ironclad_evidence,holmes_eye,procession_of_ghosts,yomi_verdict,immortal_spirit_domain,all_spirits_return
```

新会话启动提示：

```text
请在 D:\STS2Mods\MyCharacter 继续全量重生成露弥娅卡牌图。先读 HANDOFF.md 和 tools\artgen\ARTGEN_四次新会话操作指南.md，确认逐卡提示词规则和会话一的脚本改动仍有效。只负责 #47–#68 这 22 张，逐卡按手册标签拼提示词；非 [含人物] 卡不得加入角色外观/参考图。对本组 slug 使用 --only 与 --force 覆盖旧图，开始前确认命中 22 张。生成后核对本批提示词、PNG 和输出尺寸，报告成功/失败 slug、批次时间与检查结果。不要运行其它批次。
```

### 会话四：#69–#90（22 张）

```text
barrier_breaking_judgment,ghostly_company,dual_nature,watch_reversal,detectives_whim,dual_world_sweep,finale_of_truth_and_tales,watch_calibration,spirit_testimony,detectives_instinct,talisman_bandage,night_patrol,barrier_resonance,haunting_shadow,evidence_assembly,dual_side_evidence,barrier_counter,equivalent_exchange,barrier_storm,medium_marathon,day_night_shift,spirit_detective_agency
```

新会话启动提示：

```text
请在 D:\STS2Mods\MyCharacter 完成全量重生成露弥娅卡牌图。先读 HANDOFF.md 和 tools\artgen\ARTGEN_四次新会话操作指南.md，检查前三批记录和当前生成流程。只负责 #69–#90 这 22 张，逐卡按手册标签拼提示词；对本组 slug 使用 --only 与 --force 覆盖旧图，开始前确认命中 22 张。结束后核对本批，并抽查各类提示词。然后做全量验收：90 个 slug 均有本轮新生成的 art/raw PNG、提示词文件和工程大图/小图；检查最后修改时间，确认不是仅沿用旧图。报告失败 slug、最终总数、抽查与尺寸结果。不要重跑前三批成功项。
```

## API 凭据与批次执行

StarryAPI endpoint：`https://api.starryapi.com/v1`。API 密钥不写进文档、`config.json`、脚本、命令行参数、提示词或日志。若当前会话没有继承 `RELAY_API_KEY`，使用 PowerShell 安全输入并仅存于当前进程：

```powershell
$key = Read-Host 'StarryAPI key' -AsSecureString
$env:RELAY_API_KEY = [System.Net.NetworkCredential]::new('', $key).Password
```

在 `D:\STS2Mods\MyCharacter\tools\artgen` 使用项目已有 Python。按当前项目配置确认 base URL、model、size、quality、并发与 timeout；每次只运行一个批次：

```powershell
$py = 'D:\软件\dsh-data\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe'
& $py .\artgen.py check
& $py .\artgen.py cards --only <本批完整逗号分隔 slug 列表> --force
& $py .\artgen.py check
Remove-Item Env:\RELAY_API_KEY
```

每批执行前记下开始时间。先确认 `--only` 只命中本批预期数量，再调用 API。成功后确认 raw PNG、正向提示词 txt 和游戏目录大图/小图的时间戳都更新到本轮。生成失败时，只针对失败 slug 用 `--only <失败slug列表> --force` 重试；不要重跑整批，否则会重复覆盖已经成功的新图。API 524/超时应按工具退避重试，避免并发开启第二批。

## 全量验收与交付

- 四批严格串行完成：23 + 23 + 22 + 22 = 90 张。
- 不能只看文件已存在或 `artgen.py check` 的总数；因为旧图本来就存在。以本轮成功记录、PNG 修改时间以及对应大图/小图修改时间共同确认全部覆盖。
- 确认 90 个提示词均与手册对应编号的单卡提示词一致；核验所有标签规则，尤其非人物卡没有人物锚点、角色参考图、全局角色 style/composition/ref_instruction。
- 确认 `cards.json` 的 90 个 slug 与工程实际 C# 卡牌资源名一致，且无缺号、重复 slug、漏生成。
- 所有 90 张完成后，才运行 `dotnet publish .\MyCharacter.csproj -c Release`；然后按 `HANDOFF.md` 校验发布产物和 `GDPC` 头。生图过程中不发布，不做与生图无关的游戏代码改动。
- 每批记下批次编号、时间、命令、成功/失败 slug、接口/限流错误和验收结果。绝不记录密钥。
