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
        private readonly List<SimMinion> movementOrder=new List<SimMinion>();
        private int[] hordeNext;
        private IReadOnlyList<int> hordePath;
        public IReadOnlyList<int> PreferredHordePath=>hordePath;
        private void RebuildHordeRoute()
        {
            edgeClearance.Clear();cornerPaths.Clear();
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
            var route=new List<int>();int current=SpawnCell;
            while(current>=0){route.Add(current);if(current==GoalCell)break;current=hordeNext[current];}
            hordePath=route.AsReadOnly();
            // In-flight waypoints must not keep pointing through freshly raised terrain.
            foreach(var m in Minions){m.next=-1;m.previousCell=-1;m.laneDecisionRemaining=0;}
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
            if(!AllowNewSpawns)return;
            while(PendingSpawns>0)
            {
                var queue=priorityToEnter.Count>0?priorityToEnter:waitingToEnter;
                var m=queue.Peek();bool placed=false;
                int outgoing=ChooseNext(m);var forward=outgoing>=0?Definition.Ground(outgoing)-Definition.Ground(SpawnCell):Vector3.forward;forward.y=0;forward.Normalize();
                var sideways=new Vector3(-forward.z,0,forward.x);
                int start=(int)(CrowdHash(m.crowdOrder)%49);
                for(int i=0;i<49;i++)
                {
                    int slot=(start+i)%49;
                    float spacing=2*m.groundRadius+.008f;
                    var position=Definition.Ground(SpawnCell)+new Vector3((slot%7-3)*spacing,0,(slot/7-3)*spacing);
                    float lateral=Vector3.Dot(position-Definition.Ground(SpawnCell),sideways);
                    if(Mathf.Abs(lateral)>.64f-m.groundRadius)continue;
                    if(!InsideHex(position,SpawnCell,m.groundRadius)||!HasCrowdSpace(m,position))continue;
                    m.lane=0;m.laneDecisionRemaining=0;m.position=position;m.yaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;queue.Dequeue();Minions.Add(m);IndexCrowd(m);placed=true;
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
        private readonly Dictionary<(int cell,int next,float radius),float> edgeClearance=new Dictionary<(int,int,float),float>();
        private float LaneSpan(int cell,int next,float radius)
        {
            if(next<0)return Mathf.Max(0,.64f-radius);
            var key=(cell,next,radius);
            if(edgeClearance.TryGetValue(key,out float cached))return cached;
            var heading=Definition.Ground(next)-Definition.Ground(cell);heading.y=0;heading.Normalize();
            var side=new Vector3(-heading.z,0,heading.x);
            var centre=Vector3.Lerp(Definition.Ground(cell),Definition.Ground(next),.5f);
            float span=Mathf.Max(0,.64f-radius);
            for(;span>.01f;span-=.025f)
            {
                bool fits=true;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var point=centre+side*(span*sign);
                    foreach(var offset in CircleSamples)
                        if(!OnLocalGround(point+new Vector3(offset.x*radius,0,offset.y*radius),cell)){fits=false;break;}
                    if(!fits)break;
                }
                if(fits)break;
            }
            span=Mathf.Max(0,span);edgeClearance[key]=span;return span;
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
                if(lateral>LaneSpan(m.cell,m.next,m.groundRadius)&&lateral>=previous-.000001f)return false;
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
        // Four soft lanes: centre, two side lanes, then an outer overflow/passing lane.
        // The ground-circle checks decide whether each lane physically fits at this edge.
        private static readonly float[] LaneOffsets={0,-.24f,.24f,-.48f};
        private readonly float[] laneCosts=new float[4];
        private void SelectLane(SimMinion m,float dt)
        {
            m.laneDecisionRemaining-=dt;
            if(m.laneDecisionRemaining>0)return;
            m.laneDecisionRemaining=.30f+(CrowdHash(m.crowdOrder)%5)*.025f;
            int next=m.next>=0?m.next:hordeNext[m.cell];if(next<0)return;
            var origin=Definition.Ground(m.cell);
            var forward=Definition.Ground(next)-origin;forward.y=0;forward.Normalize();
            var side=new Vector3(-forward.z,0,forward.x);
            float span=Mathf.Max(.01f,LaneSpan(m.cell,next,m.groundRadius));
            float lateral=Vector3.Dot(m.position-origin,side);
            var key=CrowdKey(m.position);int neighbours=0;
            Vector3 separation=Vector3.zero;
            for(int lane=0;lane<4;lane++)laneCosts[lane]=0;
            // Spatial queries cover only the local crowd, regardless of overall wave size.
            for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)if(crowdGrid.TryGetValue(key+new Vector2Int(x,y),out var bucket))
                foreach(var other in bucket)
                {
                    if(other==m||other.hp<=0)continue;LastCrowdNeighbourChecks++;
                    var relative=other.position-m.position;relative.y=0;
                    if(relative.sqrMagnitude>1.7f*1.7f)continue;
                    float ahead=Vector3.Dot(relative,forward),across=Vector3.Dot(other.position-origin,side);
                    if(ahead>-.5f&&ahead<1.3f)neighbours++;
                    float clearance=m.groundRadius+other.groundRadius+Gap;
                    if(relative.sqrMagnitude>1e-6f&&relative.magnitude<clearance+.12f)
                        separation-=relative.normalized*(clearance+.12f-relative.magnitude);
                    for(int lane=0;lane<4;lane++)
                    {
                        float gap=Mathf.Abs(across-LaneOffsets[lane]);
                        if(gap>=clearance+.07f)continue;
                        float influence=1-gap/(clearance+.07f);
                        if(ahead>0&&ahead<1.4f)
                        {
                            bool slower=other.MovementSpeed<m.MovementSpeed*.9f;
                            laneCosts[lane]+=influence*(slower?6f:1.1f)*(1-ahead/1.4f);
                        }
                        // Check both front and rear before merging; favour yielding to faster trailers.
                        if(ahead>-.65f&&ahead<clearance+.08f)laneCosts[lane]+=influence*8;
                        if(ahead<0&&ahead>-1.2f&&other.MovementSpeed>m.MovementSpeed*1.1f)
                            laneCosts[lane]+=influence*2;
                    }
                }
            // Gentle Reynolds separation, constrained by the existing hard body/terrain checks.
            separation-=forward*Vector3.Dot(separation,forward);
            m.flockBias=Vector3.ClampMagnitude(separation*.8f,.12f);
            int best=-1;float bestCost=float.MaxValue;
            for(int lane=0;lane<4;lane++)
            {
                float offset=LaneOffsets[lane];if(Mathf.Abs(offset)>span)continue;
                var target=Vector3.Lerp(origin,Definition.Ground(next),.55f)+side*offset;
                if(!HasGroundSpace(target,m))continue;
                float preference=lane==0?0:(neighbours>=3?1f:2.2f)+(lane==3?.5f:0);
                float cost=laneCosts[lane]+preference;
                // Hysteresis: keep a useful lane instead of weaving at every decision.
                if(Mathf.Abs(offset-m.lane*span)>.1f)cost+=.45f;
                if(cost<bestCost){bestCost=cost;best=lane;}
            }
            if(best>=0)m.lane=LaneOffsets[best]/span;
            else m.lane=Mathf.Clamp(lateral/span,-1,1);
        }
        private readonly Dictionary<(int previous,int cell,int next),Vector3[]> cornerPaths=new Dictionary<(int,int,int),Vector3[]>();
        private Vector3 SteeringTarget(SimMinion m,float span)
        {
            var centre=Definition.Ground(m.cell);var end=Definition.Ground(m.next);
            var outgoing=(end-centre).normalized;
            if(m.previousCell<0)return StraightTarget(m,centre,end,outgoing,span);
            var previous=Definition.Ground(m.previousCell);var incoming=(centre-previous).normalized;
            if(Vector3.Dot(incoming,outgoing)>.995f)return StraightTarget(m,centre,end,outgoing,span);
            var key=(m.previousCell,m.cell,m.next);
            if(!cornerPaths.TryGetValue(key,out var path))
            {
                // Match the road's quadratic curve: turn around the centre, not across its inside edge.
                var entry=Vector3.Lerp(previous,centre,.7f);var exit=Vector3.Lerp(centre,end,.3f);
                path=new Vector3[9];path[0]=Vector3.Lerp(previous,centre,.5f);path[1]=entry;
                for(int i=1;i<=6;i++){float t=i/6f;path[i+1]=(1-t)*(1-t)*entry+2*(1-t)*t*centre+t*t*exit;}
                path[8]=Vector3.Lerp(centre,end,.55f);cornerPaths[key]=path;
            }
            float nearest=float.MaxValue,along=0;int segment=0;
            for(int i=0;i<path.Length-1;i++)
            {
                var edge=path[i+1]-path[i];float t=Mathf.Clamp01(Vector3.Dot(m.position-path[i],edge)/Mathf.Max(.000001f,edge.sqrMagnitude));
                float distance=FlatDistanceSquared(m.position,path[i]+edge*t);
                if(distance<nearest){nearest=distance;along=t;segment=i;}
            }
            float lookAhead=.22f;
            var closest=Vector3.Lerp(path[segment],path[segment+1],along);
            var target=closest;var tangent=(path[segment+1]-path[segment]).normalized;
            for(int i=segment;i<path.Length-1;i++)
            {
                var start=i==segment?closest:path[i];var edge=path[i+1]-start;float length=edge.magnitude;
                if(length>.00001f)tangent=edge/length;
                if(length>=lookAhead){target=start+tangent*lookAhead;break;}
                lookAhead-=length;target=path[i+1];
            }
            var side=new Vector3(-tangent.z,0,tangent.x);
            float lateral=Vector3.Dot(m.position-closest,side);
            float offset=Mathf.Clamp(Mathf.Lerp(lateral,m.lane*span,.32f),-span,span);
            return target+side*offset;
        }
        private static Vector3 StraightTarget(SimMinion m,Vector3 centre,Vector3 end,Vector3 heading,float span)
        {
            var side=new Vector3(-heading.z,0,heading.x);
            float lateral=Vector3.Dot(m.position-centre,side);
            float offset=Mathf.Clamp(Mathf.Lerp(lateral,m.lane*span,.32f),-span,span);
            return Vector3.Lerp(centre,end,.55f)+side*offset;
        }
        private void MoveHorde(float dt)
        {
            LastCrowdNeighbourChecks=0;
            // One linear rebuild also supports scenario editors moving units between ticks.
            foreach(var bucket in crowdGrid.Values){bucket.Clear();crowdBuckets.Push(bucket);}crowdGrid.Clear();crowdKeys.Clear();
            foreach(var m in Minions)if(m.hp>0)IndexCrowd(m);
            movementOrder.Clear();
            foreach(var m in Minions)if(m.hp>0)
            {
                m.routeRemaining=RemainingRoute(m);movementOrder.Add(m);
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
                SelectLane(m,dt);
                // Native speed is the upper bound. Queuing follows actual bodies, not pack pacing.
                float remaining=m.MovementSpeed*dt;int steps=0;
                while(remaining>0&&steps++<64)
                {
                    if(m.cell==GoalCell)
                    {
                        CurrentStats?.RecordLeak(m);
                        if(RelayEscapes)EscapedUnits.Add(new PortalTraveller(m));
                        int before=Lives;Lives=Mathf.Max(0,Lives-m.leakDamage);m.hp=0;UnindexCrowd(m);
                        Emit("leak",m.attacker<0?"computer":"player",0,m,1,before-Lives);break;
                    }
                    if(m.next<0)m.next=ChooseNext(m);
                    if(m.next<0)break;
                    float span=LaneSpan(m.cell,m.next,m.groundRadius);
                    var target=SteeringTarget(m,span);
                    var delta=target-m.position;delta.y=0;
                    if(delta.sqrMagnitude<.0036f){m.previousCell=m.cell;m.cell=m.next;m.next=-1;continue;}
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
                        if(InsideHex(destination,m.next)){m.previousCell=m.cell;m.cell=m.next;m.next=-1;}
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
                    TrackProgress(m);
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
