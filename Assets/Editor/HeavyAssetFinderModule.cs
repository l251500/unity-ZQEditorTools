using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;

public class HeavyAssetFinderModule
{
    private DefaultAsset scanFolder;
    private string scanFolderPath = "Assets";
    private int topCount = 50;

    private Vector2 scrollPos;
    private List<AssetInfo> largeAssets = new List<AssetInfo>();

    private enum AssetCategory
    {
        All,
        Texture,
        Audio,
        Model,
        Other
    }

    private AssetCategory currentCategory = AssetCategory.All;

    private class AssetInfo
    {
        public string Path;
        public string Name;
        public long SizeBytes;
        public AssetCategory Category;

        // 格式化文件大小显示 (TB, GB, MB, KB, Bytes)
        public string GetFormattedSize()
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = SizeBytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public void OnGUI()
    {
        GUILayout.Label("巨型资源探照灯 (Heavy Asset Finder)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("一键揪出项目里最占空间的罪魁祸首！按文件物理大小 (File Size) 为您揪出最大的贴图、音频和模型资源。", MessageType.Info);

        EditorGUILayout.Space();

        // --- 配置区域 ---
        GUILayout.BeginVertical("box");
        GUILayout.Label("扫描配置", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("指定扫描目录:", GUILayout.Width(100));
        EditorGUI.BeginChangeCheck();
        scanFolder = (DefaultAsset)EditorGUILayout.ObjectField(scanFolder, typeof(DefaultAsset), false);
        if (EditorGUI.EndChangeCheck())
        {
            if (scanFolder != null)
            {
                string path = AssetDatabase.GetAssetPath(scanFolder);
                if (AssetDatabase.IsValidFolder(path))
                {
                    scanFolderPath = path;
                }
                else
                {
                    scanFolder = null;
                    scanFolderPath = "Assets";
                }
            }
            else
            {
                scanFolderPath = "Assets";
            }
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.LabelField($"当前路径: {scanFolderPath}", EditorStyles.miniLabel);

        topCount = EditorGUILayout.IntSlider("获取前 N 个大文件:", topCount, 10, 200);

        EditorGUILayout.Space();

        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
        if (GUILayout.Button($"🚀 开始全盘深度扫描 (Top {topCount})", GUILayout.Height(35)))
        {
            ScanLargeAssets();
        }
        GUI.backgroundColor = Color.white;
        GUILayout.EndVertical();

        EditorGUILayout.Space();

        // --- 结果展示区域 ---
        if (largeAssets.Count > 0)
        {
            DrawFilterTabs();
            DrawResultList();
        }
    }

    private void DrawFilterTabs()
    {
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        
        string[] categories = { "全部资源", "贴图 (Texture)", "音频 (Audio)", "模型 (Model)", "其他 (Other)" };
        currentCategory = (AssetCategory)GUILayout.Toolbar((int)currentCategory, categories, GUILayout.Height(30));
        
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        EditorGUILayout.Space();
    }

    private void DrawResultList()
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label($"<b>排序</b>", EditorStyles.label, GUILayout.Width(30));
        GUILayout.Label($"<b>资源名称</b>", EditorStyles.label, GUILayout.Width(200));
        GUILayout.Label($"<b>物理大小</b>", EditorStyles.label, GUILayout.Width(80));
        GUILayout.Label($"<b>相对路径</b>", EditorStyles.label);
        EditorGUILayout.EndHorizontal();

        // 分割线
        Rect rect = EditorGUILayout.GetControlRect(false, 1);
        EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 1));
        
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, "box");

        // 从所有结果中筛选出当前分类的前N个
        var displayList = currentCategory == AssetCategory.All 
            ? largeAssets 
            : largeAssets.Where(a => a.Category == currentCategory).ToList();

        // 防止分类后数量超过 topCount
        int count = Mathf.Min(displayList.Count, topCount);

        for (int i = 0; i < count; i++)
        {
            var assetInfo = displayList[i];
            
            // 奇数偶数行交替背景色
            GUI.backgroundColor = (i % 2 == 0) ? new Color(1f, 1f, 1f, 0.05f) : new Color(1f, 1f, 1f, 0.15f);
            
            EditorGUILayout.BeginHorizontal("box");
            GUI.backgroundColor = Color.white;
            
            GUILayout.Label($"#{i + 1}", GUILayout.Width(30));

            // 高亮按钮，点击在 Project 中选中该文件
            GUI.contentColor = new Color(0.4f, 0.8f, 1f);
            if (GUILayout.Button(assetInfo.Name, EditorStyles.label, GUILayout.Width(200)))
            {
                Object obj = AssetDatabase.LoadAssetAtPath<Object>(assetInfo.Path);
                if (obj != null)
                {
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);
                }
            }
            GUI.contentColor = Color.white;

            // 大小使用红色或橙色高亮
            GUIStyle sizeStyle = new GUIStyle(EditorStyles.boldLabel);
            sizeStyle.normal.textColor = assetInfo.SizeBytes > 10 * 1024 * 1024 ? new Color(1f, 0.4f, 0.4f) : new Color(1f, 0.7f, 0.3f);
            GUILayout.Label(assetInfo.GetFormattedSize(), sizeStyle, GUILayout.Width(80));

            GUILayout.Label(assetInfo.Path, EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private void ScanLargeAssets()
    {
        largeAssets.Clear();

        // 确保路径在项目内
        string fullPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, scanFolderPath);
        if (!Directory.Exists(fullPath)) return;

        string[] allFiles = Directory.GetFiles(fullPath, "*.*", SearchOption.AllDirectories);
        
        int totalFiles = allFiles.Length;
        int currentFile = 0;

        foreach (string file in allFiles)
        {
            currentFile++;
            
            // 更新进度条
            if (currentFile % 100 == 0)
            {
                EditorUtility.DisplayProgressBar("巨型资源探照灯扫描中", $"正在扫描文件: {Path.GetFileName(file)}", (float)currentFile / totalFiles);
            }

            // 过滤掉 .meta 文件、隐藏文件、代码文件等，只关注真正的二进制资源
            if (file.EndsWith(".meta") || file.EndsWith(".cs") || file.EndsWith(".js") || file.Contains("/."))
                continue;

            FileInfo fileInfo = new FileInfo(file);
            long size = fileInfo.Length;

            // 只有大于 50KB 的文件才配被当成嫌疑犯记录下来
            if (size > 50 * 1024)
            {
                // 将全路径转换为 Unity 相对路劲
                string relativePath = file.Substring(file.IndexOf("Assets"));
                // 标准化路径斜杠
                relativePath = relativePath.Replace("\\", "/"); 

                largeAssets.Add(new AssetInfo
                {
                    Path = relativePath,
                    Name = fileInfo.Name,
                    SizeBytes = size,
                    Category = DetermineCategory(fileInfo.Extension)
                });
            }
        }

        EditorUtility.ClearProgressBar();

        // 最后根据全局的 fileSize 排序，降序
        largeAssets = largeAssets.OrderByDescending(a => a.SizeBytes).ToList();
        
        Debug.Log($"<color=orange>扫描分析完成！</color> 共评估了 {totalFiles} 个文件。");
    }

    // 通过拓展名来粗略分类资产
    private AssetCategory DetermineCategory(string extension)
    {
        string ext = extension.ToLower();
        
        if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".tga" || ext == ".psd" || ext == ".exr" || ext == ".gif")
            return AssetCategory.Texture;
            
        if (ext == ".mp3" || ext == ".wav" || ext == ".ogg" || ext == ".aiff")
            return AssetCategory.Audio;
            
        if (ext == ".fbx" || ext == ".obj" || ext == ".blend" || ext == ".max")
            return AssetCategory.Model;
            
        return AssetCategory.Other;
    }
}
