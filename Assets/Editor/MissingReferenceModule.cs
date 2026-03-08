using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

public class MissingReferenceModule
{
    private Vector2 scrollPos;
    private List<GameObject> objectsWithMissingRefs = new List<GameObject>();

    public void OnGUI()
    {
        GUILayout.Label("查找丢失的引用 (Missing References)", EditorStyles.boldLabel);

        if (GUILayout.Button("在当前场景中搜索"))
        {
            SearchInScene();
        }

        if (GUILayout.Button("在所有 Prefab 中搜索"))
        {
            SearchInPrefabs();
        }

        if (objectsWithMissingRefs.Count > 0)
        {
            EditorGUILayout.Space();
            GUILayout.Label($"找到了 {objectsWithMissingRefs.Count} 个包含丢失引用的物体。", EditorStyles.helpBox);

            if (GUILayout.Button("一键清理丢失的脚本 (危险操作)"))
            {
                ClearMissingScripts();
            }

            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            foreach (var go in objectsWithMissingRefs)
            {
                EditorGUILayout.ObjectField(go, typeof(GameObject), true);
            }
            EditorGUILayout.EndScrollView();
        }
        else
        {
            EditorGUILayout.HelpBox("没有找到包含丢失引用的物体。", MessageType.Info);
        }
    }

    private void SearchInScene()
    {
        objectsWithMissingRefs.Clear();
        GameObject[] allObjects = Object.FindObjectsOfType<GameObject>(true);
        foreach (var go in allObjects)
        {
            if (HasMissingComponent(go) || HasMissingFieldReference(go))
            {
                objectsWithMissingRefs.Add(go);
            }
        }
    }

    private void SearchInPrefabs()
    {
        objectsWithMissingRefs.Clear();
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                if (HasMissingComponent(prefab) || HasMissingFieldReference(prefab))
                {
                    objectsWithMissingRefs.Add(prefab);
                }

                Transform[] children = prefab.GetComponentsInChildren<Transform>(true);
                foreach (Transform child in children)
                {
                    if (HasMissingComponent(child.gameObject) || HasMissingFieldReference(child.gameObject))
                    {
                        if (!objectsWithMissingRefs.Contains(child.gameObject))
                        {
                            objectsWithMissingRefs.Add(child.gameObject);
                        }
                    }
                }
            }
        }
    }

    private bool HasMissingComponent(GameObject go)
    {
        Component[] components = go.GetComponents<Component>();
        return components.Any(c => c == null);
    }

    private bool HasMissingFieldReference(GameObject go)
    {
        Component[] components = go.GetComponents<Component>();
        foreach (var c in components)
        {
            if (c == null) continue;
            SerializedObject so = new SerializedObject(c);
            SerializedProperty sp = so.GetIterator();
            while (sp.NextVisible(true))
            {
                if (sp.propertyType == SerializedPropertyType.ObjectReference)
                {
                    if (sp.objectReferenceValue == null && sp.objectReferenceInstanceIDValue != 0)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private void ClearMissingScripts()
    {
        int removedCount = 0;
        foreach (var go in objectsWithMissingRefs)
        {
            if (go != null)
            {
                int count = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                removedCount += count;
                if (count > 0 && PrefabUtility.IsPartOfAnyPrefab(go))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(go);
                }
            }
        }
        Debug.Log($"成功移除了 {removedCount} 个丢失的脚本。");
        objectsWithMissingRefs.Clear();
    }
}
