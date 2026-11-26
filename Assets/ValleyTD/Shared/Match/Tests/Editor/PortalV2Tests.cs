using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace ValleyTD.Match.Tests
{
    public sealed class PortalV2Tests
    {
        private static BoardDefinition Map()
        {
            var cells=Enumerable.Range(0,7).SelectMany(x=>Enumerable.Range(0,7).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
            var sockets=new[]{new Vector2Int(0,3),new Vector2Int(1,6),new Vector2Int(5,6),new Vector2Int(6,3),new Vector2Int(5,0),new Vector2Int(1,0)};
            return new BoardDefinition(cells,sockets[0],sockets[3],sockets);
        }
        private static MatchRules Rules()=>new MatchRules{buildSeconds=.2f,rotationSeconds=.2f,combatSeconds=.4f,restSeconds=.2f,startingLives=10000,waveInterval=100,botThinkSeconds=100};
        [Test] public void AllThirtyDirectedSocketPairsHaveRoutes()
        {
            var board=new BoardSimulation(Map(),Rules(),123);
            for(int i=0;i<6;i++)for(int j=0;j<6;j++)if(i!=j)
            {
                board.SetPortalRoute(i,j);
                Assert.That(board.SpawnCell,Is.EqualTo(board.Definition.Portals[i]));
                Assert.That(board.PreferredHordePath.Last(),Is.EqualTo(board.Definition.Portals[j]));
                Assert.That(board.Definition.Portals.All(p=>board.Distances[p]>=0));
            }
        }
        [Test] public void MazeCannotSealDormantSocket()
        {
            var board=new BoardSimulation(Map(),Rules(),123);board.SetPortalRoute(0,3);
            int dormant=board.Definition.Portals[1];
            Assert.That(board.CanRaise(dormant),Is.False);
            var adjacent=board.Definition.Neighbours[dormant];
            foreach(int cell in adjacent.Take(adjacent.Length-1))board.Heights[cell]=2;
            Assert.That(board.CanRaise(adjacent.Last()),Is.False);
        }
        [Test] public void RotationIsPerBoardAndDoesNotMutateSharedDefinition()
        {
            var map=Map();var game=new MatchEngine(map,new[]{false,false,false,false,false,false},Rules());
            Assert.That(game.Boards.Select(b=>b.SpawnCell).Distinct().Count(),Is.EqualTo(6));
            var before=game.Boards.Select(b=>b.SpawnCell).ToArray();
            game.Tick(.21f);
            Assert.That(game.Clock.Phase,Is.EqualTo(RoundPhase.PortalRotation));
            Assert.That(game.Boards.Select(b=>b.SpawnCell),Is.Not.EqualTo(before));
            Assert.That(map.Spawn,Is.EqualTo(map.Portals[0]));
            Assert.That(map.Goal,Is.EqualTo(map.Portals[3]));
            var summary=game.Summary("portal-v2-test");Assert.That(summary.IsValid(6),Is.True);
            foreach(var b in game.Boards)
            {
                Assert.That(summary.players[b.BoardId].incomingPortal,Is.EqualTo(b.IncomingPortal));
                Assert.That(summary.players[b.BoardId].outgoingPortal,Is.EqualTo(b.OutgoingPortal));
            }
        }
        [Test] public void ExistingCreaturesSurviveRotationAndNewCreaturesUseNewInlet()
        {
            var board=new BoardSimulation(Map(),Rules(),123);board.SetPortalRoute(0,3);
            board.Spawn(1,-1,1);board.Tick(.1f);
            var existing=board.Minions.First();var position=existing.position;
            board.SetPortalRoute(2,5);
            Assert.That(existing.position,Is.EqualTo(position));
            Assert.That(existing.next,Is.EqualTo(-1));
            board.Spawn(2,-1,1);
            var added=board.Minions.Concat(board.PendingCreatures).First(m=>m.id==2);
            Assert.That(added.cell,Is.EqualTo(board.Definition.Portals[2]));
            for(int i=0;i<100;i++)board.Tick(.1f);
            Assert.That(board.Lives,Is.GreaterThan(0));
        }
        [Test] public void LegacyBoardKeepsItsOriginalEndpoints()
        {
            var source=Map();var map=new BoardDefinition(source.Cells,new Vector2Int(0,0),new Vector2Int(6,6));
            var game=new MatchEngine(map,new[]{false,false},Rules());
            for(int i=0;i<30;i++)game.Tick(.1f);
            foreach(var board in game.Boards){Assert.That(board.SpawnCell,Is.EqualTo(map.Spawn));Assert.That(board.GoalCell,Is.EqualTo(map.Goal));Assert.That(board.IncomingPortal,Is.EqualTo(-1));}
        }
        [Test] public void RingSeatsAndPortalsAlignAcrossTwelveRotations()
        {
            var game=new MatchEngine(Map(),new bool[6],Rules());
            for(int round=0;round<12;round++)
            {
                var seats=game.Boards.Select(b=>PortalRingLayout.SlotFromOutgoing(b.OutgoingPortal)).ToArray();
                Assert.That(seats.Distinct().Count(),Is.EqualTo(6));
                for(int player=0;player<6;player++)
                {
                    int seat=seats[player],next=seats[game.Targets[player]];
                    Assert.That(next,Is.EqualTo((seat+1)%6));
                    Vector3 direction=(PortalRingLayout.Offset(next)-PortalRingLayout.Offset(seat)).normalized;
                    float angle=game.Boards[player].OutgoingPortal*Mathf.PI/3;
                    Assert.That(Vector3.Dot(direction,new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))),Is.GreaterThan(.999f));
                    Assert.That(game.Boards[game.Targets[player]].IncomingPortal,Is.EqualTo((game.Boards[player].OutgoingPortal+3)%6));
                    Assert.That(PortalRingLayout.Offset(seat).magnitude,Is.EqualTo(28).Within(.001f));
                }
                int previous=game.Clock.Round;
                while(game.Clock.Round==previous)game.Tick(.1f);
            }
        }
        [Test] public void FixedPortalBoardsKeepTheirMazeAcrossMatchupChanges()
        {
            var source=Map();var coordinates=source.Portals.Select(i=>new Vector2Int(source.Cells[i].x,source.Cells[i].y)).ToArray();
            var definition=new BoardDefinition(source.Cells,coordinates[3],coordinates[1],coordinates,true);
            var game=new MatchEngine(definition,new bool[6],Rules());
            int[] revisions=game.Boards.Select(b=>b.RouteRevision).ToArray();
            var first=(int[])game.Targets.Clone();
            for(int tick=0;tick<80;tick++)game.Tick(.1f);
            Assert.That(game.Targets,Is.Not.EqualTo(first));
            for(int player=0;player<6;player++)
            {
                var board=game.Boards[player];Assert.That(board.IncomingPortal,Is.EqualTo(3));Assert.That(board.OutgoingPortal,Is.EqualTo(1));
                Assert.That(board.SpawnCell,Is.EqualTo(definition.Portals[3]));Assert.That(board.GoalCell,Is.EqualTo(definition.Portals[1]));
                Assert.That(board.RouteRevision,Is.EqualTo(revisions[player]));
                Assert.That(board.CanRaise(definition.Portals[0]),Is.True,"Unused sockets no longer reserve terrain");
            }
            Assert.Throws<ArgumentException>(()=>game.Boards[0].SetPortalRoute(4,2));
        }
        [Test] public void InvalidSocketPairDoesNotChangeRoute()
        {
            var board=new BoardSimulation(Map(),Rules(),123);board.SetPortalRoute(0,3);
            Assert.Throws<ArgumentException>(()=>board.SetPortalRoute(1,1));
            Assert.That(board.IncomingPortal,Is.EqualTo(0));Assert.That(board.OutgoingPortal,Is.EqualTo(3));
        }
    }
}
