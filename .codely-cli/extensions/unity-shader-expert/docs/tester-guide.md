# unity-shader-expert 测试者指南

> 模型 `codely-shader-expert` 已上线，扩展已启用模型固定配置。端点与凭据由 Codely OAuth 提供，测试者使用自己的 Codely 账号，无需配置模型。

本指南面向内部测试者，说明如何安装 `unity-shader-expert` 扩展，并通过主 agent 委派 `shader_expert` 完成一次 Unity/Tuanjie 着色器任务。

约定：`<...>` 为占位符，替换为你自己的值。

## 1. 适用范围

- 适用：ShaderLab / HLSL 的实现、移植（如 Shadertoy 到 Unity）、修复、审查、优化。
- 不适用：Compute Shader、Shader Graph、SubGraph。这类任务 subagent 会在报告的 Handoff 中说明无法处理。

## 2. 快速开始

1. 确认前置条件（见第 3 节）：Codely 版本、Tuanjie/Unity 编辑器、GitLab 访问。
2. 在测试项目目录中安装扩展：`codely extensions install https://gitlab-u3d.internal.unity.cn/ai-hub/shader/shader_subagent.git --scope workspace`
3. 先启动编辑器并打开测试项目，等待编译完成。
4. 在同一项目目录启动 `codely`，执行 `codely agents list` 或会话内 `/agents list` 确认 `shader_expert` 已加载。
5. 向主 agent 提交任务，要求委派给 `shader_expert`（提示词模板见第 6 节）。

## 3. 前置条件

| 项目 | 要求 | 检查方法 |
| --- | --- | --- |
| Codely CLI | `1.0.0-nightly.69` 或更新版本 | `codely --version` |
| 编辑器 | Tuanjie / Unity，版本与测试项目一致（0007 为 `2022.3.62t6`） | 能打开项目且无编译错误 |
| GitLab 访问 | 能访问内部 GitLab | `git ls-remote https://gitlab-u3d.internal.unity.cn/ai-hub/shader/shader_subagent.git` 能列出 refs |
| 测试项目 | 使用副本，不要在真实项目上试用 | 复制到独立目录 |

### Codely Bridge 说明

Codely 通过 Unity Bridge 连接编辑器。如果 Codely 在启动时升级了 Bridge，本次会话不会连接 Unity，表现为**没有 Unity 相关工具**。处理方法：

- 重载编辑器后，在 Codely 中执行 `/upm refresh`；或
- 重新启动 Codely。

使用顺序：**先启动编辑器，再启动 Codely**。先启动 Codely 会导致 Unity 未被连接。

## 4. 安装、确认、更新与卸载

以下命令都在测试项目目录中执行，并使用 `--scope workspace`，扩展只作用于当前项目。

```bash
# 安装（交互确认风险提示后输入 Y；安装默认分支 main）
codely extensions install https://gitlab-u3d.internal.unity.cn/ai-hub/shader/shader_subagent.git --scope workspace

# 确认
codely extensions list
codely agents list        # 应出现：shader_expert [enabled] (extension:unity-shader-expert)

# 更新
codely extensions update unity-shader-expert

# 卸载（输出 uninstalled successfully 即完成）
codely extensions uninstall unity-shader-expert --scope workspace
```

- 子组仓库必须使用完整 URL。
- URL 中不要包含访问令牌；私有仓库使用本机已配置的 git 凭据。

## 5. 端到端示例：0007 黑洞天空盒

示例工程：`https://gitlab-u3d.internal.unity.cn/ai-hub/shader/shader_subagent_e2e_0007`。任务是把一段 Shadertoy 黑洞片段移植为 Unity 天空盒 shader。

1. 克隆示例工程到本地独立目录：
   ```bash
   git clone https://gitlab-u3d.internal.unity.cn/ai-hub/shader/shader_subagent_e2e_0007.git <test-project-copy>
   ```
2. 用编辑器打开 `<test-project-copy>`，等待编译完成，确认 Codely Bridge 就绪。
3. 按第 4 节在 `<test-project-copy>` 中安装扩展。
4. 在该目录启动 `codely`，分别尝试以下两种提示词：

   **变体 A：明确委派**

   ```text
   请把 Assets/PROMPT.md 描述的任务交给 shader_expert 子 agent 完成，并以它的报告为准汇报结果。
   ```

   **变体 B：自然请求（不点名子 agent）**

   ```text
   请按 Assets/PROMPT.md 和 Assets/Shaders/ShadertoyBlackHoleSkybox.md 的要求完成黑洞天空盒，并确保 SampleScene 的天空盒显示黑洞效果。
   ```

   变体 B 用于观察主 agent 是否会自行路由到 `shader_expert`。若主 agent 直接自己修改 shader 而没有调用 `task`，记录为“未委派”。

5. 预期流程：主 agent 调用 `task`（`shader_expert`）→ subagent 阅读任务并修改 shader → 返回固定格式报告 → 主 agent 汇总。
6. 测试完成后，用编辑器打开 `SampleScene`，在 Game 视图中确认天空盒效果，并检查 Console 无编译错误。

验收清单与示例工程 README 一致，详见 [示例工程 README](https://gitlab-u3d.internal.unity.cn/ai-hub/shader/shader_subagent_e2e_0007)：

- 编辑器中编译，Console 0 errors
- `SampleScene` 天空盒显示黑洞效果
- Shader 位于 `Skybox/` 菜单，属性列表与顺序符合规则文档
- 坐标映射、循环次数（9 次）、`UnityObjectToClipPos` 等符合规则文档
- 不暴露 Shadertoy 兼容 uniform，不新增贴图依赖
- 只修改允许的文件

测试结束后，在示例工程目录执行 `git status` 检查改动；需要重复测试时，重新克隆或 `git checkout -- .` 恢复。

## 6. 派活提示词模板与任务写法

推荐模板（主 agent 必须真正调用 `task`）：

```text
请完成以下 Unity 任务，在当前项目目录中工作。

委派要求：通过 task 工具调用 subagent_name = "shader_expert" 处理着色器部分，前台运行并等待结果。
完成后汇总该子 agent 的实际报告和证据；不要自己直接改 shader。

--- 任务 ---
目标：<要实现的效果>
环境：<Unity/Tuanjie 版本、渲染管线、编辑器已连接>
允许修改的文件：<列出文件；其余只读>
约束与验收：
- <不能改变的接口、属性或文件>
- <默认参数下的外观；参数变化时的行为；场景中的集成效果>
参考：<原始代码或参考文档的路径>
--- 结束 ---
```

任务说明写法建议：

- 写确定的事实：文件路径、Unity 版本、渲染管线、要修改的对象。
- 不确定的实现细节标注为“假设”，不要替 subagent 指定未经项目确认的写法。
- 验收标准要可观察，例如“SampleScene 天空盒可见黑洞”，不要只写“能编译”。
- 任务说明的质量直接决定结果，错误的说明会被 subagent 忠实执行。

## 7. 观察与验证

只需在 Codely 界面中观察，不需要查看请求日志。

- 主 agent 调用 `task` 后，前台运行约 5 分钟会自动转为后台；此时主 agent 会等待结果，属于正常现象。
- 典型耗时约 30 分钟，超时上限 120 分钟。
- 从 v0.4.0 起，子代理应通过 `complete_task` 提交四个非空字段。工具不可用时，在最终回复中给出相同信息。
  - `status` 取值为 `success`、`partial`、`blocked` 或 `failure`。只有所有必要检查通过时才使用 `success`。
  - `result` 包含 `Acceptance checklist`、`Result`、`Artifacts and usage` 和 `Validation`。每条验收项标注 `met`、`not met` 或 `not verified`。有遗留事项时补充 `Handoff`。
  - `next_steps` 说明调用方下一步要做什么。无需后续操作时填 `none`。
  - `result_kind` 在修改交付物时填 `artifact_change`，只读分析时填 `finding`。
- 核对 `status` 和 `result` 中的 `Validation`。涉及视觉效果时，还要在 Game 视图中确认实际画面。

确认当前使用的模型：

- 在会话中执行 `/agents info shader_expert`，预期输出为 `Model: codely-shader-expert`。若显示 `Model: default (inherit)`，说明仍在使用旧版扩展；在测试项目目录执行 `codely extensions update unity-shader-expert`，然后重启 Codely。
- `/agents list` 的 `🤖` 一行同样应显示 `codely-shader-expert`。

## 8. 已知现象

- **长时间运行**：一次委派可能持续很久。偶尔会出现长时间思考但没有输出的情况，先耐心等待；超过 120 分钟会超时，超时后报告可能不完整，需要复核 `Validation` 段。
- **主 agent 误报成功**：主 agent 可能声称已完成，但实际委派失败或没有真正调用 `task`。以 `task` 调用的结果和 subagent 报告为准，不要只看主 agent 的总结。
- **Unity 工具缺失**：见第 3 节 Bridge 说明。
- **范围外任务**：Compute Shader、Shader Graph、SubGraph 任务不在范围内；subagent 会在 Handoff 中说明。
- **修改未生效**：修改 agent 定义后需要重新加载，或重启 Codely。
