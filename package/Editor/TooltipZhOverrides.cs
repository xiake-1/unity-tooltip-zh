using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TooltipZh
{
    // T-012：自定义覆盖/扩展字典文件（约定目录 Assets/TooltipZh/**/*.json）。
    // 同键覆盖内建值、新键扩展；非法文件忽略并警告（规格异常段）。
    // 节流重扫（2s）热加载；签名变化时按序重建覆盖层，
    // 保证删除/修改覆盖文件后行为可预期（不会残留旧覆盖）。
    [InitializeOnLoad]
    public static class TooltipZhOverrides
    {
        internal const string FolderName = "TooltipZh";
        static double _lastScan = -2;
        static string _signature = "";

        static TooltipZhOverrides()
        {
            EditorApplication.delayCall += Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (!TooltipZhPrefs.Master || EditorApplication.timeSinceStartup - _lastScan < 2.0) return;
            _lastScan = EditorApplication.timeSinceStartup;
            Rescan(false);
        }

        // 供验证脚本/调试强制立即重扫
        public static void RescanNow()
        {
            _lastScan = EditorApplication.timeSinceStartup;
            Rescan(true);
        }

        static void Rescan(bool force)
        {
            try { LoadFiles(force); }
            catch (IOException ex) { Debug.LogWarning("[TooltipZh] " + ex.Message); }
            catch (UnauthorizedAccessException ex) { Debug.LogWarning("[TooltipZh] " + ex.Message); }
        }

        static void LoadFiles(bool force)
        {
            string dir = Path.Combine(Application.dataPath, FolderName);
            string[] files = Directory.Exists(dir)
                ? Directory.GetFiles(dir, "*.json", SearchOption.AllDirectories)
                : Array.Empty<string>();
            Array.Sort(files, StringComparer.Ordinal);
            var sb = new StringBuilder();
            foreach (var f in files)
            {
                sb.Append(f).Append(':').Append(new FileInfo(f).Length).Append(':').Append(File.GetLastWriteTimeUtc(f).Ticks).Append('|');
            }
            string sig = sb.ToString();
            if (!force && sig == _signature) return;

            var next = new Dictionary<string, string>();
            int entries = 0, invalid = 0;
            foreach (var f in files)
            {
                Dictionary<string, string> map;
                try
                {
                    if (!TooltipDictionary.TryParseOverrides(File.ReadAllText(f), out map))
                    {
                        Debug.LogWarning("[TooltipZh] invalid override file skipped: " + f);
                        invalid++;
                        continue;
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Debug.LogWarning("[TooltipZh] retaining previous overrides, retrying: " + ex.Message);
                    return;
                }
                foreach (var pair in map) next[pair.Key] = pair.Value;
                entries += map.Count;
            }
            TooltipDictionary.ReplaceOverrides(next);
            _signature = sig;
            Debug.Log("[TooltipZh] overrides loaded: files=" + files.Length + " entries=" + entries + " invalid=" + invalid);
        }
    }
}
