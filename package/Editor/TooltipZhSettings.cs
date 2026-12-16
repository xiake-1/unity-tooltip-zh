using UnityEditor;
using UnityEngine;

namespace TooltipZh
{
    // T-011：分类开关的 EditorPrefs 读写助手（补丁与设置页共用单一事实来源）。
    // 分类语义：由字典条目源分类决定（inspector / addcomponent / other，见 extract_full.category_of）；
    // 未收录条目不受分类开关影响（本就原样放行）。
    static class TooltipZhPrefs
    {
        internal const string MasterKey = "TooltipZh.Enabled";
        internal const string CatInspectorKey = "TooltipZh.Cat.Inspector";
        internal const string CatAddComponentKey = "TooltipZh.Cat.AddComponent";
        internal const string CatOtherKey = "TooltipZh.Cat.Other";

        internal static bool Master
        {
            get { return EditorPrefs.GetBool(MasterKey, true); }
            set { EditorPrefs.SetBool(MasterKey, value); }
        }

        internal static bool CatEnabled(string cat)
        {
            switch (cat)
            {
                case "inspector": return EditorPrefs.GetBool(CatInspectorKey, true);
                case "addcomponent": return EditorPrefs.GetBool(CatAddComponentKey, true);
                default: return EditorPrefs.GetBool(CatOtherKey, true);
            }
        }

        internal static string SnapshotKey()
        {
            return Master + "|"
                + EditorPrefs.GetBool(CatInspectorKey, true) + "|"
                + EditorPrefs.GetBool(CatAddComponentKey, true) + "|"
                + EditorPrefs.GetBool(CatOtherKey, true);
        }
    }

    // T-011：Preferences 设置页（总开关 + 三分类开关）；开关即时生效由
    // TooltipSwitchSweep 对存活实例批量重求值承担。
    static class TooltipZhSettingsProvider
    {
        [SettingsProvider]
        static SettingsProvider Create()
        {
            return new SettingsProvider("Preferences/Tooltip ZH", SettingsScope.User)
            {
                label = "Tooltip ZH",
                guiHandler = searchContext => OnGUI(),
            };
        }

        static void OnGUI()
        {
            EditorGUILayout.LabelField("Inspector Tooltip ZH", EditorStyles.boldLabel);
            bool master = EditorGUILayout.ToggleLeft("总开关（悬停 tooltip 汉化）", TooltipZhPrefs.Master);
            if (master != TooltipZhPrefs.Master) TooltipZhPrefs.Master = master;
            if (!master) return;
            EditorGUILayout.LabelField("分类开关", EditorStyles.boldLabel);
            DrawCat("Inspector 组件 tooltip", TooltipZhPrefs.CatInspectorKey);
            DrawCat("Add Component 菜单 tooltip", TooltipZhPrefs.CatAddComponentKey);
            DrawCat("其他 EditorWindow tooltip", TooltipZhPrefs.CatOtherKey);
        }

        static void DrawCat(string label, string key)
        {
            bool v = EditorGUILayout.ToggleLeft(label, EditorPrefs.GetBool(key, true));
            if (v != EditorPrefs.GetBool(key, true)) EditorPrefs.SetBool(key, v);
        }
    }
}
