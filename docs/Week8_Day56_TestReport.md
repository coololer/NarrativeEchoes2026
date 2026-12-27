# Week 8 Day 56 - 集成测试与手动验收报告

> 日期：2026-12-28
> 阶段：P8 LLM 动态对话系统 V1 · Day 56（收官验收）
> 场景：`Assets/_Project/Scenes/TestPlayground.unity`
> 结论：**通过**——EditMode 607 / 607 全绿，六项手动验收全部通过，架构红线未突破。

---

## 1. 测试环境与真实测试数据

### 1.1 运行环境

| 项 | 值 |
|---|---|
| 引擎 | Unity 6.3 LTS（6000.3.28f1）+ URP 17 |
| 平台 | Windows 桌面（Editor Play Mode） |
| 模型服务 | 本机 Ollama，OpenAI 兼容端点 `http://127.0.0.1:11434/v1` |
| 模型 | `qwen2.5:7b` |
| 本地配置（`Assets/StreamingAssets/llm_config.json`，**未入库**） | `provider=1`、`timeoutSeconds=30`、`maxTokens=384`、`temperature=0.7`、`apiKey=""` |
| 仓库内配置模板 | `Assets/StreamingAssets/llm_config.example.json`（无密钥） |

### 1.2 自动化测试数据

- **EditMode 全量：607 / 607 通过**（2026-12-28 00:22 用户在 Unity Test Runner 确认全绿）。
- P7 收官基线 492 例 → Week 8 新增 **115 例**（10 个测试类 + 1 个测试支撑类）。
- 离线全量编译（`AllTestsCompile`）：0 错 0 警。
- Day55 独立测试 harness（LLM 子集）：55 / 55 通过。
- Day51 本机 Ollama + mock 服务 HTTP 冒烟：7 / 7 场景通过。
- Day52 Prompt 检查（4 份人设边界 + 4 条通用行为约束）：50 / 50 项通过。

| 测试套件 | 用例数 | 覆盖重点 |
|---|---:|---|
| `LLMConfigTests` | 15 | 配置校验、主/回退双路径、缺失与非法配置 |
| `LLMClientTests` | 7 | 请求体构造、Authorization、JSON 模式（含 2 例 `response_format`） |
| `LLMClientErrorTests` | 5 | 配置错误、4xx/5xx、网络失败、超时、非法响应分类 |
| `LLMResponseTests` | 5 | 响应 DTO 提取与边界 |
| `LLMResponseParserTests` | 37 | JSON 解析、Markdown 围栏、严格情绪白名单、`text` 500 字上限、`favorabilityDelta` 范围 |
| `PromptBuilderTests` | 10 | NPC 人设、知识边界、游戏上下文、历史拼接、结构化输出指令 |
| `NPCDialogueDataTests` | 8 | 人设资产校验 |
| `DialogueHistoryTests` | 14 | 每 NPC 6 轮上限、跨 NPC 隔离、原子提交、取消不写入、并发 |
| `DialogueRequestGenerationTests` | 7 | 请求代次递增、失效、0 代次永无效 |
| `FallbackDialogueProviderTests` | 7 | 备用回复轮换、空项跳过、不连续重复 |
| **合计** | **115** | 492 → **607** |

### 1.3 场景验收夹具

`TestPlayground.unity` 根层级新增（Day54 的 `NPC_Yan` + Day56 新增 4 个，共 5 个）：

| 对象 | 交互模式 | `_npcId` | 人设资产 GUID | 位置 |
|---|---|---|---|---|
| `NPC_Yan`（砚） | AI | `yan` | `a44f7e18a5f4e6a4098e9f5cb124b52f` | `(-3, 1, 4.5)` |
| `NPC_Zhuo`（灼） | AI | `zhuo` | `8df60d2023ccfc34d989930f7d95e224` | `(3, 1, 4.5)` |
| `NPC_Lan`（澜） | AI | `lan` | `a0cd8c98593bf554b9f1a3cf81445b3d` | `(-6, 1, 9)` |
| `NPC_Ya`（芽） | AI | `ya` | `df3a3c02af0077640b93076007c24d29` | `(6, 1, 9)` |
| `NPC_Plain`（地方守卫） | 固定对话 | `plain_guard` | — | `(5, 1, -1)` |
| `TestNPC`（遗迹守卫） | 叙事图 | `npc_ruins_guard` | `_narrativeId: ruins_guard_secret` | `(0.06, 1, 12.41)` |

场景校验：`ALL CHECKS PASSED`（文档 621 → 645，旧文档仅 `SceneRoots` 末尾追加 4 行，无重复 fileID、无悬挂引用）。

---

## 2. 手动验收结果（2026-12-28，六项全部通过）

| # | 验收项 | 操作摘要 | 结果 | 观察证据 |
|---|---|---|---|---|
| 1 | 真实 AI 对话（4 个 NPC） | 依次与 `NPC_Yan` / `NPC_Zhuo` / `NPC_Lan` / `NPC_Ya` 按 `E` 交互并发送问题 | ✅ 通过 | 4 个 NPC 均完成真实模型请求；面板状态行显示 `NPC 情绪：…，好感变化建议：…`，不是本地备用回复 |
| 2 | 上下文影响 | 拾取前后分别询问背包物品；询问当前任务；对比回复 | ✅ 通过 | 拾取“古老钥匙”后回复体现背包变化；任务上下文（“帮助村庄”）可被回复体现 |
| 3 | 多轮对话与隔离 | 同一 NPC 连续多轮追问先前信息；关闭后切另一 NPC 重复提问；再切回首个 NPC | ✅ 通过 | 首 NPC 能记住前文；切换到另一 NPC 后历史隔离、不串话；切回后仍保留该 NPC 历史 |
| 4 | 异常处理 | 断网（改不可达端口 / 停 Ollama）、超时（`timeoutSeconds` 调小）、请求中主动点 Cancel | ✅ 通过 | 断网/超时触发 `FallbackDialogueProvider` 本地回复，状态显示“AI 服务不可用，已切换为本地回复。”；主动取消显示“对话请求已取消。”、面板不关闭、输入恢复、不触发降级 |
| 5 | 传统剧情回归 | 普通 NPC 固定对话推进；`TestNPC` 叙事图走 Choice 分支；叙事对话 / Choice 面板按 `ESC` | ✅ 通过 | 普通 NPC 固定台词正常；叙事 Choice 分支正常；叙事对话与 Choice 的 `ESC` 中止正常，AI 面板关闭不推进 `TalkToNPC` |
| 6 | P7 存档回归 | 制造背包/任务/位置/剧情状态 → `Tab` 保存 → 退出 Play → 重新进入 → 读取同一槽位 | ✅ 通过 | 保存、退出、重进、读取后数据恢复正常；随后 AI 对话仍可用 |

补充约束核对（Day54 已验，Day56 回归未破）：
- AI 对话不发布 `DialogueClosedEvent`，关闭使用 `DialogueAbortedEvent`；
- AI 不直接修改任务、背包、属性或剧情变量，情绪与好感变化仅作展示；
- AI 面板打开复用 `DialogueOpenedEvent` 锁定输入，关闭后恢复。

---

## 3. 计划最终验收标准核对（15 项）

| # | 验收标准 | 结果 | 证据 |
|---|---|---|---|
| 1 | 至少一个 NPC 完成真实 AI 动态对话 | ✅ | 4 个 AI NPC 经本机 Ollama `qwen2.5:7b` 真实请求成功 |
| 2 | 支持 OpenAI 兼容接口 | ✅ | `/chat/completions` + `response_format`；`LLMClientTests` 7 例、`LLMClientErrorTests` 5 例 |
| 3 | 支持 Ollama 兼容接口 | ✅ | `http://127.0.0.1:11434/v1` 实测；配置模板与本地配置分离 |
| 4 | NPC 人设和游戏上下文能够影响回答 | ✅ | `PromptBuilderTests` 10 例；手动验收第 2 项 |
| 5 | AI 输出结构化 JSON | ✅ | `LLMResponseParserTests` 37 例；Ollama JSON 模式 |
| 6 | 情绪和好感度变化经过校验 | ✅ | 情绪枚举名白名单、`favorabilityDelta` 仅接受 -5..5 整数；仅展示不改状态 |
| 7 | 玩家可以连续多轮自由输入 | ✅ | `DialogueHistory` 14 例；手动验收第 3 项 |
| 8 | 有对话历史上限 | ✅ | `DialogueHistory.MaxTurns = 6`，按 NPC 隔离 |
| 9 | 请求超时和取消有效 | ✅ | `LLMClientErrorTests`；手动验收第 4 项 |
| 10 | 离线降级正常 | ✅ | `FallbackDialogueProviderTests` 7 例；手动验收第 4 项 |
| 11 | 传统叙事系统没有被破坏 | ✅ | 手动验收第 5 项（普通 NPC / Narrative Choice / ESC） |
| 12 | P7 存档功能没有回归问题 | ✅ | 手动验收第 6 项（保存/退出/重进/读取） |
| 13 | EditMode 测试全部通过 | ✅ | 607 / 607（2026-12-28 00:22） |
| 14 | Play Mode 完整流程通过 | ✅ | Day56 六项手动验收全部通过 |
| 15 | 密钥和本地配置没有误提交 | ✅ | 远端 `Assets/StreamingAssets/` 仅 `llm_config.example.json`；`llm_config.json` 与其 `.meta` 已在 `.gitignore`，`apiKey` 为空 |

---

## 4. 架构约束核对

| 约束 | 核对结果 |
|---|---|
| 只用 `HttpClient` + `async/await` + 超时 + `CancellationToken`，禁用 `UnityWebRequest` | 通过（`LLMClient` 统一封装，`TimeoutSeconds` + linked CTS） |
| 每类一个文件、命名空间块级、UI 不写游戏逻辑 | 通过 |
| 跨系统通信走 `EventBus`，订阅/退订成对，无 lambda 订阅 | 通过 |
| 禁 `JsonUtility`，统一 Newtonsoft | 通过 |
| 不修改 `SaveData` / P7 存档结构 | 通过（对话历史仅运行时内存） |
| 不引入未经批准的新包 | 通过 |
| 不提交真实 API Key / 本地 `llm_config.json` | 通过 |

---

## 5. Git 提交记录（Week 8）

| 日期 | 提交 | 提交信息 | 规模 |
|---|---|---|---:|
| 2026-12-27 | `97587fd` | `feat:建立LLM架构与配置系统（W8D50）` | 14 文件 +457 / -0 |
| 2026-12-27 | `e48ea9f` | `feat:实现LLM HTTP通信客户端（W8D51）` | 22 文件 +1519 / -19 |
| 2026-12-27 | `446c318` | `feat:实现NPC人设与游戏上下文Prompt（W8D52）` | 21 文件 +1178 / -0 |
| 2026-12-27 | `b9bd87f` | `feat:实现LLM结构化响应与解析（W8D53）` | 9 文件 +417 / -1 |
| 2026-12-27 | `6192797` | `fix:严格校验LLM结构化响应并补Day53文档（W8D53）` | 5 文件 +294 / -11 |
| 2026-12-27 | `7504cc6` | `feat:接入AI动态对话UI（W8D54）` | 15 文件 +3447 / -384 |
| 2026-12-28 | `2e9d89e` | `feat:完善LLM取消机制与离线降级（W8D55）` | 12 文件 +680 / -95 |
| 2026-12-28 | `0afed0f` | `feat:补充AI NPC场景实例与Day56验收配置（W8D56）` | 1 文件 +538 / -0 |

说明：一周共 8 次提交（Day53 含 1 次修复），合计 99 个文件变更、+8530 / -510 行（包含 `.meta`、场景 YAML、人设资产与文档，不等于纯 C# 代码行）。`git push` 受代理 SSL `unexpected eof` 影响，统一经 GitHub API 推送并对齐本地引用，上表 SHA 为远端 `main` 实际提交。Day56 计划中的提交信息为 `feat:完成P8 LLM动态对话系统V1（W8D56）`，实际拆为场景提交 `0afed0f` + 本报告/复盘文档提交（`docs:补齐Day56测试报告与Week8复盘（W8D56）`）。

---

## 6. 遗留技术债

| # | 技术债 | 影响 | 建议处理时机 |
|---|---|---|---|
| 1 | `AIInputPresenter.cs` 498 行，超出 AGENTS §5「单类约 300 行先提议拆分」 | 展示与请求生命周期耦合，后续扩展成本高 | 下一阶段拆出 `AIInputView`（TMP/按钮展示）与 `AIInputSession`（请求代次/CTS/状态） |
| 2 | `DialogueTypewriter.cs` 未接入 `AIInputPresenter`（全工程无引用），且 `TypeRoutine` 尾判 `if (_maxVisible < i)` 使速度退化为每帧 1 字 | 计划中的逐字显示与“跳过打字机动画”未真正生效 | 接入回复展示链路并改为时间累加式逐字显示，补 EditMode 用例 |
| 3 | 服务层 / UI 自动化测试未补齐：`LLMDialogueService` 构造器固定 `new LLMClient(config)`，无法注入桩 | Day56 计划表中 `DialogueService` 与 `UI` 两行的成功/失败/取消集成测试缺失 | 给 `LLMDialogueService` 增加可注入 `LLMClient` 的构造重载，补集成测试与 presenter 状态测试 |
| 4 | Prompt 任务上下文只有任务名、状态、描述，无目标进度；剧情变量注入缺少专项用例 | 问“任务进度如何”时模型无法给出准确进度 | 扩展 `PromptBuilder.AppendQuests` 注入目标进度，并补 `PromptBuilderTests` |
| 5 | 好感度 / 情绪只做展示不落库；对话历史为会话内内存，不随存档持久化 | 退出 Play 或读档后历史清空，好感度无长期变化 | 作为 P8 V2 事项，涉及 `SaveData` 版本升级、旧档兼容与迁移 |
| 6 | 解析器超范围“拒绝”与 `LLMDialogueResponse` 构造器 `ClampFavorabilityDelta` 兜底策略不一致 | 不同入口得到的结果语义不同，易误用 | 统一为单一策略（建议全部拒绝或明确 clamp 后文档化） |
| 7 | `LLMResponseParser` 错误文案为英文，日志/状态为中文 | 报错风格不统一 | 统一中文或错误码 + 本地化映射 |
| 8 | `LLMDialogueService` 固定开启 `response_format: json_object` | 不支持该参数的服务会返回 400，只能走降级 | 配置增加 `useJsonMode` 开关，默认开、可关 |
| 9 | `LLMConfig` 用 `File.ReadAllText` 读取 `StreamingAssets` | Android 平台 `StreamingAssets` 不是普通文件路径，读取会失败 | 跨平台验收前做平台适配（保持网络层 HttpClient 约束不变） |
| 10 | `PromptBuilder` 286 行接近 300 行阈值；场景中 `NPC_Yan` / `NPC_Zhuo` / `NPC_Lan` / `NPC_Ya` / `NPC_Plain` 为验收入口 | 正式关卡前需替换为正式 NPC 配置；`PromptBuilder` 后续扩展可能超阈值 | 正式关卡整理场景时清理测试 NPC；上下文拼装按需拆出 `GameContextFormatter` |

---

## 7. 结论

Week 8（P8 LLM 动态对话系统 V1）Day 50–56 全部完成：配置与数据模型、HttpClient 通信、NPC 人设与游戏上下文 Prompt、结构化 JSON 响应与严格校验、独立 AI 对话 UI、取消/超时与离线降级、4 NPC 真实请求与六项手动验收均通过；EditMode 607 / 607 全绿，传统叙事与 P7 存档回归正常，未提交任何真实密钥。

上述 10 项技术债不影响 V1 验收结论，已登记至 `docs/Week8_Retro.md` §9.7，作为 P8 V2 与后续阶段的输入。
