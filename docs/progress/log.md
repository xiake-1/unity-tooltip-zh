# 进度日志（只追加）

## 2026-12-16 10:10 · 其他：docs 体系初始化
- 结果: 由 /project-docs-init 建立 docs 骨架；需求来源为《Unity Inspector Tooltip「只汉化悬停提示」插件 开发简报》（只读副本存于 reference/dev-brief.md）；初始任务 T-001、T-002 入 plan/backlog.md。

## 2026-12-16 10:56 · 任务完成：T-002 M0 实测 TooltipEvent 触发判定
- 任务: T-002 M0 实测：TooltipEvent 触发判定
- 结果: 判定结论——路线 A 否决，切路线 B（简报 §6）。悬停内置属性行时 TooltipEvent 确有触发，但载荷恒为空；托管 UIElements 树中不存在带非空 tooltip 的元素（两次 dump、两种选中态均 tooltipElements=0）；用户真鼠标悬停 Transform Position 行确认存在英文弹层——tooltip 文本走非 UIElements 通道，路线 A 的 evt.tooltip 改写拿不到原文。
- 验证证据: 临时探针 TooltipProbe.cs v5（TrickleDown TooltipEvent 回调 + Inspector 树 dump；测后已删除）。TooltipProbe.log 关键行：10:52:05.909 dump selection=Directional Light tooltipElements=0；10:55:26.311 dump selection=Directional Light tooltipElements=0；10:55:27.890 dump selection=Main Camera tooltipElements=0；10:55:26.309 / 10:55:29.603 / 10:55:40.588 / 10:55:40.891 [InspectorWindow] tooltip=（空载荷，真鼠标悬停期间）。环境：Unity 2022.3.62f3c1 + D:\Work\Unity\Test + SampleScene。探针脚本与日志已删除（Assets 恢复原状）。

## 2026-12-16 10:56 · 重要变更：规格 feature-tooltip-zh 机制段路线 A→路线 B
- 结果: 依 M0 判定修订规格核心机制为 Harmony 补丁托管 tooltip 源（简报 §6）；约束新增 Harmony 依赖与签名漂移风险；验收标准（用户可见行为）不变。受影响任务：T-003/T-004/T-005 已修订，新增 T-014（IL 探查）。建议 ADR：路线选型变更牵动 internal API 灰区与版本跟随成本，待 /project-decision 落笔。

## 2026-12-16 11:05 · 任务完成：T-001 编写主功能规格 feature-tooltip-zh
- 任务: T-001 编写主功能规格 feature-tooltip-zh
- 结果: 规格创建完成，并依 M0 判定修订为路线 B 机制；六段（范围/不在范围/约束/异常边界/验收标准/对应模块）齐全。
- 验证证据: 用户 2026-12-16 明确指令「选路线 B 并写 ADR，然后开始开发」，视为对规格的确认；docs/specs/feature-tooltip-zh.md 覆盖全部必填段落，验收标准逐条可验证。

## 2026-12-16 11:05 · 重要变更：ADR 0001 Tooltip 汉化机制选定路线 B
- 结果: ADR 0001 记录路线 B（Harmony 补丁托管 tooltip 源）选型与否决路线 A/语言包/po/DLL 替换的理由；docs/README.md ADR 清单已同步；规格待确认项中「路线 B 成本确认」随用户指令解除。

## 2026-12-16 11:10 · 任务完成：T-014 IL 探查 tooltip 源方法
- 任务: T-014 IL 探查 tooltip 源方法
- 结果: 定位 5 个 tooltip 字面量及其宿主方法签名：`UnityEditor.TransformInspector::OnEnable()`（rotation）、`UnityEditor.TransformInspector/Contents::.ctor()`（position/scaling/precision 三条）、`UnityEditor.RigidbodyEditor/Styles::.cctor()`（mass）；UnityEditor.CoreModule.dll 与 UnityEditor.dll 两程序集均命中同 5 条（类型转发关系）。报告存于 tools/il-probe/report.md。
- 验证证据: tools/il-probe（dotnet 10 控制台工程，引用编辑器自带 Unity.Cecil.dll）`dotnet run` 输出：CoreModule 扫描 6682 类型/43524 方法 hits=5；UnityEditor.dll 扫描 9343 类型/61571 方法 hits=5；字面量与简报 §9 附录 po msgid 一致。

## 2026-12-16 11:10 · 任务完成：T-003 插件骨架（含 Harmony 引入）
- 任务: T-003 插件骨架
- 结果: 建立 package/ 目录骨架：package.json（com.local.inspector-tooltip-zh，厂商段待补）+ Editor asmdef（includePlatforms: ["Editor"]）+ Libs/0Harmony.dll（Lib.Harmony 2.4.3 稳定版 net472）+ TooltipZhBootstrap.cs（[InitializeOnLoad] 在位探针）；Test 项目 manifest 以 file: 引用；仓库重构为 package/ + tools/ + docs/ 分离，消除包根对 tools 的扫描警告。
- 验证证据: Editor.log（D:\Work\Unity\Test 编辑器实例）：`com.local.inspector-tooltip-zh@file:D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\package` 解析成功；`com.local.inspector-tooltip-zh.editor.dll` Bee Csc 编译零错误并 CopyFiles 至 Library/ScriptAssemblies；`[TooltipZh] bootstrap loaded; Harmony in place (0Harmony 2.4.3.0)`；最新刷新周期无警告无错误（bootstrap 行号 11163，其后无 tools 扫描警告）。

## 2026-12-16 11:25 · 重要变更：字典提取过滤规则修订（源规则放宽、取消长度限制）
- 结果: 实证发现 Rigidbody 系 tooltip 的 po 源为 `Modules/PhysicsEditor/RigidbodyEditor.cs`（不在 `Editor/Mono/Inspector/` 下），且 `Mass of this rigid body.` 等短条目被「长度>30」排除；二者均为验收「Rigidbody 悬停正确」所必需。源规则放宽为托管 inspector/editor 源（`Editor/Mono/Inspector/` 或 `*Inspector.cs`/`*Editor.cs`），取消长度限制；规格约束段已修订并记录。

## 2026-12-16 11:25 · 任务完成：T-006 字典载体与常用种子
- 任务: T-006 字典载体与 ~300 条常用种子
- 结果: package/Data/tooltip-dict.seed.json（事实来源，过滤后 1391 条中按家族配额选 300 条种子）+ package/Editor/Generated/TooltipDictionarySeed.cs（内嵌 JSON 字符串）+ package/Editor/TooltipDictionary.cs（纯 C# 加载器：预解析内存字典、Lookup 单次哈希查找、未命中返回 null、ApplyOverrides 覆盖钩子；无 Unity 依赖）。
- 验证证据: tools/dict-test 离线 harness `dotnet run` 输出 ALL PASS——count=300；position 命中「此游戏对象相对于父级的局部位置。」；mass 命中「此刚体的质量。」；未收录返回 null；覆盖注入生效且不改总数。生成器 tools/dict/extract_and_gen.py 可重复运行。

## 2026-12-16 11:37 · 任务完成：T-004 Harmony 补丁 tooltip 源托管方法
- 任务: T-004 Harmony 补丁 tooltip 源托管方法
- 结果: 对 EditorGUIUtility.TrTextContent 带 tooltip 的 3 个重载打 postfix 补丁（手动 `Harmony.Patch` + `HarmonyMethod`，逐方法施加、不依赖发现机制；同时覆盖 UnityEditor.dll 与 UnityEditor.CoreModule.dll 两份类型副本，patched=6）；命中时改写返回 GUIContent 的 tooltip 属性为中文，未命中原样放行；label 及其余参数不动；总开关 EditorPrefs 预读。prefix ref 参数改写在 Harmony 2.4.3 实测不生效、postfix 参数须按名称逐字匹配目标参数名（key/text/tooltip/icon 等）——两条踩坑均已固化在代码注释。临时验证脚本 TooltipVerify.cs 验收后已删除。
- 验证证据: Editor.log「[TooltipZh] patches applied (manual v2), patched=6」；TooltipVerify.log 11:35:54 周期：hit tooltip=「此游戏对象相对于父级的局部位置。」、miss=英文原文、4 参重载 arg2 未命中放行、label-only 空；用户真鼠标悬停 Transform Position 行确认「中文弹层 + 英文标签」；离线编译检查 0 警告 0 错误。

## 2026-12-16 11:40 · 任务完成：T-005 生命周期管理
- 任务: T-005 生命周期管理（域重载重施补丁、不重复、失败降级）
- 结果: 补丁经 [InitializeOnLoad] 静态构造每域加载重施（新域无旧补丁），逐方法手动 Patch 天然不重复；失败路径 catch → Console 警告 + 全英文降级。补丁位于 TrTextContent 方法级，不依赖窗口生命周期（无窗口注册/重扫需求）。
- 验证证据: Editor.log 三个域重载周期（11:28:15 / 11:35:54 / 11:40:08）均输出「patches applied (manual v2), patched=6」且计数恒定（无重复施加）；降级路径实测触发过一次（postfix 参数名不匹配周期）：警告「patch apply failed, degrading to English tooltips」后编辑器正常运行、tooltip 全英文；多次 Ctrl+R 重编译周期零 CS 错误。Inspector 关闭重开后的悬停复核留 T-008 走查（补丁与窗口无关）。

## 2026-12-16 11:40 · 任务完成：T-007 菜单总开关 + EditorPrefs 持久化
- 任务: T-007 菜单总开关 + EditorPrefs 持久化
- 结果: 菜单 Window/Inspector Tooltip ZH/Enabled（Validate 刷新勾选态）切换 EditorPrefs「TooltipZh.Enabled」；postfix 每次调用预读该键；关闭态用原始英文原文回写 GUIContent（含 s_GUIContents 缓存路径），保证关闭即时全英文。
- 验证证据: TooltipSwitchVerify.log 11:40:08（UTF-8）：initial pref=True；反射 Toggle→pref=False；off 态 tooltip=英文原文；Toggle→pref=True；on 态 tooltip=「此游戏对象相对于父级的局部位置。」。菜单 UI 点击与编辑器重启持久复核留 T-008 走查（EditorPrefs 持久为机制保证）。

## 2026-12-16 12:10 · 任务完成：T-008 M1 验收走查
- 任务: T-008 M1 验收走查（简报 §7 标准 1–6）
- 结果: M1 阶段全部通过（⑥ 官方中文包按用户决定记 N/A）。① 悬停矩阵：Transform position/rotation/scaling、Rigidbody mass/gravity/drag/angular-drag/interpolate 等中文；未收录行（Light Type、Camera FoV Axis、BoxCollider Material、Layer Overrides 内部参数）英文降级——归类为官方译文存在但不在 M1 种子/当时源规则内，转 M2 扩源规则覆盖；② 总开关：关→英文即时、开→中文即时、勾选态可见；③ Inspector 关闭重开后中文；④ 域重载后中文；⑤ 零报错。
- 验证证据: 用户走查回报（多轮）：缺陷发现轮「1：有勾 2：中文 3：没有闪一下，勾消失 4：还是中文 5：中文」→ 修复后终轮「可以了，都通过」；Editor.log 自 11:40 域重载起 0 error CS / 0 异常 / 0 补丁警告（12:10 复扫同结论）；4 张弹层截图（Rigidbody/Light/Camera/BoxCollider）存会话附件。
- 备注: 走查暴露并修复两缺陷——① Menu.SetChecked 误传 prefs key 致勾选态不显示（改传菜单路径）；② 开关对存活 GUIContent 实例不即时生效（Inspector 内容对象仅窗口创建/域重载时构建；新增 TooltipSwitchSweep 追踪实例、切换时批量重求值）。

## 2026-12-16 12:15 · 任务完成：T-009 po 字典提取工具
- 任务: T-009 po 字典提取工具（源规则 v2.1）
- 结果: tools/dict/extract_full.py 产出 package/Data/tooltip-dict.full.json（2908 条 + 统计 + 源分布 Top25 + 未翻译清单 1 条「...」排除），并重新生成内嵌字典 package/Editor/Generated/TooltipDictionarySeed.cs（2908 条，M2 产品字典）；spotcheck.md 提供高频前 20 条校对样本；machine-translations.json 机翻 3 条已合并（待用户确认，T-010）。
- 验证证据: keptTotal=2908 / untranslatedTotal=1；离线编译 0 错误；tools/dict-test ALL PASS（count=2908、position/mass 命中、miss=null、override 生效）；走查英文行 Light Type、Camera FoV Axis 已在集内带中文。回归暴露并修复两规则缺陷：v2 子串 `/Editor/` 漏 `Modules/PhysicsEditor/`（mass FAIL 暴露）→ v2.1 目录分量匹配；`Properties...` 双译文后者覆盖 → 提取与加载器均改首现优先。

## 2026-12-16 12:20 · 任务完成：T-010 字典校对与补缺
- 任务: T-010 字典校对与补缺
- 结果: 机翻 3 条经用户确认采纳（machine-translations.json）；官方拗口译文 2 条经用户确认修正（translation-fixes.json：closest/furthest point to Camera）；官方「中文[英文]」括号风格保留；高频前 20 条抽查合格（spotcheck.md 存档）。修正与机翻在提取时合并进全量集并重新生成内嵌字典。
- 验证证据: 用户回报「ok」确认默认策略；重跑 extract_full 后内嵌字典含修正译文；离线编译 0 错误；dict-test ALL PASS 保持。

## 2026-12-16 12:20 · 任务完成：T-011 Preferences 设置页 + 分类开关
- 任务: T-011 Preferences 设置页 + 分类开关（Inspector / Add Component / 其他 EditorWindow）
- 结果: Preferences → Tooltip ZH 设置页（总开关 + 三分类开关，EditorPrefs 持久）；分类语义 = 字典条目源分类（extract_full.category_of：inspector / addcomponent / other）；补丁门控与 TooltipSwitchSweep 按任意开关变化对存活实例批量重求值（即时生效）。addcomponent 分类当前无 .cs 源命中（Add Component 菜单 tooltip 多为原生源），开关保留为预留位。
- 验证证据: TooltipCatVerify.log 12:19:31：inspector off→EN / on→ZH；other off→EN / on→ZH；master off→EN / on→ZH；分类判定 InsString=inspector、OtherString=other；Editor.log 域重载后 patched=6、0 error CS；离线编译 0 警告 0 错误。临时验证脚本已删除。

## 2026-12-16 12:25 · 任务完成：T-012 自定义覆盖/扩展字典文件
- 任务: T-012 自定义覆盖/扩展字典文件（Assets/TooltipZh/**/*.json）
- 结果: 约定目录 + 同键覆盖/新键扩展；支持数组形与映射形两种 JSON；结构非法（括号失衡/未闭合字符串/顶层标量/无可识别条目）忽略并 Console 警告；2s 节流重扫热加载，签名变化时重置基线再按序重放（删除覆盖文件后行为可预期）。加载器零外部依赖（手写结构校验）。
- 验证证据: TooltipT12Verify.log 12:25:04：override=自定义译文ZZZ、extension=新键ZH、TrTextContent 跟随覆盖；非法文件后其余覆盖保留；删除后回退官方中文。Editor.log：overrides loaded files=1/entries=2/invalid=0 → files=2/entries=2/invalid=1 + 「invalid override file skipped: bad-test.json」警告 → files=0 回退。离线 dict-test 增 array/map/invalid/ResetToBase 四例 ALL PASS。临时脚本与测试文件已删。

## 2026-12-16 12:37 · 重要变更：字典覆盖策略 v3（全量 po 覆盖）
- 结果: 依用户诉求「官方组件有悬停显示的都从英文变中文」升级覆盖策略 v3：取消源规则与句状过滤、剥离官方「中文[English]」括号后缀；字典 2908 → 12147 条（未翻译 1656 条保持英文为官方无译文所致）。走查残留英文三行回归全中文。规格约束段修订 4 同步；残留缺口立 T-015 机翻补齐。
- 验证证据: TooltipT13Verify.log 12:36:39：BoxCollider Provides Contacts→「此碰撞器是否在没有任何 MonoBehaviour 监听器的情况下提供接触」、Layers to include→「产生碰撞时要包含的层」、AudioSource Output→「设置声音是首先通过音频混合器播放还是直接播放到音频监听器」；extract_full keptTotal=12147/untranslatedTotal=1656；离线编译 0 错误；dict-test ALL PASS。临时脚本已删。

## 2026-12-16 12:47 · 重要变更：发现原生文档库 tooltip 不可达限制（已知限制）
- 结果: 走查反馈 AudioSource 多行仍英文（Loop/Mute/Bypass 等）。证据链：① 深度 dump（depth 40）Inspector 树 walked=42、tooltipElements=0——属性行不在托管 UIElements 树；② IL：Loop 行 = FindProperty("Loop") + EditorGUILayout.PropertyField(SerializedProperty)，不经 TrTextContent；③ po 源 = Editor/Src/AutoDocumentation.cpp（原生文档系统）+ 「Editor-Missing:Missing detected at runtime」；④ 全程序集扫描无托管 documentation-tooltip 解析器。结论：文档库 tooltip 由原生属性表→原生文档库绘制，托管钩子（ADR 0001 范围）不可达；翻译需改原生/二进制（简报 §3 已因 EULA/脆弱性否决）。TrTextContent 源 tooltip（多数组件行）不受影响，v3 覆盖有效。
- 验证证据: TooltipDeepDump.log 12:45:35（walked=42/0）；il-probe --disasm AudioSourceInspector（PropertyField 无 TrTextContent）；--scan-methods tooltip/documentation 无解析器；诊断脚本 check_membership.py（msgid 在字典带中文但运行时英文，佐证不可达）。临时脚本已删。

## 2026-12-16 12:50 · 任务完成：T-013 M2 全量验收走查
- 任务: T-013 M2 全量验收走查（简报 §7 全部条目 + M2 增项）
- 结果: 全部通过（⑥ 官方中文包按用户决定 N/A）。M2 增项：覆盖率（v3 全量 12147 条，①类缺口归零）、校对（T-010）、设置页/分类开关（T-011 程序化验证）、自定义文件（T-012 程序化验证）；②类原生文档库 tooltip 限制归档（规格「不在范围」+ 12:47 重要变更）。
- 验证证据: M1 走查轮（用户回报 + 4 截图）；M2 走查轮（v2 截图暴露①类英文行）；v3 回归 TooltipT13Verify.log 三行 ZH；用户确认 Output 行中文、「另外两个通过」；零报错：各域重载周期 Editor.log 扫描 0 error CS / 0 异常；域重载与 Inspector 重开复核中文；②类限制证据链（深度 dump walked=42/0、IL FindProperty+PropertyField、po 源 AutoDocumentation.cpp、扫描无托管解析器）。临时脚本均已删。

## 2026-12-16 12:55 · 任务取消：T-015 po 未翻译机翻补齐
- 任务: T-015 po 未翻译 1656 条机翻补齐
- 结果: 范围经证据证伪取消。IL 代理集（TrTextContent 调用点 ldstr ∩ po 未翻译 = 699 条）全为片段/标识符（`-Z`、`.NET 2.0`、`...` 等），句状者 0——非 tooltip，机翻无意义；句状未翻译条目中「托管 inspector/editor 源」= 0——①类残差已清零（v3 + 机翻 3 条），句状未翻译者全部源自原生/包外源（②类文档库路径，托管不可达，已归档为已知限制）。无可行机翻工作。
- 验证证据: tools/dict/tooltip-literals.txt（6137 字面量）、candidates.json（699，句状 0）、candidates-v2.json（0 条）；full.json untranslated=1656 的源分布回查（extract_and_gen.parse_po 首现源目录分量判定）。

## 2026-12-16 13:20 · 重要变更：路线 A′ 拦截器上线（托管 UIElements UI 覆盖）
- 结果: 用户三图提问触发判定：Min Distance=②类原生文档（不可达）；Vignette/Bloom 不在 po（包 UIElements 控件，tooltip 挂 element.tooltip）→ 路线 A′（TrickleDown TooltipEvent 改写 evt.tooltip + 兜底 element.tooltip）验证生效。探针逻辑产品化为 TooltipZhEventInterceptor（含总开关/分类门控、节流重扫去重）；机翻补充通道上线（po 不存在字符串直接入字典：Vignette color. / Bloom tint 两条）；字典 12147 → 12149。规格机制段补 A′ 说明。
- 验证证据: 用户悬停回报：Vignette→中文、Bloom→中文、Min Distance→英文（对照符合预期）；探针 TooltipA2Probe 日志确认事件携带文本并改写生效；临时探针已删。

## 2026-12-16 13:36 · 重要变更：覆盖审计发现并补齐两类漏网
- 结果: IL 级审计（82 个包编辑器程序集 + 2 个 UnityEditor 程序集，8092 个 tooltip 字面量源）发现两类「本可翻译但未覆盖」：(a) **IMGUI GUIContent::.ctor tooltip 路径**——此前 postfix/TrickleDown 均不覆盖；补 postfix 补丁（构造为 void，Harmony 禁 __result「Cannot get result from void method」，改 __instance 读写；实测签名 (string,string)/(Texture,string)/(string,Texture,string)）；(b) **3390 条字典缺失字符串**（句状 745，URP/HDRP/Playable/Input 等包 UI 描述）——首批机翻 119 条入字典（12149→12268），余 ~569 条立 T-016 分批。补丁计数 6→9 验证。
- 验证证据: Editor.log「patches applied (manual v2), patched=9 [gui:UnityEngine.IMGUIModule=type c2=ok c2=ok c3=ok]」+ 其余程序集 notype 注记；离线编译 0 错误；il-probe --gui-ctors 实测签名清单；失败坑「Cannot get result from void method ... .ctor」留档。

## 2026-12-16 13:50 · 任务完成：T-016 余量句状缺字典机翻分批补齐
- 任务: T-016 余量句状缺字典机翻分批补齐
- 结果: 六批机翻全部完成（machine-translations.json 共 687 条；用户指令免逐批请示、连续推进）；字典 12508 → 12831；句状缺字典候选 688 条清零（2 条含乱码字符的边缘条目跳过、1 条重复串首现优先去重）。
- 验证证据: extract_full keptTotal=12831 / untranslatedTotal=1656（余量为非句状片段或原生源，非托管 tooltip）；离线编译 0 错误；machine-translations.json JSON 合法（687 条）；随机抽查 10 条（seed 42）质量合格；Editor.log 13:49 域重载周期应用。

## 2026-12-16 14:10 · 其他：Project Settings 悬浮提示判定为②类（原生文档路径）
- 结果: 用户报 Project Settings → Physics → Gravity 悬停仍英文（该串在 po 带中文、字典在列，源 AutoDocumentation.cpp）。log-only 探针实测：Settings 窗悬停**无任何 UIElements TooltipEvent**（探针零记录、无编译错误）→ 弹层由原生文档服务直接绘制，与 Inspector 原生属性表行（AudioSource Loop、Min Distance）同族；无托管切点，现方案翻译不了。规格限制条款扩展明确含 Project Settings。
- 验证证据: TooltipSettingsProbe（仅记录不改写）用户悬停期间零记录；Editor.log 无探针编译错误；diagnose_settings.py 证实串在 po 带中文且在 full.json。探针已删。

## 2026-12-16 14:25 · 重要变更：收尾三件套完成（定名改名、README 使用说明、GitHub v0.1 发布）
- 结果: 包定名 com.xiake-1.inspector-tooltip-zh（package.json + asmdef 文件同步改名、meta 保留防 guid 漂移；Test 项目 manifest 同步）；根 README 增「使用说明」节（安装/开关/自定义字典/已知限制/目标环境）；GitHub 公开仓库 xiake-1/unity-tooltip-zh 建立并发布 v0.1（main 推送 + tag v0.1 + Release 含安装说明）。
- 验证证据: Editor.log「com.xiake-1.inspector-tooltip-zh@file:D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\package」解析成功、patched=9、0 error CS；git commit 98 files、gh repo create/push/tag/release 成功（https://github.com/xiake-1/unity-tooltip-zh 与 releases/tag/v0.1）。

## 2026-12-16 14:35 · 重要变更：包身份改名 unity-tooltip-zh（v0.2 发布）
- 结果: 用户指令「改成 unity-tooltip-zh，GitHub 安装同名」：package name=com.xiake-1.unity-tooltip-zh、displayName=unity-tooltip-zh、version 0.2.0；asmdef 同步改名（meta 随迁防 guid 漂移）；Test manifest 同步；GitHub 发布 v0.2（tag + Release，安装 URL `…git?path=/package#v0.2`）；v0.1 保持不动作历史版本。
- 验证证据: Editor.log「com.xiake-1.unity-tooltip-zh@file:D:\Work\Deepseek\Plugins\Unity\Unity-Tooltip-ZH\package」解析成功、patched=9、0 error CS；git push main+tag v0.2（commit b066a90）；gh release v0.2（releases/tag/v0.2）。

## 2026-12-16 14:45 · 重要变更：展示名改插件风格命名（v0.3 发布）
- 结果: 用户指令「与其他插件命名一致：首字母大写、无连字符、用空格」：displayName=「Unity Tooltip Zh」（version 0.3.0）；内部 scoped 名 com.xiake-1.unity-tooltip-zh 不变（Unity 命名规则不允许空格）；GitHub 发布 v0.3（tag + Release，安装 URL #v0.3）。
- 验证证据: Editor.log 包解析成功、patched=9、0 error CS；git commit 98dd6f6 + tag v0.3 + push；gh release v0.3（releases/tag/v0.3）。

## 2026-12-16 14:55 · 重要变更：片段全量机翻完成 + 乱码边缘串修复（字典 13417）
- 结果: 699 片段候选全量处理：639 条语言性分 4 批机翻入表，60 条非语言性（纯符号/尺寸/代码）与品牌/版本/标识符类（.NET、CoreCLR、IL2CPP、RT x、UV 语义码、[模板占位] 等）跳过；乱码 2 条以三键变体修复（弯引号 / 直引号 / po 原样 U+FFFD——po 源文件本身含 U+FFFD，运行时串引号形态不可静态确证，三变体全覆盖）；字典 12831 → 13417。
- 验证证据: extract_full keptTotal=13417 / untranslatedTotal=1022；字典含 6 条 Prevent Updates 键（含 U+FFFD 变体）；离线编译 0 错误；Editor.log 域重载周期应用。
- 备注: 片段多为标签字面量，钩子仅查询 tooltip 参数，实际命中率取决于运行时路径；自定义字典（Assets/TooltipZh/）仍为最终兜底。

## 2026-12-16 15:05 · 其他：v0.4 tag + Release 发布
- 结果: package.json 版本 0.4.0；tag v0.4 与 GitHub Release v0.4 发布（字典 13417 条更新承载版）；安装 URL #v0.4。
- 验证证据: git commit f512bf0 + tag v0.4 + push；https://github.com/xiake-1/unity-tooltip-zh/releases/tag/v0.4。

## 2026-12-16 14:42 · 其他：②类分支尝试收尾——托管范围不可行
- 结果: 分支 feature/native-doc-tooltips 尝试收尾。证据链：① rescan 版探针记录 EVENT ProjectSettingsWindow | (null) ×N（事件触发但载荷空）；② 定时深树 dump：ProjectSettingsWindow walked≈6 / InspectorWindow walked≈8、tooltipElements=0（行内容不在托管树，原生控件宿主）；③ gravity 串不在托管字面量集；④ 无托管文档 getter。结论：②类弹层由原生文档服务绘制、托管无切点；唯一彻底解法（原生二进制 patch）仍否决。②类维持已知限制；ADR 0002 补结论段；规格限制段同步证据。
- 验证证据: TooltipNativeProbe.log 14:38:23–14:40:21（EVENT null 行 + AUTODUMP 0/5-8/0 行）；探针已删。分支是否合入 main 由用户定。

## 2026-12-16 15:35 · 重要变更：PropertyEditor NRE 刷屏根因与修复（Harmony 动态加载）
- 结果: Console NRE 刷屏（PropertyEditor.RebuildContentsContainers/Update 原生空引用，数千次）根因＝Burst 入口扫描哈希 0Harmony.dll（net472 2.4.3 元数据缺陷 → BadImageFormatException "Read out of bounds"）→ 编译服务异常。修复＝HarmonyBridge 以 Assembly.LoadFrom 动态加载 0Harmony（不进程序集元数据引用表 → Burst 不再哈希）；包根经 PackageInfo.FindForAssembly + 回退搜索；Harmony 2.4.3 无 Patch(original,...) 直调 → CreateProcessor → AddPostfix(MethodInfo) → Patch()。验证 patched=9（TrTextContent 6 + GUIContent 3）、NRE 归零、悬停中文复核通过。
- 验证证据: Editor.log「[TooltipZh] patches applied (reflection v3), patched=9」；近 150 行 0 NullReferenceException；用户复核「中文+不刷」；离线编译 0/0。隔离测试（无包停刷/有包刷）确认归属；②类 po 源实验证伪（msgid 改中文重启后弹层仍英文）且 po 已恢复备份。
- 备注: tools/harmony-meta-test 保留；po 备份 zh-hans.po.exp-backup 保留待用户清理。

## 2026-12-16 · 扩展属性提示拦截
- Unity 2022.3.62f3c1 批处理验证通过。新增 SerializedProperty.tooltip 后置补丁与 TooltipView.Show 前置补丁，11 个补丁安装成功。AudioSource 的 Bypass、Loop、Mute、Min Distance 和 Physics Gravity 返回中文提示，标签仍为英文。实际悬停弹窗及开关切换待交互复核。
- 此结果修正了先前关于原生文档提示无托管入口的判断。离线编译与字典测试通过。

## 2026-12-16 · 修复布局恢复期间的 Inspector 空引用
- DockArea 反序列化触发 TrTextContent 补丁读取 EditorPrefs，导致 AssetBundleNameGUI 初始化失败。安装补丁前读取开关，菜单与设置页保存后刷新缓存，补丁只读内存。
- 临时工程 Unity 2022.3.62f3c1 加载默认布局，1 个 Inspector，100 次更新无 GetBool 或 PropertyEditor 异常。Bypass Effects 总开关与 other 内存状态切换均可恢复中英文。离线编译、字典测试通过。

## 2026-12-16 · 提示读取、字典与构建隔离
- 11 个补丁精简为 4 个独立安装点。取消窗口扫描、树改写和 GUIContent 追踪，关闭时跳过翻译和覆盖目录扫描。内置字典单次解析，严格校验覆盖文件并整体替换覆盖层。
- Unity 2022.3.62f3c1 独立工程加载布局，4/4 安装成功。GUIContent、TrTextContent 和 TooltipEvent 同一对象通过新增、修改、删除覆盖与恢复英文验证。反射调用 TooltipView.Show，读取 Bypass Effects 弹窗，other 缓存开关依次显示中文、英文、中文。未手动遍历所有窗口。
- Harmony 限定 Editor 且禁用自动引用。Windows x64 空场景构建成功，输出未发现 Harmony 或插件 DLL。离线编译无警告错误，字典回归测试通过。

## 2026-12-16 17:05 · v0.5 发布准备
- 包版本由 0.4.0 升至 0.5.0，UPM 安装标签为 v0.5。用户确认将 feature/native-doc-tooltips 合回 main，取代此前暂不合并的决定。
- 新增 ADR 0003，更新功能规格、开发入口、验证说明及当前状态。手动悬停复核单列 T-017。

## 2026-12-17 17:20 · 重要变更：v0.6 包级 tooltip 补丁与词典补全
- 新增 InputPackageTooltipPatch（Input System UI 输入模块：无提示字段注入中文 + 包文案翻译，独立 Harmony 实例，受总开关与 inspector 分类门控）与 ExtraPackageTooltipPatch（cinemachine、legacyinputhelpers、purchasing、splines、services.core、adaptiveperformance、codecoverage、2d.tilemap.extras、addressables、timeline、test-framework、burst 共 12 包翻译表，累计 374 条）。
- 机翻通道补全部分缺译的官方包（HDRP、VFX Graph、URP、probuilder、psdimporter、ai.navigation、aseprite、2d.sprite 等，+858 条）；内嵌词典 13,417 → 14,471 条。
- 验证证据: dotnet build tools/editor-compile-check 0 警告 0 错误；逐包缺译审计 13 包 missing=0（仅 probuilder 1 条拼接残句与 8 条运行时拼接残句、1 条空提示刻意保留，运行时字符串不匹配）。

## 2026-12-17 17:25 · 重要变更：v0.6 发布与 Test 项目安装
- 包版本 0.5.0 → 0.6.0；提交 d7ac317、tag v0.6 推送 origin；GitHub Release v0.6 创建（https://github.com/xiake-1/unity-tooltip-zh/releases/tag/v0.6）。
- Test 项目（D:\Work\Unity\Test）manifest 由 file: 本地引用切换为 git?path=/package#v0.6，编辑器下次启动按 tag 解析；Plugins 项目保持 v0.5。
- 验证证据: git ls-remote --tags origin 存在 refs/tags/v0.6；gh release view v0.6 成功；Test manifest.json 该行指向 #v0.6。
