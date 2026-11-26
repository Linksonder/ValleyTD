using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class SporebornWeaponSetup
{
    public const string PrefabPath="Assets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/SB_T1_MushroomTower.prefab";
    public static void Configure(GameObject tower)
    {
        var nodes=tower.GetComponentsInChildren<Transform>(true);
        var pivot=nodes.FirstOrDefault(t=>t.name.StartsWith("GunPivot",StringComparison.Ordinal));
        var muzzle=nodes.FirstOrDefault(t=>t.name.StartsWith("SporeEmitter",StringComparison.Ordinal)&&t.name!="SporeEmitter FX");
        if(pivot==null||muzzle==null)throw new InvalidOperationException("Sporeborn model needs its exported gun pivot and muzzle.");
        var weapon=tower.GetComponent<TowerWeaponView>()??tower.AddComponent<TowerWeaponView>();
        weapon.Configure(pivot,muzzle);
        foreach(var renderer in pivot.GetComponentsInChildren<MeshRenderer>(true)){renderer.enabled=true;renderer.gameObject.SetActive(true);}
        var effects=new SerializedObject(tower.GetComponent<SporebornEffects>());
        effects.FindProperty("emitter").objectReferenceValue=muzzle;effects.ApplyModifiedPropertiesWithoutUndo();
        var modular=new SerializedObject(tower.GetComponent<ModularTower>());
        modular.FindProperty("occupantSocket").objectReferenceValue=muzzle;modular.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(weapon);
    }
    public static void Repair()
    {
        var tower=PrefabUtility.LoadPrefabContents(PrefabPath);
        try{Configure(tower);PrefabUtility.SaveAsPrefabAsset(tower,PrefabPath);}
        finally{PrefabUtility.UnloadPrefabContents(tower);}
        AssetDatabase.SaveAssets();
        Debug.Log("SPOREBORN_WEAPON_OK: visible gun, aiming pivot and projectile muzzle connected.");
    }
}
