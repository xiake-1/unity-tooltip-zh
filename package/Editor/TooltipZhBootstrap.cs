using System;
using UnityEditor;
using UnityEngine;

namespace TooltipZh
{
    // M1 骨架入口（T-003）：仅做加载探针与 Harmony 在位检查；机制实现见 T-004。
    [InitializeOnLoad]
    static class TooltipZhBootstrap
    {
        static TooltipZhBootstrap()
        {
            bool harmonyLoaded = false;
            string harmonyVersion = null;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name == "0Harmony")
                {
                    harmonyLoaded = true;
                    harmonyVersion = a.GetName().Version?.ToString();
                    break;
                }
            }

            Debug.Log(harmonyLoaded
                ? "[TooltipZh] bootstrap loaded; Harmony in place (0Harmony " + harmonyVersion + ")"
                : "[TooltipZh] bootstrap loaded; Harmony NOT loaded");
        }
    }
}
