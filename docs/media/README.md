# 作品集素材索引（`docs/media/`）

本目录保存《叙事回响》作品集展示素材。**游戏截图与演示视频均来自 Windows Release 构建的真实运行画面**（1920×1080 全屏，Mono + D3D12，`DuskCourt.unity` 为启动场景），通过真实键鼠输入游玩采集；未使用编辑器假画面、后期拼装 UI 或测试桩数据。封面与架构图是在真实素材基础上排版的展示图。

## 1. 精选素材

| 类别 | 文件 | 说明 | 来源 |
|---|---|---|---|
| 01 项目封面 | `01_cover.png` | 封面主视觉 + 标题、定位、793 项测试说明；1920×1080 | 启动画面 + 程序化版式合成 |
| 02 场景展示 | `02_scene_courtyard.png` | 正式场景暮色回声庭庭院开场 | Windows Release 实机截图 |
| 03 叙事系统 | `03_narrative_editor.png` | Unity 编辑器 GraphView：`NG_DuskCourt_Endings` 全景 | Unity 6.3 编辑器真实窗口截图 |
| 04 AI 系统 | `04_ai_dialogue.png` | 本地 Ollama `qwen2.5:7b` 实时生成的中文回复（含情绪 / 好感展示） | Windows Release + 本机 Ollama |
| 05 Gameplay | `05_battle.png` | 遭遇战玩家回合：玩家 HP 64/100、敌方 HP 26/80、战斗操作区 | Windows Release 实机截图 |
| 05 Gameplay | `05_inventory.png` | 背包 5 件物品与古旧钥匙详情 | Windows Release 实机截图 |
| 06 剧情表现 | `06_ending_choice.png` | 回响核心四选项：封存 / 重启 / 共述 / 暂且离开 | Windows Release 实机截图 |
| 06 剧情表现 | `06_ending_summary.png` | 共述回声摘要面板：标题、结语、当前存档结局 3/3 | Windows Release 实机截图 |
| 07 技术架构 | `07_architecture.png` | Runtime / Editor / Tests 分层、模块规模、LLM 旁路与安全边界 | 程序化绘制（PIL） |
| 08 项目演示 | `08_demo.mp4` | 约 132 秒实机演示，含章节字幕与片尾；1920×1080 / 15 fps / H.264 / yuv420p / faststart，约 25.8 MB | Windows Release 录屏 + 封面 / 片尾卡 |

## 2. 补充素材（`extra/`，9 张）

| 文件 | 内容 |
|---|---|
| `02_scene_characters.png` | 正式场景角色近景（中庭 NPC 与庭院环境） |
| `02_scene_core.png` | 北端回响核心外观 |
| `03_narrative_overview.png` | GraphView 叙事编辑器：`NG_Ruins_Guard` 图 |
| `04_ai_fallback.png` | AI 超时 / 不可用时的本地降级回复 |
| `05_quest.png` | 任务面板（「回声失声」详情与进度） |
| `05_save.png` | 三槽位存档界面 |
| `06_testimony_dialogue.png` | 留声灯证词对话画面 |
| `06_ending_seal_1of3.png` | 封存核心结局摘要（当前存档 1/3） |
| `06_ending_restart_2of3.png` | 重启回声结局摘要（当前存档 2/3） |

## 3. 演示视频章节

`08_demo.mp4` 约 132 秒，按「作品集展示顺序」剪辑：

1. 封面卡（约 2.6s）
2. 守门者对话与选项（约 12.9s）
3. 探索：拾取钥匙、加密日志、听证词（约 11.8s）
4. AI 动态对话：输入问题（约 8.2s）与真实回复到达（约 3.3s，取回复后画面）
5. 回合制遭遇战（约 18.6s）
6. 背包与任务面板（约 9.5s）
7. 读档与状态恢复（约 8.5s）
8. 封存 / 重启 / 共述三结局、摘要面板与「继续探索」（约 53.7s）
9. 片尾卡（约 3.2s，含仓库与素材说明）

视频逐帧采集自 Windows Release 窗口（15 fps），经 ffmpeg 编码并叠加章节字幕与淡入淡出；章节字幕只说明当前展示内容，不改变游戏画面。

## 4. 真实 AI 采集说明

- 使用本机 Ollama `qwen2.5:7b`（`provider: 1`、`http://127.0.0.1:11434/v1`、`useJsonMode: true`）。
- 本机 CPU 推理约 1 token/s；默认 `timeoutSeconds: 30` 会导致请求超时并触发本地降级（`extra/04_ai_fallback.png` 即该路径的真实画面）。
- 采集真实回复时临时将构建目录 `llm_config.json` 调整为 `timeoutSeconds: 120`、`maxTokens: 80`，约 85 秒后返回；采集完成后已用 md5 校验还原为原始配置。
- 存档使用开局自带的 `slot_01.json`；采集用过的探针槽位已删除，仅保留原始 `slot_01.json`。`llm_config.json` 不入库，仓库只包含 `Assets/StreamingAssets/llm_config.example.json`。

## 5. 复现与使用注意

- 重新采集需先构建 Windows Release（`File → Build Profiles → Windows Release`），在构建目录 `StreamingAssets/llm_config.json` 配置 LLM（或留空体验降级），再运行 `DuskCourt.unity`。
- 演示中存档的三结局进度来自实际游玩写入的 `ending_seal_reached` / `ending_restart_reached` / `ending_retell_reached`，未手工修改存档。
- 素材用于个人非商业作品集展示；第三方美术、音频与字体的授权边界见 [`../THIRD_PARTY_ASSETS.md`](../THIRD_PARTY_ASSETS.md)。
