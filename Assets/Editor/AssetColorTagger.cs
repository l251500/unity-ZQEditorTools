using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

[InitializeOnLoad]
public class AssetColorTagger
{
    private static Dictionary<string, Color> assetColors = new Dictionary<string, Color>();
    private static string savePath = "ProjectSettings/AssetColorTags.json";

    static AssetColorTagger()
    {
        LoadColors();
        EditorApplication.projectWindowItemOnGUI += OnProjectWindowItemGUI;
    }

    private static void LoadColors()
    {
        if (File.Exists(savePath))
        {
            string json = File.ReadAllText(savePath);
            var data = JsonUtility.FromJson<SerializationData>(json);
            if (data != null && data.keys != null)
            {
                assetColors.Clear();
                for (int i = 0; i < data.keys.Count; i++)
                {
                    assetColors[data.keys[i]] = data.values[i];
                }
            }
        }
    }

    private static void SaveColors()
    {
        var data = new SerializationData()
        {
            keys = new List<string>(assetColors.Keys),
            values = new List<Color>(assetColors.Values)
        };
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);
    }

    [System.Serializable]
    private class SerializationData
    {
        public List<string> keys;
        public List<Color> values;
    }

    private static void OnProjectWindowItemGUI(string guid, Rect selectionRect)
    {
        if (Event.current.type != EventType.Repaint) return;

        if (assetColors.TryGetValue(guid, out Color color))
        {
            // 1. 绘制带有 20% 透明度的整体背景底色，覆盖当前单元格
            Color bgColor = color;
            bgColor.a = 0.2f;
            EditorGUI.DrawRect(selectionRect, bgColor);

            // 2. 在右侧或右下角绘制一个实心的颜色指示块(类似 macOS 访达的标签圆点)
            float dotSize = 8f;
            Color dotColor = color;
            dotColor.a = 0.9f;

            Rect dotRect;
            if (selectionRect.height > 20) // 大图标（网格模式）
            {
                dotRect = new Rect(selectionRect.xMax - dotSize - 4, selectionRect.yMax - dotSize - 4, dotSize, dotSize);
            }
            else // 列表视图模式
            {
                dotRect = new Rect(selectionRect.xMax - dotSize - 4, selectionRect.yMin + (selectionRect.height - dotSize) / 2, dotSize, dotSize);
            }

            EditorGUI.DrawRect(dotRect, dotColor);
        }
    }

    // --- 右键菜单定义 ---

    [MenuItem("Assets/🌈颜色标签 (Tags)/🔴 红色 (Red)")]
    private static void TagRed() => SetColorForSelected(new Color(1f, 0.3f, 0.3f));

    [MenuItem("Assets/🌈颜色标签 (Tags)/🟠 橙色 (Orange)")]
    private static void TagOrange() => SetColorForSelected(new Color(1f, 0.6f, 0.1f));

    [MenuItem("Assets/🌈颜色标签 (Tags)/🟡 黄色 (Yellow)")]
    private static void TagYellow() => SetColorForSelected(new Color(0.9f, 0.8f, 0.1f));

    [MenuItem("Assets/🌈颜色标签 (Tags)/🟢 绿色 (Green)")]
    private static void TagGreen() => SetColorForSelected(new Color(0.4f, 0.8f, 0.4f));

    [MenuItem("Assets/🌈颜色标签 (Tags)/🔵 蓝色 (Blue)")]
    private static void TagBlue() => SetColorForSelected(new Color(0.3f, 0.6f, 1f));

    [MenuItem("Assets/🌈颜色标签 (Tags)/🟣 紫色 (Purple)")]
    private static void TagPurple() => SetColorForSelected(new Color(0.7f, 0.4f, 1f));

    [MenuItem("Assets/🌈颜色标签 (Tags)/🔘 灰色 (Gray)")]
    private static void TagGray() => SetColorForSelected(new Color(0.6f, 0.6f, 0.6f));

    [MenuItem("Assets/🌈颜色标签 (Tags)/❌ 清除标记 (None)")]
    private static void TagNone() => SetColorForSelected(Color.clear);

    private static void SetColorForSelected(Color color)
    {
        bool changed = false;
        foreach (var guid in Selection.assetGUIDs)
        {
            if (color == Color.clear)
            {
                if (assetColors.ContainsKey(guid))
                {
                    assetColors.Remove(guid);
                    changed = true;
                }
            }
            else
            {
                assetColors[guid] = color;
                changed = true;
            }
        }

        if (changed)
        {
            SaveColors();
            EditorApplication.RepaintProjectWindow();
        }
    }

    public static Dictionary<string, Color> GetAssetColors()
    {
        return assetColors;
    }
}
