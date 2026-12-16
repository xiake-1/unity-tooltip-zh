# -*- coding: utf-8 -*-
"""诊断 Project Settings Gravity 悬浮提示：po 收录 + 字典成员资格。"""
import io
import json
import sys
sys.path.insert(0, r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict")
from extract_and_gen import parse_po

frags = ["The gravity applied to all rigid bodies"]
entries = parse_po(r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po")
full = json.load(io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\package\Data\tooltip-dict.full.json", encoding="utf-8"))
infull = {e["en"]: e["zh"] for e in full["entries"]}

for f in frags:
    hits = [(c, m, s) for (c, m, s) in entries if f in m or f in s]
    print("FRAG:", f)
    for c, m, s in hits[:3]:
        print("   msgid  :", m[:100])
        print("   msgstr :", s[:60])
        print("   src    :", c[:110])
        print("   in full.json:", m in infull)
    if not hits:
        print("   (no hit in po)")
