---
status: active
updated: 2026-12-16
---
# 路线图

> 里程碑与验收标准来源：开发简报 §5、§7（[../reference/dev-brief.md](../reference/dev-brief.md)）；路线决策：简报 §3。

## M0 TooltipEvent 实测判定（done）
- 目标：临时探针脚本实测内置组件属性行 tooltip 是否触发 UIElements `TooltipEvent`，判定主路线 A 是否成立（简报 §5，约 0.5h）。
- 验收标准：
  - [ ] 在 Unity 2022.3.62f3c1 中悬停 Transform/Rigidbody 等属性行，探针 Console 有输出且原文与 zh-hans.po msgid 一致 → 路线 A 成立；
  - [ ] 不触发 → 记录证据，切换备路线 B（简报 §6）；
  - [x] 判定结论与证据写入 docs/progress/log.md；临时探针脚本删除。
- 判定结果（2026-12-16）：路线 A 否决——TooltipEvent 触发但载荷为空、托管 UIElements 树无带 tooltip 元素；切路线 B（简报 §6，Harmony 补丁托管源）。

## M1 MVP（done，2026-12-16）
- 目标：Harmony 补丁（路线 B，简报 §6；前置 T-014 IL 探查）+ 生命周期管理 + ~300 条常用字典 + 总开关（估 1–2 天 + 探查 ~0.5 天）。
- 验收标准（简报 §7）：
  - [ ] 悬停 Transform `Position` 显示中文 tooltip，`Position` 标签仍为英文；
  - [ ] ≥10 个常用组件（Transform/Rigidbody/Camera/Light/MeshRenderer/BoxCollider/AudioSource/Canvas 等）悬停提示正确；
  - [ ] 域重载、脚本重编译、Inspector 窗口关闭重开后无报错、钩子自动恢复；
  - [ ] 开启官方中文语言包时不冲突（中文 tooltip 原样放行）；
  - [ ] Console 零报错；非 Inspector 窗口行为不受影响（除分类开关外）；
  - [ ] 未收录 tooltip 显示英文原文（降级正确）。

## M2 全量（done，2026-12-16）
- 目标：po 全量提取 + 校对 + 设置页 + 自定义扩展文件（简报 §4.4、§4.5，估 +2–4 天）。
- 验收标准：
  - [ ] 字典覆盖官方 po 的 tooltip 子集（过滤：`#:` 注释路径含 `Editor/Mono/Inspector/` 且 msgid 句状——以 `.` 结尾、长度 > 30）；
  - [ ] 高频条目人工校对完成，缺失条目机翻补齐；msgstr 仍为英文的条目（如 Cancel/Edit/Assembly Definition）已处理；
  - [ ] 菜单总开关 + Preferences 页 + 分类开关可用，状态 `EditorPrefs` 持久化；
  - [ ] 用户可在项目 `Assets/` 放置自定义覆盖/扩展字典文件并生效；
  - [ ] 简报 §7 验收标准 1–6 全部通过。

## M3 · v0.5 稳定性与覆盖

- [x] 四个托管入口独立安装，窗口恢复期间无序列化异常。
- [x] AudioSource 和 Physics 属性返回中文，验证弹窗分类开关恢复英文。
- [x] 自动加载、更新、删除覆盖词典，严格拒绝非法 JSON。
- [x] Windows x64 空场景构建通过，输出排除插件与 Harmony。
- 人工交互复核见 [T-017](backlog.md)。历史阶段验收条件不代表当前架构，当前方案见 [ADR 0003](../decisions/0003-tooltip-read-display.md)。
