# 第一周复盘（P1 核心框架 + 角色）

> 周期：Day 1–7｜引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17.3.0
> 规模：12 个脚本、817 行；4 次提交；1 次打包并脱离编辑器运行验证

## 一、产出概览

| 模块 | 文件 | 行数 | 职责 |
|---|---|---|---|
| Core | `EventBus.cs` | 66 | 泛型事件总线，跨系统唯一通信入口 |
| Core | `GameEvents.cs` | 60 | 全部事件定义（`readonly struct`） |
| Character | `PlayerMovement.cs` | 104 | CharacterController 移动 + 重力 + 相机相对方向 |
| Character | `CameraFollow.cs` | 23 | LateUpdate 平滑跟随 |
| Interaction | `IInteractable.cs` | 18 | 可交互对象契约（提示语 + 交互） |
| Interaction | `InteractionDetector.cs` | 110 | 范围检测、最近目标优先、按键触发 |
| Interaction | `NPCInteractable.cs` | 33 | NPC 实现，发布对话请求 |
| Interaction | `ItemPickup.cs` | 34 | 物品实现，发布拾取事件并销毁 |
| UI | `InteractionUI.cs` | 71 | 交互提示（订阅目标变化） |
| UI | `DialogueUI.cs` | 121 | 对话框（名字 + 内容 + 空格翻页） |
| UI | `PickupMessageUI.cs` | 27 | 拾取消息（当前输出 Console） |
| Editor | `ChineseFontFallbackSetup.cs` | 150 | 生成中文字体资产并注册全局回退 |

提交记录：

```
50a80f0  chore: 初始化 Unity 6.3 工程并完成第一周基础框架
2114d42  feat: 接入事件总线与交互对话 UI
d1cd749  docs: 更新第一周进度
```

## 二、三个设计问题

### 1. `IInteractable` 具体省掉了哪些代码

不加接口时，检测逻辑只有两种写法，都不可接受：

- **写进每个可交互类**：`NPCInteractable` 和 `ItemPickup` 各自实现一遍 `Physics.OverlapSphere` + 读按键 + 找最近目标。现在是 2 份，按范围规划到 P5 会有 NPC、物品、门、机关、叙事触发点等 6–10 类，就是 6–10 份重复代码，且改一处检测范围要改 N 个文件。
- **写进检测器的类型分支**：`switch` 或 `if (target is NPCInteractable)` 强转。每加一类对象都要改检测器，违反开闭原则，且检测器被迫认识所有业务类型。

接口把「检测」和「被检测对象的响应」切开：

```
InteractionDetector（写一次，110 行，永不因新增对象类型而改）
        │  只认 IInteractable
        ├── NPCInteractable      （33 行）
        ├── ItemPickup           （34 行）
        └── 后续任意新类型        （每个 30 行上下）
```

代价是每个实现类多写两行成员（`InteractionPrompt`、`Interact`）。**省掉的是「检测逻辑 × N」和「每新增一类就要改检测器」这两项**，后者才是真正会随时间恶化的部分。

### 2. 换 EventBus 之后，`PickupMessageUI` 少依赖了哪个命名空间

少了 `using NarrativeEchoes.Interaction`。

改造前：

```csharp
// 依赖具体业务类，且订阅的是那个类上的静态事件
using NarrativeEchoes.Interaction;
ItemPickup.ItemPickedUp += OnItemPickedUp;
```

改造后：

```csharp
// 只依赖 Core，不知道物品是谁、怎么被拾取的
using NarrativeEchoes.Core;
EventBus.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
```

收益不止是少一行 `using`：

- **依赖方向反转**。改造前 UI 依赖交互层（UI → Interaction），改造后两者都只依赖 Core（UI → Core ← Interaction），新增订阅者不需要动 `ItemPickup`。
- **订阅制天然支持一对多**。P2 的背包、P4 的任务进度都会订阅同一个 `ItemPickedUpEvent`，发布方一行不改。
- **附带修掉静态事件的跨会话残留**。`EventBus.ResetAll()` 用 `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` 在每次进入 Play 前清空订阅，解决关闭 Domain Reload 后第二次运行收到重复通知的问题（本工程当前 `EnterPlayModeOptions = 1`，只关 Domain Reload，这个场景每天都存在）。

### 3. `CameraFollow` 持续旋转的根因

问题代码：

```csharp
Vector3 desiredPosition = target.position + target.TransformDirection(offset);
```

`TransformDirection` 让相机偏移随角色朝向旋转，于是：

```
角色朝向 → 相机位置 → 相机朝向 → 移动方向 → 角色朝向
```

形成一个闭环。按 S 时，目标朝向 = −相机前方，角色转 180° 后相机被拉到另一侧，新的「前方」又反了过来，目标再次翻转，每帧差 180°，表现为持续旋转。

**关键结论：这是结构缺陷，不是参数问题。** 调 `Lerp`/`Slerp` 的 `t` 只改变收敛速度，改变不了系统是否存在稳定点——一个正反馈环在任何插值系数下都不会收敛。唯一的修法是断开环：

```csharp
Vector3 desiredPosition = target.position + offset;   // 偏移固定在世界空间
```

相机朝向恒定，移动方向就不再反过来驱动相机。同一周内还遇到它的变体：`cameraTransform` 在 Inspector 漏挂，代码用 `cameraTransform != null ? ... : Vector3.forward` 静默回退到世界坐标，表现为「功能不对但不报错」。后来改成 `Debug.LogError` 显式报错——**静默回退会把配置错误伪装成逻辑错误，这是排查成本最高的一类写法**。

## 三、四个真实缺陷与定位过程

### 缺陷 1：`Physics.OverlapSphere` 取 `hits[0]` 漏检

`hits` 的顺序不保证。若首个命中是子碰撞体且父级未实现接口，`GetComponentInParent` 返回 null，表现为「站在 NPC 面前按 E 没反应」。改为遍历 + `continue` 跳过无效命中 + 用 `sqrMagnitude` 取最近（省掉每帧开方）。

### 缺陷 2：`[SerializeField]` 被误当成命名规范

把 `_` 前缀和 `[SerializeField]` 混为一谈，给运行时缓存字段（`_characterController`、`_verticalVelocity`）加了序列化特性，导致 Inspector 多出两个可拖拽槽位，且 `Vertical Velocity` 每帧闪烁。**`[SerializeField]` 是序列化开关，与命名规范无关**；运行时缓存字段必须是纯私有。

### 缺陷 3：交互提示文案重复

接口返回完整短语「与宝箱卫士交谈」，UI 又包一层「按 E … 交互」，屏幕上出现「按 E 与 与 宝箱卫士 交谈 交互」。分工应固定为：**接口给动作短语，UI 只加按键前缀**。

### 缺陷 4（本周最重要）：打包后中文全部变成 `□`

编辑器里中文正常，打包后三个 TMP 文本全部变成方块。`Player.log` 里是成片的：

```
The character with Unicode value \u5B9D was not found in the [LiberationSans SDF] font asset
or any potential fallbacks. It was replaced by Unicode character \u25A1 in text object [NPCNameText].
```

定位链条：

1. 场景里三个 TMP 文本的 `m_fontAsset` 都是 `LiberationSans SDF`（guid `8f586378…`），该字体不含任何汉字字形
2. `TMP Settings.asset` 的 `m_fallbackFontAssets` 是空数组，没有回退链
3. 编辑器内 uGUI 2.0 会对缺失字形做**系统字体兜底**，所以看不出问题；打包后的播放器没有这层兜底

结论：**「编辑器能跑」不等于「打包能跑」，差异往往来自编辑器专有的兜底行为。** 修法是自带字体资产：

- 引入 Noto Sans SC（SIL OFL，可随仓库分发），放 `Assets/_Project/Art/Fonts/`
- `ChineseFontFallbackSetup` 生成 TMP 动态字体资产（SDFAA、90pt、1024×1024、多图集），并把材质与图集作为子资源一并写入
- 注册进 `TMP Settings` 的 `m_fallbackFontAssets`，全局生效，后续新增文本无需逐个改字体

选择动态模式而非静态图集的原因：汉字常用字 3500+，静态 1024 图集放不下，必须开多图集按需生成；代价是运行时首次显示某字会有一次字形烘焙（毫秒级）。

## 四、技术债清单（P2 开头处理）

| 项 | 现状 | 处理方式 |
|---|---|---|
| 序列化字段命名不统一 | `PlayerMovement` 用 `moveSpeed`，`ItemPickup` 用 `_itemId` | 统一为 `_camelCase` + `[FormerlySerializedAs("旧名")]` 保住 Inspector 里的值 |
| `interactRange` 默认值与场景不一致 | 代码 2.5，场景已是 2.5（早期为 1） | 已一致，无需处理；后续加 `OnValidate` 兜底下限 |
| 拾取提示仅输出 Console | `PickupMessageUI` 没有 TMP 文本 | P2 有 `ItemData` 后再做「获得 古旧钥匙 ×1」，现在做等于写占位文案 |
| 构建配置未落盘 | `ProjectSettings/BuildProfiles` 目录不存在 | 下次打包时在 Build Profiles 里保存一份，团队协作时才可复现 |
| `Physics.OverlapSphere` 每帧分配数组 | 110 行检测逻辑 | P3 战斗时换 `OverlapSphereNonAlloc` + 预分配缓冲 |

## 五、面试可讲的三段

1. **事件总线为何用 `readonly struct`**：编译期禁止事件携带 `GameObject` 引用，避免对象销毁后订阅方拿到「假 null」；配合 `SubsystemRegistration` 清空，解决关闭 Domain Reload 后的重复订阅。
2. **相机与移动的循环依赖**：能画出闭环、说明为什么调参无效、给出断环方案，并对比「坦克式 / 世界偏移 / 鼠标独立偏航」三种方案的适用场景。第三个方案是商业第三人称的标准做法，但要引入独立 `cameraYaw` 与鼠标输入，超出本周范围。
3. **编辑器与打包的行为差异**：从日志反推「缺字形 → 无回退链 → 编辑器有系统兜底」，再给出动态字体资产方案。这条体现的是排查方法而非编码能力，面试中比罗列功能更有区分度。
