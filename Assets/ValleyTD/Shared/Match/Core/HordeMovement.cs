using System;
using System.Collections.Generic;
using UnityEngine;

namespace ValleyTD.Match
{
    public sealed partial class BoardSimulation
    {
        private const float CrowdBucketSize=.65f,Gap=.004f;
        private readonly Dictionary<Vector2Int,List<SimMinion>> crowdGrid=new Dictionary<Vector2Int,List<SimMinion>>();
        private readonly Dictionary<int,Vector2Int> crowdKeys=new Dictionary<int,Vector2Int>();
        private readonly Stack<List<SimMinion>> crowdBuckets=new Stack<List<SimMinion>>();
        private readonly Queue<SimMinion> priorityToEnter=new Queue<SimMinion>();
        private readonly Queue<SimMinion> waitingToEnter=new Queue<SimMinion>();
        private readonly Dictionary<(int wave,int attacker,int pack),(float remaining,int count)> packProgress=new Dictionary<(int,int,int),(float,int)>();
        private readonly List<SimMinion> movementOrder=new List<SimMinion>();
        private int PackSize=>rules.waves.enabled&&rules.waves.useProgression?rules.waves.progressionPackSize:12;
        private int[] hordeNext;
        private IReadOnlyList<int> hordePath;
        public IReadOnlyList<int> PreferredHordePath=>hordePath;
        private void RebuildHordeRoute()
        {
            hordeNext=new int[Definition.Cells.Length];
            for(int cell=0;cell<hordeNext.Length;cell++)
            {
                int best=-1;uint preference=uint.MaxValue;
                foreach(int n in Definition.Neighbours[cell])
                {
                    if(Distances[n]<0||Distances[n]>=Distances[cell])continue;
                    uint pick=CrowdHash(n);
                    if(best<0||Distances[n]<Distances[best]||(Distances[n]==Distances[best]&&pick<preference)){best=n;preference=pick;}
                }
                hordeNext[cell]=best;
            }
            var route=new List<int>();int current=Definition.Spawn;
            while(current>=0){route.Add(current);if(current==Definition.Goal)break;current=hordeNext[current];}
            hordePath=route.AsReadOnly();
            // In-flight waypoints must not keep pointing through freshly raised terrain.
            foreach(var m in Minions)m.next=-1;
        }
        public int PendingSpawns=>waitingToEnter.Count+priorityToEnter.Count;
        public IEnumerable<SimMinion> PendingCreatures { get { foreach(var m in priorityToEnter)yield return m;foreach(var m in waitingToEnter)yield return m; } }
        public long LastCrowdNeighbourChecks { get; private set; }
        private static readonly Vector2[] CircleSamples=CreateCircleSamples();
        private static Vector2[] CreateCircleSamples(){var result=new Vector2[12];for(int i=0;i<result.Length;i++){float angle=i*Mathf.PI*2/result.Length;result[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));}return result;}
        private static uint CrowdHash(int ordinal){uint n=unchecked((uint)ordinal+0x9e3779b9u);n^=n>>16;n*=0x7feb352du;n^=n>>15;n*=0x846ca68bu;return n^(n>>16);}
        private static Vector2Int CrowdKey(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/CrowdBucketSize),Mathf.FloorToInt(p.z/CrowdBucketSize));
        private void IndexCrowd(SimMinion m)
        {
            var key=CrowdKey(m.position);
            if(crowdKeys.TryGetValue(m.id,out var old)){if(old==key)return;UnindexCrowd(m);}
            if(!crowdGrid.TryGetValue(key,out var bucket)){bucket=crowdBuckets.Count>0?crowdBuckets.Pop():new List<SimMinion>(12);crowdGrid.Add(key,bucket);}
            bucket.Add(m);crowdKeys[m.id]=key;
        }
        private void UnindexCrowd(SimMinion m)
        {
            if(!crowdKeys.TryGetValue(m.id,out var key))return;
            var bucket=crowdGrid[key];bucket.Remove(m);crowdKeys.Remove(m.id);
            if(bucket.Count==0){crowdGrid.Remove(key);crowdBuckets.Push(bucket);}
        }
        private bool HasCrowdSpace(SimMinion m,Vector3 position)
        {
            var key=CrowdKey(position);
            for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)if(crowdGrid.TryGetValue(key+new Vector2Int(x,y),out var bucket))
                foreach(var other in bucket)
                {
                    if(other==m||other.hp<=0)continue;LastCrowdNeighbourChecks++;
                    float radius=m.groundRadius+other.groundRadius+Gap;
                    if(FlatDistanceSquared(position,other.position)<radius*radius)return false;
                }
            return true;
        }
        private Vector3 SlideAroundNeighbours(SimMinion m,Vector3 step)
        {
            var key=CrowdKey(m.position);
            // Project the desired step onto nearby contact tangents. This finds narrow escape
            // directions between mixed-size bodies that a fixed set of steering angles misses.
            for(int pass=0;pass<6;pass++)
            {
                bool adjusted=false;
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)if(crowdGrid.TryGetValue(key+new Vector2Int(x,y),out var bucket))
                    foreach(var other in bucket)
                    {
                        if(other==m||other.hp<=0)continue;LastCrowdNeighbourChecks++;
                        var normal=m.position-other.position;normal.y=0;float distance=normal.magnitude;
                        if(distance<.000001f)continue;
                        float gap=Mathf.Max(0,distance-m.groundRadius-other.groundRadius-Gap);normal/=distance;
                        float closing=Vector3.Dot(step,normal)+gap;
                        if(closing<-.000001f){step-=normal*closing;adjusted=true;}
                    }
                if(!adjusted)break;
            }
            return step;
        }
        private void AdmitHorde()
        {
            while(PendingSpawns>0)
            {
                var queue=priorityToEnter.Count>0?priorityToEnter:waitingToEnter;
                var m=queue.Peek();bool placed=false;
                int outgoing=ChooseNext(m);var forward=outgoing>=0?Definition.Ground(outgoing)-Definition.Ground(Definition.Spawn):Vector3.forward;forward.y=0;forward.Normalize();
                var sideways=new Vector3(-forward.z,0,forward.x);
                int start=(int)(CrowdHash(m.crowdOrder)%49);
                for(int i=0;i<49;i++)
                {
                    int slot=(start+i)%49;
                    float spacing=2*m.groundRadius+.008f;
                    var position=Definition.Ground(Definition.Spawn)+new Vector3((slot%7-3)*spacing,0,(slot/7-3)*spacing);
                    float lateral=Vector3.Dot(position-Definition.Ground(Definition.Spawn),sideways);
                    if(Mathf.Abs(lateral)>.64f-m.groundRadius)continue;
                    if(!InsideHex(position,Definition.Spawn,m.groundRadius)||!HasCrowdSpace(m,position))continue;
                    m.lane=Mathf.Clamp(lateral/(.64f-m.groundRadius),-1,1);m.position=position;m.yaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;queue.Dequeue();Minions.Add(m);IndexCrowd(m);placed=true;
                    Emit("spawn",m.attacker<0?"computer":"player",0,m);break;
                }
                if(!placed)return; // Preserve FIFO and all spawn-time stats/provenance until room opens.
            }
        }
        private bool InsideHex(Vector3 point,int cell,float radius=0)
        {
            var center=Definition.Cells[cell].position;float x=Mathf.Abs(point.x-center.x),z=Mathf.Abs(point.z-center.z);
            return z<=.8660254f-radius+.00001f&&1.7320508f*x+z<=1.7320508f-2*radius+.00001f;
        }
        private bool TouchesHex(Vector3 point,int cell,float radius)=>InsideHex(point,cell,-radius);
        private bool OnLocalGround(Vector3 point,int cell)
        {
            if(Distances[cell]>=0&&Walkable(cell,-1)&&InsideHex(point,cell))return true;
            foreach(int n in Definition.Neighbours[cell])if(Distances[n]>=0&&Walkable(n,-1)&&InsideHex(point,n))return true;
            return false;
        }
        private bool HasGroundSpace(Vector3 point,SimMinion m)
        {
            if(m.next>=0)
            {
                var heading=Definition.Ground(m.next)-Definition.Ground(m.cell);heading.y=0;heading.Normalize();
                var side=new Vector3(-heading.z,0,heading.x);var center=Definition.Ground(m.cell);
                float lateral=Mathf.Abs(Vector3.Dot(point-center,side));
                float previous=Mathf.Abs(Vector3.Dot(m.position-center,side));
                // Reserve the width of the upcoming edge before reaching it. Otherwise fast
                // small bodies overtake around a slow large body, then wedge it at the exit.
                if(lateral>.64f-m.groundRadius&&lateral>=previous-.000001f)return false;
            }
            if(InsideHex(point,m.cell,m.groundRadius))return true;
            if(!OnLocalGround(point,m.cell))return false;
            foreach(var offset in CircleSamples)
                if(!OnLocalGround(point+new Vector3(offset.x*m.groundRadius,0,offset.y*m.groundRadius),m.cell))return false;
            return true;
        }
        private int ChooseNext(SimMinion m)
        {
            int best=hordeNext[m.cell];
            if(best<0||m.blockedSeconds<2f)return best;
            int pressure=CellPressure(best);
            if(pressure<8)return best;
            foreach(int n in Definition.Neighbours[m.cell])
            {
                if(n==hordeNext[m.cell]||Distances[n]<0||Distances[n]>=Distances[m.cell])continue;
                int load=CellPressure(n);
                if(load+4<pressure){best=n;pressure=load;}
            }
            return best;
        }
        private int CellPressure(int cell)
        {
            int count=0;var center=Definition.Ground(cell);var key=CrowdKey(center);
            for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)if(crowdGrid.TryGetValue(key+new Vector2Int(x,y),out var bucket))
                foreach(var m in bucket)if(m.hp>0&&InsideHex(m.position,cell))count++;
            return count;
        }
        private Vector3 FlockBias(SimMinion m)
        {
            int next=m.next>=0?m.next:hordeNext[m.cell];if(next<0)return Vector3.zero;
            var forward=Definition.Ground(next)-Definition.Ground(m.cell);forward.y=0;forward.Normalize();
            var key=CrowdKey(m.position);Vector3 alignment=Vector3.zero,center=Vector3.zero;int aligned=0,neighbours=0;
            for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)if(crowdGrid.TryGetValue(key+new Vector2Int(x,y),out var bucket))
                foreach(var other in bucket)
                {
                    if(other==m||other.hp<=0)continue;LastCrowdNeighbourChecks++;
                    if(other.spawnRound!=m.spawnRound||other.attacker!=m.attacker||other.crowdOrder/PackSize!=m.crowdOrder/PackSize||FlatDistanceSquared(other.position,m.position)>1f)continue;
                    center+=other.position;neighbours++;
                    var velocity=other.facingVelocity;velocity.y=0;
                    if(velocity.sqrMagnitude>.01f&&Vector3.Dot(velocity.normalized,forward)>.5f){alignment+=velocity.normalized;aligned++;}
                }
            var bias=aligned>0?(alignment/aligned-forward)*.25f:Vector3.zero;
            if(neighbours>=3)
            {
                // Gentle lateral cohesion; never pull backwards through a maze corner.
                var offset=center/neighbours-m.position;offset.y=0;offset-=forward*Vector3.Dot(offset,forward);
                bias+=Vector3.ClampMagnitude(offset,.4f)*.15f;
            }
            return Vector3.ClampMagnitude(bias,.3f);
        }
        private void MoveHorde(float dt)
        {
            LastCrowdNeighbourChecks=0;
            // One linear rebuild also supports scenario editors moving units between ticks.
            foreach(var bucket in crowdGrid.Values){bucket.Clear();crowdBuckets.Push(bucket);}crowdGrid.Clear();crowdKeys.Clear();
            foreach(var m in Minions)if(m.hp>0)IndexCrowd(m);
            packProgress.Clear();
            movementOrder.Clear();
            foreach(var m in Minions)if(m.hp>0)
            {
                m.routeRemaining=RemainingRoute(m);m.flockBias=FlockBias(m);movementOrder.Add(m);
                var key=(m.spawnRound,m.attacker,m.crowdOrder/PackSize);
                packProgress.TryGetValue(key,out var pack);pack.remaining+=m.routeRemaining;pack.count++;packProgress[key]=pack;
            }
            // Front bodies free their space before trailers move. Spawn order otherwise
            // imposes artificial braking when a newer creature happens to be in front.
            movementOrder.Sort((a,b)=>{int progress=a.routeRemaining.CompareTo(b.routeRemaining);return progress!=0?progress:a.crowdOrder.CompareTo(b.crowdOrder);});
            foreach(var m in movementOrder)
            {
                if(m.hp<=0)continue;
                var tickStart=m.position;
                float progressStart=RemainingRoute(m);m.rerouteCooldown=Mathf.Max(0,m.rerouteCooldown-dt);
                if(m.blockedSeconds>=2f&&m.rerouteCooldown<=0){m.next=ChooseNext(m);m.blockedSeconds=0;m.rerouteCooldown=2f;}
                var pack=packProgress[(m.spawnRound,m.attacker,m.crowdOrder/PackSize)];
                float lead=pack.remaining/pack.count-RemainingRoute(m);
                // Keep native speeds as the upper bound; gently wait for packmates when ahead.
                float pace=Minions.Count+PendingSpawns>36?1f:pack.count>=4?Mathf.Clamp(1-(lead-1f)/2f,.2f,1f):1f;
                float remaining=m.MovementSpeed*dt*pace;int steps=0;
                while(remaining>0&&steps++<64)
                {
                    if(m.cell==Definition.Goal)
                    {
                        int before=Lives;Lives=Mathf.Max(0,Lives-m.leakDamage);m.hp=0;UnindexCrowd(m);
                        Emit("leak",m.attacker<0?"computer":"player",0,m,1,before-Lives);break;
                    }
                    if(m.next<0)m.next=ChooseNext(m);
                    if(m.next<0)break;
                    var center=Definition.Ground(m.next);var heading=center-Definition.Ground(m.cell);heading.y=0;heading.Normalize();
                    // Aim through the shared edge first, keeping turns inside the convex current hex.
                    var side=new Vector3(-heading.z,0,heading.x);
                    float span=.64f-m.groundRadius;
                    float lateral=Vector3.Dot(m.position-Definition.Ground(m.cell),side);
                    float offset=Mathf.Clamp(Mathf.Lerp(lateral,m.lane*span,pack.count>=4?.08f:0f),-span,span);
                    var target=Vector3.Lerp(Definition.Ground(m.cell),center,.55f)+side*offset;
                    var delta=target-m.position;delta.y=0;
                    if(delta.sqrMagnitude<.0036f){m.cell=m.next;m.next=-1;continue;}
                    float travel=Mathf.Min(remaining,Mathf.Min(m.groundRadius*.7f,delta.magnitude));
                    var direction=(delta.normalized+m.flockBias).normalized;bool moved=false;
                    // Prefer progress. A deterministic side preference lets packed units slide past each other.
                    for(int attempt=0;attempt<36;attempt++)
                    {
                        int steering=attempt%9;float stride=travel*Mathf.Pow(.5f,attempt/9);
                        float angle=steering==0?0:((steering+1)/2)*22.5f*(steering%2==1?1:-1)*(m.lane<0?-1:1);
                        float radians=angle*Mathf.Deg2Rad;var steer=new Vector3(direction.x*Mathf.Cos(radians)-direction.z*Mathf.Sin(radians),0,direction.x*Mathf.Sin(radians)+direction.z*Mathf.Cos(radians));
                        var displacement=steering==0?SlideAroundNeighbours(m,steer*stride):steer*stride;
                        if(displacement.sqrMagnitude<.00000001f)continue;
                        var destination=m.position+displacement;
                        if(!HasGroundSpace(destination,m)||!HasCrowdSpace(m,destination))continue;
                        m.position=destination;IndexCrowd(m);
                        // Crossing into a downstream hex is progress; never require every body
                        // to squeeze through an individually assigned waypoint near its centre.
                        if(InsideHex(destination,m.next)){m.cell=m.next;m.next=-1;}
                        remaining-=stride;moved=true;break;
                    }
                    if(!moved)break;
                }
                // Face the smoothed net travel, not each tiny collision-avoidance substep.
                var movement=m.position-tickStart;movement.y=0;
                if(dt>0&&movement.magnitude>Mathf.Max(.003f,m.MovementSpeed*dt*.12f))
                {
                    m.facingVelocity=Vector3.Lerp(m.facingVelocity,movement/dt,1-Mathf.Exp(-7f*dt));
                    if(m.facingVelocity.sqrMagnitude>.0001f)m.yaw=Mathf.MoveTowardsAngle(m.yaw,Mathf.Atan2(m.facingVelocity.x,m.facingVelocity.z)*Mathf.Rad2Deg,160f*dt);
                }
                else m.facingVelocity*=Mathf.Exp(-7f*dt);
                if(m.hp>0)
                {
                    if(progressStart-RemainingRoute(m)<m.MovementSpeed*dt*.1f)m.blockedSeconds+=dt;
                    else m.blockedSeconds=Mathf.Max(0,m.blockedSeconds-dt*2);
                }
            }
            for(int i=Minions.Count-1;i>=0;i--)if(Minions[i].hp<=0){var m=Minions[i];UnindexCrowd(m);Minions.RemoveAt(i);minionPool.Push(m);}
            AdmitHorde();
        }
        private float RemainingRoute(SimMinion m)
        {
            int next=m.next>=0?m.next:ChooseNext(m);
            if(next<0)return 0;
            var heading=Definition.Ground(next)-Definition.Ground(m.cell);float length=heading.magnitude;
            return Distances[m.cell]*1.7320508f-Vector3.Dot(m.position-Definition.Ground(m.cell),heading/Mathf.Max(.001f,length));
        }
    }
}
