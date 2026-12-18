using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject.EditorTools
{
    /// <summary>Shared layout definitions for new prefabs and non-destructive updates to existing assets.</summary>
    public static class UIResolutionLayout
    {
        [MenuItem("Tools/塔防/高级（单步重建）/同步 UI 分辨率布局（保留现有资源）", false, 330)]
        public static void SyncExisting()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before updating UI assets.");
            int count = 0;
            foreach (string path in Directory.GetFiles("Assets/Prefabs/UI", "*.prefab"))
            {
                string assetPath = path.Replace('\\', '/');
                GameObject root = PrefabUtility.LoadPrefabContents(assetPath);
                try
                {
                    Apply(root);
                    PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                    count++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log("[UIResolution] Updated " + count + " UI prefabs, retaining their GUIDs and existing components.");
        }

        public static void Apply(GameObject root)
        {
            if (TacticalForgePrefabBuilder.Applies(root.name)) { TacticalForgePrefabBuilder.Apply(root); return; }
            string name = root.name;
            if (!name.EndsWith("View", StringComparison.Ordinal)) return;
            RectTransform bg = root.transform.Find("Bg") as RectTransform;
            if (bg != null)
            {
                Stretch(bg);
                Ensure<UIFullScreenBackground>(bg.gameObject);
            }
            RectTransform panel = root.transform.Find("Panel") as RectTransform;
            if (panel != null && panel.anchorMin == panel.anchorMax)
            {
                Ensure<UIFitInParent>(panel.gameObject);
                // Convert each dialog button without changing its baseline rectangle.
                foreach (Transform child in panel)
                {
                    RectTransform rect = child as RectTransform;
                    if (rect == null || child.GetComponent<Button>() == null || rect.anchorMin != rect.anchorMax) continue;
                    Reanchor(rect, new Vector2(rect.anchorMin.x, 0f), panel.sizeDelta);
                }
            }
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static void Reanchor(RectTransform rect, Vector2 anchor, Vector2 parentSize)
        {
            Vector2 position = rect.anchoredPosition + Vector2.Scale(rect.anchorMin - anchor, parentSize);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
