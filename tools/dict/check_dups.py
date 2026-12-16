# -*- coding: utf-8 -*-
"""查 full.json 中重复 msgid 及其译文差异（T-010 去重策略依据）。"""
import io
import json
from collections import Counter

d = json.load(io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\package\Data\tooltip-dict.full.json", encoding="utf-8"))
c = Counter(e["en"] for e in d["entries"])
dups = {k for k, v in c.items() if v > 1}
print("duplicate msgids:", len(dups))
for k in list(dups)[:10]:
    print("EN:", k)
    for e in d["entries"]:
        if e["en"] == k:
            print("   ZH:", e["zh"])
mass = [e for e in d["entries"] if e["en"] == "Mass of this rigid body."]
print("--- mass entries:", len(mass))
for e in mass:
    print("   ZH:", e["zh"])
