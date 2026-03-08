using UnityEngine;
using UnityEditor;
using System.Text.RegularExpressions;

public class BatchRenameModule
{
    private string findPattern = "";
    private string replaceWith = "";
    private string prefix = "";
    private string suffix = "";
    private bool useRegex = false;
    private int startNumber = 1;
    private bool appendNumber = false;

    public void OnGUI()
    {
        GUILayout.Label("当前选中物体数量: " + Selection.objects.Length, EditorStyles.boldLabel);

        EditorGUILayout.Space();

        GUILayout.Label("查找与替换", EditorStyles.boldLabel);
        findPattern = EditorGUILayout.TextField("查找内容", findPattern);
        replaceWith = EditorGUILayout.TextField("替换为", replaceWith);
        useRegex = EditorGUILayout.Toggle("使用正则表达式", useRegex);

        EditorGUILayout.Space();
        GUILayout.Label("添加前缀与后缀", EditorStyles.boldLabel);
        prefix = EditorGUILayout.TextField("前缀", prefix);
        suffix = EditorGUILayout.TextField("后缀", suffix);

        EditorGUILayout.Space();
        GUILayout.Label("递增编号", EditorStyles.boldLabel);
        appendNumber = EditorGUILayout.Toggle("在末尾追加数字编号", appendNumber);
        if (appendNumber)
        {
            startNumber = EditorGUILayout.IntField("起始数字", startNumber);
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("批量重命名选中对象"))
        {
            RenameObjects();
        }
    }

    private void RenameObjects()
    {
        var objects = Selection.objects;
        Undo.RecordObjects(objects, "批量重命名");

        int currentNumber = startNumber;

        foreach (var obj in objects)
        {
            string newName = obj.name;

            if (!string.IsNullOrEmpty(findPattern))
            {
                if (useRegex)
                {
                    newName = Regex.Replace(newName, findPattern, replaceWith);
                }
                else
                {
                    newName = newName.Replace(findPattern, replaceWith);
                }
            }

            newName = prefix + newName + suffix;

            if (appendNumber)
            {
                newName += currentNumber.ToString();
                currentNumber++;
            }

            obj.name = newName;

            string assetPath = AssetDatabase.GetAssetPath(obj);
            if (!string.IsNullOrEmpty(assetPath))
            {
                AssetDatabase.RenameAsset(assetPath, newName);
            }
        }

        AssetDatabase.SaveAssets();
    }
}
