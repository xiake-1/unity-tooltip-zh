# -*- coding: utf-8 -*-
"""提取走查残留英文行对应的精确 msgid（按 msgstr 括号后缀片段定位）。"""
import io
import re
import sys
sys.path.insert(0, r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict")
from extract_and_gen import parse_po

entries = parse_po(r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po")
frags = [
    "Whether or not this collider provides contacts",
    "Layers to include when producing collision",
    "Set whether the sound should play through an Audio Mixer",
]
for f in frags:
    hits = [(c, m, s) for (c, m, s) in entries if f in s or f in m]
    print("FRAG:", f)
    for c, m, s in hits[:3]:
        print("   msgid :", m)
        print("   msgstr:", s[:80])
        print("   src   :", c[:100])
    if not hits:
        print("   (no hit)")
