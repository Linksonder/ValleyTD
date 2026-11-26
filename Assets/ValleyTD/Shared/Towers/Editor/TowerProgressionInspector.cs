using UnityEditor;
using UnityEngine;
using ValleyTD.Towers;

[CustomEditor(typeof(TowerProgressionAsset))]
public sealed class TowerProgressionInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        try{((TowerProgressionAsset)target).CreateSettings();EditorGUILayout.HelpBox("Valid progression. Restart the match after changing definitions or level rules.",MessageType.Info);}
        catch(System.Exception e){EditorGUILayout.HelpBox(e.Message,MessageType.Error);}
    }
    [MenuItem("Valley TD Tools/Towers/Balance/Tower Definitions")]
    public static void Open(){var asset=TowerProgressionAsset.Load();Selection.activeObject=asset;EditorGUIUtility.PingObject(asset);}
}
