using UnityEngine;
using UnityEditor;
using System.IO;

public class FolderGeneratorModule
{
    private string[] standardFolders = new string[]
    {
        "Scripts",
        "Scripts/UI",
        "Scripts/Gameplay",
        "Scripts/Managers",
        "Prefabs",
        "Prefabs/UI",
        "Prefabs/Characters",
        "Art",
        "Art/Models",
        "Art/Materials",
        "Art/Textures",
        "Art/UI",
        "Audio",
        "Audio/Music",
        "Audio/SFX",
        "Scenes",
        "Animations",
        "Resources",
        "Settings",
        "Plugins"
    };

    private string[] foldersToCreate;
    private Vector2 scrollPos;

    public void OnEnable()
    {
        foldersToCreate = (string[])standardFolders.Clone();
    }

    public void OnGUI()
    {
        if (foldersToCreate == null)
            OnEnable();

        GUILayout.Label("标准项目目录结构", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("勾选您希望在 Assets 根目录下自动生成的文件夹。生成时会自动放置说明文件 Readme.md。", MessageType.Info);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        for (int i = 0; i < standardFolders.Length; i++)
        {
            EditorGUILayout.BeginHorizontal();
            bool isIncluded = ArrayUtility.Contains(foldersToCreate, standardFolders[i]);
            bool newIncluded = EditorGUILayout.Toggle(isIncluded, GUILayout.Width(20));
            if (newIncluded && !isIncluded)
            {
                ArrayUtility.Add(ref foldersToCreate, standardFolders[i]);
            }
            else if (!newIncluded && isIncluded)
            {
                ArrayUtility.Remove(ref foldersToCreate, standardFolders[i]);
            }
            EditorGUILayout.LabelField(standardFolders[i]);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("一键生成目录与 Readme"))
        {
            GenerateFolders();
        }
    }

    private void GenerateFolders()
    {
        string dataPath = Application.dataPath;
        foreach (string folder in foldersToCreate)
        {
            string folderPath = Path.Combine(dataPath, folder);
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);

                string readmePath = Path.Combine(folderPath, "Readme.md");
                File.WriteAllText(readmePath, $"# {Path.GetFileName(folder)}\n\n请将与 {Path.GetFileName(folder)} 相关的资源存放在此目录下。");
            }
        }

        AssetDatabase.Refresh();
        Debug.Log("项目目录生成成功！");
    }
}
