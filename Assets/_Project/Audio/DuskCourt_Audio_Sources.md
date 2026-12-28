# 暮色回声庭音频来源

本目录音频取自外部教程工程《花间旅伴》（`huajianlvban-tutorial`）的
`Assets/Starwhisper/Audio/`，作为《叙事回响》个人作品集展示项目（非商业用途）的风格验证资源保留。
授权核查与使用边界见 `docs/THIRD_PARTY_ASSETS.md`。
源工程 `.meta` 使用 Tuanjie 私有格式，未随资源复制，由 Unity 6.3 重新生成。

## 目录映射

- `Music/` ← `Music/`（3 首：Flower Valley / Flower Duel / Petalguard Clash）
- `Ambience/` ← `Ambience/`（11 个音频 + `Sources.txt` 原样保留）
- `SFX/Combat/` ← `SFX/combat/`（12 个）
- `SFX/Ui/` ← `SFX/ui/`（5 个）

## 当前接入（B1 · `DuskCourtAudioBuilder`）

- 探索音乐：`Flower Valley.ogg`
- 战斗音乐：`Petalguard Clash.ogg`
- 环境音：`Meadow Canopy.ogg`
- 界面：`window_open.mp3`（打开）/ `Petal Button Back.wav`（关闭）
- 拾取：`Petal Button Confirm.wav`
- 战斗：`flag_wave.mp3`（开战）/ `holy_short.mp3`（胜利）/ `rock_shatter.mp3`（失败）
- 其余音频已入库暂未接入，留给后续批次。

## 导入设置

- 音乐与长环境音（≥10 秒）：`CompressedInMemory` + Vorbis
- 短音效与短环境音：`DecompressOnLoad` + Vorbis

## 授权核查（2026-12-29 更新）

- 环境音 11 个：8 个 CC0（Meadow Canopy / Open Valley Wind / Starfall Cascade 为 Thimras，
  Mirror Lake Shore 为 RandomMind，Woodland Insects 为 syncopika，Canopy Call 1–3 为 isaiah658；
  逐条来源见 `Ambience/Sources.txt`）+ 3 个自制（Crystal Chime 1–3 为源工程制作）。
- 音乐 3 首与战斗/界面音效 17 个：源工程内未找到覆盖它们的独立授权文件，
  活动页说明为「全套项目素材（免费授权商用）」。本项目按方案 A 保留这些资源用于个人非商业作品集展示；
  若将来商业发行或对外再分发原文件，须先确认授权与署名条件。完整台账见 `docs/THIRD_PARTY_ASSETS.md`。

## 2026-12-28 B6 核对记录

本轮只核对仓库内文件，未回到源教程工程复查。

- 已确认：`Ambience/Sources.txt` 逐条标明 8 个 CC0 素材的作者、名称与 OpenGameArt 链接；
  Crystal Chime 1–3 为自制（已修正此前「环境音 11 个均为 CC0」的记录错误）。
- 已确认：音乐 3 首、战斗/界面音效 17 个与 `Ambience/` 11 个文件在本目录齐备。
- 已决策（2026-12-29）：音乐 3 首与战斗/界面音效 17 个按方案 A 保留用于个人非商业作品集展示，
  商业发行或再分发前须重新确认授权与署名（见 `docs/THIRD_PARTY_ASSETS.md`）。
- 已核对（2026-12-29）：Crystal Chime 1–3 记为源教程工程自制，记录保留在 `Ambience/Sources.txt`。

## 2026-12-29 授权决定（方案 A）

- 本项目定位为个人作品集 / 面试展示，非商业用途；教程来源音频按方案 A 保留，统一登记在
  `docs/THIRD_PARTY_ASSETS.md`。
- 8 个 CC0 环境音按其 CC0 条款使用；其余教程来源音频在商业发行或对外再分发原文件前须重新确认授权，
  必要时替换为 CC0 / 自制音频。