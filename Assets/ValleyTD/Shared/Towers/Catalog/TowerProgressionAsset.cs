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
            // Compatibility with the original three-form catalogue.
            if (forms != null && forms.Length == 3) return new TowerProgressionSettings();
            ValidateReferences();
            var definitions = forms.Select(entry => entry.CreateDefinition()).ToList();
            AddLegacyDefinitions(definitions);
            var settings = new TowerProgressionSettings
            {
                forms = definitions.ToArray(),
                shardsPerLevel = (int[])shardsPerLevel.Clone(),
                damageByLevel = (float[])damageByLevel.Clone()
            };
            settings.Validate();
            return settings;
        }

        private void ValidateReferences()
        {
            if (forms == null) throw new InvalidOperationException("The tower catalogue has no form list.");
            for (int i = 0; i < forms.Length; i++)
            {
                var entry = forms[i];
                if (entry == null)
                    throw new InvalidOperationException($"Tower catalogue entry {i} has no definition assigned.");
                if (entry.Prefab == null)
                    throw new InvalidOperationException($"Tower catalogue entry {i} ('{entry.CreateDefinition().id}', asset '{entry.name}') has no prefab assigned.");
            }
        }

        private static void AddLegacyDefinitions(System.Collections.Generic.List<TowerFormDefinition> definitions)
        {
            var defaults = TowerProgressionSettings.Defaults();
            var additions = new[] { TowerKind.Sporeborn, TowerKind.ScraplingBoltwatch, TowerKind.ScraplingBoomcannon, TowerKind.ScraplingSawspitter };
            foreach (var kind in additions)
                if (!definitions.Any(form => form.kind == kind))
                    definitions.Add(defaults.First(form => form.kind == kind));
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
