#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""生成《叙事回响》作品集的两张核心图片（Pillow 绘制，尺寸与配色固定）。

产物（默认写入 docs/media/）：
    07_architecture.png      1920x1080  技术架构图
    06_endings_triptych.png  1920x720   三结局横拼图

设计要点：
    * 所有脚本数 / 资产数 / 测试数在运行时从仓库实测统计，不在代码里写死；
      Runtime 若新增了本脚本未登记的模块会直接报错，避免图与仓库脱节。
    * 文字一律经 TextEngine 绘制：自动测宽换行 + 字体缺字检查 + 边界断言
      （ink bbox 必须落在所属卡片的内边距矩形内），任何溢出都会中止并报错。
    * 架构图配色为游戏同款深底 #0F141D + 品牌金 #D6AD62。

用法：
    python scripts/media/generate_portfolio_images.py
    python scripts/media/generate_portfolio_images.py --only arch
    python scripts/media/generate_portfolio_images.py --only triptych
"""

from __future__ import annotations

import argparse
import re
import sys
from dataclasses import dataclass
from pathlib import Path

try:
    from PIL import Image, ImageDraw, ImageFont
except ImportError:  # pragma: no cover
    sys.exit("缺少 Pillow：请先执行 python -m pip install pillow")

# ---------------------------------------------------------------------------
# 配色（与游戏 UI 一致：深底 + 品牌金）
# ---------------------------------------------------------------------------
BG = (15, 20, 29)          # #0F141D
GRID = (19, 26, 39)
GOLD = (214, 173, 98)      # #D6AD62
CREAM = (244, 239, 227)
TEXT = (210, 218, 232)
SOFT = (164, 177, 198)
DIM = (126, 139, 160)
CARD = (23, 30, 45)
CARD_CORE = (28, 37, 56)
CHIP_BG = (17, 23, 35)
BORDER = (54, 68, 92)
SEP = (42, 54, 76)
TEAL = (104, 190, 184)
PURPLE = (152, 136, 222)
GREEN = (120, 192, 140)
GREEN_BG = (21, 35, 30)
GREEN_LINE = (86, 142, 104)
PINK = (224, 140, 158)

ARCH_W, ARCH_H = 1920, 1080
TRIP_W, TRIP_H = 1920, 720


# ---------------------------------------------------------------------------
# 仓库实测统计
# ---------------------------------------------------------------------------
@dataclass
class RepoStats:
    runtime: dict          # 模块名 -> .cs 数（Runtime 一级子目录）
    editor: dict           # 模块名 -> .cs 数（Editor 一级子目录）
    editor_root: int       # Editor 根目录下的 .cs 数
    test_files: int        # Tests/Editor 下 .cs 总数
    test_files_with_cases: int
    test_cases: int        # [Test] + [TestCase] 属性数
    data: dict             # 子目录名 -> .asset 数

    @property
    def runtime_total(self) -> int:
        return sum(self.runtime.values())

    @property
    def editor_total(self) -> int:
        return sum(self.editor.values()) + self.editor_root

    @property
    def data_total(self) -> int:
        return sum(self.data.values())


def _count_cs(folder: Path) -> int:
    # 递归统计：例如 Narrative/Actions 子目录下的动作实现也属于该模块
    return len(list(folder.rglob("*.cs"))) if folder.is_dir() else 0


def _count_asset(folder: Path) -> int:
    return len(list(folder.rglob("*.asset"))) if folder.is_dir() else 0


def collect_stats(root: Path) -> RepoStats:
    """从仓库实测脚本数、测试数与数据资产数。"""
    project = root / "Assets" / "_Project"
    runtime_dir = project / "Scripts" / "Runtime"
    editor_dir = project / "Scripts" / "Editor"
    tests_dir = project / "Tests" / "Editor"
    data_dir = project / "Data"

    runtime = {d.name: _count_cs(d) for d in sorted(runtime_dir.iterdir()) if d.is_dir()}
    editor = {d.name: _count_cs(d) for d in sorted(editor_dir.iterdir()) if d.is_dir()}
    editor_root = len(list(editor_dir.glob("*.cs")))

    case_re = re.compile(r"^\s*\[(Test|TestCase)\b", re.M)
    test_files = 0
    files_with_cases = 0
    cases = 0
    for cs in sorted(tests_dir.glob("*.cs")):
        test_files += 1
        n = len(case_re.findall(cs.read_text(encoding="utf-8")))
        cases += n
        if n > 0:
            files_with_cases += 1

    data = {d.name: _count_asset(d) for d in sorted(data_dir.iterdir()) if d.is_dir()}
    return RepoStats(runtime, editor, editor_root, test_files, files_with_cases, cases, data)


# ---------------------------------------------------------------------------
# 字体解析与缺字检查
# ---------------------------------------------------------------------------
STYLES = ("regular", "medium", "bold")


class FontSet:
    """优先使用仓库内 NotoSansSC 可变字体，缺失时回退系统中文字体。"""

    def __init__(self, root: Path):
        self.root = root
        self.spec = self._resolve()
        self._fonts: dict = {}
        self._cmaps: dict = {}

    def _resolve(self) -> dict:
        repo_font = self.root / "Assets" / "_Project" / "Art" / "Fonts" / "NotoSansSC-VF.ttf"
        if repo_font.is_file():
            return {s: (repo_font, s.capitalize()) for s in STYLES}

        win = Path(r"C:") / "Windows" / "Fonts"
        if win.is_dir():
            if (win / "msyh.ttc").is_file() and (win / "msyhbd.ttc").is_file():
                return {
                    "regular": (win / "msyh.ttc", None),
                    "medium": (win / "msyh.ttc", None),
                    "bold": (win / "msyhbd.ttc", None),
                }
            if (win / "simhei.ttf").is_file():
                p = win / "simhei.ttf"
                return {s: (p, None) for s in STYLES}

        for reg, bold in (
            (Path("/System/Library/Fonts/PingFang.ttc"), Path("/System/Library/Fonts/PingFang.ttc")),
            (
                Path("/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc"),
                Path("/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc"),
            ),
        ):
            if reg.is_file():
                return {"regular": (reg, None), "medium": (reg, None), "bold": (bold, None)}

        raise FileNotFoundError(
            "找不到可用中文字体：请确认仓库内 Assets/_Project/Art/Fonts/NotoSansSC-VF.ttf 存在"
        )

    def font(self, style: str, size: int):
        key = (style, size)
        if key not in self._fonts:
            path, variation = self.spec[style]
            f = ImageFont.truetype(str(path), size)
            if variation:
                try:
                    f.set_variation_by_name(variation)
                except Exception:  # 旧版本 FreeType / 非可变字体时退回默认字重
                    pass
            self._fonts[key] = f
        return self._fonts[key]

    def _cmap(self, style: str):
        if style in self._cmaps:
            return self._cmaps[style]
        cmap = None
        try:
            from fontTools.ttLib import TTFont

            tt = TTFont(str(self.spec[style][0]), lazy=True, fontNumber=0)
            cmap = set(tt.getBestCmap().keys())
            tt.close()
        except Exception:
            cmap = None
        self._cmaps[style] = cmap
        return cmap

    def missing_chars(self, style: str, text: str) -> list:
        chars = sorted({c for c in text if not c.isspace()})
        if not chars:
            return []
        cmap = self._cmap(style)
        if cmap is not None:
            return [c for c in chars if ord(c) not in cmap]
        # 无 fontTools 时用 .notdef 位图对比兜底
        f = self.font(style, 24)
        ref = (f.getmask("\U0010ffff").size, bytes(f.getmask("\U0010ffff")))
        missing = []
        for c in chars:
            m = f.getmask(c)
            if (m.size, bytes(m)) == ref:
                missing.append(c)
        return missing

    @property
    def description(self) -> str:
        path, _ = self.spec["bold"]
        return str(path)


# ---------------------------------------------------------------------------
# 自动测宽换行 + 边界断言
# ---------------------------------------------------------------------------
class LayoutError(RuntimeError):
    """文字缺字、换行超限或 bbox 越出所属区域时抛出。"""


@dataclass(frozen=True)
class Region:
    """允许绘制文字的矩形（已扣除所属卡片的 padding）。"""

    name: str
    x0: int
    y0: int
    x1: int
    y1: int

    def contains(self, bbox) -> bool:
        return bbox[0] >= self.x0 and bbox[1] >= self.y0 and bbox[2] <= self.x1 and bbox[3] <= self.y1

    def describe(self) -> str:
        return f"({self.x0},{self.y0})-({self.x1},{self.y1})"


_TOKEN_RE = re.compile(r"[A-Za-z0-9_<>+\-./:#@%&*=\"'×]+|[ \t]+|.", re.S)


def wrap_text(text: str, font, max_width: int) -> list:
    """按实测宽度贪心换行：英文词 / 数字串整体保留，中文逐字断行。"""
    lines: list = []
    for para in str(text).split("\n"):
        para = para.strip()
        if not para:
            lines.append("")
            continue
        cur = ""
        for tok in _TOKEN_RE.findall(para):
            if tok.isspace():
                if cur and not cur.endswith(" "):
                    cur += " "
                continue
            candidate = cur + tok
            if font.getlength(candidate.rstrip()) <= max_width:
                cur = candidate
                continue
            if cur.strip():
                lines.append(cur.rstrip())
            cur = ""
            if font.getlength(tok) > max_width:
                raise LayoutError(f"单个词宽 {font.getlength(tok):.1f}px 超过行宽 {max_width}px：{tok!r}")
            cur = tok
        if cur.strip():
            lines.append(cur.rstrip())
    return lines or [""]


class TextEngine:
    """所有文字绘制的唯一入口：负责缺字检查、换行、bbox 记录与越界断言。"""

    def __init__(self, draw: ImageDraw.ImageDraw, fonts: FontSet):
        self.draw = draw
        self.fonts = fonts
        self.records: list = []   # (Region, bbox, text)
        self.regions: dict = {}   # 区域名 -> Region

    # -- 区域登记 -----------------------------------------------------------
    def region(self, name: str, x0: int, y0: int, x1: int, y1: int) -> Region:
        r = Region(name, x0, y0, x1, y1)
        self.regions[name] = r
        return r

    # -- 单行 -----------------------------------------------------------------
    def line(self, region: Region, x: int, y: int, text: str, style: str, size: int,
             fill, anchor: str = "la"):
        if not text:
            return None
        missing = self.fonts.missing_chars(style, text)
        if missing:
            raise LayoutError(f"[{region.name}] 字体缺少字形 {''.join(missing)!r}：{text!r}")
        font = self.fonts.font(style, size)
        bbox = self.draw.textbbox((x, y), text, font=font, anchor=anchor)
        self._assert_inside(region, bbox, text)
        self.draw.text((x, y), text, font=font, fill=fill, anchor=anchor)
        self.records.append((region, bbox, text))
        return bbox

    # -- 多行（自动换行） -----------------------------------------------------
    def wrapped(self, region: Region, x: int, y: int, max_width: int, text: str, style: str,
                size: int, fill, line_height: int, max_lines: int = None):
        font = self.fonts.font(style, size)
        lines = wrap_text(text, font, max_width)
        if max_lines is not None and len(lines) > max_lines:
            raise LayoutError(
                f"[{region.name}] 换行后 {len(lines)} 行，超过上限 {max_lines} 行（行宽 {max_width}px）：{text!r}"
            )
        for i, ln in enumerate(lines):
            self.line(region, x, y + i * line_height, ln, style, size, fill)
        return y + len(lines) * line_height, len(lines)

    # -- 带圆点的条目列表 -----------------------------------------------------
    def bullets(self, region: Region, x: int, y: int, width: int, items, style: str, size: int,
                fill, line_height: int, gap: int = 0, max_lines_each: int = 1,
                dot_color=GOLD, indent: int = 13):
        font = self.fonts.font(style, size)
        cy = y
        for item in items:
            lines = wrap_text(item, font, width - indent)
            if len(lines) > max_lines_each:
                raise LayoutError(
                    f"[{region.name}] 条目 {len(lines)} 行超过上限 {max_lines_each} 行：{item!r}"
                )
            dot_y = cy + int(round(size * 0.62))
            self.draw.rounded_rectangle([x, dot_y, x + 4, dot_y + 4], radius=1, fill=dot_color)
            for i, ln in enumerate(lines):
                self.line(region, x + indent, cy + i * line_height, ln, style, size, fill)
            cy += len(lines) * line_height + gap
        return cy - gap

    # -- 断言 -----------------------------------------------------------------
    def _assert_inside(self, region: Region, bbox, text: str) -> None:
        if not region.contains(bbox):
            raise LayoutError(
                f"文本越界 [{region.name}] 允许区域 {region.describe()}，实际 bbox={tuple(bbox)}：{text!r}"
            )

    def verify(self) -> dict:
        """绘制结束前全量复核一次 bbox，返回各区域文本段数。"""
        counts: dict = {}
        for region, bbox, text in self.records:
            if not region.contains(bbox):
                raise LayoutError(
                    f"复核越界 [{region.name}] 允许区域 {region.describe()}，实际 bbox={tuple(bbox)}：{text!r}"
                )
            counts[region.name] = counts.get(region.name, 0) + 1
        return counts


# ---------------------------------------------------------------------------
# 基础绘图辅助
# ---------------------------------------------------------------------------
def fill_grid(draw, w: int, h: int, step: int = 60) -> None:
    for gx in range(0, w, step):
        draw.line([(gx, 0), (gx, h)], fill=GRID, width=1)
    for gy in range(0, h, step):
        draw.line([(0, gy), (w, gy)], fill=GRID, width=1)


def card(draw, x: int, y: int, w: int, h: int, fill, outline, radius: int = 12, width: int = 1) -> None:
    draw.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=radius, fill=fill, outline=outline, width=width)


def accent_bar(draw, x: int, y: int, w: int, h: int, color, radius: int = 3) -> None:
    draw.rounded_rectangle([x, y, x + w - 1, y + h - 1], radius=radius, fill=color)


def arrow_down(draw, x: int, y0: int, y1: int, color, width: int = 2, head: int = 7) -> None:
    if y1 - y0 < 8:
        return
    draw.line([(x, y0), (x, y1 - head + 1)], fill=color, width=width)
    draw.polygon([(x - head + 1, y1 - head), (x + head - 1, y1 - head), (x, y1)], fill=color)


def dashed_v(draw, x: int, y0: int, y1: int, color, dash: int = 6, gap: int = 6) -> None:
    y = y0
    while y < y1:
        draw.line([(x, y), (x, min(y + dash - 1, y1))], fill=color, width=1)
        y += dash + gap


def split_widths(total: int, cols: int, gap: int) -> list:
    usable = total - gap * (cols - 1)
    base, rem = divmod(usable, cols)
    return [base + (1 if i < rem else 0) for i in range(cols)]


# ---------------------------------------------------------------------------
# 架构图
# ---------------------------------------------------------------------------
LOGIC_ORDER = ["Narrative", "Combat", "Quest", "Inventory", "Character", "Save", "Interaction", "DebugTools"]
LOGIC_META = {
    "Narrative": (TEAL, "NarrativeExecutor · GameContext；节点 / 条件 / 动作多态序列化"),
    "Combat": (PINK, "BattleController · EnemyAI · CombatResolver；回合制战斗"),
    "Quest": (GREEN, "QuestManager 纯事件驱动 · 奖励中文显示名 · QuestRuntime"),
    "Inventory": (PURPLE, "InventoryManager · 20 格跨格堆叠 · ItemData 稳定 ID"),
    "Character": (GOLD, "CharacterStats · StatModifier 统一通道 · PlayerMovement"),
    "Save": (TEAL, "SaveManager · SaveData（Newtonsoft）· 三槽位 · 两阶段恢复"),
    "Interaction": (GREEN, "IInteractable · InteractionDetector · NPCInteractable · ItemPickup"),
    "DebugTools": (DIM, "仅 UNITY_EDITOR || DEVELOPMENT_BUILD 生效（Release 空壳）"),
}


def build_architecture(root: Path, out_path: Path, stats: RepoStats) -> TextEngine:
    rt = stats.runtime
    core, ui, llm = rt.get("Core", 0), rt.get("UI", 0), rt.get("LLM", 0)
    unknown = set(rt) - {"Core", "UI", "LLM"} - set(LOGIC_ORDER)
    if unknown:
        raise RuntimeError(f"存在未在架构图登记的 Runtime 模块：{sorted(unknown)}，请先更新 LOGIC_META / LOGIC_ORDER")
    logic_total = sum(rt.get(m, 0) for m in LOGIC_ORDER)
    if core + ui + llm + logic_total != stats.runtime_total:
        raise RuntimeError("Runtime 脚本统计口径不一致，请检查子目录结构")

    ed = stats.editor
    ng = ed.get("NarrativeGraph", 0)
    pres = ed.get("Presentation", 0)
    ed_other = stats.editor_root + sum(v for k, v in ed.items() if k not in ("NarrativeGraph", "Presentation"))
    dt = stats.data
    dc, di, dn, dng, dq, ds = (dt.get(k, 0) for k in ("Characters", "Items", "NPC", "Narrative", "Quest", "Skills"))

    img = Image.new("RGB", (ARCH_W, ARCH_H), BG)
    d = ImageDraw.Draw(img)
    fill_grid(d, ARCH_W, ARCH_H)
    fonts = FontSet(root)
    te = TextEngine(d, fonts)

    # ---- 网格常量 -----------------------------------------------------------
    LX0, LW = 48, 1326
    RX0, RW = 1402, 470
    CX = LX0 + LW // 2
    RCX = RX0 + RW // 2

    # ---- 页眉 ---------------------------------------------------------------
    hdr = te.region("页眉", 48, 16, 1872, 126)
    accent_bar(d, 48, 34, 6, 52, GOLD, radius=2)
    b = te.line(hdr, 68, 26, "《叙事回响》技术架构", "bold", 44, CREAM)
    title_right = b[2]
    te.line(hdr, 1872, 34, "Narrative Echoes · Unity 6.3 LTS (6000.3.28f1) + URP 17",
            "medium", 19, GOLD, anchor="ra")
    te.line(hdr, 1872, 64, "C# 9 · .NET Standard 2.1 · Windows 桌面 · 数据驱动分支叙事 RPG 原型",
            "regular", 16, SOFT, anchor="ra")
    sub = ("分层架构：表现层 / UI → Core 事件总线 → 逻辑层 → 数据层 · 跨系统通信一律走 EventBus"
           " · LLM 旁路只读上下文、失败自动降级")
    te.line(hdr, 68, 94, sub, "regular", 17, DIM)
    if title_right > 1200:
        raise LayoutError("标题宽度异常")
    d.line([(48, 132), (1872, 132)], fill=SEP, width=2)
    d.line([(48, 132), (170, 132)], fill=GOLD, width=3)

    # ---- 表现层 / UI --------------------------------------------------------
    sec1 = te.region("表现层标题", LX0, 142, LX0 + LW, 174)
    tb = te.line(sec1, LX0, 148, "表现层 / UI", "bold", 20, GOLD)
    te.line(sec1, tb[2] + 12, 150,
            f"UI {ui} 脚本（uGUI + TextMeshPro）· 只订阅事件 / 只读数据，不写游戏逻辑", "regular", 17, SOFT)

    row1_y, row1_h = 178, 180
    widths1 = split_widths(LW, 3, 16)
    row1_cards = [
        ("输入 · Input System（只读轮询）", [
            "Keyboard.current 逐入口判空，禁用旧 Input API",
            "WASD 移动 · E 交互 · Space 推进对话",
            "I 背包 · J 任务 · Tab 存档 · ESC 关窗",
            "鼠标右键拖动旋转 · 滚轮缩放（无窗口时）",
        ]),
        (f"UI 表现 · {ui} 脚本（uGUI + TMP）", [
            "DialogueUI · ChoiceUI · DialogueTypewriter",
            "InventoryUI · QuestUI · SaveMenuPresenter",
            "BattleInputPresenter · EndingSummaryPanel",
            "WindowManager：窗口互斥 · 统一输入锁",
            "只订阅事件 / 只读数据，不改游戏状态",
        ]),
        ("镜头与演出", [
            "CameraFollow：第三人称环绕跟随，对话锁定",
            "DuskCourtEndingStager：三结局灯光与镜头",
            "EndingSummaryCatalog：三幕标题与结语",
            "DuskCourtAudioPresenter：环境音与音乐切换",
        ]),
    ]
    x = LX0
    for i, (title, items) in enumerate(row1_cards):
        w = widths1[i]
        card(d, x, row1_y, w, row1_h, CARD, BORDER, radius=12)
        accent_bar(d, x, row1_y + 12, 5, row1_h - 24, GOLD)
        reg = te.region(f"表现层卡片{i + 1}", x + 20, row1_y + 12, x + w - 14, row1_y + row1_h - 10)
        te.line(reg, x + 20, row1_y + 12, title, "bold", 19, CREAM)
        d.line([(x + 20, row1_y + 41), (x + w - 14, row1_y + 41)], fill=SEP, width=1)
        te.bullets(reg, x + 20, row1_y + 48, (x + w - 14) - (x + 20), items, "regular", 15, TEXT,
                   line_height=23)
        x += w + 16
    row1_bottom = row1_y + row1_h  # 358

    # ---- 表现层 -> Core 过渡 ------------------------------------------------
    gap1 = te.region("过渡·表现层到Core", LX0, row1_bottom, LX0 + LW, row1_bottom + 38)
    arrow_down(d, CX, row1_bottom + 3, row1_bottom + 35, GOLD, width=2, head=7)
    te.line(gap1, CX + 12, row1_bottom + 7,
            "事件订阅 / 发布 · OnEnable 订阅，OnDisable 退订，禁用 lambda", "regular", 14, GOLD)

    # ---- Core 横条 ----------------------------------------------------------
    core_y, core_h = row1_bottom + 38, 132  # 396..528
    card(d, LX0, core_y, LW, core_h, CARD_CORE, GOLD, radius=14, width=2)
    accent_bar(d, LX0 + 1, core_y + 16, 5, core_h - 32, GOLD)
    core_reg = te.region("Core 横条", LX0 + 22, core_y + 8, LX0 + LW - 18, core_y + core_h - 10)
    hb = te.line(core_reg, LX0 + 24, core_y + 10, "Core · 静态事件总线", "medium", 20, CREAM)
    te.line(core_reg, hb[2] + 10, core_y + 13, "无业务依赖 · 跨系统通信一律走 EventBus 静态类",
            "regular", 16, GOLD)

    chips = [
        ("EventBus", "订阅 OnEnable / 退订 OnDisable · 禁 lambda\n快照分发 · Domain Reload 自动清空", [478, 428, 350][0]),
        ("GameEvents", "全部 *Event 定义：readonly struct\n只带数据不带 GameObject 引用", [478, 428, 350][1]),
        ("StateMachine<T>", "通用状态机，战斗 / 任务流程复用，无业务依赖", [478, 428, 350][2]),
    ]
    chip_y, chip_h, chip_gap = core_y + 46, 72, 12
    cx0 = LX0 + 24
    for title, desc, cw in chips:
        d.rounded_rectangle([cx0, chip_y, cx0 + cw - 1, chip_y + chip_h - 1], radius=8,
                            fill=CHIP_BG, outline=BORDER, width=1)
        creg = te.region(f"Core·{title}", cx0 + 8, chip_y + 5, cx0 + cw - 8, chip_y + chip_h - 5)
        te.line(creg, cx0 + 12, chip_y + 6, title, "bold", 16, GOLD)
        te.wrapped(creg, cx0 + 12, chip_y + 29, cw - 24, desc, "regular", 14, SOFT,
                   line_height=18, max_lines=2)
        cx0 += cw + chip_gap
    core_bottom = core_y + core_h  # 526

    # ---- Core -> 逻辑层过渡 --------------------------------------------------
    gap2 = te.region("过渡·Core到逻辑层", LX0, core_bottom, LX0 + LW, core_bottom + 36)
    arrow_down(d, CX, core_bottom + 3, core_bottom + 33, GOLD, width=2, head=7)
    te.line(gap2, CX + 12, core_bottom + 7,
            "事件 / 方法调用 · 逻辑层只向 EventBus 发布结果，不直接互相引用", "regular", 14, GOLD)

    # ---- 逻辑层 -------------------------------------------------------------
    sec2 = te.region("逻辑层标题", LX0, core_bottom + 34, LX0 + LW, core_bottom + 66)
    lb = te.line(sec2, LX0, core_bottom + 38,
                 f"逻辑层 · Gameplay 模块 {len(LOGIC_ORDER)} 个 · {logic_total} 脚本", "bold", 20, GOLD)
    te.line(sec2, lb[2] + 12, core_bottom + 40,
            f"Runtime {stats.runtime_total} 脚本 = Core {core} + 逻辑 {logic_total} + UI {ui} + LLM {llm}（UI 属表现层，LLM 见右列）",
            "regular", 16, SOFT)

    mod_y0 = core_bottom + 70  # 596
    mod_h, mod_gap = 104, 12
    mod_widths = split_widths(LW, 4, mod_gap)
    for i, name in enumerate(LOGIC_ORDER):
        col, row = i % 4, i // 4
        x = LX0 + sum(mod_widths[:col]) + col * mod_gap
        y = mod_y0 + row * (mod_h + mod_gap)
        w = mod_widths[col]
        accent, desc = LOGIC_META[name]
        card(d, x, y, w, mod_h, CARD, BORDER, radius=12)
        accent_bar(d, x, y + 12, 5, mod_h - 24, accent)
        reg = te.region(f"逻辑模块·{name}", x + 18, y + 8, x + w - 12, y + mod_h - 8)
        te.line(reg, x + 18, y + 9, f"{name}（{rt.get(name, 0)}）", "bold", 18, CREAM)
        te.wrapped(reg, x + 18, y + 39, w - 30, desc, "regular", 14, SOFT, line_height=19, max_lines=2)
    logic_bottom = mod_y0 + 2 * mod_h + mod_gap  # 816

    # ---- 逻辑层 -> 底部过渡 --------------------------------------------------
    bottom_y = logic_bottom + 24
    gap3 = te.region("过渡·逻辑层到底部", LX0, logic_bottom, LX0 + LW, bottom_y)
    data_w = 620
    tools_x = LX0 + data_w + 14
    tools_w = LW - data_w - 14
    arrow_down(d, LX0 + data_w // 2, logic_bottom + 2, bottom_y - 2, TEAL, width=2, head=6)
    arrow_down(d, tools_x + tools_w // 2, logic_bottom + 2, bottom_y - 2, PURPLE, width=2, head=6)
    te.line(gap3, CX + 12, logic_bottom + 3, "配置读取 · 工具校验", "regular", 13, DIM)

    # ---- 底部：数据层 + 工具链 ----------------------------------------------
    bottom_h = 1036 - bottom_y
    # 数据层
    card(d, LX0, bottom_y, data_w, bottom_h, CARD, BORDER, radius=14)
    accent_bar(d, LX0, bottom_y + 16, 5, bottom_h - 32, TEAL)
    dreg = te.region("数据层卡片", LX0 + 22, bottom_y + 10, LX0 + data_w - 14, bottom_y + bottom_h - 12)
    db = te.line(dreg, LX0 + 22, bottom_y + 12, "数据层 · ScriptableObject 资产", "bold", 19, CREAM)
    te.line(dreg, db[2] + 4, bottom_y + 15, f"（{stats.data_total} 个）", "regular", 15, GOLD)
    d.line([(LX0 + 22, bottom_y + 44), (LX0 + data_w - 14, bottom_y + 44)], fill=SEP, width=1)
    data_items = [
        f"配置资产 {stats.data_total}：Character {dc} · Item {di} · NPC {dn} · Narrative {dng} · Quest {dq} · Skill {ds}",
        "ItemData · QuestData · NPCDialogueData · CharacterStatsData · SkillData",
        f"叙事图 {dng}：NG_DuskCourt_Endings · NG_Ruins_Guard · 4 份证词 · NG_Ruins_test",
        "节点 / 条件 / 动作：[Serializable] + [SerializeReference] 多态",
        "按稳定字符串 ID 引用；菜单 NE/Data/* 与 NarrativeEchoes/Presentation/*",
    ]
    te.bullets(dreg, LX0 + 22, bottom_y + 52, (LX0 + data_w - 14) - (LX0 + 22), data_items,
               "regular", 14, TEXT, line_height=23, max_lines_each=1, dot_color=TEAL)

    # 工具链
    card(d, tools_x, bottom_y, tools_w, bottom_h, CARD, BORDER, radius=14)
    accent_bar(d, tools_x, bottom_y + 16, 5, bottom_h - 32, PURPLE)
    treg = te.region("工具链卡片", tools_x + 22, bottom_y + 10, tools_x + tools_w - 14, bottom_y + bottom_h - 12)
    te.line(treg, tools_x + 22, bottom_y + 12,
            f"工具链 · Editor {stats.editor_total} 脚本 + Tests {stats.test_files} 文件 / {stats.test_cases} 例",
            "bold", 19, CREAM)
    d.line([(tools_x + 22, bottom_y + 44), (tools_x + tools_w - 14, bottom_y + 44)], fill=SEP, width=1)
    tool_items = [
        f"GraphView 叙事编辑器（NarrativeGraph {ng} 脚本）：节点编辑 / 连线 / 校验 / 保存",
        f"场景与资产 Builder（Presentation {pres} 脚本）：双入口重建 DuskCourt / TestPlayground",
        f"编辑器辅助 {ed_other} 脚本：程序集信息（AssemblyInfo）· 中文字体回退（ChineseFontFallbackSetup）",
        f"EditMode 测试 {stats.test_cases} 例（{stats.test_files} 文件 = {stats.test_files_with_cases} 测试 + 1 公共支撑）",
        "static_checks 3 项通过 · Build Profiles：Windows Release / Dev Sandbox",
    ]
    te.bullets(treg, tools_x + 22, bottom_y + 52, (tools_x + tools_w - 14) - (tools_x + 22), tool_items,
               "regular", 14, TEXT, line_height=23, max_lines_each=1, dot_color=PURPLE)

    # ---- 右列：LLM 旁路 -----------------------------------------------------
    dashed_v(d, LX0 + LW + 14, 146, 1038, (64, 78, 102))

    lh = te.region("LLM 旁路口径头", RX0, 142, RX0 + RW, 200)
    te.line(lh, RX0, 148, "LLM 旁路", "bold", 20, GOLD)
    te.line(lh, RX0, 176, "只读上下文 · 隔离边界 · 失败降级", "regular", 15, (198, 176, 134))
    # 右上角「只读」小标签
    pill = te.region("只读标签", RX0 + RW - 62, 150, RX0 + RW, 174)
    d.rounded_rectangle([RX0 + RW - 64, 150, RX0 + RW - 1, 173], radius=11, fill=GREEN_BG, outline=GREEN, width=1)
    te.line(pill, RX0 + RW - 32, 161, "只读", "medium", 13, GREEN, anchor="mm")

    chain = [
        ("AIInputPresenter · AIInputPanelView",
         "打开面板 · 输入法安全提交 · 逐字播放 · ESC 取消", GOLD, 78),
        ("AIInputSession · AIInputRequestRunner",
         "请求代次 / 取消 / 租约；过期回复不落地，切换 NPC 隔离", GOLD, 78),
        ("LLMDialogueService",
         "组装提示词 · 解析 · 每 NPC 6 轮记忆 · 失败走降级", PURPLE, 78),
        ("PromptBuilder + GameContextFormatter",
         "只读上下文：属性 / 背包 / 任务 / 剧情变量白名单", PURPLE, 78),
        ("DialogueHistory · LLMResponseParser",
         "历史 JSON 规范化 · 代码块提取 · 情绪 / 好感范围校验", TEAL, 78),
        ("LLMClient · HttpClient（async/await Task）",
         "可配置超时（默认 8s / 本地演示 30s）+ CancellationToken\n请求级取消 · 统一异常分类", TEAL, 98),
        ("Ollama / OpenAI 兼容服务",
         "本地 llm_config.json（不入库）；不可用 → FallbackDialogueProvider 本地回复", GREEN, 78),
    ]
    cy = 204
    chain_gap = 12
    for i, (title, desc, accent, h) in enumerate(chain):
        card(d, RX0, cy, RW, h, CARD, BORDER, radius=10)
        accent_bar(d, RX0, cy + 10, 4, h - 20, accent)
        reg = te.region(f"LLM·{i + 1}", RX0 + 16, cy + 6, RX0 + RW - 12, cy + h - 6)
        te.line(reg, RX0 + 18, cy + 8, title, "bold", 16, CREAM)
        max_lines = 3 if h >= 96 else 2
        te.wrapped(reg, RX0 + 18, cy + 32, RW - 18 - 14, desc, "regular", 14, SOFT,
                   line_height=19, max_lines=max_lines)
        if i < len(chain) - 1:
            arrow_down(d, RCX, cy + h, cy + h + chain_gap - 1, DIM, width=2, head=6)
        cy += h + chain_gap
    chain_bottom = cy - chain_gap  # 842

    # 安全边界
    safe_y = chain_bottom + 14  # 856
    safe_h = 1036 - safe_y
    card(d, RX0, safe_y, RW, safe_h, GREEN_BG, GREEN_LINE, radius=12, width=2)
    accent_bar(d, RX0 + 1, safe_y + 14, 5, safe_h - 28, GREEN)
    sreg = te.region("LLM 安全边界", RX0 + 20, safe_y + 8, RX0 + RW - 14, safe_y + safe_h - 8)
    te.line(sreg, RX0 + 22, safe_y + 10, "安全边界 · 旁路隔离约束", "bold", 17, GREEN)
    safe_items = [
        "AI 回复不写任务 / 背包 / 属性 / 剧情变量，旁路只读",
        "AI 对话不发 DialogueClosedEvent，关闭走 DialogueAbortedEvent",
        "密钥只存本地 StreamingAssets/llm_config.json，不写入代码库",
        "LLMConfig 校验超时 1–120s；超时 / 断网 / 解析失败转本地备用回复",
    ]
    te.bullets(sreg, RX0 + 22, safe_y + 42, (RX0 + RW - 14) - (RX0 + 22), safe_items,
               "regular", 13, TEXT, line_height=18, gap=3, max_lines_each=2, dot_color=GREEN)

    # ---- 页脚 ---------------------------------------------------------------
    ftr = te.region("页脚", 48, 1040, 1872, 1076)
    te.line(ftr, 48, 1048,
            "统计口径：仓库实测 Assets/_Project/Scripts · Tests/Editor · Data（由 scripts/media/generate_portfolio_images.py 生成）",
            "regular", 13, DIM)
    te.line(ftr, 1872, 1048,
            f"Runtime {stats.runtime_total} · Editor {stats.editor_total} · Tests {stats.test_files} 文件 / {stats.test_cases} 例 · Data {stats.data_total} 资产",
            "regular", 13, DIM, anchor="ra")

    # ---- 结束前全量断言并保存 ------------------------------------------------
    te.verify()
    out_path.parent.mkdir(parents=True, exist_ok=True)
    img.save(out_path, optimize=True)
    return te


# ---------------------------------------------------------------------------
# 三结局横拼图
# ---------------------------------------------------------------------------
def build_triptych(root: Path, out_path: Path) -> TextEngine:
    media = root / "docs" / "media"
    panels = [
        ("封存核心 · 1/3", media / "extra" / "06_ending_seal_1of3.png"),
        ("重启回声 · 2/3", media / "extra" / "06_ending_restart_2of3.png"),
        ("共述回声 · 3/3", media / "06_ending_summary.png"),
    ]

    img = Image.new("RGB", (TRIP_W, TRIP_H), BG)
    d = ImageDraw.Draw(img)
    fill_grid(d, TRIP_W, TRIP_H)
    fonts = FontSet(root)
    te = TextEngine(d, fonts)

    # ---- 页眉 ---------------------------------------------------------------
    hdr = te.region("页眉", 40, 14, 1880, 72)
    accent_bar(d, 40, 25, 6, 36, GOLD, radius=2)
    tb = te.line(hdr, 60, 18, "三种结局", "bold", 34, CREAM)
    te.line(hdr, tb[2] + 18, 35, "回响核心的三幕收束 · Three Endings of DuskCourt", "regular", 17, SOFT)
    te.line(hdr, 1880, 36, "封存 / 重启 / 共述 · 三幕见证 3/3", "medium", 16, GOLD, anchor="ra")

    # ---- 三张卡片 -----------------------------------------------------------
    margin_x, gap = 40, 14
    card_w = (TRIP_W - margin_x * 2 - gap * 2) // 3          # 604
    card_y, card_h = 84, 608                                  # 84..692
    img_h = 552
    label_h = card_h - img_h                                  # 56
    for i, (label, src) in enumerate(panels):
        x0 = margin_x + i * (card_w + gap)
        if not src.is_file():
            raise FileNotFoundError(f"缺少结局截图：{src}")
        with Image.open(src) as im:
            im = im.convert("RGB")
            sw, sh = im.size
            crop_w = int(round(sh * card_w / img_h))
            if crop_w > sw:
                raise LayoutError(f"源图 {src.name} 宽度不足以裁出 {card_w}x{img_h} 的卡片")
            left = max(0, min(sw - crop_w, sw // 2 - crop_w // 2))
            frame = im.crop((left, 0, left + crop_w, sh)).resize((card_w, img_h), Image.LANCZOS)
        img.paste(frame, (x0, card_y))

        # 底部细黑金标签条
        bar_y = card_y + img_h
        d.rectangle([x0, bar_y, x0 + card_w - 1, card_y + card_h - 1], fill=(10, 13, 20))
        d.line([(x0, bar_y), (x0 + card_w - 1, bar_y)], fill=(150, 122, 70), width=1)
        reg = te.region(f"结局标签{i + 1}", x0 + 14, bar_y + 6, x0 + card_w - 14, card_y + card_h - 6)
        te.line(reg, x0 + card_w // 2, bar_y + label_h // 2 + 1, label, "bold", 27, GOLD, anchor="mm")

        # 1px 金色细边框
        d.rectangle([x0, card_y, x0 + card_w - 1, card_y + card_h - 1], outline=(146, 118, 66), width=1)

    te.verify()
    out_path.parent.mkdir(parents=True, exist_ok=True)
    img.save(out_path, optimize=True)
    return te


# ---------------------------------------------------------------------------
# 入口
# ---------------------------------------------------------------------------
def _report(name: str, path: Path, te: TextEngine, stats: RepoStats) -> None:
    with Image.open(path) as im:
        w, h = im.size
    counts = te.verify()
    total = sum(counts.values())
    print(f"[OK] {name}: {path}  {w}x{h}  {path.stat().st_size / 1024:.1f} KB")
    print(f"     文本边界检查：{total} 段文本全部位于所属卡片 padding 内，0 溢出")
    for region_name, n in counts.items():
        print(f"       - {region_name}: {n}")
    if name == "架构图":
        print(f"     实测口径：Runtime {stats.runtime_total} / Editor {stats.editor_total} / "
              f"Tests {stats.test_files} 文件 {stats.test_cases} 例 / Data {stats.data_total} 资产")


def main() -> int:
    parser = argparse.ArgumentParser(description="生成《叙事回响》作品集核心图片")
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2],
                        help="仓库根目录（默认按脚本位置推断）")
    parser.add_argument("--media-dir", type=Path, default=None,
                        help="输出目录（默认 <root>/docs/media）")
    parser.add_argument("--only", choices=("all", "arch", "triptych"), default="all")
    parser.add_argument("--stats", action="store_true", help="只打印仓库实测统计，不生成图片")
    args = parser.parse_args()

    root = args.root.resolve()
    media = (args.media_dir or (root / "docs" / "media")).resolve()
    stats = collect_stats(root)
    print(f"仓库实测：Runtime {stats.runtime_total} {stats.runtime} / Editor {stats.editor_total} "
          f"{stats.editor}+root{stats.editor_root} / Tests {stats.test_files} 文件 {stats.test_cases} 例 / "
          f"Data {stats.data_total} {stats.data}")
    if args.stats:
        return 0

    try:
        fonts = FontSet(root)
        print(f"字体：{fonts.description}")
        if args.only in ("all", "arch"):
            te = build_architecture(root, media / "07_architecture.png", stats)
            _report("架构图", media / "07_architecture.png", te, stats)
        if args.only in ("all", "triptych"):
            te = build_triptych(root, media / "06_endings_triptych.png")
            _report("三结局横拼图", media / "06_endings_triptych.png", te, stats)
    except (LayoutError, FileNotFoundError, RuntimeError) as exc:
        print(f"[FAIL] {exc}", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
