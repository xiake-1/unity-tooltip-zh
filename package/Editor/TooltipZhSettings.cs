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

        // DockArea 反序列化也会触发补丁。回调只能读内存，首次加载前默认关闭。
        static bool _master, _inspector, _addComponent, _other;
        internal static void Load()
        {
            _inspector = EditorPrefs.GetBool(CatInspectorKey, true);
            _addComponent = EditorPrefs.GetBool(CatAddComponentKey, true);
            _other = EditorPrefs.GetBool(CatOtherKey, true);
            _master = EditorPrefs.GetBool(MasterKey, true);
        }

        internal static bool Master
        {
            get { return _master; }
            set { Save(MasterKey, value); }
        }

        internal static void Save(string key, bool value)
        {
            EditorPrefs.SetBool(key, value);
            Load();
        }

        internal static bool CatEnabled(string cat)
        {
            switch (cat)
            {
                case "inspector": return _inspector;
                case "addcomponent": return _addComponent;
                default: return _other;
            }
        }
    }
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
            if (v != EditorPrefs.GetBool(key, true)) TooltipZhPrefs.Save(key, v);
        }
    }
}
