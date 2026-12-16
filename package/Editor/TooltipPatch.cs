using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace TooltipZh
{
    // T-004 / ADR 0001 路线 B：postfix 补丁集（TrTextContent 三重载 + GUIContent 构造三重载）。
    // Harmony 2.4.3 经 HarmonyBridge 以反射动态加载（Assembly.LoadFrom Libs/0Harmony.dll）：
    // 不进本程序集元数据引用表 → Burst 入口扫描不再哈希 0Harmony（其 net472 元数据缺陷
    // 曾致 BadImageFormatException → 编译服务异常 → PropertyEditor 每帧 NRE）。
    static class TrTextContentTooltipPatch
    {
        // 4 参 TrTextContent(key, text, tooltip, icon)：tooltip 在第 3 位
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

        // GUIContent 构造（IMGUI 路径）：仅用 __instance（构造为 void，postfix 禁 __result）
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

        static void ApplyToResult(GUIContent result, string originalTooltip)
        {
            if (result == null) return;
            if (!TooltipZhPrefs.Master) return;
            string cat = TooltipDictionary.Category(originalTooltip);
            if (cat != null && !TooltipZhPrefs.CatEnabled(cat))
            {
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
    }

    // 开关即时生效：postfix 翻译过的 GUIContent 实例被 Inspector 内容持有，重绘/重建不一定
    // 重新调用 TrTextContent；开关切换时对已追踪实例批量重求值（开→中文、关→英文原文）。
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
            _applied = TooltipZhPrefs.Master;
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
            foreach (var kv in Translated)
            {
                if (kv.Key == null) continue;
                string cat = TooltipDictionary.Category(kv.Value);
                bool on = TooltipZhPrefs.Master && (cat == null || TooltipZhPrefs.CatEnabled(cat));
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

    // Harmony 反射桥：动态加载 0Harmony 并施加补丁；失败降级全英文 + 警告。
    internal static class HarmonyBridge
    {
        private static readonly Type[][] TrSignatures =
        {
            new[] { typeof(string), typeof(string), typeof(string), typeof(Texture) },
            new[] { typeof(string), typeof(string), typeof(Texture) },
            new[] { typeof(string), typeof(string), typeof(string) },
        };

        private static readonly Type[][] GuiCtorSignatures =
        {
            new[] { typeof(string), typeof(string) },
            new[] { typeof(Texture), typeof(string) },
            new[] { typeof(string), typeof(Texture), typeof(string) },
        };

        internal static bool Apply()
        {
            try
            {
                var dll = LocateHarmony();
                if (dll == null)
                {
                    Debug.LogWarning("[TooltipZh] 0Harmony.dll not located; degrading to English tooltips");
                    return false;
                }
                var asm = Assembly.LoadFrom(dll);
                var harmonyType = asm.GetType("HarmonyLib.Harmony", true);
                var ctor = harmonyType.GetConstructor(new[] { typeof(string) });
                var instance = ctor.Invoke(new object[] { "com.xiake-1.unity-tooltip-zh" });
                var createProc = harmonyType.GetMethod("CreateProcessor", new[] { typeof(MethodBase) });
                if (createProc == null)
                {
                    Debug.LogWarning("[TooltipZh] Harmony.CreateProcessor not found; degrading to English");
                    return false;
                }

                int patched = 0;
                var patchType = typeof(TrTextContentTooltipPatch);
                foreach (var asmName in new[] { "UnityEditor", "UnityEditor.CoreModule" })
                {
                    var target = FindAssembly(asmName);
                    if (target == null) continue;
                    var type = target.GetType("UnityEditor.EditorGUIUtility");
                    if (type == null) continue;
                    foreach (var sig in TrSignatures)
                    {
                        var mi = type.GetMethod("TrTextContent", sig);
                        if (mi == null) continue;
                        var postfix = patchType.GetMethod(
                            sig.Length == 4 ? "Postfix4" : (sig[2] == typeof(Texture) ? "Postfix3" : "Postfix3b"),
                            BindingFlags.NonPublic | BindingFlags.Static);
                        if (postfix == null) continue;
                        if (PatchOne(instance, createProc, mi, postfix)) patched++;
                    }
                }

                var guiAsm = FindAssembly("UnityEngine.IMGUIModule") ?? FindAssembly("UnityEditor.CoreModule");
                var guiType = guiAsm == null ? null : guiAsm.GetType("UnityEngine.GUIContent");
                if (guiType != null)
                {
                    var guiPostfix = patchType.GetMethod("PostfixGuiContent", BindingFlags.NonPublic | BindingFlags.Static);
                    foreach (var sig in GuiCtorSignatures)
                    {
                        var ci = guiType.GetConstructor(sig);
                        if (ci == null) continue;
                        if (PatchOne(instance, createProc, ci, guiPostfix)) patched++;
                    }
                }

                Debug.Log("[TooltipZh] patches applied (reflection v3), patched=" + patched);
                return patched > 0;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TooltipZh] patch apply failed, degrading to English tooltips: " + ex.Message);
                return false;
            }
        }

        static Assembly FindAssembly(string name)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name == name) return a;
            }
            return null;
        }

        // Harmony 2.4.3 无 Patch(original,...) 直调 API：CreateProcessor → AddPostfix(MethodInfo) → Patch()
        static bool PatchOne(object instance, MethodInfo createProc, MethodBase original, MethodInfo postfix)
        {
            var proc = createProc.Invoke(instance, new object[] { original });
            if (proc == null) return false;
            var t = proc.GetType();
            var add = t.GetMethod("AddPostfix", new[] { typeof(MethodInfo) });
            var doPatch = t.GetMethod("Patch", Type.EmptyTypes);
            if (add == null || doPatch == null) return false;
            add.Invoke(proc, new object[] { postfix });
            doPatch.Invoke(proc, null);
            return true;
        }

        // 运行时程序集位于 Library/ScriptAssemblies，不能用其位置推包根；
        // 首选 PackageInfo.FindForAssembly 取包根（file:/嵌入式包均适用），回退相对路径搜索。
        static string LocateHarmony()
        {
            try
            {
                var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssembly(Assembly.GetExecutingAssembly());
                if (pkg != null && !string.IsNullOrEmpty(pkg.assetPath))
                {
                    var cand = Path.Combine(pkg.assetPath, "Libs", "0Harmony.dll");
                    if (File.Exists(cand)) return cand;
                }
            }
            catch { /* PackageInfo 不可用时走回退 */ }

            var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            for (int i = 0; i < 6 && dir != null; i++)
            {
                var cand = Path.Combine(dir, "Libs", "0Harmony.dll");
                if (File.Exists(cand)) return cand;
                var embedded = Path.Combine(dir, "Packages", "com.xiake-1.unity-tooltip-zh", "Libs", "0Harmony.dll");
                if (File.Exists(embedded)) return embedded;
                dir = Path.GetDirectoryName(dir);
            }
            return null;
        }
    }

    // T-005（部分）：域加载时施补丁；域重载后自动重施。失败降级全英文 + 警告。
    [InitializeOnLoad]
    static class TooltipZhPatcher
    {
        static TooltipZhPatcher()
        {
            if (HarmonyBridge.Apply())
            {
                TooltipSwitchSweep.Initialize();
            }
        }
    }
}
