using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(RiverWaveControls))]
public sealed class RiverWaveControlsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        if (GUILayout.Button("Small varied waves + natural coast"))
        {
            var controls = (RiverWaveControls)target;
            Undo.RecordObject(controls, "Apply Small Water Waves Preset");
            controls.SmallWavesPreset();
            PrefabUtility.RecordPrefabInstancePropertyModifications(controls);
            EditorUtility.SetDirty(controls);
        }
        DrawDefaultInspector();
    }
}
