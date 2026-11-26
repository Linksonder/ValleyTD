using System;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public sealed partial class BoardSimulation
    {
        // All six sockets stay connected when terrain is raised. Existing creatures
        // reroute from their present cells; only waiting creatures move to the new inlet.
        public void SetPortalRoute(int incoming,int outgoing)
        {
            if(Definition.Portals.Length!=6||incoming<0||incoming>=6||outgoing<0||outgoing>=6||incoming==outgoing)
                throw new ArgumentException("Choose two different sockets on a six-portal board.");
            if(Definition.FixedPortalRoute&&(incoming!=3||outgoing!=1))throw new ArgumentException("This board has fixed entrance and exit portals.");
            int previousGoal=GoalCell;
            GoalCell=Definition.Portals[outgoing];
            var flow=Flow(-1);
            if((!Definition.FixedPortalRoute&&Definition.Portals.Any(p=>flow[p]<0))||flow[Definition.Portals[incoming]]<0||Minions.Any(m=>flow[m.cell]<0))
            {
                GoalCell=previousGoal;
                throw new InvalidOperationException("Portal rotation would disconnect the maze.");
            }
            IncomingPortal=incoming;OutgoingPortal=outgoing;
            SpawnCell=Definition.Portals[incoming];Distances=flow;
            foreach(var m in PendingCreatures)
            {
                m.cell=SpawnCell;m.next=-1;m.position=Definition.Ground(SpawnCell);
            }
            RebuildHordeRoute();RouteRevision++;
        }
    }
}
