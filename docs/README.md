# 文档索引

阅读顺序：新读者按 ①→⑤；agent 冷启动按根 README 的四件套。

| 区 | 文件 | 职责 |
|---|---|---|
| ① 概览 | [project.md](project.md) | 目标、范围、技术栈、设计原则 |
| ② 计划 | [plan/roadmap.md](plan/roadmap.md) | 阶段、里程碑、验收标准 |
|    | [plan/backlog.md](plan/backlog.md) | 未完成任务唯一权威 |
| ③ 规格 | [specs/](specs/) | 功能规格（见目录内列表） |
| ④ 进度 | [progress/status.md](progress/status.md) | 当前状态总览 |
|    | [progress/log.md](progress/log.md) | 事件与已完成任务历史 |
| ⑤ 参考 | [reference/conventions.md](reference/conventions.md) | 文档规范唯一事实来源 |

需求来源（只读副本）：[reference/dev-brief.md](reference/dev-brief.md) ——《Unity Inspector Tooltip「只汉化悬停提示」插件 开发简报》（2026-12-16；原件在 `D:\Work\Deepseek\通用工作区\`）。

规格清单：
- [feature-tooltip-zh.md](specs/feature-tooltip-zh.md) —— Inspector 悬停 tooltip 汉化（标签保持英文）：Harmony 补丁托管 tooltip 源（路线 B，M0 判定）+ EN→ZH 字典 + 开关与自定义扩展

ADR 清单：
- [0001-select-route-b-harmony-patch.md](decisions/0001-select-route-b-harmony-patch.md) —— Tooltip 汉化机制选定路线 B（Harmony 补丁托管 tooltip 源），否决路线 A 及其余候选
- [0002-reopen-native-doc-tooltips.md](decisions/0002-reopen-native-doc-tooltips.md) —— 重开②类原生文档行翻译：分支托管范围尽力尝试（原生 patch 仍否决）
- [0003 读取和显示阶段翻译](decisions/0003-tooltip-read-display.md) —— v0.5 当前方案，取代 0002 的托管入口限制结论。
- ADR 索引：[decisions/README.md](decisions/README.md)
- 归档索引：[archive/README.md](archive/README.md)（过期文档移入，不删除）
