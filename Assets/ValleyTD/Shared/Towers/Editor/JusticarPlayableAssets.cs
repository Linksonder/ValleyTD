using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Towers;

/// <summary>Connects the approved Justicar art to the shared solo/multiplayer roster.</summary>
[InitializeOnLoad]
public static class JusticarPlayableAssets
{
    const string Request = ".validation/justicar-playable.request";
    const string Result = ".validation/justicar-playable.result";
    static JusticarPlayableAssets() { EditorApplication.update += Check; }

    static void Check()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Build(); File.WriteAllText(Result, "OK: Sunspire and Sanctuary are playable in the shared shop."); }
        catch (Exception error) { File.WriteAllText(Result, error.ToString()); Debug.LogException(error); }
    }

    public static void Build()
    {
        var defaults = TowerProgressionSettings.Defaults();
        var catalogue = TowerProgressionAsset.Load();
        var entries = catalogue.Forms.ToList();
        foreach (var kind in new[] { TowerKind.SunspireBeacon, TowerKind.SanctuaryOfGrace })
        {
            var data = defaults.Single(form => form.kind == kind);
            var name = kind.ToString();
            var folder = "Assets/ValleyTD/Shared/Towers/Justicars/" + name;
            var prefabPath = folder + "/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (root.GetComponent<ModularTower>() == null) throw new InvalidOperationException(name + " needs a ModularTower component.");
                var identity = root.GetComponent<TowerIdentity>() ?? root.AddComponent<TowerIdentity>();
                var serialized = new SerializedObject(identity);
                serialized.FindProperty("kind").enumValueIndex = (int)kind;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var assetPath = folder + "/TowerDefinition.asset";
            var asset = AssetDatabase.LoadAssetAtPath<TowerFormAsset>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<TowerFormAsset>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            asset.Configure(data, prefab);
            EditorUtility.SetDirty(asset);
            entries.RemoveAll(item => item != null && item.CreateDefinition().kind == kind);
            entries.Add(asset);
        }
        catalogue.Configure(entries.ToArray());
        EditorUtility.SetDirty(catalogue);
        var settings = catalogue.CreateSettings();
        foreach (var kind in new[] { TowerKind.SunspireBeacon, TowerKind.SanctuaryOfGrace })
        {
            var form = settings.Find(kind);
            var prefab = TowerProgressionAsset.LoadPrefab(form.prefabResource);
            if (prefab == null || prefab.GetComponent<ModularTower>() == null ||
                prefab.GetComponent<TowerIdentity>()?.Kind != kind ||
                !TowerProgressionSettings.IsPlayableCard(form.card))
                throw new InvalidOperationException(kind + " is not wired as a playable tower.");
        }
        VerifyShopPurchases();
        AssetDatabase.SaveAssets();
    }

    static void VerifyShopPurchases()
    {
        // Exercise the same authoritative purchase path used by solo and multiplayer.
        foreach (var pair in new[] {
            (card: OfferKind.SunspireBeacon, kind: TowerKind.SunspireBeacon),
            (card: OfferKind.SanctuaryOfGrace, kind: TowerKind.SanctuaryOfGrace) })
        {
            var cells = Enumerable.Range(0, 8).SelectMany(x => Enumerable.Range(0, 6).Select(y =>
                new BoardDefinition.Cell { x=x, y=y, height=1,
                    position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3)) })).ToArray();
            var board = new BoardSimulation(new BoardDefinition(cells,new Vector2Int(0,0),new Vector2Int(7,5)),
                new MatchRules { openingFreeRaises=0, startingGold=100 },1);
            if (!board.Offers.Contains(pair.card)) throw new InvalidOperationException("Shop omitted " + pair.card);
            int cell = Enumerable.Range(0,board.Heights.Length).First(index => board.CanRaise(index));
            board.Offers[0]=OfferKind.RaiseHex;board.Sold[0]=false;
            if (!board.Buy(0,cell)) throw new InvalidOperationException("Could not raise purchase cell.");
            board.Offers[0]=pair.card;board.Sold[0]=false;
            if (!board.Buy(0,cell) || board.TowerKinds[cell]!=pair.kind)
                throw new InvalidOperationException("Could not buy " + pair.card);
        }
    }
}
