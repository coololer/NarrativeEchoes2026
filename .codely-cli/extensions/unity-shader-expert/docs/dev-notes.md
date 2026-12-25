# 开发者笔记

本文件只面向维护者和开发调试，测试者请阅读 [测试者指南](tester-guide.md)。

## 1. 模型固定（pin）

模型 `codely-shader-expert` 已上线，`agents/shader_expert.toml` 中的 `[model]` 段已启用（上线配置记录见第 8 节）。

### 固定规则（源码）

来源：Codely CLI `abfb3eaa`，`packages/core/src/agents/agentLoader.ts` 的 `normalizeAgentModelTransport`。

- 只写 `model` 时，只固定模型名，`auth` 与 `wire_api` 继承主会话。
- 写了 `auth` 或 `wire_api` 时，`model`、`auth`、`wire_api` 三者必须全部有效，否则整个 pin 被忽略，打印 `Ignoring incomplete model transport pin` 警告，并回退到主会话的模型与传输方式。
- 无效的 `auth` 或 `wire_api` 值会单独打印 `Ignoring invalid ...` 警告，对应字段回退到主会话。
- 有效的 `auth` 取值为 `AuthType` 枚举的任意值，包括 `openai`、`codely-oauth`。有效的 `wire_api` 为 `chat`、`responses`、`messages`。
- Codely OAuth 的端点与凭据由 Codely 提供，测试者无需配置；自部署 OpenAI 兼容模型的端点与密钥来自环境变量（`OPENAI_BASE_URL`、`OPENAI_API_KEY`），不写入文件。

### 自部署 OpenAI 兼容模型的 pin（开发用）

```toml
[model]
model = "<your-model>"
auth = "openai"
wire_api = "chat"

[model.sampling_params]
reasoning_effort = "medium"
```

主会话通过命令行（如 `--auth-type openai --model <名称>`）接入自部署模型时，subagent **必须**固定模型。命令行的接入方式只作用于主会话；不固定时 subagent 只继承模型名，经 Codely 网关请求后被白名单拒绝，返回 `401 team not allowed to access model`。已在 2026-11-04 的 0007 冒烟测试中确认。

### Codely OAuth 的 pin（当前配置）

`codely-oauth` 的 `CODELY_OAUTH` 枚举值为字符串 `'codely-oauth'`（`abfb3eaa:packages/core/src/core/contentGenerator.ts`）。它的 OpenAI 兼容端点使用 `chat` 传输，因此 `wire_api = "chat"`。

当前固定模型为 `codely-shader-expert`，后端 checkpoint 为 `qwen-oldtask03-task01e2-task03e1`，`reasoning_effort = "medium"`。

## 2. 测试参数

以下参数用于自部署模型或减少内部请求，测试者不需要：

- `--flash <模型>`：内部辅助请求改用指定模型。
- `--multimodal <模型>`：多模态请求改用指定模型。
- `--disable-next-speaker-check`：关闭每轮结束后的 next-speaker 检查请求。
- `--reasoning_effort medium`、`--wire-api chat`：与 pin 保持一致。
- 环境变量 `CODELY_LITELLM_LOGGER_NO_EMIT=1`：关闭向 Codely LiteLLM 的用量上报。
- 环境变量 `CODELY_CLI_INTERNAL_DISABLE_AUTO_UPDATE=1`：测试期间关闭自动更新。

已知限制：`analyze_multimedia`（图像分析）仍经 Codely 网关路由，场景 B 下返回 `401`，`--multimodal` 无法改变其路由。这是预期现象。

## 3. 场景 B：自部署模型

```bash
export OPENAI_BASE_URL="<your-endpoint>/v1"
export OPENAI_API_KEY="<your-key>"
codely --auth-type openai --model <your-model> --flash <your-model> --multimodal <your-model> \
  --reasoning_effort medium --wire-api chat --disable-next-speaker-check
```

- 此场景下 subagent 必须按第 1 节固定模型，否则 `401`。
- 修改 clone 中的 `agents/shader_expert.toml` 后用 `codely extensions link <local-clone> --scope workspace` 安装，不要修改 `.codely-cli/extensions/` 下已安装的副本。
- 启动后执行 `/agents reload` 或重新启动 Codely。

## 4. 临时 HOME 与凭据

把 `HOME` / `USERPROFILE` 指向临时目录时，Codely 会在其中写入 `oauth_creds.json`。测试结束后连同临时目录删除，不要复制到真实用户目录。

## 5. 非交互启动

参数与 0007 冒烟 r3 脚本一致，内部地址与密钥已去除：

```bash
cd <test-project-copy>
export OPENAI_BASE_URL="<your-endpoint>/v1"
export OPENAI_API_KEY="<your-key>"       # 只经环境变量传递，不写入命令行
export OPENAI_MODEL="<your-model>" CUSTOM_AUTH=1
export CODELY_LITELLM_LOGGER_NO_EMIT=1 CODELY_CLI_INTERNAL_DISABLE_AUTO_UPDATE=1 NO_COLOR=1

codely -y --model <your-model> --flash <your-model> --multimodal <your-model> --reasoning_effort medium \
  --wire-api chat --auth-type openai --disable-next-speaker-check \
  --openai-logging --output-format stream-json --path-policy strict \
  -p "$(cat <run-dir>/main_prompt.txt)" \
  < /dev/null > <run-dir>/main.stream.jsonl 2> <run-dir>/main.stderr.log
```

- `< /dev/null` 必须保留，避免非交互进程等待标准输入。
- `--openai-logging` 把每次请求写入项目下的 `Logs/openai/`。
- 主 prompt 放在文件中，不直接写在命令行里。
- 场景 A（Codely 账号）直接使用 `codely -y -p ...`，去掉模型相关参数即可。

## 6. 请求日志检查

每次模型请求写入 `<project>/Logs/openai/openai-<时间>-<id>.json`：

```bash
cd <test-project-copy>/Logs/openai
grep -ho '"model": *"[^"]*"' *.json | sort | uniq -c              # 实际请求模型
grep -ho '"reasoning_effort": *"[^"]*"' *.json | sort | uniq -c   # 推理强度
grep -ho '"stream": *[a-z]*' *.json | sort | uniq -c              # 流式
grep -l '## Hard rules' *.json                                    # shader_expert 提示词已加载
grep -ho '"name": *"\(unity_[a-z_]*\|exec_editor_script\|exec_runtime_script\)"' *.json | sort -u
```

- 工具列表中没有 `exec_editor_script`、`exec_runtime_script` 或 `unity_*` 时，Unity 未连接，结果不可用。
- 固定模型后，subagent 请求的 `model` 应为目标模型，`reasoning_effort` 为 `medium`。
- 流式输出中 `task` 的 `tool_result` 状态应为 `success`，且报告已返回主 agent。
- 缺少 `Hard rules` 时说明 subagent 提示词未加载，需检查扩展安装。

## 7. 本地 link 开发流程

```bash
git clone https://gitlab-u3d.internal.unity.cn/ai-hub/shader/shader_subagent.git <local-clone>
cd <test-project-copy>
codely extensions link <local-clone> --scope workspace
```

- `link` 会交互确认第三方扩展风险，且没有 `--consent` 参数；非交互环境会卡住，请在终端中手动执行。
- 改动 agent 文件后执行 `/agents reload`，改动即时生效。

## 8. 上线配置记录（2026-11-06）

1. 已启用 `agents/shader_expert.toml` 中的 `[model]` 段，固定 `codely-shader-expert`、`codely-oauth`、`chat`，并保留 `[model.sampling_params]` 的 `reasoning_effort = "medium"`。
2. 已更新 `README.md` 与 `docs/tester-guide.md`，说明模型已上线、pin 已启用，以及旧版扩展的更新与重启方法。
3. 扩展版本已更新为 `0.2.0`，并在 `CHANGELOG.md` 记录上线配置与文档更新。
4. 已通过 TOML 解析并核对 nightly.69（`abfb3eaa`）与 HEAD（`949694c2`）的加载器校验逻辑；此配置符合两版要求。本次仅做静态验证，未调用模型。

## 9. 历史与已知风险（技术细节）

- 目标版本：Codely CLI `1.0.0-nightly.69`（基于 `abfb3eaa` 核对的加载器行为）。冒烟实测使用 `nightly.71`。
- 冒烟 r2 中主 agent 在任务说明里写错了顶点着色器输出，subagent 照做，结果也错。任务说明只写确定的事实。
- 子 agent 默认非流式，SDK 侧存在 360 秒超时。本扩展设置 `stream = true`；需要在实际服务端确认流式工具调用可靠。
- 主会话的 `temperature`、`top_p` 等采样参数未固定时会传递给子 agent。
- extension 的 agent 名称会静默覆盖同名内置或用户 agent。本扩展使用 `shader_expert`，安装前请确认没有同名定义。
- 超时上限为 120 分钟，超时后 subagent 结果可能不完整，需要调用方复核。
