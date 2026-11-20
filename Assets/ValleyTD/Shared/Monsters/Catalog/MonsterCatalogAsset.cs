using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using ValleyTD.Match;

namespace ValleyTD.Monsters
{
    [CreateAssetMenu(fileName = "MonsterCatalog", menuName = "Tower Defense/Monster Catalog")]
    public sealed class MonsterCatalogAsset : ScriptableObject
    {
        [SerializeField] private MonsterDefinitionAsset[] monsters = Array.Empty<MonsterDefinitionAsset>();
        public MonsterDefinitionAsset[] Entries=>monsters==null?Array.Empty<MonsterDefinitionAsset>():(MonsterDefinitionAsset[])monsters.Clone();
        public void Configure(MonsterDefinitionAsset[] entries){monsters=(MonsterDefinitionAsset[])entries.Clone();}

        public IEnumerable<string> ValidationErrors()
        {
            if (monsters == null || monsters.Length == 0) { yield return "Add at least one monster."; yield break; }
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < monsters.Length; i++)
            {
                var asset = monsters[i];
                if (asset == null) { yield return $"Entry {i}: missing monster asset."; continue; }
                foreach (var error in asset.ValidationErrors()) yield return $"Entry {i} ({asset.Id}): {error}";
                if (!ids.Add(asset.Id ?? "")) yield return $"Duplicate monster ID '{asset.Id}'.";
            }
        }

        public MonsterCatalog CreateRuntimeCatalog()
        {
            var errors = ValidationErrors().ToArray();
            if (errors.Length > 0) throw new InvalidOperationException(string.Join("\n", errors));
            return new MonsterCatalog(monsters.Select(asset => asset.CreateDefinition()));
        }

        public string CompatibilityHash()
        {
            var catalog=CreateRuntimeCatalog();
            var text=new StringBuilder();
            foreach(var id in catalog.Ids)
            {
                catalog.TryGet(id,out var definition);TryGetPrefab(id,out var prefab);
                TryGetPresentation(id,out var look);
                text.Append(JsonUtility.ToJson(definition)).Append('|').Append(prefab.name).Append('|').Append(JsonUtility.ToJson(look)).Append('\n');
            }
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()))).Replace("-","");
        }

        public bool TryGetPrefab(string id, out GameObject prefab)
        {
            prefab = null;
            if (string.IsNullOrEmpty(id) || monsters == null) return false;
            foreach (var asset in monsters)
                if (asset != null && string.Equals(asset.Id, id, StringComparison.Ordinal)) { prefab = asset.Prefab; return prefab != null; }
            return false;
        }
        public bool TryGetPresentation(string id,out MonsterPresentation look)
        {
            look=null;
            foreach(var asset in monsters??Array.Empty<MonsterDefinitionAsset>())
                if(asset!=null&&asset.Id==id){look=asset.CreatePresentation();return look!=null;}
            return false;
        }
    }
}
