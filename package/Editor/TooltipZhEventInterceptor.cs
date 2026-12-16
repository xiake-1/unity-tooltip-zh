using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace TooltipZh
{
    // 路线 A′ 拦截器（2026-12-16 验证生效，证据见 progress/log.md）：
    // 托管 UIElements UI（如后处理 Volume UI、包 *.Skin.cs 控件）的 tooltip 挂在 element.tooltip 上，
    // 悬停时 TooltipEvent 携带文本——TrickleDown 拦截改写 evt.tooltip，并兜底遍历改写匹配的
    // element.tooltip（弹层读任一来源均覆盖）。
    // 与 TrTextContent postfix 互补：postfix 覆盖原生属性表的镜像内容；本拦截器覆盖托管控件。
    // 原生文档库行（②类）两路事件载荷均为空，保持英文（已知限制，规格「不在范围」）。
    [InitializeOnLoad]
    static class TooltipZhEventInterceptor
    {
        static readonly HashSet<VisualElement> Registered = new HashSet<VisualElement>();
        static double _lastScan;

        static TooltipZhEventInterceptor()
        {
            EditorApplication.delayCall += Scan;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup - _lastScan < 2.0) return;
            _lastScan = EditorApplication.timeSinceStartup;
            Scan();
        }

        static void Scan()
        {
            foreach (var w in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                try
                {
                    var root = w.rootVisualElement;
                    if (root == null || !Registered.Add(root)) continue;
                    root.RegisterCallback<TooltipEvent>(e => OnTooltip(w, e), TrickleDown.TrickleDown);
                }
                catch { /* 窗口未就绪，由重扫兜底 */ }
            }
        }

        static void OnTooltip(EditorWindow w, TooltipEvent e)
        {
            if (!TooltipZhPrefs.Master) return;
            string original = e.tooltip;
            if (string.IsNullOrEmpty(original)) return;
            string cat = TooltipDictionary.Category(original);
            if (cat != null && !TooltipZhPrefs.CatEnabled(cat)) return;
            string zh = TooltipDictionary.Lookup(original);
            if (zh == null) return;
            e.tooltip = zh;
            var root = w.rootVisualElement;
            if (root != null) Rewrite(root, original, zh, 0);
        }

        static void Rewrite(VisualElement el, string original, string zh, int depth)
        {
            if (depth > 40) return;
            if (el.tooltip == original) el.tooltip = zh;
            foreach (var c in el.Children()) Rewrite(c, original, zh, depth + 1);
        }
    }
}
