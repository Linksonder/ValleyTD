using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using ValleyTD.Monsters;

namespace ValleyTD.Match.Tests
{
    public sealed class CreatureCatalogTests
    {
        private static MonsterCatalogAsset Catalog()=>Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        [Test]
        public void AllSixteenCreaturesHaveValidStatsPresentationsAndPrefabs()
        {
            var catalog=Catalog();Assert.That(catalog.ValidationErrors(),Is.Empty);
            Assert.That(catalog.Entries.Length,Is.GreaterThanOrEqualTo(16));
            string[] ids={"orc","skeleton","alien_grunt","alien_leader","alien_undercover","minotaur","skeleton_mage","skeleton_warrior","werewolf","chicken","penguin","cat","dog","deer","horse","tiger"};
            var runtime=catalog.CreateRuntimeCatalog();
            foreach(var id in ids)
            {
                Assert.That(runtime.TryGet(id,out var definition),Is.True,id);
                Assert.That(definition.role,Is.Not.Empty,id);Assert.That(definition.description,Is.Not.Empty,id);
                Assert.That(catalog.TryGetPresentation(id,out var look),Is.True,id);
                Assert.That(catalog.TryGetPrefab(id,out var prefab),Is.True,id);
                Assert.That(prefab.GetComponentsInChildren<Renderer>(true),Is.Not.Empty,id);
                Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(true),Is.Empty,id+" retained demo logic");
                Assert.That(prefab.GetComponentsInChildren<Collider>(true),Is.Empty,id+" retained colliders");
                look.heightScale=99;catalog.TryGetPresentation(id,out var original);
                Assert.That(original.heightScale,Is.Not.EqualTo(99));
                Assert.That(definition.solo.enabled,Is.True);
                Assert.That(definition.multiplayer.enabled,Is.True,"All catalog monsters are available in the offense shop");
            }
        }
        [Test]
        public void EveryAnimalHasALoopingWalkThatMovesItsRigAndUrpMaterials()
        {
            var animals=Catalog().Entries.Where(a=>a.CreateDefinition().family==CreatureFamily.Animal).ToArray();
            Assert.That(animals.Length,Is.EqualTo(7));
            foreach(var asset in animals)
            {
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(asset.Prefab);
                try
                {
                    var animator=instance.GetComponentInChildren<Animator>();Assert.That(animator,Is.Not.Null,asset.Id);
                    Assert.That(animator.applyRootMotion,Is.False,asset.Id);
                    var clip=animator.runtimeAnimatorController.animationClips.Single();
                    Assert.That(clip.isLooping,Is.True,asset.Id);
                    var transforms=instance.GetComponentsInChildren<Transform>();
                    clip.SampleAnimation(instance,0);var rotations=transforms.Select(t=>t.localRotation).ToArray();var positions=transforms.Select(t=>t.localPosition).ToArray();
                    clip.SampleAnimation(instance,clip.length*.25f);
                    Assert.That(transforms.Where((t,i)=>Quaternion.Angle(rotations[i],t.localRotation)>.01f||Vector3.Distance(positions[i],t.localPosition)>.0001f).Any(),Is.True,asset.Id+" walk did not move bones");
                    foreach(var material in instance.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials))
                    {Assert.That(material,Is.Not.Null,asset.Id);Assert.That(material.shader.name,Does.StartWith("Universal Render Pipeline/"),asset.Id);}
                    Assert.That(asset.CreatePresentation().preserveMaterials,Is.True,asset.Id);
                }
                finally{UnityEngine.Object.DestroyImmediate(instance);}
            }
        }
        [Test]
        public void EveryTypeCanMoveDieRewardAndLeakThroughTheSharedSimulation()
        {
            var scenario=new BalanceScenario{towers=Array.Empty<BalanceTower>()};var definition=scenario.CreateBoard();
            var tower=definition.Cells.First(c=>c.x==1&&c.y==0);tower.height=2;tower.tower=true;
            var catalog=Catalog().CreateRuntimeCatalog();int id=0;
            foreach(var type in catalog.Ids)
            {
                catalog.TryGet(type,out var data);var board=new BoardSimulation(definition,scenario.rules,1,catalog);
                board.Spawn(++id,-1,1,type,1);var m=board.Minions.Single();var start=m.position;
                m.hp=1;int gold=board.Gold;board.Tick(.05f);
                Assert.That(m.position,Is.Not.EqualTo(start),type);Assert.That(board.Minions,Is.Empty,type);
                Assert.That(board.Gold,Is.EqualTo(gold+data.stats.killGold),type);
                board.Spawn(++id,-1,1,type,1);m=board.Minions.Single();m.cell=definition.Goal;m.next=-1;m.position=definition.Ground(definition.Goal);
                int lives=board.Lives;board.Tick(.05f);Assert.That(board.Lives,Is.EqualTo(lives-data.stats.leakDamage),type);
            }
        }
    }
}
