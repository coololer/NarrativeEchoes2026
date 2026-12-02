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

## 当前进度

**P1 核心框架 + 角色**（第一周 Day 1–7）

- [x] 工程建立（URP 模板、Input System 已切换为 New）
- [x] 目录结构（17 个基础目录）
- [x] 沙盒场景 `TestPlayground`（Ground / Wall / Player / Camera / Light）
- [ ] TMP Essential Resources 导入
- [ ] Git 首次提交
- [ ] 构建链路验证（`File → Build Profiles`）
- [ ] Day 2–7：移动 → 相机 → 交互 → 事件 → UI → 整合

## 已知限制

- 敌人模型暂无动画资源：`F:\dncopy\DNMODEL` 中的 OBJ 为静态网格（无骨骼、无关键帧），只能作场景装饰；`DN怪3.max` 是否含动画需用 3ds Max / Blender 打开确认
- 叙事编辑器依赖 `UnityEditor.Experimental.GraphView`，Unity 6 下存在 API 签名变动，P6 需先做预研
- 无网络时 LLM 对话走本地预设降级（P8 实现）
- 美术使用免费资源或几何体占位，重点在系统实现

## 工程约定

- 提交信息格式 `type: 中文描述`（feat / fix / docs / refactor / chore / test）
- `Library/`、`Temp/`、`Logs/` 不入库；所有 `.meta` 必须入库
- 运行时脚本禁止引用编辑器命名空间；编辑器代码只放 `Scripts/Editor/`
