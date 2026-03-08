using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text;

public class CustomScriptCreator : EditorWindow
{
    private string scriptName = "NewScript";
    private string nameSpace = "MyGame";
    private string authorName = "Developer";

    public enum ScriptType
    {
        单例模式_Singleton,
        UI面板类_UIPanel,
        数据类_ScriptableObject,
        普通脚本_MonoBehaviour
    }

    private ScriptType scriptType = ScriptType.单例模式_Singleton;

    // 优先级别 81 使得该菜单项出现在标准的 C# 生成下方的 Assets/Create 内
    [MenuItem("Assets/Create/创建脚本模板 (Script Template)...", false, 81)]
    public static void ShowWindow()
    {
        var window = GetWindow<CustomScriptCreator>("快捷脚本模板生成器");
        window.minSize = new Vector2(350, 250);
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Label("配置脚本信息", EditorStyles.boldLabel);

        scriptName = EditorGUILayout.TextField("类名 (Class Name)", scriptName);
        nameSpace = EditorGUILayout.TextField("命名空间 (Namespace)", nameSpace);
        authorName = EditorGUILayout.TextField("作者 (Author)", authorName);

        EditorGUILayout.Space();
        scriptType = (ScriptType)EditorGUILayout.EnumPopup("生成模板类型", scriptType);

        EditorGUILayout.Space();

        if (GUILayout.Button("生成代码 (Generate)", GUILayout.Height(30)))
        {
            GenerateScript();
        }
    }

    private void GenerateScript()
    {
        if (string.IsNullOrEmpty(scriptName))
        {
            EditorUtility.DisplayDialog("提示", "脚本名字不能为空！", "确定");
            return;
        }

        // 获取当前项目窗口选中的路径
        string path = GetSelectedPathOrFallback();
        string fullPath = Path.Combine(path, scriptName + ".cs");

        if (File.Exists(fullPath))
        {
            EditorUtility.DisplayDialog("冲突", "当前目录下已存在同名文件！", "确定");
            return;
        }

        string sourceCode = GetTemplateCode();
        File.WriteAllText(fullPath, sourceCode, Encoding.UTF8);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(); // 刷新 Unity 编辑器使其编译

        // 选中刚创建的文件
        Object obj = AssetDatabase.LoadAssetAtPath<Object>(fullPath);
        Selection.activeObject = obj;

        Close(); // 关闭窗口
    }

    private string GetTemplateCode()
    {
        string currentData = System.DateTime.Now.ToString("yyyy-MM-dd");
        string nsStart = string.IsNullOrEmpty(nameSpace) ? "" : $"namespace {nameSpace}\n{{\n";
        string nsEnd = string.IsNullOrEmpty(nameSpace) ? "" : "}\n";
        string indent = string.IsNullOrEmpty(nameSpace) ? "" : "    ";

        StringBuilder sb = new StringBuilder();

        // 文件头注释
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// Author: {authorName}");
        sb.AppendLine($"/// Date: {currentData}");
        sb.AppendLine($"/// Description: ");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("using UnityEngine;");
        sb.AppendLine("using System.Collections;");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine();

        sb.Append(nsStart);

        switch (scriptType)
        {
            case ScriptType.单例模式_Singleton:
                sb.AppendLine($"{indent}public class {scriptName} : MonoBehaviour");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    public static {scriptName} Instance {{ get; private set; }}");
                sb.AppendLine();
                sb.AppendLine($"{indent}    private void Awake()");
                sb.AppendLine($"{indent}    {{");
                sb.AppendLine($"{indent}        if (Instance != null && Instance != this)");
                sb.AppendLine($"{indent}        {{");
                sb.AppendLine($"{indent}            Destroy(gameObject);");
                sb.AppendLine($"{indent}            return;");
                sb.AppendLine($"{indent}        }}");
                sb.AppendLine($"{indent}        Instance = this;");
                sb.AppendLine($"{indent}        DontDestroyOnLoad(gameObject); // 可选：场景切换不销毁");
                sb.AppendLine($"{indent}    }}");
                sb.AppendLine();
                sb.AppendLine($"{indent}    // Start is called before the first frame update");
                sb.AppendLine($"{indent}    private void Start()");
                sb.AppendLine($"{indent}    {{");
                sb.AppendLine($"{indent}        ");
                sb.AppendLine($"{indent}    }}");
                sb.AppendLine($"{indent}}}");
                break;

            case ScriptType.UI面板类_UIPanel:
                sb.AppendLine($"{indent}using UnityEngine.UI;");
                sb.AppendLine();
                sb.AppendLine($"{indent}public class {scriptName} : MonoBehaviour");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    // [Header(\"UI References\")]");
                sb.AppendLine($"{indent}    // public Button closeButton;");
                sb.AppendLine();
                sb.AppendLine($"{indent}    private void Awake()");
                sb.AppendLine($"{indent}    {{");
                sb.AppendLine($"{indent}        // 初始化UI组件，绑定事件等");
                sb.AppendLine($"{indent}    }}");
                sb.AppendLine();
                sb.AppendLine($"{indent}    public void Show()");
                sb.AppendLine($"{indent}    {{");
                sb.AppendLine($"{indent}        gameObject.SetActive(true);");
                sb.AppendLine($"{indent}    }}");
                sb.AppendLine();
                sb.AppendLine($"{indent}    public void Hide()");
                sb.AppendLine($"{indent}    {{");
                sb.AppendLine($"{indent}        gameObject.SetActive(false);");
                sb.AppendLine($"{indent}    }}");
                sb.AppendLine($"{indent}}}");
                break;

            case ScriptType.数据类_ScriptableObject:
                sb.AppendLine($"{indent}[CreateAssetMenu(fileName = \"{scriptName}\", menuName = \"ScriptableObjects/{scriptName}\")]");
                sb.AppendLine($"{indent}public class {scriptName} : ScriptableObject");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    [Header(\"Data Configuration\")]");
                sb.AppendLine($"{indent}    public int id;");
                sb.AppendLine($"{indent}    public string configName;");
                sb.AppendLine($"{indent}}}");
                break;

            case ScriptType.普通脚本_MonoBehaviour:
                sb.AppendLine($"{indent}public class {scriptName} : MonoBehaviour");
                sb.AppendLine($"{indent}{{");
                sb.AppendLine($"{indent}    private void Start()");
                sb.AppendLine($"{indent}    {{");
                sb.AppendLine($"{indent}        ");
                sb.AppendLine($"{indent}    }}");
                sb.AppendLine();
                sb.AppendLine($"{indent}    private void Update()");
                sb.AppendLine($"{indent}    {{");
                sb.AppendLine($"{indent}        ");
                sb.AppendLine($"{indent}    }}");
                sb.AppendLine($"{indent}}}");
                break;
        }

        sb.Append(nsEnd);
        return sb.ToString();
    }

    private string GetSelectedPathOrFallback()
    {
        string path = "Assets";
        foreach (UnityEngine.Object obj in Selection.GetFiltered(typeof(UnityEngine.Object), SelectionMode.Assets))
        {
            path = AssetDatabase.GetAssetPath(obj);
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                path = Path.GetDirectoryName(path);
                break;
            }
        }
        return path;
    }
}
