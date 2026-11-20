using UnityEngine;

public sealed class HexMonsterPool : ScriptableObject
{
    [SerializeField] private GameObject[] prefabs = System.Array.Empty<GameObject>();
    [SerializeField] private GameObject testPrefab;
    [SerializeField] private Material paletteMaterial;

    internal Material PaletteMaterial => paletteMaterial;

    internal GameObject[] GetSpawnChoices()
    {
        return testPrefab != null ? new[] { testPrefab } :
            System.Array.FindAll(prefabs, prefab => prefab != null);
    }
}
