---
adr: 0001
date: 2026-12-16
title: Tooltip 汉化机制选定路线 B（Harmony 补丁托管 tooltip 源）
---
## 背景

需求（开发简报 §1）：Inspector 悬停 tooltip 汉化、字段标签保持英文。候选路线与否决依据（简报 §3、§5；M0 实测证据见 progress/log.md 的 T-002 完成事件）：

- 官方中文语言包：gettext 全局无差别替换，标签/组件名一起变中文 → 否决（违背「标签保持英文」）；
- 自改 `zh-hans.po`：侵入编辑器安装目录、全局生效、升级/修复即丢失 → 否决；
- DLL 内字符串直接替换：需重建 #US 堆、脆弱且 EULA 风险 → 否决；
- 路线 A（UIElements `TooltipEvent` TrickleDown 拦截，简报 §4.2）：M0 实测——悬停内置属性行时事件触发但 `tooltip` 载荷恒为空，托管 UIElements 树中无任何带 tooltip 的元素（两种选中态 dump 均 `tooltipElements=0`），而用户真鼠标悬停确认英文弹层存在 → tooltip 文本走非 UIElements 通道，`evt.tooltip` 改写拿不到原文 → 否决；
- 路线 B（Harmony 补丁托管 tooltip 源，简报 §6）：tooltip 字面量已实证存在于 `UnityEditor.CoreModule.dll` / `UnityEditor.dll` 的托管方法中（UTF-16），补丁其返回值可做到「只改 tooltip、标签不受影响」。

## 决策

采用路线 B：以 Harmony 补丁提供 tooltip 的托管源方法（postfix/transpiler 返回字典查找结果；命中返回中文、未命中原样返回英文原文）；字典、开关、设置与自定义扩展按规格 feature-tooltip-zh 执行。

## 后果

- 正面：不改编辑器二进制与语言包；标签/表头天然不受影响；未收录字符串优雅降级为英文；字典/开关/设置/生命周期设计与路线无关、全部可复用；编辑器大版本升级若托管源方法未变则天然不受影响。
- 负面：引入 internal API 灰区（补丁 `UnityEditor.CoreModule` 内部托管方法）；补丁按方法签名匹配，编辑器小版本签名漂移即失效（插件降级为全英文 + Console 警告），升级需回归；引入 Harmony 依赖（仅 editor）；相对路线 A 成本 +2–3 天（简报 §6）。
- 取舍：用户于 2026-12-16 明确确认接受上述成本并指示进入开发（含规格 feature-tooltip-zh 的路线 B 机制段）。
