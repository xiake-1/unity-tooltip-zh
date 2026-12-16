using System;
using System.Reflection;
using UnityEngine;

namespace TooltipZh
{
    internal static class PropertyTooltipPatch
    {
        internal static int Install(object harmony, MethodInfo createProc)
        {
            const BindingFlags visibility = BindingFlags.Public | BindingFlags.NonPublic;
            var editor = typeof(UnityEditor.Editor).Assembly;
            int count = 0;
            // 属性文本在 GUIContent 构造之后才赋值。只改返回值，保留 Unity 的英文缓存。
            TryInstall(nameof(GUIContent), false, () => typeof(GUIContent).GetProperty(nameof(GUIContent.tooltip))?.GetGetMethod());
            TryInstall(nameof(UnityEngine.UIElements.TooltipEvent), false, TooltipZhEventInterceptor.Getter);
            TryInstall(nameof(UnityEditor.SerializedProperty), false, () =>
                typeof(UnityEditor.SerializedProperty).GetProperty("tooltip", visibility | BindingFlags.Instance)?.GetGetMethod(true));
            // 原生来源的普通提示在弹窗测量尺寸前翻译。
            TryInstall(nameof(TooltipViewPrefix), true, () =>
                editor.GetType("UnityEditor.TooltipView")?.GetMethod("Show", visibility | BindingFlags.Static,
                    null, new[] { typeof(string), typeof(Rect), editor.GetType("UnityEditor.GUIView", true) }, null));
            return count;

            void TryInstall(string name, bool prefix, Func<MethodInfo> resolve)
            {
                try
                {
                    var original = resolve();
                    var handler = typeof(PropertyTooltipPatch).GetMethod(prefix ? nameof(TooltipViewPrefix) : nameof(PropertyTooltipPostfix), BindingFlags.NonPublic | BindingFlags.Static);
                    if (original == null || !HarmonyBridge.PatchOne(harmony, createProc, original, handler, prefix))
                        throw new MissingMethodException(name);
                    count++;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[TooltipZh] {name} skipped: {e.GetBaseException().Message}");
                }
            }
        }

        private static void PropertyTooltipPostfix(ref string __result)
        {
            string translated = Translate(__result);
            if (translated != null) __result = translated;
        }

        private static void TooltipViewPrefix(ref string __0)
        {
            string translated = Translate(__0);
            if (translated != null) __0 = translated;
        }

        /// <summary>
        /// 共用翻译逻辑：只替换传入字符串，不修改任何缓存。
        /// 返回 null 表示保持原文。
        /// </summary>
        private static string Translate(string text)
        {
            if (!TooltipZhPrefs.Master || string.IsNullOrEmpty(text)) return null;

            string translated = TooltipDictionary.Lookup(text);
            if (translated == null) return null;

            string category = TooltipDictionary.Category(text);
            if (category != null && !TooltipZhPrefs.CatEnabled(category)) return null;

            return translated;
        }
    }
}
