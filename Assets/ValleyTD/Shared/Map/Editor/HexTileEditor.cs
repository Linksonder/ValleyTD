using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HexTile))]
[CanEditMultipleObjects]
public sealed class HexTileEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (serializedObject.isEditingMultipleObjects)
        {
            EditorGUILayout.HelpBox("Changes apply to all selected hexes. Select one hex to manage its tower.", MessageType.Info);
            return;
        }
        var tile = (HexTile)target;
        if (tile.TowerSlot != null)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Tower Slot", EditorStyles.boldLabel);
            HexTowerSlotEditor.DrawSlot(tile.TowerSlot);
        }
    }
}

