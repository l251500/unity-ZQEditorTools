using UnityEngine;
using UnityEditor;

public class ToolkitHub : EditorWindow
{
    private string[] tabNames = new string[]
    {
        "对齐与吸附", "丢失引用", "批量重命名", "冗余资源", "目录生成", "待办（Todo）", "组件克隆", "巨型资源查杀"
    };

    private int selectedTab = 0;

    private SnapAndAlignModule snapTool;
    private MissingReferenceModule missingRefFinder;
    private BatchRenameModule renamer;
    private UnusedAssetModule unusedAssetCleaner;
    private FolderGeneratorModule folderGen;
    private TodoListModule todoList;
    private ComponentCopierModule componentCopier;
    private HeavyAssetFinderModule heavyAssetFinder;

    [MenuItem("Tools/游戏开发工具箱 (Dashboard)")]
    public static void ShowWindow()
    {
        // Parameter `utility: true` makes this window a floating tool window that stays on top
        // and is never occluded by the main Unity Editor window.
        var window = GetWindow<ToolkitHub>(true, "游戏开发工具箱", true);
        window.minSize = new Vector2(480, 520);
        window.ShowUtility();
    }

    private void OnEnable()
    {
        snapTool = new SnapAndAlignModule();
        missingRefFinder = new MissingReferenceModule();
        renamer = new BatchRenameModule();
        unusedAssetCleaner = new UnusedAssetModule();

        folderGen = new FolderGeneratorModule();
        folderGen.OnEnable();

        todoList = new TodoListModule();
        todoList.OnEnable();

        componentCopier = new ComponentCopierModule();
        heavyAssetFinder = new HeavyAssetFinderModule();
    }

    private void OnDisable()
    {
        if (todoList != null)
        {
            todoList.OnDisable();
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();

        // Draw the tabs centered
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        // We use a SelectionGrid for better wrapping / layout of tabs
        selectedTab = GUILayout.SelectionGrid(selectedTab, tabNames, 4, GUILayout.Width(position.width - 20));

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        EditorGUILayout.Space();

        // Draw a separator line
        Rect rect = EditorGUILayout.GetControlRect(false, 1);
        EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 1));

        EditorGUILayout.Space();

        // Standard margin wrapper for inner content
        GUILayout.BeginHorizontal();
        GUILayout.Space(10);
        GUILayout.BeginVertical();

        // Route the OnGUI to the currently selected tool
        switch (selectedTab)
        {
            case 0: snapTool.OnGUI(); break;
            case 1: missingRefFinder.OnGUI(); break;
            case 2: renamer.OnGUI(); break;
            case 3: unusedAssetCleaner.OnGUI(); break;
            case 4: folderGen.OnGUI(); break;
            case 5: todoList.OnGUI(); break;
            case 6: componentCopier.OnGUI(); break;
            case 7: heavyAssetFinder.OnGUI(); break;
        }

        GUILayout.EndVertical();
        GUILayout.Space(10);
        GUILayout.EndHorizontal();
    }
}
