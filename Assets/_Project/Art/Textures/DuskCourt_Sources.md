# 暮色回声庭资源来源

本目录中的角色肖像与植物图谱取自外部教程工程《花间旅伴》（`huajianlvban-tutorial`），
作为《叙事回响》个人作品集展示项目（非商业用途）的风格验证资源保留。
授权核查与使用边界见 `docs/THIRD_PARTY_ASSETS.md`。

## 角色肖像

来源目录：`Assets/Starwhisper/Generated/Portraits/`

- `mon_mossling.png` → `Portraits/DuskCourt/Yan.png`
- `mon_emberkit.png` → `Portraits/DuskCourt/Zhuo.png`
- `mon_dewfin.png` → `Portraits/DuskCourt/Lan.png`
- `mon_vespera_baby.png` → `Portraits/DuskCourt/Ya.png`
- `mon_vespera.png` → `Portraits/DuskCourt/PlainGuard.png`
- `mon_lumina_baby.png` → `Portraits/DuskCourt/GuardianBud.png`
- `mon_lumina.png` → `Portraits/DuskCourt/GuardianWarden.png`
- `mon_lumina_ult.png` → `Portraits/DuskCourt/GuardianCore.png`

## 植物图谱

来源目录：`Assets/Starwhisper/Art/Environment/`

- `MeadowBotany.png` 与 `MeadowBotanyRects.json`
- `SakuraCanopy.png` 与 `SakuraCanopyRects.json`

## 授权核查（2026-12-29 更新）

教程工程内只确认到字体 OFL 与动作捕捉来源说明，未发现覆盖全部生成肖像和植物图谱的独立授权文件。
活动页说明为「全套项目素材（免费授权商用）」。本项目按方案 A 保留这些资源用于个人非商业作品集展示；
若将来商业发行或再次对外分发素材原文件，须先确认再分发与署名条件。完整台账见 `docs/THIRD_PARTY_ASSETS.md`。

## 2026-12-28 B6 核对记录

本轮只核对仓库内文件，未回到源教程工程复查。

- 已确认：`Portraits/DuskCourt/` 8 张肖像齐备，映射与上表一致。
- 已确认：`Environment/DuskCourt/` 植物图谱 2 张及其切图坐标文件齐备。
- 已确认：TMP 自带 `LiberationSans - OFL.txt` 与 `EmojiOne Attribution.txt` 在仓库内。
- 已处理（2026-12-29）：`Art/Fonts/NotoSansSC-VF.ttf` 内嵌版权为 Adobe「Noto Sans SC 2.04」并按
  SIL OFL 1.1 授权，仓库已补 `Art/Fonts/NotoSansSC-OFL.txt`；`NotoSansSC SDF.asset` 由该字体生成。
- 已决策（2026-12-29）：8 张肖像与 2 张植物图谱按方案 A 保留用于个人非商业作品集展示，
  商业发行或再分发原文件前须重新确认授权（见 `docs/THIRD_PARTY_ASSETS.md`）。
- 已确认（2026-12-29）：`Icons/DuskCourt/` 5 个图标（AncientKey / EncryptedLog / HealthPotion / ManaPotion / Default）
  由 `Editor/Presentation/DuskCourtIconFactory.cs` 程序绘制生成（96×96 透明 PNG），属项目自产。

## 2026-12-28 主角模型试穿素材

主角试穿使用的 Liyin 原始素材同样来自外部教程工程，只拷贝原始文件，
未拷贝教程工程生成的 `.meta`、控制器、预制体与其他派生资产：

- `Art/Models/Characters/Liyin/Liyin.fbx`
- `Art/Models/Characters/Liyin/Liyin-Albedo.png`
- `Art/Models/Characters/Liyin/Mocap/CMU-118-02.fbx`
- `Art/Models/Characters/Liyin/Mocap/CMU-127-27.fbx`
- `Art/Models/Characters/Liyin/Mocap/CMU-Mocap-Credits.txt`

教程来源目录：`Assets/Starwhisper/Art/Models/LiyinRodin/`。

本工程内由 `Assets/_Project/Scripts/Editor/Presentation/LiyinRigBaker.cs`
重新导入并生成 `Generated/LiyinRodin.controller`、`LiyinMatte.mat` 与
`Prefabs/Characters/LiyinRodin.prefab`。

授权提示：`CMU-Mocap-Credits.txt` 说明 CMU 动捕数据可用于商业项目，
但不得转售动作数据本身；教程工程内未找到 Liyin 模型与贴图的授权文件。
授权状态：按方案 A 保留用于个人非商业作品集展示，商业发行或再分发前须重新确认（见 `docs/THIRD_PARTY_ASSETS.md`）；CMU 动捕数据不得单独转售。
当前仅绑定 Idle / Walk / Run（Throw 保留待用）；两个动捕 FBX 已随附拷贝，
尚未在导入管线中切片绑定。

## 2026-12-28 四守护者模型试穿素材

四名守护者试穿使用的怪物原始模型同样来自外部教程工程，只拷贝原始 `.star3d` 文件，
未拷贝教程工程生成的 `.meta`、材质、预制体、控制器等派生资产：

- `Art/Models/Characters/Guardians/mon_mossling.star3d` → NPC_Yan
- `Art/Models/Characters/Guardians/mon_emberkit.star3d` → NPC_Zhuo
- `Art/Models/Characters/Guardians/mon_dewfin.star3d` → NPC_Lan
- `Art/Models/Characters/Guardians/mon_vespera_baby.star3d` → NPC_Ya

教程来源目录：`Assets/Starwhisper/Art/Models/monsters/`。

`.star3d` 为 glTF 2.0 二进制模型，在本工程内由
`Assets/_Project/Scripts/Editor/Presentation/StarModelImporter.cs` 导入为 URP/Lit 材质与网格；
骨架、权重、九段动画（Idle / Walk / Run / Attack / Cast / Hit / Faint / Celebrate / Throw）与预制体由
`GuardianRigBaker.cs`（基于 `CreatureRigAuthor` 系列脚本）在 `Generated/` 与
`Prefabs/Characters/Guardians/` 下重新烘焙生成。
未引入教程自定义着色器 `Starwhisper/Illustrated Surface`。

授权提示：教程工程内未找到四个怪物模型的独立授权文件，
授权状态：按方案 A 保留用于个人非商业作品集展示，商业发行或再分发前须重新确认（见 `docs/THIRD_PARTY_ASSETS.md`）。

## 2026-12-28 其余 NPC 与敌人模型试穿素材

其余 NPC 与敌人同样复用教程工程的怪物原始模型，仍只拷贝原始 `.star3d` 文件，
派生资产由本工程烘焙生成：

- `Art/Models/Characters/Guardians/mon_vespera.star3d` → NPC_Plain
- `Art/Models/Characters/Guardians/mon_vespera_ult.star3d` → NPC_Gatekeeper（原 TestNPC）
- `Art/Models/Characters/Guardians/mon_lumina_baby.star3d` → ManualTest_Enemy
- `Art/Models/Characters/Guardians/mon_lumina.star3d` → Enemy_Slime (1)
- `Art/Models/Characters/Guardians/mon_lumina_ult.star3d` → Enemy_Slime (2)

教程来源目录：`Assets/Starwhisper/Art/Models/monsters/`。
五只模型与四守护者共用同一套导入与烘焙管线（`GuardianRigBaker.cs`），
动画、预制体与 `CreatureRigVisual` 待机相位在本工程内重新生成。

授权提示：教程工程内未找到这些怪物模型的独立授权文件，
授权状态：按方案 A 保留用于个人非商业作品集展示，商业发行或再分发前须重新确认（见 `docs/THIRD_PARTY_ASSETS.md`）。

## 2026-12-28 场景树木与植被试穿素材

场景中的花草与树木仍以教程工程为来源，分两部分处理：

- 神圣树：拷贝 `prop_sacred_tree.star3d`（教程 `Assets/Starwhisper/Art/Models/`）到
  `Art/Models/Environment/DuskCourt/`，由 `StarModelImporter` 导入为 URP/Lit 网格，
  再由 `DuskCourtPropBaker.cs` 按教程 `map_data.json` 记录的 11.2 米原始高度归一化，
  生成 `Prefabs/Environment/DuskCourt/prop_sacred_tree.prefab`；场景中再缩放 0.68 至约 7.62 米。
- 地面花丛与空中花冠：教程工程没有独立 3D 花草模型，而是用 `MeadowBotany.png` /
  `SakuraCanopy.png` 两张图谱配合 `ValleyBotanyAuthor` 生成交叉面片网格，并配套自定义着色器
  `Starwhisper/Valley Botany`。本工程未拷贝教程的 Generated 网格与自定义着色器，改由
  `DuskCourtFoliageAuthor.cs` 用同样两张图谱与切图坐标在本工程内重新生成
  `Generated/CourtBotany.asset` 与 `Generated/CourtCanopy.asset`，并新建 URP/Lit 透明裁剪双面材质
  `CourtBotanyCutout.mat`（Cutoff 0.34）与 `CourtCanopyCutout.mat`（Cutoff 0.39）。
  两张图谱的导入设置同步改为 Mipmap + Preserve Coverage + Aniso 8 + CompressedHQ。

授权提示：教程工程内未找到 `prop_sacred_tree` 与两张植物图谱的独立授权文件，
授权状态：按方案 A 保留用于个人非商业作品集展示，商业发行或再分发前须重新确认（见 `docs/THIRD_PARTY_ASSETS.md`）。

## 2026-12-28 地面场景试穿素材

地面同样复用教程工程素材，只拷贝原始贴图与抽取原始模型网格，派生资产在本工程内生成：

- 草地贴图：拷贝 `Assets/Starwhisper/Art/Environment/MeadowGround.png` 到
  `Art/Textures/Environment/DuskCourt/MeadowGround.png`（1024×1024）。
  `DuskCourtAssetFactory.cs` 将其配置为 Default 纹理（Repeat、Mipmap、Bilinear、Aniso 8、CompressedHQ），
  并把 `CourtGround.mat` 改为 URP/Lit 贴图材质：`_BaseMap = MeadowGround`、平铺 10×10
  （世界约每 3 米重复一次）、`_BaseColor = (0.58, 0.64, 0.56)` 暮色冷调、`_Smoothness = 0.08`；
  场景的 `Ground` 与 `Ground (1)` 共用该材质。
- 地面陈设：教程 `world_map.star3d`（73.82 MB，含整张 120 米地形与 371 个节点）未整包拷贝，
  只在 Editor 中抽取 `Flagstone_*` 63 个、`Boulder_*` 18 个、`MushroomCluster_0` 1 个节点
  及其网格、材质与内嵌贴图，生成轻量的 `Art/Models/Environment/DuskCourt/court_ground_props.star3d`
  （约 7.2 MB，82 个网格节点），由 `StarModelImporter` 导入为 URP/Lit 材质
  （FlagstoneLilac / FlagstoneCream / AmberRock / PastelRock，蘑菇为带 2048 贴图的 `model.007`）。
- 教程的 `StarwhisperTerrainMesh`（14641 顶点、120×120 米起伏地形、顶点色）与自定义地形着色器
  `Starwhisper/Valley Ground` 未引入，以免破坏庭院平地布局与 `CharacterController`；
  `RidgeLimestone.png` 以及 `StarLamp` / `Tree_Sakura` / `Tree_Magic` 等场景物件本轮未使用。
- `DuskCourtEnvironmentBuilder.cs` 新增 `BuildGroundDressing`：用抽取的网格摆放 20 块中央踏石
  （`FlagstonePath`，z 2.5→34.8 蜿蜒通向圣树的小径）、12 块两侧巨石（`CourtBoulders`，底部约 20% 埋地）
  与 8 簇蘑菇（`FairyMushrooms`）；全部无碰撞体，不参与结局着色。
  同时把场景原有 `Ground (1)` 从 z = 28.56 移到 z = 30，使两块 30×30 地面在 z = 15 首尾相接，
  消除原 1.44 米重叠带铺贴图后的闪面。

授权提示：教程工程内未找到 `MeadowGround.png` 与 `world_map.star3d` 的独立授权文件，
授权状态：按方案 A 保留用于个人非商业作品集展示，商业发行或再分发前须重新确认（见 `docs/THIRD_PARTY_ASSETS.md`）。

## 2026-12-28 拾取物试穿素材

教程工程中没有现成的药水瓶、钥匙或日志模型（Generated/ 里的 JournalBody / JournalTitle 是
TextMeshPro 字体材质，不是书本网格），拾取物改用教程发光小道具的零件在本工程内拼装：

- 零件抽取：从教程 `world_map.star3d` 中只抽取 3 个节点——`ShrineOrb_0`（金球，StarGold）、
  `Crystal_0_0`（紫晶，CrystalAmethyst）、`Crystal_1_0`（水蓝晶，CrystalAqua），
  生成 `Art/Models/Environment/DuskCourt/court_pickups.star3d`（8,988 字节，3 节点 / 3 材质，均无贴图）。
  抽取时丢弃节点原位移，只保留网格、法线与双面材质；材质由 `StarModelImporter` 导入为 URP/Lit。
- 新增材质（`DuskCourtAssetFactory.cs`）：新增 `CreateGlowMaterial`（URP/Lit + `_EmissionColor` +
  `_EMISSION` 关键字），生成 `CourtPotionCoral`（基色 0.74/0.26/0.26，自发光 0.62/0.19/0.19）、
  `CourtPotionAzure`（基色 0.24/0.50/0.80，自发光 0.16/0.38/0.74）、
  `CourtLogCover`（0.13/0.17/0.30）、`CourtLogPages`（0.86/0.82/0.70）。
- `DuskCourtPickupBuilder.cs`（新增，挂在 `DuskCourtSceneBuilder.Build()` 的叙事构建之后）：
  - 原有 7 个拾取物（4 把古旧钥匙、2 瓶药水、1 份加密日志）保留根对象的 Transform、
    `BoxCollider(1,1,1, trigger)`、`Interactable` 层与 `ItemPickup` 配置，移除旧 Cube 的
    `MeshFilter` / `MeshRenderer`，改由 `Visual` 子物体承载造型（Visual 与根对象重合，
    本地 y = -0.5 为地面）。7 个物品的物品数据与位置均未改动。
  - 新增 5 个拾取物，挂在 `DuskCourtPickups` 根下、`amount = 1`、绑定场景 `InventoryManager`：
    `Pickup_HealthPotion_01` (-7.45, 17.45)、`Pickup_ManaPotion_01` (7.35, 23.8)、
    `Pickup_HealthPotion_02` (-2.9, 27.3)、`Pickup_ManaPotion_02` (2.5, 29.8)、
    `Pickup_AncientKey_01` (-3.3, 33.7)，场景拾取物合计 12 个。
    没有新增第二份加密日志（`EncryptedLog` 的 `maxStack = 1`，已有 1 份时再捡会因堆叠已满捡不走），
    也没有新增任何 `ItemData` 资产（任务与结局仍按 AncientKey ×3 判定）。
  - 拼装造型：药水 = 金球作发光药液 + 圆柱金颈/瓶口 + 水晶塞（生命药水用珊瑚液配水蓝晶塞，
    魔力药水用天蓝液配紫晶塞，与背包图标配色一致）；古旧钥匙 = 圆柱金柄 + 球头 + 两个方齿 +
    金球弓 + 水蓝晶宝石；加密日志 = 深蓝封面/书脊 + 浅色书页 + 两条金色束带 + 四角金钉 +
    珊瑚发光封蜡。每件物品按坐标取固定偏航角，避免重复摆放完全同向。
  - `DuskCourtEnvironmentBuilder.RecolorGameplayObjects` 不再给旧拾取物方块赋材质，
    并在场景中 `Wall` 已不存在时跳过墙体处理（磁盘场景中该对象已被移除）。
- 验证：编译 0 错 0 警；重建后 12 个拾取物均在 Interactable 层、触发器尺寸 1×1×1，
  Play Mode 核对药水/钥匙/日志的世界高度（底部贴地约 0）与材质；调用 `Pickup_HealthPotion_01`、
  `TestItemEncryptedLog`、`TestItemKey` 的 `Interact()` 后对应背包计数 +1 且对象销毁，
  `TestItemHealthPotion`（amount = 2）一次 +2 且提示为「拾取「生命药水」×2」。

授权提示：教程工程内未找到 `world_map.star3d` 中这些零件与材质的独立授权文件，
授权状态：按方案 A 保留用于个人非商业作品集展示，商业发行或再分发前须重新确认（见 `docs/THIRD_PARTY_ASSETS.md`）。

## 2026-12-28 主角贴地与第三人称相机（复用教程视角）

- 悬空根因：玩家用 `CharacterController`，胶囊底与地面之间有 `skinWidth`（0.08）的间隙，
  待机动画又把脚尖再抬高约 0.019，`LiyinVisual` 最低点在 Play 中实测为 y = 0.061。
- 贴地修正：`DuskCourtActorBuilder.BuildPlayer` 把 `LiyinVisual.localPosition.y` 由 -1 改为
  -1.061；重建后 Play 实测视觉件最低点 y = 0.001（双脚踩在地面上），胶囊中心仍为 1.080、
  `isGrounded = true`。
- 注视点：`CameraTarget` 由 (0, 0.37, 0.51) 改为 (0, 0.21, 0)，对应模型身高（1.72）的 75%
  （世界 y = 1.29），与教程 `pivot = actor.position + up * (Height * 0.75)` 一致。
- 相机（`Runtime/Character/CameraFollow.cs` 重写，参数与算法移植自教程 `ValleyThirdPerson`）：
  - 距离 4.8（滚轮 2.65–8.4，每格 ×0.88）、俯仰默认 17°（右键上下拖动 -10°–65°）、
    左右拖动灵敏度 2.35°/px（沿用旧输入轴 0.1 的换算，改用 Input System 的 `Mouse.current`）；
  - 注视点水平直接跟随、高度 SmoothDamp 0.11s，镜头朝向 `1 - exp(-28dt)` 收敛，缩放 0.15s；
  - 后摆路径 SphereCast（半径 0.22，Default 层）+ 球体检测 6 次二分回退，碰撞余量 0.10、
    最小 0.33，只缩短不延长；检测会跳过跟随目标（玩家根）自身的碰撞体，避免撞到玩家胶囊；
  - 视野 49°（教程场景相机），首帧与重新启用时 snap 到目标位姿；
  - 对话（`DialogueOpened/Closed/Aborted`）与功能窗口（`UIWindowStateChangedEvent`）期间只跟随，
    不响应旋转与缩放。
- `DuskCourtStageBuilder.ConfigureFollowCamera` 在重建时写入 `_target`、`_collisionMask = 1`、
  `_fieldOfView = 49`，并把场景相机摆到教程同款初始位姿 (0, 2.613, -4.591)、俯仰 17°。
- 验证（Play Mode，Unity 6000.3.28f1）：初始相机 (0, 2.693, -4.590)、Euler (17, 0, 0)、FOV 49、
  距注视点 4.8；`_targetYaw = 90` 时方位角与 17° 俯仰吻合；俯仰 65° 时竖直分量 2.402；
  滚轮一格 4.8 → 4.224；`ClearDistance` 朝地 0.97、朝后 10；真实鼠标右键拖动 100px → yaw +23.5°；
  按住 W（相机朝 +X）水平移动 3.525m 且 `isGrounded` 保持 true。
- 说明：教程里旋转还支持右键单击切换光标锁定，本工程 UI 频繁用鼠标点击，只保留按住右键拖动。

## 2026-12-29 授权决定（方案 A）

- 本项目定位为个人作品集 / 面试展示，非商业用途；教程来源素材按方案 A 保留，来源、授权状态与
  未确认事项统一登记在 `docs/THIRD_PARTY_ASSETS.md`。
- 教程工程与活动页（<https://learn.u3d.cn/tutorial/ai-workshop-2026/?tab=materials>）说明为
  「全套项目素材（免费授权商用）」，但未提供独立许可全文，未明确原文件再分发、抽取改造与署名条件。
- 因此：不把美术 / 音频原文件作为独立素材包对外分发；转为商业发行或对外再分发原文件前，须重新确认授权
  或按方案 B / C 替换、剥离。