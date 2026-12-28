# StreamingAssets 跨平台 LLM 配置读取设计（草案，待确认）

> 对应任务：提升 `SaveManager` 故障恢复能力 + 为 P8 V2 跨平台读取做准备。
> 本文档只做方案设计与取舍说明，**尚未改动 `LLMConfig` 的运行时读取行为**，
> 待确认方案后再进入实施。

## 1. 现状与问题

`LLMConfig` 当前通过同步文件 IO 读取配置：

- `LLMConfig.ConfigPath` = `Path.Combine(Application.streamingAssetsPath, "llm_config.json")`（主配置，已 gitignore）
- `LLMConfig.LocalConfigPath` = `Path.Combine(Application.persistentDataPath, "llm_config.json")`（可写回退）
- `TryLoad` / `TryLoadFromPaths` 使用 `File.Exists` + `File.ReadAllText` 同步读取，优先级为「主配置 → 回退配置 → 默认配置」

各平台差异：

| 平台 | `Application.streamingAssetsPath` 本质 | `File.ReadAllText` 能否读取 |
|---|---|---|
| Windows Editor / Standalone | 磁盘目录（`<游戏>_Data/StreamingAssets`） | 可以，当前验证环境 |
| Android | APK 内路径（`jar:file:///.../base.apk!/assets`） | **不可以**，不是文件系统路径；`File.Exists` 返回 `false`，`ReadAllText` 不可用 |
| WebGL | 部署 URL（`http(s)://host/StreamingAssets`）或虚拟文件系统 | **不可以**，没有本地文件句柄 |
| iOS | 磁盘目录 | 可以（`File.ReadAllText` 可读，但只读） |

当前行为在 Android / WebGL 上不会崩溃，而是「主配置永远被判定缺失」：

- 继续尝试 `persistentDataPath/llm_config.json`（两平台均可通过 Unity 虚拟文件系统用 `File` 读写）；
- 仍不存在则回退到 `CreateDefault()`（本机 Ollama `localhost:11434`，在移动端/网页端不可达，只能走离线降级）。

结论：桌面开发与 Windows 打包不受影响；移动端 / WebGL 若要使用包内自带配置，必须引入平台读取适配；若允许玩家在设置界面填写并保存到 `persistentDataPath`，则现状「可降级但不可用包内主配置」。

## 2. 必须守住的约束（红线）

1. **LLM 对话网络层保持 `HttpClient`**：`LLMClient` 的请求、8 秒超时、`CancellationToken`、JSON 模式与离线降级逻辑不改；不引入第三方 HTTP 库。
2. **UnityWebRequest 若出现，只能用于本地只读资产读取**：它不参与任何 LLM API 请求；这是一个需要明确批准的局部例外（见 §6 确认点）。
3. 不新增第三方包，不改已有 `llm_config.json` 字段与 `LLMConfig` 公开字段。
4. 错误信息继续分离：`error` 面向 UI 且不含本机路径，`detail` 仅用于日志排查。

## 3. 方案 A（推荐）：异步配置加载 + 平台读取适配器

### 3.1 设计

新增一个只负责「按路径取文本」的小抽象，配置解析与校验仍集中在 `LLMConfig`：

```
ILLMConfigTextReader
  Task<LLMConfigTextResult> ReadTextAsync(string path, CancellationToken ct)

LLMConfigTextResult
  bool Exists / bool Success / string Text / string ErrorDetail
```

两个实现：

- `FileLLMConfigReader`：`File.Exists` + `File.ReadAllText`，用于 Editor / Windows / iOS 与所有单元测试（注入临时目录路径）。
- `UnityWebRequestLLMConfigReader`：Android / WebGL 用 `UnityWebRequest.Get(path)` + `SendWebRequest()`，用 `TaskCompletionSource` 桥接为 `async Task`，`CancellationToken` 注册时中止请求并释放；错误区分「404/不存在」「读取失败」，文本内容校验仍交给 `LLMConfig`。
  - Android 直接传入 `Application.streamingAssetsPath + "/llm_config.json"`，由 Unity 处理 APK 内 jar 路径；
  - WebGL 传入 `Application.streamingAssetsPath + "/llm_config.json"` 的 URL；
  - 该读取器只在 `#if UNITY_ANDROID || UNITY_WEBGL`（且 `!UNITY_EDITOR`）下编译进平台选择分支，不进入 `LLMClient` 依赖链。

`LLMConfig` 新增异步入口（保留现有同步 API）：

- `Task<LLMConfigLoadResult> LoadAsync(CancellationToken ct, ILLMConfigTextReader reader = null)`：
  - `reader == null` 时按平台选择默认读取器：Android / WebGL 用 UnityWebRequest 读取器，其余用 File 读取器；
  - 读取顺序保持「StreamingAssets 主配置 → persistentDataPath 回退 → `CreateDefault()`」；
  - 「主配置存在但内容无效不静默回退」的现有约定保持不变；但 Android / WebGL 上「主配置不存在」与「读取失败」需要区分，避免把平台不可读误报为文件缺失；
  - 返回结果包含 `Success / Config / Error / Detail / SourcePath`，`error` / `detail` 脱敏规则沿用现有实现。
- 现有 `TryLoad` / `TryLoadFromPaths` 保留，桌面与测试行为不变；在 Android / WebGL 上 `TryLoad` 只读 `persistentDataPath` 回退（不假装读取 StreamingAssets），并在 `detail` 中说明平台限制。

### 3.2 调用方改造

- `AIInputPresenter` 启动时的配置加载从同步 `LLMConfig.TryLoad` 改为异步 `LoadAsync`（`Awake` 记录生命周期 CTS，在异步方法中加载，`OnDestroy` 取消；加载完成前状态栏显示「正在读取配置」或保持现有初始文案，失败仍走 `CreateDefault` + 离线降级）。
- 配置加载失败/成功后的 UI 刷新逻辑不变，仍使用脱敏后的 `error`，`detail` 写 `Debug.LogWarning`。
- `TrySaveLocal` 仍写 `persistentDataPath`，Android / WebGL 可直接复用。

### 3.3 测试

- 抽取 `ILLMConfigTextReader` 后可注入假读取器，覆盖：
  - Android / WebGL 分支走异步读取器成功 / 主配置缺失回退 / 读取异常；
  - 主配置无效不静默回退（保持现有约定）；
  - 取消令牌触发时返回失败且不写日志噪音；
  - 空文本 / 非法 JSON / 校验失败的 `error` 与 `detail` 分离。
- 现有 `LLMConfigTests` 19 例与 `LLMDialogueServiceTests` 不依赖平台 IO，保持全绿。
- UnityWebRequest 读取器本身依赖真机 / WebGL 构建，EditMode 只测平台选择逻辑（通过可注入 reader 与 `#if` 编译分支），真机读取列为手动验收项。

### 3.4 风险与代价

- `AIInputPresenter` 启动流程变为异步，需要确认「面板打开前配置是否已加载完成」的交互顺序（可先显示默认/未配置状态，加载完成后再刷新）。
- WebGL 下 `UnityWebRequest` 为异步网络式读取，需处理浏览器缓存与部署路径差异（`StreamingAssets` 子路径）。
- 需要明确批准在本地资产读取处使用 `UnityWebRequest`。

## 4. 方案 B（不碰 UnityWebRequest）：只读 persistentDataPath + 说明

- 桌面保留 StreamingAssets 主配置；Android / WebGL 明确不再尝试读 StreamingAssets，只读 `persistentDataPath/llm_config.json`。
- 配置来源改为：
  1. 首次启动由 `CreateDefault()` 提供默认值，玩家在设置界面修改后经 `TrySaveLocal` 写入 `persistentDataPath`；
  2. 或在构建管线中预置配置并随应用首次启动复制到 `persistentDataPath`（Android 需要 `AndroidJavaObject` 访问 `AssetManager`，WebGL 仍需要网络/JS 读取，本质上仍绕不开平台读取器）。
- 优点：完全不引入 `UnityWebRequest`，红线零例外；改动只在 `LLMConfig` 的平台判断与 UI 提示。
- 缺点：移动端 / WebGL 不能直接通过包内 `StreamingAssets` 交付配置；API Key 需要玩家自己填写；如果要做「开箱即用」，仍需要方案 A 或额外平台代码。

## 5. 方案 C（最保守）：默认配置内置，StreamingAssets 仅桌面覆盖

- 以代码常量或 ScriptableObject 作为默认配置，`StreamingAssets` 只作为桌面 / 开发环境的覆盖文件。
- 优点：实现最小、零平台 IO、零额外依赖。
- 缺点：修改模型 / 地址 / Key 必须重新打包；API Key 打进包体有泄露风险（不能把真实 Key 内置）；只适合「固定代理地址 + 无 Key」或纯离线降级场景。

## 6. 推荐与待确认点

**推荐方案 A**：保持 `LLMClient` 的 `HttpClient` 红线不动，把平台差异收敛到独立的文本读取适配器；桌面行为与现有 19 例 `LLMConfigTests` 完全不变。

实施前请确认：

1. 是否允许在「本地只读 StreamingAssets」处引入 `UnityWebRequest`（不用于任何 LLM 网络请求）；若不允许，则选方案 B 或 C。
2. 是否接受为 `LLMConfig` 新增异步加载 API，并同步调整 `AIInputPresenter` 的启动加载流程。
3. Android / WebGL 首包是否需要「开箱即用」的配置（若需要，真实 API Key 不应打进包体，建议配合自建代理或由玩家在设置界面填写）。

确认后按方案实施并补测试；本次不改 `LLMConfig` 运行时行为，仅在 `ConfigPath` 注释中补充平台限制与本文档入口。
