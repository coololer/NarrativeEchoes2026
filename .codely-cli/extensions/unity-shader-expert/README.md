# unity-shader-expert

Codely CLI extension，提供内部 subagent `shader_expert`，用于 Unity/Tuanjie 的 ShaderLab/HLSL 着色器实现、移植、修复、审查与优化。

## 用途与范围

- 主 agent 通过 `task` 工具调用 `subagent_name = "shader_expert"`，由调用方提供完整任务说明。
- 不覆盖（范围外）：Compute Shader、Shader Graph、SubGraph。

## 文档

- [测试者指南](docs/tester-guide.md)：安装、启动、端到端示例、派活模板、观察与已知现象。面向内部测试者。
- [开发者笔记](docs/dev-notes.md)：模型 pin 规则、自部署模型场景、测试参数、请求日志检查、本地 link 开发流程。
- [示例工程 shader_subagent_e2e_0007](https://gitlab-u3d.internal.unity.cn/ai-hub/shader/shader_subagent_e2e_0007)：端到端试用的测试工程与验收清单。

## 目录结构

```
gemini-extension.json          扩展清单（name = unity-shader-expert，version = 0.4.1）
CODELY.md                      主代理拆解任务、选择子代理和复核结果时使用的委派说明
agents/shader_expert.toml      生效的 agent 定义（Gemini TOML 格式）
docs/tester-guide.md           测试者指南
docs/dev-notes.md              开发者笔记
CHANGELOG.md                   版本记录
.gitignore                     忽略 .env、日志等本地文件
```

- `agents/` 只扫描一层文件，不支持子目录。

## 安装

团队安装（GitLab 默认分支 `main`）：

```bash
codely extensions install https://gitlab-u3d.internal.unity.cn/ai-hub/shader/shader_subagent.git --scope workspace
```

- 更新：`codely extensions update unity-shader-expert`。
- 确认：`codely agents list` 应出现 `shader_expert [enabled] (extension:unity-shader-expert)`。
- 卸载：`codely extensions uninstall unity-shader-expert --scope workspace`。

开发期本地调试使用 `codely extensions link <本地路径> --scope workspace`，详见开发者笔记。

## 模型

模型 `codely-shader-expert` 已上线，`agents/shader_expert.toml` 中的 `[model]` 段已启用，固定使用 `codely-shader-expert` / `codely-oauth` / `chat` / `reasoning_effort = "medium"`。端点与凭据由 Codely OAuth 提供，测试者使用自己的 Codely 账号，无需配置模型。

## 目标版本

- v0.4.0 建议主代理在确认视觉效果需要自定义顶点或片元代码后，先约定材质属性与输入，再委派着色器实现。子代理优先通过 `complete_task` 提交结构化报告。新增的 `fileExtensions` 匹配规则需要 CLI 支持，原有文件后缀关键词仍保留。
- v0.3.1 在 `[run]` 下设置 `ptc = false`。支持按代理配置 PTC 的 Codely CLI 将仅为 `shader_expert` 关闭 PTC，主代理和其他子代理保留各自的设置。实测 `1.0.0-release.81.512c954` 尚未应用此配置。
- Codely CLI：v0.3.0 的委派和 `result_kind` 交接已在 `1.0.0-release.80.e1c6ef9` 验证。

## 已知风险

- 长时间运行与超时（上限 120 分钟）后结果可能不完整，需要调用方复核报告的 Validation 段。
- 子 agent 的 `shader_expert` 名称会静默覆盖同名内置或用户 agent，安装前请确认没有同名定义。
- 更多技术细节见开发者笔记。
