using System;
using UnityEditor;
using UnityEngine;

namespace TooltipZh
{
    // M1 骨架入口（T-003）：加载探针；Harmony 由 HarmonyBridge 反射动态加载（见 TooltipPatch），
    // 在位与否以补丁器日志「patches applied (reflection v3)」为准。
    [InitializeOnLoad]
    static class TooltipZhBootstrap
    {
        static TooltipZhBootstrap()
        {
            Debug.Log("[TooltipZh] bootstrap loaded");
        }
    }
}
