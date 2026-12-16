# -*- coding: utf-8 -*-
"""诊断 AudioSource 残留英文行：po 收录与 msgstr 状态。"""
import io
import re
import sys
sys.path.insert(0, r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict")
from extract_and_gen import parse_po

entries = parse_po(r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po")
frags = [
    "to loop. If loop points are defined in",
    "Set whether the source to loop",
    "Bypass listener effects",
    "Mute the source",
]
for f in frags:
    hits = [(c, m, s) for (c, m, s) in entries if f.lower() in m.lower() or f.lower() in s.lower()]
    print("FRAG:", f)
    for c, m, s in hits[:3]:
        print("   msgid  :", m[:100])
        print("   msgstr :", s[:70])
        print("   src    :", c[:100])
    if not hits:
        print("   (no hit)")
