# -*- coding: utf-8 -*-
"""检查残留行 msgid 在全量字典中的成员资格与首现 msgstr。"""
import io
import json
import sys
sys.path.insert(0, r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict")
from extract_and_gen import parse_po

full = json.load(io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\package\Data\tooltip-dict.full.json", encoding="utf-8"))
infull = {e["en"]: e["zh"] for e in full["entries"]}
untranslated = {u["en"] for u in full["untranslated"]}

keys = [
    "Set the source to loop. If loop points are defined in the clip, these will be respected.",
    "Bypass Listener Effects",
]
for k in keys:
    print("KEY:", k[:70])
    print("   in full.json:", k in infull, ("-> " + infull[k][:50]) if k in infull else "")
    print("   in untranslated:", k in untranslated)

# 首现 vs 后续出现的 msgstr
entries = parse_po(r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po")
for k in keys:
    occ = [(c, s) for (c, m, s) in entries if m == k]
    print("OCCURRENCES for", k[:50], ":", len(occ))
    for c, s in occ[:4]:
        print("   src:", c[:90], "| msgstr:", s[:60])
