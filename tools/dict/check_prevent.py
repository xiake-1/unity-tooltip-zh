# -*- coding: utf-8 -*-
"""打印 missing-sentences.json 中 619/623 行的精确码点 + po 中 'Prevent' 子串命中。"""
import io
import json

sent = json.load(io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict\missing-sentences.json", encoding="utf-8"))
for i, s in enumerate(sent):
    if "Prevent" in s or "Updates" in s:
        print("IDX", i, repr(s)[:200])
        print("   codepoints:", [hex(ord(c)) for c in s if ord(c) > 127][:12])

src = io.open(r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po", encoding="utf-8").read()
print("po 'Prevent' hits:", src.count("Prevent"))
idx = src.find("Prevent")
while idx >= 0:
    start = src.rfind("\n", 0, idx) + 1
    end = src.find("\n", idx)
    print("PO LINE:", repr(src[start:end])[:220])
    idx = src.find("Prevent", idx + 1)
    if idx > 0 and src.count("Prevent") > 0:
        pass
