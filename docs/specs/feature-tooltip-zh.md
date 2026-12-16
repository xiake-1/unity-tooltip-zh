---
status: active
updated: 2026-12-16
---
# 规格：Inspector Tooltip 汉化（feature-tooltip-zh）

对应模块：`Packages/com.{{待补}}.inspector-tooltip-zh/Editor/`（或 `Assets/<Plugin>/Editor/`；两种打包形态均满足本规格，厂商段待补）

> 需求来源：《开发简报》§1/§4/§7/§8（只读副本 [../reference/dev-brief.md](../reference/dev-brief.md)）。
> M0 实测（T-002，2026-12-16 完成，证据见 [../progress/log.md](../progress/log.md)）：内置属性行悬停时 `TooltipEvent` 确有触发但载荷恒为空，且托管 UIElements 树中不存在带 tooltip 的元素——tooltip 文本走非 UIElements 通道，路线 A 的 `evt.tooltip` 改写拿不到原文，已否决；本规格机制段据此修订为路线 B（简报 §6）。
>
> 选型依据：[ADR 0001](../decisions/0001-select-route-b-harmony-patch.md)（用户 2026-12-16 确认接受路线 B 成本并指示进入开发）。

## 范围
- Unity 编辑器（目标版本 2022.3.62f3c1）中，鼠标悬停 Inspector 组件/属性行时，弹出的 tooltip 解释文字按字典显示为中文；字段标签、表头、菜单、组件名等保持英文。
- 核心机制（路线 B）：以 Harmony 补丁提供 tooltip 的托管源方法（源类如 `TransformInspector`，精确签名以 T-014 探查报告为准），postfix/transpiler 返回字典查找结果；命中返回中文、未命中原样返回英文原文。
  - 已否决的替代方案（路线 A，简报 §4.2）：UIElements `TooltipEvent` TrickleDown 拦截——M0 实测其载荷为空、拿不到原文。
- 补充机制 A′（2026-12-16 验证生效）：对各 `EditorWindow.rootVisualElement` 注册 TrickleDown `TooltipEvent`，命中字典时改写 `evt.tooltip` 并兜底遍历改写匹配 `element.tooltip`——覆盖**托管 UIElements UI**（后处理 Volume UI、包 `*.Skin.cs` 控件等，tooltip 挂控件属性）；与 TrTextContent postfix 互补（后者覆盖原生属性表镜像内容）。M0 否决路线 A 仅就原生属性表行（载荷空）而言；托管控件行事件携带文本，A′ 成立（Vignette/Bloom 悬停中文验证）。
- 字典：内嵌 EN→ZH（自官方 `zh-hans.po` tooltip 子集提取并校对）；支持用户在项目 `Assets/` 放置自定义覆盖/扩展文件（同键覆盖内建值）。
- 开关：菜单总开关；Preferences 设置页；分类开关（Inspector / Add Component 菜单 / 其他 EditorWindow）；状态经 `EditorPrefs` 持久化。
- 生命周期：`[InitializeOnLoad]` 首次注册；`EditorApplication.update` 节流重扫（1–2s）并以 `HashSet<VisualElement>` 去重；域重载/脚本重编译后自动恢复。

## 不在范围
- 编辑器整体汉化（菜单、标签、组件名等保持英文）；
- 游戏运行时行为的修改（无运行时代码、不影响打包构建）；
- 修改编辑器二进制文件、修改编辑器语言包（.po/.mo）、DLL 内字符串直接替换；
- 团结引擎 2022.3.62t8（未验证，不承诺）；
- 非 UIElements 窗口（如原生弹窗）的 tooltip——不在拦截范围，保持原样。
- **原生文档库 tooltip（已知限制）**：经原生文档库（AutoDocumentation）绘制悬浮弹层的行保持英文——含 Inspector 原生属性表行（AudioSource Loop/Mute/Bypass、Min Distance）与 **Project Settings 窗格行**（如 Physics→Gravity）；无托管切点（TooltipEvent 触发但载荷空；深树 dump walked≈6/8、tooltipElements=0——行不在托管树；gravity 串不在托管字面量集；无托管文档 getter）；翻译需改原生/二进制，简报 §3 已否决。分支 feature/native-doc-tooltips 尝试结论见 ADR 0002。

## 约束
- 目标编辑器：官方 Unity 2022.3.62f3c1（已实证 UnityEngine.UIElementsModule.dll 含 `TooltipEvent`）；
- 仅 editor assembly（asmdef `includePlatforms: ["Editor"]`），无运行时依赖；路线 B 引入 Harmony（仅 editor 依赖），经 `Assembly.LoadFrom` 运行时动态加载（不进程序集元数据引用表，规避 Burst 入口扫描对 0Harmony 元数据的哈希缺陷）；
- 版本风险：路线 B 补丁按托管方法签名匹配，编辑器小版本签名漂移即失效（插件降级为全英文 + Console 警告），升级需回归；
- 仅使用官方公开 API（`TooltipEvent`、`RegisterCallback`、`EditorPrefs`、`EditorApplication` 等）；
- 回调内零 IO/零重计算：字典预加载为内存字典，每次 tooltip 显示仅一次查找；
- 字典数据源与过滤：`Editor\Data\Localization\zh-hans.po`（UTF-8）；覆盖策略 v3：**全量 po 覆盖**——不设源规则与句状过滤（v2.x 的过滤误杀 msgid 无句末句号的残留英文行，如 `Collider3DEditorBase` / `AudioSourceInspector` 源），仅保留 msgstr 有效且 ≠ msgid；官方「中文[English]」括号后缀剥离；同 msgid 首现优先；机翻表（machine-translations.json）与修正表（translation-fixes.json）优先；
  > 2026-12-16 修订 4（用户诉求「官方组件有悬停的都中文」）：升级全量覆盖，字典 2908 → 12147 条；残留缺口 = po 未翻译 1656 条（无官方中文），立 T-015 机翻补齐（IL 定位 tooltip 源字面量子集）。历史：修订 1–3 的源/长度规则因误杀于修订 4 废止。
- 打包形态：UPM 包（厂商段 `{{待补}}`）或 `Assets/<Plugin>/Editor` 单目录，二者均满足本规格。

## 异常与边界
- 字典未命中（含官方中文语言包已开启、原文已是中文的情形）：返回 null → 原样显示英文/放行，不报错、不冲突；
- 窗口 `rootVisualElement` 未就绪：注册以 try/catch 保护，本轮跳过，由节流重扫兜底；
- 窗口销毁：回调随 VisualElement 销毁自然失效，无需手动反注册，重扫去重兜底；
- 域重载/脚本重编译：静态状态清空，`InitializeOnLoad` 重跑，钩子自动恢复；
- 重复注册：同一窗口仅注册一次（HashSet 去重）；
- 自定义字典文件格式非法（如 JSON 语法错误）：忽略该文件、Console 输出一条警告、继续使用内建字典、不崩溃（默认处理，见「待确认」）；
- 性能：每次 tooltip 显示一次字典查找，无可感知影响。
- 补丁施加失败/签名漂移：记录 Console 警告、tooltip 降级为英文原文，不影响编辑器其他功能；
- 域重载/脚本重编译：Harmony 补丁须自动重施且不重复（见 T-005）。

## 验收标准
- [ ] 悬停 Transform `Position` 行显示中文 tooltip（"The local position of this GameObject relative to the parent." → 「此游戏对象相对于父级的局部位置。」），且 `Position` 标签仍为英文；
- [ ] ≥10 个常用组件（Transform/Rigidbody/Camera/Light/MeshRenderer/BoxCollider/AudioSource/Canvas 等）悬停提示正确；
- [ ] 域重载、脚本重编译、Inspector 窗口关闭重开后无报错、钩子自动恢复；
- [ ] 开启官方中文语言包时不冲突（中文 tooltip 原样放行）；
- [ ] Console 零报错；非 Inspector 窗口行为不受影响（除分类开关外）；
- [ ] 未收录 tooltip 显示英文原文（降级正确）；
- [ ] 总开关关闭时全部 tooltip 显示英文原文；开关状态经编辑器重启持久；
- [ ] 分类开关独立生效且即时（无需重编译），状态经编辑器重启持久；
- [ ] `Assets/` 自定义字典文件生效（同键覆盖内建值）；格式非法文件不崩溃且有警告；
- [ ] `TooltipEvent` 回调内无文件 IO（代码评审确认）。

## 待确认（非阻塞，已有默认处理）
- 打包形态偏好（UPM 包 vs Assets 目录）与包厂商段（当前 `{{待补}}`）；
- 自定义字典文件格式非法时的默认处理：忽略 + 一条警告（如需改为阻断或其他行为请指出）；
- 分类开关粒度：当前为 Inspector / Add Component / 其他窗口 三类。
- 备选探查项（非阻塞）：tooltip 弹层本身是否可拦截（若弹层为 UIElements 弹层，可作路线 A′ 备选），不影响路线 B 主线。
