# 叙事回响：第六周详细开发与教学计划（P6 可视化叙事编辑器 V1）

> 计划阶段：P6 可视化叙事编辑器 V1
> 周期：Day 36–42 · 预计 7 天
> 引擎：Unity 6.3 LTS（6000.3.28f1）+ URP 17
> 语言：C# 9 / .NET Standard 2.1
> 前置阶段：P5 数据驱动叙事运行时 V1 已完成（2026-12-21，355 例 EditMode 单测全绿）

注意：本文件先作为开发计划使用，每日完成后在 §九 追加实际结果，周末再汇总复盘。

---

## 一、本周核心目标与范围

### 本周核心目标

将第五周已经完成的叙事数据结构，转换成可以在 Unity 编辑器里通过节点和连线进行编辑的可视化工具。

**最终效果：** 打开一个叙事图资产，可以看到 Start、Dialogue、Choice、Condition、Event、Jump、End 节点；可以创建节点、拖动节点、连接节点、编辑节点数据、保存资产，并检查无效连接。

### 本周范围

* GraphView 编辑器窗口。
* 节点可视化与端口。
* 节点创建、删除、拖动。
* 节点连接与数据同步。
* Inspector 编辑节点数据。
* 图数据校验与错误提示。
* 保存、重新打开与数据一致性验证。

### 本周不做

* Runtime 叙事执行器重构。
* 存档系统（P7）。
* LLM 动态对话（P8）。
* 新增节点业务类型。
* 安装未经批准的第三方插件。

## 二、开始前：当前项目状态与设计依据

这次不是从零开始做编辑器。第五周已经提供了编辑器最重要的数据基础。

### 1. 已有代码，必须复用

| 现有文件 | 当前职责 | 第六周如何使用 |
|---|---|---|
| `NarrativeGraphData.cs` | 叙事图资产 | 作为编辑器数据源 |
| `NarrativeNode.cs` | 节点基类 | 映射为 GraphView 节点 |
| `StartNode.cs` | 起点数据 | 创建 Start 节点 |
| `DialogueNode.cs` | 对话数据 | 创建 Dialogue 节点 |
| `ChoiceNode.cs` | 选项数据 | 创建 Choice 节点 |
| `ConditionNode.cs` | 条件分支 | 创建 Condition 节点 |
| `EventNode.cs` | 事件动作 | 创建 Event 节点 |
| `JumpNode.cs` | 跳转数据 | 创建 Jump 节点 |
| `EndNode.cs` | 结束数据 | 创建 End 节点 |
| `NarrativeGraphDataEditor.cs` | 自定义 Inspector | 保留现有创建与编辑能力 |

目前已经有的编辑器脚本：

```
Assets/_Project/Scripts/Editor/
├── ChineseFontFallbackSetup.cs
└── NarrativeGraph/
    └── NarrativeGraphDataEditor.cs
```

注意：`NarrativeGraphDataEditor` 是自定义 Inspector，不是 GraphView。它已经能够创建七种多态节点，但没有可视化连线功能。

### 2. 已确认的技术约束

项目固定使用 Unity 6.3 LTS（6000.3.28f1）和 URP 17。

`AGENTS.md` 对本周有一条特别重要的规定：

> Unity 6.3 下 UnityEditor.Experimental.GraphView 有签名变动，不得照抄 Unity 2022 教程。P6 先做半天预研。

因此，第一天不会直接开始写 GraphView。我们先验证当前 Unity 版本实际提供的 API，再确定实现方式。

当前 `Packages/manifest.json` 中没有单独声明 GraphView 包，也没有额外声明 UI Toolkit 包。项目已有 `com.unity.modules.uielements`，但这不能代替对 GraphView API 的实际验证。

**技术选择原则：** 先确认现有 Unity Editor API 能否满足需求，不为了实现一个编辑器就贸然安装新依赖。

## 三、第六周最终架构

本周计划新增的编辑器结构：

```
Assets/_Project/Scripts/Editor/
└── NarrativeGraph/
    ├── NarrativeGraphDataEditor.cs       // 已有：保留
    │
    ├── NarrativeGraphWindow.cs           // 编辑器窗口
    ├── NarrativeGraphView.cs             // 节点画布
    ├── NarrativeNodeView.cs              // 节点视觉表现
    ├── NarrativePortView.cs              // 端口创建与规则
    ├── NarrativeNodeSearchWindow.cs      // 节点创建菜单
    ├── NarrativeGraphViewFactory.cs      // 数据与节点视图转换
    ├── GraphSaveUtility.cs               // 视图状态写回资产
    └── NarrativeGraphValidator.cs        // 图结构校验
```

这是计划目标，不代表第一天就创建所有文件。每天根据实际 API 预研和实现进度逐步建立。

### 1. 编辑器各层职责

```
NarrativeGraphWindow
    窗口入口 · 菜单 · 当前资产

NarrativeGraphView
    画布 · 节点布局 · 连线 · 交互

NarrativeNodeView
    节点显示与编辑

GraphSaveUtility
    数据保存与恢复

NarrativeGraphData
    第五周已经完成的 ScriptableObject 数据资产
```

这里有一个关键原则：

GraphView 负责编辑和展示，`NarrativeGraphData` 负责真正保存数据。

我们不会把 GraphView 中的节点对象直接当成游戏运行时数据。

例如：

* `DialogueNodeView` 是编辑器中的视觉对象。
* `DialogueNode` 是真正序列化到资产里的数据对象。
* `NarrativeExecutor` 仍然读取 `DialogueNode`，不认识 `DialogueNodeView`。

这样 P6 不会破坏 P5 的 Runtime 架构。

### 2. 数据流转

```mermaid
flowchart TD
    A["选择 NarrativeGraphData.asset"] --> B["NarrativeGraphWindow"]
    B --> C["GraphView 加载节点数据"]
    C --> D["创建 NodeView 和 Port"]
    D --> E["用户拖动节点 / 创建连线"]
    E --> F["GraphSaveUtility"]
    F --> G["更新 NarrativeNode 数据"]
    G --> H["保存 ScriptableObject"]
    H --> I["关闭并重新打开编辑器"]
    I --> C
```

最重要的验收不是“连线看起来成功了”，而是：

关闭窗口、重新打开后，连线仍然存在，而且 Runtime 读取到的节点连接关系正确。

## 四、每日详细教学安排

### Day 36：Unity 6.3 GraphView API 预研

第一天只做技术验证，不急着写业务功能

#### 今天要解决的问题

为什么不能直接照搬网上的 GraphView 教程？

因为 Unity Editor API 会随着版本变化。GraphView 又属于 `UnityEditor.Experimental` 命名空间，不能把旧版本教程中的构造函数、方法签名和回调当成 Unity 6.3 一定支持的接口。

#### 知识点 1：GraphView 与 UI Toolkit 的关系

* UI Toolkit：Unity 编辑器界面系统。
* GraphView：基于 UI Toolkit 的节点图编辑能力。
* Node：节点视觉容器。
* Port：节点输入和输出端口。
* Edge：连接两个端口的连线。
* GraphView：管理节点、连线、选择和视图操作。

今天要理解它们的关系，而不是记住每个类的 API。

#### 知识点 2：GraphView 与 IMGUI 的区别

项目现在的 `NarrativeGraphDataEditor` 使用：

```csharp
EditorGUILayout.PropertyField(...)
```

这是 IMGUI 的绘制方式。

而 GraphView 使用 `VisualElement` 体系。

两者并不是互相替代关系：

* 现有 Inspector 继续负责传统资产属性编辑。
* GraphView 负责复杂节点布局和连线。
* 两者可以共存，甚至可以共享同一个 ScriptableObject。

#### 今天的操作步骤

* 打开 Unity 6.3 项目。
* 查看 `Window → Package Manager`，确认现有包状态。
* 检查 `Packages/manifest.json` 和 `packages-lock.json`。
* 在项目中检查是否已有 GraphView API 引用。
* 使用 Unity 6.3 对应的 API 文档核对 GraphView、Node、Port、Edge、GraphViewChange 等类型。
* 验证窗口创建、GraphView 添加、节点显示、端口创建、连线回调这些最小能力。
* 记录实际可用的构造函数、方法签名和回调。

#### 今天的代码目标

只做最小验证，不创建完整业务编辑器。

预期验证内容：

```
Editor Window
    └── GraphView
          ├── Node
          ├── Input Port
          ├── Output Port
          └── Edge
```

#### 今天的验收标准

* 确认 Unity 6.3 中 GraphView API 的实际可用性。
* 可以打开一个独立编辑器窗口。
* 窗口中可以显示一个测试节点。
* 可以显示输入和输出端口。
* 可以验证两个测试节点之间的连线。
* 确认是否需要任何新依赖；未经批准不安装。
* 将预研结论写入第六周计划或技术记录。

今天不提交伪完成的业务代码。

提交建议：如果只有预研文档，可以提交 `docs: 完成GraphView API预研`

#### Day 36 预研结论（2026-12-21）

环境：Unity `6000.3.28f1`（URP 17.3.0）。预研代码：`Assets/_Project/Scripts/Editor/NarrativeGraph/NarrativeGraphApiProbeWindow.cs`，菜单入口 `Tools → Narrative Echoes → GraphView API Probe`。

结论：

1. **无需任何新依赖**。`GraphView` 位于编辑器自带的 `UnityEditor.GraphViewModule.dll`（命名空间 `UnityEditor.Experimental.GraphView`），`Packages/manifest.json` 无需增改，也不涉及 UI Toolkit 包声明。
2. **Unity 6.3 下实际可用的类型**：`GraphView`、`Node`、`Port`、`Edge`、`Direction`、`Orientation`、`Port.Capacity`、`GridBackground`、`ContentZoomer`、`ContentDragger`、`SelectionDragger`、`RectangleSelector`。
3. **与旧教程的主要签名差异**：`AddManipulator` 不再是 `VisualElement` / `GraphView` 的实例方法，而是 `UnityEngine.UIElements.VisualElementExtensions` 上的扩展方法（`AddManipulator(this VisualElement, IManipulator)`）。子类内必须写 `this.AddManipulator(new ContentDragger());`，照抄旧教程的无接收者写法会报 `CS0103`。
4. **已验证的最小链路**：`EditorWindow.CreateGUI` 中添加 `GraphView` → `node.InstantiatePort(...)` 创建输入/输出端口并加入 `inputContainer` / `outputContainer` → `output.ConnectTo(input)` 生成 `Edge` 并 `AddElement` → `GridBackground` + `SetupZoom(...)` 支持网格与缩放。用户交互创建连线由 `graphViewChanged` 回调捕获，`GraphViewChange.edgesToCreate` 返回新连线；`GetCompatiblePorts()` 可过滤同节点端口并允许不同节点的 Input / Output 配对。`RefreshPorts()`、`RefreshExpandedState()`、`SetPosition(Rect)` 均可用。
5. **实际表现**：窗口可正常打开，节点可拖动，画布可平移与缩放；手动验证用户拖拽建线被 `graphViewChanged` 捕获，同节点连接被 `GetCompatiblePorts()` 过滤；编译结果 0 错误 0 警告，无废弃 API 告警。

对后续实现的影响：Day 37 起直接使用上述已验证 API；`AddManipulator` 统一带 `this.` 调用；`NarrativeGraphApiProbeWindow.cs` 仅作预研探针，不进入正式编辑器架构，可在 Day 37/38 稳定后删除或保留为回归探针。

### Day 37：创建 NarrativeGraphWindow 和 GraphView 主画布

建立编辑器入口

#### 今天要解决的问题

我们已经有叙事图资产，但是每次只能通过 Inspector 查看节点列表。

今天让它拥有独立的可视化编辑窗口。

#### 知识点 1：EditorWindow

`EditorWindow` 是 Unity 编辑器窗口的基类。

它和 `MonoBehaviour` 有本质区别：

| MonoBehaviour | EditorWindow |
|---|---|
| 运行时组件 | 编辑器工具 |
| 挂载 GameObject | 通过菜单打开 |
| 随场景生命周期工作 | 随编辑器窗口生命周期工作 |
| 进入 Player 构建 | 不进入 Player 构建 |

所以今天的代码全部放在：

```
Assets/_Project/Scripts/Editor/NarrativeGraph/
```

#### 知识点 2：窗口生命周期

重点理解：

* `CreateGUI`
* 窗口打开和关闭
* `VisualElement` 树
* GraphView 的添加和移除
* 当前选中的资产

不要把所有逻辑塞进一个窗口类。

#### 今天的新增文件

* `NarrativeGraphWindow.cs`
* `NarrativeGraphView.cs`

职责：

* `NarrativeGraphWindow`：注册菜单入口；打开窗口；获取当前选择的 `NarrativeGraphData`；创建并管理 GraphView。
* `NarrativeGraphView`：创建画布；设置缩放与平移；添加网格背景；管理节点和连线；提供节点创建入口。

#### Unity 操作步骤

* 在 Project 窗口定位 `Assets/_Project/Scripts/Editor/NarrativeGraph/`。
* 创建当天需要的 Editor 脚本。
* 等待 Unity 编译。
* 通过菜单打开叙事编辑器。
* 测试窗口是否能正常关闭和重新打开。
* 测试画布是否支持平移和缩放。

#### 今天的验收标准

* 菜单可以打开 Narrative Graph Window。
* 窗口中显示 GraphView。
* 可以平移和缩放。
* 可以显示背景网格。
* 关闭窗口不会产生 Runtime 代码引用。
* Console 没有编译错误。

提交建议：`feat: 创建叙事图编辑器窗口`

### Day 38：七种叙事节点的可视化

建立节点表现层

#### 今天要解决的问题

如何将第五周已经存在的七种节点，转换成编辑器中的视觉节点？

今天不重新设计节点数据结构，只做数据到视觉对象的映射。

#### 知识点 1：数据对象与视觉对象分离

例如：

```
DialogueNode
    ├── NodeId
    ├── DialogueText
    └── NextNodeId
```

它是游戏实际使用的数据。

而：

```
DialogueNodeView
    ├── 标题：Dialogue
    ├── 对话文本输入框
    ├── NodeId 显示
    └── 输出端口
```

它是编辑器中的视觉表示。

两者不能混为一谈。

#### 知识点 2：工厂模式

为什么不在 `NarrativeGraphView` 里写七个 `if/else`？

因为节点类型会越来越多，节点创建逻辑应该集中管理。

我们将建立节点创建工厂，根据真实数据类型生成相应的 NodeView。

#### 今天的目标节点

七种节点的视觉规划：

| 节点 | 视觉类 | 特点 |
|---|---|---|
| Start | StartNodeView | 起点 · 输出端口 |
| Dialogue | DialogueNodeView | 对话内容 · 输出端口 |
| Choice | ChoiceNodeView | 多个选项 · 多个输出端口 |
| Condition | ConditionNodeView | True / False 输出 |
| Event | EventNodeView | 动作摘要 · 输出端口 |
| Jump | JumpNodeView | 目标节点 · 输出端口 |
| End | EndNodeView | 终点 · 无输出端口 |

#### 今天的代码目标

* `NarrativeNodeView.cs`
* `NarrativeGraphViewFactory.cs`

具体实现时，可以先建立公共节点视图基类，再为七种节点建立映射。

每个节点至少显示：

* 节点类型。
* `NodeId`。
* 核心字段摘要。
* 对应输入端口。
* 对应输出端口。

#### 今天的验收标准

* 七种节点都能显示。
* 节点标题和类型正确。
* `NodeId` 正确。
* Start 没有输入端口。
* End 没有输出端口。
* Choice 能表达多个输出。
* Condition 能区分 True / False。
* 没有重复创建 Runtime 节点数据。

提交建议：`feat: 增加七种叙事节点视图`

### Day 39：节点创建、删除、端口与连线

建立核心编辑能力

#### 今天要解决的问题

只有节点，没有连线，编辑器还不能真正编辑叙事流程。

今天要实现：

* 右键创建节点。
* 删除节点。
* 节点之间建立连接。
* 不合法连接被拒绝。
* 连线可以正确显示。

#### 知识点 1：Port

`Port` 是 GraphView 中节点连接的端口。

它需要明确：

* 输入还是输出。
* 接受哪种连接。
* 可以连接几个端口。
* 对应哪个业务字段。

例如：

```
Start
  Output
     │
     ▼
Dialogue
  Input
  Output
```

#### 知识点 2：不同节点的连接规则

我们根据第五周节点结构制定端口规则：

| 节点 | 输入 | 输出 |
|---|---|---|
| Start | 无 | Next |
| Dialogue | Input | Next |
| Choice | Input | 每个 Option 一个输出 |
| Condition | Input | True / False |
| Event | Input | Next |
| Jump | Input | Next |
| End | Input | 无 |

注意：Jump 的实际目标字段是 `TargetNodeId`，它在数据模型中不一定等同普通的 `NextNodeId`。编辑器要尊重已有字段语义。

#### 知识点 3：连接规则与图结构规则

我们要区分两件事：

* GraphView 能否让用户拖出一条线。
* 这条线是否符合叙事数据结构。

例如：

* 一个 Start 不应存在多个输出。
* 一个 End 不应有输出。
* Condition 必须区分 True 和 False。
* Choice 每个选项都要对应自己的目标。

视觉上连得上，不代表数据结构一定正确。

#### 今天的代码目标

* `NarrativePortView.cs`
* `NarrativeNodeSearchWindow.cs`

并完善：

* `NarrativeGraphView.cs`
* `NarrativeNodeView.cs`

#### 今天的验收标准

* 右键菜单可以创建节点。
* 删除节点有效。
* 节点可以拖动。
* Start 可以连接 Dialogue。
* Condition 可以连接 True / False 两个分支。
* Choice 可以分别连接不同分支。
* End 不能创建输出连线。
* 不合法的端口组合被阻止。

提交建议：`feat: 实现叙事节点创建与连线`

### Day 40：节点属性编辑与 Graph 数据同步

让编辑器真正修改数据

#### 今天要解决的问题

现在节点可以显示、可以连接，但如果用户修改节点文本，怎么写回 `NarrativeGraphData`？

这是本周最重要的工程问题之一。

#### 知识点 1：GraphView 不是数据源

举例：

用户在 Dialogue 节点中修改：

```
你好，旅行者。
```

这时我们必须完成：

```
用户输入
   ↓
DialogueNodeView
   ↓
DialogueNode 数据对象
   ↓
NarrativeGraphData
   ↓
资产序列化保存
```

如果只修改了 UI，没有修改资产，关闭窗口后数据就会丢失。

#### 知识点 2：SerializedObject 与 Undo

编辑器修改资产必须考虑：

* `SerializedObject`
* `SerializedProperty`
* `Undo.RecordObject`
* `EditorUtility.SetDirty`
* Unity 的资产保存流程

尤其是项目大量使用 `[SerializeReference]` 多态对象，不能随意替换整个节点列表，否则可能造成类型和已有数据丢失。

#### 今天的代码目标

`GraphSaveUtility.cs`

今天需要实现两种同步：

加载：

```
NarrativeGraphData
    ↓
GraphView
```

保存：

```
GraphView
    ↓
NarrativeGraphData
```

需要保存：

* `NodeId`。
* 节点类型。
* 节点位置。
* 节点内容。
* Choice 选项数据。
* Condition 的 True / False 目标。
* Jump 的目标节点。
* 普通节点的 `NextNodeId`。

其中节点位置是编辑器专属数据。具体保存位置需要结合现有 `NarrativeGraphData` 结构决定，不能擅自破坏 Runtime 配置。

#### 今天的验收标准

* 修改 Dialogue 文本后，资产数据同步更新。
* 修改 Choice 选项后，数据同步更新。
* 修改 Condition 连接后，数据同步更新。
* 节点位置能够保存。
* Ctrl+Z / Ctrl+Y 行为符合预期。
* 保存后关闭窗口。
* 重新打开窗口，节点内容和连接恢复。

提交建议：`feat: 实现叙事图数据同步保存`

### Day 41：叙事图结构校验与错误提示

保证编辑器不会保存明显错误的剧情图

#### 今天要解决的问题

编辑器允许创建和连线，不代表用户一定会创建正确的图。

例如：

* Start 指向不存在的节点。
* Dialogue 没有下一节点。
* Choice 某个选项没有目标。
* Condition 缺少 True 分支。
* 两个节点使用同一个 `NodeId`。
* 某些节点完全无法从 Start 到达。

第五周复盘已经把这类问题列为 P5 遗留技术债。本周应当利用可视化编辑器把它们提前发现。

#### 知识点 1：静态检查

静态检查只分析配置，不真正运行剧情。

例如：

```
Start → Dialogue → Choice
                    ├── Dialogue A → End
                    └── Dialogue B → End
```

这张图在结构上合理。

但如果：

```
Start → Dialogue → missing_node
```

就应该提示引用错误。

#### 知识点 2：图遍历

我们需要理解：

* 节点集合。
* 边集合。
* 起点。
* 可达节点。
* 孤立节点。
* 不存在的目标节点。

通过从 Start 开始遍历，可以发现无法到达的节点。

#### 今天的代码目标

`NarrativeGraphValidator.cs`

第一版建议覆盖：

| 检查项 | 预期 |
|---|---|
| `NarrativeId` 为空 | Error |
| `NodeId` 为空 | Error |
| `NodeId` 重复 | Error |
| Start 数量不正确 | Error |
| 目标节点不存在 | Error |
| 必需分支缺失 | Error |
| End 存在输出 | Error |
| 孤立节点 | Warning |
| 无法到达的节点 | Warning |

另外，检查工具要兼容现有节点字段，不能把所有节点简单视为只有一个 `NextNodeId`。

#### Unity 操作目标

在 GraphView 中提供一个验证入口：

```
[Validate Graph]
```

点击后：

* 显示错误数量。
* 显示警告数量。
* 显示具体 `NodeId`。
* 尽可能定位对应节点。

#### 今天的验收标准

* 正常图通过校验。
* 重复 `NodeId` 被发现。
* 缺失目标节点被发现。
* 缺失分支被发现。
* 孤立节点能提示。
* 错误与警告分级。
* 校验不修改原始数据。

提交建议：`feat: 增加叙事图结构校验`

### Day 42：完整流程测试、资产验证与第六周收尾

本周最终验收

#### 今天要解决的问题

一个编辑器不能只在当前窗口中工作。

今天要验证它是否能可靠地编辑真实叙事资产，并且不破坏第五周的 Runtime。

#### 知识点 1：编辑器与 Runtime 解耦

最终验证：

```
NarrativeGraphWindow
       ↓
NarrativeGraphData
       ↓
NarrativeExecutor
       ↓
DialogueUI / ChoiceUI
```

Runtime 不应该引用：

```csharp
using UnityEditor;
using UnityEditor.Experimental.GraphView;
```

也不应该认识：

* `NarrativeNodeView`
* `NarrativeGraphView`
* `GraphSaveUtility`

#### 知识点 2：真实资产回归

使用已有：

`NG_Ruins_Guard.asset`

这份资产已经被第五周实际 Play 测试使用。

我们不另建一份完全无关的测试资产来掩盖真实数据问题。

#### 今天的完整测试流程

* 打开 `NG_Ruins_Guard.asset`。
* 通过 GraphView 查看已有节点。
* 修改一段对话内容。
* 修改一个选项目标。
* 保存资产。
* 关闭编辑器窗口。
* 再次打开资产。
* 确认节点和连接没有丢失。
* 执行 Validate Graph。
* 进入 Play Mode。
* 找到遗迹守卫 NPC。
* 触发叙事对话。
* 测试两个选项分支。
* 测试结束和 ESC 取消。
* 运行 EditMode 全部测试。
* 检查 Console 和 Git 变更。

注意：第五周已有资产不是完整的四路线条件剧情。本周可以用它验证现有两分支流程，不把尚未实现的四路线当成验收前提。

#### 最终验收标准

* 编辑器窗口可正常打开。
* 七种节点都能显示。
* 节点可创建、删除和移动。
* 端口和连线工作正常。
* 数据可以双向同步。
* 资产关闭再打开数据不丢失。
* Undo / Redo 基本可用。
* 图结构校验正常。
* Runtime 无 UnityEditor 依赖。
* P5 现有功能无回归。
* EditMode 测试无回归。
* 第六周复盘完成。
* `AGENTS.md` 当前阶段更新。

提交建议：`docs: 完成第六周可视化编辑器复盘`

## 五、本周重点知识讲解清单

第六周的教学不仅是完成代码，还要知道为什么这么写。本周重点讲这六个知识点：

| 知识点 | 需要掌握的程度 | 为什么重要 |
|---|---|---|
| EditorWindow | 理解生命周期与窗口管理 | 编辑器入口 |
| UI Toolkit | 理解 VisualElement 体系 | GraphView 的 UI 基础 |
| GraphView | 理解 Node、Port、Edge | 编辑器核心 |
| 工厂模式 | 理解数据类型到视图的映射 | 七种节点扩展 |
| SerializedObject / Undo | 理解资产编辑与撤销 | 保证数据安全 |
| 图遍历与校验 | 能自己分析节点关系 | 保证叙事图正确 |

其中最重要的是：

第一：GraphView 与真实数据的关系。

不能出现“界面上连上了，资产里却没有保存”的情况。

第二：`[SerializeReference]` 的多态数据编辑。

第五周已经建立了多态序列化基础，第六周必须在这个基础上工作，而不是绕过它重新建立另一套数据模型。

第三：编辑器工具与 Runtime 分离。

这是 Unity 客户端工程和普通脚本拼装之间的重要区别。

## 六、本周可能遇到的技术风险

| 风险 | 解决方式 |
|---|---|
| Unity 6.3 GraphView API 与教程不一致 | Day 36 先验证实际签名 |
| Choice 多输出连接难处理 | 每个 Option 对应独立输出端口 |
| Condition 分支保存错误 | True / False 分别映射真实字段 |
| `[SerializeReference]` 数据丢失 | 尽量沿用现有对象，通过序列化属性修改 |
| 节点位置无法持久化 | 明确 Editor 专属布局数据的保存位置 |
| Undo / Redo 不完整 | Day 40 专门测试 |
| 删除节点后留下悬空引用 | 删除时同步处理对应连线和引用 |
| 图结构错误无法定位 | Validator 返回 `NodeId` 并定位节点 |

特别强调：如果 Day 36 发现 Unity 6.3 的 GraphView API 与项目环境不兼容，我们会先调整技术方案并确认，不会为了赶进度引入未经批准的包。

## 七、本周结束时的预期成果

第六周交付清单：

| 交付项 | 目标 |
|---|---|
| 编辑器入口 | `NarrativeGraphWindow` |
| 节点可视化 | 七种节点视图与端口 |
| 交互编辑 | 创建、删除、拖动、连线 |
| 数据持久化 | 编辑、保存、重载、Undo |
| 图结构校验 | 错误、警告、节点定位 |
| 回归测试 | P5 Runtime 不回归 |

第六周完成后，项目将形成一个比较完整的开发闭环：

```
ScriptableObject 数据
        ↓
可视化编辑器编辑
        ↓
数据保存
        ↓
结构校验
        ↓
NarrativeExecutor 执行
        ↓
游戏中的分支对话
```

这也是作品集里很值得展示的一项能力：不仅能实现游戏玩法，还能为游戏内容开发制作专用工具。

## 八、每日教学方式

每天开始时，我会先检查 GitHub 最新提交、`AGENTS.md`、当天涉及的文件和测试，确认没有重复造轮子。

然后按这个顺序推进：

* **今日目标：** 今天为什么要做这项功能。
* **原理讲解：** 先理解概念、职责和调用链。
* **现有代码检查：** 确认应该复用什么。
* **具体实施：** 提供完整代码或明确的修改位置。
* **Unity 操作：** 按菜单和 Inspector 的实际步骤操作。
* **验证：** 编译、Console、画面和测试结果。
* **Git：** 给出提交信息。
* **确认：** 你完成并确认后，我们再进入下一天。

不会一次性把七天所有代码塞给你，也不会默认你已经理解 GraphView 的 API。

建议第六周就按这个计划执行。第一项正式工作是 Day 36：Unity 6.3 GraphView API 预研。预研结论确认之前，不创建完整编辑器，不安装新包。

## 九、每日实际结果与周末复盘填写

每日完成后在本节追加记录，周末汇总。

| 项目 | 实际结果 |
|---|---|
| 本周完成天数 | 7 天（Day 36–42，2026-12-21 ~ 2026-12-23） |
| 新增编辑器代码 | 9 个编辑器脚本共约 2,292 行 C#（`Editor/NarrativeGraph/`）：`NarrativeGraphWindow` 264、`NarrativeGraphView` 936、`NarrativeNodeView` 466、`NarrativeNodeSearchWindow` 84、`NarrativeGraphViewFactory` 38、`NarrativePortView` 27、`NarrativeGraphValidator` 293、`GraphSaveUtility` 26、`NarrativeGraphApiProbeWindow` 152；另新增运行时布局数据类 `NarrativeNodePositionData`（16 行） |
| 新增测试数量 | 12 例（`NarrativeGraphValidatorTests`：配置校验、目标缺失、分支缺失、重复 NodeId、孤立/不可达警告、不修改原数据） |
| 测试通过数量 | 367 / 367（EditMode；起点 355） |
| 编辑器端到端测试 | `NG_Ruins_Guard.asset`：打开窗口 → 改对话文本、改选项目标 → 保存 → 关闭重开节点/连线/文本/位置均在 → `Validate Graph` 0 错误 0 警告；`NG_Ruins_test.asset`：七种节点显示、右键创建、卡片编辑、选项增删、Undo/Redo 均通过；Play 两分支与 ESC 取消无回归，Console 无报错 |
| 发现的主要 Bug | ① Unity 6.3 `AddManipulator` 是扩展方法，需 `this.AddManipulator(...)`；② 原 D39 缺右键创建节点、D40 缺节点属性编辑界面；③ 新建 Choice 默认 0 个选项，卡片无输入框；④ 切资产时校验面板未清空、全局问题 `NodeId` 为空显示 `[]`、结果面板 180 高度无滚动；⑤ 撤销/重做后画布未按数据重建；⑥ 连线创建 Undo 标签误写为 `Delete Narrative Edge`；⑦ 校验器发现 `NG_Ruins_Guard.asset` 中孤立 `node_end` |
| 解决方式 | ① 预研确认后统一 `this.AddManipulator`；② 补 `NarrativeNodeSearchWindow` + 右键菜单 + `CreateNode`，`NarrativeNodeView` 卡片内 TextField 编辑写回数据；③ 新建 Choice 默认带 `option_1`，卡片支持「+ 添加选项」/「×」删除并自动生成唯一 `OptionId`，经 `RebuildFromData` 重建刷新端口；④ 窗口清空/隐藏面板、空 `NodeId` 不显示方括号、问题列表放 `ScrollView`；⑤ 窗口订阅 `Undo.undoRedoPerformed` 重建画布并清空面板；⑥ 修正标签；⑦ D41 删除孤立节点并新增 12 例校验测试 |
| 未完成任务 | 窗口内未做 Condition 的 `ICondition` 对象配置与 Event 的 `Actions` 列表编辑（按计划仍走 Inspector）；四路线条件剧情非本周验收前提；`Assets/_Recovery/0.unity` 仍被 `d18bac1` 跟踪待清理 |
| 技术债 | ① Condition/Event 内容编辑仍走 Inspector；② `NarrativeGraphView` 936 行、`NarrativeNodeView` 466 行、`NarrativeGraphValidator` 293 行，均超/接近 300 行建议拆分；③ 选项增删会按索引重排输出端口，已连线选项增删依赖整图重建；④ `NG_Ruins_Guard.asset` 的 `node_start` 仍无独立位置记录，首次打开与 `node_dialogue` 可能重叠；⑤ `NarrativeGraphApiProbeWindow` 为预研探针，保留作 API 回归参考；⑥ P5 遗留技术债（选项条件、EndingId 未消费等）本周未处理 |
| Git 提交记录 | 见下「第六周提交记录」 |

### 每日记录

| 日期 | 完成内容 | 测试结果 | 备注 |
|---|---|---|---|
| Day 36 | 2026-12-21：完成 Unity 6.3 GraphView API 预研；新增探针窗口 `NarrativeGraphApiProbeWindow.cs`（菜单 `Tools → Narrative Echoes → GraphView API Probe`），验证 `GraphView`、`Node`、`Port`、`Edge`、`GridBackground`、`ContentDragger`、`SelectionDragger`、`RectangleSelector` 与 `Port.ConnectTo`；确认无需新依赖；修正 `AddManipulator` 为扩展方法调用 `this.AddManipulator(...)`；结论记入 Day 36 节 | 编译 0 错误 0 警告；Unity 内实测窗口打开、节点拖动、画布平移缩放正常 | 预研探针，非业务编辑器代码；无新增测试 |
| Day 37 | 2026-12-21：新增 `NarrativeGraphWindow.cs`（菜单 `Tools → Narrative Echoes → GraphView Graph`，`CreateGUI` 建工具栏，`Selection.activeObject` 取 `NarrativeGraphData`）与 `NarrativeGraphView.cs`（`SetupZoom`、`ContentDragger`/`SelectionDragger`/`RectangleSelector`、`GridBackground`）；提交 `c13c132`（2 文件 +97） | 无自动化测试；离线编译 0 错误 0 警告（2026-12-23 复验） | 窗口打开与画布平移缩放为手动验收；无新增单测 |
| Day 38 | 2026-12-21：`d18bac1` 新增节点视图基类 `NarrativeNodeView`、工厂 `NarrativeGraphViewFactory` 与示例资产 `NG_Ruins_test.asset`；`3293d73` 补 `PopulateView` 三列网格布局；`2e2f015` 补七种节点摘要；`85b0911` 新增 `NarrativePortView`、`BuildPorts`（Start 无输入、End 无输出、Choice 每选项一输出、Condition 分 True/False、Jump 用 `TargetNodeId`）并补工厂 `ConditionNode` 分支 | 无自动化测试；离线编译 0 错误 0 警告（2026-12-23 复验） | `d18bac1` 把 `Assets/_Recovery/0.unity`（7299 行）一并提交入库，待清理；两份资产合起来才覆盖七种节点（`NG_Ruins_Guard` 含 Choice，`NG_Ruins_test` 含 Condition/Event/Jump），没有单份资产含全部七种 |
| Day 39 | 2026-12-21：`65cbcdc` 实现 `OnGraphViewChanged` 连线创建写回（`TrySetOutputTarget` 覆盖普通 `NextNodeId`、Choice 的 `Options[i].NextNodeId`、Condition 的 True/False、Jump 的 `TargetNodeId`）并由 `RestoreEdges` 重建连线；`baee789` 实现连线删除 `TryClearOutputTarget` 清空字段；`GetCompatiblePorts` 拦截同节点、同方向、异类型端口 | 无自动化测试；离线编译 0 错误 0 警告（2026-12-23 复验） | 原 12-21 提交未含右键创建节点；2026-12-23 补齐：新增 `NarrativeNodeSearchWindow.cs`（`ISearchWindowProvider` 列出七种节点）与画布右键菜单「创建叙事节点」→ `SearchWindow` → `CreateNode`（自动生成唯一 `NodeId`、写入 `Nodes` 与 `NodePositions`、`Undo.RecordObject` + `SetDirty`；仅允许一个 StartNode）；离线编译通过；2026-12-23 Unity 实测通过（Day 42） |
| Day 40 | 2026-12-22：`a28884e` 新增 `NarrativeNodePositionData` 与 `NarrativeGraphData.NodePositions`，删节点时同步清引用、删位置，新增 `GraphSaveUtility.Save`（`SetDirty` + `SaveAssetIfDirty`）；`2987a4d` 拖动节点保存位置到资产、`PopulateView` 按保存位置恢复并重建连线，关键修改接入 `Undo.RecordObject` | 无自动化测试；离线编译 0 错误 0 警告（2026-12-23 复验） | 原 12-22 提交仅同步连线目标与位置；2026-12-23 补齐节点属性编辑：`NarrativeNodeView` 为 Dialogue（Speaker/Text）、Choice（各选项 DisplayText 并同步输出端口名）、End（EndingId）提供 TextField，改动写回数据并 `Undo.RecordObject` + `SetDirty` + 刷新摘要，边变化后也刷新各节点摘要；未做：Condition 的 `ICondition` 对象、Event 的 `Actions` 列表仍走 Inspector；2026-12-23 追加：新建 Choice 默认自带 1 个空选项（`option_1`），节点卡片提供「+ 添加选项」与每个选项的「×」删除按钮，自动生成唯一 `OptionId`，选项数量变化后按数据重建画布；离线编译通过；2026-12-23 Unity 实测通过（Day 42） |
| Day 41 | 2026-12-22：`7cbb14a` 新增 `NarrativeGraphValidator`（复用 `ValidateConfiguration`，检查七类节点目标、Choice 选项、Condition 条件、BFS 可达性警告，不修改数据）；`NarrativeGraphWindow` 增加 Validate Graph 按钮与结果面板（错误红/警告黄/点击定位）、`NarrativeGraphView.FocusNodeById`；新增 `NarrativeGraphValidatorTests` 12 例；删除 `NG_Ruins_Guard.asset` 孤立的 `node_end` | 离线 12/12 通过，全仓 367 例 `[Test]`；2026-12-23 用真实校验器复验资产：`NG_Ruins_Guard` 0 错误 0 警告，`NG_Ruins_test` 3 错误 3 警告（预期内） | 遗留非阻断 3 项（切资产不清空面板、全局问题 `[]`、面板无滚动）已于 2026-12-23 修复并随 `b2ee57c` 提交；`NG_Ruins_Guard` 的 `node_start` 无位置记录，按默认 (0,0) 恢复可能与 `node_dialogue` 轻微重叠 |
| Day 42 | 2026-12-23：完成 W6D42 全流程验收；`b2ee57c` 补齐 D39 右键创建节点与 D40 节点属性编辑，并修复 Choice 新建默认无选项问题（默认带 `option_1`，卡片可「+ 添加选项」/「×」删除）；真实资产 `NG_Ruins_Guard.asset` 走通改文本、改选项目标、保存、关闭重开、重新校验；测试资产验证七种节点与 Undo/Redo | Unity 6.3 编译无报错；离线编译 0 错误 0 警告；`NG_Ruins_Guard.asset` 0 错误 0 警告；EditMode **367/367 通过**（355 基线 + 12 校验器）；Play 两分支与 ESC 取消正常，Console 无报错 | 最终验收 12 项全部达成（见下「最终验收标准核对」）；Condition 配置与 Event Actions 仍走 Inspector；`NG_Ruins_Guard.asset` 节点布局微调；`NG_Ruins_test.asset` 保留测试期间的连线与位置修正（1 错误 0 警告，预期内）；本周收尾已更新 `AGENTS.md` §9 / §12 |

### Day 36 技术结论

* Unity 6.3 当前环境可直接使用 `UnityEditor.Experimental.GraphView`，无需新增依赖。
* GraphView 可正常创建窗口画布、网格、节点、端口和连线。
* `graphViewChanged` 可以捕获用户交互创建连线，并通过 `edgesToCreate` 获取新连线。
* `GetCompatiblePorts()` 可以过滤同节点端口，并允许不同节点的 Input / Output 配对。
* 操作器注册采用显式 `this.AddManipulator(...)`，以当前 Unity 6.3 实测代码为准。
* GraphView 仍属于 Experimental API，后续实现继续以当前 Unity 版本实际编译结果为准。

### 最终验收标准核对（Day 42）

| # | 验收标准 | 结果 | 证据 |
|---|---|---|---|
| 1 | 编辑器窗口可正常打开 | 达成 | `Tools → Narrative Echoes → GraphView Graph` 正常打开，选中 `NG_Ruins_Guard.asset` 后显示 7 节点画布 |
| 2 | 七种节点都能显示 | 达成 | `NG_Ruins_Guard` 显示 Start / Dialogue / Choice / End；`NG_Ruins_test` 与右键菜单覆盖 Condition / Event / Jump，七种节点及端口均正常显示 |
| 3 | 节点可创建、删除和移动 | 达成 | 右键「创建叙事节点」可创建七种节点（Start 限一个）；节点可拖动、Delete 删除并同步清理引用与位置 |
| 4 | 端口和连线工作正常 | 达成 | Choice 增删选项后端口同步重建；拖线建立连接、选中连线删除、删节点后清悬空引用均正常 |
| 5 | 数据可以双向同步 | 达成 | 卡片改 Dialogue 文本、Choice 选项、End EndingId 与 Inspector 数据互相同步；改选项目标后 `Options[1].NextNodeId` 同步变化 |
| 6 | 资产关闭再打开数据不丢失 | 达成 | 保存后关闭窗口重新选中 `NG_Ruins_Guard.asset`，节点、连线、文本、位置均保持 |
| 7 | Undo / Redo 基本可用 | 达成 | 节点创建/删除、文本编辑、连线、选项增删均可 `Ctrl+Z` / `Ctrl+Y`，画布随资产数据重建 |
| 8 | 图结构校验正常 | 达成 | `Validate Graph` 对 `NG_Ruins_Guard.asset` 返回 0 错误 0 警告；校验器 12 例单测通过；点击问题可定位节点，切资产面板清空 |
| 9 | Runtime 无 UnityEditor 依赖 | 达成 | Runtime 目录对 `UnityEditor`、GraphView、`NarrativeNodeView` / `NarrativeGraphView` / `GraphSaveUtility` 引用 0 处 |
| 10 | P5 现有功能无回归 | 达成 | `TestPlayground` 的 `TestNPC`（`npc_ruins_guard`）触发对话，两个选项分支到 End 正常；Choice 态 ESC 取消正常；Console 无报错 |
| 11 | EditMode 测试无回归 | 达成 | Test Runner → EditMode → Run All：**367 / 367 通过**，0 失败 |
| 12 | 第六周复盘完成、`AGENTS.md` 当前阶段更新 | 达成 | 本文件 §九汇总/每日记录/验收核对已填写；`AGENTS.md` §7、§9、§12 已同步 P6 完成 |

### 第六周提交记录

| 日期 | 提交 | 说明 |
|---|---|---|
| 2026-12-21 | `c102a90` | docs: 新增第六周可视化叙事编辑器开发计划 |
| 2026-12-21 | `eac1c3c` / `c9990fd` | D36 GraphView API 预研探针 + 技术结论 |
| 2026-12-21 | `c13c132` | D37 创建叙事图编辑器窗口与画布 |
| 2026-12-21 | `d18bac1` / `3293d73` / `2e2f015` / `85b0911` | D38 节点视图基类、工厂、七种节点视图与端口 |
| 2026-12-21 | `65cbcdc` / `baee789` | D39 连线数据创建与删除同步 |
| 2026-12-22 | `a28884e` / `2987a4d` | D40 节点位置数据、删除清理与数据持久化 |
| 2026-12-22 | `7cbb14a` | D41 叙事图校验器与编辑器集成 |
| 2026-12-23 | `b2ee57c` | D42 补齐右键创建节点、节点属性编辑、Choice 默认选项，并修复校验面板/Undo 刷新/连线 Undo 标签；调整两份叙事图资产布局 |
| 2026-12-23 | 本次文档提交 | docs: 完成第六周可视化编辑器复盘（本文件 §九、`AGENTS.md` §7 / §9 / §12） |
