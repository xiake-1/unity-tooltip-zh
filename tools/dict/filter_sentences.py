# -*- coding: utf-8 -*-
"""过滤 missing-candidates：完整句子子集（大写开头/句末句号/20-250 长度/排除片段特征）。"""
import io
import json

miss = json.load(io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict\missing-candidates.json", encoding="utf-8"))


def complete(s):
    if not s.endswith("."):
        return False
    if len(s) < 20 or len(s) > 250:
        return False
    if not (s[0].isupper() or s[0].isalpha()):
        return False
    if s[0] in "\"'":
        return False
    if ">>" in s or s.startswith(" "):
        return False
    return True


sent = [m for m in miss if complete(m)]
print("missing sentence-like>=15 =", len(miss), "| complete sentences =", len(sent))
io.open(r"D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\tools\dict\missing-sentences.json", "w", encoding="utf-8").write(
    json.dumps(sent, ensure_ascii=False, indent=1))
for m in sent[:20]:
    print("  ", m[:110])
