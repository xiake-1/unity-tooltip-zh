using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEditor;
using UnityEngine;

namespace TooltipZh
{
    // T-004 / ADR 0001 路线 B：对 EditorGUIUtility.TrTextContent 带 tooltip 的三个重载打 postfix 补丁。
    // postfix 读取原始 tooltip 参数查字典，命中时改写返回 GUIContent 的 tooltip 属性
    //（GUIContent 为引用类型，直接改属性；对 s_GUIContents 缓存命中路径同样生效——方法仍进入、postfix 仍执行）。
    // 参数映射经 IL 实证（tools/il-probe --disasm）：
    //   (string, string, string, Texture)：arg0=缓存键/accessKey，arg1=label，arg2=tooltip，arg3=icon；
    //   (string, string, Texture)：arg0=label，arg1=tooltip，arg2=icon；
    //   (string, string, string)：arg0=label，arg1=tooltip，arg2=accessKey。
    // 补丁施加方式：逐方法 CreateMethodProcessor（不依赖 [HarmonyPatch] 发现机制与 PatchAll 程序集扫描），
    // 并同时覆盖 UnityEditor.dll 与 UnityEditor.CoreModule.dll 两份类型副本（实证两程序集均含实现），
    // 规避类型重复定义下补丁挂到非调用副本的问题。施加计数写入日志自证。
    static class TrTextContentTooltipPatch
    {
        // T-007/T-011：总开关 + 分类开关门控（TooltipZhPrefs 单一事实来源）；
        // 分类由字典条目源分类决定；未收录条目不受分类开关影响。
        static bool CategoryOn(string originalTooltip)
        {
            if (!TooltipZhPrefs.Master) return false;
            string cat = TooltipDictionary.Category(originalTooltip);
            return cat == null || TooltipZhPrefs.CatEnabled(cat);
        }

        // 4 参 TrTextContent(key, text, tooltip, icon)：tooltip 在第 3 位
        // （postfix 参数名必须与目标方法参数名逐字一致——Harmony 2.4.3 按名称匹配）
        internal static void Postfix4(string key, string text, string tooltip, Texture icon, GUIContent __result)
        {
            ApplyToResult(__result, tooltip);
        }

        // 3 参 TrTextContent(text, tooltip, icon)：tooltip 在第 2 位
        internal static void Postfix3(string text, string tooltip, Texture icon, GUIContent __result)
        {
            ApplyToResult(__result, tooltip);
        }

        // 3 参 TrTextContent(text, tooltip, iconName)：tooltip 在第 2 位
        internal static void Postfix3b(string text, string tooltip, string iconName, GUIContent __result)
        {
            ApplyToResult(__result, tooltip);
        }

        static void ApplyToResult(GUIContent result, string originalTooltip)
        {
            if (result == null) return;
            if (!CategoryOn(originalTooltip))
            {
                // 关闭态回退：s_GUIContents 缓存的实例可能残留启用期写入的中文，
                // 此处用原始英文原文回写，保证总开关关闭即时全英文（含缓存路径）。
                if (originalTooltip != null) result.tooltip = originalTooltip;
                return;
            }
            string zh = TooltipDictionary.Lookup(originalTooltip);
            if (zh != null)
            {
                result.tooltip = zh;
                TooltipSwitchSweep.Track(result, originalTooltip);
            }
        }

        internal static MethodInfo PostfixFor(Type[] sig)
        {
            if (sig.Length == 4) return typeof(TrTextContentTooltipPatch).GetMethod("Postfix4", BindingFlags.NonPublic | BindingFlags.Static);
            if (sig.Length == 3)
            {
                return typeof(TrTextContentTooltipPatch).GetMethod(
                    sig[2] == typeof(Texture) ? "Postfix3" : "Postfix3b",
                    BindingFlags.NonPublic | BindingFlags.Static);
            }
            return null;
        }

        // IMGUI 路径（审计补漏）：new GUIContent(text, tooltip[, icon]) 的 tooltip 走原生弹层显示，
        // 既不经 TrTextContent 也不经 UIElements TooltipEvent。构造为 void 方法，postfix 不能用
        // __result（Harmony 报 "Cannot get result from void method"）；改用 __instance（构造期实例
        // 已分配），直接读写其 tooltip 属性，零参数名匹配。覆盖 IMGUI/旧式窗口的 hover 提示。
        internal static void PostfixGuiContent(GUIContent __instance)
        {
            if (__instance == null) return;
            string original = __instance.tooltip;
            if (string.IsNullOrEmpty(original)) return;
            if (!TooltipZhPrefs.Master) return;
            string cat = TooltipDictionary.Category(original);
            if (cat != null && !TooltipZhPrefs.CatEnabled(cat)) return;
            string zh = TooltipDictionary.Lookup(original);
            if (zh != null) __instance.tooltip = zh;
        }
    }

    // 开关即时生效机制（走查②③实测缺陷修复）：postfix 翻译过的 GUIContent 实例被 Inspector
    // 内容对象持有，而内容对象仅在 Inspector 窗口创建/域重载时构建——选择变化、面板重开都不足以
    // 重新调用 TrTextContent。故追踪已翻译实例，开关切换时对实例批量重求值（开→中文、关→英文原文）。
    static class TooltipSwitchSweep
    {
        internal static readonly List<KeyValuePair<GUIContent, string>> Translated =
            new List<KeyValuePair<GUIContent, string>>(256);

        static bool _applied = true;
        static bool _initialized;
        static string _appliedKey = "";

        internal static void Track(GUIContent instance, string original)
        {
            if (instance == null || original == null) return;
            for (int i = 0; i < Translated.Count; i++)
            {
                if (ReferenceEquals(Translated[i].Key, instance)) return;
            }
            if (Translated.Count >= 1024) Translated.RemoveAt(0);
            Translated.Add(new KeyValuePair<GUIContent, string>(instance, original));
        }

        internal static void Initialize()
        {
            _applied = EditorPrefs.GetBool(TooltipZhMenu.PrefKey, true);
            _initialized = true;
            _appliedKey = TooltipZhPrefs.SnapshotKey();
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (!_initialized) return;
            string key = TooltipZhPrefs.SnapshotKey();
            if (key == _appliedKey) return;
            _appliedKey = key;
            bool master = TooltipZhPrefs.Master;
            foreach (var kv in Translated)
            {
                if (kv.Key == null) continue;
                string cat = TooltipDictionary.Category(kv.Value);
                bool on = master && (cat == null || TooltipZhPrefs.CatEnabled(cat));
                if (on)
                {
                    string zh = TooltipDictionary.Lookup(kv.Value);
                    kv.Key.tooltip = zh ?? kv.Value;
                }
                else
                {
                    kv.Key.tooltip = kv.Value;
                }
            }
        }
    }

    // T-005（部分）：域加载时施补丁；域重载后自动重施（新域无旧补丁）。
    // 施加失败降级为全英文 + Console 警告，不影响编辑器其他功能。
    [InitializeOnLoad]
    static class TooltipZhPatcher
    {
        private static readonly Type[][] Signatures =
        {
            new[] { typeof(string), typeof(string), typeof(string), typeof(Texture) },
            new[] { typeof(string), typeof(string), typeof(Texture) },
            new[] { typeof(string), typeof(string), typeof(string) },
        };

        // 实测签名（--gui-ctors，UnityEngine.IMGUIModule）：含 tooltip 的重载为
        // (string,string)、(Texture,string)、(string,Texture,string)；postfix 仅用 __result，与参数序无关。
        private static readonly Type[][] GuiCtorSignatures =
        {
            new[] { typeof(string), typeof(string) },
            new[] { typeof(Texture), typeof(string) },
            new[] { typeof(string), typeof(Texture), typeof(string) },
        };

        static TooltipZhPatcher()
        {
            int patched = 0;
            string note = "";
            try
            {
                var harmony = new Harmony("com.local.inspector-tooltip-zh");
                foreach (var asmName in new[] { "UnityEditor", "UnityEditor.CoreModule" })
                {
                    Assembly asm = null;
                    foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (a.GetName().Name == asmName) { asm = a; break; }
                    }
                    if (asm == null) { note += " [no-asm:" + asmName + "]"; continue; }
                    var type = asm.GetType("UnityEditor.EditorGUIUtility");
                    if (type == null) { note += " [no-type:" + asmName + "]"; continue; }
                    foreach (var sig in Signatures)
                    {
                        var mi = type.GetMethod("TrTextContent", sig);
                        if (mi == null) { note += " [no-ovl:" + asmName + "/" + sig.Length + "]"; continue; }
                        var postfix = TrTextContentTooltipPatch.PostfixFor(sig);
                        if (postfix == null) { note += " [no-postfix:" + sig.Length + "]"; continue; }
                        // Harmony 2.4.3 API：Patch(original, prefix, postfix, transpiler) + HarmonyMethod 包装
                        harmony.Patch(mi, null, new HarmonyMethod(postfix), null);
                        patched++;
                    }
                }
                // GUIContent 构造补丁（IMGUI 路径）：GUIContent 在 UnityEngine.IMGUIModule（CS1069 转发实证），单独循环覆盖
                foreach (var guiAsmName in new[] { "UnityEngine.IMGUIModule", "UnityEditor.CoreModule", "UnityEditor" })
                {
                    Assembly guiAsm = null;
                    foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        if (a.GetName().Name == guiAsmName) { guiAsm = a; break; }
                    }
                    if (guiAsm == null) continue;
                    var guiType = guiAsm.GetType("UnityEngine.GUIContent");
                    note += " [gui:" + guiAsmName + (guiType == null ? "=notype" : "=type");
                    if (guiType == null) continue;
                    var guiPostfix = typeof(TrTextContentTooltipPatch).GetMethod("PostfixGuiContent", BindingFlags.NonPublic | BindingFlags.Static);
                    foreach (var ctorSig in GuiCtorSignatures)
                    {
                        var ci = guiType.GetConstructor(ctorSig);
                        note += " c" + ctorSig.Length + (ci == null ? "=null" : "=ok");
                        if (ci == null) continue;
                        harmony.Patch(ci, null, new HarmonyMethod(guiPostfix), null);
                        patched++;
                    }
                    note += "]";
                }
                Debug.Log("[TooltipZh] patches applied (manual v2), patched=" + patched + note);
                TooltipSwitchSweep.Initialize();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TooltipZh] patch apply failed, degrading to English tooltips: " + ex.Message + note);
            }
        }
    }
}
