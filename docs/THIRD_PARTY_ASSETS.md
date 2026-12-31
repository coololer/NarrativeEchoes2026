# 第三方资产与授权台账

> 更新：2026-12-31。适用范围：本仓库内非项目自产的资源的来源、授权状态与使用边界。
> 逐文件映射与编辑记录见 `Assets/_Project/Art/Textures/DuskCourt_Sources.md`、`Assets/_Project/Audio/DuskCourt_Audio_Sources.md` 与 `Assets/_Project/Audio/Ambience/Sources.txt`。

## 1. 使用范围与决定

- 本项目为个人作品集 / 面试展示项目，**仅非商业用途**；不单独分发、销售或再授权第三方素材。
- 2026-12-29 决定采用**方案 A（核实授权后保留）**：保留现有美术与音频资源，逐项登记来源、授权依据与未确认之处，不擅自删除或替换。
- 教程来源：Unity 中文课堂「AI 游戏开发工作坊基座项目」教程《花间旅伴》（`huajianlvban-tutorial`），
  活动页：<https://learn.u3d.cn/tutorial/ai-workshop-2026/?tab=materials> 。
- 页面公开表述（2026-12-29 核对）：「全套项目素材（**免费授权商用**）」。页面**未提供**独立许可全文，
  未明确是否允许将素材原文件随公开仓库再分发、是否允许抽取改造后再分发，也未列出署名要求。
  教程工程内仅确认到字体 OFL 说明与 CMU 动捕说明（`CMU-Mocap-Credits.txt`）。

## 2. 资源清单

| 类别 | 位置 | 数量 / 体积 | 来源 | 授权状态 |
|---|---|---|---|---|
| 怪物模型 `.star3d`（`mon_*`） | `Assets/_Project/Art/Models/Characters/Guardians/` | 9 个 / 79.89 MB | 教程 `Assets/Starwhisper/Art/Models/monsters/` | 无独立授权文件；按方案 A 保留 |
| 神圣树 `prop_sacred_tree.star3d` | `Assets/_Project/Art/Models/Environment/DuskCourt/` | 1 个 / 9.91 MB | 教程 `Art/Models/` | 同上 |
| 地面陈设 `court_ground_props.star3d` | 同上 | 1 个 / 6.87 MB | 从教程 `world_map.star3d` 抽取 82 个网格 | 同上 |
| 拾取物零件 `court_pickups.star3d` | 同上 | 1 个 / 8.8 KB | 从教程 `world_map.star3d` 抽取 3 个节点 | 同上 |
| 角色肖像（8 张 PNG） | `Assets/_Project/Art/Textures/Portraits/DuskCourt/` | 8 个 / 1.24 MB | 教程 `Starwhisper/Generated/Portraits/` | 同上 |
| 植物图谱（2 PNG + 2 JSON） | `Assets/_Project/Art/Textures/Environment/DuskCourt/` | 4 个 / 2.47 MB | 教程 `Starwhisper/Art/Environment/` | 同上 |
| 草地贴图 `MeadowGround.png` | 同上 | 1 个 / 2.54 MB | 教程 `Art/Environment/` | 同上 |
| 主角模型与贴图 `Liyin.fbx`、`Liyin-Albedo.png` | `Assets/_Project/Art/Models/Characters/Liyin/` | 2 个；连同动捕共 5 个 / 7.59 MB | 教程 `Art/Models/LiyinRodin/` | 模型与贴图同上 |
| 动捕 `CMU-118-02.fbx`、`CMU-127-27.fbx`、`CMU-Mocap-Credits.txt` | 同上 `Mocap/` | 3 个 | CMU Motion Capture 数据库（经教程工程） | 允许用于商业产品，**禁止转售动作数据本身**；当前未切片绑定 |
| 储备角色模型 `tripo_bf89.fbx`、`tripo_ce3189.fbx` 及各自 `.fbm/`（材质 + `basecolor.jpg`） | `Assets/_Project/Art/Models/Characters/` | 2 个 FBX / 约 4.3 MB（另各 1 套 `.fbm`） | Tripo AI 生成（2026-12-30 归档，作为后续更换角色的储备，当前未被任何场景引用） | 项目自产（AI 生成）；贴图文件名含中文（`兔耳女孩3d模型_basecolor.jpg`、`3d模型儿童角色_basecolor.jpg`），正式启用前计划改为英文文件名 |
| 音乐（Flower Valley / Flower Duel / Petalguard Clash） | `Assets/_Project/Audio/Music/` | 3 个 / 3.28 MB | 教程 `Starwhisper/Audio/Music/` | 无独立授权文件；按方案 A 保留 |
| 战斗音效 | `Assets/_Project/Audio/SFX/Combat/` | 12 个 / 1.72 MB | 教程 `SFX/combat/` | 同上 |
| 界面音效 | `Assets/_Project/Audio/SFX/Ui/` | 5 个 / 0.13 MB | 教程 `SFX/ui/` | 同上 |
| 环境音（8 个 CC0） | `Assets/_Project/Audio/Ambience/` | 8 个 | OpenGameArt（Thimras / RandomMind / syncopika / isaiah658，逐条见 `Sources.txt`） | CC0 |
| 环境音（Crystal Chime 1–3） | 同上 | 3 个 | 源教程工程自制，记录见 `Sources.txt` | 自产记录留档 |
| 字体 `NotoSansSC-VF.ttf`、`NotoSansSC SDF.asset` | `Assets/_Project/Art/Fonts/` | 2 个 / 16.96 MB | Google Noto Sans SC（字体内嵌版权：Adobe，2014–2021，Reserved Font Name `Source`） | SIL OFL 1.1；OFL 全文见 `NotoSansSC-OFL.txt` |
| 图标 `Icons/DuskCourt/*.png`（5 个） | `Assets/_Project/Art/Textures/Icons/DuskCourt/` | 5 个 / 9.2 KB | 项目自产：`Editor/Presentation/DuskCourtIconFactory.cs` 程序绘制（96×96） | 随项目代码 |

项目自产内容包括：全部 `Assets/_Project/Scripts/` 代码、`Data/` 数据资产、`NG_*.asset` 叙事图、UI 预制体、材质、TMP SDF 资产生成物及文档，以及 2026-12-30 归档的 Tripo AI 生成角色储备模型（见上表）。Unity 自带与 TextMeshPro 自带资源（如 `LiberationSans - OFL.txt`、`EmojiOne Attribution.txt`）按其原始许可使用。

## 3. 已完成的核对与补全（2026-12-29）

- **字体**：解析 `NotoSansSC-VF.ttf` 的 `name` 表确认内嵌版权与 OFL 1.1 声明；新增 `Assets/_Project/Art/Fonts/NotoSansSC-OFL.txt`（含版权行与 OFL 1.1 全文）。
- **图标**：确认 5 个 DuskCourt 图标均由 `DuskCourtIconFactory` 程序绘制，非外部素材。
- **环境音**：`Ambience/Sources.txt` 已逐条记录 8 个 CC0 素材的作者、名称与链接；Crystal Chime 1–3 记为源教程工程自制。
- **教程来源美术 / 音频**：各来源说明文档已补统一的授权状态与使用范围说明，并移除本机盘符路径。

## 4. 公开仓库注意事项

- 根目录 `LICENSE`（MIT）只覆盖本项目代码与文档，**不覆盖**本台账列出的第三方资源；素材版权归各自作者所有，随仓库保留不构成对这些素材的再授权。
- 按方案 A 保留的教程来源素材已随 Git 历史公开（含 `ec665ac`、`646f904`、`7b5ff03`、`2a0741d`、`58d8247` 等提交）。如版权方或活动主办方要求停止再分发，应转为方案 C：移除当前文件并用 `git filter-repo` 重写历史后强推。
- 本仓库不提供素材下载包，也不把第三方素材作为独立资源对外分发。

## 5. 触发重新评估的条件

出现以下任一情况时，先回到本节重新核对，再继续使用：

1. **商业发行或收费分发**：须取得 Unity 中文课堂 / 工作坊主办方的书面许可，明确：是否允许将素材原文件再分发；是否允许抽取、修改、重新烘焙（本工程已做 `court_ground_props` / `court_pickups` 抽取与动画重烘焙）；署名要求。未取得前按方案 B（替换为 CC0 / 自制素材）或方案 C（剥离并仅保留代码与 Demo 视频）处理。
2. **对外再分发素材原文件**（例如把 Art / Audio 目录打包发布）：同上，且不得转售 CMU 动作数据。
3. **官方页面表述或条款变更**：以最新页面与书面回复为准，更新本台账与来源文档。
