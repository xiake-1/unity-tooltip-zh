---
status: active
updated: 2026-12-16
---
# 项目概览

## 目标
Unity 编辑器中，组件/属性悬停时显示的 tooltip 解释文字改为中文；原位置的字段标签保持英文不变。
成功长什么样：悬停 Transform 的 `Position` 行显示中文 tooltip 而 `Position` 标签仍为英文；≥10 个常用组件悬停提示正确；域重载/脚本重编译后钩子自动恢复；Console 零报错（完整验收见 docs/plan/roadmap.md）。

## 范围
- 在范围内：
  - 编辑器插件（UPM 包 `com.{{待补}}.inspector-tooltip-zh` 或 `Assets/<Plugin>/Editor` 单目录），仅 editor assembly；
  - 主路线 A：UIElements `TooltipEvent` 显示层拦截（TrickleDown 回调改写 `evt.tooltip`）+ EN→ZH 字典；
  - 字典：从官方 `zh-hans.po` 一次性提取（tooltip 子集过滤），包内嵌 JSON/CSV + 用户项目 `Assets/` 自定义覆盖/扩展文件；
  - 菜单总开关 + Preferences 页 + 分类开关（Inspector / Add Component 菜单 / 其他 EditorWindow），`EditorPrefs` 持久化；
  - 备路线 B：Harmony 补丁托管源（仅当路线 A 实测不覆盖时启用）。
- 不在范围内：
  - 编辑器整体汉化（菜单、标签、组件名等保持英文）；
  - 修改游戏运行时行为；
  - 修改编辑器二进制文件、修改编辑器语言包；
  - 团结引擎 2022.3.62t8（未验证，不承诺）。

## 技术栈
- 语言：C#（Unity 编辑器脚本）
- 目标编辑器：官方 Unity 2022.3.62f3c1（安装于 `D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1`）
- 关键 API：UnityEngine.UIElements `TooltipEvent`（已确认存在于 2022.3 的 UnityEngine.UIElementsModule.dll）
- 字典数据源：`Editor\Data\Localization\zh-hans.po`（UTF-8，13974 条 msgid，12294 条已有中文 msgstr）
- 打包形态：UPM 包（厂商段 `{{待补}}`）或 `Assets/<Plugin>/Editor` 单目录；路线 A 无 Harmony 依赖
- 测试：无自动化测试框架；Unity 编辑器内手动验证（M0 探针 + 里程碑验收标准）

## 总体设计原则
- 只改 tooltip 弹层文本，标签/表头天然不受影响；未收录字符串原样显示英文（优雅降级）
- 仅用官方公开 API，不碰编辑器二进制与语言包；编辑器升级天然不受影响
- 回调内零 IO/零重计算：翻译预加载为内存字典，每次显示仅一次查找
- 生命周期自愈：InitializeOnLoad 重跑 + 节流重扫去重；域重载、窗口销毁后自动恢复
- 与官方中文语言包不冲突：原文已是中文时字典不命中、直接放行
