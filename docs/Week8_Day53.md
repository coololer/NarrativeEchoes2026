# Week 8 · Day 53 — 结构化 JSON 响应与解析

> 日期：2026-12-27
> 阶段：P8 LLM 动态对话系统 · Day 53
> 状态：已实现并通过验证（情绪严格白名单、`text` 500 字上限、解析器 37 例通过）

---

## 一、当天目标与交付摘要

Day 52 已经能让 NPC 带着人设与游戏上下文生成回答；Day 53 把「回答」升级为**受约束的结构化 JSON**：模型只能返回 `text`、`emotion`、`favorabilityDelta` 三个字段，由游戏侧解析并校验，任何超出约束的输出都按解析失败处理，不修改任何游戏状态。

本次交付：

- `DialogueEmotion.cs`：对话表达情绪枚举（6 个值，仅表现层）；
- `LLMDialogueResponse.cs`：结构化对话结果 DTO（`text` / `emotion` / `favorabilityDelta`）；
- `LLMResponseParser.cs`：从模型文本中解析并校验 JSON，失败时返回错误标识与说明（当前错误文案为英文，见 §4）；
- `PromptBuilder.cs`：在 System Message 末尾追加 `ResponseFormatInstruction`，要求只输出三字段 JSON；
- `LLMResponseParserTests.cs`：16 个测试方法、展开 **37 例** 用例；
- `PromptBuilderTests.cs`：新增 1 例校验 System Message 包含结构化输出约束（该套件共 10 例）。

> 初版代码随 `b9bd87f feat:实现LLM结构化响应与解析（W8D53）` 提交并推送；本轮修复（情绪严格校验、`text` 长度上限）及测试、本文件为其补充。

---

## 二、响应契约

### 1. 期望的模型输出

```json
{
  "text": "你身上的徽章让我想起了过去。",
  "emotion": "Curious",
  "favorabilityDelta": 2
}
```

### 2. 字段约束

| 字段 | 类型 | 约束 | 解析失败处理 |
|---|---|---|---|
| `text` | JSON string | 先去首尾空白（`Trim`）；非空；长度 ≤ `LLMResponseParser.MaxTextLength`（**500**） | 非字符串 / 空 / 超长 → 拒绝 |
| `emotion` | JSON string | 去空白后必须**严格等于** `DialogueEmotion` 某个枚举名（忽略大小写）：`Neutral`、`Happy`、`Sad`、`Angry`、`Curious`、`Afraid` | 缺失 / 非字符串 / 未知值 / 数字字符串 / 逗号组合 → 拒绝 |
| `favorabilityDelta` | JSON integer | 必须为整数；范围 `-5..+5`（含边界） | 缺失 / 非整数（`2.0`、`"2"`、`null`、`true`）/ 超范围 / 超 int 范围 → 拒绝 |
| 其他字段 | 任意 | 忽略并接受（不会映射到任何状态） | 不视为错误 |

> 注：`LLMDialogueResponse` 构造函数另有 `ClampFavorabilityDelta(-5..5)` 兜底；解析器本身是「超范围即拒绝」，二者策略不一致，属遗留项（见 §7）。

---

## 三、类型职责

| 类型 | 文件 | 行数 | 职责 |
|---|---|---|---|
| `DialogueEmotion` | `Runtime/LLM/DialogueEmotion.cs` | 15 | 枚举：`Neutral=0 / Happy=1 / Sad=2 / Angry=3 / Curious=4 / Afraid=5`，只用于表现层 |
| `LLMDialogueResponse` | `Runtime/LLM/LLMDialogueResponse.cs` | 48 | 承载 `Text` / `Emotion` / `FavorabilityDelta` 的只读 DTO，不具备修改游戏状态的权限 |
| `LLMResponseParser` | `Runtime/LLM/LLMResponseParser.cs` | 179 | 静态 `TryParse(string json, out LLMDialogueResponse response, out string error)`；去 markdown 围栏、Newtonsoft `JObject` 解析、字段类型与范围校验 |
| `PromptBuilder` | `Runtime/LLM/PromptBuilder.cs` | 286 | 在 `BuildSystemPrompt` 末尾追加 `ResponseFormatInstruction`；本次仅追加格式约束，不改变原有身份/边界/行为约束 |

---

## 四、解析流程与错误映射

```
TryParse(json, out response, out error)
  → json 为 null / "" / 空白        → error = "Response JSON is empty."
  → RemoveMarkdownCodeBlock(json)   // 仅当以 ``` 开头、有换行且存在闭合围栏时剥离
  → JObject.Parse(normalizedJson)
       JsonException / 其他异常     → "Response is not valid JSON." / "Unexpected error while parsing LLM response."
  → root["text"]
       缺失或非 String             → "Field 'text' is missing or invalid."
       Trim 后长度为 0             → "Field 'text' cannot be empty."
       Trim 后长度 > 500           → "Field 'text' exceeds maximum length of 500."
  → root["emotion"]
       缺失或非 String             → "Field 'emotion' is missing or invalid."
       TryParseEmotion 失败        → "Field 'emotion' contains an unknown value."
  → root["favorabilityDelta"]
       缺失或非 Integer            → "Field 'favorabilityDelta' is missing or invalid."
       Value<int> 溢出             → "Field 'favorabilityDelta' is outside integer range."
       < -5 或 > 5                 → "Field 'favorabilityDelta' must be between -5 and 5."
  → 构造 LLMDialogueResponse，返回 true（error 为空串）
```

情绪严格解析规则（`TryParseEmotion`）：

- 先 `Trim`；
- 遍历 `Enum.GetNames(typeof(DialogueEmotion))`，用 `StringComparison.OrdinalIgnoreCase` 精确比对枚举名；
- 不使用 `Enum.TryParse`，因此**拒绝** `"3"`、`"0"`、`"-1"` 等数字字符串，也**拒绝** `"Happy, Sad"` / `"Happy,Sad"` 这类组合字符串（旧实现会把它们当成合法值，`"Happy, Sad"` 还会因 `1|2=3` 被解析成 `Angry`）。

Markdown 围栏的已知边界（可接受降级）：

- 支持 ```` ```json\n{...}\n``` ````（含 CRLF）；
- 以下情况会返回 `Response is not valid JSON.`，由上层走降级：单行 ```` ```json {...}``` ````、围栏前带解释文字、无闭合围栏。

---

## 五、Prompt 约束（ResponseFormatInstruction）

`PromptBuilder.BuildSystemPrompt` 结尾追加的 `ResponseFormatInstruction` 明确要求：

- 只输出一个合法 JSON 对象，不要 Markdown 代码块、不要 JSON 前后解释、不要注释；
- 只包含三个字段：`text`（非空字符串，Trim 后最多 500 字符）、`emotion`（`Neutral, Happy, Sad, Angry, Curious, Afraid` 之一，无强情绪用 `Neutral`）、`favorabilityDelta`（整数，`-5..5`，无明显理由用 `0`）；
- 不输出额外字段、不输出 `null`。

说明：

- 该段为英文，位于中文 System Message 末尾，属现状；格式指令与解析器约束保持一致；
- `text` 的 500 上限在 Prompt 文案中为字面量，与 `LLMResponseParser.MaxTextLength` 需同步（改常量时记得同步文案）。

---

## 六、安全设计

- 解析器**只**返回数据对象，不访问 `EventBus` / `GameContext`，不修改角色属性、背包、任务、存档或叙事图；
- `favorabilityDelta` 只是模型给出的**建议值**，经解析器范围校验后由后续游戏逻辑决定是否接受与应用（Day 54+ 接入时实现）；
- 额外字段被忽略，模型无法通过多加字段触发任何游戏操作；
- 解析失败（任何原因）统一返回 `false` + 非空 `error` + `response == null`，由上层走本地备用回复，不把未校验文本直接展示或写入状态；
- 所有异常在 `TryParse` 内部吞掉并转成错误文案，不向调用方抛出（`JsonException`、整数溢出、未知异常均已覆盖）。

---

## 七、测试与验证

### 1. `LLMResponseParserTests`（16 方法 / 37 例）

| 测试方法 | 展开用例数 | 覆盖点 |
|---|---|---|
| `TryParse_ValidJson_ShouldReturnResponse` | 1 | 正常三字段 JSON |
| `TryParse_MarkdownJson_ShouldReturnResponse` | 1 | ```` ```json ```` 围栏包裹 |
| `TryParse_EmptyInput_ShouldFail` | 3 | `null` / `""` / 空白 |
| `TryParse_InvalidJson_ShouldFail` | 3 | 非 JSON / 非法对象 / 截断 JSON |
| `TryParse_MissingField_ShouldFail` | 3 | 分别缺少三个字段 |
| `TryParse_EmptyText_ShouldFail` | 2 | `""` / `"   "` |
| `TryParse_UnknownEmotion_ShouldFail` | 3 | `Unknown` / `Love` / 空串 |
| `TryParse_NumericOrCombinedEmotion_ShouldFail` | 5 | `"3"`、`"0"`、`"-1"`、`"Happy, Sad"`、`"Happy,Sad"` |
| `TryParse_TextAtMaxLength_ShouldSucceed` | 1 | 恰好 500 字符通过 |
| `TryParse_TextExceedsMaxLength_ShouldFail` | 1 | 501 字符拒绝 |
| `TryParse_PaddedText_ShouldTrim` | 1 | 首尾空白 Trim 后返回 |
| `TryParse_EmotionCaseInsensitive_ShouldSucceed` | 1 | `"curious"` 忽略大小写 |
| `TryParse_FavorabilityOutOfRange_ShouldFail` | 4 | `-6 / 6 / 100 / -100` |
| `TryParse_InvalidFavorabilityType_ShouldFail` | 4 | `"2"` / `2.5` / `null` / `true` |
| `TryParse_FavorabilityBoundary_ShouldSucceed` | 3 | `-5 / 0 / 5` 边界通过 |
| `TryParse_FailedParsing_ShouldReturnNullResponse` | 1 | 失败时 `response == null` |

### 2. `PromptBuilderTests`（10 例，新增 1 例）

- 新增 `BuildMessages_ShouldIncludeStructuredResponseFormat`：断言 System Message 含 `Response Format`、`favorabilityDelta`、`at most 500 characters` 以及完整情绪枚举列表。

### 3. 验证记录

- Runtime + 全部 EditMode 测试源码离线编译：**0 错误 0 警告**；
- 临时 .NET NUnit Harness（引用同一批解析器源码与 NUnit 断言，非 Unity Test Runner）执行 `LLMResponseParserTests`：**37 / 37 通过**；
- 边界探针（真实解析器源码）：`"3"` 与 `"Happy, Sad"` 修复后均返回 `false`；1000 字 `text` 拒绝；500 字通过；前后空白的 `text` 返回 `"Hi"`；```` ```json {...}``` ```` 单行/带前置说明仍按预期失败；`2.0` 小数与超大整数正确拒绝；
- Unity Test Runner 全量 EditMode 待你在编辑器中实跑确认（本轮新增/修改的解析器与 Prompt 测试包含在内）。

---

## 八、偏离计划与遗留

1. **情绪枚举值与计划不同**：`docs/Week8_Retro.md` Day 53 写的是 `Neutral / Happy / Angry / Sad / Suspicious / Surprised`，实现为 `Curious / Afraid`。代码内部（枚举、Prompt 列表、解析器、测试）一致；按「更贴合四名 NPC 人设」保留，后续如改回需同步 `DialogueEmotion`、`PromptBuilder` 文案与测试。
2. **`favorabilityDelta` 两处策略不一致**：解析器拒绝 ±5 之外，但 `LLMDialogueResponse` 构造仍会静默 clamp。待决定是移除 clamp 还是抽取公共常量共用。
3. **错误消息为英文**：与 `LLMConfig` / `LLMClient` 的中文消息风格不一致；若 Day 54 要把 `error` 直接展示给玩家，需统一为中文。
4. **`text` 上限提示与常量需同步**：Prompt 中的 `500` 为字面量，修改 `LLMResponseParser.MaxTextLength` 时需同步修改 Prompt 文案。
5. **`PromptBuilder.cs` 已 286 行**：接近 300 行上限，后续再加 Prompt 段落前应先拆分模板。
6. **未清理旧 `LLMResponse` 命名混淆**：`LLMResponse` 仍是 Chat Completions 外层响应 DTO，`LLMDialogueResponse` 才是模型 JSON 负载；后续接入 `DialogueService` 时注意区分。
7. **尚未接入调用链**：`LLMResponseParser` 还未接入 `LLMClient` 返回内容与 `DialogueService`，按计划在 Day 54+ 完成。

---

## 九、文件与 `.meta` 清单

| 文件 | 行数 | `.meta` GUID | 说明 |
|---|---|---|---|
| `Assets/_Project/Scripts/Runtime/LLM/DialogueEmotion.cs` | 15 | `ae920b24660bf8f45b2f97db57e3f8d8` | 新增 |
| `Assets/_Project/Scripts/Runtime/LLM/LLMDialogueResponse.cs` | 48 | `1a41bc5b9dd3f0c4fb66815749b05f26` | 新增 |
| `Assets/_Project/Scripts/Runtime/LLM/LLMResponseParser.cs` | 179 | `8c99611124effdc41b7546f16bf2b42e` | 新增；本轮加入 `MaxTextLength`、`TryParseEmotion` |
| `Assets/_Project/Scripts/Runtime/LLM/PromptBuilder.cs` | 286 | `ed657dc3e40230546b6c823bc9142f14` | 修改；追加 `ResponseFormatInstruction`，补充 `text` 上限说明 |
| `Assets/_Project/Tests/Editor/LLMResponseParserTests.cs` | 212 | `82f0afc31e430924e8096b2ca9a7d897` | 新增；16 方法 37 例 |
| `Assets/_Project/Tests/Editor/PromptBuilderTests.cs` | 173 | `a391885d37e5c114d9af9658fed5afa4` | 修改；新增结构化格式断言 |
| `docs/Week8_Day53.md` | — | — | 本文档 |
