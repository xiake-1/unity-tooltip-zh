using UnityEditor;

namespace TooltipZh
{
    [InitializeOnLoad]
    static class TooltipZhBootstrap
    {
        static TooltipZhBootstrap()
        {
            TooltipZhPrefs.Load();
            HarmonyBridge.Install();
        }
    }
}
