# -*- coding: utf-8 -*-
"""验 po 中 Prevent Updates 相关 msgid 的原始码点（乱码是否真实存在于 po）。"""
import io

src = io.open(r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po", encoding="utf-8").read()
idx = src.find("Prevent Updates")
count = 0
while idx >= 0 and count < 6:
    count += 1
    start = src.rfind("msgid ", 0, idx)
    end = src.find("\n", src.find("msgid ", 0, idx))
    line = src[start:end]
    print("LINE:", repr(line)[:300])
    non_ascii = [hex(ord(c)) for c in line if ord(c) > 127]
    print("   non-ascii codepoints:", non_ascii[:10])
    idx = src.find("Prevent Updates", idx + 1)
    print("---")
print("hits:", count)
