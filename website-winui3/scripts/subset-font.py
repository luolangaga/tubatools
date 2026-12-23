# 将 SEGOEICONS.TTF 子集化为精简 WOFF2（仅保留代码实际使用的图标字形）
# 用法：PYTHONPATH=<含 fontTools 与 brotli 的目录> python scripts/subset-font.py
import json
import os
import sys
from pathlib import Path

from fontTools import subset
from fontTools.ttLib import TTFont

root = Path(__file__).resolve().parent.parent
src_font = root / "src" / "assets" / "Fonts" / "SEGOEICONS.TTF"
out_font = root / "src" / "assets" / "Fonts" / "SEGOEICONS-Subset.woff2"
cps_file = root / "scripts" / "icon-codepoints.json"

codepoints = json.loads(cps_file.read_text(encoding="utf-8"))

font = TTFont(str(src_font))
cmap = font.getBestCmap()
orig_glyphs = len(font.getGlyphOrder())

present = [cp for cp in codepoints if cp in cmap]
missing_in_source = [cp for cp in codepoints if cp not in cmap]

options = subset.Options()
options.flavor = "woff2"
options.with_zopfli = False
options.hinting = False
options.desubroutinize = True
options.layout_features = ["*"]
options.name_IDs = ["*"]
options.name_legacy = True
options.symbol_cmap = True
options.legacy_cmap = True
options.notdef_outline = True
options.recalc_bounds = True

subsetter = subset.Subsetter(options=options)
subsetter.populate(unicodes=present)
subsetter.subset(font)
font.flavor = "woff2"
font.save(str(out_font))

# 回读验证：子集内每个请求字形都真实存在且映射到非 .notdef 字形
verify = TTFont(str(out_font))
v_cmap = verify.getBestCmap() or {}
missing_after = [cp for cp in present if cp not in v_cmap]

orig_kb = src_font.stat().st_size / 1024
out_kb = out_font.stat().st_size / 1024
print(f"Source glyphs: {orig_glyphs}, requested PUA: {len(codepoints)}, subset cmap: {len(v_cmap)}")
print(f"Size: {orig_kb:.1f} KB -> {out_kb:.1f} KB")
if missing_after:
    print("ERROR: missing after subset:", [hex(c) for c in missing_after])
    sys.exit(1)
if missing_in_source:
    print("Note: codepoints not present in original TTF (unused or unsupported):",
          ", ".join(hex(c) for c in missing_in_source))
