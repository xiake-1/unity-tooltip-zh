# -*- coding: utf-8 -*-
"""诊断走查残留英文 tooltip：po 收录情况 + 全量集成员资格 + 过滤规则命中情况。"""
import io
import json
import re

po = io.open(r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po", encoding="utf-8").read()
full = json.load(io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\package\Data\tooltip-dict.full.json", encoding="utf-8"))
infull = {e["en"] for e in full["entries"]}

frags = [
    "Whether or not this collider provides contacts",
    "Layers to include when producing collision",
    "Set whether the sound should play through an Audio Mixer",
]

for f in frags:
    idx = po.find(f)
    if idx < 0:
        print("FRAG:", f, "=> NOT IN PO")
        continue
    start = po.rfind("#:", 0, idx)
    comment = po[start:idx].split("msgid")[0].replace("\n", " ")
    m = re.search(r'msgid "((?:[^"\\]|\\.)*)"', po[idx:idx + 400])
    msgid = m.group(1) if m else "?"
    m2 = re.search(r'msgstr "((?:[^"\\]|\\.)*)"', po[idx:idx + 900])
    msgstr = m2.group(1) if m2 else "?"
    member = any(k.startswith(f[:30]) for k in infull)
    print("FRAG:", f)
    print("   msgid  :", msgid[:90])
    print("   msgstr :", msgstr[:60])
    print("   src    :", comment[:140])
    print("   in full.json:", member)
