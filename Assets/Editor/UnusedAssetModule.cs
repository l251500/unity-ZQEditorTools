using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class UnusedAssetModule
{
    private List<string> unusedAssetPaths = new List<string>();
    private Vector2 scrollPos;
    private bool isScanning = false;

    public void OnGUI()
    {
        GUILayout.Label("查找未使用的资源", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("扫描 Assets 目录下没有被任何场景(Scene)、预制体(Prefab)或 Resources 引用的独立资源。", MessageType.Info);

        if (GUILayout.Button("扫描整个项目"))
        {
            ScanUnusedAssets();
        }

        if (isScanning)
        {
            GUILayout.Label("正在扫描打包依赖...请稍候");
        }
        else if (unusedAssetPaths.Count > 0)
        {
            EditorGUILayout.Space();
            GUILayout.Label($"发现了 {unusedAssetPaths.Count} 个未使用的资源。", EditorStyles.helpBox);

            if (GUILayout.Button("删除列表中所有未使用的资源"))
            {
                if (EditorUtility.DisplayDialog("确认删除", "您确定要删除列表中的所有资源吗？\n请注意此操作无法撤销。", "确认删除", "取消"))
                {
                    DeleteUnusedAssets();
                }
            }

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            foreach (string path in unusedAssetPaths)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(path);
                if (GUILayout.Button("选中", GUILayout.Width(60)))
                {
                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(path);
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }
        else
        {
            EditorGUILayout.HelpBox("暂未发现未使用的资源，或尚未进行扫描。", MessageType.Info);
        }
    }

    private void ScanUnusedAssets()
    {
        isScanning = true;
        unusedAssetPaths.Clear();

        string[] allAssetTypesToCheck = { "t:Material", "t:Texture", "t:AudioClip", "t:AnimationClip", "t:Model" };
        HashSet<string> allAssetGuids = new HashSet<string>();

        foreach (string filter in allAssetTypesToCheck)
        {
            string[] guids = AssetDatabase.FindAssets(filter, new[] { "Assets" });
            foreach (var g in guids) allAssetGuids.Add(g);
        }

        HashSet<string> referencedAssetPaths = new HashSet<string>();

        string[] referenceContainersInfo = AssetDatabase.FindAssets("t:Scene t:Prefab t:ScriptableObject t:AnimatorController");

        int total = referenceContainersInfo.Length;
        int current = 0;

        foreach (string containerGuid in referenceContainersInfo)
        {
            current++;
            string path = AssetDatabase.GUIDToAssetPath(containerGuid);
            EditorUtility.DisplayProgressBar("扫描未使用资源", $"正在检查 {path}", (float)current / total);

            string[] dependencies = AssetDatabase.GetDependencies(path, true);
            foreach (string depPath in dependencies)
            {
                referencedAssetPaths.Add(depPath);
            }
        }

        string[] forceReferenced = AssetDatabase.FindAssets("", new[] { "Assets/Resources", "Assets/StreamingAssets", "Assets/Editor" });
        foreach (string fGuid in forceReferenced)
        {
            referencedAssetPaths.Add(AssetDatabase.GUIDToAssetPath(fGuid));
        }

        EditorUtility.ClearProgressBar();

        foreach (string assetGuid in allAssetGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(assetGuid);
            if (!referencedAssetPaths.Contains(path) && !path.Contains("/Resources/") && !path.Contains("/Editor/") && !path.Contains("/StreamingAssets/"))
            {
                unusedAssetPaths.Add(path);
            }
        }

        isScanning = false;
    }

    private void DeleteUnusedAssets()
    {
        foreach (string path in unusedAssetPaths)
        {
            AssetDatabase.MoveAssetToTrash(path);
        }
        unusedAssetPaths.Clear();
        AssetDatabase.Refresh();
    }
}
