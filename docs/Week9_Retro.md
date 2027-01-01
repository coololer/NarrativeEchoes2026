# P9 完整开发计划：正式场景与角色表现整合 V1

> **文档类型**：阶段开发计划
> **项目**：Narrative Echoes《叙事回响》
> **Unity**：6000.3.28f1 / Unity 6.3 LTS / URP 17
> **阶段名称**：P9 正式场景与角色表现整合 V1（Week 9 · Day 57–63）
> **计划周期**：7 个开发日，按实际进度推进，不强制一天完成一天的工作
> **文档路径**：`docs/Week9_Retro.md`
> **计划状态**：已完成并验收通过（2027-01-01）。Day 57–61 完成基线确认、角色审计、NPC Prefab 化与玩家 Prefab 化（Day 59 因模型暂不使用跳过）；Day 62–63 完成双入口构建器隔离、正式场景首次构建与夹具清理、构建后完整性 / 碰撞交互核验，EditMode **731 / 731** 全绿。构建配置（`EditorBuildSettings` / Build Profiles / Windows Release）与沙盒瘦身列为后续遗留项，见「Day 62–63 执行结果」
> **后续更新（2027-01-01，Day 64–70）**：本文末尾列为遗留的 `EditorBuildSettings` 注册顺序、Build Profiles（`Windows Release` / `Dev Sandbox`）、Windows Release 构建与实机验证、正式命名第二轮与「测试敌人」文案、结局摘要面板与 AI 结局变量感知均已完成，测试口径更新为 **793 例**；仍待办为 `TestPlayground.unity` 沙盒瘦身等。详见 [`Week10_Retro.md`](Week10_Retro.md)。
> **核心目标**：完成正式场景与开发沙盒分离，整合角色资源，形成可演示、可构建、可回归测试的作品集版本。

> **方向说明**：P9 的方向定为把已经完成的游戏系统、现有角色资源和暮色回声庭场景，整合成一个可以正式演示、可以构建、同时保留独立开发沙盒的作品集版本。这不是重新开发一套游戏系统，而是进入项目的整合阶段。
>
> 制定本计划前检查了仓库现有的 `AGENTS.md`、Week 8 计划与复盘、场景分离设计文档、暮色回声庭剧情文档，以及最新的角色模型导入情况。

**先明确两个事实**：

1. P8 已完成，P9 是准备制定的新阶段；仓库 `AGENTS.md` 目前仍记录 P8 完成、下一阶段待确定。因此本文档是 P9 的建议计划，不冒充仓库已经批准的正式里程碑。
2. 当前 716 项 EditMode 测试全绿、Unity 编译通过、GitHub Actions 通过，是 P9 的质量基线。P9 不应为了场景和美术整合破坏已经稳定的运行时系统。

---

## 一、P9 阶段定位

### 1.1 为什么进入 P9

P1–P5 已完成主要游戏运行时系统：

* 角色属性、移动、交互、背包。
* 回合制战斗与敌人基础 AI。
* 任务系统。
* 数据驱动叙事运行时。
* 叙事条件、动作与分支执行。

P6 已完成 GraphView 可视化叙事编辑器。

P7 已完成多槽位存档、恢复流程、备份恢复与迁移框架。

P8 已完成 LLM 动态对话系统，包括：

* OpenAI 兼容接口与 Ollama 兼容接口。
* NPC 人设与游戏上下文 Prompt。
* 结构化 JSON 响应与解析。
* 多轮对话历史与 NPC 隔离。
* 请求超时、取消、代次隔离与离线降级。

当前仓库已经具备较完整的功能系统，但正式演示场景和开发测试场景仍然混合在 `TestPlayground.unity` 中。

目前场景存在的问题：

1. 正式剧情、美术表现、测试物品和调试组件混合。
2. NPC 仍需要进一步整理成可复用 Prefab。
3. 正式关卡尚未拥有独立场景文件。
4. 当前 Build 配置尚未完成正式场景与沙盒场景的职责区分。
5. 新导入的 Tripo 角色模型需要完成导入、Avatar、动画和实际用途审计。
6. 部分角色动画 Controller 尚未配置完整状态转换。

因此，P9 不再以新增大型系统为主要目标，而是将现有成果整理成更接近完整游戏 Demo 的形态。

### 1.2 P9 核心目标

本阶段完成以下六项交付：

| 编号 | 目标 | 交付结果 |
|---|---|---|
| P9-01 | 角色资源审计 | 确认新增模型的导入、Avatar、材质与动画状态 |
| P9-02 | 角色表现整合 | 明确玩家与 NPC 的模型使用方案，完成必要的 Animator 配置 |
| P9-03 | NPC Prefab 化 | 将正式 NPC 整理为可复用 Prefab |
| P9-04 | 正式场景建立 | 创建独立的 `DuskCourt.unity` |
| P9-05 | 沙盒场景整理 | 将 `TestPlayground.unity` 恢复为开发测试用途 |
| P9-06 | 正式构建与回归 | 完成正式场景、沙盒、系统和构建验收 |

### 1.3 P9 最终场景结构

目标结构：

```text
Assets/_Project/Scenes/
├── DuskCourt.unity
└── TestPlayground.unity
```

两个场景职责：

**`DuskCourt.unity`** —— 正式演示与发布场景。

* 完整暮色回声庭环境。
* 正式玩家角色。
* 正式 NPC。
* 正式剧情、任务和拾取物。
* 正式战斗入口。
* 正式 UI。
* AI 对话。
* 存档系统。
* 正式灯光、音乐与环境表现。

**`TestPlayground.unity`** —— 开发与回归测试场景。

* 灰盒测试环境。
* 测试玩家与测试敌人。
* 测试 NPC。
* 测试物品与任务夹具。
* 调试输入组件。
* AI 对话回归 NPC。
* 存档、战斗、背包、叙事测试环境。

两者共享 Prefab、ScriptableObject、材质、模型和运行时脚本，不直接依赖彼此的场景对象引用。

---

## 二、P9 范围与技术红线

### 2.1 本阶段允许实施的内容

* 检查和调整新增角色模型导入设置。
* 检查 Avatar、骨骼映射与动画片段。
* 根据检查结果创建或完善 Animator Controller。
* 在不破坏原有控制逻辑的前提下整合角色视觉模型。
* 抽取 NPC Prefab。
* 创建正式场景。
* 整理开发沙盒。
* 拆分正式场景与沙盒的构建配置。
* 调整场景构建器，使其能够分别构建正式场景和沙盒。
* 补充必要的 EditMode 测试与 Editor 校验。
* 更新 README、AGENTS 和场景文档。

### 2.2 本阶段禁止擅自扩展的内容

以下内容不属于 P9 V1：

1. 重写战斗系统。
2. 重写任务系统。
3. 重写叙事执行器。
4. 重构存档数据结构。
5. 重做 LLM 请求与 Prompt 架构。
6. 引入新的 Unity Package。
7. 更换 Unity 版本或 URP。
8. 引入 Cinemachine。
9. 将现有 Input System 替换成旧 Input API。
10. 大规模重制场景美术。
11. 重新制作完整角色动画库。
12. 将项目扩展为开放世界。

P8 遗留的 LLM 技术债（好感度持久化、历史持久化、Android StreamingAssets、打字机接入等）先记录，不与本阶段的场景整合混在一起。

### 2.3 必须遵守的架构约束

继续遵守 `AGENTS.md`：

* Unity 固定为 6000.3.28f1。
* Runtime / Editor 分程序集。
* Runtime 不引用 UnityEditor。
* UI 使用 uGUI + TextMeshPro。
* 编辑器工具使用 UI Toolkit / GraphView 与现有 Editor 架构。
* 跨系统通信使用 EventBus。
* 配置资产使用 ScriptableObject。
* 存档使用 Newtonsoft。
* 不使用全局单例。
* 不手工编辑 `.meta`。
* 不提交 `Library/`、`Temp/`、`Logs/`、`obj/`。
* 不擅自修改核心类公共 API。

### 2.4 场景分离铁律

1. 不手工复制或编辑 Unity 场景 YAML。
2. 不手工生成 `.meta` 文件。
3. `TestPlayground.unity` 保留原 GUID。
4. 新建 `DuskCourt.unity` 时由 Unity 自动生成 GUID。
5. 不跨场景序列化引用场景内对象。
6. 共享数据使用 Prefab、ScriptableObject 或稳定字符串 ID。
7. 场景构建器必须明确区分正式场景和沙盒场景。
8. 每次场景改动都要在 Unity Editor 中打开、保存并验证。

---

## 三、当前项目基线

### 3.1 当前质量基线

P9 开始前已确认：

| 项目 | 当前状态 |
|---|---|
| Unity 版本 | 6000.3.28f1 |
| Unity 编译 | 通过 |
| EditMode 测试 | 716 / 716 全绿 |
| GitHub Actions Static Checks | 通过 |
| GitHub 远程 main | 已同步 |
| 场景分离设计 | 已完成文档 |
| 新角色模型 | 已导入仓库，待 Unity Inspector 审计 |
| 正式场景 | 尚未创建 |
| NPC Prefab 整理 | 待实施 |

P9 后续任何代码或场景改动都应以这个基线进行对比。

如果出现测试数量变化，必须记录新增或删除的测试及原因，不能只报告最终数字。

### 3.2 已存在的角色资源

**新导入模型**

```text
Assets/_Project/Art/Models/Characters/
├── tripo_bf89.fbx
├── tripo_ce3189.fbx
└── Liyin/
    └── Generated/
        ├── LiyinRodin.controller
        ├── LiyinRodin_Animation.fbx
        ├── LiyinRodin_Avatar.mask
        └── LiyinRodin_Animator.controller
```

两个 Tripo 模型已经导入，当前 Importer 配置为 Humanoid、Create From This Model。

但这不等于 Avatar 已经在 Unity 中验证成功。

必须在 Unity Inspector 中确认：

* Rig 是否能够正确映射。
* Avatar 是否有效。
* T-Pose 是否正常。
* Animation 标签是否存在可用 Clip。
* 材质是否正确。
* 模型比例是否合理。

**现有角色 Prefab**

```text
Assets/_Project/Prefabs/Characters/LiyinRodin.prefab
```

现有 Prefab 的角色控制逻辑需要保留。

重点检查：

* Animator。
* Avatar。
* Runtime Animator Controller。
* CharacterController。
* PlayerMovement。
* StatsController。
* 存档恢复引用。

**重要 Animator 现状**

现有 `LiyinRodin.controller` 虽然包含：

* Idle
* Walk
* Run
* Throw

但当前没有 Animator Parameters，也没有状态转换。

不能仅仅把 Controller 赋给新模型，就认为移动动画已经接通。

必须先确认动画 Clip 与骨骼兼容，再设计参数和转换。

### 3.3 现有玩家控制逻辑

重点文件：

```text
Assets/_Project/Scripts/Runtime/Character/PlayerMovement.cs
```

现有移动使用：

* CharacterController
* Input System
* WASD
* 相机方向
* 重力
* UI 窗口输入锁
* 存档位置与朝向恢复

P9 角色模型替换必须保留现有 Player 根对象及控制逻辑。

推荐结构：

```text
Player
├── CharacterController
├── PlayerMovement
├── CharacterStatsController
├── Animator
└── VisualRoot
    └── CharacterModel
```

实际结构以现有 Prefab 为准，不要求为了套用示意结构而强制重建。

控制器与视觉模型分离。

角色视觉模型不负责替代 `PlayerMovement`，也不应该破坏 `CharacterController` 的碰撞范围。

### 3.4 现有场景设计依据

主要参考：

```text
docs/SceneSeparation_FormalAndSandbox.md
docs/Story_DuskCourt.md
docs/THIRD_PARTY_ASSETS.md
```

其中场景分离方案已经列出：

* 6 个 NPC。
* 正式场景保留的剧情对象。
* 沙盒应保留的测试夹具。
* 场景构建器调整方向。
* Build Profiles 配置目标。
* 正式场景与沙盒的回归验收流程。

P9 应以这些文档为基础，不重复重新设计一套场景结构。

---

## 四、每日开发计划

### Day 57：P9 基线确认与工作区审计

**状态：已完成。**

**目标**

确认 P8 收尾状态，建立 P9 的可靠开发起点。

**已完成工作**

1. 检查远程 main 最新提交。
2. 确认 GitHub Actions Static Checks 通过。
3. 用户确认 Unity 编译通过。
4. 用户确认 EditMode 测试 716 项全绿。
5. 检查 `AGENTS.md` 和现有场景分离设计。
6. 确认 P9 不需要重建现有系统。

**本日交付**

* P9 开发基线确认。
* 确认现有场景分离方案可以继续使用。
* 明确角色资源审计为下一项工作。

**验收**

* 编译通过。
* 716 项测试全绿。
* CI 通过。

---

### Day 58：新增角色模型导入审计

**核心目标**：先确定资源是否可用，不急于替换现有角色。

**目标**

检查两个新增模型与现有 Liyin 角色资源，确认哪些可以用于正式场景。

**涉及文件**

```text
Assets/_Project/Art/Models/Characters/tripo_bf89.fbx
Assets/_Project/Art/Models/Characters/tripo_ce3189.fbx
Assets/_Project/Prefabs/Characters/LiyinRodin.prefab
```

#### 第一部分：检查模型导入

对两个 FBX 分别执行：

**Model**

1. 在 Project 窗口找到 FBX。
2. 点击模型。
3. Inspector 选择 Model。
4. 检查 Scale Factor。
5. 检查 Meshes。
6. 检查材质与法线显示。
7. 不要随意改变 Scale Factor。

**Rig**

1. Inspector 选择 Rig。
2. Animation Type 确认为 Humanoid。
3. Avatar Definition 确认为 Create From This Model。
4. 点击 Configure。
5. 检查骨骼映射。
6. 检查 T-Pose。
7. 确认 Avatar 是否有效。

如果有红色骨骼映射，不要为了消除红色提示随意映射。

先判断模型骨架是否符合 Humanoid 标准。

**Animation**

检查：

* 是否有动画 Clip。
* Clip 数量。
* Clip 名称。
* Loop Time。
* Root Transform 设置。
* 动画是否能正常预览。

`clipAnimations` 当前为空，不能直接推断一定没有动画，需要以 Unity Animation 标签的实际结果为准。

**Materials**

检查：

* Base Map。
* Normal Map。
* Metallic / Smoothness。
* 材质是否丢失。
* 贴图是否正确引用。
* URP 下是否有粉色材质。

#### 第二部分：检查现有 LiyinRodin.prefab

逐项检查：

| 组件 | 检查内容 |
|---|---|
| Animator | 是否启用，是否引用有效 Avatar |
| Avatar | 是否有效，骨骼是否匹配 |
| Controller | 是否存在，状态机是否可用 |
| CharacterController | Height / Radius / Center |
| PlayerMovement | 是否仍然正常 |
| StatsController | 是否仍然正常 |
| 存档恢复 | 是否能正常恢复位置和朝向 |

#### 第三部分：形成角色资源决策

最终将两个模型分类：

* 可直接用于角色。
* 需要修复导入设置。
* 只能作为静态展示模型。
* 暂时不适合使用。

然后决定：

1. 哪个模型适合玩家。
2. 哪个模型适合 NPC 或其他角色。
3. 是否能够复用现有 Humanoid 动画。
4. 是否需要独立 Animator Controller。

不强制要求两个模型都进入正式场景。

**本日交付**

* 两个模型的 Rig 检查结果。
* 两个模型的 Animation 检查结果。
* 材质检查结果。
* LiyinRodin Prefab 组件检查结果。
* 角色资源使用决策。

**验收**

* 两个模型都能正常显示。
* Avatar 状态已确认。
* 动画 Clip 状态已确认。
* LiyinRodin 原有控制逻辑没有受到影响。

#### Day 58 执行结果（已完成，2026-12-31）

**结论**：两个 Tripo 模型可用，但本阶段**作为后续更换角色的储备暂不使用**；玩家视觉继续使用现有 `LiyinRodin.prefab`（`Liyin.fbx`，Humanoid，4 个 Clip：Idle / Walk / Run / Throw，已由 `CharacterRigVisual` 驱动）。本日不修改任何 `.meta`、Prefab 或场景。

**静态审计（仓库文件）**

| 项 | tripo_bf89.fbx（兔耳女孩） | tripo_ce3189.fbx（儿童角色） |
|---|---|---|
| 大小 | 2.1 MB | 2.2 MB |
| Rig | animationType=3 Humanoid，avatarSetup=1（Create From This Model） | 同左 |
| 骨骼 | 69 个 Model 节点，Humanoid 标准命名（Hips / Spine / Chest / UpperChest / Neck / Head / Left_Shoulder / Left_UpperArm / Left_LowerArm / Left_Hand / Left_UpperLeg / Left_LowerLeg / Left_Foot / Left_Toes + 手指），134 LimbNode、67 Cluster、1 Skin | 同左 |
| 内置动画 | 5 个 AnimationStack、3266 条 AnimationCurve | 4 个 AnimationStack、2450 条 AnimationCurve |
| 材质 | `.fbm` 下 URP Lit 材质，BaseMap 指向 basecolor.jpg（2048、sRGB、压缩、mipmap），无 NormalMap，Metallic 0、Smoothness 0.5 | 同左，指向各自 basecolor.jpg |
| 场景 / Prefab 引用 | 0 次，无 Prefab | 0 次，无 Prefab |

**Unity Inspector 确认（用户，2026-12-31）**

* `tripo_bf89.fbx`：Avatar 缩略图 / T-Pose 正常；Configure 无红色骨骼映射；材质正常无粉色；Console 无报错。
* `tripo_ce3189.fbx`：同上。
* 未记录项：Animation 标签 Clip 列表的具体名称 / 数量、模型实际高度与朝向（模型暂不使用，不阻塞后续阶段；启用前需补记）。

**风险记录（后续启用模型前处理）**

* 两个 `.fbx.meta` 中 `humanDescription.human` / `skeleton` 仍为空、`lastHumanDescriptionAvatarSource` 为 0、`internalIDToNameTable` 为空（`Liyin.fbx.meta` 对应位置有 52 条 human 映射与 55 条 skeleton）；文件时间停在 2026-12-30，Apply 后未见写回。启用前需在 Rig 标签确认并点 Apply，确认 meta 写入映射。
* `clipAnimations: []`：FBX 内虽有动画栈曲线，但 Unity 未提取任何 Clip；启用前需在 Animation 标签确认是否生成 Clip。
* 存档、移动、碰撞依赖场景 Player 根（CharacterController height 2 / radius 0.5 / center (0,0.15,0)、PlayerMovement、CharacterStatsController），与 `LiyinRodin.prefab`（纯视觉容器，scale 0.8337，仅含 Liyin.fbx 实例）分离；`CharacterRigVisual` 按 CharacterController.velocity 阈值 0.35 / 3.2 直接 CrossFade 状态名，不依赖 Animator 参数或 transition。
* 场景 Player 根挂有调试脚本 `CharacterStatsTestInput`，Day 61 正式场景整理时需移除。

**对 Day 59 的影响**

因两个模型暂不使用，Day 59 无新模型接入改动：现有 Liyin 视觉（`LiyinRodin.prefab` + `LiyinRodin.controller` + `CharacterRigVisual`）已满足 Idle / Walk / Run 切换、碰撞与存档恢复验收。建议 Day 59 只做一次现状核验，随后直接进入 Day 60 NPC Prefab 化；原计划中 Animator 参数（Speed / IsMoving / IsRunning）与状态转换不实施，保持 `CharacterRigVisual` 的 CrossFade 驱动方式。

---

### Day 59：角色 Animator 与视觉模型整合

**核心目标**：让选定的角色模型在现有游戏控制系统中稳定工作。

**前置条件**

Day 58 已确认至少一个模型能够正常显示。

如果模型 Avatar 不可用或没有可用动画，不允许强行进入动画整合阶段。

#### 第一部分：确定角色整合方案

优先采用：

```text
Player Root
    │
    ├── CharacterController
    ├── PlayerMovement
    ├── CharacterStatsController
    │
    └── VisualRoot
            │
            └── CharacterModel
                    │
                    └── Animator
```

这只是目标结构，具体以现有 Prefab 为准。

核心原则：

* Player Root 管理位置和移动。
* CharacterController 管理碰撞。
* VisualRoot 管理视觉偏移和旋转。
* Animator 管理动画状态。
* 模型不直接控制玩家移动。

#### 第二部分：Animator Controller

如果模型有可用动画，按实际 Clip 配置：

| 参数 | 类型 | 用途 |
|---|---|---|
| Speed | Float | 移动速度 |
| IsMoving | Bool | 是否移动 |
| IsRunning | Bool | 是否奔跑 |

最小状态：

```text
Idle
  │
  ├── Walk
  │
  └── Run
```

具体采用 Blend Tree 还是简单状态转换，由实际动画 Clip 数量决定。

如果只有 Idle，没有 Walk / Run：

* 不创建虚假的动画引用。
* 不强行建立空状态。
* 先保留静态模型。
* 将动画补充列为后续事项。

#### 第三部分：接入移动状态

检查现有 `PlayerMovement` 是否提供可安全读取的移动状态。

如果没有，优先设计只读状态接口或通过现有逻辑输出状态。

不要让 Animator 反向驱动 `PlayerMovement`。

不要为了动画整合修改存档 DTO。

#### 第四部分：Prefab 验收

在 Prefab Mode 和 Play Mode 中检查：

* 模型位置。
* 模型朝向。
* 模型比例。
* CharacterController 包围范围。
* 地面接触。
* 移动时视觉方向。
* 静止时 Idle。
* 移动时 Walk。
* 奔跑时 Run（如果具备该动画）。

**本日交付**

* 角色视觉模型整合。
* 必要的 Animator Controller。
* 必要的参数与状态转换。
* 对应测试。
* 角色 Prefab 更新。

**验收**

原有 WASD 移动正常，碰撞正常，镜头正常，存档恢复正常。

动画缺失时允许以静态角色通过基础验收，但必须记录限制。

---

### Day 60：NPC Prefab 化

**核心目标**：建立可复用的正式 NPC 资产。

**目标 NPC**

根据现有场景分离文档，目标是整理 6 个 NPC：

* `NPC_Yan`
* `NPC_Zhuo`
* `NPC_Lan`
* `NPC_Ya`
* `NPC_Plain`
* `NPC_Gatekeeper`

最终名称以当前场景实际对象及构建器常量为准。

**目录规划**

```text
Assets/_Project/Prefabs/Characters/NPC/
├── NPC_Yan.prefab
├── NPC_Zhuo.prefab
├── NPC_Lan.prefab
├── NPC_Ya.prefab
├── NPC_Plain.prefab
└── NPC_Gatekeeper.prefab
```

如有公共组件或视觉结构，可以另外建立共享 Prefab，但不要为了抽象而增加复杂层级。

#### 第一步：逐个检查 NPC

检查：

* Transform。
* Mesh / SkinnedMeshRenderer。
* 材质。
* Collider。
* NPCInteractable。
* NPCDialogueData。
* Animator（如果存在）。
* 对话类型。
* NarrativeId。
* AI 人设引用。

#### 第二步：抽取 Prefab

通过 Unity Editor 操作：

1. 打开 `TestPlayground.unity`。
2. 选择 NPC 根对象。
3. 拖入 `Prefabs/Characters/NPC/`。
4. 生成 Prefab。
5. 确认 Prefab 中组件引用完整。
6. 检查 ScriptableObject 引用。
7. 检查 Prefab 实例是否保留必要的场景覆盖值。

#### 第三步：回归测试

六个 NPC 都需要检查：

* 交互范围。
* E 键交互。
* 普通对话。
* AI 对话。
* 叙事图引用。
* 人设引用。
* 多轮对话隔离。

特别注意：`NPC_Plain` 是固定对话回归 NPC，不应因为 Prefab 化而意外接入 AI。

**本日交付**

* 六个 NPC Prefab。
* NPC Prefab 引用检查。
* NPC 场景实例更新。
* 必要的 Prefab 校验工具或测试。

**建议提交**

```text
feat:整理正式NPC预制体
```

**验收**

六个 NPC 的对话和交互行为与抽取前一致。

#### Day 60 执行结果（已完成，2026-12-31）

> 执行说明：Day 59（角色 Animator 与视觉模型整合）因两份 Tripo 模型确认为后续储备暂不使用，经确认跳过，无代码改动；由 Day 58 直接进入 Day 60。`CharacterRigVisual` 的 CrossFade 驱动方式保持不变，原计划的 Animator 参数（Speed / IsMoving / IsRunning）与状态转换不实施。

**交付内容**

| 文件 | 改动 |
|---|---|
| `Assets/_Project/Prefabs/Characters/NPC/`（新增，含 `NPC.meta`） | 6 个 NPC Prefab：`NPC_Yan` / `NPC_Zhuo` / `NPC_Lan` / `NPC_Ya` / `NPC_Plain` / `NPC_Gatekeeper`；每个含 `GuardianVisual` 嵌套视觉（`mon_*`）、`CapsuleCollider`、`NPCInteractable` |
| `Assets/_Project/Scripts/Editor/Presentation/NPCPrefabExtractor.cs`（新增） | 菜单 `NarrativeEchoes → Presentation → Extract NPC Prefabs`：把场景 6 个 NPC 根对象就地转为 Prefab 实例（根节点归零后保存，场景位置作为实例覆盖），重复执行跳过已连接实例；同时把 `TestNPC` 改名为 `NPC_Gatekeeper` |
| `Assets/_Project/Scripts/Editor/Presentation/DuskCourtActorBuilder.cs` | `TestNPC` → `NPC_Gatekeeper`；重建场景时遇到已是 Prefab 实例的 NPC 直接跳过，不再重复生成视觉子物体 |
| `Assets/_Project/Scripts/Editor/Presentation/DuskCourtNarrativeBuilder.cs` | `GuardRootName` 由 `TestNPC` 改为 `NPC_Gatekeeper` |
| `Assets/_Project/Tests/Editor/NPCPrefabTests.cs`（新增） | 6 个 `[TestCase]` 校验每个 Prefab 的 `_npcId / _npcName / _narrativeId / _useAIDialogue / _aiDialogueData / _dialogueLines`、`CapsuleCollider`、嵌套 `GuardianVisual` 来源（`mon_*`）；1 个 `[Test]` 校验场景 6 个实例引用的 Prefab、位置、朝向，并断言旧名 `TestNPC` 已不存在 |
| `Assets/_Project/Scenes/TestPlayground.unity` | 6 个 NPC 根对象转为对应 Prefab 实例，场景位置与交互配置不变；`TestNPC` → `NPC_Gatekeeper` |

**场景实例位置（抽取后保持不变）**

| Prefab 实例 | 位置 |
|---|---|
| `NPC_Yan` | `(-3, 1, 4.5)` |
| `NPC_Zhuo` | `(3, 1, 4.5)` |
| `NPC_Lan` | `(-6, 1, 9)` |
| `NPC_Ya` | `(6, 1, 9)` |
| `NPC_Plain` | `(5, 1, -1)` |
| `NPC_Gatekeeper` | `(0.06, 1, 12.41)` |

**验收记录**

* Unity 菜单执行：Console 出现 6 条 `[NPCPrefabExtractor] 已抽取预制体：...` 与 `完成：抽取/更新 6 个，跳过 0 个`。
* EditMode 测试：**723 全绿**（原 716 + `NPCPrefabTests` 的 1 个 `[Test]` + 6 个 `[TestCase]`）。
* Play Mode 回归通过：
  * 4 个 AI NPC（`NPC_Yan` / `NPC_Zhuo` / `NPC_Lan` / `NPC_Ya`）各对话 1 次，历史互不串；
  * `NPC_Plain` 固定对话正常，未意外接入 AI；
  * `NPC_Gatekeeper` 对话进入 `NG_Ruins_Guard` 序幕，可接取任务「回声失声」；
  * E 键交互范围正常。
* 备注（非缺陷，记录备查）：北端回响核心在封存 / 重启分支提示「还有人不曾开口」，是 `NG_DuskCourt_Endings` 的证词门槛行为——`testimony_yan/zhuo/lan/ya` 仅由四盏留声灯（`TestimonyYan/Zhuo/Lan/Ya`）写入，与活着的 AI NPC 对话不写入；澜的留声灯还需持有 `EncryptedLog`。对应提示文案与门槛位置见 `docs/Story_DuskCourt.md` §5 / §7。

**同步文档**：`README.md`、`docs/SceneSeparation_FormalAndSandbox.md`、`docs/Story_DuskCourt.md`、`Assets/_Project/Art/Textures/DuskCourt_Sources.md` 中 `TestNPC` 旧名改为 `NPC_Gatekeeper`（历史日报 `Week6_Retro.md` / `Week8_Retro.md` / `Week8_Day56_TestReport.md` 保持原样不改写）。

**未列入本次改动**：本计划文档 `docs/Week9_Retro.md` 仍为工作区未跟踪文件，按约定暂不提交。

---

### Day 61：创建正式场景 DuskCourt.unity

**核心目标**：建立独立的正式演示场景。

**目标路径**

```text
Assets/_Project/Scenes/DuskCourt.unity
```

#### 第一步：创建正式场景

通过 Unity Editor：

1. 打开 `TestPlayground.unity`。
2. 确认当前场景保存。
3. 使用 Unity 的场景复制或另存为操作创建 `DuskCourt.unity`。
4. 确认新场景由 Unity 生成 `.meta`。
5. 确认 `TestPlayground.unity` 原 GUID 没有改变。

不要手工复制 YAML。

#### 第二步：检查正式场景内容

正式场景保留：

**环境与表现**

* EchoCourtVisuals。
* DuskCourtStage。
* DuskCourtAudioHost。
* 灯光。
* 地面。
* 正式环境表现。

**玩家与系统**

* Player。
* Canvas。
* EventSystem。
* InventoryManager。
* QuestManager。
* NarrativePresenter。
* SaveSystem。
* AI Dialogue Manager。

**正式 NPC**

六个正式 NPC Prefab 实例。

**正式剧情**

* DuskCourtNarrative。
* CoreInteractable。
* 四盏留声灯。
* 三把古老钥匙。
* 加密日志。

**战斗**

* 正式战斗入口。
* 两个正式敌人实例。
* BattleTriggerInteractable。

#### 第三步：清理测试对象

正式场景不应保留：

* QuestTestStarter。
* TestItemHealthPotion。
* TestItemManaPotion。
* CharacterStatsTestInput。
* ConsumableTestInput。
* InventoryTestListener。
* 测试专用物品和测试 UI。
* 其他仅用于开发的对象。

需要保留的正式功能对象必须重命名为正式语义名称，并同步构建器常量。

重点检查：

* `TestNPC`
* `TestItemKey`
* `TestItemKey (1)`
* `TestItemEncryptedLog`
* `ManualTest_Enemy`

对应名称变更必须同步：

* DuskCourtActorBuilder
* DuskCourtPickupBuilder
* DuskCourtNarrativeBuilder
* 相关构建器常量。

#### 第四步：正式场景手测

至少完成：

1. 进入正式场景。
2. 玩家正常移动。
3. 与守门者交互。
4. 接取任务。
5. 拾取三把钥匙。
6. 获取加密日志。
7. 听取四段证词。
8. 触发结局选择。
9. 进入战斗。
10. 使用背包。
11. 打开任务面板。
12. 打开存档界面。
13. 与 AI NPC 对话。

**本日交付**

* `DuskCourt.unity`。
* 正式场景对象整理。
* 构建器正式场景入口。
* 正式场景基础回归记录。

**验收**

正式场景不包含测试夹具，所有正式系统均正常工作。

#### Day 61 执行结果（已完成，2026-12-31）

> 执行说明：经用户确认，本日先完成正式场景创建前的「玩家根对象 Prefab 化」整理，不改变移动算法、不触碰 NPC 与故事系统；`DuskCourt.unity` 的创建与原计划 Day 62 的沙盒 / 构建配置一并在下一步处理。

**交付内容**

| 文件 | 改动 |
|---|---|
| `Assets/_Project/Prefabs/Characters/Player.prefab`（新增，含 `.meta`） | 玩家根对象抽为可复用预制体：根节点归零，保留 `CharacterController`（height 2 / radius 0.5 / center `(0,0.15,0)`）、`CapsuleCollider`、`PlayerMovement`、`InteractionDetector`、`CharacterStatsController`、`CharacterRigVisual`；子物体 `CameraTarget`（`(0,0.21,0)`）与嵌套 `LiyinRodin.prefab`（`LiyinVisual`，本地 Y `-1.061`，含灯笼 5 件）；`CharacterRigVisual` 的 `_animator / _lanternPivot / _lanternLight` 三引用完整。预制体内**不包含**场景相机引用（`PlayerMovement._cameraTransform` 为空）与调试组件 `CharacterStatsTestInput` |
| `Assets/_Project/Scripts/Editor/Presentation/PlayerPrefabExtractor.cs`（新增） | 菜单 `NarrativeEchoes → Presentation → Extract Player Prefab`：校验当前场景为 `TestPlayground.unity`、Player 根组件 / 子物体 / 嵌套视觉 / Rig 三引用 / `_cameraTransform → Camera.main` / `CameraFollow._target → Player/CameraTarget`，缺失即抛 `InvalidOperationException` 停止；流程为暂清 `_cameraTransform` → 移除 `CharacterStatsTestInput` → 根归零 → `PrefabUtility.SaveAsPrefabAssetAndConnect` 保存 `Assets/_Project/Prefabs/Characters/Player.prefab` → 恢复场景实例位置 `(0,1,0)` / 朝向 / 缩放 → 恢复 `_cameraTransform → Main Camera` 并 `RecordPrefabInstancePropertyModifications` → 场景实例补回 `CharacterStatsTestInput` 并绑定 `_statsController` → 校验资产无场景引用与调试组件、实例绑定完整；失败走恢复逻辑；重复执行只补空引用 |
| `Assets/_Project/Scripts/Editor/Presentation/DuskCourtActorBuilder.cs` | `BuildPlayer()` 识别 `Player.prefab` 实例：只调用 `BindSceneCameraReferences()`（仅补空的 `_cameraTransform` 与 `CameraFollow._target`，不覆盖已有值），不再重建 Player 层级；非 `Player.prefab` 的其他 Prefab 实例直接报错 |
| `Assets/_Project/Scenes/TestPlayground.unity` | Player 根转为 `Player.prefab` 的 Prefab 实例，位置 `(0,1,0)`、`PlayerMovement._cameraTransform → Main Camera`（fileID `961739753`）作为实例覆盖；`CameraFollow._target → Player/CameraTarget`；`CharacterStatsTestInput` 保留在场景实例上并绑定 `_statsController`；原已禁用的 `MeshFilter` / `MeshRenderer` 保留 |
| `Assets/_Project/Tests/Editor/PlayerPrefabTests.cs`（新增） | 4 个 `[Test]`：预制体组件与碰撞参数、不含 `CharacterStatsTestInput`、`_cameraTransform` 为空；视觉层级（`CameraTarget` 位置、`LiyinVisual` 嵌套 `LiyinRodin` 与本地 Y、Rig 三引用、灯笼 5 件）；场景实例（Prefab 实例、位置 `(0,1,0)`、`_cameraTransform → Main Camera`、`CameraFollow → CameraTarget`、测试输入绑定） |

**验收记录**

* Unity 菜单执行 `Extract Player Prefab`，生成 `Player.prefab` 且场景 Player 为 Prefab 实例。
* 离线校验 `verify_player_prefab.py`：全部通过（预制体组件 / 根归零 / 无场景引用 / 视觉层级 / 场景实例覆盖 / 相机绑定）。
* 重复执行 `Build Dusk Court Slice` 后，Player 仍为 Prefab 实例且未被重建（Builder 走 `BindSceneCameraReferences()` 分支）。
* EditMode 测试：**731 全绿**（723 + `PlayerPrefabTests` 4 + `CharacterStatsUIFillTests` 4，见下）；Unity Console 无红错。
* 未改动：`PlayerMovement` 移动算法、`CameraFollow`、`SaveData`、`PlayerControls`、Animator 参数与状态转换。

#### 附带修复：HUD 血 / 蓝条填充（2026-12-31）

* **现象**：玩家将血条 / 蓝条背景换成圆角贴图后，按 `F1` / `F3` 只有数字减少，进度条不缩短（旧背景能缩短但被拉伸）。
* **根因**：UGUI `Image.fillAmount` 只在 `Image.Type = Filled` 时生效；换图后 `HUDPlayer/HPFill`、`HUDPlayer/MPFill` 为 `Sliced` + 九宫格圆角 `Background`，`fillAmount` 被忽略。
* **修复**：`Assets/_Project/Scripts/Runtime/UI/CharacterStatsUI.cs` 在 `Awake` 记录满值 `anchorMax.x`；新增 `ApplyFill(Image fill, float fullAnchorMaxX, float ratio)`：`Filled` 继续写 `fillAmount`，其他类型按 `Mathf.Lerp(anchorMin.x, fullAnchorMaxX, ratio)` 收放 `anchorMax.x`，比例为 0 时禁用 Image；`RenderHealth` / `RenderMana` 统一调用。未改场景与贴图，敌人 HUD（仍为 `Filled`）不受影响。
* **测试**：新增 `Assets/_Project/Tests/Editor/CharacterStatsUIFillTests.cs` 4 例（反射调用私有静态 `ApplyFill`）：Sliced 走锚点宽度、Filled 走 `fillAmount`、比例夹紧与 0 值隐藏、带内缩锚点的映射。
* **验收**：EditMode **731 全绿**、Console 无红错（用户确认）。

**未列入本次改动**：本计划文档 `docs/Week9_Retro.md` 仍为工作区未跟踪文件，按约定暂不提交。

---

### Day 62：整理 TestPlayground 与 Build Profiles

**核心目标**：正式场景和开发沙盒彻底分离。

#### 第一部分：整理 TestPlayground

`TestPlayground.unity` 保留：

* Ground。
* Main Camera。
* Directional Light。
* EventSystem。
* Player。
* Canvas。
* InventoryManager。
* QuestManager。
* NarrativePresenter。
* SaveSystem。
* AI Dialogue Manager。
* QuestTestStarter。
* 测试物品。
* 测试敌人。
* 六个 NPC 测试实例。
* 调试组件。

删除或移除：

* EchoCourtVisuals。
* DuskCourtStage。
* DuskCourtAudioHost。
* DuskCourtPickups。
* DuskCourtNarrative。
* 仅用于正式氛围演出的重型环境对象。

保留沙盒中原有测试夹具的目的，是保证后续开发可以快速复测功能，而不是把它做成另一个正式关卡。

#### 第二部分：场景构建器拆分

现有场景构建器不能继续只针对 `TestPlayground.unity`。

目标增加两个明确入口：

```text
NarrativeEchoes/Presentation/Build Formal Scene
NarrativeEchoes/Presentation/Build Sandbox Scene
```

目标方法：

```text
BuildFormalScene()
BuildSandboxScene()
```

具体实现需要先检查现有 `DuskCourtSceneBuilder`，尽量复用已有构建流程。

不得直接重写全部 Builder。

特别检查：

* ScenePath。
* OpenScene。
* NewScene。
* NPC 查找逻辑。
* 拾取物清理逻辑。
* KeptKeyPickupNames。
* Prefab 实例化逻辑。

重复执行构建器不得生成重复对象，也不得误删正式钥匙或 NPC。

#### 第三部分：EditorBuildSettings

最终目标：

```yaml
m_Scenes:
- enabled: 1
  path: Assets/_Project/Scenes/DuskCourt.unity
  guid: <由 Unity 自动生成>
- enabled: 0
  path: Assets/_Project/Scenes/TestPlayground.unity
  guid: b7dd4287b1b1600489587c920e8e7a36
```

要求：

* 正式场景排在第一个。
* 正式场景启用。
* 沙盒保留在列表中但默认禁用。
* 保留沙盒原 GUID。
* 不手工填写新场景 GUID。

#### 第四部分：Build Profiles

在 Unity 6.3：`File → Build Profiles`

确认：

**Windows Release**

* 只包含 `DuskCourt.unity`。
* 默认启动正式场景。
* 不包含沙盒。

**Dev Sandbox**

* 可包含 `TestPlayground.unity`。
* 用于开发与回归测试。

**本日交付**

* 精简后的 `TestPlayground.unity`。
* 两个场景构建器入口。
* 正式场景与沙盒 Build 配置。
* README 与场景文档更新。

**验收**

* 正式场景可独立构建。
* 沙盒可独立打开和测试。
* 正式包默认不包含沙盒。
* 两个场景均无 Missing Script。

---

### Day 63：P9 全面回归与最终验收

**核心目标**：确认场景拆分没有破坏已有系统，形成可交付版本。

#### 第一部分：静态检查

执行：

```bash
python scripts/ci/static_checks.py
```

检查：

* `.meta` 配对。
* 孤儿 `.meta`。
* 密钥扫描。
* 本地 LLM 配置是否误提交。
* Runtime 是否违规引用 UnityEditor。
* 是否出现禁止的 API。
* 是否出现 `async void`。

GitHub Actions 必须通过。

#### 第二部分：Unity 编译

重新打开 Unity 工程。

确认：

* Console 无编译错误。
* 无 Missing Script。
* Prefab 引用正常。
* 场景引用正常。
* Animator 引用正常。

#### 第三部分：EditMode 测试

执行：`Window → General → Test Runner → EditMode → Run All`

目标：

* 现有 716 项测试全部通过。
* 新增测试全部通过。
* 没有因场景拆分而产生的回归。

如果新增测试，最终报告应列出：

* 原测试数。
* 新增测试数。
* 当前总数。
* 通过数。
* 失败数。
* 跳过数。

#### 第四部分：正式场景 Play Mode

**玩家与基础系统**

* 移动。
* 相机。
* 交互。
* 属性。
* HUD。

**背包与任务**

* 拾取物。
* 背包显示。
* 消耗品。
* 任务接取。
* 任务推进。
* 任务奖励。

**叙事**

* NPC 对话。
* Choice 选择。
* ESC 取消。
* 留声灯证词。
* 剧情变量。
* 三个结局。

**战斗**

* 进入战斗。
* 玩家回合。
* 敌人回合。
* 胜负判定。
* 退出战斗。

**AI**

* 真实模型请求。
* 多轮对话。
* NPC 历史隔离。
* 取消。
* 超时。
* 离线降级。

**存档**

* 保存。
* 读取。
* 覆盖。
* 删除。
* 玩家位置恢复。
* 背包与任务恢复。
* 剧情状态恢复。

#### 第五部分：沙盒回归

确认：

* 测试输入组件正常。
* 测试物品正常。
* 测试敌人正常。
* NPC 回归正常。
* AI 对话正常。
* 存档测试正常。
* 任务测试正常。
* 叙事图测试正常。

#### 第六部分：正式构建

使用 Windows Release Build Profile：

1. 只选择 `DuskCourt.unity`。
2. 关闭 Development Build。
3. 构建 Windows 包。
4. 启动构建产物。
5. 确认进入正式场景。
6. 确认没有进入沙盒。
7. 确认正式场景可以正常游玩。

**本日交付**

* P9 最终测试报告。
* 正式构建结果。
* 场景分离验收结果。
* P9 复盘。
* 更新后的 AGENTS。
* README 更新。

**建议提交**

```text
feat:完成正式场景与角色整合
```

#### Day 62–63 执行结果：正式场景构建、双入口隔离与最终验收（2026-12-31 ~ 2027-01-01）

> 执行说明：Day 61 之后按用户拆分的 Step 推进——场景体系只读审计 → 双入口隔离（Step 2）→ 入口安全修正（Step 2.1 / 2.2）→ 首次构建前检查（Step 6.1）→ 用户手动备份并在 Unity 执行 `Build Formal Dusk Court`（2026-12-31 00:36 保存）→ 夹具处理策略与碰撞交互审计（Step 6.3 / 6.4）→ 构建后核验 → 用户在 Unity Test Runner 复跑确认 731 全绿。未配置 `EditorBuildSettings` / Build Profiles，未执行 Windows Release 构建（列入遗留项）。

**交付内容**

| 文件 | 改动 |
|---|---|
| `Assets/_Project/Scripts/Editor/Presentation/DuskCourtSceneBuilder.cs` | 原单一 `Build Dusk Court Slice` 拆为两个菜单入口，共用 `BuildScene(targetScenePath, sceneLabel)`；新增目标存在校验、脏场景保存询问、`OpenScene(Single)` 后路径核对、`ValidateSceneSkeleton` 前置骨架检查（先于资产烘焙）、`FindSceneMainCamera(Scene)` 唯一主相机校验、`FindSceneNarrativePresenter(Scene)` 场景限定、烘焙后重取相机并校验 `Camera.main == stageCamera`；未改子 Builder / Prefab / Runtime / Build Settings / `.meta` |
| `Assets/_Project/Scenes/DuskCourt.unity` + `.meta`（新增） | Unity Save As 自 `TestPlayground.unity` 后经正式构建保存；GUID `255402dab191b044383b2d328fb543b3`；1,153,511 B / 426 GO / 14 PrefabInstance / 8 个 `ItemPickup` |
| `Assets/_Project/Scenes/TestPlayground.unity` | 沙盒入口重建回写（443 GO / 14 PrefabInstance，GUID `b7dd4287b1b1600489587c920e8e7a36` 未变）；13 个 `UniversalAdditionalLightData` 因 Builder 重建灯光对象而移除（URP 访问时自动补建，参数一致），6 类夹具全部保留 |
| 构建回写资产 | `Art/Materials/Shared/LocalEmissionBreath_{Amber,Azure}.mat` 写入 `_EmissionMask → EmissionBreathMask_Noise.png`（`DuskCourtAssetFactory` 设计值）；9 个 `mon_*.controller`、6 份 `NG_*.asset`、`prop_sacred_tree.prefab` 为构建器重写（状态 / 节点集合与 HEAD 一致，仅 `fileID` / `rid` 重新生成） |

**Builder 安全机制**

* 菜单与目标：`NarrativeEchoes → Presentation → Build Formal Dusk Court` → `Assets/_Project/Scenes/DuskCourt.unity`；`Build Sandbox Dusk Court` → `Assets/_Project/Scenes/TestPlayground.unity`。目标场景资产不存在直接抛异常，无路径回退。
* 打开前：遍历已打开场景 `isDirty` → `EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()`（取消即中止）；`OpenScene(path, Single)` 后核对 `scene.path` 与活动场景路径。
* 前置骨架检查覆盖各子 Builder 的查找语义：`Ground`、6 个 NPC、3 个敌人、UI 面板与 3 个存档槽（含 `SlotTitle/Status` 的 `RectTransform` + `TMP_Text`）、`Directional Light`、`NPC_Gatekeeper`（`NPCInteractable`）、`InventoryManager`、Player（`PlayerMovement` + 激活的 `CameraTarget`）、`NarrativePresenter`、`Interactable` 层、根级拾取物 `ItemId ∈ {HealthPotion, ManaPotion, AncientKey, EncryptedLog}`、`NPCNameText / DialogueText / ReplyText`；缺失汇总抛 `InvalidOperationException`。
* 相机与 Presenter 限定目标场景：`FindSceneMainCamera(Scene)` 统计目标场景内 `Camera` 存在、`enabled`、`activeInHierarchy`、Tag `MainCamera` 的相机，恰好 1 个才返回，0 或多个返回 null 并输出候选列表；`FindSceneNarrativePresenter(Scene)` 从 `scene.GetRootGameObjects()` 起 `GetComponentsInChildren<NarrativePresenter>(false)` 且要求 `gameObject.scene == scene`；烘焙后重新获取 `stageCamera`，进入任何子 Builder 前校验 `Camera.main == stageCamera`。

**正式场景清理与验证**

* 正式场景已移除 6 类夹具：`CharacterStatsTestInput`、`ConsumableTestInput`、`InventoryTestListener`、`QuestTestStarter`、`TestItemHealthPotion`、`TestItemManaPotion`（构建前在 Unity 中手工清理）；沙盒 6 类夹具全部保留。
* 保留的测试命名对象（受 Builder 常量约束，属正式内容）：`ManualTest_Enemy`（唯一战斗入口：`BattleTriggerInteractable` + `CharacterStatsController`）、`Enemy_Slime (1)/(2)`（纯展示 + 阻挡，Layer 0 不可交互）、`TestItemKey` / `TestItemKey (1)`（`KeptKeyPickupNames` 白名单，与 `Pickup_AncientKey_01` 凑齐任务与结局要求的 3 把钥匙）、`TestItemEncryptedLog`（唯一 `EncryptedLog` 来源）。玩家可见的 `_enemyName` / `_enemyDisplayName` 仍为「测试敌人」，留待后续改文案。
* 引用完整性：两场景 GUID 独立且互无跨场景 GUID 引用；Player 为 `Player.prefab` 实例且 `_cameraTransform → Main Camera`；6 个 NPC 为 `NPC_*.prefab` 实例且 `NpcId` 齐全；`NarrativePresenter` 6 张图引用、`InventoryManager` / `QuestManager` / `BattleInputPresenter` 引用齐全；3 个剧情拾取物 + 5 个 `DuskCourtPickups`；HUD / 对话 / 背包 / 存档 / 战斗 UI 与 3 个存档槽在位；场景本地 `fileID` 悬空引用 0 个，项目资产 GUID 全部可解析。
* 碰撞与交互链路：玩家 `InteractionDetector` 挂在 Player 根（Layer 0），`_interactRange = 2.5`、LayerMask `m_Bits = 64`（Interactable = 6），实际调用 `Physics.OverlapSphere`，全局 `queriesHitTriggers = 1`（触发器拾取可命中）；`ManualTest_Enemy/Capsule` 与拾取物 BoxCollider 均为 Layer 6；两 Slime 撞体为 Layer 0 且无 `IInteractable`，不参与交互。

**验收记录（用户 2027-01-01 确认）**

| 验收项 | 结果 |
|---|---|
| 正式场景 `DuskCourt` 创建 | 通过 |
| 正式 / 沙盒 Builder 隔离 | 通过 |
| 正式场景首次构建 | 通过 |
| 测试组件与测试补给清理 | 通过 |
| 场景对象及引用完整性 | 通过 |
| 玩家移动与摄像机 | 通过 |
| NPC 对话交互 | 通过 |
| 剧情物品拾取 | 通过 |
| 战斗入口 | 通过 |
| 静态检查 `scripts/ci/static_checks.py` | 3 项通过 |
| 离线编译（Runtime 147 / Editor 33 / Tests 59） | 0 错误 |
| EditMode Test Runner | **731 / 731 全绿，0 Failed** |

**遗留与后续待办**

1. `ProjectSettings/EditorBuildSettings.asset` 仍只有 `TestPlayground.unity`（index 0 enabled）；`DuskCourt.unity` 尚未设为 index 0 `enabled: 1`、沙盒 index 1 `enabled: 0`；Build Profiles（`Windows Release` / `Dev Sandbox`）尚未在 Unity 6.3 建立；Windows Release 构建与启动验收未执行。
2. `TestPlayground.unity` 尚未做沙盒瘦身（`EchoCourtVisuals` / `DuskCourtStage` / `DuskCourtAudioHost` / `DuskCourtPickups` / `DuskCourtNarrative` 仍在）。
3. 正式命名第二轮未做：`ManualTest_Enemy` / `Enemy_Slime (1)(2)` / `TestItem*` 改名须同步 `DuskCourtActorBuilder`、`DuskCourtSceneBuilder.ValidateSceneSkeleton`、`DuskCourtPickupBuilder.KeptKeyPickupNames`；「测试敌人」文案未改。
4. `DuskCourtEndingStager._roseCrowns` / `_sageCrowns` 为空数组，场景内无引用 `CourtCanopyRose/Sage` 材质的 Renderer，若结局礼冠染色需要再确认。
5. `Player/CameraTarget/eye` 遗留启用非触发 `BoxCollider`（0.293m，Layer 0）未清理；`DuskCourtSceneBuilder.cs` 697 行超 300 行软阈值，可拆前置检查类。
6. 文档漂移：`docs/SceneSeparation_FormalAndSandbox.md` 中的 452 GO / 716 例为制定方案时的数据；`AGENTS.md` §9 已补 P9 完成记录。

---

## 五、Git 提交规划

P9 采用小步提交，不把所有场景和 Prefab 改动堆到一个巨大提交中。

| 阶段 | 内容 | 建议提交信息 |
|---|---|---|
| Day 57 | 基线确认 | 不需要功能提交 |
| Day 58 | 角色模型导入检查 | 暂不提交，仅审计 |
| Day 59 | 角色视觉与动画整合 | `feat:整合玩家角色视觉与动画` |
| Day 60 | NPC Prefab | `feat:整理正式NPC预制体` |
| Day 61 | 创建正式场景 | `feat:创建暮色回声庭正式场景` |
| Day 62 | 沙盒与构建配置 | `refactor:分离正式场景与开发沙盒` |
| Day 63 | 文档与最终验收 | `docs:完成P9整合验收与复盘` |

实际提交数量根据每一步改动规模调整。

原则：

1. 一次提交只处理一类改动。
2. 每次提交前确认 Unity 编译通过。
3. 场景 YAML 变更必须确认是 Unity 正常保存产生。
4. `.meta` 必须由 Unity 自动管理。
5. 检查 `git status`。
6. 用户确认 Push 成功后，再检查远程仓库和 CI。

不要求每天强制 Push，也不要求为了满足计划而制造空提交。

---

## 六、风险分析与回滚策略

| 风险 | 影响 | 处理方式 |
|---|---|---|
| Avatar 映射失败 | 无法使用 Humanoid 动画 | 保留原角色，先作为静态模型或暂缓使用 |
| Animator 状态不完整 | 移动时动画不切换 | 先检查 Clip，再配置参数和转换 |
| 替换角色根对象 | 移动、碰撞、存档可能损坏 | 保留原 Player 根对象，只替换视觉子对象 |
| NPC Prefab 丢失引用 | 对话与 AI 失效 | 抽取前后检查所有组件和 SO 引用 |
| Builder 删除错误对象 | 正式剧情物品消失 | 检查清理名单和命名常量 |
| 场景 GUID 变化 | 引用失效 | 保留 `TestPlayground` 原 GUID，不手改 meta |
| 删除沙盒测试对象 | 回归流程失效 | 先创建正式场景，再单独整理沙盒 |
| 正式场景误带调试组件 | 作品集质量下降 | 建立正式场景对象检查清单 |
| Build 配置错误 | 发布包启动错误场景 | 构建后实际启动验证 |

**回滚原则**

每个场景阶段独立提交。

如果正式场景创建或清理失败：

* 不覆盖原始 `TestPlayground.unity`。
* 通过 Git 恢复对应提交。
* 重新打开 Unity 验证引用。
* 不手工修改 YAML 尝试修补。

---

## 七、P9 完成标准

只有以下条件全部满足，才宣布 P9 完成。

> **截止 2027-01-01 的验收结论**：用户已验收通过 P9 整合范围（见上文「验收记录」）并将 P9 标记为完成。7.3 场景类各项均达成；7.1 / 7.2 / 7.5 中「角色审计、NPC Prefab 化与对话、叙事图引用、编译、EditMode 731/731、静态检查、文档」已达成；**7.4 构建类（`EditorBuildSettings` 注册顺序、Build Profiles、Windows Release 构建与启动、开场到结局通关）尚未执行**，与沙盒瘦身、正式命名第二轮一并列为后续遗留项（见「Day 62–63 执行结果」文末）。

### 7.1 角色

- [ ] 新角色模型已完成导入审计。
- [ ] Avatar 状态明确。
- [ ] 动画 Clip 状态明确。
- [ ] 材质正常。
- [ ] 角色 Prefab 正常。
- [ ] 玩家移动和碰撞正常。
- [ ] 存档位置恢复正常。
- [ ] 有动画时状态切换正常；无动画时限制已记录。

### 7.2 NPC

- [ ] 六个 NPC Prefab 完成。
- [ ] NPC 对话正常。
- [ ] NPC 人设引用正常。
- [ ] AI NPC 能正常请求。
- [ ] 固定对话 NPC 不受影响。
- [ ] 叙事图引用正常。

### 7.3 场景

- [ ] `DuskCourt.unity` 已创建。
- [ ] `TestPlayground.unity` 已保留原 GUID。
- [ ] 正式场景无测试夹具。
- [ ] 沙盒保留必要测试夹具。
- [ ] 两个场景可分别打开。
- [ ] 场景构建器可分别构建。
- [ ] 无 Missing Script。
- [ ] 无丢失引用。

### 7.4 构建

- [ ] 正式场景是默认启动场景。
- [ ] 沙盒默认不进入正式构建。
- [ ] Windows Release Build 成功。
- [ ] 构建产物可以正常启动。
- [ ] 正式剧情可以从开场走到结局。

### 7.5 质量门禁

- [ ] Unity 编译通过。
- [ ] EditMode 全部通过。
- [ ] Static Checks 通过。
- [ ] GitHub Actions 通过。
- [ ] 正式场景 Play Mode 回归通过。
- [ ] 沙盒回归通过。
- [ ] 文档已更新。

---

## 八、P9 完成后的项目状态

P9 完成后，项目应从「功能系统基本齐全的开发原型」提升为「具有正式演示场景和独立开发沙盒的可运行 Demo」。

预期结构：

```text
NarrativeEchoes2026
│
├── Runtime Systems
│   ├── Character
│   ├── Inventory
│   ├── Combat
│   ├── Quest
│   ├── Narrative
│   ├── Save
│   └── LLM
│
├── Editor Tools
│   └── Narrative Graph Editor
│
├── Character Assets
│   ├── Player
│   └── NPC Prefabs
│
├── Scenes
│   ├── DuskCourt
│   └── TestPlayground
│
└── Documentation
    ├── Technical Design
    ├── Story Design
    ├── Test Reports
    └── Weekly Retrospectives
```

**后续阶段候选方向**

P9 完成后，再评估是否进入：

* P10：角色表现与场景演出增强。
* P11：LLM 动态对话 V2（好感度、历史持久化、配置兼容）。
* P12：性能、构建、作品集包装与发布。

这些只是后续候选，不提前纳入 P9。

---

## 九、开发执行规则

本阶段继续沿用此前的协作流程：

1. 每次开始前先检查当前项目和对应文件。
2. 优先复用已经存在的脚本、Prefab、SO 和 Builder。
3. 先解释当天目标和设计原因。
4. 给出具体文件路径与 Unity 点击级操作步骤。
5. 涉及代码时，先读取现有完整代码，再给修改方案。
6. 不擅自覆盖用户现有代码。
7. 每次只推进一个可验证的小步骤。
8. 用户完成本地操作后，再进入下一步。
9. 每个阶段进行编译、测试和场景验证。
10. 用户确认 Push 后再检查远程仓库。

**特别说明**

Day 58 的模型审计是后续角色整合的前置条件。

如果模型资源本身不适合使用，就调整角色使用方案，不为了完成计划而强行使用。

如果场景拆分过程中发现现有 Builder 无法安全复用，先分析现有实现，再决定最小改动方案。

优先保证现有 716 项测试和已经完成的系统稳定，而不是追求新增文件数量。

---

## 十、P9 当前状态记录

| 日期 | Day | 状态 |
|---|---|---|
| P9 启动 | Day 57 | 已完成质量基线确认 |
| 已完成 | Day 58 | 已完成角色模型审计（两个 Tripo 模型作为后续储备暂不使用） |
| 跳过 | Day 59 | 无新模型接入，经确认跳过，直接进入 Day 60 |
| 已完成 | Day 60 | 已完成 6 个 NPC Prefab 化（723 测试全绿 + Play Mode 回归通过） |
| 已完成 | Day 61 | 已完成玩家 Prefab 化（731 测试全绿 + Console 无红错；`DuskCourt.unity` 创建顺延） |
| 已完成 | Day 62 | 已完成双入口构建器隔离、正式场景首次构建、夹具清理、构建后完整性与碰撞交互核验（2026-12-31 ~ 2027-01-01；沙盒瘦身 / `EditorBuildSettings` / Build Profiles 列为遗留项） |
| 已完成 | Day 63 | 已完成静态检查、离线编译 0 错、构建后核验与 EditMode **731 全绿**（用户 Unity Test Runner 复跑）；Windows Release 构建与 Build Profiles 列为遗留项 |
| 验收 | P9 | **已完成并验收通过（2027-01-01，用户确认）** |

**当前最近的开发任务**

**P9 状态：已完成并验收通过（2027-01-01）**

正式场景 `Assets/_Project/Scenes/DuskCourt.unity`（GUID `255402dab191b044383b2d328fb543b3`）已创建并完成首次构建；沙盒 `Assets/_Project/Scenes/TestPlayground.unity`（GUID `b7dd4287b1b1600489587c920e8e7a36`）保留原 GUID 与全部测试夹具；`DuskCourtSceneBuilder` 拥有 `Build Formal Dusk Court` / `Build Sandbox Dusk Court` 两个独立入口与完整安全校验；EditMode **731 / 731** 全绿。

**P9 提交记录**

| 提交 | 内容 |
|---|---|
| `dbd4321` | `feat:新增正式场景与双入口构建器`——`DuskCourtSceneBuilder.cs`、`DuskCourt.unity`（+`.meta`）、`TestPlayground.unity` 重建回写、`LocalEmissionBreath_{Amber,Azure}.mat` 与 9 个 `mon_*.controller` / 6 份 `NG_*.asset` / `prop_sacred_tree.prefab` 构建回写 |
| （本次文档提交） | `docs:完成P9整合验收与文档`——`docs/Week9_Retro.md` 入库、`AGENTS.md` §9、`README.md`、`docs/SceneSeparation_FormalAndSandbox.md` |
| 更早 | `42b2def` `fix:修复HUD血条蓝条换圆角背景后不收缩`；`b9699a1` `feat:整理玩家预制体`（`49e9012` 为 6 个 NPC Prefab） |

未纳入提交（按约定保留在工作区）：Codely 本地依赖 4 项（`Packages/manifest.json`、`Packages/packages-lock.json`、`ProjectSettings/PackageManagerSettings.asset`、`.codelyignore`）、14 个音频导入平台覆盖 `.meta`。

**后续待办（P9 尾项，待用户决定顺序）**

* 在 Unity 中配置 `EditorBuildSettings`（`DuskCourt.unity` index 0 `enabled: 1`、`TestPlayground.unity` index 1 `enabled: 0`）与 Build Profiles（`Windows Release` / `Dev Sandbox`），执行 Windows Release 构建与启动验收。
* 沙盒瘦身：`TestPlayground.unity` 移除 `EchoCourtVisuals` / `DuskCourtStage` / `DuskCourtAudioHost` / `DuskCourtPickups` / `DuskCourtNarrative` 等正式演出对象。
* 正式命名第二轮：`ManualTest_Enemy` / `Enemy_Slime (1)(2)` / `TestItem*` 改名须同步 `DuskCourtActorBuilder`、`DuskCourtSceneBuilder.ValidateSceneSkeleton`、`DuskCourtPickupBuilder.KeptKeyPickupNames`，并修改玩家可见文案「测试敌人」。
* 其他：`Player/CameraTarget/eye` 遗留 `BoxCollider` 清理评估；`DuskCourtEndingStager` 礼冠列表；`DuskCourtSceneBuilder.cs`（697 行）可拆前置检查类；`docs/SceneSeparation_FormalAndSandbox.md` 数据同步；P10 方向待用户确定。

---

## 附：对这份计划的两个关键安排

**第一，先角色审计，再整合场景。** 现在两个 Tripo 模型的 Avatar 和动画状态还没有经过 Unity Inspector 确认。如果先替换玩家，再发现骨骼或动画不兼容，就会把角色资源问题和 Player 控制问题混在一起，排查成本很高。

**第二，正式场景和沙盒分离必须独立验收。** `TestPlayground` 不能直接删除或改造成正式场景；我们要保留它作为后续开发的回归环境。正式场景创建、NPC Prefab 化、沙盒清理分开提交，出了问题才容易回滚。

目前建议先把这份文档作为 P9 的计划基线，暂时不直接写入 GitHub，也不提交代码。确认计划后，再从已经布置的 Day 58 角色模型审计继续。

---

*P9 计划文档结束。本文件作为 P9 的开发计划与复盘基线；实际执行结果、测试数量、提交 SHA、风险和技术债在每个开发日完成后追加记录。*
