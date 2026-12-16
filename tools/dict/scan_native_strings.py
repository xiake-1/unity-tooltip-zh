# -*- coding: utf-8 -*-
"""在编辑器原生二进制中定位 gravity 文档串（utf8/utf16），判定原生 patch 目标面。"""
import os
import glob

ED = r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor"
NEEDLES = [
    ("utf8", b"gravity applied to all rigid bodies"),
    ("utf16", "gravity applied to all rigid bodies".encode("utf-16-le")),
]

targets = []
for root, dirs, files in os.walk(ED):
    dirs[:] = [d for d in dirs if d not in (".git", "PackageCache", "Library")]
    for fn in files:
        targets.append(os.path.join(root, fn))

hits = 0
for t in targets:
    try:
        size = os.path.getsize(t)
        if size > 500 * 1024 * 1024:
            continue
        with open(t, "rb") as fh:
            data = fh.read()
        for name, needle in NEEDLES:
            idx = data.find(needle)
            if idx >= 0:
                hits += 1
                print("HIT %s %s @0x%x (size %dMB)" % (t, name, idx, size // (1024 * 1024)))
    except Exception as ex:
        print("SKIP", t, ex)
print("scanned", len(targets), "files; hits =", hits)
