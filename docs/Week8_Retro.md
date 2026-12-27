# 叙事回响：第八周详细开发与教学计划（P8 LLM 动态对话系统 V1）

> 计划阶段：P8 LLM 动态对话系统 V1 —— 让 NPC 真正接入可配置、可取消、有上下文、有结构化输出、可降级的动态对话
> 周期：Day 50–56 · 预计 7 天 · 单人开发 · Gameplay + AI
> 引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17
> 语言：C# 9 / .NET Standard 2.1
> 前置阶段：P1–P7 已完成（P7 存档系统 V1 于 2026-12-27 收官，EditMode 492 / 492 测试通过）；场景 UI 整理（UI Day1–4）已于 2026-12-27 完成，详见文末 §9.4

注意：本文件先作为开发计划与开发基线使用，每日完成后在末节追加实际结果，周末再汇总复盘。本周延续第一、二周的教学节奏：为什么要做 → 原理与知识点 → 检查现有代码 → 编写代码 → Unity 点击级配置 → 测试验证 → Git 提交 → 当天复盘。本次计划阶段不提前修改仓库；开始 Day 50 时，再根据当前仓库实际内容逐个文件落实。

> **Week 8 开始前的独立阶段（已完成）**：为让 Day 54 的 AI 动态对话直接接入规范化的 `NarrativeRoot`，在 Day 50 之前先完成「场景 UI 整理与体验优化」UI Day1–4：Canvas 五段层级、`WindowManager` 统一快捷键与 ESC 分层关闭、窗口互斥、`UIWindowStateChangedEvent` 输入锁、战斗改 E 交互触发、HUD/背包/任务/战斗/叙事/存档统一深色+金色视觉。三轮 Play Mode 验收通过，EditMode 用例数未变（492）；逐日记录见 §9.4。开始 Day 50 时按原计划先读现有叙事与 NPC 代码再动工，不改动本阶段交付的 UI 结构与事件契约（若需在对话中嵌入自由输入框，见 §9.4 遗留事项）。

---

## 一、本周最终目标

本周目标不是简单地让 NPC 调用一次 AI 接口，而是把 LLM 真正接入现有 RPG 叙事系统，形成一个**可配置、可取消、有上下文、有结构化输出、网络失败能够降级**的动态对话系统。

我先检查了当前 GitHub main 上的项目架构、AGENTS.md、第一周和第二周的复盘，以及 P5 叙事系统和 P7 存档系统的关键代码。

目前的项目基线：

* P1–P5：角色、背包、战斗、任务、叙事运行时已经完成。
* P6：GraphView 可视化叙事编辑器已经完成。
* P7：三槽位存档与完整状态恢复已经完成，492/492 EditMode 测试通过。
* `NarrativePresenter` 已经负责叙事执行和 UI 事件转发。
* `GameContext` 已经提供角色属性、背包、任务和剧情变量访问。
* `DialogueUI`、`ChoiceUI` 已经负责现有对话与选项展示。
* `Assets/_Project/Scripts/Runtime/LLM/` 目前尚未建立。

因此，Week 8 会优先复用这些系统，不重新实现一套 RPG 对话框，不重写 `NarrativeExecutor`，也不让 LLM 直接修改游戏数据。

### 1.1 完成后的效果

以遗迹守卫 NPC 为例。玩家靠近 NPC，按 E 交互。

**传统剧情对话（现有 P5）**

| 遗迹守卫 | 「这里已经被封锁很久了。你为什么要进去？」 |
|---|---|
| 玩家选择 | 「我想调查遗迹。」/「我在寻找失踪的人。」/「这与你无关。」 |

**AI 动态对话（Week 8 目标）**

```
遗迹守卫
「你身上有那枚旧徽章……看来你并不是普通的探险者。」
情绪：警惕 · 好感度：+2

玩家自由输入
「我在寻找失踪的调查队成员。」

AI 回复
「调查队？他们最后一次出现是在遗迹北侧。你最好小心，那里的封印已经开始松动了。」
```

示意效果。具体对话由 NPC 人设、玩家状态和当前剧情上下文共同决定。

玩家可以自由输入，而不是只能点击固定选项。

AI 回复必须受到 NPC 人设和游戏世界信息约束，不能随意编造玩家拥有的物品、任务状态或已经发生的剧情。

### 1.2 本周交付清单

| 模块 | 最终交付 |
|---|---|
| LLM 配置 | API 地址、模型、密钥、超时等配置 |
| HTTP 通信 | OpenAI 兼容接口与 Ollama 兼容接口 |
| Prompt | NPC 人设与游戏上下文组装 |
| JSON 输出 | 回复文本、情绪、好感度变化 |
| 对话 UI | 玩家自由输入、AI 回复、打字机效果 |
| 取消机制 | 请求取消、超时和 NPC 切换保护 |
| 离线降级 | 本地预设对话，不影响原有剧情 |
| 测试 | 单元测试、模拟接口测试、Play Mode 验收 |

本周结束时：至少一个 NPC 可以完整完成 AI 动态对话，并且断网时仍然能够正常进行传统剧情对话。

---

## 二、技术架构设计

### 2.1 整体架构

我们采用独立的 LLM 模块，与现有叙事系统通过明确接口协作。

```
玩家交互层
InteractionDetector · DialogueUI · AI 输入面板
        │
        ▼
NarrativePresenter
现有叙事协调器，负责管理对话流程
        │
        ▼
LLM 模块（本周新增）
DialogueService        统一对话服务
PromptBuilder          上下文组装
LLMClient              HTTP 请求
ResponseParser         结构化解析
        │
        ├──► 远程 AI：OpenAI 兼容 API
        ├──► 本地模型：Ollama 兼容 API
        └──► FallbackDialogueProvider：失败时返回 NPC 本地预设对话
```

核心设计原则：

* `DialogueService` 不知道 UI 如何显示文本。
* `PromptBuilder` 只负责读取和整理上下文，不修改游戏数据。
* `LLMClient` 只负责网络通信。
* `ResponseParser` 只负责校验 AI 返回的数据。
* LLM 不允许直接调用 `InventoryManager.AddItem()`、`QuestManager` 等业务操作。
* AI 对话失败不应该导致 `NarrativeExecutor` 进入 `Failed` 状态。

这能保护 P1–P7 已经完成的功能。

### 2.2 本周新增目录

计划新增：

```
Assets/_Project/Scripts/Runtime/LLM/
├── LLMConfig.cs
├── LLMProviderType.cs
├── LLMRequest.cs
├── LLMResponse.cs
├── LLMMessage.cs
├── LLMClient.cs
├── DialogueService.cs
├── PromptBuilder.cs
├── ResponseParser.cs
├── NPCDialogueData.cs
├── DialogueHistory.cs
└── FallbackDialogueProvider.cs
```

UI 部分仍然放在原有目录：

```
Assets/_Project/Scripts/Runtime/UI/
├── AIInputPresenter.cs
└── DialogueTypewriter.cs
```

最终实际文件数量以每日实现时的职责划分为准，不为了凑目录而创建空类。

---

## 三、七天详细开发安排

Week 8 时间表（Day 50–56 · 每天一个可验证的开发闭环）：

| 天数 | 主题 | 核心交付 |
|---|---|---|
| Day 50 | 架构设计与配置系统 | 建立 LLM 数据模型和安全配置 |
| Day 51 | HTTP 网络通信 | 成功调用模型并处理异常 |
| Day 52 | Prompt 与 NPC 人设 | 让模型理解游戏上下文 |
| Day 53 | 结构化 JSON 输出 | 解析文本、情绪和好感度 |
| Day 54 | 游戏 UI 接入 | 玩家输入、AI 回复、打字机 |
| Day 55 | 取消、超时与离线降级 | 保证系统稳定性 |
| Day 56 | 集成测试与最终验收 | 完整 AI NPC 对话闭环 |

### Day 50 — LLM 架构设计与配置系统

**目标：建立基础架构**

#### 一、当天要解决的问题

在写 HTTP 请求之前，先明确：

* 模型地址从哪里来？
* API Key 如何保存？
* 如何切换远程 API 和本地 Ollama？
* 一个 NPC 如何指定自己的性格？
* 如何避免密钥进入 GitHub？

不能把 API Key 写死在 C# 代码中，也不能把密钥提交到 GitHub。

#### 二、知识点

**1. LLM Provider**

Provider 是模型服务提供者。本项目采用 OpenAI 兼容请求格式，尽量让同一套请求代码支持不同服务。

**2. DTO**

网络请求和响应使用独立的数据对象，避免直接使用游戏运行时对象。

**3. ScriptableObject 与运行时配置的区别**

* NPC 人设属于游戏配置，适合 ScriptableObject。
* API Key 属于本地运行环境配置，不适合提交为 ScriptableObject 资产。
* 对外提交只保留不含密钥的示例配置。

#### 三、计划实现

| 文件 | 职责 |
|---|---|
| `LLMProviderType.cs` | Remote / Local |
| `LLMConfig.cs` | 读取并管理连接配置 |
| `LLMRequest.cs` | 请求数据结构 |
| `LLMMessage.cs` | System / User / Assistant 消息 |

配置字段预计包括：`Provider`、`BaseUrl`、`Model`、`ApiKey`、`TimeoutSeconds`、`MaxTokens`、`Temperature`。

配置文件放在：`Assets/StreamingAssets/llm_config.json`

该文件路径已经在项目 `.gitignore` 中配置忽略。我们会额外提供不含真实密钥的 `llm_config.example.json`。

注意：桌面客户端中的本地配置文件不是安全保险箱，不能把发行版本中的 API Key 当成真正保密的服务器密钥。

#### 四、Unity 操作

* 在 `Assets/_Project/Scripts/Runtime/` 下创建 `LLM` 文件夹。
* 检查是否自动生成 `.meta` 文件。
* 确认所有新脚本命名空间为 `NarrativeEchoes.LLM`。
* 检查 `.gitignore`，确保真实配置文件不会进入提交。
* 不安装任何新 Unity Package。

#### 五、测试验收

* Provider 可以切换。
* 默认配置可以正确读取。
* 缺少配置时不会产生 `NullReferenceException`。
* 空 API Key 不会尝试发送远程请求。
* 配置文件不存在时有明确错误信息。
* 仓库中不出现真实密钥。

预计新增测试：6–8 例。

**Git：** `feat:建立LLM架构与配置系统（W8D50）`

### Day 51 — HTTP 网络通信与模型调用

**目标：第一次真正调用 AI**

#### 一、当天要解决的问题

Day 50 只有配置，今天让 Unity 真正与 AI 服务通信。

整体流程：

```
Unity
  ↓
DialogueService
  ↓
LLMClient
  ↓
HttpClient
  ↓
AI 服务
  ↓
HTTP Response
  ↓
解析响应
```

#### 二、知识点

**1. HttpClient**

使用项目已经确定的 `HttpClient` + `async/await`，不使用 `UnityWebRequest` 替代既定架构。

**2. Task**

网络请求是异步操作，不能让 Unity 主线程等待模型响应。

**3. CancellationToken**

网络请求必须允许取消，例如：

* 玩家关闭对话。
* 玩家切换 NPC。
* 当前场景被销毁。
* 请求超过时间限制。

**4. HTTP 状态码**

| 状态 | 处理 |
|---|---|
| 200 | 正常解析 |
| 400 | 请求格式错误 |
| 401 | API Key 错误 |
| 403 | 权限不足 |
| 404 | API 地址或模型错误 |
| 429 | 请求频率限制 |
| 500+ | 服务端错误 |
| Timeout | 超时降级 |

#### 三、计划实现

新增 `LLMClient.cs`，职责：

* 接收 `LLMRequest`。
* 转换为 JSON。
* 设置 Authorization Header。
* 使用 `HttpClient` 发送 POST。
* 设置 8 秒超时。
* 支持 `CancellationToken`。
* 读取响应内容。
* 将错误转换为统一结果。

特别注意：

* 不要每次请求都创建一个新的 `HttpClient`。
* 不要在后台线程直接修改 Unity UI。
* 不要把 API Key 打印到 Console。
* 不要在异常日志中输出完整 Authorization Header。

#### 四、Unity 操作

* 选择本地 Ollama 或远程 OpenAI 兼容服务。
* 填写本地配置。
* 在测试场景中建立临时测试入口。
* 发起一条简单测试消息：`Hello, who are you?`
* 在 Console 检查请求成功和失败日志。

#### 五、测试验收

* 正确配置可以收到模型响应。
* 错误 API Key 返回明确错误。
* 错误 URL 不会卡死游戏。
* 超时能被捕获。
* 主线程可以继续运行。
* 请求可以取消。
* 密钥不会被写入日志。

预计新增测试：8–10 例。

**Git：** `feat:实现LLM HTTP通信客户端（W8D51）`

### Day 52 — PromptBuilder 与 NPC 人设系统

**目标：让 AI 真正理解游戏世界**

这一天非常重要。如果只是向 AI 发送「你是一个守卫，请回答玩家。」，那么模型并不知道：

* 玩家是谁？
* 玩家有什么物品？
* 玩家目前在做什么任务？
* 玩家是否已经帮助过守卫？
* NPC 对玩家的态度如何？

因此需要建立 `PromptBuilder`。

#### 一、知识点：Prompt Engineering

Prompt 不仅是提示词，而是模型本轮回答的上下文约束。本项目分为四部分：

| 内容 | 来源 |
|---|---|
| NPC 身份与性格 | `NPCDialogueData` |
| 世界观与行为规则 | `NPCDialogueData` |
| 玩家当前状态 | `GameContext` |
| 最近对话记录 | `DialogueHistory` |

#### 二、NPCDialogueData

新增 ScriptableObject：`NPCDialogueData`

预计字段：`NpcId`、`NpcName`、`Persona`、`Background`、`SpeakingStyle`、`KnowledgeBoundary`、`InitialGreeting`、`FallbackReplies`。

例如：NPC = 遗迹守卫。

| 字段 | 内容 |
|---|---|
| NpcId | ruins_guard |
| 姓名 | 遗迹守卫 |
| 性格 | 警惕、严肃、谨慎 |
| 背景 | 长期驻守遗迹入口 |
| 说话风格 | 简短，不轻易透露情报 |
| 知识边界 | 不知道遗迹内部发生的全部事情 |

#### 三、读取现有 GameContext

直接复用现有 `GameContext`，已有可访问信息：`Stats`、`Inventory`、`Quests`、`StoryVariables`。

`PromptBuilder` 负责将这些信息整理成可读文本。例如：

```
玩家信息：
HP：80 / 100
MP：40 / 50
持有物品：
古老钥匙 ×1
生命药水 ×2
任务状态：
调查遗迹：进行中
剧情变量：
trust_guard = 2
```

这里要特别注意：我们不能假装项目已经有完整的玩家选择历史系统。目前 `GameContext` 没有完整的 Choice 历史记录。本周先实现 LLM 自己的短期对话历史，不修改 P7 的 `SaveData` 结构，也不为了 AI 对话擅自重构 P5。

#### 四、对话历史

新增 `DialogueHistory.cs`。本周只保留当前 NPC 会话最近几轮对话。建议初始上限：

* 最近 6 轮对话。
* 只保留必要的 User / Assistant 内容。
* 切换 NPC 时隔离不同 NPC 的历史。
* 超出限制时删除最早的对话。

#### 五、测试验收

* 不同 NPC 能生成不同 Prompt。
* 不同玩家背包会影响 Prompt。
* 任务状态变化会影响 Prompt。
* 剧情变量可以传递给 AI。
* 历史消息按数量限制裁剪。
* 不会把 API Key 填进 Prompt。
* NPC 不会被允许突破知识边界。

预计新增测试：10–12 例。

**Git：** `feat:实现NPC人设与游戏上下文Prompt（W8D52）`

### Day 53 — 结构化 JSON 响应与解析

**目标：AI 返回的不只是普通字符串**

#### 一、为什么必须使用结构化输出？

普通 AI 响应（如「你好，我是遗迹守卫。」）我们只能拿到文本。但是游戏还需要知道：

* NPC 当前是什么情绪？
* 好感度变化是多少？
* 应该显示什么文本？
* 返回的数据是否有效？

所以规定 AI 输出 JSON。

#### 二、响应格式

计划使用：

```json
{
  "text": "你身上的徽章让我想起了过去。",
  "emotion": "suspicious",
  "favorabilityDelta": 2
}
```

字段定义：

| 字段 | 含义 | 约束 |
|---|---|---|
| text | NPC 回复 | 非空、长度受限 |
| emotion | 情绪 | 预定义枚举 |
| favorabilityDelta | 好感变化 | 限制在 -5 到 +5 |

情绪枚举：`Neutral`、`Happy`、`Angry`、`Sad`、`Suspicious`、`Surprised`。

#### 三、ResponseParser

新增 `LLMResponse.cs`、`ResponseParser.cs`。解析必须考虑：

* 正常 JSON。
* JSON 前后带 Markdown 代码块。
* 字段缺失。
* 空文本。
* 不合法情绪。
* 好感度超出范围。
* 完全无法解析的内容。
* AI 返回额外字段。

使用 Newtonsoft.Json，符合项目现有规范。

#### 四、重要安全设计

好感度不能由 AI 任意修改。AI 只提供一个建议值 `favorabilityDelta = 2`，游戏逻辑必须进行范围校验，并由游戏自己的系统决定是否接受和应用。

本周不允许 AI 通过 JSON 直接触发：

* 给玩家添加物品。
* 修改角色属性。
* 完成任务。
* 修改存档。
* 改变叙事图节点。

AI 是对话内容生成器，不是游戏规则执行器。

#### 五、测试验收

* 正常 JSON 成功解析。
* Markdown JSON 能正确处理。
* 空文本被拒绝。
* 非法情绪转换为 Neutral。
* 好感度被限制在 -5 到 +5。
* 无效 JSON 返回解析失败。
* 解析失败可以进入本地降级流程。

预计新增测试：12–15 例。

**Git：** `feat:实现LLM结构化响应与解析（W8D53）`

### Day 54 — AI 对话 UI 与现有叙事系统接入

**目标：第一次在游戏中与 NPC 自由对话**

#### 一、当天要解决的问题

前面几天的功能都在后台。今天让玩家真正使用它。但我们不会重新开发完整 `DialogueUI`。

现有系统：`NarrativePresenter`、`DialogueUI`、`ChoiceUI`、`EventBus` 全部保留。

#### 二、UI 设计

在现有对话 UI 基础上增加 AI 输入区域：

```
遗迹守卫
警惕 · 好感度 2
「你来这里做什么？这里不是普通人应该来的地方。」

玩家
我在寻找失踪的调查队成员。

遗迹守卫
「调查队……他们已经很久没有消息了。你最好小心北侧的封印。」

[ 输入你想说的话…… ]
```

UI 方向示意，不代表最终 Unity Prefab 的布局尺寸。

#### 三、计划新增

`AIInputPresenter.cs`、`DialogueTypewriter.cs`

| 文件 | 职责 |
|---|---|
| `AIInputPresenter` | 读取玩家输入；调用 `DialogueService`；展示等待状态；禁止请求过程中重复提交；展示 AI 返回结果；支持取消 |
| `DialogueTypewriter` | 逐字显示文本；支持立即显示完整文本；收到新消息时停止旧动画；对话关闭时清理运行状态 |

#### 四、与 NarrativePresenter 的集成方式

这里采用明确的模式：

* 传统剧情仍然由 `NarrativeExecutor` 执行。
* AI 动态对话由 `DialogueService` 执行。
* NPC 配置决定当前交互使用哪种对话模式。
* `NarrativePresenter` 负责协调现有剧情生命周期。
* AI 回复通过专门的结果接口返回，不伪装成 `NarrativeNode`。

这样不会破坏原有 Choice、Condition、Event 和 End 节点行为。

#### 五、Unity 操作

* 打开 `TestPlayground.unity`。
* 找到现有 Canvas 和 Dialogue UI。
* 复制现有对话区域布局，作为 AI 输入区域。
* 使用 `TMP_InputField` 创建玩家输入框。
* 创建发送按钮和等待提示。
* 将相关组件引用拖入 Inspector。
* 在遗迹守卫 NPC 上配置对应的 `NPCDialogueData`。

#### 六、测试验收

* 玩家可以输入文字。
* 点击发送后可以收到 AI 回复。
* 请求期间发送按钮禁用。
* 文本逐字显示。
* 可以跳过打字机动画。
* 关闭面板不会留下旧消息。
* 原有固定剧情对话仍然正常。

预计新增测试：8–10 例。

**Git：** `feat:接入AI动态对话UI（W8D54）`

### Day 55 — 请求取消、超时与离线降级

**本周最重要的稳定性工作。**

如果 AI 系统只能在网络正常时工作，它就不适合成为单机 RPG 的核心功能。

#### 一、失败场景

必须模拟：

| 场景 | 预期行为 |
|---|---|
| 无网络 | 使用本地回复 |
| API Key 错误 | 使用本地回复 |
| 请求超时 | 使用本地回复 |
| JSON 格式错误 | 使用本地回复 |
| 服务端错误 | 使用本地回复 |
| 玩家关闭对话 | 取消请求 |
| 玩家切换 NPC | 取消旧请求 |
| 连续点击发送 | 只允许一个有效请求 |

#### 二、FallbackDialogueProvider

新增 `FallbackDialogueProvider.cs`。每个 NPC 配置自己的备用回复。

例如：遗迹守卫 · 本地备用台词

* 「我现在没有时间与你交谈。」
* 「遗迹附近很危险，你最好尽快离开。」
* 「如果你想进入遗迹，先证明你的能力。」

无论 AI 服务是否可用，NPC 都能继续提供预设对话。

#### 三、取消请求的生命周期

重点解决以下问题：

```
玩家与守卫对话
       ↓
发出 AI 请求
       ↓
AI 尚未返回
       ↓
玩家关闭对话
       ↓
CancellationToken 取消
       ↓
旧请求不再更新 UI
```

这里还需要防止一个非常典型的 Bug：旧 NPC 的请求晚于新 NPC 的请求返回，导致旧回复显示在新 NPC 的对话框里。

解决方式是维护请求生命周期标识，并在接收结果时确认当前会话仍然有效。

#### 四、测试验收

* 超时能触发降级。
* 主动取消不会触发错误降级消息。
* 连续提交不会产生并发 UI 混乱。
* 切换 NPC 后旧请求不能污染新对话。
* 断网情况下可以使用本地台词。
* 本地台词仍能通过现有 Dialogue UI 显示。
* 原有固定剧情不受影响。

预计新增测试：12–15 例。

**Git：** `feat:完善LLM取消机制与离线降级（W8D55）`

### Day 56 — 集成测试、Play Mode 验收与本周收官

**目标：P8 动态对话 V1 完成**

这一天不再堆新功能，重点是把前六天的模块真正组合起来，验证整个游戏流程。

#### 一、自动化测试

计划覆盖以下模块：

| 测试模块 | 核心内容 |
|---|---|
| Config | 配置读取与缺失处理 |
| Client | 请求构造与异常 |
| PromptBuilder | 上下文完整性 |
| ResponseParser | JSON 校验 |
| DialogueHistory | 历史管理 |
| DialogueService | 成功、失败与取消 |
| Fallback | 本地降级 |
| UI | 输入状态与显示逻辑 |

测试网络请求时，使用可替换的测试传输层或模拟响应，不依赖真实 API 才能通过自动化测试。

#### 二、Play Mode 完整验收流程

* 进入 `TestPlayground`：正常加载场景，Console 无报错。
* 靠近遗迹守卫：交互提示正常显示，按 E 开始交互。
* 选择 AI 对话模式：打开动态对话 UI，显示 NPC 人设。
* 输入自由文本：玩家输入问题，AI 返回 JSON 格式响应。
* 验证游戏上下文：改变背包或任务状态，再次对话，检查 Prompt 是否反映新状态。
* 验证连续对话：连续进行多轮交谈，检查历史记录和 NPC 身份隔离。
* 断网测试：禁用网络，确认本地预设回复正常出现。
* 传统剧情回归：与原有固定剧情 NPC 交互，验证 Choice 和 ESC 取消。
* 存档系统回归：保存、退出、重新进入、读取，确认 P7 不受影响。

#### 三、最终验收标准

* 至少一个 NPC 完成真实 AI 动态对话。
* 支持 OpenAI 兼容接口。
* 支持 Ollama 兼容接口。
* NPC 人设和游戏上下文能够影响回答。
* AI 输出结构化 JSON。
* 情绪和好感度变化经过校验。
* 玩家可以连续多轮自由输入。
* 有对话历史上限。
* 请求超时和取消有效。
* 离线降级正常。
* 传统叙事系统没有被破坏。
* P7 存档功能没有回归问题。
* EditMode 测试全部通过。
* Play Mode 完整流程通过。
* 密钥和本地配置没有误提交。

**Git：** `feat:完成P8 LLM动态对话系统V1（W8D56）`

---

## 四、本周技术红线

这部分我会在整个 Week 8 开发过程中严格把关。

### 4.1 不让 LLM 直接控制游戏

AI 只生成对话内容。如果 AI 返回：

```json
{
  "action": "give_item",
  "itemId": "ancient_key"
}
```

游戏必须忽略它，不能因为模型输出了 JSON 就执行游戏操作。

未来如果要实现 AI 触发游戏事件，必须经过白名单、参数验证和独立业务规则层。本周不做。

### 4.2 不破坏 NarrativeExecutor

当前执行器负责：`Start`、`Dialogue`、`Choice`、`Condition`、`Event`、`Jump`、`End`。

本周不改变其节点执行规则，不让 AI 生成未经验证的节点 ID，也不允许 AI 动态篡改 `NarrativeGraphData`。

### 4.3 不修改 P7 存档结构

本周的对话历史先作为运行时短期数据。不修改：`SaveData`、`PlayerSaveData`、`InventorySaveData`、`QuestSaveData`、`NarrativeSaveData`。

如果未来要保存 NPC 好感度和长期 AI 记忆，单独规划存档版本升级。

### 4.4 网络与资源管理

* 使用 `HttpClient`。
* 使用 `async Task`。
* 使用 `CancellationToken`。
* 8 秒超时。
* 不阻塞主线程。
* 不在后台线程直接更新 Unity UI。
* 不泄漏 API Key。
* 不在 `Update()` 中创建网络请求。

### 4.5 不引入未经批准的依赖

严格遵守 `AGENTS.md`。目前不安装额外 Unity Package，不引入第三方 AI SDK，不为了实现动态对话更换 UI 框架。

---

## 五、每周工作量与测试预算

这是一份预估预算，不是为了凑测试数量而设置的硬指标。

| 日期 | 新增测试预估 | 核心交付 |
|---|---|---|
| Day 50 | 6–8 | 配置与 DTO |
| Day 51 | 8–10 | HTTP Client |
| Day 52 | 10–12 | Prompt 与上下文 |
| Day 53 | 12–15 | JSON 解析 |
| Day 54 | 8–10 | UI 集成 |
| Day 55 | 12–15 | 降级与取消 |
| Day 56 | 回归与补测 | 集成验收 |
| **总计** | **56–70 左右** | **P8 V1** |

测试总数以真实覆盖的逻辑分支为准，不会为了达到预估数字添加无意义测试。

---

## 六、Week 8 Git 提交规划

| 日期 | Commit Message |
|---|---|
| Day 50 | `feat:建立LLM架构与配置系统（W8D50）` |
| Day 51 | `feat:实现LLM HTTP通信客户端（W8D51）` |
| Day 52 | `feat:实现NPC人设与游戏上下文Prompt（W8D52）` |
| Day 53 | `feat:实现LLM结构化响应与解析（W8D53）` |
| Day 54 | `feat:接入AI动态对话UI（W8D54）` |
| Day 55 | `feat:完善LLM取消机制与离线降级（W8D55）` |
| Day 56 | `feat:完成P8 LLM动态对话系统V1（W8D56）` |

每天仍然按照我们的既定流程：

* 我先检查仓库中相关文件。
* 讲解当天知识点和架构。
* 分小步提供完整代码。
* 你在 Unity 中操作。
* 编译、测试、修复。
* 达到里程碑后提交。
* 你确认 Push 成功后，我再检查 GitHub。

---

## 七、Week 8 完成后，项目会达到什么程度？

Narrative Echoes · 项目能力进度：

| 阶段 | 内容 | 状态 |
|---|---|---|
| P1–P5 | 游戏运行时系统 | 已完成 |
| P6 | GraphView 叙事编辑器 | 已完成 |
| P7 | 存档系统 | 已完成 |
| P8 | LLM 动态对话 | 本周目标 |

最终作品集亮点：

* 数据驱动 RPG 运行时系统。
* 自研 GraphView 可视化叙事编辑器。
* JSON 多槽位存档和两阶段恢复。
* OpenAI 兼容 API 与本地模型接入。
* NPC 人设、上下文感知与动态对话。
* 超时、取消、离线降级和异常保护。

完成后，你的作品集就不仅仅是一个带 AI 聊天框的 Unity 游戏，而是一个把传统确定性叙事和生成式 AI 结合起来的游戏客户端项目。

---

## 八、我对本周开发顺序的最终决定

我建议严格按照 Day 50 → Day 56 顺序执行，不提前开发 UI，也不先把 AI 接口塞进 NPC。

有三个原因：

* **先建立边界，再接网络。** 否则后期容易让网络、叙事、UI 互相耦合。
* **先让请求稳定，再让 AI 理解世界。** 先确认 HTTP 通信、取消和异常处理的基础。
* **先完成结构化响应，再进入 UI。** 不让 UI 依赖未经校验的模型输出。

还有一个重要决定：Day 50 开始时，我会先检查现有 `NarrativePresenter`、`GameContext`、`NPCInteractable`、`DialogueUI` 和场景 NPC 配置的完整代码，再根据实际情况确定接入点，不会直接照搬一套网上的 Unity AI 教程。

**Week 8 的正式起点：Day 50 — LLM 架构设计与配置系统。**

本次计划先作为开发基线，不提前修改仓库。开始 Day 50 时，再根据当前仓库实际内容逐个文件落实。

---

## 九、每日实际结果与周末复盘（已完成，2026-12-28）

> 每日实际交付已归档于本节；详细验收记录见 `docs/Week8_Day51.md`、`docs/Week8_Day53.md`、`docs/Week8_Day54_TestReport.md`、`docs/Week8_Day56_TestReport.md`。

### 9.1 每周汇总

| 项目 | 实际结果 |
|---|---|
| 本周完成天数 | 7 / 7（Day 50–56） |
| 新增运行时代码 | `Runtime/LLM/` 22 个脚本、2624 行（含 `AIInputPresenter` 498 行、`DialogueTypewriter` 157 行）；`NPCInteractable` 增加 AI 对话分支；4 份 NPC 人设资产（`NPCDialogueData_Yan/Zhuo/Lan/Ya`）；`TestPlayground.unity` 新增 AI 对话面板、AI Dialogue Manager、4 个 AI NPC 与 1 个固定对话回归 NPC |
| 新增测试数量 | 115 例（10 个测试类 + 1 个测试支撑类；EditMode 492 → 607） |
| 测试通过数量 | Unity EditMode **607 / 607** 全绿（2026-12-28 00:22 用户确认）；离线全量编译 0 错 0 警；LLM 测试 harness 55 / 55（Day55） |
| AI 动态对话端到端测试 | 通过：本机 Ollama `qwen2.5:7b` 真实请求，4 名 NPC（砚 / 灼 / 澜 / 芽）全部走真实模型；上下文、多轮隔离、断网 / 超时 / 取消、普通与叙事剧情、P7 存档回归均通过（Day56 手动验收 6 / 6） |
| 发现的主要 Bug | 7 项：配置文件名与运行时约定不一致、初版网络实现不合规、解析器校验过宽、7B 模型忽略 JSON-only 指令、取消状态死代码、代次 0 有效、离线降级缺失；另有打字机速度缺陷未修（见 §9.6） |
| 解决方式 | 逐项修复并补测试：重写为 HttpClient 版 `LLMClient`、严格白名单与长度上限、增加 `response_format` JSON 模式、修正取消状态与代次判定、接入 `FallbackDialogueProvider`（详见 §9.6） |
| 未完成任务 | 打字机逐字显示未接入 `AIInputPresenter`；Day56 计划表中 `DialogueService` / `UI` 的自动化集成测试未补齐；好感度持久化与长期记忆不在 V1 范围 |
| 技术债 | 10 项，见 §9.7（与 `docs/Week8_Day56_TestReport.md` §6 一致） |
| Git 提交记录 | Week 8 共 8 次提交（Day50–56，Day53 含 1 次修复），99 个文件变更、+8530 / -510 行（含 `.meta`、场景 YAML、资产与文档）；明细见 §9.5 |

### 9.2 每日记录

| 日期 | 完成内容 | 测试结果 | 备注 |
|---|---|---|---|
| Day 50 | LLM 配置系统、Provider 枚举、请求 / 响应 / 消息 DTO、NPC 人设 ScriptableObject（`LLMConfig`、`LLMProviderType`、`LLMRequest`、`LLMResponse`、`LLMChoice`、`LLMMessage`、`NPCDialogueData`） | Unity 编译通过；配置 / DTO 套件建立（最终 `LLMConfigTests` 15 例 + `LLMResponseTests` 5 例） | 提交 `97587fd`（14 文件 +457 / -0） |
| Day 51 | `HttpClient` 版 `LLMClient` 重写与拆文件、配置双路径（StreamingAssets 优先 → persistentDataPath 回退）、可注入 `HttpMessageHandler` 测试桩 | EditMode **522 / 522**；新增 15 例（Client 5 + Error 5 + Config 路径 5）；本机 Ollama + mock 7 项 HTTP 场景复测通过 | 提交 `e48ea9f`（22 文件 +1519 / -19）；修复 `llm_config.ollama.json` 文件名问题并补 `.gitignore` |
| Day 52 | 4 份 NPC 人设资产（Yan / Zhuo / Lan / Ya）；`PromptBuilder` 拼装人设边界 + 游戏上下文（属性 / 背包 / 任务 / 剧情变量）+ 历史 | Prompt 检查 50 / 50 项通过（4 份人设边界 + 4 条通用行为约束） | 提交 `446c318`（21 文件 +1178 / -0） |
| Day 53 | 结构化 `DialogueEmotion` / `LLMDialogueResponse` / `LLMResponseParser`；`PromptBuilder` 追加 JSON 输出指令；修复严格情绪白名单与 `text` 500 字上限 | 解析器 37 例、`PromptBuilderTests` 10 例通过；补 9 例回归测试 | 提交 `b9bd87f`（9 文件 +417 / -1）与 `6192797`（5 文件 +294 / -11，含 `Week8_Day53.md`） |
| Day 54 | 独立 AI 对话面板、`AIInputPresenter`、`DialogueTypewriter`、`AIDialogueRequestedEvent`、`LLMDialogueService`、`LLMResponseFormat`（Ollama JSON 模式）；`NPCInteractable` AI 分支；场景新增面板 / Manager / `NPC_Yan` | 离线编译 0 错 0 警；场景校验通过；手动验收 7 项 AI 流程 + 3 项兼容性 + 3 条架构约束通过 | 提交 `7504cc6`（15 文件 +3447 / -384，含 `Week8_Day54_TestReport.md`） |
| Day 55 | 请求代次隔离（`DialogueRequestGeneration`）、独立 CTS 与取消状态修正、`DialogueHistory` 加锁 + `TryAddCompletedTurn` 原子提交、`FallbackDialogueProvider` 离线降级接入 | EditMode **607 / 607**（2026-12-28 00:22 确认全绿）；新增 20 例（Generation 7 + Fallback 7 + History 6）；harness 55 / 55 | 提交 `2e9d89e`（12 文件 +680 / -95） |
| Day 56 | 场景新增 `NPC_Zhuo` / `NPC_Lan` / `NPC_Ya`（AI）与 `NPC_Plain`（固定对话回归）；执行六项手动验收；补齐 Day56 测试报告与本复盘 §9 | 场景校验 ALL CHECKS PASSED（621 → 645 文档）；EditMode 607 / 607；手动验收 6 / 6 通过 | 场景提交 `0afed0f`（1 文件 +538 / -0）；文档提交 `docs:补齐Day56测试报告与Week8复盘（W8D56）` |

### 9.3 最终验收核对

| # | 验收标准 | 结果 | 证据 |
|---|---|---|---|
| 1 | 至少一个 NPC 完成真实 AI 动态对话 | ✅ 通过 | 4 个 AI NPC 经本机 Ollama `qwen2.5:7b` 真实请求成功（Day56 手动验收） |
| 2 | 支持 OpenAI 兼容接口 | ✅ 通过 | `/chat/completions` + `response_format`；`LLMClientTests` 7 例、`LLMClientErrorTests` 5 例 |
| 3 | 支持 Ollama 兼容接口 | ✅ 通过 | 本地配置 `http://127.0.0.1:11434/v1` 实测；`llm_config.json` 未入库 |
| 4 | NPC 人设和游戏上下文能够影响回答 | ✅ 通过 | `PromptBuilderTests` 10 例；手动验收：拾取前后背包 / 任务上下文回复变化 |
| 5 | AI 输出结构化 JSON | ✅ 通过 | `LLMResponseParserTests` 37 例；Ollama JSON 模式 |
| 6 | 情绪和好感度变化经过校验 | ✅ 通过 | 情绪枚举名白名单、`favorabilityDelta` 仅 -5..5 整数；仅展示不改游戏状态 |
| 7 | 玩家可以连续多轮自由输入 | ✅ 通过 | `DialogueHistoryTests` 14 例；手动验收多轮记忆通过 |
| 8 | 有对话历史上限 | ✅ 通过 | `DialogueHistory.MaxTurns = 6`，按 NPC 隔离；手动切换 NPC 不串话 |
| 9 | 请求超时和取消有效 | ✅ 通过 | `LLMClientErrorTests`；手动验收断网 / 超时 / 取消语义正确 |
| 10 | 离线降级正常 | ✅ 通过 | `FallbackDialogueProviderTests` 7 例；手动验收触发本地备用回复 |
| 11 | 传统叙事系统没有被破坏 | ✅ 通过 | 普通 NPC 固定对话、`TestNPC` 叙事 Choice 与 ESC 手动回归通过 |
| 12 | P7 存档功能没有回归问题 | ✅ 通过 | 保存 → 退出 → 重进 → 读取手动回归通过 |
| 13 | EditMode 测试全部通过 | ✅ 通过 | 607 / 607（2026-12-28 00:22） |
| 14 | Play Mode 完整流程通过 | ✅ 通过 | Day56 六项手动验收全部通过 |
| 15 | 密钥和本地配置没有误提交 | ✅ 通过 | 远端 `StreamingAssets` 仅 `llm_config.example.json`；`llm_config.json` 及 `.meta` 已忽略，`apiKey` 为空 |

### 9.4 Week 8 前的场景 UI 整理记录（已完成，2026-12-27）

> 本阶段不属于 P8 交付内容，记录在此便于 Week 8 接入时追溯 UI 契约与提交。

| 日期 | 完成内容 | 验证结果 | 提交 |
|---|---|---|---|
| UI Day 1 | Canvas 重排为 `HUDRoot` / `NarrativeRoot` / `WindowRoot` / `CombatRoot` / `BattleControllerHost`；新增 `WindowManager`（I 背包 / J 任务 / Tab 存档互斥、ESC 分层关闭、对话/战斗/结算时拒绝打开、系统按钮入口）、`BattleTriggerInteractable`（E 交互测试敌人开战）、`UIWindowStateChangedEvent`、`BattleExitedEvent`；`BattleInputPresenter` 拆常开宿主与视觉层、去自动开战、状态中文化、终态显示重开/离开；`PlayerMovement` / `InteractionDetector` 接入窗口锁与战斗暂停；删除 `SaveMenuToggle`；`CharacterStatsTestInput` 改 F1–F4 | Play 验收通过（曾修复 `BattlePanel` 误挂宿主导致常驻，已改挂 `CombatRoot`）；离线编译 0 错 0 警 | `dbea2ff` |
| UI Day 2 | 统一配色（面板 `#171B24` / 次级 `#252C38` / 金色 `#D6AD62` / 正文 `#F0E8D8` / 次要 `#A9B0BC` / HP `#C94C4C` / MP `#4B8FD8`）与 CanvasScaler Match 0.5；HUD 血蓝条 + `CharacterStatsUI._hpFill/_mpFill`；`InventorySlotView` 可点击选中、`InventoryUI` 右侧详情；背包/任务 760×560 深色面板、任务左右分栏与金色提交按钮；系统按钮与关闭按钮统一深色 ColorBlock | Play 验收通过；离线编译 0 错 0 警 | `ef118f8` |
| UI Day 3 | `HUDEnemy` 顶部居中敌人卡片（名称 + HP/MP 条）；`BattlePanel` 底部 780×270；`DialoguePanel` 1400×196 金色说话人 + 换行正文 + 空格提示；`ChoicePanel` 深遮罩与纵向选项；`SaveMenuPanel` 1040×680 居中卡片、返回按钮、全屏确认卡片；`SaveSlotView` 空/有效/损坏状态着色；改写 `SaveSlot.prefab` 与 `ChoiceButtonPrefab.prefab` | Play 验收通过；离线编译 0 错 0 警 | `a8af8a4` |
| UI Day 4 | 快捷键、互斥、ESC 分层与输入锁全链路审计（含存档确认弹窗 ESC 只取消、切窗时 `OnDisable` 取消待确认、窗口开关事件同步）；分辨率核算（见下表）；更新 `AGENTS.md` §7/§9/§12 与本文档；提交收尾 | Runtime + 全部 EditMode 测试离线编译 0 错 0 警；EditMode 用例未增删（492，待 Unity Test Runner 复跑）；待用户做 P1–P7 最终 Play 回归 | 本次文档提交 |

**分辨率核算（CanvasScaler Scale With Screen Size，参考 1920×1080，Match 0.5）**

| 屏幕 | scale | 逻辑画布 | 关键面板适配 |
|---|---|---|---|
| 1920×1080（16:9） | 1.000 | 1920×1080 | 基准 |
| 1920×1200（16:10） | 1.054 | 1822×1138 | 对话框 1400 宽、存档卡 1040×680、战斗面板 780×270 均有余量 |
| 1280×1024（5:4） | 0.795 | 1610×1288 | 逻辑宽度最小 1610 > 对话框 1400；高度充足 |
| 1024×768（4:3） | 0.616 | 1662×1247 | 背包/任务 760×560 左上锚定，对话框 1400、存档卡 1040 均容纳 |
| 2560×1080（21:9） | 1.155 | 2217×935 | 逻辑高度最小 935：存档卡 680 居中上下各留 127、战斗面板 270 底边距 28、对话框 196 底边距 40、敌人卡片顶边距 20 均不裁切 |

**Week 8 接入注意**：`WindowManager.Update` 直接读取 `Keyboard.current` 的 I/J/Tab/ESC。Day 54 在对话区域嵌入自由输入框（TMP_InputField）后，需在输入框聚焦时让快捷键让位（例如让 `WindowManager` 检测 `EventSystem.current.currentSelectedGameObject` 上的输入框）；当前阶段无输入框故未实现。

**遗留**：`BattleInputPresenter` 397 行、`SaveMenuPresenter` 473 行超 300 行建议后续拆分；P1–P7 完整 Play 回归待用户在 Day 50 前人工确认。


### 9.5 Week 8 Git 提交记录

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
| 2026-12-28 | 本次文档提交 | `docs:补齐Day56测试报告与Week8复盘（W8D56）` | `docs/Week8_Day56_TestReport.md`、`docs/Week8_Retro.md` |

说明：一周 8 次功能提交合计 99 个文件变更、+8530 / -510 行（包含 `.meta`、场景 YAML、资产与文档，不等于纯 C# 代码行）。`git push` 受代理 SSL `unexpected eof` 影响，统一经 GitHub API 推送并对齐本地引用，上表 SHA 为远端 `main` 实际提交。Day56 计划中的提交信息为 `feat:完成P8 LLM动态对话系统V1（W8D56）`，实际拆为场景提交 `0afed0f` 与本次文档提交。

### 9.6 主要 Bug 与修复

| # | 问题 | 定位与修复 |
|---|---|---|
| 1 | 运行时警告 `LLM 配置加载失败：未找到 LLM 配置文件`（`TryLoad=False`） | `Assets/StreamingAssets/` 实际放了 `llm_config.ollama.json`，与约定的 `llm_config.json` 不一致；改名恢复，并在 `.gitignore` 补 `llm_config.json.meta` |
| 2 | Day51 初版 LLM 网络实现使用 `UnityWebRequest`、单文件多类型、`async void`，违反架构红线 | 重写为 `HttpClient` 版 `LLMClient`，每类一文件，`async Task`，拆出错误类型 / 异常 / 响应 DTO，构造函数支持注入 `HttpMessageHandler` 测试桩 |
| 3 | 解析器情绪校验过宽（`Enum.TryParse` 接受 `"3"`、`"Happy, Sad"`），`text` 无长度上限 | 改为 `Enum.GetNames` 白名单（忽略大小写）、`MaxTextLength = 500`、先 `Trim()` 再校验，补 9 例回归测试 |
| 4 | 本机 `qwen2.5:7b` 忽略“只输出 JSON”的 Prompt 指令返回纯文本，报 `Response is not valid JSON.` | 新增 `LLMResponseFormat`，请求体加入 `response_format: {"type":"json_object"}`（实测 3 组输入均返回合法三字段 JSON）；本地 `maxTokens` 128 → 384 避免中文 JSON 被截断（仅本地配置，不入库） |
| 5 | 场景缺少 AI 对话面板与 AI NPC 实例，无法验收 | 用脚本写入 `AIDialoguePanel`、`AI Dialogue Manager`、`NPC_Yan`（Day54），Day56 再补 `NPC_Zhuo` / `NPC_Lan` / `NPC_Ya` / `NPC_Plain`，每次均校验文档与引用 |
| 6 | Day55 取消后状态停在“正在取消请求……”（OCE 分支中 `IsCurrentRequest` 因 `!token.IsCancellationRequested` 永为 false）、`DialogueRequestGeneration.IsCurrent(0)` 返回 true、离线降级未实现 | `CancelRequest` 直接落最终状态“对话请求已取消。”、OCE 分支只吞异常不降级；`IsCurrent(0)` 永无效化并补测试；新增 `FallbackDialogueProvider` 并在失败 / 未初始化 / 上下文获取失败时展示本地备用回复（不写历史、不改状态） |
| 7 | `DialogueTypewriter.TypeRoutine` 尾判 `if (_maxVisible < i)` 使速度退化为每帧 1 字（**未修**） | 已记录为技术债 #2；同时该类尚未接入 `AIInputPresenter`，需在 V2 修正并接入 |

### 9.7 遗留技术债与后续计划

| # | 技术债 | 影响 | 建议处理时机 |
|---|---|---|---|
| 1 | `AIInputPresenter.cs` 498 行，超出 300 行拆分建议 | 展示与请求生命周期耦合 | 下一阶段拆出展示层与请求会话层 |
| 2 | `DialogueTypewriter` 未接入且速度 bug | 计划中的逐字显示 / 跳过动画未生效 | 接入回复展示并改为时间累加式逐字显示，补测试 |
| 3 | 服务层 / UI 自动化集成测试缺失（`LLMDialogueService` 无法注入桩 client） | 失败 / 超时 / 取消的 service 级行为仅靠手动验收 | 增加可注入 `LLMClient` 的构造重载并补测试 |
| 4 | Prompt 任务上下文无目标进度；剧情变量注入缺专项用例 | 模型无法准确回答任务进度 | 扩展 `AppendQuests` 并补 PromptBuilder 测试 |
| 5 | 好感度 / 情绪不落库；历史仅会话内存，不随存档 | 退出或读档后记忆丢失 | P8 V2 规划 `SaveData` 版本升级与旧档迁移 |
| 6 | 解析器超范围拒绝 vs DTO `ClampFavorabilityDelta` 策略不一致 | 不同入口语义不同 | 统一策略并补文档 |
| 7 | 解析器错误文案为英文 | 与中文日志 / 状态不统一 | 统一中文或错误码 + 映射 |
| 8 | `response_format` 硬编码开启 | 不支持 JSON 模式的服务会 400 降级 | 配置增加 `useJsonMode` 开关 |
| 9 | `LLMConfig` 以 `File.ReadAllText` 读 StreamingAssets | Android 平台读取失败 | 跨平台验收前做平台适配 |
| 10 | `PromptBuilder` 286 行接近阈值；场景验收 NPC 仅测试用途 | 正式关卡需替换并清理 | 正式关卡整理时处理；必要时拆 `GameContextFormatter` |
