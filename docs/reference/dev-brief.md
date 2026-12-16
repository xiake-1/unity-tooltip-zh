# Unity Inspector Tooltip「只汉化悬停提示」插件 — 开发简报

> 日期：2026-12-16 ｜ 状态：分析完成，待开发 ｜ 用途：自包含开发输入，可直接作为新会话/新工作区的上下文。
> 本文档中所有路径、版本号、命中数均为在目标机器上实证所得，非推测。

---

## 1. 需求与范围

**目标**：Unity 编辑器中，组件/属性**悬停时显示的 tooltip 解释文字改为中文**；**原位置的字段标签保持英文不变**。

**示例**（用户截图）：
- Transform 组件的 `Position` 行，悬停 tooltip：`The local position of this GameObject relative to the parent.` → 应显示中文；
- 标签 `Position` 本身 → 保持英文。

**非目标**：
- 不做编辑器整体汉化（菜单、标签、组件名等保持英文）；
- 不修改游戏运行时行为；
- 首选不修改编辑器二进制文件、不修改编辑器语言包。

---

## 2. 环境事实（已实证）

| 项 | 值 |
|---|---|
| Unity 项目 | `D:\Work\Unity\Test` |
| 编辑器版本 | **2022.3.62f3c1**（官方 Unity，`ProjectSettings/ProjectVersion.txt`） |
| 编辑器安装 | `D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1` |
| 并存编辑器 | `D:\Soft\Work\Unity\TuanjieEditor\2022.3.62t8`（团结引擎；其 `Data\Localization` 目录不存在同路径 po，**未验证**，项目当前不用它） |
| 语言包 | `…\Editor\Data\Localization\zh-hans.po`（UTF-8，**13974 条 msgid，12294 条已有中文 msgstr，仅 6 条空**） |
| 托管程序集 | `…\Editor\Data\Managed\UnityEditor.dll`、`…\Data\Managed\UnityEngine\UnityEditor.CoreModule.dll` |
| UIElements 模块 | `…\Data\Managed\UnityEngine\UnityEngine.UIElementsModule.dll`（**已确认含 `TooltipEvent` 类型**，2022.3 可用） |

**关键实证**（对安装目录约 10GB / 93100 个文件做 UTF-8 + UTF-16 双编码二进制扫描）：
字符串 `local position of this GameObject` 仅命中 4 处：
1. `Data\Localization\zh-hans.po`（msgid，第 16869 行）；
2. 同目录 `zh-hans.po.bak`；
3. `Data\Managed\UnityEditor.dll`（UTF-16 字面量 ×1）；
4. `Data\Managed\UnityEngine\UnityEditor.CoreModule.dll`（UTF-16 字面量 ×1）。

po 中该条目的源码注释：`#: Editor/Mono/Inspector/TransformInspector.cs:18`，译文：`此游戏对象相对于父级的局部位置。`

**结论（tooltip 的完整链路）**：
内置组件 Inspector 由**托管 C#**（`UnityEditor.CoreModule.dll` 内的 `Editor/Mono/Inspector/*` 源）提供 tooltip 英文字符串 → 经 **UIElements** 的 VisualElement `tooltip` 显示 → 若编辑器语言为中文，再经 **gettext（.po/.mo）目录**做全局字符串替换。

---

## 3. 路线决策

| 路线 | 说明 | 结论 |
|---|---|---|
| 官方中文语言包（Preferences→Language→Chinese） | gettext 全局无差别替换，标签/组件名一起变中文（如 `Rigid Body`→`刚体[Rigid Body]`） | **否决**：违背「标签保持英文」 |
| 自改 `zh-hans.po` 只翻 tooltip | 需改编辑器安装目录文件、全局生效、升级/修复即丢失、还得反译大量非 tooltip 条目 | **否决**：invasive 且脆弱 |
| DLL 内字符串直接替换 | 字面量已证实存在，但中文长度不同需重建 #US 堆 | **否决**：脆弱、EULA 风险 |
| **A. TooltipEvent 显示层拦截（主路线）** | 纯编辑器插件，在 tooltip 显示前改写文本 | **采纳** |
| **B. Harmony 补丁托管源（备路线）** | 补丁提供 tooltip 的托管方法 | **备选**（仅当 A 实测不覆盖时启用） |

**决策点（开发前必做，见 §5）**：实测内置组件属性行的 tooltip 是否真的触发 UIElements `TooltipEvent`。2022 的 Inspector 已 UIElements 化，概率很高；但内置 property sheet 绑定由原生生成，存在极小概率绕过该事件。

---

## 4. 路线 A 设计（主开发目标）

### 4.1 插件形态
- UPM 包（如 `com.<you>.inspector-tooltip-zh`）或 `Assets/<Plugin>/Editor` 单目录；
- 仅 editor assembly（`Editor` 文件夹 / asmdef 加 `includePlatforms: ["Editor"]`）；
- `[InitializeOnLoad]` 启动，无运行时依赖，不需要 Harmony。

### 4.2 核心机制（官方公开 API）
对每个 `EditorWindow.rootVisualElement` 注册 **TrickleDown** 的 `TooltipEvent` 回调：

```csharp
wnd.rootVisualElement.RegisterCallback<TooltipEvent>(OnTooltip, TrickleDown.TrickleDown);

static void OnTooltip(TooltipEvent evt)
{
    var zh = Dictionary.Lookup(evt.tooltip);   // 未命中返回 null
    if (zh != null)
    {
        evt.tooltip = zh;
        evt.StopPropagation();                  // 仅命中时截断，未命中原样放行
    }
}
```

性质：只改 tooltip 弹层文本，**标签/表头天然不受影响**；未收录字符串原样显示英文；官方中文包已开启时原文已是中文、字典不命中、直接放行，不冲突。

### 4.3 生命周期管理（工程重点）
- `[InitializeOnLoadMethod]` 首次扫描 `Resources.FindObjectsOfTypeAll<EditorWindow>()` 并注册；
- 新窗口/停靠变化：`EditorApplication.update` 内**节流**（1–2s）重扫，用 `HashSet<VisualElement>` 去重，避免重复注册；
- 域重载/脚本编译：静态状态自动清空，`InitializeOnLoad` 重跑即可；
- 窗口销毁：回调随 VisualElement 销毁自然失效，无需手动反注册（重扫去重兜底）；
- 注册时 `try/catch` 保护（个别窗口 `rootVisualElement` 可能未就绪）。

### 4.4 字典（EN→ZH）
- 载体：包内嵌 JSON/CSV（`key = 英文原文`，`value = 中文`）；允许用户在项目 `Assets/` 放自定义覆盖/扩展文件；
- **数据来源（推荐）**：从官方 `zh-hans.po` 一次性提取——过滤条件：`#:` 注释路径含 `Editor/Mono/Inspector/` **且** msgid 为句状（以 `.` 结尾、长度 > 30），即 tooltip 子集；官方译文质量已不错，人工校对高频部分，缺失机翻补齐；
  - 注意：`Inspector/*.cs` 来源里也混有标签条目（如 `Assembly Definition`），但**无害**——钩子只替换 tooltip 显示文本，标签永不命中；如需更干净可再加句状过滤；
- 未命中 → 返回 null → 显示英文原文（优雅降级）。

### 4.5 开关与设置
- 菜单总开关（如 `Window/Inspector Tooltip 中文`）+ Preferences 页；
- 可选分类开关：Inspector / Add Component 菜单 / 其他 EditorWindow；
- 状态用 `EditorPrefs` 持久化。

### 4.6 性能
每次 tooltip 显示仅一次字典查找，可忽略；**禁止**在回调内做 IO/重计算（翻译结果可预加载为内存字典）。

---

## 5. M0 实测计划（开发前必做，约 10 分钟）

临时探针脚本（验证后删除）：

```csharp
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

[InitializeOnLoad]
static class TooltipProbe
{
    static TooltipProbe() { EditorApplication.delayCall += Scan; }
    static void Scan()
    {
        foreach (var w in Resources.FindObjectsOfTypeAll<EditorWindow>())
            try { w.rootVisualElement.RegisterCallback<TooltipEvent>(
                e => Debug.Log($"[TooltipProbe] {e.tooltip}"), TrickleDown.TrickleDown); }
            catch { /* 窗口未就绪 */ }
    }
}
```

操作：打开场景选中带 Transform/Rigidbody 的物体，悬停 `Position`、`Mass` 等行，看 Console。
- **触发且原文与 po msgid 一致** → 路线 A 成立，进入 §4 开发；
- **不触发** → 走 §6 路线 B。

---

## 6. 路线 B 设计（备选）

- tooltip 源在 `UnityEditor.CoreModule.dll` 的托管方法（源类如 `TransformInspector`，类型名需 IL 探查：可用编辑器自带的 `Data\Managed\Unity.Cecil.dll` 或最小 ECMA-335 解析器检索对该字面量的 `ldstr` 引用）；
- Harmony postfix/transpiler 使该方法返回中文（或返回查字典后的结果）；
- 字典复用 §4.4 的 po 提取结果；
- 成本：+2–3 天；风险：internal API 灰区、编辑器小版本间方法签名可能漂移（补丁按签名匹配，漂移即失效，需跟随）。

---

## 7. 里程碑与验收标准

| 里程碑 | 内容 | 估时 |
|---|---|---|
| M0 | TooltipEvent 实测判定（§5） | 0.5h |
| M1 | MVP：钩子 + 生命周期管理 + ~300 条常用字典 + 总开关 | 1–2 天 |
| M2 | 全量：po 提取 + 校对 + 设置页 + 自定义扩展文件 | +2–4 天 |

**验收标准**：
1. 悬停 Transform `Position` 显示中文 tooltip，`Position` 标签仍为英文；
2. ≥10 个常用组件（Transform/Rigidbody/Camera/Light/MeshRenderer/BoxCollider/AudioSource/Canvas 等）悬停提示正确；
3. 域重载、脚本重编译、Inspector 窗口关闭重开后无报错、钩子自动恢复；
4. 开启官方中文语言包时不冲突（中文 tooltip 原样放行）；
5. Console 零报错；非 Inspector 窗口行为不受影响（除分类开关外）；
6. 未收录 tooltip 显示英文原文（降级正确）。

---

## 8. 风险与边界

- **TooltipEvent 覆盖率**是路线 A 唯一未验证环节 → M0 先行，失败即切 B；
- po 部分条目 msgstr 仍为英文（如 `Cancel`、`Edit`、`Assembly Definition`）→ 校对阶段处理或机翻兜底；
- 多编辑器并存：本项目只承诺官方 2022.3.62f3c1；团结引擎 2022.3.62t8 未验证，不承诺；
- 编辑器升级后路线 A 天然不受影响（公开 API）；路线 B 需回归。

---

## 9. 附录：字典种子样例（取自官方 zh-hans.po，UTF-8 核对无误）

| msgid（英文原文） | 官方中文 msgstr | po 源码注释 |
|---|---|---|
| The local position of this GameObject relative to the parent. | 此游戏对象相对于父级的局部位置。 | Editor/Mono/Inspector/TransformInspector.cs:18 |
| The local scaling of this GameObject relative to the parent. | 此游戏对象相对于父级的局部缩放。 | 同上 :19 |
| Due to floating-point precision limitations, it is recommended to bring the world coordinates of the GameObject within a smaller range. | 由于浮点精度限制，推荐将游戏对象的世界坐标放置在一个更小的范围内。 | 同上 :20 |
| The local rotation of this GameObject relative to the parent. | 此游戏对象相对于父级的局部旋转。 | 同上 :32 |
| Mass of this rigid body. | 此刚体的质量。 | （po 第 32473 行） |

po 文件位置（本机）：`D:\Soft\Work\Unity\UnityEditor\2022.3.62f3c1\Editor\Data\Localization\zh-hans.po`

---

## 10. 新工作区开工清单

1. 将本文档放入新工作区（仓库根或 `docs/`），作为会话上下文；
2. 确认编辑器路径与版本（§2），如变化先重跑一次二进制扫描定位字符串；
3. 执行 M0 实测（§5）判定路线；
4. 按 §4 开发 M1，按 §7 验收；
5. 字典提取脚本可一次性写个小工具解析 po（过滤条件见 §4.4）。

## 11. 参考链接

- Tooltip event 官方文档（UIElements 事件参考）：https://docs.unity.com/en-us/engine/6000.3/manual/uitoolkits/uielements/uie-events/reference/uie-tooltip-events
- Unity/团结编辑器中文界面设置（语言包方式，背景参考）：https://zhuanlan.zhihu.com/p/701630915
- 编辑器 .po 汉化机制背景（社区参考，内容未经验证、以本地实证为准）：https://blog.csdn.net/weixin_30399155/article/details/99903306