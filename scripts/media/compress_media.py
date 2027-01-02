#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把 docs/media 下的 PNG 批量转换为更小的 WebP，并打印前后体积对比表。

安全约定：
    * 只读取原 PNG，绝不覆盖、重命名或删除任何 PNG；
    * 输出写入独立目录（默认 docs/media/webp/，保留 extra/ 子目录结构）；
    * 默认参数：最大宽度 1600px、WebP quality=84、method=6。

用法：
    python scripts/media/compress_media.py
    python scripts/media/compress_media.py --dry-run                 # 只评估，不落盘
    python scripts/media/compress_media.py --max-width 1600 --quality 84
    python scripts/media/compress_media.py --report docs/media/webp_report.md
"""

from __future__ import annotations

import argparse
import io
import sys
import unicodedata
from pathlib import Path

try:
    from PIL import Image
except ImportError:  # pragma: no cover
    sys.exit("缺少 Pillow：请先执行 python -m pip install pillow")


def collect_pngs(media: Path) -> list:
    """收集 docs/media/*.png 与 docs/media/extra/*.png（不递归其它目录）。"""
    files = sorted(media.glob("*.png"))
    extra = media / "extra"
    if extra.is_dir():
        files += sorted(extra.glob("*.png"))
    return files


def human_size(num: int) -> str:
    if num >= 1024 * 1024:
        return f"{num / 1048576:.2f} MB"
    if num >= 1024:
        return f"{num / 1024:.0f} KB"
    return f"{num} B"


def disp_width(text: str) -> int:
    """按终端显示宽度计算（中文等全角字符占 2 列）。"""
    return sum(2 if unicodedata.east_asian_width(c) in "WF" else 1 for c in text)


def pad(text: str, width: int, align: str = "left") -> str:
    gap = max(0, width - disp_width(text))
    if align == "right":
        return " " * gap + text
    return text + " " * gap


def convert_one(src: Path, media: Path, out_dir: Path, max_width: int, quality: int, dry_run: bool) -> dict:
    before = src.stat().st_size
    with Image.open(src) as im:
        im.load()
        src_dim = im.size
        has_alpha = "A" in im.getbands()
        img = im.convert("RGBA" if has_alpha else "RGB")
    if img.width > max_width:
        new_h = max(1, round(img.height * max_width / img.width))
        img = img.resize((max_width, new_h), Image.LANCZOS)
    buf = io.BytesIO()
    img.save(buf, format="WEBP", quality=quality, method=6)
    data = buf.getvalue()

    rel = src.relative_to(media)
    dst = (out_dir / rel).with_suffix(".webp")
    if not dry_run:
        dst.parent.mkdir(parents=True, exist_ok=True)
        dst.write_bytes(data)
    return {
        "rel": rel.as_posix(),
        "dst": dst,
        "before": before,
        "after": len(data),
        "src_dim": src_dim,
        "dst_dim": img.size,
    }


def print_table(rows: list) -> None:
    headers = ["源文件", "原始大小", "WebP 大小", "体积变化", "尺寸"]
    body = []
    for r in rows:
        delta = (r["after"] - r["before"]) / r["before"] * 100 if r["before"] else 0.0
        dim = f"{r['src_dim'][0]}x{r['src_dim'][1]}"
        if r["dst_dim"] != r["src_dim"]:
            dim += f" → {r['dst_dim'][0]}x{r['dst_dim'][1]}"
        body.append([r["rel"], human_size(r["before"]), human_size(r["after"]), f"{delta:+.1f}%", dim])

    widths = [max(disp_width(h), *(disp_width(b[i]) for b in body)) for i, h in enumerate(headers)]
    sep = "  "
    print(sep.join(pad(h, widths[i]) for i, h in enumerate(headers)))
    print(sep.join("-" * widths[i] for i in range(len(headers))))
    for b in body:
        print(sep.join([pad(b[0], widths[0]), pad(b[1], widths[1], "right"),
                        pad(b[2], widths[2], "right"), pad(b[3], widths[3], "right"), b[4]]))


def main() -> int:
    parser = argparse.ArgumentParser(description="把 docs/media 下的 PNG 转为 WebP 并输出体积对比")
    parser.add_argument("--media-dir", type=Path, default=Path(__file__).resolve().parents[2] / "docs" / "media")
    parser.add_argument("--out-dir", type=Path, default=None, help="WebP 输出目录（默认 <media>/webp）")
    parser.add_argument("--max-width", type=int, default=1600)
    parser.add_argument("--quality", type=int, default=84)
    parser.add_argument("--dry-run", action="store_true", help="只估算体积，不写任何文件")
    parser.add_argument("--report", type=Path, default=None, help="可选：把对比表另存为 Markdown")
    args = parser.parse_args()

    media = args.media_dir.resolve()
    out_dir = (args.out_dir or (media / "webp")).resolve()
    if not media.is_dir():
        print(f"[FAIL] 找不到素材目录：{media}", file=sys.stderr)
        return 2
    pngs = collect_pngs(media)
    if not pngs:
        print(f"[FAIL] {media} 下没有 PNG 文件", file=sys.stderr)
        return 2

    rows = []
    for src in pngs:
        rows.append(convert_one(src, media, out_dir, args.max_width, args.quality, args.dry_run))

    print(f"素材目录：{media}")
    print(f"输出目录：{out_dir}（{'仅评估，未写入' if args.dry_run else '已写入 WebP，原 PNG 未改动'}）")
    print(f"参数：最大宽度 {args.max_width}px · quality={args.quality} · method=6\n")
    print_table(rows)

    total_before = sum(r["before"] for r in rows)
    total_after = sum(r["after"] for r in rows)
    saved = (1 - total_after / total_before) * 100 if total_before else 0.0
    print(f"\n合计 {len(rows)} 个文件：{human_size(total_before)} → {human_size(total_after)}（{-saved:+.1f}%，节省 {human_size(total_before - total_after)}）")
    print("\n原始 PNG 保持原样：README 内联展示使用 docs/media/webp/ 压缩版，点击图片打开 PNG 原图；原 PNG 未删除。")

    if args.report:
        lines = [
            "| 源文件 | 原始大小 | WebP 大小 | 体积变化 | 尺寸 |",
            "|---|---:|---:|---:|---|",
        ]
        for r in rows:
            delta = (r["after"] - r["before"]) / r["before"] * 100 if r["before"] else 0.0
            dim = f"{r['src_dim'][0]}×{r['src_dim'][1]}"
            if r["dst_dim"] != r["src_dim"]:
                dim += f" → {r['dst_dim'][0]}×{r['dst_dim'][1]}"
            lines.append(f"| `{r['rel']}` | {human_size(r['before'])} | {human_size(r['after'])} | {delta:+.1f}% | {dim} |")
        lines.append(f"| **合计（{len(rows)} 个）** | **{human_size(total_before)}** | **{human_size(total_after)}** | **{-saved:+.1f}%** | |")
        lines.append("")
        lines.append(f"> 参数：最大宽度 {args.max_width}px · WebP quality={args.quality} · method=6；"
                     f"输出目录 `{out_dir.relative_to(media.parent.parent).as_posix() if out_dir.is_relative_to(media.parent.parent) else out_dir}`；原 PNG 未改动；"
                     f"README 内联展示引用压缩版，点击图片打开原 PNG。")
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text("\n".join(lines) + "\n", encoding="utf-8")
        print(f"报告已写入：{args.report}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
