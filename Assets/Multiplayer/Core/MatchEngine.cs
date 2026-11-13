using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public sealed class SimMinion
    {
        public int id,attacker,cell,next=-1,hp=50,maxHp=50;
        public float speed=.9f;
        public Vector3 position;
        public float yaw;
    }
    public sealed class SimShot { public int id;public TowerKind kind;public Vector3 from,to;public float remaining=.6f; }
    public sealed class BoardSimulation
    {
        public readonly BoardDefinition Definition;
        public readonly float[] Heights;
        public readonly bool[] Towers,Sold=new bool[5];
        public readonly TowerKind[] TowerKinds;
        public readonly OfferKind[] Offers=new OfferKind[5];
        public readonly List<SimMinion> Minions=new List<SimMinion>();
        public readonly List<SimShot> Shots=new List<SimShot>();
        public int Gold,Lives,Queued;
        public int[] Distances { get; private set; }
        public int RouteRevision { get; private set; }
        public int Spawned { get; private set; }
        private readonly System.Random random;
        private readonly MatchRules rules;
        private readonly float[] cooldown;
        public readonly int[] BeamTargets;
        public readonly Vector3[] BeamEnds;
        private readonly SimMinion[] laserLocks;
        private readonly Dictionary<Vector2Int,List<SimMinion>> spatial=new Dictionary<Vector2Int,List<SimMinion>>();
        private readonly Stack<List<SimMinion>> bucketPool=new Stack<List<SimMinion>>();
        private readonly Stack<SimMinion> minionPool=new Stack<SimMinion>();
        private readonly Stack<SimShot> shotPool=new Stack<SimShot>();
        private int shotId;
        private readonly Queue<int> search=new Queue<int>();
        public float WaveTimer,SendTimer,BotTimer;
        public BoardSimulation(BoardDefinition definition,MatchRules rules,int seed)
        {
            Definition=definition;this.rules=rules;random=new System.Random(seed);Gold=rules.startingGold;Lives=rules.startingLives;
            Heights=definition.Cells.Select(c=>c.height).ToArray();Towers=definition.Cells.Select(c=>c.tower).ToArray();TowerKinds=definition.Cells.Select(c=>c.towerKind).ToArray();cooldown=new float[Heights.Length];
            BeamTargets=new int[Heights.Length];BeamEnds=new Vector3[Heights.Length];laserLocks=new SimMinion[Heights.Length];
            Distances=Flow(-1);if(Distances[definition.Spawn]<0)throw new ArgumentException("The map has no route from spawn to goal.");Roll();
        }
        private bool Walkable(int cell,int blocked)=>cell!=blocked&&!Towers[cell]&&(!Definition.Cells[cell].river||Definition.Cells[cell].crossing)&&Mathf.Approximately(Heights[cell],1f);
        private int[] Flow(int blocked)
        {
            int[] distances=Enumerable.Repeat(-1,Heights.Length).ToArray();search.Clear();
            if(!Walkable(Definition.Goal,blocked))return distances;
            distances[Definition.Goal]=0;search.Enqueue(Definition.Goal);
            while(search.Count>0){int cell=search.Dequeue();foreach(int next in Definition.Neighbours[cell])if(distances[next]<0&&Walkable(next,blocked)){distances[next]=distances[cell]+1;search.Enqueue(next);}}
            return distances;
        }
        public bool CanRaise(int cell)
        {
            if(cell<0||cell>=Heights.Length||Definition.Cells[cell].river||cell==Definition.Spawn||cell==Definition.Goal||Heights[cell]>=1000)return false;
            if(Minions.Any(m=>m.cell==cell||m.next==cell))return false;
            if(!Mathf.Approximately(Heights[cell],1f))return true;
            int[] proposed=Flow(cell);return proposed[Definition.Spawn]>=0&&Minions.All(m=>proposed[m.cell]>=0&&(m.next<0||proposed[m.next]>=0));
        }
        public bool CanBuild(int cell)=>cell>=0&&cell<Heights.Length&&!Definition.Cells[cell].river&&Heights[cell]>1.01f&&!Towers[cell];
        public bool Buy(int offer,int cell)
        {
            if(offer<0||offer>=5||Sold[offer]||cell<0||cell>=Heights.Length)return false;
            int price=Offers[offer]!=OfferKind.RaiseHex?rules.towerPrice:rules.raisePrice;if(Gold<price)return false;
            if(Offers[offer]!=OfferKind.RaiseHex){if(!CanBuild(cell))return false;Towers[cell]=true;TowerKinds[cell]=Offers[offer]==OfferKind.WildfangTower?TowerKind.Wildfang:Offers[offer]==OfferKind.RunekeeperTower?TowerKind.Runekeeper:TowerKind.Paladin;}
            else{if(!CanRaise(cell))return false;Heights[cell]+=1;Distances=Flow(-1);RouteRevision++;}
            Gold-=price;Sold[offer]=true;return true;
        }
        public bool Refresh(){if(Gold<rules.refreshPrice)return false;Gold-=rules.refreshPrice;Roll();return true;}
        private void Roll()
        {
            for(int i=0;i<5;i++){Sold[i]=false;Offers[i]=i==0?OfferKind.ArrowTower:i==1?OfferKind.RaiseHex:i==2?OfferKind.WildfangTower:i==3?OfferKind.RunekeeperTower:(OfferKind)random.Next(4);}
            for(int i=4;i>0;i--){int j=random.Next(i+1);var temp=Offers[i];Offers[i]=Offers[j];Offers[j]=temp;}
        }
        public void Spawn(int id,int attacker,float multiplier=1f)
        {
            var minion=minionPool.Count>0?minionPool.Pop():new SimMinion();minion.id=id;minion.attacker=attacker;minion.cell=Definition.Spawn;minion.next=-1;minion.maxHp=Mathf.Max(1,Mathf.RoundToInt(50f*multiplier));minion.hp=minion.maxHp;minion.speed=.9f*multiplier;
            minion.position=Definition.Ground(Definition.Spawn);minion.yaw=0;Minions.Add(minion);Spawned++;
        }
        public void Tick(float dt)
        {
            for(int i=Minions.Count-1;i>=0;i--)
            {
                var m=Minions[i];float remaining=m.speed*dt;
                while(remaining>0)
                {
                    if(m.cell==Definition.Goal){Lives=Mathf.Max(0,Lives-1);m.hp=0;break;}
                    if(m.next<0)
                    {
                        int best=-1,bestDistance=Distances[m.cell];foreach(int n in Definition.Neighbours[m.cell])if(Distances[n]>=0&&Distances[n]<bestDistance){best=n;bestDistance=Distances[n];}
                        if(best<0)break;m.next=best;
                    }
                    Vector3 target=Definition.Ground(m.next),direction=target-m.position;float travel=Mathf.Min(remaining,direction.magnitude);
                    if(direction.sqrMagnitude>.00001f)m.yaw=Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
                    m.position=Vector3.MoveTowards(m.position,target,travel);remaining-=travel;
                    if((m.position-target).sqrMagnitude<.000001f){m.cell=m.next;m.next=-1;}else break;
                }
                if(m.hp<=0){Minions.RemoveAt(i);minionPool.Push(m);}
            }
            foreach(var bucket in spatial.Values){bucket.Clear();bucketPool.Push(bucket);}spatial.Clear();
            foreach(var m in Minions)
            {
                var key=Bucket(m.position);if(!spatial.TryGetValue(key,out var bucket)){bucket=bucketPool.Count>0?bucketPool.Pop():new List<SimMinion>();spatial.Add(key,bucket);}bucket.Add(m);
            }
            for(int cell=0;cell<Towers.Length;cell++)
            {
                bool laser=TowerKinds[cell]==TowerKind.Runekeeper;
                cooldown[cell]-=dt;
                if(!Towers[cell]){BeamTargets[cell]=0;laserLocks[cell]=null;continue;}
                if(!laser&&cooldown[cell]>.00001f)continue;
                Vector3 position=Definition.Cells[cell].position;var key=Bucket(position);SimMinion target=laser?laserLocks[cell]:null;float nearest=16f;
                if(target!=null&&(target.id!=BeamTargets[cell]||target.hp<=0||new Vector2(target.position.x-position.x,target.position.z-position.z).sqrMagnitude>16f))target=null;
                if(target==null)for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++)if(spatial.TryGetValue(key+new Vector2Int(x,y),out var bucket))foreach(var m in bucket)
                {float dx=m.position.x-position.x,dz=m.position.z-position.z,distance=dx*dx+dz*dz;if(m.hp>0&&distance<=nearest){target=m;nearest=distance;}}
                if(target==null){BeamTargets[cell]=0;laserLocks[cell]=null;cooldown[cell]=0;continue;}
                if(laser)
                {
                    if(BeamTargets[cell]==0&&cooldown[cell]<0)cooldown[cell]=0;
                    BeamTargets[cell]=target.id;BeamEnds[cell]=target.position+Vector3.up*.3f;laserLocks[cell]=target;
                    if(cooldown[cell]>.00001f)continue;
                }
                target.hp=Mathf.Max(0,target.hp-TowerStats.Damage(TowerKinds[cell]));
                cooldown[cell]=laser?cooldown[cell]+TowerStats.Interval(TowerKinds[cell]):TowerStats.Interval(TowerKinds[cell]);
                if(!laser){var shot=shotPool.Count>0?shotPool.Pop():new SimShot();shot.id=++shotId;shot.kind=TowerKinds[cell];shot.from=position+Vector3.up*(Heights[cell]+TowerStats.MuzzleHeight(TowerKinds[cell]));shot.to=target.position+Vector3.up*.3f;shot.remaining=.6f;Shots.Add(shot);}
                if(target.hp==0)Gold++;
            }
            for(int cell=0;cell<BeamTargets.Length;cell++)if(laserLocks[cell]!=null&&laserLocks[cell].hp<=0){BeamTargets[cell]=0;laserLocks[cell]=null;}
            for(int i=Minions.Count-1;i>=0;i--)if(Minions[i].hp==0){var m=Minions[i];Minions.RemoveAt(i);minionPool.Push(m);}
            for(int i=Shots.Count-1;i>=0;i--){Shots[i].remaining-=dt;if(Shots[i].remaining<=0){shotPool.Push(Shots[i]);Shots.RemoveAt(i);}}
        }
        private static Vector2Int Bucket(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/2f),Mathf.FloorToInt(p.z/2f));
    }
    public sealed class MatchEngine
    {
        public readonly MatchRules Rules;
        public readonly BoardSimulation[] Boards;
        public readonly bool[] Bots;
        public readonly PhaseClock Clock;
        public int[] Targets { get; private set; }
        public int TotalSpawned=>Boards.Sum(b=>b.Spawned);
        private readonly PortalRingPlanner planner;
        private readonly BotAgent[] agents;
        private int minionId;
        public MatchEngine(BoardDefinition definition,bool[] bots,MatchRules settings)
        {
            if(bots==null||bots.Length<2||bots.Length>8)throw new ArgumentException("Matches need 2 to 8 players.");
            Rules=settings.Copy();Rules.Validate();Bots=(bool[])bots.Clone();planner=new PortalRingPlanner(Rules.seed);Targets=planner.Next(bots.Length);
            Boards=new BoardSimulation[bots.Length];agents=new BotAgent[bots.Length];
            for(int i=0;i<bots.Length;i++){Boards[i]=new BoardSimulation(definition,Rules,unchecked(Rules.seed+i*7919));if(bots[i])agents[i]=new BotAgent(unchecked(Rules.seed+i*3571));}
            Clock=new PhaseClock(Rules);Clock.Changed+=phase=>
            {
                if(phase==RoundPhase.PortalRotation){if(Clock.Round>1)Targets=planner.Next(Boards.Length);foreach(var b in Boards)b.Gold+=Rules.roundIncome;}
                if(phase==RoundPhase.Combat)foreach(var b in Boards){b.WaveTimer=0;b.SendTimer=0;}
            };
        }
        public bool CanBuild=>Clock.Phase!=RoundPhase.PortalRotation;
        public float OrcMultiplier=>Mathf.Pow(1f+Rules.orcGrowthPerRound,Mathf.Max(0,Clock.Round-1));
        public void EnableBot(int player)
        {
            if(player<0||player>=Boards.Length)return;Bots[player]=true;
            if(agents[player]==null)agents[player]=new BotAgent(unchecked(Rules.seed+player*3571));
        }
        public bool Execute(int player,PlayerCommand command)
        {
            if(player<0||player>=Boards.Length||command==null)return false;var board=Boards[player];
            switch(command.kind)
            {
                case CommandKind.Buy:return CanBuild&&board.Buy(command.offer,board.Definition.Index(command.x,command.y));
                case CommandKind.Refresh:return CanBuild&&board.Refresh();
                case CommandKind.Summon:
                    if(Clock.Phase==RoundPhase.PortalRotation||command.count<1||command.count>20||board.Queued>1000-command.count||board.Gold<Rules.summonPrice*command.count)return false;
                    board.Gold-=Rules.summonPrice*command.count;board.Queued+=command.count;return true;
                default:return false;
            }
        }
        public void Tick(float dt)
        {
            Clock.Advance(dt);
            float multiplier=OrcMultiplier;
            for(int i=0;i<Boards.Length;i++)
            {
                var board=Boards[i];
                if(agents[i]!=null){board.BotTimer-=dt;if(board.BotTimer<=0){board.BotTimer=Rules.botThinkSeconds;agents[i].Think(this,i);}}
                if(Clock.Phase==RoundPhase.Combat)
                {
                    board.WaveTimer-=dt;while(board.WaveTimer<=0){board.WaveTimer+=Rules.waveInterval/multiplier;board.Spawn(++minionId,-1,multiplier);}
                    board.SendTimer-=dt;
                    while(board.Queued>0&&board.SendTimer<=0){board.SendTimer+=Rules.summonInterval/multiplier;board.Queued--;Boards[Targets[i]].Spawn(++minionId,i,multiplier);}
                    if(board.Queued==0)board.SendTimer=Mathf.Max(0,board.SendTimer);
                }
            }
            foreach(var board in Boards)board.Tick(dt); // Never gated by the phase or remaining lives.
        }
        public MatchSummary Summary(string matchId)
        {
            return new MatchSummary{matchId=matchId,phase=Clock.Phase,round=Clock.Round,remaining=Clock.Remaining,elapsed=Clock.Elapsed,
                maxLives=Rules.startingLives,towerPrice=Rules.towerPrice,raisePrice=Rules.raisePrice,refreshPrice=Rules.refreshPrice,summonPrice=Rules.summonPrice,
                players=Boards.Select((b,i)=>new PlayerSummary{id=i,name=Bots[i]?"Bot "+(i+1):"Speler "+(i+1),bot=Bots[i],gold=b.Gold,lives=b.Lives,target=Targets[i],
                    incoming=Array.IndexOf(Targets,i),queued=b.Queued,towers=b.Towers.Count(t=>t),minions=b.Minions.Count}).ToArray()};
        }
    }
    public sealed class BotAgent
    {
        private readonly System.Random random;
        public BotAgent(int seed){random=new System.Random(seed);}
        public void Think(MatchEngine engine,int player)
        {
            var board=engine.Boards[player];
            if(engine.CanBuild)
            {
                for(int offer=0;offer<5;offer++)if(!board.Sold[offer]&&board.Offers[offer]!=OfferKind.RaiseHex)
                    for(int cell=0;cell<board.Heights.Length;cell++)if(board.CanBuild(cell)&&engine.Execute(player,Buy(offer,board.Definition.Cells[cell])))return;
                var route=new List<int>();int current=board.Definition.Spawn;route.Add(current);
                while(current!=board.Definition.Goal)
                {int next=board.Definition.Neighbours[current].Where(n=>board.Distances[n]>=0&&board.Distances[n]<board.Distances[current]).DefaultIfEmpty(-1).First();if(next<0)break;route.Add(next);current=next;}
                for(int attempt=0;attempt<24;attempt++)
                {
                    int cell=random.Next(board.Heights.Length);if(board.Heights[cell]>1.01f||board.Definition.Cells[cell].river)continue;
                    if(!route.Any(n=>(board.Definition.Cells[n].position-board.Definition.Cells[cell].position).sqrMagnitude<10f))continue;
                    for(int offer=0;offer<5;offer++)if(!board.Sold[offer]&&board.Offers[offer]==OfferKind.RaiseHex&&engine.Execute(player,Buy(offer,board.Definition.Cells[cell])))return;
                }
                if(board.Sold.All(s=>s)&&engine.Execute(player,new PlayerCommand{kind=CommandKind.Refresh}))return;
            }
            if(board.Towers.Any(t=>t)||!engine.CanBuild)engine.Execute(player,new PlayerCommand{kind=CommandKind.Summon,count=1});
        }
        private static PlayerCommand Buy(int offer,BoardDefinition.Cell cell)=>new PlayerCommand{kind=CommandKind.Buy,offer=offer,x=cell.x,y=cell.y};
    }
}



