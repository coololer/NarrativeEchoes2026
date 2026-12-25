# Changelog

## 0.4.1 - 2026-12-17

- Adds `CODELY.md` at the extension root to guide the main agent to match implementation needs
  to specialist scopes, even when the user describes only the desired outcome.

## 0.4.0 - 2026-12-16

- Guides the main agent to delegate custom vertex and fragment work before writing shader code,
  even when the request describes only the visual effect. Mixed tasks define material inputs first.
- Adds `fileExtensions` for compatible CLI builds and expands exclusions for Compute Shader,
  Shader Graph, and SubGraph files.
- Requests `status`, `result`, `next_steps`, and `result_kind` via `complete_task` when available.
  Otherwise, the agent returns the same information in its final response.

## 0.3.1 - 2026-12-16

- Sets `ptc = false` under `[run]` for `shader_expert` only. This requires a Codely CLI build
  that supports per-agent PTC settings. Build `1.0.0-release.81.512c954` still ignores this setting.

## 0.3.0 - 2026-12-11

- Adds delegation guidance for custom vertex deformation, substantial ShaderLab/HLSL changes, and
  shader or material binding diagnosis. Compute Shader, Shader Graph, and SubGraph remain out of scope.
- Requires `result_kind` in Shader Expert handoffs and requests applicable shader compile and render
  evidence. The main agent owns scene integration and final acceptance.

## 0.2.0 - 2026-11-06

- Pins the subagent model to `codely-shader-expert` / `codely-oauth` / `chat` /
  `reasoning_effort = "medium"`.
- Updates README, tester guide, and developer notes for the live model and enabled pin.
- README: the team install command no longer pins `--ref v0.1.0`; without `--ref` it installs `main`.
- Replaces `docs/local-test-guide.md` with `docs/tester-guide.md`, written for testers after the model launch:
  prerequisites, quick start, install and uninstall, the 0007 end-to-end example, prompt templates,
  observation, and known issues.
- Adds `docs/dev-notes.md` for maintainers: pin rules, self-hosted model scenario, test flags,
  non-interactive launch, request-log checks, local link flow, and the launch configuration record.
- README: trimmed to the scope, install, and document index; developer content moved to `docs/dev-notes.md`.

## 0.1.0

- Initial version of the `unity-shader-expert` extension.
- Adds the `shader_expert` subagent (`agents/shader_expert.toml`), converted from the legacy
  `shader_expert_27b.toml` to the Gemini TOML format. The system prompt is carried over verbatim.
- Version 0.1.0 inherited the main session model and provided a commented pin block.
- Streaming is enabled (`run.stream = true`), timeout ceiling is 120 minutes, budget info injection is on.
- Target Codely CLI version: 1.0.0-nightly.69.
