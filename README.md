# Unity-Tooltip-ZH

> Unity 编辑器插件：组件/属性悬停 tooltip 显示中文，原位置字段标签保持英文不变。

v0.5（UPM 0.5.0）使用 GUIContent.tooltip、TooltipEvent.tooltip、SerializedProperty.tooltip 三个读取补丁和 TooltipView.Show 显示补丁。各入口独立安装，不改写控件，不保留窗口引用。

## Agent 工作规则（必读）

- 任务开始按序读取：本文件 → [docs/README.md](docs/README.md) → docs/project.md → docs/plan/backlog.md → docs/progress/status.md
- 修改代码后先跑验证（Unity 编辑器内手动验证：M0 探针流程 + roadmap 各里程碑验收标准），再按规则更新文档
- 任务收尾按实际改动更新：docs/plan/backlog.md、docs/progress/status.md、docs/progress/log.md
- 完整文档规范（唯一事实来源）：[docs/reference/conventions.md](docs/reference/conventions.md)

## 文档

文档索引与阅读顺序：[docs/README.md](docs/README.md)
需求来源（只读副本）：[docs/reference/dev-brief.md](docs/reference/dev-brief.md)

## 使用说明

- **安装**：UPM git 地址 `https://github.com/xiake-1/unity-tooltip-zh.git?path=/package#v0.5`（包名 `com.xiake-1.unity-tooltip-zh`，PM 显示 `Unity Tooltip Zh`）；或将 `package/` 拷入项目 `Packages/` 作嵌入式包；或 manifest `file:` 引用。
- **开关**：菜单 `Window → Inspector Tooltip ZH → Enabled`（勾选=开）；`Preferences → Tooltip ZH` 页含总开关与三分类开关（Inspector / Add Component / 其他窗口），即时生效、EditorPrefs 持久。
- **自定义字典**：在项目 Assets/TooltipZh/ 下放置 UTF-8 JSON（例如 `[{"en":"English","zh":"中文"}]` 或 `{"English":"中文"}`）。开启汉化时每 2 秒检查变化，按文件路径排序，后加载的文件覆盖同键。格式错误的文件整份跳过并警告。
- **属性提示**：v0.5 新增属性与弹窗拦截，已验证 AudioSource Bypass Effects 等属性返回中文。此类词条归入「其他 EditorWindow tooltip」，需开启对应分类。
- **目标环境**：官方 Unity 2022.3.62f3c1（编辑器程序集，仅 Editor 平台；无运行时影响）。
