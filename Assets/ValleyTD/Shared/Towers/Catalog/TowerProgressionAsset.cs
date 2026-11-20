using System;
using System.Linq;
using UnityEngine;
using ValleyTD.Match;

namespace ValleyTD.Towers
{
    [CreateAssetMenu(fileName="Progression",menuName="Tower Defense/Tower Progression")]
    public sealed class TowerProgressionAsset : ScriptableObject
    {
        [SerializeField] private TowerFormAsset[] forms=Array.Empty<TowerFormAsset>();
        [SerializeField] private int[] shardsPerLevel={2,5};
        [SerializeField] private float[] damageByLevel={1,1.25f,1.6f};
        public TowerFormAsset[] Forms=>(TowerFormAsset[])forms.Clone();
        public void Configure(TowerFormAsset[] entries){forms=(TowerFormAsset[])entries.Clone();}
        public TowerProgressionSettings CreateSettings()
        {
            if(forms!=null&&forms.Length==3)return new TowerProgressionSettings(); // Migrate older three-form assets safely until the roster builder is run.
            if(forms==null||forms.Any(f=>f==null||f.Prefab==null))throw new InvalidOperationException("Tower forms require prefabs.");
            var result=new TowerProgressionSettings{forms=forms.Select(f=>f.CreateDefinition()).Concat(forms.Any(f=>f.CreateDefinition().kind==TowerKind.Sporeborn)?Array.Empty<TowerFormDefinition>():new[]{TowerProgressionSettings.Defaults().First(f=>f.kind==TowerKind.Sporeborn)}).ToArray(),shardsPerLevel=(int[])shardsPerLevel.Clone(),damageByLevel=(float[])damageByLevel.Clone()};result.Validate();return result;
        }
        public static TowerProgressionAsset Load()=>Resources.Load<TowerProgressionAsset>("Towers/Justicars/Progression")??throw new InvalidOperationException("Missing Justicar progression asset. Run Create Justicar Prototype Assets.");
        public static GameObject LoadPrefab(string resource)
        {
            // Prefabs live beside their art sources; the resource catalogue keeps serialized GUID references.
            string canonical=resource=="Towers/WildfangTower"?"Towers/Roster/Wildfang":resource=="Towers/RunekeeperTower"?"Towers/Roster/Runekeeper":resource;
            var catalogue=Load();
            var entry=catalogue.forms.FirstOrDefault(f=>f!=null&&f.CreateDefinition().prefabResource==canonical);
            return entry!=null?entry.Prefab:Resources.Load<GameObject>(resource);
        }
        public string CompatibilityHash()=>BalanceSimulation.Hash(JsonUtility.ToJson(CreateSettings())+string.Join("|",forms.OrderBy(f=>f.CreateDefinition().id).Select(f=>f.Prefab.name)));
    }
}
