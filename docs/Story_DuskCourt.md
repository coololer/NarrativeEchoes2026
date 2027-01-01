# 《叙事回响》暮色回声庭剧情设定与流程（V2 剧情完善）

> 范围：玩家从开场抵达「暮色回声庭」到三结局的完整主线；记录 V2 剧情完善的设定、叙事图结构、剧情变量与数据改动。
> 数据源：`Assets/_Project/Data/Narrative/NG_*.asset`，由 `Assets/_Project/Scripts/Editor/Presentation/DuskCourtNarrativeBuilder.cs` 经菜单 `NarrativeEchoes/Presentation/Build Dusk Court Slice` 生成。

## 1. 核心设定

- **提灯人（玩家）**：外来记录者，不属于任何人的记忆，手里提着一盏未点的灯。只有外来者能把被打散的话重新收拢，并在北端回响核心前作出回答。
- **那一夜**：核心失衡，司火者灼强行维持核心，导致小回声芽破碎；守门者砚提议封存；澜参与表决并偷偷留下加密日志。砚、灼、澜三人投了赞成票，全体居民关于那一夜的记忆被锁进核心。
- **暮色不散**：封存即将到期，锁链松动，回响树开始失声。
- **三把钥匙**：不是锁匠打的，而是三位赞成者（砚、灼、澜）各自交出的凭据；第四位守护者芽没有钥匙，她本身就是被删去、不再完整的那一部分。
- **留声灯与活着的守护者**：四盏留声灯录下的是封存前的证词，因此坦诚；活着的四位各自缺了一块，只记得职责与情绪。同名却不等同——这也是 AI 对话中「知识边界」的世界观依据（封存后各自缺了一块，灯里的证词更完整）。

## 2. 五幕流程

| 幕 | 场景对象 / 叙事图 | 内容 |
|---|---|---|
| 序幕 · 抵达 | `NPC_Gatekeeper`（`NG_Ruins_Guard`） | 砚认出提灯人，交代失声与上锁，接取任务「回声失声」（`CollectAncientKey`） |
| 第一幕 · 问门 | `NG_Ruins_Guard` | 未集齐钥匙：原有两个选项（问钥匙位置 / 再去看看），说明三把钥匙是三名赞成者的凭据、第四人无钥匙；集齐三把钥匙后复谈：砚直接催促去北端并说明「砚、灼、澜有钥匙，芽没有」 |
| 第二幕 · 听庭 | 3 把钥匙、加密日志、4 盏留声灯（4 份 `NG_DuskCourt_Testimony_*`） | 钥匙落在南庭 `(-5, 0.5, 5.37)`、中庭 `(-0.39, 0.5, 20.4)`、北庭 `(-3.3, 0.5, 33.7)`；每段证词连续 3 句，澜的第三句需持有加密日志 |
| 第三幕 · 回答 | `NG_DuskCourt_Endings` | 三把钥匙解锁核心；四项选择（封存 / 重启 / 共述 / 暂且离开）；选封存或重启时检查四段证词是否听全，未听全则核心追问并要求二次确认，可退回重选 |
| 第四幕 · 结局 | `NG_DuskCourt_Endings` | 三结局各 3 句收束，并在 `EndNode` 前写入达成变量；灯光与音乐切到对应结局预设 |

## 3. 四段证词（各 3 句）

- **守门者·砚**：封存由他提出；那一夜核心失衡、灼强行维持、小回声碎了，投赞成票的有三个人（含自己）；他交出钥匙，也把那一夜的记忆锁进核心。
- **司火者·灼**：核心曾被强行维持，最后一次维护后小回声不再完整；那晚火快熄，他抓住核心不肯松手，没听见身后有谁在哭；他投了赞成票并交出钥匙，主张重启。
- **听水者·澜**（需 `EncryptedLog`）：加密日志对上记录，记忆是被人主动删去的；表决结果是三票赞成、一封存——砚、灼、澜；日志最后一行是小回声的编号，她没有钥匙，她就是被封存掉的那部分。
- **小回声·芽**：不确定自己是居民还是副本；不记得那一夜，只记得有人握着她的手说对不起；她没有钥匙，但若提灯人愿意把所有人的话记下来，她相信能找到第三条路。

## 4. 三结局

| 结局 | EndingId | 门槛 | 达成变量 |
|---|---|---|---|
| 封存核心 | `ending_seal` | 三把钥匙；四段证词未听全时需二次确认 | `ending_seal_reached = 1` |
| 重启回声 | `ending_restart` | 三把钥匙；四段证词未听全时需二次确认 | `ending_restart_reached = 1` |
| 共述回声 | `ending_retell` | 三把钥匙 + 加密日志 + 四段证词全听 | `ending_retell_reached = 1` |

「暂且离开」不产生结局，不消耗钥匙。

## 5. 剧情变量表

| 变量 | 写入位置 | 语义 |
|---|---|---|
| `testimony_yan` | `NG_DuskCourt_Testimony_Yan` 的 `event_testimony` | 砚的证词已听 |
| `testimony_zhuo` | `NG_DuskCourt_Testimony_Zhuo` 的 `event_testimony` | 灼的证词已听 |
| `testimony_lan` | `NG_DuskCourt_Testimony_Lan` 的 `event_testimony`（需日志） | 澜的证词已听 |
| `testimony_ya` | `NG_DuskCourt_Testimony_Ya` 的 `event_testimony` | 芽的证词已听 |
| `ending_seal_reached` | `event_seal_reached` | 已达成封存结局 |
| `ending_restart_reached` | `event_restart_reached` | 已达成重启结局 |
| `ending_retell_reached` | `event_retell_reached` | 已达成共述结局 |

全部走 `GameContext` 剧情变量存档；旧档缺少新键即按未达成 / 未听处理，无需存档迁移。

## 6. 任务与场景数据改动

- **任务 `CollectAncientKey`**：标题改为「回声失声」，描述与目标文案同步；仍收集 3 把 `AncientKey`，奖励不变；由开场对话的 `event_accept` 经 `AcceptQuestAction` 接取，重复交谈时 `AlreadyAccepted` 视为幂等成功（不再打警告）。
- **拾取物**：场景钥匙从 5 把精简为 3 把，移除多余的 `TestItemKey (2)`、`TestItemKey (3)` 及其子物体；`DuskCourtPickupBuilder.Build()` 增加 `PruneExtraKeyPickups()`，重建时自动清理其余钥匙拾取物。
- **NPC 人设**：四份 `NPCDialogueData_{Yan,Zhuo,Lan,Ya}.asset` 的 `_knowledgeBoundary` 追加「封存之后，你们各自缺了一块；留声灯里录下的是封存前的证词，比现在的你们记得更完整。」
- **`NPC_Plain` 固定台词**：改为世界观引导（提灯人 / 暮色落下那晚少了三把钥匙 / 灯里的话比人嘴里的真）。

## 7. 叙事图结构（节点 ID 速查）

- `NG_Ruins_Guard`：`node_start → event_accept → gate_keys →（有 3 钥匙）dialogue_ready → end_ready`；`gate_keys →（无钥匙）node_dialogue → choice_01 → dialogue_a/dialogue_b → end_a/end_b`。
- `NG_DuskCourt_Endings`：`node_start → gate_keys → core_intro → choice_endings`；封存 `check_seal → check_seal_yan/zhuo/lan/ya → dialogue_seal（听全）` 或 `ask_seal_confirm → choice_seal_confirm → dialogue_seal / jump_back_choice`；重启同构（`check_restart_*`、`ask_restart_confirm`、`choice_restart_confirm`）；共述 `check_retell_keys → check_retell_log → check_retell_yan/zhuo/lan/ya → dialogue_retell`；离开 `leave_dialogue → end_leave`。三个结局前分别经 `event_seal_reached` / `event_restart_reached` / `event_retell_reached` 写变量。
- 证词图：`node_start → event_testimony → dialogue_testimony → dialogue_testimony_2 → dialogue_testimony_3 → node_end`（澜多一道 `gate_log → dialogue_locked`）。

## 8. 已经实现的部分 / 后续可选

- **已实现（Day 67–69）：结局摘要面板**。`DuskCourtEndingStager` 演出结束时发布 `EndingStageCompletedEvent`；`EndingSummaryPanel` 在演出结束后显示结局标题、结语、当前存档已达成数量（x/3）与已达成结局名称；`WindowManager` 在演出与摘要期间锁定输入和功能窗口；点击「继续探索」后恢复相机跟随与输入。只读取当前 `GameContext` 的 `ending_*_reached`，不写变量、不跨存档统计。
- **已实现（Day 67–69）：AI NPC 只读感知结局**。`AIInputPresenter` 为对话服务注入带结局白名单的 `PromptBuilder`，`GameContextFormatter` 仅把三个 `ending_*` 变量转成中文语义（封存核心 / 重启回声 / 共述回声）输出，不暴露内部键名；默认 `PromptBuilder` 仍不开放结局变量。
- **后续可选**：按结局定制的 AI NPC 专属台词 / 后续任务、跨存档结局图鉴与结局后自由探索事件；均可继续基于 `EndingReachedEvent` / `ending_*_reached` 扩展，不需要改当前叙事图。
