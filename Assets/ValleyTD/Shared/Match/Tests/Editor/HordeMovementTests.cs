using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ValleyTD.Match.Tests
{
    public sealed class HordeMovementTests
    {
        private static BoardDefinition Map(int width,int height,bool bends=false)
        {
            var cells=Enumerable.Range(0,width).SelectMany(x=>Enumerable.Range(0,height).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=bends&&x!=0&&x!=width-1&&y!=height-1?2:1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
            return new BoardDefinition(cells,new Vector2Int(0,0),new Vector2Int(width-1,bends?0:height-1));
        }
        private static BoardSimulation Board(bool bends=false,float radius=.14f)=>new BoardSimulation(Map(14,7,bends),new MatchRules{startingLives=10000},1,new MonsterCatalog(new[]{new MonsterDefinition{stats=new MonsterStats{groundRadius=radius}}}));
        private static void Separated(BoardSimulation board)
        {
            for(int i=0;i<board.Minions.Count;i++)for(int j=i+1;j<board.Minions.Count;j++)
            {
                var a=board.Minions[i];var b=board.Minions[j];var delta=a.position-b.position;delta.y=0;
                Assert.That(delta.magnitude+.0001f,Is.GreaterThanOrEqualTo(a.groundRadius+b.groundRadius),$"Overlap {a.id}/{b.id}");
            }
        }
        [Test]
        public void ClearRoadPullsAnOffCentreUnitBackToTheMiddle()
        {
            var board=new BoardSimulation(Map(1,20),new MatchRules(),1);
            board.Spawn(1,-1);var unit=board.Minions[0];
            unit.position=board.Definition.Ground(unit.cell)+Vector3.right*.3f;
            unit.lane=.8f;
            for(int tick=0;tick<100;tick++)board.Tick(.05f);
            Assert.That(Mathf.Abs(unit.position.x),Is.LessThan(.08f));
        }
        [Test]
        public void EqualSpeedUnitsWithRoomStayInTheCentreQueue()
        {
            var board=new BoardSimulation(Map(1,20),new MatchRules(),1);
            board.Spawn(1,-1);board.Spawn(2,-1);
            var back=board.Minions[0];var front=board.Minions[1];
            back.position=board.Definition.Ground(0);back.cell=0;
            front.cell=1;front.position=board.Definition.Ground(1);
            for(int tick=0;tick<80;tick++){board.Tick(.05f);Separated(board);}
            Assert.That(Mathf.Abs(back.position.x),Is.LessThan(.08f));
            Assert.That(Mathf.Abs(front.position.x),Is.LessThan(.08f));
        }
        [Test]
        public void FasterUnitPassesASlowerLeaderWithoutOverlap()
        {
            var board=new BoardSimulation(Map(1,30),new MatchRules(),1);
            board.Spawn(1,-1);board.Spawn(2,-1);
            var slow=board.Minions[0];var fast=board.Minions[1];
            slow.cell=2;slow.position=board.Definition.Ground(2);slow.speed=.5f;
            fast.cell=1;fast.position=board.Definition.Ground(1);fast.speed=1.4f;
            for(int tick=0;tick<240;tick++){board.Tick(.05f);Separated(board);}
            Assert.That(fast.position.z,Is.GreaterThan(slow.position.z+.5f));
        }
        [Test]
        public void BurstQueuesWithoutOverlapAndPreservesSpawnTimeStats()
        {
            var board=Board();for(int id=1;id<=500;id++)board.Spawn(id,2,1,"orc",3);
            Assert.That(board.PendingSpawns,Is.GreaterThan(0));Assert.That(board.Minions.Count+board.PendingSpawns,Is.EqualTo(500));Separated(board);
            Assert.That(board.PendingCreatures.All(m=>m.spawnRound==3&&m.attacker==2&&m.maxHp==66),Is.True);
            Assert.That(board.Minions.Select(m=>m.position.z).Distinct().Count(),Is.GreaterThan(1));
        }
        [TestCase(.07f)]
        [TestCase(.1f)]
        [TestCase(.14f)]
        [TestCase(.18f)]
        public void FiveHundredDrainThroughBendsWithoutLossOrOverlap(float radius)
        {
            var board=Board(true,radius);int leaks=0;board.Observed+=e=>{if(e.kind=="leak")leaks++;};
            for(int id=1;id<=500;id++)board.Spawn(id,-1);
            for(int tick=0;tick<6000&&(board.Minions.Count>0||board.PendingSpawns>0);tick++)
            {
                board.Tick(.1f);if(tick%200==0)Separated(board);
            }
            TestContext.WriteLine($"leaks={leaks} active={board.Minions.Count} pending={board.PendingSpawns}; "+string.Join("; ",board.Minions.OrderBy(m=>board.Distances[m.cell]).Take(15).Select(m=>$"id{m.id} c{m.cell} n{m.next} d{board.Distances[m.cell]} p{m.position} lane{m.lane}")));
            Assert.That(leaks,Is.EqualTo(500));Assert.That(board.PendingSpawns,Is.Zero);Assert.That(board.Minions,Is.Empty);
            Assert.That(board.Lives,Is.EqualTo(9500));
        }
        [Test]
        public void MixedSizesAndSpeedsDrainThroughTheSameNarrowBends()
        {
            var small=new MonsterDefinition{id="small",stats=new MonsterStats{groundRadius=.1f,speed=1.4f}};
            var large=new MonsterDefinition{id="large",stats=new MonsterStats{groundRadius=.18f,speed=.65f}};
            var board=new BoardSimulation(Map(14,7,true),new MatchRules{startingLives=10000},1,new MonsterCatalog(new[]{small,large}));
            for(int id=1;id<=500;id++)board.Spawn(id,-1,1,id%3==0?"large":"small");
            for(int tick=0;tick<9000&&(board.Minions.Count>0||board.PendingSpawns>0);tick++){board.Tick(.1f);if(tick%300==0)Separated(board);}
            TestContext.WriteLine($"mixed active={board.Minions.Count} pending={board.PendingSpawns}; "+string.Join("; ",board.Minions.OrderBy(m=>board.Distances[m.cell]).Take(12).Select(m=>$"id{m.id} c{m.cell} n{m.next} d{board.Distances[m.cell]} p{m.position} r{m.groundRadius} lane{m.lane}")));
            Assert.That(board.Lives,Is.EqualTo(9500));Assert.That(board.PendingSpawns,Is.Zero);Assert.That(board.Minions,Is.Empty);
        }
        [Test]
        public void CrowdIsRepeatableAndRaisingCannotIntersectBodies()
        {
            var a=Board();var b=Board();for(int id=1;id<=80;id++){a.Spawn(id,-1);b.Spawn(id+1000,-1);}
            for(int tick=0;tick<200;tick++){a.Tick(.05f);b.Tick(.05f);}
            Assert.That(a.Minions.Select(m=>m.position),Is.EqualTo(b.Minions.Select(m=>m.position)));
            Assert.That(a.PendingSpawns,Is.EqualTo(b.PendingSpawns));Separated(a);
            foreach(var m in a.Minions)Assert.That(a.CanRaise(m.cell),Is.False);
        }
        [Test]
        public void FiveHundredActiveCreaturesUseLocalNeighbourQueries()
        {
            var board=new BoardSimulation(Map(40,20),new MatchRules{startingLives=10000},1);
            for(int i=0;i<500;i++)
            {
                int cell=board.Definition.Index(i/20,i%20);
                board.Minions.Add(new SimMinion{id=i+1,cell=cell,position=board.Definition.Ground(cell),groundRadius=.14f,lane=(i%7-3)/3f});
            }
            long checks=0;var watch=System.Diagnostics.Stopwatch.StartNew();
            for(int tick=0;tick<100;tick++){board.Tick(.05f);checks+=board.LastCrowdNeighbourChecks;}
            watch.Stop();TestContext.WriteLine($"500-active crowd: {watch.Elapsed.TotalMilliseconds/100:F3} ms/tick; {checks/100} neighbour checks/tick");
            Assert.That(checks/100,Is.LessThan(500*150));Separated(board);
        }
        [Test]
        public void RaisingAnAdjacentHexCannotClipACreaturesGroundCircle()
        {
            var board=Board();board.Spawn(1,-1);var m=board.Minions[0];
            m.cell=board.Definition.Index(2,2);m.next=-1;m.position=board.Definition.Ground(m.cell)+new Vector3(0,0,.8f);
            int adjacent=board.Definition.Index(2,3);
            Assert.That(board.CanRaise(adjacent),Is.False);
            m.position=board.Definition.Ground(m.cell);
            Assert.That(board.CanRaise(adjacent),Is.True);
        }
        [Test]
        public void FacingHasABoundedTurnRateAndDoesNotSpinWhileStationary()
        {
            var board=Board();for(int id=1;id<=50;id++)board.Spawn(id,-1);
            var headings=new System.Collections.Generic.Dictionary<int,float>();
            for(int tick=0;tick<200;tick++)
            {
                foreach(var m in board.Minions)headings[m.id]=m.yaw;
                board.Tick(.1f);
                foreach(var m in board.Minions)if(headings.TryGetValue(m.id,out float previous))
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(previous,m.yaw)),Is.LessThanOrEqualTo(16.001f));
            }
            var single=Board();single.Spawn(1,-1);single.Minions[0].speed=0;single.Minions[0].yaw=75;
            single.Tick(.1f);Assert.That(single.Minions[0].yaw,Is.EqualTo(75));
        }
        [Test]
        public void PackUsesASharedRouteInsteadOfFanningAcrossEqualRoutes()
        {
            var board=Board();for(int id=1;id<=12;id++)board.Spawn(id,-1);
            var exits=new System.Collections.Generic.Dictionary<int,int>();
            for(int tick=0;tick<200;tick++)
            {
                board.Tick(.05f);
                foreach(var m in board.Minions)if(m.next>=0)
                {
                    if(exits.TryGetValue(m.cell,out int exit))Assert.That(m.next,Is.EqualTo(exit));
                    else exits.Add(m.cell,m.next);
                }
            }
            Assert.That(exits.Count,Is.GreaterThan(2));Separated(board);
        }
        [Test]
        public void PreferredHexSequenceIsCachedUntilTerrainChanges()
        {
            var board=Board();var route=board.PreferredHordePath;
            Assert.That(route[0],Is.EqualTo(board.Definition.Spawn));Assert.That(route[route.Count-1],Is.EqualTo(board.Definition.Goal));
            for(int i=1;i<route.Count;i++)Assert.That(board.Definition.Neighbours[route[i-1]],Does.Contain(route[i]));
            board.Tick(.1f);Assert.That(ReferenceEquals(route,board.PreferredHordePath),Is.True);
            board.ClaimGift();Assert.That(board.OpenHexBox(),Is.True);
            Assert.That(board.ChooseHexPiece(board.HexBoxChoices.First(board.HasHexPiecePlacement)),Is.True);
            Assert.That(board.PlaceHexPiece(Enumerable.Range(0,board.Heights.Length).First(board.CanPlaceHexPiece)),Is.True);
            Assert.That(ReferenceEquals(route,board.PreferredHordePath),Is.False);
        }
        [TestCase(false)]
        [TestCase(true)]
        public void TwoOrcsDoNotBrakeEachOtherOnAnOpenStraight(bool crossingSidePreferences)
        {
            var catalog=new MonsterCatalog(new[]{new MonsterDefinition{stats=new MonsterStats{groundRadius=.1f}}});
            var single=new BoardSimulation(Map(1,20),new MatchRules(),1,catalog);single.Spawn(1,-1);
            single.Minions[0].position=single.Definition.Ground(single.Definition.Spawn);single.Minions[0].lane=0;
            var pair=new BoardSimulation(Map(1,20),new MatchRules(),1,catalog);pair.Spawn(1,-1);pair.Spawn(2,-1);
            pair.Minions[0].position=pair.Definition.Ground(pair.Definition.Spawn)+new Vector3(crossingSidePreferences?-.24f:0,0,0);
            pair.Minions[1].position=pair.Definition.Ground(pair.Definition.Spawn)+new Vector3(crossingSidePreferences?.24f:0,0,crossingSidePreferences?0:.35f);
            pair.Minions[0].lane=crossingSidePreferences?.9f:0;pair.Minions[1].lane=crossingSidePreferences?-.9f:0;
            for(int tick=0;tick<120;tick++){single.Tick(.05f);pair.Tick(.05f);Separated(pair);}
            float reference=single.Minions[0].position.z;
            TestContext.WriteLine($"Pair crossing={crossingSidePreferences}: solo={reference:F2}, pair={pair.Minions[0].position.z:F2}/{pair.Minions[1].position.z:F2}");
            Assert.That(pair.Minions[0].position.z,Is.GreaterThan(reference*.9f));
            Assert.That(pair.Minions[1].position.z,Is.GreaterThan(reference*.9f));
        }
        [Test]
        public void TwoOrcsPassTheMazeBendsAtNearlySoloPace()
        {
            var single=Board(true,.1f);single.Spawn(1,-1);
            single.Minions[0].position=single.Definition.Ground(single.Definition.Spawn);single.Minions[0].lane=0;
            var pair=Board(true,.1f);pair.Spawn(1,-1);pair.Spawn(2,-1);
            for(int i=0;i<2;i++)
            {
                pair.Minions[i].position=pair.Definition.Ground(pair.Definition.Spawn)+new Vector3(i==0?-.24f:.24f,0,0);
                pair.Minions[i].lane=i==0?.9f:-.9f;
            }
            int soloTicks=0,pairTicks=0;
            while(single.Minions.Count>0&&soloTicks<3000){single.Tick(.05f);soloTicks++;}
            while(pair.Minions.Count>0&&pairTicks<3000){pair.Tick(.05f);pairTicks++;Separated(pair);}
            TestContext.WriteLine($"Two-orc maze: solo={soloTicks*.05f:F2}s, pair={pairTicks*.05f:F2}s");
            Assert.That(pair.Minions,Is.Empty);Assert.That(pairTicks,Is.LessThanOrEqualTo(soloTicks*1.15f+10));
        }
    }
}
