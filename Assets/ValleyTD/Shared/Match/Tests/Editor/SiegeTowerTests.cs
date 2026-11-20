using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace ValleyTD.Match.Tests
{
    public sealed class SiegeTowerTests
    {
        private static BoardSimulation Create(TowerKind kind)
        {
            var cells=Enumerable.Range(0,10).SelectMany(x=>Enumerable.Range(0,5).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
            var map=new BoardDefinition(cells,new Vector2Int(0,0),new Vector2Int(9,4));
            int index=map.Index(2,2);map.Cells[index].tower=true;map.Cells[index].towerKind=kind;map.Cells[index].height=2;
            return new BoardSimulation(map,new MatchRules{openingFreeRaises=0},1);
        }
        private static Vector3 Origin(BoardSimulation board)=>board.Definition.Cells[Array.FindIndex(board.Towers,t=>t)].position;
        private static SimMinion Add(BoardSimulation board,int id,Vector3 offset,int hp=50)
        {
            board.Spawn(id,-1);var m=board.Minions.Last();m.position=Origin(board)+offset;m.speed=.00001f;m.hp=m.maxHp=hp;return m;
        }
        [Test]
        public void CannonHitsTheCircleAndRewardsEachKillOnlyOnce()
        {
            var board=Create(TowerKind.Cannon);
            var a=Add(board,1,new Vector3(1,0,0),20);var b=Add(board,2,new Vector3(1.8f,0,.3f),20);
            var outside=Add(board,3,new Vector3(1,0,1.4f));int gold=board.Gold,kills=0;board.Observed+=e=>{if(e.kind=="kill")kills++;};
            int source=Array.FindIndex(board.Towers,t=>t),creditedDamage=0,creditedKills=0;
            board.TowerDamageApplied+=(cell,damage,killed)=>
            {
                Assert.That(cell,Is.EqualTo(source));
                creditedDamage+=damage;
                if(killed)creditedKills++;
            };
            board.Tick(.01f);
            Assert.That(a.hp,Is.EqualTo(20));Assert.That(b.hp,Is.EqualTo(20));
            Assert.That(creditedDamage,Is.Zero);
            Assert.That(board.Shots.Single().kind,Is.EqualTo(TowerKind.Cannon));
            board.Tick(board.Shots.Single().duration+.01f);
            Assert.That(a.hp,Is.Zero);Assert.That(b.hp,Is.Zero);Assert.That(outside.hp,Is.EqualTo(50));
            Assert.That(board.Gold,Is.EqualTo(gold+2));Assert.That(kills,Is.EqualTo(2));
            Assert.That(board.Shots.Single().kind,Is.EqualTo(TowerKind.Cannon));
            board.Tick(.1f);Assert.That(board.Gold,Is.EqualTo(gold+2));Assert.That(outside.hp,Is.EqualTo(50));
            Assert.That(creditedDamage,Is.EqualTo(40));Assert.That(creditedKills,Is.EqualTo(2));
        }
        [TestCase(TowerKind.Ballista,32)]
        [TestCase(TowerKind.FangBallista,28)]
        public void BallistaHitsEachCreatureWhenTheBoltReachesIt(TowerKind kind,int damage)
        {
            var board=Create(kind);
            var near=Add(board,1,new Vector3(1,0,0));var far=Add(board,2,new Vector3(4.5f,0,.1f));
            var side=Add(board,3,new Vector3(2,0,.5f));var behind=Add(board,4,new Vector3(-2,0,0));var beyond=Add(board,5,new Vector3(5.4f,0,0));
            board.Tick(.01f);
            Assert.That(near.hp,Is.EqualTo(50));Assert.That(far.hp,Is.EqualTo(50));
            var shot=board.Shots.Single();
            Assert.That(shot.kind,Is.EqualTo(kind));
            board.Tick(shot.duration*.45f);
            Assert.That(near.hp,Is.EqualTo(50-damage));Assert.That(far.hp,Is.EqualTo(50));
            board.Tick(shot.duration*.60f);
            Assert.That(near.hp,Is.EqualTo(50-damage));Assert.That(far.hp,Is.EqualTo(50-damage));
            Assert.That(new[]{side.hp,behind.hp,beyond.hp},Is.All.EqualTo(50));
        }
        [TestCase(TowerKind.Cannon)]
        [TestCase(TowerKind.Ballista)]
        [TestCase(TowerKind.SporeMortar)]
        public void UnitsCanLeaveAnAreaShotBeforeItArrives(TowerKind kind)
        {
            var board=Create(kind);
            var runner=Add(board,1,new Vector3(3,0,0));
            board.Tick(.01f);
            var shot=board.Shots.Single();
            runner.position+=Vector3.forward*2f;
            board.Tick(shot.duration+.01f);
            Assert.That(runner.hp,Is.EqualTo(50));
        }
        [Test]
        public void SmallSporeTracksTheUnitBeforeSplashing()
        {
            var board=Create(TowerKind.Sporeborn);
            var runner=Add(board,1,new Vector3(2,0,0));
            board.Tick(.01f);
            var shot=board.Shots.Single();
            Assert.That(shot.targetId,Is.EqualTo(runner.id));
            runner.position+=Vector3.forward*2f;
            board.Tick(shot.duration+.01f);
            Assert.That(runner.hp,Is.LessThan(50));
        }
        [TestCase(OfferKind.CannonTower,TowerKind.Cannon)]
        [TestCase(OfferKind.BallistaTower,TowerKind.Ballista)]
        public void LegacySiegeAssetsRemainButCannotBePurchased(OfferKind offer,TowerKind kind)
        {
            var board=Create(TowerKind.Paladin);int cell=board.Definition.Index(3,2);board.Heights[cell]=2;
            board.Offers[0]=offer;board.Sold[0]=false;int gold=board.Gold;Assert.That(board.Buy(0,cell),Is.False);
            Assert.That(board.Gold,Is.EqualTo(gold));Assert.That(board.Towers[cell],Is.False);
            Assert.That(TowerStats.Interval(kind),Is.GreaterThan(TowerStats.Interval(TowerKind.Paladin)));
            var prefab=Resources.Load<GameObject>("Towers/"+kind+"Tower");Assert.That(prefab,Is.Not.Null);
            Assert.That(new SerializedObject(prefab.GetComponent("TowerIdentity")).FindProperty("kind").intValue,Is.EqualTo((int)kind));Assert.That(prefab.GetComponent("TowerWeaponView"),Is.Not.Null);
            Assert.That(prefab.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterial!=null),Is.True);
        }
    }
}
