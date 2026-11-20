using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(HexTowerSlot))]
public sealed class HexTowerSlotEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawSlot((HexTowerSlot)target);
    }

    internal static void DrawSlot(HexTowerSlot slot)
    {
        var settings = new SerializedObject(slot);
        settings.Update();
        EditorGUILayout.PropertyField(settings.FindProperty("towerPrefab"));
        settings.ApplyModifiedProperties();
        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.ObjectField("Current Tower", slot.Tower, typeof(ModularTower), true);

        bool blocked = EditorUtility.IsPersistent(slot) || EditorApplication.isPlayingOrWillChangePlaymode;
        using (new EditorGUI.DisabledScope(blocked || slot.Tower != null))
            if (GUILayout.Button("Place Tower"))
                slot.PlaceTower();
        using (new EditorGUI.DisabledScope(blocked || slot.Tower == null))
            if (GUILayout.Button("Remove Tower"))
                slot.RemoveTower();
        EditorGUILayout.HelpBox("One tower per hex. The slot stays at the centre and follows the tile height.", MessageType.Info);
    }
}
