#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Localization regression guard (stdlib only, zero external deps).

Usage:
    python scripts/check_i18n.py [--repo <repo_root>]

Checks:
  1) Strings/zh-CN/Resources.resw and Strings/en-US/Resources.resw have identical key sets,
     no duplicate <data name>, and no empty en-US values.
  2) Every static 2-arg L("Key", "中文fallback") / F("Key", "中文fallback", ...) literal key
     (including LocalizationService.L / F and qualified variants) exists in BOTH resw files.
     Single-argument L("...") calls (local wrapper helpers like WidgetPicker) are ignored on purpose.
  3) Every XAML l:Uids.Uid / x:Uid resolves to concrete property-suffixed resource keys
     (e.g. Uid.Text / Uid.Content, or exact dotted key when Uid itself contains a dot),
     preventing bare-key Uids that silently never update TextBlock.Text / Control.Content.
"""

from __future__ import annotations

import argparse
import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path


def find_app_dir(repo: Path) -> Path:
    candidate = repo / "TubaWinUi3.WinUI3"
    if (candidate / "Strings" / "zh-CN" / "Resources.resw").exists():
        return candidate
    if (repo / "Strings" / "zh-CN" / "Resources.resw").exists():
        return repo
    raise SystemExit(f"[i18n-check] Cannot locate Strings/zh-CN/Resources.resw under {repo}")


def read_resw(path: Path):
    tree = ET.parse(path)
    names = []
    values = {}
    for d in tree.getroot().findall("data"):
        n = d.attrib.get("name", "")
        names.append(n)
        values[n] = d.findtext("value") or ""
    seen = set()
    dups = sorted({n for n in names if n in seen or seen.add(n)})
    return values, dups


def iter_source_files(root: Path, exts: tuple[str, ...]):
    skip_dirs = {".git", "bin", "obj", "node_modules", ".vs"}
    for p in sorted(root.rglob("*")):
        if any(part in skip_dirs or part.startswith("_backup") for part in p.parts):
            continue
        if p.is_file() and p.suffix.lower() in exts:
            yield p


def tokenize_csharp(src: str):
    """Minimal C# lexer returning (kind, raw, val, start) for string/punct/ident tokens.

    Handles regular strings, verbatim strings (@"..."), raw strings (\"\"\"...\"\"\"),
    interpolated strings ($\"...\" / @$\"...\" / $\"\"\"...\"\"\", marked kind='interp'),
    char literals, line/block comments.
    """
    toks = []
    i, n = 0, len(src)
    while i < n:
        c = src[i]
        if c.isspace():
            i += 1
            continue
        if src.startswith("//", i):
            j = src.find("\n", i)
            i = n if j < 0 else j + 1
            continue
        if src.startswith("/*", i):
            j = src.find("*/", i + 2)
            i = n if j < 0 else j + 2
            continue
        # Raw / interpolated raw strings
        m_raw = re.match(r'(\$*)("""+)', src[i:])
        if m_raw:
            dollars = len(m_raw.group(1))
            quotes = m_raw.group(2)
            body_start = i + m_raw.end()
            end_seq = quotes
            j = src.find(end_seq, body_start)
            end = n if j < 0 else j + len(end_seq)
            val = src[body_start: (j if j >= 0 else n)]
            toks.append(("interp" if dollars else "string", src[i:end], val, i))
            i = end
            continue
        # Verbatim or interpolated-verbatim strings
        if src.startswith('$@"', i) or src.startswith('@"$', i) or src.startswith('@"', i):
            verb = True
            interp = "$" in src[i : i + 3]
            qpos = src.find('"', i)
            j = qpos + 1
            out = []
            while j < n:
                if src[j] == '"':
                    if j + 1 < n and src[j + 1] == '"':
                        out.append('"')
                        j += 2
                        continue
                    j += 1
                    break
                out.append(src[j])
                j += 1
            toks.append(("interp" if interp else "string", src[i:j], "".join(out), i))
            i = j
            continue
        if c == '"':
            j = i + 1
            out = []
            while j < n:
                ch = src[j]
                if ch == "\\" and j + 1 < n:
                    esc = src[j + 1]
                    mapping = {"n": "\n", "r": "\r", "t": "\t", '"': '"', "\\": "\\", "0": "\0", "'": "'", "a": "\a", "b": "\b", "f": "\f", "v": "\v"}
                    if esc == "u" and j + 5 < n:
                        try:
                            out.append(chr(int(src[j + 2 : j + 6], 16)))
                            j += 6
                            continue
                        except ValueError:
                            pass
                    out.append(mapping.get(esc, esc))
                    j += 2
                    continue
                if ch == '"':
                    j += 1
                    break
                out.append(ch)
                j += 1
            toks.append(("string", src[i:j], "".join(out), i))
            i = j
            continue
        if c == "'":
            j = i + 1
            while j < n:
                if src[j] == "\\":
                    j += 2
                    continue
                if src[j] == "'":
                    j += 1
                    break
                j += 1
            toks.append(("char", src[i:j], src[i:j], i))
            i = j
            continue
        if (c.isascii() and c.isalpha()) or c == "_":
            m = re.match(r"[A-Za-z_][A-Za-z0-9_]*", src[i:])
            s = m.group(0)
            toks.append(("ident", s, s, i))
            i += len(s)
            continue
        toks.append(("punct", c, c, i))
        i += 1
    return toks


def eval_concat_str(toks):
    strs = []
    expect_str = True
    for x in toks:
        if expect_str:
            if x[0] == "string":
                strs.append(x[2])
                expect_str = False
            else:
                return None
        else:
            if x[0] == "punct" and x[1] == "+":
                expect_str = True
            else:
                return None
    return "".join(strs) if strs and not expect_str else None


def find_static_lf_keys(src: str):
    """Find literal keys of L("key", ...) / F("key", ...) calls: yields set of (key, fallback_or_None)."""
    toks = tokenize_csharp(src)
    keys = set()
    for idx, t in enumerate(toks):
        if t[0] != "ident" or t[1] not in ("L", "F"):
            continue
        j = idx + 1
        if j >= len(toks) or toks[j][1] != "(":
            continue
        j += 1
        args = [[]]
        depth = 1
        while j < len(toks) and depth > 0:
            tk = toks[j]
            if tk[0] == "punct":
                if tk[1] in "([{":
                    depth += 1
                elif tk[1] in ")]}":
                    depth -= 1
                    if depth == 0:
                        break
                elif tk[1] == "," and depth == 1:
                    args.append([])
                    j += 1
                    continue
            args[-1].append(tk)
            j += 1
        if len(args) < 2:
            continue
        a0 = args[0]
        fb = None
        if len(args) >= 2 and len(args[1]) == 1 and args[1][0][0] == "string":
            fb = args[1][0][2]
        if len(a0) == 1 and a0[0][0] == "string":
            keys.add((a0[0][2], fb))
        else:
            s = eval_concat_str(a0)
            if s:
                keys.add((s, fb))
    return keys


UID_RE = re.compile(r'<([A-Za-z0-9_.:]+)\b[^>]*?(?:l:Uids\.Uid|x:Uid)="([^"]+)"[^>]*>', re.S)


def main() -> int:
    parser = argparse.ArgumentParser(description="TubaWinUi3 localization regression checks")
    parser.add_argument("--repo", default=None, help="Repository root (defaults to parent of scripts/)")
    parser.add_argument("--skip-source-keys", action="store_true", help="Skip C# static L()/F() key check")
    args = parser.parse_args()

    repo = Path(args.repo).resolve() if args.repo else Path(__file__).resolve().parent.parent
    app = find_app_dir(repo)
    zh_resw = app / "Strings" / "zh-CN" / "Resources.resw"
    en_resw = app / "Strings" / "en-US" / "Resources.resw"
    zh, zh_dups = read_resw(zh_resw)
    en, en_dups = read_resw(en_resw)

    errors = []
    zh_keys, en_keys = set(zh), set(en)
    only_zh = sorted(zh_keys - en_keys)
    only_en = sorted(en_keys - zh_keys)
    empty_en = sorted(k for k in en_keys if not (en.get(k) or "").strip())

    print(f"zh-CN keys: {len(zh)} | en-US keys: {len(en)}")
    if zh_dups:
        errors.append(f"Duplicate <data name> in zh-CN ({len(zh_dups)}): {zh_dups[:10]}")
    if en_dups:
        errors.append(f"Duplicate <data name> in en-US ({len(en_dups)}): {en_dups[:10]}")
    if only_zh:
        errors.append(f"Keys only in zh-CN ({len(only_zh)}): {only_zh[:20]}")
    if only_en:
        errors.append(f"Keys only in en-US ({len(only_en)}): {only_en[:20]}")
    if empty_en:
        errors.append(f"Empty values in en-US ({len(empty_en)}): {empty_en[:20]}")

    # Uid suffix checks
    uid_bad = []
    uid_total = 0
    en_keys_list = sorted(en_keys)
    for p in iter_source_files(app, (".xaml",)):
        txt = p.read_text(encoding="utf-8-sig", errors="replace")
        rel = p.relative_to(app)
        for m in UID_RE.finditer(txt):
            uid = m.group(2)
            uid_total += 1
            if "." in uid:
                # l:Uids.Uid="Base.Prop" supplies explicit PropProperty, so a bare "Base" key in dictionary[base] also works.
                base = uid.split(".", 1)[0]
                has_prop_key = (base in en_keys and bool((en.get(base) or "").strip())) or any(k.startswith(base + ".") for k in en_keys_list)
            else:
                base = uid
                has_prop_key = any(k.startswith(base + ".") for k in en_keys_list)
            if not has_prop_key:
                ln = txt.count("\n", 0, m.start()) + 1
                uid_bad.append(f"{rel}:{ln} uid='{uid}'")
    print(f"XAML Uid attributes checked: {uid_total} | without property-suffixed key: {len(uid_bad)}")
    if uid_bad:
        errors.append(f"XAML Uid missing property suffix keys ({len(uid_bad)}): {uid_bad[:20]}")

    # Static C# L()/F() literal keys check
    if not args.skip_source_keys:
        missing_static = {}
        total_static = set()
        for p in iter_source_files(app, (".cs",)):
            src = p.read_text(encoding="utf-8-sig", errors="replace")
            ks = find_static_lf_keys(src)
            rel = str(p.relative_to(app))
            is_hw_prefixed = ("partial class HardwareDetailPage" in src and "ResPrefix" in src and not p.name.endswith(".Localization.cs"))
            for k, fb in ks:
                total_static.add(k)
                if k in en_keys and k in zh_keys:
                    continue
                # Local L() wrapper in HardwareDetailPage prepends ResPrefix ("HwDetail_"); LWithPrefix may also
                # fall back to an unprefixed key ONLY when its zh-CN value equals the caller's Chinese fallback.
                full = ("HwDetail_" + k) if is_hw_prefixed else k
                if full in en_keys and full in zh_keys and full != k:
                    continue
                if is_hw_prefixed and k not in (None, "") and "." not in k and fb is not None:
                    if k in zh_keys and zh.get(k) == fb and k in en_keys and (en.get(k) or "").strip():
                        continue
                missing_static.setdefault(full, []).append(rel)
        print(f"Static 2-arg L/F literal keys found: {len(total_static)} | missing from resw: {len(missing_static)}")
        if missing_static:
            sample = [f"{k} ({v[0]})" for k in sorted(missing_static)[:25]]
            errors.append(f"Static L/F literal keys missing from resw ({len(missing_static)}): {sample}")

    # Bare Chinese switch-arm labels on core shell/settings pages (e.g. 'Status => "已开启"')
    switch_zh = []
    sw_re = re.compile(r'=>\s*"([^"]*[\u4e00-\u9fff][^"]*)"')
    for pat_dir, pat_name in ((app / "Pages", "SettingsPage*.cs"), (app, "MainWindow*.cs")):
        if not pat_dir.is_dir():
            continue
        for p in pat_dir.glob(pat_name):
            if p.name.endswith(".Localization.cs"):
                continue
            src = p.read_text(encoding="utf-8-sig", errors="replace")
            for ln, line in enumerate(src.splitlines(), 1):
                s = line.strip()
                if s.startswith("//"):
                    continue
                m = sw_re.search(line)
                if m and "L(" not in line and "F(" not in line:
                    switch_zh.append(f"{p.relative_to(app)}:{ln} '{m.group(1)}'")
    print(f"Bare Chinese switch-arm strings in SettingsPage/MainWindow: {len(switch_zh)}")
    if switch_zh:
        errors.append(f"Unlocalized Chinese switch-arm strings ({len(switch_zh)}): {switch_zh[:15]}")

    if errors:
        print("\n[i18n-check] FAILED:")
        for e in errors:
            print("  - " + e)
        return 1

    print("\n[i18n-check] ALL CHECKS PASSED")
    return 0


if __name__ == "__main__":
    sys.exit(main())
