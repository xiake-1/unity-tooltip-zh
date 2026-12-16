using UnityEditor;

namespace TooltipZh
{
    // T-007：菜单总开关（Window/Inspector Tooltip ZH/Enabled），状态经 EditorPrefs 持久化。
    // 补丁侧（TrTextContentTooltipPatch.Enabled）预读同一键；关闭时全部 tooltip 显示英文原文。
    // 菜单勾选态在 Validate 中刷新；开关即时生效（postfix 每次调用预读，无需重编译）。
    static class TooltipZhMenu
    {
        internal const string PrefKey = TooltipZhPrefs.MasterKey;
        internal const string MenuPath = "Window/Inspector Tooltip ZH/Enabled";

        [MenuItem(MenuPath, false, 100)]
        public static void Toggle()
        {
            bool enabled = !EditorPrefs.GetBool(PrefKey, true);
            EditorPrefs.SetBool(PrefKey, enabled);
            // 即时生效由 TooltipSwitchSweep 承担（对已追踪的 GUIContent 实例批量重求值）；
            // 此处不再做选择清空/恢复 hack（走查实测：选择变化不会重建 Inspector 内容对象）。
        }

        [MenuItem(MenuPath, true)]
        public static bool ValidateEnabled()
        {
            // SetChecked 第一参数是菜单路径（走查③实测：传 prefs key 会导致勾选态不显示）
            Menu.SetChecked(MenuPath, EditorPrefs.GetBool(PrefKey, true));
            return true;
        }
    }
}
