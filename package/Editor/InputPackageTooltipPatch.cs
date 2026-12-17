using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace TooltipZh
{
    // UPM 包输入组件（com.unity.inputsystem / com.unity.ugui EventSystem）的插件级汉化专用脚本。
    // 独立于既有补丁：不修改任何原脚本，自行向相同托管入口叠加 Harmony 处理器。
    // 两类处理：
    //   注入——字段仅有 [SerializeField]、运行时无 tooltip 文案；原值为空时按注入表赋中文（键 = 序列化字段名）。
    //   翻译——字段有英文提示但包文案不在内建词典（官方 po 不覆盖 UPM 包）；按翻译表逐字替换。
    // 与主插件处理器顺序无关：主插件只命中内建词典、空值与未命中值原样放行，双向组合均正确。
    [InitializeOnLoad]
    static class InputPackageTooltipPatch
    {
        // 分类沿用插件分类开关：组件 tooltip 归 inspector。
        const string Cat = "inspector";

        // 注入表：语义来源为包内 XML 文档/注释（这些字段原本没有 tooltip）。
        // 字段名已核实唯一：m_SendPointerHoverToParent 仅 ugui BaseInputModule 序列化（派生模块同为受益者），
        // 其余仅 InputSystemUIInputModule 序列化。
        static readonly Dictionary<string, string> s_Inject = new Dictionary<string, string>
        {
            { "m_SendPointerHoverToParent", "是否将指针悬停事件发送到父级游戏对象。" },
            { "m_DeselectOnBackgroundClick", "点击未命中任何游戏对象时，是否清除当前选择。" },
            { "m_PointerBehavior", "如何处理来自多个设备的指针类输入。" },
            { "m_ScrollDeltaPerTick", "调整发送给 uGUI 组件的滚轮速度的乘数。" },
            { "m_ActionsAsset", "提供下方动作引用的 InputActionAsset。" },
        };

        // 翻译表：英文原文与运行时字符串逐字一致（含 Cursor Lock Behavior 的枚举名插值结果）。
        static readonly Dictionary<string, string> s_Translate = new Dictionary<string, string>
        {
            {
                "The Initial delay (in seconds) between an initial move action and a repeated move action.",
                "首次移动动作与重复移动动作之间的初始延迟（秒）。"
            },
            {
                "The speed (in seconds) that the move action repeats itself once repeating (max 1 per frame).",
                "移动动作重复自身的速度（秒）（每帧最多一次）。"
            },
            {
                "Transform representing the real world origin for tracking devices. When using the XR Interaction Toolkit, this should be pointing to the XR Rig's Transform.",
                "表示追踪设备真实世界原点的 Transform。使用 XR Interaction Toolkit 时，应指向 XR Rig 的 Transform。"
            },
            {
                "Controls the origin point of UI raycasts when the cursor is locked. OutsideScreen is the default behavior and will force the raycast to miss all objects. ScreenCenter will cast the ray from the center of the screen.",
                "控制光标锁定时 UI 射线投射的起点。OutsideScreen 为默认行为，会使射线落空所有对象；ScreenCenter 则从屏幕中心投射射线。"
            },
        };

        static InputPackageTooltipPatch()
        {
            Install();
        }

        static void Install()
        {
            try
            {
                // 与主插件同法：运行时 LoadFrom 包内 0Harmony，不新增程序集引用。
                var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(InputPackageTooltipPatch).Assembly);
                string root = pkg?.resolvedPath ?? "Packages/com.xiake-1.unity-tooltip-zh";
                var dll = Path.Combine(root, "Libs", "0Harmony.dll");
                var harmony = Assembly.LoadFrom(dll).GetType("HarmonyLib.Harmony", true);
                var instance = Activator.CreateInstance(harmony, "com.xiake-1.unity-tooltip-zh.input-package");
                var create = harmony.GetMethod("CreateProcessor", new[] { typeof(MethodBase) });
                if (create == null) throw new MissingMethodException("Harmony.CreateProcessor");

                int count = 0;
                var editor = typeof(UnityEditor.Editor).Assembly;

                // SerializedProperty.tooltip：默认绘制与自定义编辑器 PropertyField 标签的提示来源（注入 + 翻译）。
                var propGetter = typeof(UnityEditor.SerializedProperty)
                    .GetProperty("tooltip", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetGetMethod(true);
                if (Patch(instance, create, propGetter, nameof(PropPostfix), false)) count++;

                // GUIContent.tooltip：覆盖自定义编辑器以 GUIContent/TrTextContent 传入的提示（仅翻译）。
                var contentGetter = typeof(GUIContent).GetProperty("tooltip")?.GetGetMethod();
                if (Patch(instance, create, contentGetter, nameof(ContentPostfix), false)) count++;

                // TooltipView.Show：原生弹窗显示的最后入口（仅翻译）。
                var show = editor.GetType("UnityEditor.TooltipView")?.GetMethod("Show",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { typeof(string), typeof(Rect), editor.GetType("UnityEditor.GUIView", true) }, null);
                if (Patch(instance, create, show, nameof(ShowPrefix), true)) count++;

                Debug.Log("[TooltipZh] input-package patches applied: " + count + "/3");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TooltipZh] input-package patch initialization failed: " + ex.GetBaseException().Message);
            }
        }

        static bool Patch(object harmony, MethodInfo createProc, MethodBase original, string handlerName, bool prefix)
        {
            if (original == null) return false;
            try
            {
                var proc = createProc.Invoke(harmony, new object[] { original });
                if (proc == null) return false;
                var t = proc.GetType();
                var add = t.GetMethod(prefix ? "AddPrefix" : "AddPostfix", new[] { typeof(MethodInfo) });
                var patch = t.GetMethod("Patch", Type.EmptyTypes);
                if (add == null || patch == null) return false;
                var handler = typeof(InputPackageTooltipPatch).GetMethod(handlerName, BindingFlags.NonPublic | BindingFlags.Static);
                if (handler == null) return false;
                add.Invoke(proc, new object[] { handler });
                patch.Invoke(proc, null);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TooltipZh] input-package " + handlerName + " skipped: " + ex.GetBaseException().Message);
                return false;
            }
        }

        private static void PropPostfix(SerializedProperty __instance, ref string __result)
        {
            if (!Enabled()) return;
            if (string.IsNullOrEmpty(__result))
            {
                // 原字段无 tooltip：按序列化字段名注入中文；未命中保持原状（空）。
                if (__instance != null && s_Inject.TryGetValue(__instance.propertyPath ?? "", out var inj))
                    __result = inj;
                return;
            }
            __result = Localize(__result);
        }

        private static void ContentPostfix(ref string __result)
        {
            if (!Enabled()) return;
            __result = Localize(__result);
        }

        private static void ShowPrefix(ref string __0)
        {
            if (!Enabled()) return;
            __0 = Localize(__0);
        }

        static bool Enabled()
        {
            return TooltipZhPrefs.Master && TooltipZhPrefs.CatEnabled(Cat);
        }

        static string Localize(string en)
        {
            if (string.IsNullOrEmpty(en)) return en;
            return s_Translate.TryGetValue(en, out var zh) ? zh : en;
        }
    }
}
