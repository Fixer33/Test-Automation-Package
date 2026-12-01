using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fixer33.TestAutomation.Editor
{
    /// <summary>
    /// Fast checks before a build is handed over: broken object references and missing scripts in
    /// prefabs and scenes. Run from the live Editor:
    /// Fixer33.TestAutomation.Editor.PreflightChecks.ScanMissingReferences("Assets/A.prefab;Assets/Scenes/Lobby.unity")
    /// Returns JSON: {"checked":n,"problems":[{"asset","object","component","field","problem"}]}.
    /// </summary>
    public static class PreflightChecks
    {
        public static string ScanMissingReferences(string assetPaths)
        {
            var paths = (assetPaths ?? "").Split(';').Select(p => p.Trim()).Where(p => p.Length > 0).ToArray();
            var problems = new List<string>();
            int checkedCount = 0;

            foreach (var path in paths)
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                {
                    problems.Add(Entry(path, "", "", "", "asset not found"));
                    continue;
                }

                if (path.EndsWith(".prefab"))
                {
                    var root = PrefabUtility.LoadPrefabContents(path);
                    try { ScanHierarchy(path, root, problems); }
                    finally { PrefabUtility.UnloadPrefabContents(root); }
                    checkedCount++;
                }
                else if (path.EndsWith(".unity"))
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode)
                    {
                        problems.Add(Entry(path, "", "", "", "skipped: exit Play Mode to scan scenes"));
                        continue;
                    }
                    var scene = SceneManager.GetSceneByPath(path);
                    bool openedHere = !scene.isLoaded;
                    if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    try
                    {
                        foreach (var root in scene.GetRootGameObjects()) ScanHierarchy(path, root, problems);
                    }
                    finally
                    {
                        if (openedHere) EditorSceneManager.CloseScene(scene, true);
                    }
                    checkedCount++;
                }
            }

            var sb = new StringBuilder();
            sb.Append("{\"checked\":").Append(checkedCount).Append(",\"problems\":[");
            sb.Append(string.Join(",", problems));
            sb.Append("]}");
            return sb.ToString();
        }

        private static void ScanHierarchy(string asset, GameObject root, List<string> problems)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var go = t.gameObject;
                var components = go.GetComponents<Component>();
                foreach (var component in components)
                {
                    if (component == null)
                    {
                        problems.Add(Entry(asset, PathOf(go), "?", "", "missing script"));
                        continue;
                    }

                    var so = new SerializedObject(component);
                    var prop = so.GetIterator();
                    while (prop.NextVisible(true))
                    {
                        if (prop.propertyType != SerializedPropertyType.ObjectReference) continue;
                        if (prop.objectReferenceValue == null && prop.objectReferenceInstanceIDValue != 0)
                            problems.Add(Entry(asset, PathOf(go), component.GetType().Name, prop.propertyPath, "broken reference (target deleted or missing)"));
                    }
                }
            }
        }

        private static string PathOf(GameObject go)
        {
            var parts = new List<string>();
            for (var t = go.transform; t != null; t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }

        private static string Entry(string asset, string obj, string component, string field, string problem) =>
            "{\"asset\":" + Q(asset) + ",\"object\":" + Q(obj) + ",\"component\":" + Q(component) +
            ",\"field\":" + Q(field) + ",\"problem\":" + Q(problem) + "}";

        private static string Q(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
