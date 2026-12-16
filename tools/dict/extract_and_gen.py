# -*- coding: utf-8 -*-
"""T-006: 从官方 zh-hans.po 提取 tooltip 子集并生成内嵌种子。

过滤规则（规格 feature-tooltip-zh 约束段）：
  #: 注释路径含 Editor/Mono/Inspector/ 且 msgid 句状（以 . 结尾、长度 > 30）且 msgstr 非空且 msgstr != msgid。
种子选取（M1 ~300 条常用）：优先 #: 行命中常用组件 Inspector 源文件的条目，其余按 po 顺序补齐。
产出：
  package/Data/tooltip-dict.seed.json   （人读 + 事实来源）
  package/Editor/Generated/TooltipDictionarySeed.cs （内嵌 JSON 字符串，编译期固定）
"""
import json
import os
import re
import sys

PO = r"D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po"
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_JSON = os.path.join(REPO, "package", "Data", "tooltip-dict.seed.json")
OUT_CS = os.path.join(REPO, "package", "Editor", "Generated", "TooltipDictionarySeed.cs")

COMMON = [
    "TransformInspector", "RectTransform", "Rigidbody", "Camera", "Light",
    "MeshRenderer", "Renderer", "Collider", "AudioSource", "AudioListener",
    "Canvas", "CanvasRenderer", "MeshFilter", "Material", "SpriteRenderer",
    "ParticleSystem", "Animator", "LineRenderer", "SkinnedMeshRenderer", "Particle",
]

SEED_LIMIT = 300


def unescape(s):
    out = []
    i = 0
    while i < len(s):
        c = s[i]
        if c == "\\" and i + 1 < len(s):
            e = s[i + 1]
            if e == "n":
                out.append("\n")
            elif e == "t":
                out.append("\t")
            elif e == "r":
                out.append("\r")
            elif e == "u":
                out.append(chr(int(s[i + 2:i + 6], 16)))
                i += 4
            else:
                out.append(e)
            i += 2
        else:
            out.append(c)
            i += 1
    return "".join(out)


def parse_quoted(lines, key):
    """收集 key 开头及其续行（以引号开头的行），返回 unescape 后的文本；无则 None。"""
    texts = []
    started = False
    for ln in lines:
        if ln.startswith(key + " "):
            texts.append(ln[len(key) + 2:-1])
            started = True
        elif started and ln.startswith('"'):
            texts.append(ln[1:-1])
        elif started:
            break
    if not started:
        return None
    return unescape("".join(texts))


def parse_po(path):
    entries = []
    comments, buf = [], []

    def flush():
        if buf:
            msgid = parse_quoted(buf, "msgid")
            msgstr = parse_quoted(buf, "msgstr")
            if msgid is not None and msgid != "":
                entries.append((" ".join(comments), msgid, msgstr or ""))
        buf.clear()
        comments.clear()

    with open(path, "r", encoding="utf-8") as fh:
        for raw in fh:
            ln = raw.rstrip("\n").rstrip("\r")
            if ln.startswith("#:"):
                if buf:
                    flush()
                comments.append(ln[2:].strip())
            elif ln == "":
                flush()
            else:
                buf.append(ln)
        flush()
    return entries


def main():
    entries = parse_po(PO)
    filtered = []
    for comments, msgid, msgstr in entries:
        # 源规则：托管 inspector/editor 源（Editor/Mono/Inspector/ 或 *Inspector.cs / *Editor.cs，
        # 含 Modules/PhysicsEditor/RigidbodyEditor.cs 一类）；句状过滤保留；
        # 长度 >30 限制取消（Mass of this rigid body. 等短条目为验收必需）。
        srcs = re.findall(r"[\w/]+\.cs", comments)
        if not any(("Editor/Mono/Inspector/" in comments) or s.endswith("Inspector.cs") or s.endswith("Editor.cs") for s in srcs):
            continue
        if not msgid.endswith("."):
            continue
        if not msgstr or msgstr == msgid:
            continue
        filtered.append({"en": msgid, "zh": msgstr, "src": comments})

    # 按家族配额选取：保证验收组件清单（Transform/Rigidbody/Camera/Light/...）不被总量上限截断
    seed = []
    taken = set()

    def take(entry):
        if len(seed) >= SEED_LIMIT or id(entry) in taken:
            return
        taken.add(id(entry))
        seed.append(entry)

    per_family_cap = 25
    for token in COMMON:
        cnt = 0
        for e in filtered:
            if token in e["src"]:
                take(e)
                cnt += 1
                if cnt >= per_family_cap:
                    break
    for e in filtered:
        take(e)

    os.makedirs(os.path.dirname(OUT_JSON), exist_ok=True)
    payload = {
        "source": PO,
        "filter": "managed inspector/editor sources (Editor/Mono/Inspector/ or *Inspector.cs or *Editor.cs) AND msgid sentence-like (ends with '.') AND msgstr non-empty",
        "seedSelection": "common-component inspector sources first, then po order; cap %d" % SEED_LIMIT,
        "filteredTotal": len(filtered),
        "seedCount": len(seed),
        "entries": [{"en": e["en"], "zh": e["zh"]} for e in seed],
    }
    with open(OUT_JSON, "w", encoding="utf-8") as fh:
        json.dump(payload, fh, ensure_ascii=False, indent=2)

    compact = json.dumps(
        [{"en": e["en"], "zh": e["zh"]} for e in seed],
        ensure_ascii=False, separators=(",", ":"),
    )
    cs_escaped = compact.replace("\\", "\\\\").replace('"', '\\"')
    os.makedirs(os.path.dirname(OUT_CS), exist_ok=True)
    with open(OUT_CS, "w", encoding="utf-8") as fh:
        fh.write("using System;\n\n")
        fh.write("namespace TooltipZh\n{\n")
        fh.write("    // T-006 生成文件（勿手改）：由 tools/dict/extract_and_gen.py 从 %s 提取生成。\n" % PO)
        fh.write("    // 载体为 JSON 字符串（事实来源 package/Data/tooltip-dict.seed.json），编译期内嵌。\n")
        fh.write("    static class TooltipDictionarySeed\n    {\n")
        fh.write("        internal const string Json = \"%s\";\n" % cs_escaped)
        fh.write("    }\n}\n")

    per_src = {}
    for e in seed:
        for tok in re.findall(r"Editor/Mono/Inspector/[A-Za-z0-9_]+\.cs", e["src"]):
            per_src[tok] = per_src.get(tok, 0) + 1
    top = sorted(per_src.items(), key=lambda kv: -kv[1])[:12]
    print("filteredTotal=%d seedCount=%d" % (len(filtered), len(seed)))
    print("top sources in seed:")
    for k, v in top:
        print("  %4d  %s" % (v, k))
    print("wrote:", OUT_JSON)
    print("wrote:", OUT_CS)


if __name__ == "__main__":
    main()
