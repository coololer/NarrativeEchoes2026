# 后续迁移 Git LFS 操作说明

> 状态：**仅说明文档，尚未启用 Git LFS**。本轮只在 `.gitattributes` 中为大体积/二进制扩展名补齐 `binary` 标记（不转行尾、不做文本 diff/merge），**没有**改写提交历史，也没有执行 `git lfs install / track / migrate`。

## 1. 当前仓库体积与目标文件

- 受 Git 跟踪文件约 1,200 个，工作区合计约 **168 MB**；其中大于 200 KB 的文件 62 个，合计约 **153 MB**。
- 主要大文件分布在：
  - `Assets/_Project/Art/Models/**/*.star3d`：12 个 glTF 二进制模型，单个约 6.9–10.8 MB，合计约 104 MB（最大头）。
  - `Assets/_Project/Art/Fonts/NotoSansSC-VF.ttf`：约 17 MB（另有 4 MB 的 `NotoSansSC SDF.asset` 文本资产）。
  - `Assets/_Project/Art/Models/Characters/Liyin/**/*.fbx`：共 3 个，其中 `Liyin.fbx` 约 3.9 MB。
  - `Assets/_Project/Art/Textures/**/*.png`：18 个，最大约 2.9 MB。
  - `Assets/_Project/Audio/**/*.{ogg,wav,mp3}`：共 31 个，多为 0.1–1.3 MB。
- 当前最大单文件约 17 MB，尚未触及 GitHub 单文件 100 MB 硬限制，所以**可以暂不迁移 LFS**；但 `.star3d` 与字体会让后续每次改写历史、克隆与 CI 拉取的成本持续变高。

## 2. 迁移前需要确认的事

1. **GitHub LFS 配额**：GitHub 免费账号有 LFS 存储与月度流量配额，超出需购买流量包；迁移后每次克隆/拉取都会消耗流量。仅把 `.star3d`（约 104 MB）与 `*.ttf`（约 17 MB）纳入 LFS 可先覆盖绝大部分体积；若配额足够，可把 `*.fbx`、`*.png`、音频一并纳入。
2. **历史会重写**：`git lfs migrate import` 会改写历史中的文件内容与 commit SHA。所有协作分支必须基于新历史重新克隆或 rebase，不能 `git pull --rebase` 旧历史。
3. **备份**：先给本地仓库与远端打镜像备份（`git clone --mirror`），并通知所有协作者冻结推送。
4. **Unity 侧无感**：LFS 由 Git 管理，Unity 仍按普通文件导入；`.meta` 始终保持普通文本（不要进 LFS）。

## 3. 推荐迁移步骤（未来需要时执行）

以下命令请在**全新的镜像克隆**中执行，避免影响当前工作区未提交改动：

```bash
# 0) 安装 Git LFS（每台机器一次）
git lfs install

# 1) 镜像克隆（自带全部历史）
git clone --mirror https://github.com/coololer/NarrativeEchoes2026.git NarrativeEchoes2026-lfs.git
cd NarrativeEchoes2026-lfs

# 2) 只把真正的大文件纳入 LFS（先用范围最小的组合试跑）
#    可选：*.star3d,*.ttf,*.fbx,*.png,*.ogg,*.wav,*.mp3（按配额取舍）
git lfs migrate import --everything \
  --include="*.star3d,*.ttf,*.fbx"

# 3) 校验：历史中的大文件是否已转为 LFS 指针
git lfs ls-files | head -20
git count-objects -vH

# 4) 推送重写后的全部分支与标签
git push origin --force --all
git push origin --force --tags

# 5) 重新克隆一份验证
cd ..
git clone https://github.com/coololer/NarrativeEchoes2026.git verify-clone
cd verify-clone
git lfs ls-files | wc -l
```

说明：
- `git lfs migrate import` 会自动在 `.gitattributes` 中写入 `filter=lfs diff=lfs merge=lfs -text` 规则，并**替换**当前 `binary` 标记；请提交迁移后的 `.gitattributes`。
- 如果只想对新文件启用 LFS、不改历史：执行 `git lfs track "*.star3d"` 等并提交 `.gitattributes`；但历史中已有的 100+ MB 二进制不会从旧提交中消失，仓库 `.git` 体积也不会下降。
- 迁移后所有协作者应重新克隆（不要复用旧克隆），旧 PR / 分支需要重新 rebase 到新 `main`。

## 4. 迁移后的 CI 与文档同步

- GitHub Actions 的 `actions/checkout@v4` 需加：
  ```yaml
  with:
    lfs: true
  ```
  当前 CI 只做文本静态检查，不含二进制文件体积；迁移 LFS 后不改这一行为也不会让检查失败，但若以后增加 Unity 构建任务必须开启 `lfs: true`，否则 `Assets` 下拿到的是指针文本。
- 检查 `.gitignore` 不要忽略 `.gitattributes`；确认 `llm_config.json` 等本地配置仍被忽略，不会因 LFS 规则误入库。
- 更新 README「仓库体积 / 克隆说明」，提醒首次克隆需要安装 `git-lfs`。

## 5. 风险与回滚

- 迁移前保留 `--mirror` 备份；若推送后发现配额或钩子问题，可用备份镜像强制回推旧历史（同样需要通知协作者重新克隆）。
- 若只是不想消耗 LFS 流量：不要执行迁移，保持当前 `.gitattributes` 的 `binary` 标记即可，它已能避免 diff 污染与行尾转换。
- 不建议把 `Library/`、构建产物或 `*.unitypackage` 纳入仓库后靠 LFS 补救；这些仍应通过 `.gitignore` 排除。
