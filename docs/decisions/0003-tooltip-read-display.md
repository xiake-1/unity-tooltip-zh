---
adr: 0003
date: 2026-12-16
title: 在读取和显示阶段翻译提示
supersedes: 0002
---

## 背景

ADR 0002 的探针未在 UI 树或事件载荷中找到部分 AudioSource 与 Physics 提示。后续检查 UnityEditor.dll 发现，原生 GetTooltipInternal 返回的字符串仍经由 SerializedProperty.tooltip 传回托管层。TooltipView.Show 也接收提示字符串。此前关于托管层不可达的结论不再适用于这些路径。

## 决策

沿用 ADR 0001 的 Harmony 方案。用 GUIContent、TooltipEvent、SerializedProperty 三个 tooltip getter 的后置补丁及 TooltipView.Show 前置补丁替代构造期改写、控件树扫描和对象追踪。显示前按当前开关及词典重新查询。独立安装各入口，失败时记录入口名称。

窗口布局恢复曾在 DockArea 反序列化期间触发 EditorPrefs.GetBool，导致 Inspector 初始化失败。偏好设置在安装补丁前加载，菜单和设置页保存后刷新缓存。

## 影响与验证

无需持有窗口引用。其他编辑器代码读取上述 getter 时也可能获得译文。内部方法随 Unity 版本变化，升级时须复测。只在原生层显示的提示仍可能无法覆盖。

Unity 2022.3.62f3c1 实测 AudioSource、Physics Gravity 属性返回中文。通过 TooltipView.Show 切换 other 分类，弹窗文本按中文、英文、中文变化。详见[进度日志](../progress/log.md)。
