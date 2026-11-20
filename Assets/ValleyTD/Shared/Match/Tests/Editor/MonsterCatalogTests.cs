using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ValleyTD.Monsters;

namespace ValleyTD.Match.Tests
{
    public sealed class MonsterCatalogTests
    {
        [Test]
        public void RuntimeCatalogCopiesSourceAndReturnedDefinitions()
        {
            var source = new MonsterDefinition();
            var catalog = new MonsterCatalog(new[] { source });
            source.stats.health = 1000; source.solo.price = 999; source.id = "changed";
            Assert.That(catalog.TryGet("orc", out var first), Is.True);
            Assert.That(first.stats.health, Is.EqualTo(50));
            first.stats.health = 1; first.multiplayer.price = 999;
            Assert.That(catalog.TryGet("orc", out var second), Is.True);
            Assert.That(second.stats.health, Is.EqualTo(50));
            Assert.That(second.multiplayer.price, Is.EqualTo(3));
            Assert.That(catalog.TryGet(null, out _), Is.False);
            Assert.That(catalog.TryGet("unknown", out _), Is.False);
        }

        [Test]
        public void CatalogRejectsEmptyNullAndDuplicateDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => new MonsterCatalog(null));
            Assert.Throws<ArgumentException>(() => new MonsterCatalog(Array.Empty<MonsterDefinition>()));
            Assert.Throws<ArgumentException>(() => new MonsterCatalog(new MonsterDefinition[] { null }));
            Assert.Throws<ArgumentException>(() => new MonsterCatalog(new[] { new MonsterDefinition(), new MonsterDefinition() }));
        }

        [TestCase("")][TestCase("Orc")][TestCase("orc space")][TestCase("../orc")][TestCase("1orc")][TestCase("orc\n")]
        public void InvalidStableIdsAreRejected(string id)
        {
            var definition = new MonsterDefinition { id = id };
            Assert.Throws<ArgumentException>(() => new MonsterCatalog(new[] { definition }));
        }

        [Test]
        public void InvalidStatsAndEconomyAreReportedWithoutSilentClamping()
        {
            var definition = new MonsterDefinition();
            definition.stats.health = 0; definition.stats.speed = float.NaN;
            definition.stats.healthGrowthPerWave = float.PositiveInfinity;
            definition.solo.enabled = true; definition.solo.price = 0;
            definition.multiplayer.incomeGain = -1;
            Assert.That(definition.ValidationErrors().Count(), Is.EqualTo(5));
            Assert.Throws<ArgumentException>(() => new MonsterCatalog(new[] { definition }));
            Assert.That(definition.stats.health, Is.Zero);
        }

        [Test]
        public void MissingNestedConfigurationsAreRejected()
        {
            var definition = new MonsterDefinition { stats = null, solo = null, multiplayer = null };
            Assert.That(definition.ValidationErrors().Count(), Is.EqualTo(3));
        }

        [Test]
        public void ReorderingOrRenamingDoesNotChangeIdentity()
        {
            var orc = new MonsterDefinition { displayName = "Renamed Orc" };
            var animal = new MonsterDefinition { id = "animal_test", displayName = "Animal" };
            var catalog = new MonsterCatalog(new[] { animal, orc });
            Assert.That(catalog.TryGet("orc", out var result), Is.True);
            Assert.That(result.displayName, Is.EqualTo("Renamed Orc"));
            Assert.That(catalog.Count, Is.EqualTo(2));
        }

        [Test]
        public void ShippedCatalogResolvesPrefabsAndEnablesCombatShopOffers()
        {
            var asset = AssetDatabase.LoadAssetAtPath<MonsterCatalogAsset>("Assets/ValleyTD/Shared/Resources/Monsters/MonsterCatalog.asset");
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.ValidationErrors(), Is.Empty);
            var catalog = asset.CreateRuntimeCatalog();
            Assert.That(catalog.TryGet("orc", out var orc), Is.True);
            Assert.That(catalog.TryGet("skeleton", out var skeleton), Is.True);
            Assert.That(skeleton.stats.health, Is.EqualTo(60));
            Assert.That(asset.TryGetPrefab("skeleton", out var skeletonPrefab), Is.True);
            Assert.That(AssetDatabase.GetAssetPath(skeletonPrefab), Is.EqualTo("Assets/ValleyTD/Shared/Monsters/Units/Skeleton.prefab"));
            Assert.That(orc.stats.health, Is.EqualTo(100));
            Assert.That(orc.stats.speed, Is.EqualTo(.9f));
            Assert.That(orc.stats.killGold, Is.EqualTo(1));
            Assert.That(orc.stats.leakDamage, Is.EqualTo(1));
            Assert.That(orc.stats.healthGrowthPerWave, Is.EqualTo(new MatchRules().orcGrowthPerRound));
            Assert.That(orc.stats.speedGrowthPerWave, Is.EqualTo(new MatchRules().orcGrowthPerRound));
            Assert.That(orc.multiplayer.price, Is.EqualTo(30));
            Assert.That(orc.solo.enabled,Is.True);
            Assert.That(orc.multiplayer.enabled,Is.True);
            Assert.That(orc.multiplayer.price,Is.EqualTo(30));
            Assert.That(orc.multiplayer.incomeGain,Is.Zero);
            Assert.That(asset.TryGetPrefab("orc", out var prefab), Is.True);
            Assert.That(AssetDatabase.GetAssetPath(prefab), Is.EqualTo("Assets/ValleyTD/Shared/Monsters/Units/Orc.prefab"));
            Assert.That(asset.TryGetPrefab("missing", out _), Is.False);
        }
        [Test]
        public void CatalogCompatibilityIgnoresListOrderButDetectsStatChanges()
        {
            var original=AssetDatabase.LoadAssetAtPath<MonsterCatalogAsset>("Assets/ValleyTD/Shared/Resources/Monsters/MonsterCatalog.asset");
            var clone=UnityEngine.Object.Instantiate(original);
            var definition=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<MonsterDefinitionAsset>("Assets/ValleyTD/Shared/Resources/Monsters/Orc.asset"));
            try
            {
                var serialized=new SerializedObject(clone);var entries=serialized.FindProperty("monsters");
                entries.MoveArrayElement(0,1);serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(clone.CompatibilityHash(),Is.EqualTo(original.CompatibilityHash()));
                var data=new SerializedObject(definition);data.FindProperty("definition").FindPropertyRelative("stats").FindPropertyRelative("health").intValue=75;data.ApplyModifiedPropertiesWithoutUndo();
                entries.GetArrayElementAtIndex(1).objectReferenceValue=definition;serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(clone.CompatibilityHash(),Is.Not.EqualTo(original.CompatibilityHash()));
            }
            finally{UnityEngine.Object.DestroyImmediate(clone);UnityEngine.Object.DestroyImmediate(definition);}
        }

        [Test]
        public void AssetValidationRejectsMissingAndDuplicateEntries()
        {
            var asset = ScriptableObject.CreateInstance<MonsterCatalogAsset>();
            var definition = ScriptableObject.CreateInstance<MonsterDefinitionAsset>();
            try
            {
                Assert.That(asset.ValidationErrors(), Is.Not.Empty);
                Assert.That(definition.ValidationErrors(), Does.Contain("Visual prefab is required."));
                var serialized = new SerializedObject(asset);
                var entries = serialized.FindProperty("monsters"); entries.arraySize = 2;
                entries.GetArrayElementAtIndex(0).objectReferenceValue = definition;
                entries.GetArrayElementAtIndex(1).objectReferenceValue = definition;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.ValidationErrors().Any(error => error.Contains("Duplicate")), Is.True);
                Assert.Throws<InvalidOperationException>(() => asset.CreateRuntimeCatalog());
                entries.GetArrayElementAtIndex(0).objectReferenceValue = null;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(asset.ValidationErrors().Any(error => error.Contains("missing monster")), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); UnityEngine.Object.DestroyImmediate(definition); }
        }
    }
}
