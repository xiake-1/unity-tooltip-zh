# -*- coding: utf-8 -*-
"""T-009：po 全量提取工具（源规则 v2，T-008 走查修订）。

源规则 v2：#: 注释的 .cs 路径含 `Editor/` 目录段（覆盖 Editor/Mono/Inspector/、
Modules/*Editor/、Packages/*/Editor/）；msgid 句状（以 . 结尾）；msgstr 有效且 ≠ msgid。
产出：
  package/Data/tooltip-dict.full.json  全量候选字典 + 统计 + 源分布 + 未翻译清单
未翻译清单（msgstr 空或 == msgid）供 T-010 机翻补齐与人工校对。
"""
import io
import json
import os
import re
import sys
from collections import Counter

from extract_and_gen import PO, parse_po

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(REPO, "package", "Data", "tooltip-dict.full.json")
MT_PATH = os.path.join(os.path.dirname(__file__), "machine-translations.json")
FIX_PATH = os.path.join(os.path.dirname(__file__), "translation-fixes.json")
SPOT = os.path.join(os.path.dirname(__file__), "spotcheck.md")

MACHINE = {}
if os.path.exists(MT_PATH):
    with io.open(MT_PATH, encoding="utf-8") as fh:
        MACHINE = json.load(fh)
FIXES = {}
if os.path.exists(FIX_PATH):
    with io.open(FIX_PATH, encoding="utf-8") as fh:
        FIXES = json.load(fh)


def category_of(src):
    """分类（T-011 分类开关依据）：inspector / addcomponent / other。"""
    if "/Inspector/" in src or "Inspector.cs" in src:
        return "inspector"
    if "AddComponent" in src or "ComponentPicker" in src:
        return "addcomponent"
    return "other"


def normalize_msgstr(msgstr):
    """官方 po 菜单式「中文[English]」括号后缀：tooltip 显示只保留中文部分。"""
    m = re.search(r"\[[A-Za-z0-9 ,.'%-]+\]$", msgstr)
    if m:
        stripped = msgstr[:m.start()].strip()
        if stripped:
            return stripped
    return msgstr


def in_scope_v2(comments):
    # 源规则 v2.1：.cs 路径的目录分量等于 Editor 或以 Editor 结尾
    # （覆盖 Editor/Mono/...、Modules/PhysicsEditor/...、Packages/*/Editor/...；
    #  子串 "/Editor/" 会漏 PhysicsEditor 一类目录名，走查+回归实测）
    # token 须含点号（Packages/com.x/...、CameraUI.Skin.cs）且遇 ":" 行号停
    for s in re.findall(r"[^\s:]+\.cs", comments):
        dirs = s.split("/")[:-1]
        if any(d == "Editor" or d.endswith("Editor") for d in dirs):
            return True
    return False


def main():
    entries = parse_po(PO)
    kept = []
    untranslated = []
    seen = set()
    for comments, msgid, msgstr in entries:
        # 覆盖策略 v3（用户诉求 2026-12-16「官方组件有悬停的都中文」）：
        # 取消源规则与句状过滤（v2.1 的残留缺口：Collider3DEditorBase / AudioSourceInspector 等
        # 句状或源规则误杀），仅保留 msgstr 有效且 ≠ msgid；括号后缀剥离。
        if not msgstr or msgstr == msgid:
            mt = MACHINE.get(msgid)
            if mt:
                if msgid not in seen:
                    seen.add(msgid)
                    kept.append({"en": msgid, "zh": mt, "src": comments, "cat": category_of(comments)})
                continue
            untranslated.append({"en": msgid, "src": comments})
            continue
        # 去重：同 msgid 首现优先（po 顺序），避免多源译文互相覆盖
        if msgid in seen:
            continue
        seen.add(msgid)
        kept.append({"en": msgid, "zh": FIXES.get(msgid) or normalize_msgstr(msgstr), "src": comments, "cat": category_of(comments)})

    # 机翻补充通道：po 中不存在的字符串（如包 UIElements 控件 tooltip）直接入字典
    for en, zh in MACHINE.items():
        if en in seen:
            continue
        seen.add(en)
        kept.append({"en": en, "zh": zh, "src": "machine-translation-only", "cat": "other"})
    for en, zh in FIXES.items():
        if en in seen:
            continue
        seen.add(en)
        kept.append({"en": en, "zh": zh, "src": "translation-fix-only", "cat": "other"})

    src_counter = Counter()
    for e in kept:
        for s in re.findall(r"[^\s:]+\.cs", e["src"]):
            src_counter[s] += 1

    payload = {
        "source": PO,
        "filter": "coverage policy v3: all po entries with valid msgstr != msgid; bracket-suffix stripped; first-wins dedup",
        "keptTotal": len(kept),
        "untranslatedTotal": len(untranslated),
        "topSources": [{"src": k, "count": v} for k, v in src_counter.most_common(25)],
        "entries": [{"en": e["en"], "zh": e["zh"], "cat": e.get("cat", "other")} for e in kept],
        "untranslated": untranslated,
    }
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with io.open(OUT, "w", encoding="utf-8") as fh:
        json.dump(payload, fh, ensure_ascii=False, indent=1)

    print("keptTotal=%d untranslatedTotal=%d" % (len(kept), len(untranslated)))
    print("top sources:")
    for item in payload["topSources"][:15]:
        print("  %4d  %s" % (item["count"], item["src"]))
    print("wrote:", OUT)

    # 校对抽查文件（人读 UTF-8）：取高频源前 20 条
    with io.open(SPOT, "w", encoding="utf-8") as fh:
        fh.write("# 字典校对抽查（T-010）：高频源前 20 条\n\n")
        for e in kept[:20]:
            fh.write("- EN: %s\n  ZH: %s\n  src: %s\n" % (e["en"], e["zh"], e["src"][:120]))
    print("wrote:", SPOT)

    # 重新生成内嵌字典 C#（M2 产品字典 = 全量 + 机翻补齐）
    compact = json.dumps(
        [{"en": e["en"], "zh": e["zh"], "cat": e.get("cat", "other")} for e in kept],
        ensure_ascii=False, separators=(",", ":"),
    )
    cs_escaped = compact.replace("\\", "\\\\").replace('"', '\\"')
    gen = os.path.join(REPO, "package", "Editor", "Generated", "TooltipDictionarySeed.cs")
    with io.open(gen, "w", encoding="utf-8") as fh:
        fh.write("using System;\n\nnamespace TooltipZh\n{\n")
        fh.write("    // 生成文件（勿手改）：由 tools/dict/extract_full.py 从 po 全量（源规则 v2）+ machine-translations 机翻补齐生成。\n")
        fh.write("    // 载体为 JSON 字符串（事实来源 package/Data/tooltip-dict.full.json），编译期内嵌。\n")
        fh.write("    static class TooltipDictionarySeed\n    {\n")
        fh.write('        internal const string Json = "%s";\n' % cs_escaped)
        fh.write("    }\n}\n")
    print("regenerated embedded dictionary: entries=%d" % len(kept))

    # 走查英文行抽查：必须在全量集内且带中文
    spot = [
        "Specifies the current type of light.",
        "The axis the Camera's view angle is measured along.",
    ]
    m = {e["en"]: e["zh"] for e in kept}
    for s in spot:
        hit = [k for k in m if k.startswith(s[:40])]
        print("spot [%s...]: %s" % (s[:40], (m[hit[0]][:40] if hit else "MISSING")))
    return 0


if __name__ == "__main__":
    sys.exit(main())
