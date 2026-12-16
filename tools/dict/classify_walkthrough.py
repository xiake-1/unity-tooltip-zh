# -*- coding: utf-8 -*-
"""走查①补充：把观察到的英文 tooltip 行归类——M2 提取集内 / po 未翻译 / 源不在过滤规则内。"""
import io
import re

PO = r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po"
src = io.open(PO, encoding="utf-8").read()

targets = [
    ("Light Type", "Specifies the current type of light"),
    ("Camera FoV axis", "The axis the Camera"),
    ("BoxCollider Material", "Physics Material that determines"),
]

for name, frag in targets:
    idx = src.find(frag)
    if idx < 0:
        print(name, "=> NOT FOUND in po")
        continue
    start = src.rfind("#:", 0, idx)
    comment = src[start:idx].split("msgid")[0].replace("\n", " ")
    m = re.search(r'msgstr "([^"]*)"', src[idx:idx + 2000])
    msgstr = m.group(1)[:60] if m else "?"
    in_scope = ("Editor/Mono/Inspector/" in comment) or re.search(r"[\w/]+\.cs", comment) and any(
        s.endswith("Inspector.cs") or s.endswith("Editor.cs") for s in re.findall(r"[\w/]+\.cs", comment))
    translated = msgstr not in ("?", "") and msgstr != "UNTRANSLATED"
    print(name)
    print("   src:", comment.strip()[:140])
    print("   msgstr:", msgstr)
    print("   in-filter-scope:", in_scope, "| msgstr empty/eq-msgid?", msgstr in ("?", ""))
