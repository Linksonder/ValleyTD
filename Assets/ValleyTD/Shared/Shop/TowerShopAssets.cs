using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Towers;

// Catalogue-backed prefab resolution and the local shop's offer pool.
public sealed partial class TowerShop
{
    private readonly Dictionary<ShopItem, ModularTower> prefabs = new Dictionary<ShopItem, ModularTower>();
    private ShopItem[] starterCards = Array.Empty<ShopItem>();
    private ShopItem[] advancedCards = Array.Empty<ShopItem>();

    private void LoadProgression()
    {
        var catalogue = TowerProgressionAsset.Load();
        progression = catalogue.CreateSettings();
        prefabs.Clear();
        foreach (var entry in catalogue.Forms)
        {
            var form = entry.CreateDefinition();
            var prefab = entry.Prefab.GetComponent<ModularTower>();
            if (prefab != null) prefabs[(ShopItem)form.card] = prefab;
        }

        starterCards = progression.forms.Where(form => TowerProgressionSettings.IsBaseCard(form.card))
            .Select(form => (ShopItem)form.card).ToArray();
        advancedCards = progression.forms.Where(form => TowerProgressionSettings.IsPlayableCard(form.card) &&
            !TowerProgressionSettings.IsBaseCard(form.card)).Select(form => (ShopItem)form.card).ToArray();
        if (starterCards.Length == 0) throw new InvalidOperationException("The tower shop catalogue has no starter cards.");

        // Keep old callers working without encoding art folder or prefab names here.
        if (prefabs.TryGetValue(ShopItem.JusticarWatchtower, out var watchtower)) prefabs[ShopItem.ArrowTower] = watchtower;
        if (prefabs.TryGetValue(ShopItem.ScraplingBoomcannon, out var cannon)) prefabs[ShopItem.CannonTower] = cannon;
    }

    public ModularTower PrefabFor(ShopItem item)
    {
        if (prefabs.TryGetValue(item, out var prefab)) return prefab;
        if (item == ShopItem.BallistaTower)
        {
            prefab = Resources.Load<ModularTower>("Towers/BallistaTower");
            prefabs[item] = prefab;
            return prefab;
        }
        return item == ShopItem.ArrowTower ? arrowTowerPrefab : null;
    }

    private void RollOffers()
    {
        var candidates = (ShopItem[])starterCards.Clone();
        Shuffle(candidates);
        int starters = Mathf.Min(candidates.Length, offers.Length - 1);
        Array.Copy(candidates, offers, starters);
        for (int i = starters; i < offers.Length; i++)
            offers[i] = advancedCards.Length > 0
                ? advancedCards[UnityEngine.Random.Range(0, advancedCards.Length)]
                : candidates[i % candidates.Length];
        if (UnityEngine.Random.value < HexPieces.SingleHexShopChance) offers[offers.Length - 1] = ShopItem.RaiseHex;
        Array.Clear(sold, 0, sold.Length);
        Shuffle(offers);
    }

    private static void Shuffle<T>(T[] values)
    {
        for (int i = values.Length - 1; i > 0; i--)
        {
            int other = UnityEngine.Random.Range(0, i + 1);
            T value = values[i]; values[i] = values[other]; values[other] = value;
        }
    }
}
