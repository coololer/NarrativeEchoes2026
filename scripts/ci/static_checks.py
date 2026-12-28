#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""《叙事回响》仓库静态检查（秒级、无 Unity 依赖，可在 Ubuntu runner 运行）。

检查项：
1. Assets/ 下每个文件与目录都有配对 .meta，且不存在孤儿 .meta；
2. 未提交 Assets/StreamingAssets/llm_config.json、非空 apiKey 或疑似 sk- 密钥；
3. Scripts/Runtime/ 下没有不受 #if UNITY_EDITOR 保护的 UnityEditor 引用；
4. Scripts/Runtime/ 下没有 async void、FindObjectOfType、GameObject.Find*。

仅使用 Python 标准库 + git；检出/工作区中已跟踪及未跟踪（非忽略）的 Assets 文件都参与检查。
"""

import json
import os
import re
import subprocess
import sys
from pathlib import Path, PurePosixPath

# 与 .gitattributes 的二进制清单保持一致（用于跳过密钥扫描中的二进制文件）
BINARY_EXTENSIONS = {
    ".star3d", ".fbx", ".obj", ".blend", ".glb", ".dds", ".ktx", ".ktx2",
    ".ttf", ".otf", ".woff", ".woff2", ".png", ".jpg", ".jpeg", ".tga",
    ".psd", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".exr", ".hdr", ".ico",
    ".wav", ".mp3", ".ogg", ".flac", ".aif", ".aiff", ".m4a", ".mp4", ".mov",
    ".webm", ".avi", ".zip", ".7z", ".rar", ".gz", ".unitypackage", ".pdf",
    ".dll", ".so", ".dylib", ".a", ".lib", ".exe", ".bundle", ".unity3d",
    ".meta", ".pyc",
}

FORBIDDEN_TRACKED_PATHS = (
    "Assets/StreamingAssets/llm_config.json",
    "Assets/StreamingAssets/llm_config.json.meta",
)

SK_KEY_RE = re.compile(r"(?<![A-Za-z0-9])sk-[A-Za-z0-9_-]{16,}")
APIKEY_JSON_RE = re.compile(r'"api[_-]?key"\s*:\s*"([^"]+)"', re.IGNORECASE)

RUNTIME_PREFIX = "Assets/_Project/Scripts/Runtime/"
UNITY_EDITOR_RE = re.compile(r"\bUnityEditor\b")
BANNED_RUNTIME_PATTERNS = (
    ("async void", re.compile(r"\basync\s+void\b")),
    ("FindObjectOfType", re.compile(r"\bFindObjectOfType\b")),
    ("GameObject.Find*", re.compile(r"\bGameObject\s*\.\s*Find[A-Za-z0-9_]*\b")),
)

MAX_SCAN_BYTES = 2 * 1024 * 1024  # 超过 2MB 的文本资产不做密钥扫描，避免拖慢 CI


def run_git(args):
    result = subprocess.run(
        ["git", "-c", "core.quotepath=false"] + args,
        stdout=subprocess.PIPE,
        stderr=subprocess.PIPE,
        check=False,
    )
    if result.returncode != 0:
        raise RuntimeError(
            "git 命令失败：" + " ".join(args) + "\n"
            + result.stderr.decode("utf-8", errors="replace").strip()
        )
    return result.stdout


def git_paths(*args):
    raw = run_git([*args, "-z"])
    return [p for p in raw.decode("utf-8").split("\0") if p]


def load_git_file_lists(root):
    tracked = git_paths("ls-files", "--cached")
    all_work = git_paths("ls-files", "--cached", "--others", "--exclude-standard")
    return tracked, all_work


def is_scannable_text(path):
    if path.suffix.lower() in BINARY_EXTENSIONS:
        return False
    try:
        if path.stat().st_size > MAX_SCAN_BYTES:
            return False
        data = path.read_bytes()
    except OSError:
        return False
    if b"\x00" in data[:8192]:
        return False
    return True


def read_text(path):
    try:
        if not path.is_file():
            return None
        if path.stat().st_size > MAX_SCAN_BYTES:
            return None
        data = path.read_bytes()
    except OSError:
        return None
    if b"\x00" in data[:8192]:
        return None
    return data.decode("utf-8", errors="replace")


# ---------------------------------------------------------------------------
# 1. .meta 配对
# ---------------------------------------------------------------------------
def check_meta_pairing(root, all_work):
    entries = [p for p in all_work if p.startswith("Assets/")]
    meta_entries = {p for p in entries if p.endswith(".meta")}
    file_entries = [p for p in entries if not p.endswith(".meta")]

    missing_file_meta = [
        p for p in sorted(file_entries) if p + ".meta" not in meta_entries
    ]

    directories = set()
    for p in entries:
        parent = PurePosixPath(p).parent.as_posix()
        while parent.startswith("Assets/"):
            directories.add(parent)
            parent = PurePosixPath(parent).parent.as_posix()

    missing_dir_meta = [
        d for d in sorted(directories) if d + ".meta" not in meta_entries
    ]
    orphan_meta = [
        m for m in sorted(meta_entries)
        if not (root / m[:-5]).exists()
    ]

    problems = []
    for p in missing_file_meta:
        problems.append("缺少 .meta: " + p)
    for d in missing_dir_meta:
        problems.append("目录缺少 .meta: " + d)
    for m in orphan_meta:
        problems.append("孤儿 .meta: " + m)
    return problems


# ---------------------------------------------------------------------------
# 2. 密钥 / 本地配置
# ---------------------------------------------------------------------------
def check_secrets(root, tracked):
    problems = []
    tracked_set = set(tracked)

    for path in FORBIDDEN_TRACKED_PATHS:
        if path in tracked_set:
            problems.append("禁止入库的本地配置被 Git 跟踪: " + path)

    for rel in tracked:
        path = root / rel
        if rel.endswith(".json"):
            text = read_text(path)
            if text is not None:
                try:
                    data = json.loads(text)
                except ValueError:
                    data = None
                for key_path in find_non_empty_api_keys(data, ""):
                    problems.append("JSON 中存在非空 apiKey: " + rel + key_path)

        if not is_scannable_text(path):
            continue
        text = read_text(path)
        if text is None:
            continue

        for match in APIKEY_JSON_RE.finditer(text):
            if match.group(1).strip():
                line_no = text.count("\n", 0, match.start()) + 1
                problems.append(
                    "疑似非空 apiKey: {}:{}".format(rel, line_no)
                )

        for match in SK_KEY_RE.finditer(text):
            line_no = text.count("\n", 0, match.start()) + 1
            # 不回显匹配到的疑似密钥
            problems.append(
                "疑似 sk- 密钥（已隐去内容）: {}:{}".format(rel, line_no)
            )

    return dedupe(problems)


def find_non_empty_api_keys(node, key_path):
    found = []
    if isinstance(node, dict):
        for key, value in node.items():
            current = key_path + "." + str(key)
            if str(key).lower().replace("_", "") == "apikey":
                if isinstance(value, str) and value.strip():
                    found.append(current)
                elif value not in (None, "", {}, []):
                    found.append(current + "（非字符串值）")
            found.extend(find_non_empty_api_keys(value, current))
    elif isinstance(node, list):
        for index, value in enumerate(node):
            found.extend(find_non_empty_api_keys(value, key_path + "[%d]" % index))
    return found


def dedupe(items):
    seen = set()
    result = []
    for item in items:
        if item not in seen:
            seen.add(item)
            result.append(item)
    return result


# ---------------------------------------------------------------------------
# 3/4. Runtime 代码规则
# ---------------------------------------------------------------------------
def mask_csharp(text):
    """把注释与字符串字面量替换为空格（保留换行），避免误报。"""
    out = []
    i = 0
    n = len(text)

    def spaces(count):
        for _ in range(count):
            out.append(" ")

    while i < n:
        c = text[i]
        nxt = text[i + 1] if i + 1 < n else ""
        nxt2 = text[i + 2] if i + 2 < n else ""

        if c == "/" and nxt == "/":
            while i < n and text[i] != "\n":
                out.append(" ")
                i += 1
            continue

        if c == "/" and nxt == "*":
            spaces(2)
            i += 2
            while i < n:
                if text[i] == "*" and i + 1 < n and text[i + 1] == "/":
                    spaces(2)
                    i += 2
                    break
                out.append("\n" if text[i] == "\n" else " ")
                i += 1
            continue

        # 逐字字符串 @"..."（含 $@"..." / @$"..." 形式）
        if (c == "@" and nxt == '"') or (
            c == "$" and nxt == "@" and nxt2 == '"'
        ) or (c == "@" and nxt == "$" and nxt2 == '"'):
            prefix = 2 if c == "@" and nxt == '"' else 3
            spaces(prefix)
            i += prefix
            while i < n:
                if text[i] == '"':
                    if i + 1 < n and text[i + 1] == '"':
                        spaces(2)
                        i += 2
                        continue
                    out.append(" ")
                    i += 1
                    break
                out.append("\n" if text[i] == "\n" else " ")
                i += 1
            continue

        # 普通字符串 / 插值字符串 / 字符字面量
        if c in ('"', "'") or (c == "$" and nxt == '"'):
            quote = '"' if c in ('"', "$") else "'"
            if c == "$":
                out.append(" ")
                i += 1
            out.append(" ")
            i += 1
            while i < n:
                ch = text[i]
                if ch == "\\":
                    out.append(" ")
                    if i + 1 < n:
                        out.append("\n" if text[i + 1] == "\n" else " ")
                    i += 2
                    continue
                if ch == quote:
                    out.append(" ")
                    i += 1
                    break
                if ch == "\n":
                    out.append("\n")
                    i += 1
                    # 未闭合的普通字符串不跨行继续吞代码
                    break
                out.append(" ")
                i += 1
            continue

        out.append(c)
        i += 1

    return "".join(out)


_CPP_IDENTIFIER_RE = re.compile(r"[A-Za-z_][A-Za-z0-9_]*")


def _to_python_condition(expr, other_symbols):
    """把 #if 条件转换为 Python 布尔表达式；无法识别时返回 None。"""
    expr = expr.strip()
    if not expr or "defined" in expr:
        return None
    expr = expr.replace("&&", " and ").replace("||", " or ")
    expr = re.sub(r"!(?!=)", " not ", expr)

    def replace_identifier(match):
        name = match.group(0)
        if name in ("and", "or", "not"):
            return name
        if name == "true":
            return "True"
        if name == "false":
            return "False"
        if name == "UNITY_EDITOR" or name.startswith("UNITY_EDITOR_"):
            # 模拟 Player 构建：编辑器宏一律为 False
            return "False"
        other_symbols.add(name)
        return name

    converted = _CPP_IDENTIFIER_RE.sub(replace_identifier, expr)
    if not re.fullmatch(r"[A-Za-z0-9_() \t]+", converted):
        return None
    return converted


def is_editor_only_branch(previous_conditions, current_condition):
    """判断该分支在 Player 构建中是否必然不成立（即只在编辑器中编译）。

    previous_conditions：同一 #if 链中此前分支的条件；current_condition 为 None 表示 #else。
    使用小规模布尔枚举求值，正确处理 !UNITY_EDITOR、||、&& 与 #else。
    """
    parts = []
    if previous_conditions:
        joined = " || ".join("(" + c + ")" for c in previous_conditions)
        parts.append("!(" + joined + ")")
    if current_condition is not None:
        parts.append("(" + current_condition + ")")
    if not parts:
        return False
    expression = " && ".join(parts)
    symbols = set()
    python_expr = _to_python_condition(expression, symbols)
    if python_expr is None or len(symbols) > 6:
        return False

    symbol_list = sorted(symbols)
    for mask in range(1 << len(symbol_list)):
        env = {
            name: bool(mask & (1 << index))
            for index, name in enumerate(symbol_list)
        }
        try:
            if eval(python_expr, {"__builtins__": {}}, env):
                return False
        except Exception:
            return False
    return True


def scan_unity_editor(rel, original, masked):
    problems = []
    stack = []
    guarded = False
    original_lines = original.splitlines()
    masked_lines = masked.splitlines()

    for line_no, masked_line in enumerate(masked_lines, 1):
        stripped = masked_line.strip()
        if stripped.startswith("#"):
            directive = re.match(
                r"#\s*(if|elif|else|endif)\b(.*)", stripped
            )
            if directive:
                keyword = directive.group(1)
                condition = directive.group(2).strip()
                if keyword == "if":
                    inherited = guarded
                    conditions = [condition]
                    branch = is_editor_only_branch([], condition)
                    stack.append([inherited, conditions])
                    guarded = inherited or branch
                elif keyword == "elif":
                    if not stack:
                        problems.append(
                            "{}:{} 预处理 #elif 缺少对应 #if".format(rel, line_no)
                        )
                    else:
                        frame = stack[-1]
                        branch = is_editor_only_branch(
                            frame[1], condition
                        )
                        frame[1].append(condition)
                        guarded = frame[0] or branch
                elif keyword == "else":
                    if not stack:
                        problems.append(
                            "{}:{} 预处理 #else 缺少对应 #if".format(rel, line_no)
                        )
                    else:
                        frame = stack[-1]
                        branch = is_editor_only_branch(frame[1], None)
                        guarded = frame[0] or branch
                elif keyword == "endif":
                    if not stack:
                        problems.append(
                            "{}:{} 预处理 #endif 多余".format(rel, line_no)
                        )
                    else:
                        frame = stack.pop()
                        guarded = frame[0]
                continue

        if not guarded and UNITY_EDITOR_RE.search(masked_line):
            snippet = (
                original_lines[line_no - 1].strip()
                if line_no - 1 < len(original_lines) else ""
            )
            problems.append(
                "{}:{} 未受 #if UNITY_EDITOR 保护的 UnityEditor 引用: {}".format(
                    rel, line_no, snippet
                )
            )

    if stack:
        problems.append("{}: #if 指令未闭合（剩余 {} 层）".format(rel, len(stack)))
    return problems


def check_runtime_code(root, all_work):
    problems = []
    runtime_files = [
        p for p in sorted(all_work)
        if p.startswith(RUNTIME_PREFIX) and p.endswith(".cs")
        and (root / p).is_file()
    ]

    for rel in runtime_files:
        raw = (root / rel).read_bytes()
        # 与 Unity 编译器一致，忽略 UTF-8 BOM
        if raw.startswith(b"\xef\xbb\xbf"):
            raw = raw[3:]
        original = raw.decode("utf-8", errors="replace")
        masked = mask_csharp(original)

        problems.extend(scan_unity_editor(rel, original, masked))

        for label, pattern in BANNED_RUNTIME_PATTERNS:
            for match in pattern.finditer(masked):
                line_no = masked.count("\n", 0, match.start()) + 1
                snippet = (
                    original.splitlines()[line_no - 1].strip()
                    if line_no - 1 < len(original.splitlines()) else ""
                )
                problems.append(
                    "{}:{} 禁止的 {}: {}".format(rel, line_no, label, snippet)
                )

    return dedupe(problems)


# ---------------------------------------------------------------------------
# 入口
# ---------------------------------------------------------------------------
def main():
    try:
        root = Path(
            run_git(["rev-parse", "--show-toplevel"]).decode("utf-8").strip()
        ).resolve()
    except Exception as error:  # pragma: no cover - 环境异常时给出可读提示
        print("无法定位 Git 仓库根目录：{}".format(error))
        return 2

    os.chdir(root)
    tracked, all_work = load_git_file_lists(root)

    sections = [
        ("Assets .meta 配对", lambda: check_meta_pairing(root, all_work)),
        ("密钥与本地配置", lambda: check_secrets(root, tracked)),
        ("Runtime UnityEditor 保护与禁用 API", lambda: check_runtime_code(root, all_work)),
    ]

    failed = False
    for title, check in sections:
        problems = check()
        if problems:
            failed = True
            print("[FAIL] {}：{} 项".format(title, len(problems)))
            for item in problems:
                print("  - " + item)
        else:
            print("[OK] " + title)

    if failed:
        print("\n静态检查未通过，请修复上述问题后重试。")
        return 1

    print("\n静态检查全部通过。")
    return 0


if __name__ == "__main__":
    sys.exit(main())
