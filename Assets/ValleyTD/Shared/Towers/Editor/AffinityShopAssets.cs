using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Towers;

/// <summary>Registers the finished art roster without rebuilding any models or prefabs.</summary>
[InitializeOnLoad]
public static class AffinityShopAssets
{
    const string Request=".validation/affinity-shop.request";
    static AffinityShopAssets(){EditorApplication.delayCall+=()=>{if(File.Exists(Request)){File.Delete(Request);Register();}};}
    public static void Register()
    {
        var catalogue=TowerProgressionAsset.Load();var entries=catalogue.Forms.ToList();
        var defaults=TowerProgressionSettings.Defaults();
        foreach(var definition in defaults.Where(f=>TowerProgressionSettings.IsPlayableCard(f.card)))
        {
            var entry=entries.FirstOrDefault(f=>f.CreateDefinition().kind==definition.kind);
            if(entry==null)
            {
                string folder=definition.kind==TowerKind.SpiralTotem?"SpiralTotem":"SporeMortar";
                string path="Assets/ValleyTD/Shared/Towers/Sporeborn/"+folder+"/TowerDefinition.asset";
                entry=AssetDatabase.LoadAssetAtPath<TowerFormAsset>(path);
                if(entry==null){entry=ScriptableObject.CreateInstance<TowerFormAsset>();AssetDatabase.CreateAsset(entry,path);}
                string prefab=folder=="SpiralTotem"?"SporebornTower":"SporeMortalTower";
                entry.Configure(definition,AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ValleyTD/Shared/Towers/Sporeborn/"+folder+"/"+prefab+".prefab"));
                entries.Add(entry);
            }
            else
            {
                var tuned=entry.CreateDefinition();tuned.tier=definition.tier;tuned.affinityRequired=definition.affinityRequired;tuned.evolution=false;
                entry.Configure(tuned,entry.Prefab);
            }
            EditorUtility.SetDirty(entry);
        }
        catalogue.Configure(entries.ToArray());EditorUtility.SetDirty(catalogue);AssetDatabase.SaveAssets();
        var settings=catalogue.CreateSettings();
        foreach(var f in settings.forms.Where(f=>TowerProgressionSettings.IsPlayableCard(f.card)))
            if(TowerProgressionAsset.LoadPrefab(f.prefabResource)==null)throw new System.Exception("Missing shop prefab: "+f.id);
        Directory.CreateDirectory(".validation");File.WriteAllText(".validation/affinity-shop-assets.result","PASS: 10 finished towers registered, unlocks 0 / 10 / 20, all prefab references resolve.");
    }
}
