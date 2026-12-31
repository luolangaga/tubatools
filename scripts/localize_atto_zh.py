#!/usr/bin/env python3
"""ATTO Disk Benchmark 5.0.3 简体中文资源本地化脚本（可复现，纯标准库）。

背景（issue #310）：内置 ATTO 在工具库更新中从 4.0 简体中文版被替换成了 5.0.3 官方英文原版，
官方 5.x 仅内嵌英文资源，没有内置语言切换配置。本脚本直接基于官方 5.0.3 EXE：
  1. 保留全部机器码（.text）、图标、光标、位图、Manifest 等不变；
  2. 将菜单（RT_MENU）、对话框（RT_DIALOG）、字符串表（RT_STRING）、下拉框列表（自定义资源 #240）
     替换为简体中文（术语沿用旧 4.0 中文版，修正旧版个别漏译与标点）；
  3. 将代码内 ANSI 提示/动态标签（.rdata 中以 SetWindowTextA/MessageBoxA 使用的字符串）
     按 GBK 原位覆盖（严格断言长度不超过原字符串，NUL 补齐，不移动任何指针）；
  4. 本地化 VERSIONINFO 为简体中文块（080404B0），文件版本号保持 5.0.3.0；
  5. 剥离因修改而失效的官方 Authenticode 签名表（旧中文版同样无签名，避免“签名被篡改”提示）。

用法：
  python scripts/localize_atto_zh.py --input <官方5.0.3.exe> --output <输出.exe>
  python scripts/localize_atto_zh.py --verify <已本地化.exe>

依赖：仅 Python 3 标准库；写 PE 资源使用 Windows kernel32 UpdateResourceW（需在 Windows 执行）。
"""

from __future__ import annotations

import argparse
import collections
import ctypes
import hashlib
import os
import re
import struct
import sys
from pathlib import Path

OFFICIAL_503_SHA256 = "9411f72af1f63224d1edf9b01413303a078eed633cd8f2126ac9ec8445de29da"
SOURCE_LANG = 1033  # 保持原资源语言 ID，确保英文/中文系统都能按默认回退找到资源

# ---------------------------------------------------------------------------
# .rdata ANSI 字符串原位替换：(RVA, 原 ASCII 字符串, 中文)
# 运行时通过 ...A API（GBK 代码页 936）直接显示，必须 <= 原字节长度。
# ---------------------------------------------------------------------------
RDATA_ANSI_MAP = [
    (0x281064, "Memory allocation failed.", "内存分配失败。"),
    (0x2810C4, "ATTO Disk Benchmark", "ATTO 磁盘基准测试"),
    (0x285394, "<< Description >>", "<< 说明 >>"),
    (0x285538, "Invalid .bmk file version.\nPlease use files created by version 3.00 or later.", "无效的 .bmk 文件版本。\n请使用 3.00 或更高版本创建的文件。"),
    (0x285588, "Invalid .bmk file version.\nThis file was created by a newer version of ATTO Disk Benchmark.", "无效的 .bmk 文件版本。\n此文件由更新版本的 ATTO 磁盘基准测试创建。"),
    (0x2855E4, "Unexpected file format.", "意外的文件格式。"),
    (0x285610, "Please save test results as\nBenchmark Results (*.bmk)", "请将测试结果保存为\n基准测试结果 (*.bmk)"),
    (0x285600, "Invalid file.", "无效文件。"),
    (0x285648, "Failed to save results.", "保存结果失败。"),
    (0x285660, "Unable to allocate write memory.", "无法分配写入内存。"),
    (0x285684, "Unable to allocate read memory.", "无法分配读取内存。"),
    (0x2856A4, "Unable to load test pattern.", "无法加载测试模式。"),
    (0x2856C4, "Cannot open file benchtst.$$$.", "无法打开文件 benchtst.$$$。"),
    (0x2856E4, "CreateEvent failed.", "创建事件失败。"),
    (0x2856F8, "Unable to write file.", "无法写入文件。"),
    (0x285C78, "Error(s) on write file, code %ld (0x%08lx).", "写入文件出错，代码 %ld (0x%08lx)。"),
    (0x285CA4, "Error(s) on read file, code %ld (0x%08lx).", "读取文件出错，代码 %ld (0x%08lx)。"),
    (0x285CD0, "Testing stopped due to error detection.", "检测到错误，测试已停止。"),
    (0x285CF8, "No errors detected.", "未检测到错误。"),
    (0x285D0C, "Testing completed sucessfully.", "测试成功完成。"),
    (0x285D2C, "Testing stopped by user.", "测试已被用户停止。"),
    (0x285D48, "Testing stopped by Disk Benchmark due to error detection.", "磁盘基准测试检测到错误，测试已停止。"),
    (0x285D8C, "Start", "开始"),
    (0x285D94, "Cancel", "取消"),
    (0x285D9C, "Benchmark in progress...", "基准测试正在进行中..."),
    (0x285DC0, "Starting transfer size is less than drive's sector size.  It has been adjusted.", "起始传输大小小于驱动器的扇区大小，已自动调整。"),
    (0x285E28, "Transfer Rate - IO/s", "传输速率 - IO/s"),
    (0x285E40, " (Thousands)", " (千)"),
    (0x285E50, " (Millions)", " (百万)"),
    (0x285E5C, " (Billions)", " (十亿)"),
    (0x285E68, " (Trillions)", " (万亿)"),
    (0x285E78, "Transfer Rate - MiB/s", "传输速率 - MiB/s"),
    (0x285E90, "Transfer Rate - GiB/s", "传输速率 - GiB/s"),
    (0x285EA8, "Transfer Rate - TiB/s", "传输速率 - TiB/s"),
    (0x285EC0, "Transfer Rate - MB/s", "传输速率 - MB/s"),
    (0x285ED8, "Transfer Rate - GB/s", "传输速率 - GB/s"),
    (0x285EF0, "Transfer Rate - TB/s", "传输速率 - TB/s"),
    (0x285F08, "You have selected too small a scale for the displayed data.", "所选比例太小，无法显示当前数据。"),
    (0x285F54, "Could not open log file.", "无法打开日志文件。"),
    (0x286074, "R&un Continuously for:", "持续运行(&U):"),
    (0x28608C, "R&un Continuously", "持续运行(&U)"),
    (0x2860B8, "Drive (", "磁盘 ("),
    (0x2860C4, " is not a network share.", " 不是网络共享路径。"),
    (0x2860F0, "Path ", "路径 "),
    (0x2860F8, " Information will be loaded.", " 的信息将被加载。"),
    (0x286118, " Test aborted.", " 测试已中止。"),
    (0x286128, "Unable to create image.", "无法创建图像。"),
    (0x286164, "Export Image", "导出图像"),
    (0x286178, "Unable to save image.", "无法保存图像。"),
    (0x286190, " You may not have permission to use this resource.", " 您可能没有访问此资源的权限。"),
    (0x2861C4, " is not accessible.", " 不可访问。"),
    (0x286248, "Initializing test file...", "正在初始化测试文件..."),
    (0x285FDC, "Transfer Size:\tBuffer Index:\tExpected Value:\tActual Value:\r\n", "传输大小:\t缓冲区索引:\t预期值:\t实际值:\r\n"),
    (0x28603C, "Running %s....\r\n%s\r\n", "运行 %s....\r\n%s\r\n"),
    (0x286054, "Errors have been logged to\r\n%s", "错误已记录到\r\n%s"),
    (0x286FE8, " - ATTO Disk Benchmark ", " - ATTO 磁盘基准测试 "),
    (0x2871B0, "Auto", "自动"),
]

# 菜单项：(原 ID，ID 为 None 的弹出菜单用原文匹配) -> 新文本（None 表示不改）
MENU_TEXT_BY_ID = {
    57600: "新建(&N)\tCtrl+N",
    57601: "打开(&O)...\tCtrl+O",
    57603: "保存(&S)\tCtrl+S",
    57604: "另存为(&A)...",
    32794: "导出图像(&E)...\tCtrl+E",
    32797: "比例因子(&F)...",
    57616: "最近的文件",
    57665: "退出(&X)",
    57667: "帮助主题(&H)",
    57664: "关于 ATTO 磁盘基准测试(&A)...",
}
MENU_POPUP_TEXT = {
    "&File": "文件(&F)",
    "&Help": "帮助(&H)",
}

# 对话框标题：(dlgId, 原标题) -> 新标题
DIALOG_TITLES = {
    (100, "About ATTO Disk Benchmark"): "关于 ATTO 磁盘基准测试",
    (130, "Scale Factor"): "比例因子",
    (147, "Data Integrity Errors"): "数据完整性错误",
    (30721, "New"): "新建",
}

# 对话框控件：(dlgId, 控件序号, 期望原文) -> (新文本, 新 rect 或 None)
# 序号与原文双重校验；rect 为 [x, y, cx, cy]，仅在中文标签需要额外宽度且右侧有空隙时微调。
DIALOG_CONTROLS = {
    (100, 2, "Copyright © 1994-2018  ATTO Technology, Inc."): ("版权所有 1994-2018  ATTO 科技公司", None),
    (100, 3, "OK"): ("确定", None),
    (100, 4, "Disk Benchmark"): ("磁盘基准测试", None),

    (101, 0, "&Drive:"): ("驱动器(&D):", [3, 6, 52, 8]),
    (101, 3, "I/O Si&ze:"): ("传输大小(&Z):", [3, 22, 53, 8]),
    (101, 5, "&to"): ("到", [111, 22, 11, 8]),
    (101, 7, "&File Size:"): ("文件大小(&F):", [3, 38, 53, 8]),
    (101, 9, "Test &Pattern:"): ("测试模式(&P):", [3, 54, 53, 8]),
    (101, 11, "R&un Continuously for:"): ("持续运行(&U):", None),
    (101, 13, "&minutes"): ("分钟(&M)", [227, 55, 34, 8]),
    (101, 14, "Di&rect I/O"): ("直接传输(&R)", [265, 6, 56, 10]),
    (101, 15, "Bypass &Write Cache"): ("绕过写入缓存(&W)", None),
    (101, 16, "&Verify Data"): ("校验数据(&V)", None),
    (101, 17, "&Queue Depth:"): ("队列深度(&Q):", [265, 55, 49, 8]),
    (101, 20, "Initializing Benchmark..."): ("初始化基准测试中...", None),
    (101, 22, "&Start"): ("开始(&S)", None),
    (101, 23, "Test Results"): ("测试结果", None),
    (101, 99, "Transfer Rate - MB/s"): ("传输速率 - MB/s", None),
    (101, 101, "Write"): ("写入", None),
    (101, 102, "Read"): ("读取", None),
    (101, 103, "Write"): ("写入", None),
    (101, 104, "Read"): ("读取", None),
    (101, 106, "Units:"): ("单位:", [258, 311, 21, 8]),

    (130, 0, "Full Scale Value:"): ("满标值:", None),
    (130, 2, "OK"): ("确定", None),
    (130, 3, "Cancel"): ("取消", None),

    (147, 0, "&OK"): ("确定(&O)", None),
    (147, 1, "&Log to File"): ("记录到文件(&L)", [135, 118, 64, 14]),
    (147, 2, "The following errors occurred during testing:"): ("测试过程中出现以下错误:", None),
    (147, 3, "I/O Size:"): ("传输大小:", [7, 16, 34, 8]),
    (147, 4, "Buffer Index:"): ("缓冲区索引:", [71, 16, 44, 8]),
    (147, 5, "Expected Value:"): ("预期值:", None),
    (147, 6, "Actual Value:"): ("实际值:", None),

    (30721, 0, "&New "): ("新建(&N)", None),
    (30721, 2, "OK"): ("确定", None),
    (30721, 3, "Cancel"): ("取消", None),
    (30721, 4, "&Help"): ("帮助(&H)", None),
}

# 字符串表中需要覆盖/修正的条目；其余沿用旧 4.0 中文版的同名 ID 翻译
# 注意 ID 128（文档模板）：第 5 段 .bmk 扩展名与第 6 段注册表 ProgID "Bench32.Document"
# 必须保持原样，否则会影响 .bmk 文件关联注册（旧 4.0 汉化误写成了 Bench32.文件）。
STRING_OVERRIDES = {
    128: "ATTO 磁盘基准测试\n\nATTO 磁盘基准测试\n基准测试结果 (*.bmk)\n.bmk\nBench32.Document\n基准测试文档",
    57345: "要获取帮助，请按 F1",
    61710: "此程序链接到文件 %Ts 时缺少导出项 %Ts。此计算机上的 %Ts 版本可能不兼容。",
    62181: "这些自动保存文件的保存时间比当前打开的文档更新，包含程序关闭前的未保存更改。",
    62184: "恢复自动保存的文件\n打开自动保存的版本，而不是显式保存的版本",
}

PLACEHOLDER_DIGITS = {"0000000", "123456789000", "X.XX.X", "...", "00000000"}


# ---------------------------------------------------------------------------
# 基础二进制读取工具
# ---------------------------------------------------------------------------
def read_u16(b: bytes, pos: int) -> int:
    return struct.unpack_from("<H", b, pos)[0]


def read_cstr_u16(b: bytes, pos: int) -> tuple[str, int]:
    end = pos
    while end + 2 <= len(b):
        if b[end] == 0 and b[end + 1] == 0:
            return b[pos:end].decode("utf-16-le"), end + 2
        end += 2
    raise ValueError(f"UTF-16 字符串未在 {pos} 处终止")


def align4(n: int) -> int:
    return (n + 3) & ~3


# ---------------------------------------------------------------------------
# RT_MENU (type 4)：标准非 EX MENUITEMTEMPLATE
# ---------------------------------------------------------------------------
def parse_menu(data: bytes):
    wver, cb_hdr = struct.unpack_from("<HH", data, 0)
    assert wver == 0, f"仅支持标准菜单模板，当前 wVersion={wver}"
    pos = 4 + cb_hdr

    def parse_items(p: int):
        items = []
        while True:
            item_start = p
            flags = read_u16(data, p)
            p += 2
            is_popup = bool(flags & 0x10)
            is_end = bool(flags & 0x80)
            mid = None
            id_start = p
            if not is_popup:
                mid = read_u16(data, p)
                p += 2
            text_start = p
            text, p = read_cstr_u16(data, p)
            node = {
                "flags": flags,
                "id": mid,
                "text": text,
                "prefix": data[item_start:text_start],  # flags + 可选 ID 原样保留
                "children": None,
            }
            if is_popup:
                node["children"], p = parse_items(p)
            node["suffix"] = b""  # 子项递归已包含终止位，终止由 flags & MF_END 决定
            items.append(node)
            if is_end:
                return items, p

    items, end = parse_items(pos)
    assert end == len(data), f"菜单解析长度不一致: {end} != {len(data)}"
    return data[: 4 + cb_hdr], items


def serialize_menu_items(items: list) -> bytes:
    out = bytearray()
    for it in items:
        out += it["prefix"]
        out += it["text"].encode("utf-16-le") + b"\x00\x00"
        if it["children"] is not None:
            out += serialize_menu_items(it["children"])
    return bytes(out)


def serialize_menu(header: bytes, items: list) -> bytes:
    return header + serialize_menu_items(items)


# ---------------------------------------------------------------------------
# RT_DIALOG (type 5)：支持 DIALOGEX 与标准 DLGTEMPLATE，精确记录字符串与 rect 位置
# ---------------------------------------------------------------------------
def read_ord_or_str(b: bytes, pos: int):
    v = read_u16(b, pos)
    if v == 0:
        return None, pos + 2
    if v == 0xFFFF:
        return ("#ord", read_u16(b, pos + 2)), pos + 4
    return read_cstr_u16(b, pos)


def parse_dialog(data: bytes):
    w1, w2 = struct.unpack_from("<HH", data, 0)
    is_ex = w2 == 0xFFFF
    if is_ex:
        style = struct.unpack_from("<I", data, 12)[0]
        pos = 26
    else:
        style = struct.unpack_from("<I", data, 0)[0]
        pos = 18
    menu, pos = read_ord_or_str(data, pos)
    cls, pos = read_ord_or_str(data, pos)
    title_start = pos
    title, pos = read_cstr_u16(data, pos)
    title_end = pos
    if style & 0x40:  # DS_SETFONT
        if is_ex:
            # pointsize, weight, italic, charset
            pos += 6
        else:
            pos += 2
        _, pos = read_cstr_u16(data, pos)
    header_end = pos

    cdit = read_u16(data, 16 if is_ex else 8)
    controls = []
    for _ in range(cdit):
        start = align4(pos)
        p = start
        if is_ex:
            cid = struct.unpack_from("<I", data, p + 20)[0]
            rect_off = p + 12
            p += 24
        else:
            cid = read_u16(data, p + 16)
            rect_off = p + 8
            p += 18
        cls_s, p = read_ord_or_str(data, p)
        ctext_start = p
        tv = read_u16(data, p)
        if tv == 0xFFFF:
            text = ("#ord", read_u16(data, p + 2))
            p += 4
        else:
            text, p = read_cstr_u16(data, p)
        ctext_end = p
        extra = read_u16(data, p)
        p += 2 + extra
        controls.append({
            "start": start,
            "id": cid,
            "rect_off": rect_off,
            "text_start": ctext_start,
            "text_end": ctext_end,
            "end": p,
            "text": text,
            "rect": list(struct.unpack_from("<hhhh", data, rect_off)),
            "new_text": None,
            "new_rect": None,
        })
        pos = p
    assert pos == len(data), f"对话框解析末尾不一致: {pos} != {len(data)}"
    return {
        "is_ex": is_ex,
        "title": title,
        "title_start": title_start,
        "title_end": title_end,
        "header_end": header_end,
        "controls": controls,
        "new_title": None,
    }


def serialize_dialog(data: bytes, d: dict) -> bytes:
    out = bytearray()
    out += data[: d["title_start"]]
    out += (d["new_title"] if d["new_title"] is not None else d["title"]).encode("utf-16-le") + b"\x00\x00"
    out += data[d["title_end"] : d["header_end"]]
    for c in d["controls"]:
        aligned = align4(len(out))
        out += b"\x00" * (aligned - len(out))
        assert aligned + (c["text_start"] - c["start"]) <= len(data)
        # 控件固定头部（含 rect）
        item = bytearray(data[c["start"] : c["text_start"]])
        if c["new_rect"] is not None:
            base = c["rect_off"] - c["start"]
            struct.pack_into("<hhhh", item, base, *c["new_rect"])
        out += item
        t = c["new_text"] if c["new_text"] is not None else c["text"]
        if isinstance(t, tuple):
            assert t[0] == "#ord" and c["new_text"] is None
            out += struct.pack("<HH", 0xFFFF, t[1])
        else:
            out += t.encode("utf-16-le") + b"\x00\x00"
        # 尾部 creationData（extraCount + extra bytes）
        out += data[c["text_end"] : c["end"]]
    return bytes(out)


# ---------------------------------------------------------------------------
# RT_STRING (type 6)：每块 16 条长度前缀 UTF-16 字符串
# ---------------------------------------------------------------------------
def parse_string_block(data: bytes) -> list[str]:
    pos = 0
    out = []
    for _ in range(16):
        ln = read_u16(data, pos)
        pos += 2
        out.append(data[pos : pos + ln * 2].decode("utf-16-le"))
        pos += ln * 2
    assert pos == len(data), f"字符串表块长度不一致: {pos} != {len(data)}"
    return out


def serialize_string_block(strings: list[str]) -> bytes:
    assert len(strings) == 16
    out = bytearray()
    for s in strings:
        enc = s.encode("utf-16-le")
        out += struct.pack("<H", len(s)) + enc
    return bytes(out)


# ---------------------------------------------------------------------------
# 自定义资源 #240：记录 (a:u16, b0:u8, c0:u8, len:u32, bytes) 顺序拼接，末尾 0x0000 结束
# 字符串内容为 ANSI（GBK），len 包含末尾 NUL。
# ---------------------------------------------------------------------------
def parse_240(data: bytes):
    pos = 0
    records = []
    while pos < len(data):
        a = read_u16(data, pos)
        if a == 0:
            assert pos + 2 == len(data), "#240 终止符后存在多余字节"
            return records, pos + 2
        b0, c0, ln = struct.unpack_from("<BBI", data, pos + 2)
        pos += 8
        raw = data[pos : pos + ln]
        pos += ln
        assert raw.endswith(b"\x00"), f"#240 记录 {a} 字符串未以 NUL 结尾"
        s = raw[:-1].decode("gbk")
        records.append({"a": a, "b0": b0, "c0": c0, "s": s})
    raise AssertionError("#240 缺少末尾 0x0000 终止符")


def serialize_240(records: list) -> bytes:
    out = bytearray()
    for r in records:
        body = r["s"].encode("gbk") + b"\x00"
        out += struct.pack("<HBBI", r["a"], r["b0"], r["c0"], len(body)) + body
    out += b"\x00\x00"
    return bytes(out)


# ---------------------------------------------------------------------------
# RT_VERSION (type 16)：VS_VERSION_INFO 递归结构
# ---------------------------------------------------------------------------
def parse_ver_node(b: bytes, pos: int):
    w_len, w_val_len, w_type = struct.unpack_from("<HHH", b, pos)
    key, key_end = read_cstr_u16(b, pos + 6)
    val_off = align4(key_end)
    if w_type == 1:
        val_bytes = w_val_len * 2
    else:
        val_bytes = w_val_len
    val_end = val_off + val_bytes
    node_end = pos + w_len
    value = b[val_off:val_end]
    children = []
    cpos = align4(val_end)
    while cpos + 6 <= node_end:
        cw = read_u16(b, cpos)
        if cw == 0:
            break
        child, cend = parse_ver_node(b, cpos)
        children.append(child)
        cpos = align4(cend)
    return {
        "w_type": w_type,
        "key": key,
        "value": value,
        "w_val_len": w_val_len,
        "children": children,
        "orig_len": w_len,
    }, node_end


def serialize_ver_node(node: dict) -> bytes:
    key_enc = node["key"].encode("utf-16-le") + b"\x00\x00"
    body = bytearray(struct.pack("<HHH", 0, node["w_val_len"], node["w_type"]) + key_enc)
    body += b"\x00" * (align4(len(body)) - len(body))
    body += node["value"]
    if node["children"]:
        body += b"\x00" * (align4(len(body)) - len(body))
        for i, child in enumerate(node["children"]):
            body += serialize_ver_node(child)
            if i < len(node["children"]) - 1:
                body += b"\x00" * (align4(len(body)) - len(body))
    # wLength 不包含最后一个子节点（或 value）之后的对齐填充；由调用方在拼接下一个兄弟前补齐
    out_len = len(body)
    struct.pack_into("<H", body, 0, out_len)
    return bytes(body)


# ---------------------------------------------------------------------------
# Win32 资源读取与写回
# ---------------------------------------------------------------------------
def write_pe_resources(exe_path: str, updates: dict):
    k32 = ctypes.windll.kernel32
    k32.BeginUpdateResourceW.argtypes = [ctypes.c_wchar_p, ctypes.c_bool]
    k32.BeginUpdateResourceW.restype = ctypes.c_void_p
    k32.UpdateResourceW.argtypes = [
        ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p,
        ctypes.c_ushort, ctypes.c_void_p, ctypes.c_uint32,
    ]
    k32.UpdateResourceW.restype = ctypes.c_bool
    k32.EndUpdateResourceW.argtypes = [ctypes.c_void_p, ctypes.c_bool]
    k32.EndUpdateResourceW.restype = ctypes.c_bool

    handle = k32.BeginUpdateResourceW(exe_path, False)
    if not handle:
        raise OSError(ctypes.get_last_error(), "BeginUpdateResourceW 失败")
    try:
        for (rtype, name_id, lang), payload in updates.items():
            buf = ctypes.create_string_buffer(payload, len(payload))
            ok = k32.UpdateResourceW(handle, ctypes.c_void_p(rtype), ctypes.c_void_p(name_id), lang, buf, len(payload))
            if not ok:
                raise OSError(ctypes.get_last_error(), f"UpdateResourceW 失败 type={rtype} name={name_id}")
    except Exception:
        k32.EndUpdateResourceW(handle, True)
        raise
    if not k32.EndUpdateResourceW(handle, False):
        raise OSError(ctypes.get_last_error(), "EndUpdateResourceW 失败")


# ---------------------------------------------------------------------------
# 翻译构建（含格式占位符与换行数强校验）
# ---------------------------------------------------------------------------
TOKEN_RE = re.compile(
    r"%Ts|%[1-9](?!\d)|%(?:\d+\$)?[-+#0 ]*\d*(?:\.\d+)?(?:hh|h|ll|l|L|I64|I32|I)?[diuxXfFeEgGaAcspn%]"
)


def format_tokens(s: str) -> collections.Counter:
    return collections.Counter(TOKEN_RE.findall(s))


def polish_zh_punctuation(zh: str) -> str:
    """保守润色旧 4.0 中文串的标点：不触碰 % 占位符、.bmk、扩展名与版本号。"""
    # 修正 i/o 大小写（只在非占位符文本中）
    zh = zh.replace("i/o", "I/O")
    # 句末或汉字后的半角句点 -> 句号（不匹配 %Ts 内部、.bmk、小数）
    zh = re.sub(r"(?<=[\u4e00-\u9fff])\.(?=$|[\s\u4e00-\u9fff])", "。", zh)
    zh = re.sub(r"(?<=%[1-9Tsdl])\.(?=$|\s|[\u4e00-\u9fff])", "。", zh)
    # 汉字之间或汉字后的半角逗号 -> 逗号全角
    zh = re.sub(r"(?<=[\u4e00-\u9fff]),(?=\S|$)", "，", zh)
    zh = re.sub(r"(?<=%[1-9Tsdl]),(?=[\u4e00-\u9fff])", "，", zh)
    # 中文语境问号 -> 全角
    zh = re.sub(r"(?<=[\u4e00-\u9fff])\?", "？", zh)
    zh = zh.replace("%1?", "%1？")
    # 仅在汉字后紧邻 '(' 且属于中文注释语境时转全角括号（跳过 *.bmk 等文件名括号）
    return zh


def build_string_translator(new_en: dict[int, str], old_zh: dict[int, str]):
    mapping = {}
    for sid, en in sorted(new_en.items()):
        if not en:
            continue
        zh = STRING_OVERRIDES.get(sid, old_zh.get(sid))
        if not zh:
            raise ValueError(f"字符串 ID {sid} 缺少中文翻译: {en!r}")
        if sid not in STRING_OVERRIDES:
            zh = polish_zh_punctuation(zh)
        if zh.count("\n") != en.count("\n"):
            raise ValueError(f"字符串 {sid} 换行数不一致: en={en!r} zh={zh!r}")
        en_tokens = format_tokens(en)
        zh_tokens = format_tokens(zh)
        if en_tokens != zh_tokens:
            raise ValueError(f"字符串 {sid} 格式占位符不一致: en={en_tokens} zh={zh_tokens} ({zh!r})")
        mapping[sid] = zh
    return mapping


# ---------------------------------------------------------------------------
# PE 辅助：RVA 映射、.rdata 原位补丁、剥离签名、重算 PE CheckSum
# ---------------------------------------------------------------------------
def pe_sections(b: bytes):
    pe = struct.unpack_from("<I", b, 0x3C)[0]
    num_sec = read_u16(b, pe + 6)
    opt_size = read_u16(b, pe + 20)
    sec_off = pe + 24 + opt_size
    secs = {}
    for i in range(num_sec):
        o = sec_off + i * 40
        name = b[o : o + 8].rstrip(b"\x00").decode("ascii")
        vsize, vaddr, rawsize, rawptr = struct.unpack_from("<IIII", b, o + 8)
        secs[name] = (vaddr, vsize, rawptr, rawsize)
    return pe, opt_size, secs


def rva_to_off(secs, rva: int) -> int:
    for vaddr, vsize, rawptr, rawsize in secs.values():
        if vaddr <= rva < vaddr + max(vsize, rawsize):
            return rawptr + (rva - vaddr)
    raise ValueError(f"RVA 不在任何节内: {hex(rva)}")


def apply_rdata_ansi_patches(b: bytearray, secs):
    for rva, en, zh in RDATA_ANSI_MAP:
        off = rva_to_off(secs, rva)
        en_bytes = en.encode("ascii") + b"\x00"
        assert bytes(b[off : off + len(en_bytes)]) == en_bytes, f"RVA {hex(rva)} 原字符串不匹配: {en!r}"
        zh_bytes = zh.encode("gbk") + b"\x00"
        assert len(zh_bytes) <= len(en_bytes), (
            f"中文 ANSI 超长 ({len(zh_bytes)} > {len(en_bytes)})，拒绝覆盖指针后续数据: {en!r} -> {zh!r}"
        )
        if "%" in en:
            assert format_tokens(en) == format_tokens(zh), f"格式符不一致: {en} -> {zh}"
        padded = zh_bytes + b"\x00" * (len(en_bytes) - len(zh_bytes))
        b[off : off + len(en_bytes)] = padded


def compute_pe_checksum(data: bytes, csum_offset: int) -> int:
    # 标准 PE CheckSum 算法（按 16 位字累加进位）
    buf = bytearray(data)
    struct.pack_into("<I", buf, csum_offset, 0)
    if len(buf) % 2:
        buf += b"\x00"
    checksum = 0
    for i in range(0, len(buf), 2):
        checksum += buf[i] | (buf[i + 1] << 8)
        checksum = (checksum & 0xFFFF) + (checksum >> 16)
        checksum = (checksum & 0xFFFF) + (checksum >> 16)
    checksum += len(data)
    return checksum


def strip_authenticode_and_fix_checksum(b: bytes) -> bytes:
    pe, _, secs = pe_sections(b)
    opt = pe + 24
    magic = read_u16(b, opt)
    dd = opt + (112 if magic == 0x20B else 96)
    cert_off, cert_size = struct.unpack_from("<II", b, dd + 4 * 8)
    max_sec_end = max((rawptr + rawsize for _, _, rawptr, rawsize in secs.values()), default=0)
    out = bytearray(b)
    # 清零 DataDirectory[IMAGE_DIRECTORY_ENTRY_SECURITY]
    struct.pack_into("<II", out, dd + 4 * 8, 0, 0)
    if cert_off and cert_size and cert_off < len(out):
        # UpdateResource 可能已将签名表从文件体移除；若仍在且位于所有节之后，则安全截断
        if cert_off >= max_sec_end and cert_off + cert_size <= len(out):
            out = out[:cert_off]
        elif cert_off >= max_sec_end and cert_off + cert_size == len(out):
            out = out[:cert_off]
        elif cert_off < max_sec_end:
            raise ValueError(f"签名表偏移落在节数据内，拒绝截断: cert={cert_off}, max_sec_end={max_sec_end}")
    struct.pack_into("<I", out, opt + 64, 0)
    struct.pack_into("<I", out, opt + 64, compute_pe_checksum(bytes(out), opt + 64))
    return bytes(out)


# ---------------------------------------------------------------------------
# 主流程：生成与校验
# ---------------------------------------------------------------------------
def localize(input_path: Path, output_path: Path):
    raw = input_path.read_bytes()
    digest = hashlib.sha256(raw).hexdigest()
    if digest != OFFICIAL_503_SHA256:
        raise ValueError(f"输入 EXE SHA256 不匹配官方 ATTO 5.0.3 ({digest})，为安全起见中止")

    _, _, secs = pe_sections(raw)

    # 1. 读全部待改资源（字符串表块通过 EnumResourceNamesW 完整枚举，不漏高编号块如 3585/3841）
    wanted = {
        4: [128],
        5: [100, 101, 130, 147, 30721, 30734],
        16: [1],
        240: [101],
    }
    k32 = ctypes.windll.kernel32
    k32.LoadLibraryExW.argtypes = [ctypes.c_wchar_p, ctypes.c_void_p, ctypes.c_uint32]
    k32.LoadLibraryExW.restype = ctypes.c_void_p
    k32.FreeLibrary.argtypes = [ctypes.c_void_p]
    k32.FindResourceExW.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_ushort]
    k32.FindResourceExW.restype = ctypes.c_void_p
    k32.LoadResource.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
    k32.LoadResource.restype = ctypes.c_void_p
    k32.LockResource.argtypes = [ctypes.c_void_p]
    k32.LockResource.restype = ctypes.c_void_p
    k32.SizeofResource.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
    k32.SizeofResource.restype = ctypes.c_uint32

    ENUMRESNAMEPROC = ctypes.WINFUNCTYPE(
        ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p
    )

    def enum_string_blocks(hmod) -> list[int]:
        found = []

        @ENUMRESNAMEPROC
        def _cb(h_module, lp_type, lp_name, l_param):
            val = lp_name or 0
            if val < 0x10000:  # 序数资源 ID
                found.append(int(val))
            return True

        k32.EnumResourceNamesW.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ENUMRESNAMEPROC, ctypes.c_void_p]
        k32.EnumResourceNamesW.restype = ctypes.c_bool
        if not k32.EnumResourceNamesW(hmod, ctypes.c_void_p(6), _cb, None):
            raise OSError(ctypes.get_last_error(), "EnumResourceNamesW(RT_STRING) 失败")
        return sorted(found)

    hmod = k32.LoadLibraryExW(str(input_path), None, 0x22)
    if not hmod:
        raise OSError("无法加载原 EXE 资源")
    wanted[6] = enum_string_blocks(hmod)
    assert len(wanted[6]) >= 20, f"字符串表块枚举数量异常: {wanted[6]}"
    resources = {}
    try:
        for rtype, name_ids in wanted.items():
            for nid in name_ids:
                hri = k32.FindResourceExW(hmod, ctypes.c_void_p(rtype), ctypes.c_void_p(nid), SOURCE_LANG)
                if not hri:
                    continue  # 字符串表块允许不存在
                hd = k32.LoadResource(hmod, hri)
                ptr = k32.LockResource(hd)
                sz = k32.SizeofResource(hmod, hri)
                resources[(rtype, nid, SOURCE_LANG)] = ctypes.string_at(ptr, sz)
    finally:
        k32.FreeLibrary(hmod)

    for key in [(4, 128, SOURCE_LANG), (5, 101, SOURCE_LANG), (16, 1, SOURCE_LANG), (240, 101, SOURCE_LANG)]:
        assert key in resources, f"缺少关键资源 {key}"

    # 2. 解析字符串表（新版英文 + 旧版中文术语表）
    new_en_strings = {}
    new_blocks = {}
    for (rtype, nid, lang), data in list(resources.items()):
        if rtype != 6:
            continue
        arr = parse_string_block(data)
        new_blocks[nid] = (arr, data)
        for i, s in enumerate(arr):
            sid = (nid - 1) * 16 + i
            if s:
                new_en_strings[sid] = s

    # 内置旧 4.0 中文版字符串表术语（ID -> 中文），运行时无需依赖旧 EXE 文件
    old_zh_strings = load_legacy_zh_strings()
    str_map = build_string_translator(new_en_strings, old_zh_strings)

    updates = {}

    # 3. 菜单：序列化往返验证后替换文本
    m_hdr, m_items = parse_menu(resources[(4, 128, SOURCE_LANG)])
    assert serialize_menu(m_hdr, m_items) == resources[(4, 128, SOURCE_LANG)], "菜单往返序列化非逐字节一致"

    def walk_menu(items):
        for it in items:
            if it["children"] is not None:
                assert it["text"] in MENU_POPUP_TEXT, f"未知弹出菜单: {it['text']!r}"
                it["text"] = MENU_POPUP_TEXT[it["text"]]
                walk_menu(it["children"])
            elif it["id"] in MENU_TEXT_BY_ID:
                it["text"] = MENU_TEXT_BY_ID[it["id"]]
    walk_menu(m_items)
    updates[(4, 128, SOURCE_LANG)] = serialize_menu(m_hdr, m_items)

    # 4. 对话框
    seen_ctrl_keys = set()
    for (rtype, nid, lang), data in list(resources.items()):
        if rtype != 5:
            continue
        d = parse_dialog(data)
        assert serialize_dialog(data, d) == data, f"对话框 #{nid} 往返序列化非逐字节一致"
        for (did, expect_title), zh_title in DIALOG_TITLES.items():
            if did == nid:
                assert d["title"] == expect_title, f"对话框 #{nid} 原标题不匹配: {d['title']!r}"
                d["new_title"] = zh_title
        for idx, c in enumerate(d["controls"]):
            for (did, cidx, expect_text), (zh_text, new_rect) in DIALOG_CONTROLS.items():
                if did == nid and cidx == idx:
                    assert c["text"] == expect_text, f"对话框 #{nid} 控件 #{idx} 原文不匹配: {c['text']!r}"
                    c["new_text"] = zh_text
                    c["new_rect"] = new_rect
                    seen_ctrl_keys.add((did, cidx, expect_text))
        if any(c["new_text"] is not None for c in d["controls"]) or d["new_title"] is not None:
            updates[(5, nid, lang)] = serialize_dialog(data, d)

    missing_ctrls = set(DIALOG_CONTROLS.keys()) - seen_ctrl_keys
    assert not missing_ctrls, f"部分目标控件未匹配: {missing_ctrls}"

    # 5. 字符串表
    for bid, (arr, data) in new_blocks.items():
        changed = False
        for i in range(16):
            sid = (bid - 1) * 16 + i
            if sid in str_map:
                arr[i] = str_map[sid]
                changed = True
        if changed:
            payload = serialize_string_block(arr)
            # 往返校验：把中文替换回原英文（等长概念由解析器保证）后序列化应等于原始数据
            orig_arr = parse_string_block(data)
            assert serialize_string_block(orig_arr) == data, f"字符串表块 {bid} 往返不一致"
            updates[(6, bid, SOURCE_LANG)] = payload

    # 6. 自定义下拉资源 #240（仅翻译测试模式的增量/减量/随机）
    r240 = resources[(240, 101, SOURCE_LANG)]
    records, _ = parse_240(r240)
    assert serialize_240(records) == r240, "#240 往返序列化非逐字节一致"
    combo_map = {"Increment": "增量", "Decrement": "减量", "Random": "随机"}
    seen_combo = set()
    for r in records:
        if r["a"] == 1014 and r["s"] in combo_map:
            r["s"] = combo_map[r["s"]]
            seen_combo.add(r["s"])
    assert len(seen_combo) == 3
    updates[(240, 101, SOURCE_LANG)] = serialize_240(records)

    # 7. VERSIONINFO（中文 080404B0，保留数字版本号 5.0.3.0）
    vdata = resources[(16, 1, SOURCE_LANG)]
    vnode, _ = parse_ver_node(vdata, 0)
    assert serialize_ver_node(vnode) == vdata, "VERSIONINFO 往返序列化非逐字节一致"
    vnode["children"] = localize_version_node(vnode["children"])
    updates[(16, 1, SOURCE_LANG)] = serialize_ver_node(vnode)

    # 8. 先复制到输出路径（做 .rdata 原位补丁），再写资源，最后剥离失效签名并重算 CheckSum
    buf = bytearray(raw)
    apply_rdata_ansi_patches(buf, secs)
    tmp_out = output_path.with_suffix(output_path.suffix + ".building")
    try:
        tmp_out.write_bytes(bytes(buf))
        write_pe_resources(str(tmp_out), updates)
        final_bytes = strip_authenticode_and_fix_checksum(tmp_out.read_bytes())
        tmp_out.write_bytes(final_bytes)
        tmp_out.replace(output_path)
    finally:
        if tmp_out.exists():
            tmp_out.unlink()

    report = verify_localized(output_path)
    print(f"[OK] 已生成简体中文 ATTO 5.0.3: {output_path}")
    print(f"     大小={output_path.stat().st_size} SHA256={hashlib.sha256(output_path.read_bytes()).hexdigest()}")
    print(f"     文件版本={report['file_version']} 文件描述={report['file_description']} 更新资源项={len(updates)}")


def localize_version_node(nodes: list) -> list:
    out = []
    for node in nodes:
        node = dict(node)
        if node["key"] == "Translation":
            # (0x0804 中文简体, 1200 Unicode) -> little-endian bytes 04 08 B0 04
            node["value"] = struct.pack("<HH", 0x0804, 1200)
            node["w_val_len"] = 4
        elif node["key"].lower() == "040904b0":
            node["key"] = "080404b0"
        elif node["key"] in ("FileDescription", "ProductName"):
            s = "ATTO 磁盘基准测试"
            node["value"] = s.encode("utf-16-le") + b"\x00\x00"
            node["w_val_len"] = len(s) + 1
        elif node["key"] == "LegalCopyright":
            # 注意：© 不在 GBK 编码表中，中文 ANSI 程序读取后会显示为 '?'，故沿用旧 4.0 中文版的“版权所有 ...”写法
            s = "版权所有 1994-2026 ATTO 科技公司"
            node["value"] = s.encode("utf-16-le") + b"\x00\x00"
            node["w_val_len"] = len(s) + 1
        node["children"] = localize_version_node(node["children"])
        out.append(node)
    return out


def load_legacy_zh_strings() -> dict[int, str]:
    """旧 4.0 中文版字符串表（从当前仓库历史或预置 JSON 读取）。"""
    data = LEGACY_ZH_STRINGS
    return {int(k): v for k, v in data.items()}


def verify_localized(exe_path: Path) -> dict:
    import subprocess

    if not exe_path.is_file():
        raise FileNotFoundError(exe_path)
    raw = exe_path.read_bytes()
    pe, _, secs = pe_sections(raw)
    opt = pe + 24
    dd = opt + (112 if read_u16(raw, opt) == 0x20B else 96)
    cert_off, cert_size = struct.unpack_from("<II", raw, dd + 4 * 8)
    assert cert_off == 0 and cert_size == 0, "本地化文件仍残留失效的 Authenticode 签名目录"

    # 通过 PowerShell / .NET 读取版本信息（系统 ACP 936 下确认）
    ps = (
        f"$v = (Get-Item -LiteralPath '{str(exe_path).replace(chr(39), chr(39)*2)}').VersionInfo; "
        "Write-Output $v.FileVersion; Write-Output $v.FileDescription; Write-Output $v.Language; Write-Output $v.ProductVersion"
    )
    proc = subprocess.run(["powershell", "-NoProfile", "-Command", ps], capture_output=True, text=True, encoding="utf-8")
    lines = [l.strip() for l in proc.stdout.splitlines() if l.strip()]
    if len(lines) < 4 or not lines[0].startswith("5.0.3"):
        raise AssertionError(f"版本信息校验失败: {lines} stderr={proc.stderr}")

    # 直接校验资源二进制内容
    res = {}
    k32 = ctypes.windll.kernel32
    k32.LoadLibraryExW.argtypes = [ctypes.c_wchar_p, ctypes.c_void_p, ctypes.c_uint32]
    k32.LoadLibraryExW.restype = ctypes.c_void_p
    k32.FindResourceExW.argtypes = [ctypes.c_void_p, ctypes.c_void_p, ctypes.c_void_p, ctypes.c_ushort]
    k32.FindResourceExW.restype = ctypes.c_void_p
    k32.LoadResource.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
    k32.LoadResource.restype = ctypes.c_void_p
    k32.LockResource.argtypes = [ctypes.c_void_p]
    k32.LockResource.restype = ctypes.c_void_p
    k32.SizeofResource.argtypes = [ctypes.c_void_p, ctypes.c_void_p]
    k32.SizeofResource.restype = ctypes.c_uint32
    hmod = k32.LoadLibraryExW(str(exe_path), None, 0x22)
    if not hmod:
        raise AssertionError("无法 LoadLibraryExW 加载本地化 EXE（PE 结构损坏）")
    try:
        targets = [(4, 128), (5, 100), (5, 101), (5, 130), (5, 147), (16, 1), (240, 101)]
        for t, n in targets:
            hri = k32.FindResourceExW(hmod, ctypes.c_void_p(t), ctypes.c_void_p(n), SOURCE_LANG)
            if not hri:
                raise AssertionError(f"找不到资源 {t}/{n}")
            sz = k32.SizeofResource(hmod, hri)
            ptr = k32.LockResource(k32.LoadResource(hmod, hri))
            res[(t, n)] = ctypes.string_at(ptr, sz)
    finally:
        k32.FreeLibrary(hmod)

    _, m_items = parse_menu(res[(4, 128)])
    flat = []
    def _flat(items):
        for it in items:
            flat.append(it["text"])
            if it["children"] is not None:
                _flat(it["children"])
    _flat(m_items)
    for expect in ("文件(&F)", "帮助(&H)", "新建(&N)\tCtrl+N", "关于 ATTO 磁盘基准测试(&A)..."):
        assert expect in flat, f"菜单缺少中文项 {expect!r}: {flat}"

    d101 = parse_dialog(res[(5, 101)])
    assert d101["new_title"] is None  # parse_dialog 只解析不校验 new_*
    assert d101["title"] == "", "主对话框模板标题应保持为空（由运行时动态设置）"
    d101_texts = [c["text"] for c in d101["controls"] if isinstance(c["text"], str)]
    for expect in ("驱动器(&D):", "测试模式(&P):", "开始(&S)", "队列深度(&Q):", "单位:"):
        assert expect in d101_texts, f"主界面缺少 {expect!r}: {d101_texts}"

    d100 = parse_dialog(res[(5, 100)])
    assert d100["title"] == "关于 ATTO 磁盘基准测试", f"关于窗口标题不正确: {d100['title']}"

    recs, _ = parse_240(res[(240, 101)])
    pattern_strs = [r["s"] for r in recs if r["a"] == 1014]
    assert pattern_strs[-3:] == ["增量", "减量", "随机"], f"测试模式下拉项未中文化: {pattern_strs[-3:]}"

    # .rdata 动态字符串检查
    for _, _, zh in RDATA_ANSI_MAP:
        assert zh.encode("gbk") + b"\x00" in raw, f"二进制缺少 GBK 动态字符串 {zh!r}"

    # 用 Win32 LoadStringW 校验字符串表关键 ID（57344 应用标题、61443 无标题、128 文档模板）
    # 注意：LoadStringW 位于 user32.dll
    k32 = ctypes.windll.kernel32
    u32 = ctypes.windll.user32
    k32.LoadLibraryExW.argtypes = [ctypes.c_wchar_p, ctypes.c_void_p, ctypes.c_uint32]
    k32.LoadLibraryExW.restype = ctypes.c_void_p
    u32.LoadStringW.argtypes = [ctypes.c_void_p, ctypes.c_uint32, ctypes.c_wchar_p, ctypes.c_int]
    u32.LoadStringW.restype = ctypes.c_int
    k32.FreeLibrary.argtypes = [ctypes.c_void_p]
    hmod_str = k32.LoadLibraryExW(str(exe_path), None, 0x22)
    assert hmod_str, "LoadLibraryExW 失败（LoadString 校验）"
    try:
        def load_str(u_id: int) -> str:
            buf = ctypes.create_unicode_buffer(1024)
            n = u32.LoadStringW(hmod_str, u_id, buf, 1024)
            assert n > 0, f"LoadStringW({u_id}) 返回 0"
            return buf.value[:n]
        s_app = load_str(57344)
        s_untitled = load_str(61443)
        s_doc = load_str(128)
        assert "磁盘基准测试" in s_app, f"57344 未中文化: {s_app!r}"
        assert s_untitled == "无标题", f"61443 未中文化: {s_untitled!r}"
        assert "Bench32.Document\n" in s_doc and ".bmk\n" in s_doc, f"128 文档模板结构异常: {s_doc!r}"
    finally:
        k32.FreeLibrary(hmod_str)

    # Manifest 在资源中以 UTF-8 存储，直接在字节中检查
    assert b'requestedExecutionLevel level="requireAdministrator"' in raw, "Manifest requireAdministrator 丢失"

    return {
        "file_version": lines[0],
        "file_description": lines[1],
        "language": lines[2],
        "product_version": lines[3],
    }


def main():
    parser = argparse.ArgumentParser(description="ATTO 5.0.3 简体中文资源本地化（issue #310）")
    parser.add_argument("--input", type=Path, help="官方 ATTO 5.0.3 英文原版 EXE 路径")
    parser.add_argument("--output", type=Path, help="输出简体中文 EXE 路径")
    parser.add_argument("--verify", type=Path, help="仅校验已本地化的 EXE 并打印结果")
    args = parser.parse_args()

    if args.verify:
        info = verify_localized(args.verify)
        print(f"[OK] 校验通过: {info}")
        return
    if not args.input or not args.output:
        parser.error("生成模式必须同时指定 --input 和 --output")
    if sys.platform != "win32":
        raise SystemExit("本脚本使用 Windows UpdateResourceW，请在 Windows 上运行。")
    localize(args.input, args.output)


# 旧 ATTO 4.0 简体中文版字符串表（沿用成熟术语，带格式占位符校验）
LEGACY_ZH_STRINGS = {128: 'ATTO 磁盘基准测试\n\nATTO 磁盘基准测试\n基准测试结果 (*.bmk)\n.bmk\nBench32.文件\nBench 文件',
 32794: '将测试结果导出为 JPEG\n导出图像',
 57344: 'ATTO 磁盘基准测试',
 57345: '要获取帮助,请按 F1',
 57600: '清除测试结果\n新建',
 57601: '打开现有测试结果集\n打开',
 57602: '关闭活动文件\n关闭',
 57603: '保存显示的测试结果\n保存',
 57604: '使用新名称保存显示的测试结果\n另存为',
 57616: '打开此文件',
 57617: '打开此文件',
 57618: '打开此文件',
 57619: '打开此文件',
 57620: '打开此文件',
 57621: '打开此文件',
 57622: '打开此文件',
 57623: '打开此文件',
 57624: '打开此文件',
 57625: '打开此文件',
 57626: '打开此文件',
 57627: '打开此文件',
 57628: '打开此文件',
 57629: '打开此文件',
 57630: '打开此文件',
 57631: '打开此文件',
 57664: '显示程序信息,版本号和版权\n关于',
 57665: '退出基准测试程序\n退出',
 57666: '打开帮助\n帮助主题',
 57667: '显示帮助内容和索引\n帮助内容和索引',
 57668: '显示有关如何使用帮助的说明\n帮助',
 57670: '对当前任务或命令显示帮助\n帮助',
 61184: '更改窗口大小',
 61185: '更改窗口位置',
 61186: '将窗口缩小为图标',
 61187: '将窗口放大到全尺寸',
 61188: '切换到下一个文件窗口',
 61189: '切换到上一个文件窗口',
 61190: '关闭活动窗口',
 61202: '将窗口恢复为正常大小',
 61203: '激活任务列表',
 61440: '打开',
 61441: '另存为',
 61442: '全部文件 (*.*)',
 61443: '无标题',
 61446: '未命名的文件',
 61457: '隐藏(&H)',
 61472: '没有可用的错误消息.',
 61473: '尝试了不支持的操作.',
 61474: '所需资源不可用.',
 61475: '内存不足.',
 61476: '发生未知错误.',
 61477: '遇到一个错误冲突.',
 61696: '文件名不正确.',
 61697: '无法打开文件.',
 61698: '保存文件失败.',
 61699: '是否将更改保存到 %1?',
 61700: '未能创建空文件.',
 61701: '文件太大,无法打开.',
 61702: '无法启动打印作业.',
 61703: '未能启动帮助.',
 61704: '内部应用程序错误.',
 61705: '命令失败.',
 61706: '内存不足,无法执行操作.',
 61707: '已删除系统注册表项,并且删除了 INI 文件(如果有).',
 61708: '并非所有系统注册表项(或 INI 文件)都已删除.',
 61709: '此程序需要文件 %Ts,在这个系统上找不到.',
 61710: '此程序链接到文件 %Ts 时缺少导出%Ts.此计算机可能具有与 %Ts 不兼容的版本.',
 61712: '输入一个整数.',
 61713: '输入一个数字.',
 61714: '在 %1 和 %2 之间输入一个整数.',
 61715: '在 %1 和 %2 之间输入一个数字.',
 61716: '输入不超过 %1 个字符.',
 61717: '选择一个按钮.',
 61718: '输入介于0和255之间的整数.',
 61719: '输入正整数.',
 61720: '输入日期/时间.',
 61721: '输入币种.',
 61722: '输入 GUID.',
 61723: '输入时间.',
 61724: '输入日期.',
 61728: '意外的文件格式.',
 61729: '%1\n找不到此文件.\n请验证是否给出了正确的路径和文件名.',
 61730: '目标磁盘驱动器已满.',
 61731: '无法从 %1 读取,它正由其他人打开.',
 61732: '无法写入 %1,它是只读的或正由其他人打开.',
 61733: '在读取 %1 时遇到意外错误.',
 61734: '写入 %1 时遇到意外错误.',
 61744: '%1: %2\n继续运行脚本吗?',
 61745: '调度异常: %1',
 61836: '无法读取只写属性.',
 61837: '无法写入只读属性.',
 61840: '无法加载邮件系统支持.',
 61841: '邮件系统 DLL 无效.',
 61842: '发送邮件失败.',
 61856: '未发生错误.',
 61857: '访问 %1 时发生未知错误.',
 61858: '%1 未找到.',
 61859: '%1 包含不正确的路径.',
 61860: '无法打开 %1,因为打开的文件太多.',
 61861: '对 %1 的访问被拒绝.',
 61862: '与 %1 关联的文件句柄不正确.',
 61863: '无法删除 %1,因为它是当前目录.',
 61864: '由于目录已满,无法创建 %1.',
 61865: '在 %1 上查找失败',
 61866: '访问 %1 时遇到硬件 i/o 错误.',
 61867: '访问 %1 时遇到共享冲突.',
 61868: '访问 %1 时遇到锁定冲突.',
 61869: '访问 %1 时磁盘已满.',
 61870: '试图访问 %1 超过其结束.',
 61872: '未发生错误.',
 61873: '访问 %1 时发生未知错误.',
 61874: '尝试向正在读取中的 %1 写入数据.',
 61875: '试图访问 %1 时超过其结束.',
 61876: '尝试从正在写入中的 %1 读取数据.',
 61877: '%1 有错误的格式.',
 61878: '%1 包含意外的对象.',
 61879: '%1 包含不正确的架构.',
 61888: '像素',
 62177: '取消检查',
 62178: '检查',
 62179: '混合',
 62180: '找到一个或多个自动保存的文件.',
 62181: '最近保存的文件比当前打开的文件保存更多内容,并且包含在应用程序关闭之前所做的更改.',
 62182: '是否要恢复这些自动保存的文件?',
 62183: '请注意,如果选择恢复自动保存的文件,则必须显式保存它们以覆盖原始文件.如果选择不恢复自动保存的版本,它们将被删除.',
 62184: '\n打开自动保存的版本,而不是显式保存的版本',
 62185: '不恢复自动保存的文件\n使用文件的最后一个显式保存版本',
 62186: '%Ts [已恢复]'}


if __name__ == "__main__":
    main()
