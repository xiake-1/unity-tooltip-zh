---
adr: 0002
date: 2026-12-16
title: 重开②类原生文档行翻译：托管范围尽力尝试（分支实验）
---
## 背景

②类原生文档行（Project Settings 各窗格、Inspector 原生文档行如 AudioSource Loop/Min Distance）的悬浮弹层由原生文档服务绘制；三个托管钩子（TrTextContent postfix / TooltipEvent A′ / GUIContent postfix）均不可达（规格「不在范围」限制）。离线实证：gravity 串不在托管字面量集合（tooltip-sources 含 set_tooltip/GUIContent/TrTextContent 源，0 命中）→ 无托管字面量切点。用户 2026-12-16 指示：建分支尝试实现②类翻译。原生二进制 patch 仍被否决（EULA/脆弱性，简报 §3），不纳入本次尝试。

## 决策

在分支 feature/native-doc-tooltips 上做托管范围尽力尝试：① rescan 版探针判定设置窗/原生行是否存在托管悬浮信号（TooltipEvent 记录 + 菜单触发深树 dump）；② 若存在托管信号 → 修复 A′ 的注册/改写缺口使②类行可译；③ 若不存在 → 以「托管范围不可行」结论收尾，结论与证据记录于分支（是否合入 main 由用户定）。

## 后果

- 正面：明确②类的托管边界；若存在托管信号则翻译覆盖扩大；分支保留探索记录。
- 负面：若无信号，尝试以结论收尾，②类维持已知限制；分支不自动合入 main。

## 尝试结论（2026-12-16，分支 feature/native-doc-tooltips）

**托管范围不可行**，证据链（TooltipNativeProbe，log 14:38:23–14:40:21）：

1. rescan 版探针记录到 `EVENT ProjectSettingsWindow | (null)` ×N —— 设置窗悬停时 TooltipEvent 触发但载荷恒空；
2. 定时深树 dump：`AUTODUMP ProjectSettingsWindow walked≈6 / InspectorWindow walked≈8，tooltipElements=0` —— 行内容不在托管 UIElements 树内（窗口树仅壳层；行由原生控件宿主）；
3. gravity 串不在托管字面量集合（set_tooltip/GUIContent/TrTextContent 源 0 命中）；
4. 全程序集扫描无托管文档 getter（仅 Help/PackageInfo 类无关方法）。

结论：②类弹层由原生文档服务直接绘制，托管无切点；唯一彻底解法（原生二进制 patch）仍被否决（EULA/脆弱性）。②类维持已知限制。分支保留探索记录，是否合入 main 由用户定。
