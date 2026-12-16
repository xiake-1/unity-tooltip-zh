using UnityEditor;

namespace TooltipZh
{
    // T-007：菜单总开关（Window/Inspector Tooltip ZH/Enabled），状态经 EditorPrefs 持久化。
    static class TooltipZhMenu
    {
        internal const string MenuPath = "Window/Inspector Tooltip ZH/Enabled";

        [MenuItem(MenuPath, false, 100)]
        public static void Toggle()
        {
            bool enabled = !TooltipZhPrefs.Master;
            TooltipZhPrefs.Master = enabled;
        }

        [MenuItem(MenuPath, true)]
        public static bool ValidateEnabled()
        {
            // SetChecked 第一参数是菜单路径（走查③实测：传 prefs key 会导致勾选态不显示）
            Menu.SetChecked(MenuPath, TooltipZhPrefs.Master);
            return true;
        }
    }
}
