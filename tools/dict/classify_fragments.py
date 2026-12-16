# -*- coding: utf-8 -*-
"""分类 699 片段候选：语言性（含多字母词）vs 非语言性（纯符号/数字/代码/格式）。"""
import io
import json
import re

cand = json.load(io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict\candidates.json", encoding="utf-8"))


def linguistic(s):
    # 纯符号/标点/空白 → 非语言性
    if not re.search(r"[A-Za-z]{2,}", s):
        return False
    # 版本号/代码/坐标类（含数字主导）→ 非语言性
    letters = len(re.findall(r"[A-Za-z]", s))
    digits = len(re.findall(r"\d", s))
    if digits > letters:
        return False
    # 纯单词表/标识符样式（如 "LZ4HC"、"x64"）且无空格词 → 视含空格与常见词判定
    words = re.findall(r"[A-Za-z]{2,}", s)
    if len(words) == 1 and len(s) <= 12 and " " not in s:
        # 单短词：仍算语言性候选（如 "Cancel"、"Mute"），但排除全大写代码样式
        if s.isupper() and len(s) <= 4:
            return False
    return True


ling = [x for x in cand if linguistic(x)]
non = [x for x in cand if not linguistic(x)]
io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict\candidates-ling.json", "w", encoding="utf-8").write(
    json.dumps(ling, ensure_ascii=False, indent=1))
print("total=", len(cand), "linguistic=", len(ling), "non-linguistic=", len(non))
print("--- first 40 linguistic:")
for x in ling[:40]:
    print("  ", repr(x)[:90])
print("--- first 20 non-linguistic:")
for x in non[:20]:
    print("  ", repr(x)[:60])
