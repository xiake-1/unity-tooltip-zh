---
status: active
updated: 2026-12-16
---
# 悬停提示汉化 · v0.5

## 使用与边界

在 Window → Inspector Tooltip ZH → Enabled 切换总开关。在 Preferences → Tooltip ZH 单独控制 Inspector、Add Component 和其他窗口。分类以词典来源为准。AudioSource 的 Bypass Effects 属于 other。自定义新增键没有内置分类，只受总开关控制。

字段标签保持原样。关闭汉化后，下次读取或重新悬停显示原文。只有进入托管入口且词典精确命中的提示才会翻译。未验证所有第三方窗口和 Unity 版本。

## 托管入口

| 入口 | 处理方式 |
|---|---|
| GUIContent.tooltip | 读取 IMGUI 内容，包括 TrTextContent 创建的内容 |
| TooltipEvent.tooltip | 读取 UI Toolkit 提示事件，不扫描窗口或改写元素 |
| SerializedProperty.tooltip | 读取属性说明，保留 Unity 的原文缓存 |
| TooltipView.Show | 在弹窗测量尺寸前替换第一个字符串参数 |

每次域加载由 InitializeOnLoad 安装。正常日志为 `[TooltipZh] patches applied: 4/4`。单个签名缺失时检查对应 skipped 警告。若初始化整体失败，检查包内 Libs/0Harmony.dll 和包解析路径。见 [ADR 0003](../decisions/0003-tooltip-read-display.md)。

## 词典契约

内嵌词典首次访问时一次解析翻译及分类，重复英文键保留首条。项目在 `Assets/TooltipZh/` 下递归放置 UTF-8 JSON，支持以下两种格式。

```json
{"Mass of this rigid body.":"刚体质量。"}
```

```json
[{"en":"Mass of this rigid body.","zh":"刚体质量。"}]
```

开启汉化时每 2 秒检查文件路径、大小及修改时间。按路径序数排序，后加载的文件覆盖同键。格式错误的文件整份跳过并警告。读取失败时保留上次覆盖并重试。删除文件后重建覆盖层，内置词典保持不变。

## 回归检查

1. 在仓库根目录运行 `dotnet run --project tools/dict-test` 和 `dotnet build tools/editor-compile-check`。后者的引用路径需匹配本机 Unity 安装。
2. 冷启动编辑器，恢复 Inspector 布局并触发脚本重载。检查补丁安装数量和 Console，特别留意序列化期间 GetBool 及 PropertyEditor 空引用。
3. 检查 AudioSource 的 Bypass Effects、Loop、Mute、Min Distance 和 Project Settings → Physics → Gravity。切换总开关及 other，复核英文标签与提示恢复。
4. 对已有 IMGUI 和 UI Toolkit 控件依次新增、修改、删除覆盖文件。复核中文、覆盖译文及恢复结果。
5. 构建 Windows x64 Player，检查输出不包含插件程序集及 Harmony DLL。
