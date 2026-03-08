using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;

public class TodoListModule
{
    [Serializable]
    public class TodoTask
    {
        public string description = "";
        public bool isDone = false;
        public UnityEngine.Object linkedObject;
        public bool isBug = false;
    }

    private List<TodoTask> tasks = new List<TodoTask>();
    private Vector2 scrollPos;
    private const string PREFS_KEY = "ProjectTodoList_Tasks";

    public void OnEnable()
    {
        LoadTasks();
    }

    public void OnDisable()
    {
        SaveTasks();
    }

    public void OnGUI()
    {
        GUILayout.Label("项目待办事项 (Todo List)", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("添加任务"))
        {
            tasks.Add(new TodoTask());
        }
        if (GUILayout.Button("添加 Bug"))
        {
            tasks.Add(new TodoTask() { isBug = true });
        }
        if (GUILayout.Button("清除已完成"))
        {
            tasks.RemoveAll(t => t.isDone);
            SaveTasks();
        }
        EditorGUILayout.EndHorizontal();

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        for (int i = 0; i < tasks.Count; i++)
        {
            EditorGUILayout.BeginHorizontal("box");

            tasks[i].isDone = EditorGUILayout.Toggle(tasks[i].isDone, GUILayout.Width(20));

            Color oldColor = GUI.color;
            if (tasks[i].isBug) GUI.color = Color.red;
            tasks[i].description = EditorGUILayout.TextField(tasks[i].description);
            GUI.color = oldColor;

            tasks[i].linkedObject = EditorGUILayout.ObjectField(tasks[i].linkedObject, typeof(UnityEngine.Object), true, GUILayout.Width(100));

            if (GUILayout.Button("X", GUILayout.Width(20)))
            {
                tasks.RemoveAt(i);
                i--;
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();

        if (GUI.changed)
        {
            SaveTasks();
        }
    }

    private void SaveTasks()
    {
        string json = JsonUtility.ToJson(new Serialization<TodoTask>(tasks));
        EditorPrefs.SetString(PREFS_KEY, json);
    }

    private void LoadTasks()
    {
        if (EditorPrefs.HasKey(PREFS_KEY))
        {
            string json = EditorPrefs.GetString(PREFS_KEY);
            var serialization = JsonUtility.FromJson<Serialization<TodoTask>>(json);
            if (serialization != null && serialization.target != null)
            {
                tasks = serialization.target;
            }
        }
    }

    [Serializable]
    private class Serialization<T>
    {
        public List<T> target;
        public List<T> ToList() { return target; }
        public Serialization(List<T> target) { this.target = target; }
    }
}
