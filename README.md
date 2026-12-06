# Narrative Echoes《叙事回响》

一款小型 AI 增强的单人 RPG 原型，重点展示**数据驱动的分支叙事系统**、**可视化叙事编辑器**，以及 **LLM 在研发流程与游戏内容中的实际应用**。定位为「游戏客户端开发（Gameplay + AI 方向）」作品集项目。

## 技术栈

| 项 | 内容 |
|---|---|
| 引擎 | Unity 6.3 LTS（**锁定 6000.3.28f1**，勿随意升级） |
| 渲染 | URP 17.3.0（模板自带，未改写自定义 Pass） |
| 输入 | Input System 1.20.1（Active Input Handling = Input System Package (New)） |
| UI | uGUI + TextMeshPro（Unity 6 中已并入 `com.unity.ugui` 2.0.0） |
| 序列化 | Unity 内置（Force Text），数据层 JSON 用 Newtonsoft（P5 引入） |
| 字体 | Noto Sans SC（SIL OFL）+ TMP 动态字体资产，作为全局回退 |
| 语言 | C# 9，命名空间 `NarrativeEchoes.<模块>` |

## 目录结构

```
Assets/
├── _Project/                  # 项目自产资源，与第三方素材隔离
│   ├── Art/{Materials,Models,Textures}/
│   ├── Audio/
│   ├── Prefabs/
│   ├── Scenes/                # TestPlayground.unity 沙盒场景
│   ├── Settings/              # 项目自有配置；Input/ 放 PlayerControls
│   ├── UI/                    # UI 美术源文件（脚本不放这里）
│   └── Scripts/
│       ├── Runtime/           # Core / Character / Interaction / UI（后续按阶段加 Inventory 等）
│       └── Editor/            # 编辑器程序集，打包自动排除
├── Settings/                  # URP 资产（模板生成，勿移动）
└── TextMesh Pro/              # TMP Essential Resources（导入生成）
```

完整规划见 `AGENTS.md`（AI 协作契约）与《开发计划表》（101 条任务）。

## 运行方式

1. Unity Hub 中用 **6000.3.28f1** 打开本工程
2. 首次打开若提示导入 TMP 资源：`Window → TextMeshPro → Import TMP Essential Resources`
3. 打开 `Assets/_Project/Scenes/TestPlayground.unity`
4. 点击 Play

操作：`WASD` 移动，`E` 交互，`Space` 推进对话。

## 打包

`File → Build Profiles` → 平台选 `Windows` → `Build And Run`，输出目录建议放在工程外（如 `G:\U3D_workface\6000328\WindowsBuildWork`），避免 exe 与 `_Data` 混入版本库。

当前构建为 **Mono + D3D12**，已验证可独立运行（不依赖编辑器）。切换 IL2CPP 需额外安装对应模块，届时再评估。

## 当前进度

**P1 核心框架 + 角色**（第一周 Day 1–7）｜已完成 7 / 7 天

| 天 | 内容 | 状态 | 主要产出 |
|---|---|---|---|
| Day 1 | 工程建立：URP 17.3.0、Input System（New）、TMP 资源导入、17 个目录、Git 初始化 | ✅ | 提交 `50a80f0` |
| Day 2 | 玩家移动：CharacterController + 重力 + 相机相对方向 | ✅ | `PlayerMovement.cs` |
| Day 3 | 第三人称跟随相机（世界偏移，断开与角色朝向的循环依赖） | ✅ | `CameraFollow.cs` |
| Day 4 | 交互系统：范围检测、最近目标优先、E 键触发 | ✅ | `IInteractable` / `InteractionDetector` / `NPCInteractable` |
| Day 5 | 事件解耦：EventBus + 拾取事件 | ✅ | `EventBus` / `GameEvents` / `ItemPickup` / `PickupMessageUI` |
| Day 6 | 界面：交互提示 + NPC 对话框（名字 / 内容 / 空格翻页） | ✅ | `InteractionUI` / `DialogueUI` |
| Day 7 | 整合走查、打包、运行验证；发现打包后中文全变方块并定位原因 | ✅ | 构建产物 + `docs/Week1_Retro.md` |

收尾状态：

- [x] 构建链路验证：`File → Build Profiles` → `Build And Run`，Mono + D3D12 出包成功，脱离编辑器独立运行正常
- [x] Day 7 整合走查：移动 → 交互提示 → E 对话 → 空格翻页 → 拾取，全链路通过
- [x] 复盘文档 `docs/Week1_Retro.md`
- [x] 中文字体回退：`Scripts/Editor/ChineseFontFallbackSetup.cs` 生成动态字体资产并注册全局回退，重新打包后中文显示正常，`Player.log` 无缺字警告

当前 `Runtime/` 下 29 个脚本（含 3 个第一周遗留调试脚本），按 `Core / Character / Interaction / UI / Inventory / Quest` 分包；`Editor/` 下为编辑器工具，`Tests/Editor/` 为 43 例 EditMode 单测。

**P2 角色属性与背包**（第二周 Day 8–14）｜已完成 7 / 7 天

| 天 | 内容 | 状态 | 主要产出 |
|---|---|---|---|
| Day 8 | 地基体检、拾取事件携带数量、序列化字段命名统一、静态生命周期压测 | ✅ | `GameEvents` 扩展 `ItemPickedUpEvent(ItemId, DisplayName, Amount)` |
| Day 9 | 角色属性数据模型：配置资产 + 纯 C# 运行时对象 | ✅ | `CharacterStatsData` / `CharacterStats` / `PlayerStats.asset` |
| Day 10 | 受伤 / 治疗 / MP 消耗与恢复、事件通知、控制器惰性初始化 | ✅ | `CharacterStatsController` / `StatsTest` |
| Day 11 | 物品类型与配置资产，`OnValidate` 自校验 | ✅ | `ItemType` / `ItemData` / 四个物品资产 |
| Day 12 | 背包数据、20 格容量与跨格堆叠 | ✅ | `Inventory` / `InventorySlot` / `InventoryManager` |
| Day 13 | 移除、消耗品使用、拾取整合 | ✅ | `ConsumableUseService` / `ItemPickup` 改造 |
| Day 14 | 属性 HUD、格位化背包、端到端验收与复盘 | ✅ | `CharacterStatsUI` / `InventoryUI` / `InventorySlotView` / `docs/Week2_Retro.md` |

收尾状态：

- [x] EditMode 单元测试 **62 例**全绿（EventBus 9 / Inventory 20 / ConsumableUseService 14 / InventoryCapacity 16 / CharacterStatsEvent 3）
- [x] 端到端走查：拾取 → 入包堆叠 → 受伤 → 喝药 → HUD 与背包同步刷新
- [x] 复盘文档 `docs/Week2_Retro.md`
- [x] 容量上限与多格堆叠：20 格上限、单格上限 + 跨格堆叠、容量满拒绝、容量不足时接受部分入包

## 已知限制

- **编辑器与打包播放器的字体行为不一致**：Unity 6 的 uGUI 2.0 在编辑器内会对缺失字形做系统字体兜底，打包后没有这层兜底。中文必须自带字体资产并注册到 TMP 全局回退列表，否则全变 `□`
- 敌人模型暂无动画资源：`F:\dncopy\DNMODEL` 中的 OBJ 为静态网格（无骨骼、无关键帧），只能作场景装饰；`DN怪3.max` 是否含动画需用 3ds Max / Blender 打开确认
- 叙事编辑器依赖 `UnityEditor.Experimental.GraphView`，Unity 6 下存在 API 签名变动，P6 需先做预研
- 无网络时 LLM 对话走本地预设降级（P8 实现）
- 美术使用免费资源或几何体占位，重点在系统实现

## 工程约定

- 提交信息格式 `type: 中文描述`（feat / fix / docs / refactor / chore / test）
- `Library/`、`Temp/`、`Logs/` 不入库；所有 `.meta` 必须入库
- 运行时脚本禁止引用编辑器命名空间；编辑器代码只放 `Scripts/Editor/`
