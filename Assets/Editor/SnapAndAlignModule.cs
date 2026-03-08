using UnityEngine;
using UnityEditor;
using System.Linq;

public class SnapAndAlignModule
{
    private enum AlignAxis { X, Y, Z }
    private AlignAxis alignAxis = AlignAxis.X;
    private float spacing = 1.0f;

    public void OnGUI()
    {
        GUILayout.Label("等距对齐排列", EditorStyles.boldLabel);
        alignAxis = (AlignAxis)EditorGUILayout.EnumPopup("对齐轴向", alignAxis);
        spacing = EditorGUILayout.FloatField("间距", spacing);

        if (GUILayout.Button("对齐选中的物体"))
        {
            AlignObjects();
        }

        EditorGUILayout.Space();
        GUILayout.Label("吸附到地面", EditorStyles.boldLabel);
        if (GUILayout.Button("向下吸附到碰撞体 (Collider)"))
        {
            SnapToGround();
        }
    }

    private void AlignObjects()
    {
        if (Selection.transforms.Length < 2)
        {
            Debug.LogWarning("请至少选择2个物体进行对齐。");
            return;
        }

        var sortedTransforms = Selection.transforms.OrderBy(t =>
            alignAxis == AlignAxis.X ? t.position.x :
            alignAxis == AlignAxis.Y ? t.position.y : t.position.z).ToArray();

        Undo.RecordObjects(sortedTransforms, "对齐选中物体");

        Vector3 startPos = sortedTransforms[0].position;

        for (int i = 0; i < sortedTransforms.Length; i++)
        {
            Vector3 newPos = sortedTransforms[i].position;
            if (alignAxis == AlignAxis.X) newPos.x = startPos.x + i * spacing;
            else if (alignAxis == AlignAxis.Y) newPos.y = startPos.y + i * spacing;
            else if (alignAxis == AlignAxis.Z) newPos.z = startPos.z + i * spacing;

            sortedTransforms[i].position = newPos;
        }
    }

    private void SnapToGround()
    {
        if (Selection.transforms.Length == 0)
        {
            Debug.LogWarning("请选择要吸附的物体。");
            return;
        }

        Undo.RecordObjects(Selection.transforms, "吸附到地面");

        foreach (Transform t in Selection.transforms)
        {
            if (Physics.Raycast(t.position, Vector3.down, out RaycastHit hit, Mathf.Infinity))
            {
                t.position = hit.point;
            }
        }
    }
}
