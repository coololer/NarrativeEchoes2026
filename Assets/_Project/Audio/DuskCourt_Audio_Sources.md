# 暮色回声庭音频来源

本目录音频取自本机教程工程
`F:\TuanjieCowork2026PublicProject\花间旅伴\huajianlvban-tutorial`
的 `Assets/Starwhisper/Audio/`，仅作为《叙事回响》内部原型阶段的风格验证资源。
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

## 发布前核对

- 环境音 11 个：8 个 CC0（Meadow Canopy / Open Valley Wind / Starfall Cascade 为 Thimras，
  Mirror Lake Shore 为 RandomMind，Woodland Insects 为 syncopika，Canopy Call 1–3 为 isaiah658；
  逐条来源见 `Ambience/Sources.txt`）+ 3 个自制（Crystal Chime 1–3 为源工程制作）。
- 音乐 3 首与战斗/界面音效 17 个：源工程内未找到覆盖它们的独立授权文件，
  内部原型可使用；公开发行或再分发前需先确认授权与署名条件。

## 2026-12-28 B6 核对记录

本轮只核对仓库内文件，未回到源教程工程复查。

- 已确认：`Ambience/Sources.txt` 逐条标明 8 个 CC0 素材的作者、名称与 OpenGameArt 链接；
  Crystal Chime 1–3 为自制（已修正此前「环境音 11 个均为 CC0」的记录错误）。
- 已确认：音乐 3 首、战斗/界面音效 17 个与 `Ambience/` 11 个文件在本目录齐备。
- 未决：音乐 3 首与战斗/界面音效 17 个在仓库内无独立授权文件，公开发行前须确认授权与署名。
- 未决：自制 Crystal Chime 1–3 无制作记录文件，需补制作者与生成方式留档。
