# -*- coding: utf-8 -*-
"""判定三张截图残留英文行的路径：po 源/译文 + 全量字典成员资格。"""
import io
import json
import sys
sys.path.insert(0, r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict")
from extract_and_gen import parse_po

entries = parse_po(r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po")
full = json.load(io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\package\Data\tooltip-dict.full.json", encoding="utf-8"))
infull = {e["en"]: e["zh"] for e in full["entries"]}
untranslated = {u["en"] for u in full["untranslated"]}

frags = [
    "Within the minDistance, the volume will stay",
    "Vignette color",
    "Use the color picker to select a color for the Bloom",
]
for f in frags:
    hits = [(c, m, s) for (c, m, s) in entries if f in m or f in s]
    print("FRAG:", f)
    for c, m, s in hits[:3]:
        print("   msgid  :", m[:110])
        print("   msgstr :", s[:60])
        print("   src    :", c[:110])
        print("   in full.json:", m in infull, "| untranslated:", m in untranslated)
    if not hits:
        print("   (no hit)")
