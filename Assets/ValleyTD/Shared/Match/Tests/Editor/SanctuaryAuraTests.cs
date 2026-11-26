using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ValleyTD.Match.Tests
{
    public sealed class SanctuaryAuraTests
    {
        [Test]
        public void TowerBehaviorProvidesPlacementAndSupportRoles()
        {
            var behavior=ValleyTD.Towers.Behaviors.SanctuaryBehavior.Instance;
            var source=new Vector2Int(3,3);
            Assert.That(behavior.PreviewAt(source,source),Is.EqualTo(ValleyTD.Towers.Behaviors.HexPreviewRole.Placement));
            Assert.That(behavior.PreviewAt(source,new Vector2Int(3,4)),Is.EqualTo(ValleyTD.Towers.Behaviors.HexPreviewRole.Support));
            Assert.That(behavior.PreviewAt(source,new Vector2Int(3,5)),Is.EqualTo(ValleyTD.Towers.Behaviors.HexPreviewRole.None));
        }
        [Test]
        public void BlessingStarImportsAsASmallClosedFacetedModel()
        {
            var prefab=Resources.Load<GameObject>("Effects/BlessingStar");
            Assert.That(prefab,Is.Not.Null);
            var meshes=prefab.GetComponentsInChildren<MeshFilter>();
            Assert.That(meshes.Sum(m=>m.sharedMesh.triangles.Length/3),Is.EqualTo(32));
            // FBX may keep its centimetre conversion on the object transform.
            var vertices=meshes.SelectMany(m=>m.sharedMesh.vertices.Select(v=>m.transform.TransformPoint(v))).ToArray();
            var bounds=new Bounds(vertices[0],Vector3.zero);foreach(var v in vertices)bounds.Encapsulate(v);
            var dimensions=new[]{bounds.size.x,bounds.size.y,bounds.size.z}.OrderBy(v=>v).ToArray();
            Assert.That(dimensions[0],Is.EqualTo(.13f).Within(.002f));
            Assert.That(dimensions[1],Is.EqualTo(1).Within(.002f));Assert.That(dimensions[2],Is.EqualTo(1).Within(.002f));
            Assert.That(prefab.GetComponentsInChildren<Collider>(),Is.Empty);
        }
        static BoardSimulation Board(int column=3)
        {
            var cells=Enumerable.Range(0,9).SelectMany(x=>Enumerable.Range(0,8).Select(y=>new BoardDefinition.Cell{
                x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
            var b=new BoardSimulation(new BoardDefinition(cells,new Vector2Int(0,0),new Vector2Int(8,7)),new MatchRules(),1);
            Place(b,b.Definition.Index(column,3),TowerKind.SanctuaryOfGrace);
            return b;
        }
        static void Place(BoardSimulation b,int cell,TowerKind kind)
        {b.Towers[cell]=true;b.TowerKinds[cell]=kind;b.Heights[cell]=2;}

        [TestCase(2)][TestCase(3)]
        public void AuraCoversExactlySixTouchingHexesAcrossFactionsAndHeights(int column)
        {
            var b=Board(column);int source=b.Definition.Index(column,3);
            var kinds=new[]{TowerKind.JusticarWatchtower,TowerKind.Wildfang,TowerKind.Runekeeper,TowerKind.Sporeborn,TowerKind.FangBallista,TowerKind.SporeMortar};
            int k=0;
            foreach(int cell in b.Definition.Neighbours[source]){Place(b,cell,kinds[k++]);b.Heights[cell]=k+1;}
            int far=b.Definition.Index(column,5);Place(b,far,TowerKind.Wildfang);
            Assert.That(b.Definition.Neighbours[source].Length,Is.EqualTo(6));
            for(int cell=0;cell<b.Towers.Length;cell++)
            {
                bool adjacent=b.Definition.Neighbours[source].Contains(cell);
                var p=b.Definition.Cells[cell];
                Assert.That(BoardDefinition.AreNeighbours(new Vector2Int(column,3),new Vector2Int(p.x,p.y)),Is.EqualTo(adjacent));
                Assert.That(b.InfluenceSpeedBonus(cell),Is.EqualTo(adjacent?.2f:0));
            }
        }

        [Test]
        public void OverlapDoesNotStackAndRemovalRestoresOriginalInterval()
        {
            var b=Board();int source=b.Definition.Index(3,3),target=b.Definition.Index(3,4),second=b.Definition.Index(4,4);
            Place(b,target,TowerKind.JusticarWatchtower);Place(b,second,TowerKind.SanctuaryOfGrace);
            b.TowerSpeedBonus[target]=.3f;
            Assert.That(b.AttackInterval(target),Is.EqualTo(1/1.5f).Within(.0001f));
            b.Towers[source]=false;
            Assert.That(b.AttackInterval(target),Is.EqualTo(1/1.5f).Within(.0001f));
            b.Towers[second]=false;
            Assert.That(b.AttackInterval(target),Is.EqualTo(1/1.3f).Within(.0001f));
            Assert.That(b.TowerSpeedBonus[target],Is.EqualTo(.3f));
            Assert.That(b.InfluenceDamageBonus(target),Is.Zero);
        }

        [Test]
        public void SanctuaryDoesNotBuffSupportTowersOrGrantOldDamageBlessings()
        {
            var b=Board();int target=b.Definition.Index(3,4);Place(b,target,TowerKind.SanctuaryOfGrace);
            Assert.That(b.InfluenceSpeedBonus(target),Is.Zero);
            Place(b,target,TowerKind.Wildfang);b.Tick(.1f);
            Assert.That(b.Blessings,Is.All.Zero);Assert.That(b.Shots,Is.Empty);
        }

        [TestCase(.01f,500,5,6)]
        [TestCase(.1f,600,60,72)]
        public void AuraActuallyIncreasesAttacksInCombat(float dt,int ticks,int baseline,int blessed)
        {
            int[] shots=new int[2];
            for(int variant=0;variant<2;variant++)
            {
                var b=Board();int source=b.Definition.Index(3,3),target=b.Definition.Index(3,4);
                b.Towers[source]=variant==1;Place(b,target,TowerKind.JusticarWatchtower);
                b.Spawn(1,-1);var enemy=b.Minions.Last();enemy.position=b.Definition.Cells[target].position+Vector3.right*.7f;
                enemy.speed=.00001f;enemy.hp=enemy.maxHp=100000;
                int count=0;b.TowerAttacked+=cell=>{if(cell==target)count++;};
                for(int i=0;i<ticks;i++)b.Tick(dt);
                shots[variant]=count;
                Assert.That(enemy.hp,Is.EqualTo(100000-count*(variant==1?24:20)));
            }
            Assert.That(shots[0],Is.EqualTo(baseline));Assert.That(shots[1],Is.EqualTo(blessed));
        }
    }
}
