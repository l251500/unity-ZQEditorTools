using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using System.Collections.Generic;
using System.Linq;

public class ComponentCopierModule
{
    private GameObject sourceObject;
    private List<ComponentSelection> sourceComponents = new List<ComponentSelection>();
    private Vector2 scrollPos;

    private class ComponentSelection
    {
        public Component component;
        public bool isSelected = false;
        public string name;
        public bool canCopy;

        public ComponentSelection(Component comp)
        {
            component = comp;
            isSelected = false;
            // 获取组件类型名称，如果有自定义编辑器也可以获取得更漂亮，这里用基础的类型名
            name = comp.GetType().Name;
            
            // 排除不能复制的基础组件 (Transform 必定存在，且通常不能简单覆盖复制，特殊处理)
            canCopy = !(comp is Transform);
        }
    }

    public void OnGUI()
    {
        GUILayout.Label("组件批量克隆专家", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("一键将一个物体上的多个组件极其属性复制，覆盖或追加到几十个选中物体上。支持深度序列化拷贝(包含引用和各种配置数值)。", MessageType.Info);

        EditorGUILayout.Space();

        // --- 步骤 1：源物体选取 ---
        GUILayout.Label("步骤 1：指定包含模板组件的源物体", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        
        EditorGUI.BeginChangeCheck();
        sourceObject = (GameObject)EditorGUILayout.ObjectField("模板源头 (Source)", sourceObject, typeof(GameObject), true);
        if (EditorGUI.EndChangeCheck())
        {
            RefreshSourceComponents();
        }

        if (GUILayout.Button("将当前选中设为源", GUILayout.Width(130)))
        {
            if (Selection.activeGameObject != null)
            {
                sourceObject = Selection.activeGameObject;
                RefreshSourceComponents();
            }
        }
        EditorGUILayout.EndHorizontal();

        // 展示组件勾选列表
        if (sourceObject != null && sourceComponents.Count > 0)
        {
            EditorGUILayout.Space();
            GUILayout.Label("选择需要复制的组件集:", EditorStyles.label);
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("全选 可用组件", GUILayout.Width(120)))
            {
                foreach (var c in sourceComponents) if (c.canCopy) c.isSelected = true;
            }
            if (GUILayout.Button("取消全选", GUILayout.Width(80)))
            {
                foreach (var c in sourceComponents) c.isSelected = false;
            }
            EditorGUILayout.EndHorizontal();

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos, "box", GUILayout.MaxHeight(150));
            foreach (var item in sourceComponents)
            {
                if (!item.canCopy)
                {
                    GUI.enabled = false;
                    EditorGUILayout.ToggleLeft($"[{item.name}] (不支持或无需复制)", false);
                    GUI.enabled = true;
                }
                else
                {
                    item.isSelected = EditorGUILayout.ToggleLeft($" {item.name}", item.isSelected);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        EditorGUILayout.Space();
        
        // --- 步骤 2 & 3：执行 ---
        GUILayout.Label("步骤 2：直接在层级 (Hierarchy) 中框选所有目标物体。", EditorStyles.boldLabel);
        
        GameObject[] targetObjects = Selection.gameObjects.Where(go => go != sourceObject).ToArray();
        
        GUI.enabled = sourceObject != null && targetObjects.Length > 0 && sourceComponents.Any(c => c.isSelected);
        GUILayout.Label($"当前选中的有效目标数量：{targetObjects.Length}", EditorStyles.wordWrappedLabel);

        EditorGUILayout.Space();
        
        GUILayout.BeginHorizontal();
        
        GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
        if (GUILayout.Button("智能覆盖/替换组件\n(如果没有则添加)", GUILayout.Height(40)))
        {
            ExecuteCopy(targetObjects, true);
        }
        
        GUI.backgroundColor = new Color(0.3f, 0.6f, 1f);
        if (GUILayout.Button("仅安全追加组件\n(不论有无，直接增加)", GUILayout.Height(40)))
        {
            ExecuteCopy(targetObjects, false);
        }
        
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();
        
        GUI.enabled = true; // 恢复 GUI enabled 状态
    }

    private void RefreshSourceComponents()
    {
        sourceComponents.Clear();
        if (sourceObject != null)
        {
            Component[] comps = sourceObject.GetComponents<Component>();
            foreach (var c in comps)
            {
                if (c != null)
                {
                    sourceComponents.Add(new ComponentSelection(c));
                }
            }
        }
    }

    private void ExecuteCopy(GameObject[] targets, bool overwriteExisting)
    {
        if (targets.Length == 0) return;

        var selectedComps = sourceComponents.Where(c => c.isSelected && c.canCopy).Select(c => c.component).ToList();
        if (selectedComps.Count == 0) return;

        int addedCount = 0;
        int overwrittenCount = 0;

        foreach (GameObject target in targets)
        {
            Undo.RegisterFullObjectHierarchyUndo(target, "Batch Copy Components");

            foreach (Component srcComp in selectedComps)
            {
                System.Type compType = srcComp.GetType();
                
                if (overwriteExisting)
                {
                    Component existingComp = target.GetComponent(compType);
                    if (existingComp != null)
                    {
                        // 覆盖模式：利用 EditorUtility.CopySerialized 完全复制数值和引用
                        EditorUtility.CopySerialized(srcComp, existingComp);
                        overwrittenCount++;
                        continue;
                    }
                }
                
                // 追加模式或覆盖时不存在该组件：反射添加组件并克隆值
                // 注意对于一些要求唯一（[DisallowMultipleComponent]）的组件，添加时如果已经有了会报 Unity 原生警告
                Component newComp = Undo.AddComponent(target, compType);
                if (newComp != null)
                {
                    EditorUtility.CopySerialized(srcComp, newComp);
                    addedCount++;
                }
            }
        }

        Debug.Log($"<color=green>组件克隆完毕！</color> 横跨 {targets.Length} 个物体，共新增了 {addedCount} 个组件，覆盖更新了 {overwrittenCount} 个组件。");
    }
}
