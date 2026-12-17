using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ValleyTD.Monsters;

[CustomEditor(typeof(MonsterDefinitionAsset))]
public sealed class MonsterDefinitionInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        foreach (var error in ((MonsterDefinitionAsset)target).ValidationErrors()) EditorGUILayout.HelpBox(error, MessageType.Error);
        EditorGUILayout.HelpBox("Stats are copied at match start. Restart the match to apply changes. Enabled offers appear in the combat-only monster shop. Multiplayer attack profiles override purchased HP, speed and leak damage; automatic waves keep base stats. Every purchasable creature grants at least +1 passive income.", MessageType.Info);
    }
}

[CustomEditor(typeof(MonsterCatalogAsset))]
public sealed class MonsterCatalogInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        foreach (var error in ((MonsterCatalogAsset)target).ValidationErrors()) EditorGUILayout.HelpBox(error, MessageType.Error);
    }

    public static void ValidateCatalogs()
    {
        var errors = new List<string>();
        var guids = AssetDatabase.FindAssets("t:MonsterCatalogAsset");
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var catalog = AssetDatabase.LoadAssetAtPath<MonsterCatalogAsset>(path);
            foreach (var error in catalog.ValidationErrors()) errors.Add($"{path}: {error}");
        }
        if (guids.Length == 0) Debug.LogWarning("No monster catalogs found.");
        else if (errors.Count == 0) Debug.Log($"MONSTER_CATALOGS_VALID: {guids.Length}");
        else foreach (var error in errors) Debug.LogError(error);
    }
}

[CustomEditor(typeof(WaveSettingsAsset))]
public sealed class WaveSettingsInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        try
        {
            var settings=((WaveSettingsAsset)target).CreateSettings();
            EditorGUILayout.HelpBox(settings.enabled?(settings.useProgression?"Authored creature progression enabled. Spawn timing is capped to the fight duration. Restart the match after editing.":"Budget waves enabled. Restart the match or lab run after editing."):"Planned waves disabled: the legacy spawner is used.",MessageType.Info);
        }
        catch(System.Exception e){EditorGUILayout.HelpBox(e.Message,MessageType.Error);}
    }
}
