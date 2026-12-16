using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace TooltipZh
{
    // 只安装一次。补丁回调可能在窗口反序列化期间执行，不能读取 EditorPrefs。
    internal static class HarmonyBridge
    {
        internal static void Install()
        {
            try
            {
                var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(HarmonyBridge).Assembly);
                string root = pkg?.resolvedPath ?? "Packages/com.xiake-1.unity-tooltip-zh";
                var dll = Path.Combine(root, "Libs", "0Harmony.dll");
                var harmony = Assembly.LoadFrom(dll).GetType("HarmonyLib.Harmony", true);
                var instance = Activator.CreateInstance(harmony, "com.xiake-1.unity-tooltip-zh");
                var create = harmony.GetMethod("CreateProcessor", new[] { typeof(MethodBase) });
                if (create == null) throw new MissingMethodException("Harmony.CreateProcessor");
                int count = PropertyTooltipPatch.Install(instance, create);
                Debug.Log("[TooltipZh] patches applied: " + count + "/4");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[TooltipZh] patch initialization failed: " + ex.GetBaseException().Message);
            }
        }

        internal static bool PatchOne(object instance, MethodInfo createProc, MethodBase original, MethodInfo handler, bool prefix)
        {
            var proc = createProc.Invoke(instance, new object[] { original });
            if (proc == null) return false;
            var t = proc.GetType();
            var add = t.GetMethod(prefix ? "AddPrefix" : "AddPostfix", new[] { typeof(MethodInfo) });
            var patch = t.GetMethod("Patch", Type.EmptyTypes);
            if (add == null || patch == null) return false;
            add.Invoke(proc, new object[] { handler });
            patch.Invoke(proc, null);
            return true;
        }
    }
}
