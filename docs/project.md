---
status: active
updated: 2026-12-16
---
# 项目概览

Unity Tooltip Zh 为 Unity 编辑器的悬停说明提供中文翻译。字段、组件和菜单名称保持原样。目标版本为 Windows 上的官方 Unity 2022.3.62f3c1，其他版本需要单独验证。

## 包与入口

- UPM 包 `com.xiake-1.unity-tooltip-zh` 位于 [package](../package/)。v0.5 对应包版本 0.5.0。
- [TooltipZhBootstrap](../package/Editor/TooltipZhBootstrap.cs) 在编辑器域加载时读取偏好设置，再调用 [HarmonyBridge](../package/Editor/TooltipPatch.cs) 动态加载 Harmony。
- [PropertyTooltipPatch](../package/Editor/PropertyTooltipPatch.cs) 独立安装四个补丁。只替换本次读取结果或显示参数，控件保留原文。
- [TooltipDictionary](../package/Editor/TooltipDictionary.cs) 读取内嵌词典。[TooltipZhOverrides](../package/Editor/TooltipZhOverrides.cs) 管理项目级覆盖文件。

## 开发原则

编辑器程序集和 Harmony DLL 仅限 Editor。禁止在补丁回调中访问 EditorPrefs、扫描磁盘或持有窗口引用。未命中时保留原文。无需改动 Unity 安装文件、语言包或项目运行时代码。

参见[功能规格](specs/feature-tooltip-zh.md)、[架构决策](decisions/0003-tooltip-read-display.md)和[验证记录](progress/log.md)。
