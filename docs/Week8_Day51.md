# Week 8 · Day 51 — HTTP 网络通信与模型调用

> 日期：2026-12-27
> 阶段：P8 LLM 动态对话系统 · Day 51
> 状态：已实现并通过验证；Unity EditMode 全量 522 例通过，本机 Ollama + mock 7 项 HTTP 场景复测通过

---

## 一、当天目标与交付摘要

Day 50 只落了配置与 DTO；Day 51 让 Unity 真正把 `LLMRequest` 发出去，把模型回复解析回 `LLMResponse`，并把配置错误、网络错误、超时、HTTP 状态码异常、非法响应统一归类为可识别的错误类型。

本次最终交付：

- 新增 `LLMClient`：基于 `HttpClient` + `async/await`，单个客户端复用 `HttpClient`，超时与取消都由 `CancellationToken` 控制；
- 拆分独立文件：`LLMClient.cs`、`LLMHttpErrorType.cs`、`LLMHttpException.cs`、`LLMResponse.cs`、`LLMChoice.cs`，每类一个文件；
- 统一配置路径约定：`StreamingAssets/llm_config.json` 为主，缺失时回退 `persistentDataPath/llm_config.json`；
- `LLMClient` 构造支持注入 `HttpMessageHandler`，测试用 `StubHttpMessageHandler` 覆盖全部 HTTP 分支；
- 新增 EditMode 测试：`LLMClientTests`（5 例）+ `LLMClientErrorTests`（5 例）+ `LLMConfigTests` 路径用例（5 例），共 15 例新增，预计全量 522 例；
- 临时 Editor 手测菜单（`LLMHttpSmokeTest` / `LLMOllamaSmokeTest`）均已从正式项目移除，不入库。

> 说明：上一版基于 `UnityWebRequest` 的实现及其 mock 手测记录已随本次重构废弃；最终交付以 `HttpClient` 版本为准。

---

## 二、配置路径约定

| 优先级 | 路径 | 用途 | 是否入库 |
|---|---|---|---|
| 1（主配置） | `Assets/StreamingAssets/llm_config.json`（运行时 `Application.streamingAssetsPath/llm_config.json`） | `LLMConfig.TryLoad` 优先读取 | 否，`.gitignore` 已忽略 |
| 2（回退） | `Application.persistentDataPath/llm_config.json` | 主配置缺失时读取；`TrySaveLocal` 写入位置 | 否，位于用户数据目录 |
| 模板 | `Assets/StreamingAssets/llm_config.example.json` | 不含密钥的示例配置 | 是 |

约定细则：

1. `LLMConfig.ConfigPath` 指向主配置 `StreamingAssets/llm_config.json`；`LLMConfig.LocalConfigPath` 指向回退 `persistentDataPath/llm_config.json`。
2. `TryLoad` 先查主配置；主配置不存在时再查回退配置；两处都不存在时返回默认配置并 `false`，不自动写文件。
3. 主配置存在但内容非法（空文件 / 非 JSON / 校验失败）时直接返回 `false` 并带出源路径，**不会静默改用回退配置**，避免掩盖配置错误。
4. `TrySaveLocal` 写入可写的回退路径；若主配置同时存在，读取仍以主配置为准。Editor 下开发时直接编辑/复制 `StreamingAssets/llm_config.json`，构建后无主配置时可用回退文件。
5. 使用 `TryLoadFromPaths(primaryPath, fallbackPath, out config, out error)` 可显式指定两条路径，供约定测试使用。
6. 仓库只保留 `llm_config.example.json`；不使用 `JsonUtility`，统一 Newtonsoft。

---

## 三、通信架构（最终落地）

### 1. 调用链

```
调用方（后续 DialogueService）
  → new LLMClient(config[, handler])
  → SendAsync(LLMRequest, CancellationToken)
      → 已释放检查 / cancellationToken.ThrowIfCancellationRequested()
      → config.Validate(out error)                     // 不合法直接 Configuration，不发起网络请求
      → request.Messages 非空校验                      // 否则 Configuration
      → JsonConvert.SerializeObject(request)           // Newtonsoft
      → POST {BaseUrl.TrimEnd('/')}/chat/completions
          Headers:
            Content-Type: application/json
            Accept: application/json
            Authorization: Bearer {ApiKey}             // 仅 OpenAICompatible 且 ApiKey 非空
      → HttpClient.SendAsync(ResponseContentRead, linkedToken)
          linkedToken = 调用方 CancellationToken + CancelAfter(TimeoutSeconds)
          HttpClient.Timeout = Timeout.InfiniteTimeSpan（由每次请求的 linkedToken 控制）
      → 非 2xx → LLMHttpException(Http, StatusCode)
      → 空响应 / 非 JSON / 无有效回复 → InvalidResponse
      → 调用方取消 → OperationCanceledException（保留调用方 token，不包装）
      → 超时 → LLMHttpException(Timeout)
      → 其他传输异常 → LLMHttpException(Network)
      → JsonConvert.DeserializeObject<LLMResponse>
      → response.TryGetContent(out content)            // choices[0].message.content 非空才通过
      → 返回 LLMResponse
```

### 2. 组件职责

| 类型 | 文件 | 职责 |
|---|---|---|
| `LLMClient` | `Runtime/LLM/LLMClient.cs` | 复用单个 `HttpClient`；序列化请求、设置头、发送 POST、超时/取消、错误归类、解析响应；`IDisposable` |
| `LLMHttpErrorType` | `Runtime/LLM/LLMHttpErrorType.cs` | `Configuration / Network / Timeout / Http / InvalidResponse` |
| `LLMHttpException` | `Runtime/LLM/LLMHttpException.cs` | 携带 `ErrorType`、`StatusCode`、中文 `Message` 与 `InnerException` |
| `LLMResponse` | `Runtime/LLM/LLMResponse.cs` | 响应 DTO；`TryGetContent` 处理空 `choices`、缺 `message`、空 `content`、多候选取首条 |
| `LLMChoice` | `Runtime/LLM/LLMChoice.cs` | 单条候选回复 DTO（`index` / `message` / `finish_reason`） |

### 3. 构造与 Handler 注入

| 构造 | 说明 |
|---|---|
| `new LLMClient(config)` | 内部创建默认 `HttpClient`，由 `LLMClient.Dispose` 释放 |
| `new LLMClient(config, handler)` | 注入 `HttpMessageHandler`；内部 `new HttpClient(handler, false)`，不接管 handler 的释放，handler 由调用方负责 |

- 单个 `LLMClient` 内复用同一个 `HttpClient`，不会每次请求新建；
- 测试通过自定义 `HttpMessageHandler` 桩拦截请求并返回预设响应/异常，无需真实网络。

### 4. 错误映射规则

| 场景 | ErrorType | StatusCode | 消息 / 说明 |
|---|---|---|---|
| 配置校验失败（空 `BaseUrl` / 非法 URL / 空 `Model` / 远程空 `ApiKey` 等） | `Configuration` | 0 | `LLM 配置无效：{error}`，不发起 HTTP |
| 请求 `Messages` 为空 | `Configuration` | 0 | `LLM 请求至少需要一条消息。` |
| 请求序列化失败 | `Configuration` | 0 | `无法序列化 LLM 请求。`，保留内部异常 |
| 网络不可达 / 连接失败 / 其他传输异常 | `Network` | 0 | `LLM 网络连接失败：{exception.Message}` |
| 超时（`CancelAfter(TimeoutSeconds)` 触发） | `Timeout` | 0 | `LLM 请求超时（{TimeoutSeconds} 秒）。` |
| HTTP 非 2xx（400 / 401 / 403 / 404 / 429 / 5xx） | `Http` | 实际状态码 | `LLM HTTP 请求失败：{code}，{reason}`（无 reason 时省略） |
| 响应体为空、非 JSON、无有效候选内容 | `InvalidResponse` | 实际状态码（通常 200） | 空响应 / 非有效 JSON / 无有效候选回复内容 |
| 调用方主动取消 | 不包装 | — | 抛 `OperationCanceledException("LLM 请求已取消。", inner, cancellationToken)` |

### 5. 线程与资源约定

- 纯异步网络调用，不阻塞 Unity 主线程；内部 `await` 使用 `ConfigureAwait(false)`，回调侧如需更新 UI 由调用方切回 Unity 主线程；
- `LLMClient` 不直接访问任何 Unity API，`LLMConfig.Validate` 同样为纯数据校验；
- `HttpRequestMessage`、`CancellationTokenSource`、`HttpResponseMessage` 均以 `using` 释放；
- 取消判断优先于超时：若调用方 token 已取消，即使超时同时触发也按调用方取消抛出；
- 释放后的 `LLMClient` 再调用 `SendAsync` 抛 `ObjectDisposedException`。

### 6. 安全约束

- API Key 只从本地配置读取，不写入代码、不提交 Git；
- `Authorization` 头仅在 `Provider == OpenAICompatible && ApiKey 非空` 时设置；Ollama 模式即使配置了 ApiKey 也不发送认证头（已由测试验证）；
- 异常消息只包含状态码 / reason phrase / 通用描述，不包含请求头或 API Key；
- 响应体只用于 JSON 解析，不拼入异常消息；
- 仓库中只保留 `llm_config.example.json`。

---

## 四、自动化测试

### 1. 新增测试（15 例）

| 套件 | 用例 | 覆盖点 |
|---|---|---|
| `LLMClientTests`（5） | `SendAsync_ValidRequest_ShouldPostExpectedRequestAndParseResponse` | 成功路径；`BaseUrl` 末尾 `/` 归一化；POST 地址；Content-Type / Accept；Bearer 头；请求 JSON 字段；解析回复内容 |
| | `SendAsync_OllamaProvider_ShouldNotSendAuthorizationHeader` | Ollama 即使带 ApiKey 也不发 `Authorization` |
| | `SendAsync_UnauthorizedResponse_ShouldThrowHttpExceptionWith401` | 401 → `Http` / 401；消息含状态码且不含 API Key |
| | `SendAsync_ServerErrorResponse_ShouldThrowHttpExceptionWith500` | 500 → `Http` / 500 |
| | `SendAsync_InvalidConfig_ShouldThrowConfigurationWithoutSending` | 配置非法 → `Configuration`，handler 调用次数为 0 |
| `LLMClientErrorTests`（5） | `SendAsync_NetworkFailure_ShouldThrowNetworkException` | `HttpRequestException` → `Network` / 0；保留内部异常；消息不含 API Key |
| | `SendAsync_RequestExceedsTimeout_ShouldThrowTimeoutException` | `TimeoutSeconds=1`，桩延迟 5 秒 → 约 1 秒抛 `Timeout` / 0，耗时 < 4 秒 |
| | `SendAsync_CallerCancels_ShouldThrowOperationCanceledException` | 100ms 后取消 → `OperationCanceledException`，不包装为 `LLMHttpException`，保留调用方 token，耗时 < 4 秒 |
| | `SendAsync_InvalidJsonResponse_ShouldThrowInvalidResponse` | 200 + 非 JSON → `InvalidResponse` / 200 |
| | `SendAsync_ResponseWithoutContent_ShouldThrowInvalidResponse` | 200 + 空 `choices` → `InvalidResponse` / 200 |
| `LLMConfigTests` 新增（5） | `ConfigPaths_ShouldUseStreamingAssetsPrimaryAndPersistentFallback` | `ConfigPath` = `StreamingAssets/llm_config.json`；`LocalConfigPath` = `persistentDataPath/llm_config.json` |
| | `TryLoadFromPaths_PrimaryExists_ShouldUsePrimary` | 主配置存在时优先于回退配置 |
| | `TryLoadFromPaths_PrimaryMissing_ShouldUseFallback` | 主配置缺失时读取回退配置 |
| | `TryLoadFromPaths_BothMissing_ShouldReturnDefaultConfig` | 两处缺失返回默认配置 + `false` + 提示 error |
| | `TryLoadFromPaths_PrimaryInvalid_ShouldNotUseFallback` | 主配置非法时不静默回退，返回 `false` + 主配置路径 |

测试桩位于 `Tests/Editor/LLMClientTestSupport.cs`（`StubHttpMessageHandler` 记录 Method / Uri / Authorization / Accept / Content-Type / Body，并按委托返回响应或抛异常）。

### 2. 全量用例

| 套件 | 用例数 | 状态 |
|---|---|---|
| 存量测试（P1–P7 + UI 整理后） | 492 | 已通过 |
| `LLMConfigTests`（原 10 + 新增 5） | 15 | 已通过 |
| `LLMResponseTests` | 5 | 已通过 |
| `LLMClientTests` | 5 | 已通过 |
| `LLMClientErrorTests` | 5 | 已通过 |
| **合计** | **522** | **522 / 522 通过** |

### 3. 验证记录

- Runtime + 全部 EditMode 测试源码离线编译：**0 错误 0 警告**；
- 临时 .NET 自检 Harness（引用同一批 LLM 源码与 NUnit 断言，非 Unity Test Runner）：LLM 三个测试套件 **30 / 30 通过**；
- Unity Test Runner EditMode 全量：**522 / 522 通过**；
- 真实网络复测：用最终 `HttpClient` 版 `LLMClient` 对本机 Ollama（`qwen2.5:7b`，`127.0.0.1:11434/v1`）与桌面 `llm_mock_server.py`（`127.0.0.1:8765`）逐项执行 7 项场景，全部通过；临时菜单 `LLMOllamaSmokeTest.cs`、本地 `StreamingAssets/llm_config.json` 及 `.meta` 已删除，未入库。

---

## 五、7 项 HTTP 场景验收对照

| # | 验收场景 | 自动化覆盖 | 状态 / 说明 |
|---|---|---|---|
| 1 | 正确配置可以收到模型响应 | `SendAsync_ValidRequest_...`、`SendAsync_OllamaProvider_...` | 已通过：桩测试 + 本机 Ollama 真实请求成功并解析出内容 |
| 2 | 错误 API Key 返回明确错误 | `SendAsync_UnauthorizedResponse_...` | 已通过：桩测试 401 → `Http` / 401；mock 401 实测同样归类，Console 无密钥 |
| 3 | 错误 URL 不会卡死游戏 | `SendAsync_NetworkFailure_...`、`SendAsync_RequestExceedsTimeout_...` | 已通过：桩测试 + 真实不可达地址返回 `Network` / 0，编辑器未卡死 |
| 4 | 超时能被捕获 | `SendAsync_RequestExceedsTimeout_...` | 已通过：桩测试 1 秒配置超时；mock 延迟响应实测归类 `Timeout` / 0 |
| 5 | 主线程可以继续运行 | 异步 `HttpClient.SendAsync` + `ConfigureAwait(false)` | 已通过：Ollama 实测主线程心跳正常，未阻塞 |
| 6 | 请求可以取消 | `SendAsync_CallerCancels_...` | 已通过：桩测试 + 真实请求主动取消，抛 `OperationCanceledException` 并保留调用方 token |
| 7 | 密钥不会被写入日志 | 401 / 网络失败用例断言消息不含 API Key；客户端无日志输出与密钥拼接 | 已通过：桩测试 + mock 401 实测 Console 无密钥 / `Bearer` 残留 |

> 真实网络复测使用临时 Editor 菜单（`LLMOllamaSmokeTest`）+ 本机 `Ollama serve` + 桌面 `llm_mock_server.py`，测完已全部移除，未进入仓库。

---

## 六、本次变更文件与 `.meta` 核对

### 1. 新增文件

| 文件 | 行数 | `.meta` GUID |
|---|---|---|
| `Assets/_Project/Scripts/Runtime/LLM/LLMClient.cs`（+ `.meta`） | 283 | `30c608d49bf840d89cbf472304d65d4c` |
| `Assets/_Project/Scripts/Runtime/LLM/LLMHttpErrorType.cs`（+ `.meta`） | 14 | `6cc1d5fe28e0403493dfe1a245548bdc` |
| `Assets/_Project/Scripts/Runtime/LLM/LLMChoice.cs`（+ `.meta`） | 19 | `4d196794430d49508d4afc39c9baae84` |
| `Assets/_Project/Tests/Editor/LLMClientTests.cs`（+ `.meta`） | 189 | `73ceb27716b24a12ac2f060b34609509` |
| `Assets/_Project/Tests/Editor/LLMClientErrorTests.cs`（+ `.meta`） | 217 | `9105bb9f7e0b4077b447c852c1f2d7c2` |
| `Assets/_Project/Tests/Editor/LLMClientTestSupport.cs`（+ `.meta`） | 155 | `7ab1fd664eef4f01a2d5b6421c98168b` |
| `docs/Week8_Day51.md` | — | 文档，无需 `.meta` |

### 2. 修改文件

| 文件 | 改动 | `.meta` GUID |
|---|---|---|
| `Assets/_Project/Scripts/Runtime/LLM/LLMConfig.cs`（256 行） | 主路径改为 `StreamingAssets/llm_config.json`，新增 `LocalConfigPath` 回退、`TryLoadFromPaths`；`TrySaveLocal` 写入回退路径 | `ececf1ed42fa8ad45ba0c6e8d8ccb47f`（未变） |
| `Assets/_Project/Tests/Editor/LLMConfigTests.cs`（281 行） | 新增 5 例路径与加载优先级测试 | `3b26f563a2d836f4085fa5c15b990121`（未变） |
| `Assets/_Project/Scripts/Runtime/LLM/LLMHttpException.cs`（25 行） | 仅保留 `LLMHttpException`，移除 `LLMHttpClient` 与 `LLMHttpErrorType` | `9a22e5cf301d7eb4997fd9e283db228a`（未变） |
| `Assets/_Project/Scripts/Runtime/LLM/LLMResponse.cs`（43 行） | 拆出 `LLMChoice` | `036781e390695e04fa3775ebad83d770`（未变） |
| `Assets/_Project/Tests/Editor/LLMResponseTests.cs`（114 行） | 补齐 `namespace NarrativeEchoes.Tests` | `79c9b3b7350712f47aef619f637c078e`（未变） |
| `.gitignore` | 追加忽略 `/Assets/StreamingAssets/llm_config.json.meta`，避免本地配置的 Unity meta 混入暂存区 | — |

### 3. 校验结果

- `Assets` 下全部 `.cs` 均有对应 `.meta`，无缺失；
- 全仓 `.meta` 共 304 个，GUID 无重复；
- 无 `LLMHttpClient` / `UnityWebRequest` / `LLMHttpSmokeTest` / `LLMOllamaSmokeTest` 残留；
- `Assets/StreamingAssets/` 仍只有 `llm_config.example.json`，无真实 `llm_config.json` 与密钥。

---

## 七、遗留与后续

1. **Day 52 接入**：`LLMClient` 尚未接入 `DialogueService` / `PromptBuilder`，按计划在 Day 52 起使用；运行入口接入配置时统一经 `LLMConfig.TryLoad`；
2. **未单独覆盖分支**：响应体为空字符串、请求 `Messages` 为空尚未单独写客户端用例（代码分支已存在，后续可补）；
3. **打包平台注意**：Android 等平台 `StreamingAssets` 位于压缩包内不能用 `File.ReadAllText` 直接读，当前面向 Windows 桌面可接受；若后续跨平台需改用 `UnityWebRequest`/文件拷贝读取流式资产（待确认平台范围）。
