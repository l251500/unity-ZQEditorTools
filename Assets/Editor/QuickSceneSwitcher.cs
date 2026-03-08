using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.IO;

public class QuickSceneSwitcher : EditorWindow
{
    private Vector2 scrollPosBuild;
    private Vector2 scrollPosCustom;
    
    // 自定义文件夹功能相关
    private DefaultAsset customFolder;
    private string customFolderPath = "";
    private List<string> customScenePaths = new List<string>();

    [MenuItem("Tools/极速场景切换器 (Scene Switcher)")]
    public static void ShowWindow()
    {
        var window = GetWindow<QuickSceneSwitcher>("场景切换");
        // 建议用户将此小窗口停靠在侧边栏，所以初始尺寸设为细长型
        window.minSize = new Vector2(250, 400); 
        window.Show();
    }

    private void OnEnable()
    {
        LoadCustomFolderPath();
        RefreshCustomScenes();
    }

    private void OnGUI()
    {
        DrawTopActionBar();
        DrawSeparator();
        DrawBuildScenes();
        DrawSeparator();
        DrawCustomScenes();
    }

    private void DrawTopActionBar()
    {
        GUILayout.Space(10);
        
        GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
        if (GUILayout.Button("▶ 一键从主菜单开始游戏\n(Play from Scene 0)", GUILayout.Height(45)))
        {
            PlayFromFirstScene();
        }
        GUI.backgroundColor = Color.white;
        
        GUILayout.Space(5);
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("当前场景快速存盘 (Save)", GUILayout.Height(25)))
        {
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("<color=cyan>当前场景已保存。</color>");
        }
        if (GUILayout.Button("打开 Build 设置页", GUILayout.Height(25)))
        {
            GetWindow(System.Type.GetType("UnityEditor.BuildPlayerWindow,UnityEditor"));
        }
        EditorGUILayout.EndHorizontal();
        
        GUILayout.Space(5);
    }

    private void DrawBuildScenes()
    {
        GUILayout.Label("正式编译场景 (Build Settings)", EditorStyles.boldLabel);
        
        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
        
        if (buildScenes.Length == 0)
        {
            EditorGUILayout.HelpBox("Build Settings 中还没有添加任何场景。", MessageType.Warning);
            return;
        }

        scrollPosBuild = EditorGUILayout.BeginScrollView(scrollPosBuild, "box", GUILayout.MaxHeight(200));
        
        for (int i = 0; i < buildScenes.Length; i++)
        {
            EditorBuildSettingsScene scene = buildScenes[i];
            
            // 忽略未被勾选的场景
            if (!scene.enabled) continue;
            
            string sceneName = Path.GetFileNameWithoutExtension(scene.path);
            string currentScenePath = SceneManager.GetActiveScene().path;
            
            bool isCurrent = (scene.path == currentScenePath);
            
            EditorGUILayout.BeginHorizontal();
            
            // 如果是当前场景，把文字高亮
            GUIStyle labelStyle = isCurrent ? EditorStyles.boldLabel : EditorStyles.label;
            if (isCurrent) GUI.contentColor = Color.green;
            
            GUILayout.Label($"[{i}]", GUILayout.Width(25));
            
            if (GUILayout.Button(sceneName, labelStyle, GUILayout.Height(22)))
            {
                SwitchToScene(scene.path);
            }
            
            GUI.contentColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }
        
        EditorGUILayout.EndScrollView();
    }

    private void DrawCustomScenes()
    {
        GUILayout.Label("测试场景快捷目录 (Custom Folder)", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        
        customFolder = (DefaultAsset)EditorGUILayout.ObjectField(customFolder, typeof(DefaultAsset), false);
        
        if (EditorGUI.EndChangeCheck())
        {
            if (customFolder != null)
            {
                string path = AssetDatabase.GetAssetPath(customFolder);
                if (AssetDatabase.IsValidFolder(path))
                {
                    customFolderPath = path;
                    SaveCustomFolderPath();
                    RefreshCustomScenes();
                }
                else
                {
                    customFolder = null;
                    customFolderPath = "";
                }
            }
            else
            {
                customFolderPath = "";
                customScenePaths.Clear();
                SaveCustomFolderPath();
            }
        }
        
        if (GUILayout.Button("刷新", GUILayout.Width(50)))
        {
            RefreshCustomScenes();
        }
        EditorGUILayout.EndHorizontal();

        if (string.IsNullOrEmpty(customFolderPath))
        {
            EditorGUILayout.HelpBox("拖入一个包含测试场景的文件夹来快速访问它们。", MessageType.Info);
            return;
        }

        if (customScenePaths.Count == 0)
        {
            EditorGUILayout.HelpBox("该文件夹下没有找到 .unity 场景文件。", MessageType.Warning);
            return;
        }

        scrollPosCustom = EditorGUILayout.BeginScrollView(scrollPosCustom, "box");
        
        string activePath = SceneManager.GetActiveScene().path;

        foreach (var path in customScenePaths)
        {
            string sceneName = Path.GetFileNameWithoutExtension(path);
            bool isCurrent = (path == activePath);

            GUI.backgroundColor = isCurrent ? new Color(0.7f, 0.9f, 0.7f) : new Color(0.9f, 0.9f, 1f);
            
            if (GUILayout.Button(sceneName, GUILayout.Height(25)))
            {
                SwitchToScene(path);
            }
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndScrollView();
    }

    private void RefreshCustomScenes()
    {
        customScenePaths.Clear();
        if (string.IsNullOrEmpty(customFolderPath)) return;

        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { customFolderPath });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!string.IsNullOrEmpty(path))
            {
                customScenePaths.Add(path);
            }
        }
        // 按字母顺序排序
        customScenePaths.Sort();
    }

    private void SwitchToScene(string targetPath)
    {
        if (SceneManager.GetActiveScene().path == targetPath)
        {
            Debug.Log("已经是当前场景，无需切换。");
            return;
        }

        // 提示用户保存当前被修改过的场景 (核心 API)
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            EditorSceneManager.OpenScene(targetPath);
        }
    }

    private void PlayFromFirstScene()
    {
        if (EditorApplication.isPlaying)
        {
            EditorApplication.isPlaying = false;
            return;
        }

        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("提示", "Build Settings 中没有添加任何场景！", "前往添加");
            GetWindow(System.Type.GetType("UnityEditor.BuildPlayerWindow,UnityEditor"));
            return;
        }

        string firstScenePath = null;
        foreach (var s in scenes)
        {
            if (s.enabled)
            {
                firstScenePath = s.path;
                break;
            }
        }

        if (string.IsNullOrEmpty(firstScenePath))
        {
            EditorUtility.DisplayDialog("提示", "未找到启用的主场景！", "确定");
            return;
        }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            EditorSceneManager.OpenScene(firstScenePath);
            EditorApplication.isPlaying = true;
        }
    }

    private void SaveCustomFolderPath()
    {
        EditorPrefs.SetString("QuickSceneSwitcher_FolderPath", customFolderPath);
    }

    private void LoadCustomFolderPath()
    {
        customFolderPath = EditorPrefs.GetString("QuickSceneSwitcher_FolderPath", "");
        if (!string.IsNullOrEmpty(customFolderPath))
        {
            customFolder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(customFolderPath);
        }
    }

    private void DrawSeparator()
    {
        GUILayout.Space(5);
        Rect rect = EditorGUILayout.GetControlRect(false, 1);
        EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 1));
        GUILayout.Space(5);
    }
}
