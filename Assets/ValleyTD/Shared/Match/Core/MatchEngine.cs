using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public sealed class SimMinion
    {
        public string monsterId="orc";
        public int killGold=1,leakDamage=1;
        public int spawnRound;
        public int id,attacker,cell,next=-1,hp=50,maxHp=50;
        public float speed=.9f,slowMultiplier=1,slowRemaining;
        public float MovementSpeed=>speed*(slowRemaining>0?slowMultiplier:1);
        public float groundRadius=.14f,lane;
        public int crowdOrder;
        public Vector3 position;
        public Vector3 facingVelocity;
        public Vector3 flockBias;
        public float routeRemaining;
        public float blockedSeconds,rerouteCooldown;
        public float yaw;
    }
    public sealed class SimShot
    {
        public int id,targetId;
        public TowerKind kind;
        public Vector3 from,to;
        public float duration,age,remaining;
        internal TowerAttack attack;
        internal int damage;
        internal int sourceCell;
        internal TowerFormDefinition form;
        internal SimMinion trackingTarget;
        internal HashSet<int> hits;
    }
    public sealed partial class BoardSimulation
    {
        public readonly BoardDefinition Definition;
        public readonly float[] Heights;
        public readonly bool[] Towers,Sold=new bool[TowerStats.OfferCount];
        public readonly TowerKind[] TowerKinds;
        public readonly OfferKind[] Offers=new OfferKind[TowerStats.OfferCount];
        public readonly List<SimMinion> Minions=new List<SimMinion>();
        public readonly List<SimShot> Shots=new List<SimShot>();
        public int Gold,Lives,Income;
        public bool Eliminated { get; private set; }
        public sealed class SummonOrder { public string monsterId; public int target; }
        public int Queued=>summonQueue.Count+combatSummonQueue.Count;
        private readonly Queue<SummonOrder> summonQueue=new Queue<SummonOrder>();
        private readonly Queue<SummonOrder> combatSummonQueue=new Queue<SummonOrder>();
        public int WaveSpawnIndex;
        public int BoardId,CurrentRound;
        public float EventTime;
        public event Action<SimulationEvent> Observed;
        public event Action<int> TowerAttacked;
        public event Action<int,int,bool> TowerDamageApplied;
        private void Emit(string kind,string source,int amount=0,SimMinion minion=null,int count=1,int lifeLoss=0)
        {
            if(Observed==null)return;
            Observed(new SimulationEvent{kind=kind,source=source,amount=amount,count=count,board=BoardId,round=CurrentRound,time=EventTime,
                monsterId=minion?.monsterId,spawnRound=minion?.spawnRound??CurrentRound,attacker=minion?.attacker??-1,gold=Gold,lives=Lives,lifeLoss=lifeLoss});
        }
        public void AddIncome(int amount){Gold+=amount;Emit("income","round",amount);}
        public void PaySummon(int price,int count,string monsterId="orc",bool combat=false,int target=-1,int incomeGain=0)
        {
            Gold-=price*count;
            var queue=combat?combatSummonQueue:summonQueue;
            for(int n=0;n<count;n++)queue.Enqueue(new SummonOrder{monsterId=monsterId,target=target});
            Income+=incomeGain*count;
            Emit("purchase","summon",-price*count,null,count);
        }
        public int SavedSummons=>summonQueue.Count;
        public float PlannedSendTimer,PlannedSendInterval;
        public bool HasCombatSummons=>combatSummonQueue.Count>0;
        public SummonOrder TakeSummon()=>HasCombatSummons?combatSummonQueue.Dequeue():summonQueue.Dequeue();
        private readonly Dictionary<string,MonsterDefinition> monsters=new Dictionary<string,MonsterDefinition>(StringComparer.Ordinal);
        public int[] Distances { get; private set; }
        public int OpeningRaisesRemaining { get; private set; }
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
        public float WaveTimer,BotTimer;
        public BoardSimulation(BoardDefinition definition,MatchRules rules,int seed,MonsterCatalog catalog=null)
        {
            if(catalog==null)
            {
                var legacy=new MonsterDefinition();legacy.stats.healthGrowthPerWave=legacy.stats.speedGrowthPerWave=rules.orcGrowthPerRound;
                catalog=new MonsterCatalog(new[]{legacy});
            }
            foreach(var id in catalog.Ids){catalog.TryGet(id,out var entry);monsters.Add(id,entry);}
            Definition=definition;this.rules=rules;random=new System.Random(seed);Gold=rules.startingGold;Lives=rules.startingLives;Income=rules.roundIncome;
            Heights=definition.Cells.Select(c=>c.height).ToArray();Towers=definition.Cells.Select(c=>c.tower).ToArray();TowerKinds=definition.Cells.Select(c=>c.towerKind).ToArray();cooldown=new float[Heights.Length];
            BeamTargets=new int[Heights.Length];BeamEnds=new Vector3[Heights.Length];laserLocks=new SimMinion[Heights.Length];
            Distances=Flow(-1);if(Distances[definition.Spawn]<0)throw new ArgumentException("The map has no route from spawn to goal.");RebuildHordeRoute();InitializeProgression();OpeningRaisesRemaining=0;Roll();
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
        public void Eliminate()
        {
            Eliminated=true;Lives=0;
            foreach(var m in Minions)UnindexCrowd(m);
            Minions.Clear();waitingToEnter.Clear();priorityToEnter.Clear();
            foreach (var shot in Shots)
            {
                shot.trackingTarget = null;
                shotPool.Push(shot);
            }
            Shots.Clear();
            Array.Clear(BeamTargets,0,BeamTargets.Length);Array.Clear(laserLocks,0,laserLocks.Length);
        }
        public bool CanRaise(int cell)
        {
            if(cell<0||cell>=Heights.Length||Definition.Cells[cell].river||cell==Definition.Spawn||cell==Definition.Goal||Heights[cell]>=1000)return false;
            if(Minions.Any(m=>m.cell==cell||m.next==cell||TouchesHex(m.position,cell,m.groundRadius)))return false;
            if(!Mathf.Approximately(Heights[cell],1f))return true;
            int[] proposed=Flow(cell);return proposed[Definition.Spawn]>=0&&Minions.All(m=>proposed[m.cell]>=0&&(m.next<0||proposed[m.next]>=0));
        }
        public bool CanBuild(int cell)=>cell>=0&&cell<Heights.Length&&!Definition.Cells[cell].river&&Heights[cell]>1.01f&&!Towers[cell];
        public bool Buy(int offer,int cell)
        {
            if(offer>=0&&offer<Offers.Length&&IsShard(Offers[offer]))
            {
                if(!OfferUsable(Offers[offer])||Sold[offer]||Gold<OfferPrice(Offers[offer]))return false;
                int trait=(int)Offers[offer]-(int)OfferKind.JusticarShard;if(TraitShards[trait]==int.MaxValue)return false;
                Gold-=OfferPrice(Offers[offer]);TraitShards[trait]++;Sold[offer]=true;Emit("purchase",Offers[offer].ToString(),-OfferPrice(Offers[offer]));return true;
            }
            if(!CanApplyOffer(offer,cell))return false;
            int price=OfferPrice(Offers[offer]);var form=Progression.Card(Offers[offer]);
            if(form!=null)ApplyProgression(form,cell);
            else
            if(Offers[offer]!=OfferKind.RaiseHex){if(!CanBuild(cell))return false;Towers[cell]=true;TowerKinds[cell]=TowerStats.FromOffer(Offers[offer]);}
            else{if(!CanRaise(cell))return false;Heights[cell]+=1;Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;}
            Gold-=price;Sold[offer]=true;Emit("purchase",Offers[offer]==OfferKind.RaiseHex?"raise":Offers[offer].ToString(),-price);
            if(OpeningRaisesRemaining>0){OpeningRaisesRemaining--;if(OpeningRaisesRemaining==0){Roll();Emit("opening-complete","free-refresh",0);}}
            return true;
        }
        public bool Refresh(){if(PendingHexPiece>=0||Gold<rules.refreshPrice)return false;Gold-=rules.refreshPrice;Roll();Emit("purchase","refresh",-rules.refreshPrice);return true;}
        private void Roll()
        {
            var baseCards=Progression.forms.Where(f=>TowerProgressionSettings.IsBaseCard(f.card)).Select(f=>f.card).ToList();
            // Keep all four starter traits available, plus a rotating finished tower.
            var starters=baseCards.ToList();
            var extras=new[]{OfferKind.SunspireBeacon,OfferKind.SanctuaryOfGrace,OfferKind.FangBallista,OfferKind.FalconRoost,OfferKind.SpiralTotem,OfferKind.SporeMortar};
            if(starters.Count<Offers.Length)starters.Add(extras[random.Next(extras.Length)]);
            var shardTraits=Enumerable.Range(0,TowerStats.TraitCount).Where(t=>UnlockedAffinities[t]>=10).ToArray();
            if(shardTraits.Length>0&&random.NextDouble()<.2)starters[starters.Count-1]=(OfferKind)((int)OfferKind.JusticarShard+shardTraits[random.Next(shardTraits.Length)]);
            while(starters.Count<Offers.Length)starters.Add(baseCards[random.Next(baseCards.Count)]);
            for(int i=0;i<Offers.Length;i++){Sold[i]=false;Offers[i]=starters[i];}
            for(int i=Offers.Length-1;i>0;i--){int j=random.Next(i+1);var temp=Offers[i];Offers[i]=Offers[j];Offers[j]=temp;}
        }
        public void Spawn(int id,int attacker,float multiplier=1f,string monsterId="orc",int round=0,bool priority=false,bool playerAttack=false,
            int? healthOverride=null,float? speedOverride=null)
        {
            if(!monsters.TryGetValue(monsterId,out var definition))throw new ArgumentException("Unknown monster ID: "+monsterId);
            var stats=definition.stats;var attack=definition.multiplayer;bool assault=playerAttack&&attack.useAttackStats;
            float growth=rules.waves.enabled&&rules.waves.useProgression?rules.waves.progressionStatGrowthMultiplier:1f;
            float hpScale=round>0?Mathf.Pow(1f+stats.healthGrowthPerWave*growth,round-1):multiplier;
            float speedScale=round>0?Mathf.Pow(1f+stats.speedGrowthPerWave*growth,round-1):multiplier;
            if(rules.waves.enabled&&rules.waves.useProgression){hpScale=WavePlanner.ProgressionHealthScale(rules.waves,round);speedScale=WavePlanner.ProgressionSpeedScale(rules.waves,round);}
            var minion=minionPool.Count>0?minionPool.Pop():new SimMinion();minion.id=id;minion.attacker=attacker;minion.cell=Definition.Spawn;minion.next=-1;
            minion.maxHp=healthOverride??(int)Math.Max(1,Math.Min(1000000000d,Math.Round((assault?attack.attackHealth:stats.health)*(double)hpScale)));
            minion.hp=minion.maxHp;
            minion.speed=speedOverride??(assault?attack.attackSpeed:stats.speed)*speedScale;
            minion.slowMultiplier=1;minion.slowRemaining=0;minion.monsterId=monsterId;minion.killGold=assault?attack.attackKillGold:stats.killGold;minion.leakDamage=assault?attack.attackLeakDamage:stats.leakDamage;
            minion.spawnRound=round>0?round:CurrentRound;
            minion.position=Definition.Ground(Definition.Spawn);minion.yaw=0;minion.facingVelocity=Vector3.zero;minion.blockedSeconds=0;minion.rerouteCooldown=0;minion.groundRadius=stats.groundRadius;
            minion.crowdOrder=Spawned++;minion.lane=(CrowdHash(minion.crowdOrder)&65535)/32767.5f-1f;
            (priority?priorityToEnter:waitingToEnter).Enqueue(minion);AdmitHorde();
        }
        public void Tick(float dt)
        {
            foreach(var m in Minions)m.slowRemaining=Mathf.Max(0,m.slowRemaining-dt);
            MoveHorde(dt);
            TickBlessings(dt);
            foreach(var bucket in spatial.Values){bucket.Clear();bucketPool.Push(bucket);}spatial.Clear();
            foreach(var m in Minions)
            {
                var key=Bucket(m.position);if(!spatial.TryGetValue(key,out var bucket)){bucket=bucketPool.Count>0?bucketPool.Pop():new List<SimMinion>();spatial.Add(key,bucket);}bucket.Add(m);
            }
            AdvanceShots(dt);
            for(int cell=0;cell<Towers.Length;cell++)
            {
                if(Towers[cell]&&Progression.Find(TowerKinds[cell])?.attack==TowerAttack.Support)continue;
                bool laser=Progression.Find(TowerKinds[cell])?.attack==TowerAttack.Beam;
                cooldown[cell]-=dt;
                if(!Towers[cell]){BeamTargets[cell]=0;laserLocks[cell]=null;continue;}
                if(!laser&&cooldown[cell]>.00001f)continue;
                var kind=TowerKinds[cell];var form=Progression.Find(kind);float range=form?.range??TowerStats.Range(kind),rangeSquared=range*range;
                Vector3 position=Definition.Cells[cell].position;var key=Bucket(position);SimMinion target=laser?laserLocks[cell]:null;float nearest=rangeSquared;
                if(target!=null&&(target.id!=BeamTargets[cell]||target.hp<=0||new Vector2(target.position.x-position.x,target.position.z-position.z).sqrMagnitude>rangeSquared))target=null;
                int reach=Mathf.CeilToInt(range/2f);
                if(target==null)for(int x=-reach;x<=reach;x++)for(int y=-reach;y<=reach;y++)if(spatial.TryGetValue(key+new Vector2Int(x,y),out var bucket))foreach(var m in bucket)
                {float dx=m.position.x-position.x,dz=m.position.z-position.z,distance=dx*dx+dz*dz;if(m.hp>0&&distance<=nearest){target=m;nearest=distance;}}
                if(target==null){BeamTargets[cell]=0;laserLocks[cell]=null;cooldown[cell]=0;continue;}
                if(laser)
                {
                    if(BeamTargets[cell]==0&&cooldown[cell]<0)cooldown[cell]=0;
                    BeamTargets[cell]=target.id;BeamEnds[cell]=target.position+Vector3.up*.3f;laserLocks[cell]=target;
                    if(cooldown[cell]>.00001f)continue;
                }
                int attackDamage=AttackDamage(cell);
                Vector3 end=target.position+Vector3.up*.3f;
                TowerAttack attack = TowerStats.ProjectileAttack(kind, form);
                if (attack == TowerAttack.Pierce)
                {
                    var direction=new Vector2(target.position.x-position.x,target.position.z-position.z).normalized;
                    if(direction.sqrMagnitude<.00001f)direction=Vector2.up;
                    end=new Vector3(position.x+direction.x*range,target.position.y+.3f,position.z+direction.y*range);
                }
                if (attack != TowerAttack.Splash && attack != TowerAttack.Pierce)
                    Damage(target, attackDamage, cell, form);
                float interval=(form?.interval??TowerStats.Interval(kind))/(1+TowerSpeedBonus[cell]);
                cooldown[cell]=laser?cooldown[cell]+interval:interval;
                if(!laser)
                    LaunchShot(kind, attack, form, attackDamage, cell, target,
                        position + Vector3.up * (Heights[cell] + TowerStats.MuzzleHeight(kind)), end);
                TowerAttacked?.Invoke(cell);
            }
            for(int cell=0;cell<BeamTargets.Length;cell++)if(laserLocks[cell]!=null&&laserLocks[cell].hp<=0){BeamTargets[cell]=0;laserLocks[cell]=null;}
            for(int i=Minions.Count-1;i>=0;i--)if(Minions[i].hp==0){var m=Minions[i];UnindexCrowd(m);Minions.RemoveAt(i);minionPool.Push(m);}
        }

        private void LaunchShot(TowerKind kind, TowerAttack attack, TowerFormDefinition form, int damage, int sourceCell, SimMinion target,
            Vector3 from, Vector3 to)
        {
            var shot = shotPool.Count > 0 ? shotPool.Pop() : new SimShot();
            shot.id = ++shotId;
            shot.kind = kind;
            shot.attack = attack;
            shot.form = form;
            shot.damage = damage;
            shot.sourceCell = sourceCell;
            bool tracks = TowerStats.TracksProjectileTarget(kind, attack);
            shot.targetId = tracks ? target.id : 0;
            shot.trackingTarget = tracks && attack == TowerAttack.Splash ? target : null;
            shot.from = from;
            shot.to = to;
            shot.duration = TowerStats.ProjectileFlightTime(kind, attack, from, to);
            shot.age = 0f;
            shot.remaining = shot.duration + .6f;
            if (attack == TowerAttack.Pierce)
            {
                if (shot.hits == null) shot.hits = new HashSet<int>();
                else shot.hits.Clear();
            }
            Shots.Add(shot);
        }

        private void AdvanceShots(float dt)
        {
            int expired = 0;
            foreach (var shot in Shots)
            {
                float previous = shot.age;
                shot.age += dt;
                shot.remaining -= dt;
                if (previous < shot.duration)
                {
                    if (shot.attack == TowerAttack.Pierce) SweepPierce(shot, previous);
                    else if (shot.attack == TowerAttack.Splash && shot.age >= shot.duration) ResolveSplash(shot);
                }
                if (shot.remaining <= 0f)
                {
                    shot.trackingTarget = null;
                    shotPool.Push(shot);
                    expired++;
                }
            }
            // Shots are read in launch order by the presentation and by the damage simulation.
            if (expired > 0) Shots.RemoveAll(shot => shot.remaining <= 0f);
        }

        private void ResolveSplash(SimShot shot)
        {
            float radius = shot.form?.splashRadius ?? TowerStats.SplashRadius;
            Vector3 padding = new Vector3(radius, 0f, radius);
            var target = shot.trackingTarget;
            Vector3 center = target != null && target.id == shot.targetId && target.hp > 0 && Minions.Contains(target)
                ? target.position : shot.to;
            var min = Bucket(center - padding);
            var max = Bucket(center + padding);
            for (int x = min.x; x <= max.x; x++)
            for (int y = min.y; y <= max.y; y++)
                if (spatial.TryGetValue(new Vector2Int(x, y), out var bucket))
                    foreach (var victim in bucket)
                        if (FlatDistanceSquared(victim.position, center) <= radius * radius)
                            Damage(victim, shot.damage, shot.sourceCell, shot.form);
        }

        private void SweepPierce(SimShot shot, float previous)
        {
            Vector3 direction = Vector3.ProjectOnPlane(shot.to - shot.from, Vector3.up);
            float length = direction.magnitude;
            if (length <= .0001f) return;
            direction /= length;
            float start = length * (previous / shot.duration);
            float end = length * Mathf.Clamp01(shot.age / shot.duration);
            Vector3 a = shot.from + direction * start, b = shot.from + direction * end;
            float width = TowerStats.PierceHalfWidth;
            Vector3 padding = new Vector3(width, 0f, width);
            var min = Bucket(Vector3.Min(a, b) - padding);
            var max = Bucket(Vector3.Max(a, b) + padding);
            for (int x = min.x; x <= max.x; x++)
            for (int y = min.y; y <= max.y; y++)
                if (spatial.TryGetValue(new Vector2Int(x, y), out var bucket))
                    foreach (var victim in bucket)
                    {
                        Vector3 offset = victim.position - shot.from;
                        float along = Vector3.Dot(offset, direction);
                        float across = offset.x * direction.z - offset.z * direction.x;
                        if (victim.hp > 0 && along >= start && along <= end && Mathf.Abs(across) <= width &&
                            shot.hits.Add(victim.id))
                            Damage(victim, shot.damage, shot.sourceCell, shot.form);
                    }
        }
        private static Vector2Int Bucket(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/2f),Mathf.FloorToInt(p.z/2f));
        private static float FlatDistanceSquared(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
        private void Damage(SimMinion victim,int amount,int sourceCell,TowerFormDefinition form=null)
        {
            if(victim.hp<=0)return;
            if(form!=null&&form.slowMultiplier<1){victim.slowMultiplier=victim.slowRemaining>0?Mathf.Min(victim.slowMultiplier,form.slowMultiplier):form.slowMultiplier;victim.slowRemaining=Mathf.Max(victim.slowRemaining,form.slowDuration);}
            int applied=Mathf.Min(victim.hp,amount);
            victim.hp=Mathf.Max(0,victim.hp-amount);
            if(applied>0)TowerDamageApplied?.Invoke(sourceCell,applied,victim.hp==0);
            if(victim.hp==0){Gold+=victim.killGold;Emit("kill",victim.attacker<0?"computer":"player",victim.killGold,victim);}
        }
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
        private readonly string[] waveTypes;
        private readonly MonsterCatalog catalog;
        public bool Finished { get; private set; }
        public int Winner { get; private set; }=-1;
        public WavePlan CurrentWave { get; private set; }
        private int plannedSpawn;
        private float combatElapsed;
        public MatchEngine(BoardDefinition definition,bool[] bots,MatchRules settings,MonsterCatalog catalog=null,int startRound=1)
        {
            if(bots==null||bots.Length<1||bots.Length>8)throw new ArgumentException("Matches need 1 to 8 players.");
            Rules=settings.Copy();Rules.Validate();Bots=(bool[])bots.Clone();planner=new PortalRingPlanner(Rules.seed);Targets=bots.Length==1?new[]{-1}:planner.Next(bots.Length);
            this.catalog=catalog;
            if(Rules.waves.enabled&&catalog==null)throw new ArgumentException("Budgeted waves require a catalog.");
            waveTypes=catalog?.Ids??new[]{"orc"};
            if(!waveTypes.Contains("orc"))throw new ArgumentException("Catalog must contain orc for the existing summon action.");
            Boards=new BoardSimulation[bots.Length];agents=new BotAgent[bots.Length];
            for(int i=0;i<bots.Length;i++){Boards[i]=new BoardSimulation(definition,Rules,unchecked(Rules.seed+i*7919),catalog){BoardId=i,CurrentRound=startRound-1};if(bots[i])agents[i]=new BotAgent(unchecked(Rules.seed+i*3571));}
            Clock=new PhaseClock(Rules,startRound);Clock.Changed+=phase=>
            {
                foreach(var b in Boards){b.CurrentRound=Clock.Round;b.EventTime=Clock.Elapsed;}

                if(phase==RoundPhase.Combat)foreach(var b in Boards){b.WaveTimer=0;b.WaveSpawnIndex=0;b.PlannedSendTimer=0;b.PlannedSendInterval=Rules.combatSeconds/Math.Max(1,b.SavedSummons);if(!b.Eliminated&&b.Lives>0)b.AddIncome(b.Income);}
                if(phase==RoundPhase.Combat){combatElapsed=0;plannedSpawn=0;CurrentWave=Rules.waves.enabled?WavePlanner.Generate(catalog,Rules.waves,Rules.seed,Clock.Round,Rules.combatSeconds):null;}
            };
        }
        private void RotateTargets()
        {
            var active=Enumerable.Range(0,Boards.Length).Where(i=>!Boards[i].Eliminated).ToArray();
            Targets=Enumerable.Repeat(-1,Boards.Length).ToArray();
            if(active.Length<2)return;
            var links=planner.Next(active.Length);
            for(int n=0;n<active.Length;n++)Targets[active[n]]=active[links[n]];
        }
        public System.Collections.Generic.IReadOnlyList<string> SummonIds=>waveTypes;
        public bool CanBuild=>!Finished;
        public float OrcMultiplier=>Mathf.Pow(1f+Rules.orcGrowthPerRound,Mathf.Max(0,Clock.Round-1));
        public void EnableBot(int player)
        {
            if(player<0||player>=Boards.Length)return;Bots[player]=true;
            if(agents[player]==null)agents[player]=new BotAgent(unchecked(Rules.seed+player*3571));
        }
        public bool Execute(int player,PlayerCommand command)
        {
            if(Finished||player<0||player>=Boards.Length||command==null||Boards[player].Eliminated||Boards[player].Lives<=0)return false;var board=Boards[player];
            if(board.PendingHexPiece>=0&&command.kind!=CommandKind.PlaceHexPiece)return false;
            switch(command.kind)
            {
                case CommandKind.Buy:return CanBuild&&board.Buy(command.offer,board.Definition.Index(command.x,command.y));
                case CommandKind.Upgrade:return CanBuild&&board.Upgrade(board.Definition.Index(command.x,command.y),command.offer);
                case CommandKind.Refresh:return CanBuild&&board.Refresh();
                case CommandKind.OpenHexBox:return CanBuild&&board.OpenHexBox();
                case CommandKind.ChooseHexPiece:return CanBuild&&board.ChooseHexPiece(command.offer);
                case CommandKind.PlaceHexPiece:return CanBuild&&board.PlaceHexPiece(board.Definition.Index(command.x,command.y));
                case CommandKind.Summon:
                    if(!CanBuild||Clock.Phase!=RoundPhase.Combat||command.count<1||command.count>20||board.Queued>1000-command.count)return false;
                    string monsterId=string.IsNullOrEmpty(command.monsterId)?"orc":command.monsterId;
                    if(!waveTypes.Contains(monsterId))return false;
                    int target=Boards.Length==1?player:Targets[player];
                    if(target<0||Boards[target].Eliminated||Boards[target].Lives<=0)return false;
                    var offer=SummonOffer(monsterId);
                    if(!offer.enabled||Clock.Round<offer.unlockWave||(long)offer.price*command.count>board.Gold||(long)board.Income+(long)offer.incomeGain*command.count>int.MaxValue)return false;
                    bool combat=Clock.Phase==RoundPhase.Combat;
                    board.PaySummon(offer.price,command.count,monsterId,combat,target,offer.incomeGain);return true;
                default:return false;
            }
        }
        public MultiplayerMonsterOffer SummonOffer(string id)
        {
            if(Boards.Length==1)
            {
                if(catalog!=null&&catalog.TryGet(id,out var solo))return new MultiplayerMonsterOffer{enabled=solo.solo.enabled,price=solo.solo.price,unlockWave=solo.multiplayer.unlockWave,tier=solo.multiplayer.tier,role=solo.multiplayer.role};
                return new MultiplayerMonsterOffer{enabled=id=="orc",price=Rules.summonPrice};
            }
            if(catalog!=null&&catalog.TryGet(id,out var entry))return entry.multiplayer;
            return new MultiplayerMonsterOffer{enabled=id=="orc",price=Rules.summonPrice,incomeGain=1};
        }
        private void Dispatch(BoardSimulation board,bool priority,float multiplier)
        {
            var order=board.TakeSummon();
            if(order.target>=0&&!Boards[order.target].Eliminated&&Boards[order.target].Lives>0)
                Boards[order.target].Spawn(++minionId,board.BoardId,multiplier,order.monsterId,Clock.Round,priority,true);
        }
        public void Tick(float dt)
        {
            if(Finished)return;
            var previousPhase=Clock.Phase;
            Clock.Advance(dt);
            float multiplier=OrcMultiplier;
            int spawnFrom=plannedSpawn;
            bool plannedCombat=CurrentWave!=null&&(Clock.Phase==RoundPhase.Combat||previousPhase==RoundPhase.Combat);
            if(plannedCombat)
                while(plannedSpawn<CurrentWave.spawns.Length&&CurrentWave.spawns[plannedSpawn].at<combatElapsed+dt+.00001f)plannedSpawn++;
            for(int i=0;i<Boards.Length;i++)
            {
                var board=Boards[i];
                board.CurrentRound=Clock.Round;board.EventTime=Clock.Elapsed;
                if(!board.Eliminated&&agents[i]!=null){board.BotTimer-=dt;if(board.BotTimer<=0){board.BotTimer=Rules.botThinkSeconds;agents[i].Think(this,i);}}
                if(Clock.Phase==RoundPhase.Combat||previousPhase==RoundPhase.Combat)
                {
                    // Default waves retain their own plan alongside paid summons.
                    if(!board.Eliminated&&CurrentWave!=null){for(int n=spawnFrom;n<plannedSpawn;n++)board.Spawn(++minionId,-1,1f,CurrentWave.spawns[n].monsterId,Clock.Round);}
                    else if(!board.Eliminated&&Clock.Phase==RoundPhase.Combat){board.WaveTimer-=dt;while(board.WaveTimer<=0){board.WaveTimer+=Rules.waveInterval/multiplier;board.Spawn(++minionId,-1,multiplier,waveTypes[board.WaveSpawnIndex++%waveTypes.Length],Clock.Round);}}
                    if(Clock.Phase==RoundPhase.Combat||previousPhase==RoundPhase.Combat)
                    {
                        // Live purchases bypass both the saved schedule and the entrance backlog.
                        while(board.HasCombatSummons)Dispatch(board,true,multiplier);
                        board.PlannedSendTimer-=dt;
                        while(board.SavedSummons>0&&board.PlannedSendTimer<=.00001f)
                        {board.PlannedSendTimer+=board.PlannedSendInterval;Dispatch(board,false,multiplier);}

                    }
                }
            }
            foreach(var board in Boards)if(!board.Eliminated)board.Tick(dt);
            if(Boards.Length>1)
            {
                foreach(var board in Boards)if(!board.Eliminated&&board.Lives<=0)board.Eliminate();
                var survivors=Enumerable.Range(0,Boards.Length).Where(i=>!Boards[i].Eliminated).ToArray();
                if(survivors.Length<=1){Finished=true;Winner=survivors.Length==1?survivors[0]:-1;}
            }
            if(previousPhase==RoundPhase.Combat&&Clock.Phase==RoundPhase.Rest&&Boards.Length>1&&!Finished)RotateTargets();
            if(Clock.Phase==RoundPhase.Combat)combatElapsed+=dt;
        }
        public MatchSummary Summary(string matchId)
        {
            var orcOffer=SummonOffer("orc");
            return new MatchSummary{finished=Finished,winner=Winner,summonIncomeGain=orcOffer.incomeGain,matchId=matchId,phase=Clock.Phase,round=Clock.Round,remaining=Clock.Remaining,elapsed=Clock.Elapsed,
                secondsUntilSummon=Finished||Clock.Phase==RoundPhase.Combat?0:Clock.Remaining+(Clock.Phase==RoundPhase.PortalRotation?0:Rules.rotationSeconds),
                summonHealthScale=Rules.waves.enabled&&Rules.waves.useProgression?WavePlanner.ProgressionHealthScale(Rules.waves,Clock.Phase==RoundPhase.Build||Clock.Phase==RoundPhase.Rest?Clock.Round+1:Clock.Round):1,
                summonSpeedScale=Rules.waves.enabled&&Rules.waves.useProgression?WavePlanner.ProgressionSpeedScale(Rules.waves,Clock.Phase==RoundPhase.Build||Clock.Phase==RoundPhase.Rest?Clock.Round+1:Clock.Round):1,
                maxLives=Rules.startingLives,towerPrice=Rules.towerPrice,raisePrice=Rules.raisePrice,refreshPrice=Rules.refreshPrice,summonPrice=orcOffer.price,
                players=Boards.Select((b,i)=>new PlayerSummary{id=i,name=Bots[i]?"Bot "+(i+1):"Player "+(i+1),bot=Bots[i],eliminated=b.Eliminated,income=b.Income,gold=b.Gold,lives=b.Lives,target=Targets[i],
                    incoming=Array.IndexOf(Targets,i),queued=b.Queued,towers=b.Towers.Count(t=>t),minions=b.Minions.Count,pendingSpawns=b.PendingSpawns,justicarAffinity=b.JusticarAffinity,unlockedJusticarAffinity=b.UnlockedJusticarAffinity}).ToArray()};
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
                if(board.HexBoxPending)
                {
                    if(board.PendingHexPiece<0)
                    {
                        int choice=board.HexBoxChoices.Where(board.HasHexPiecePlacement).DefaultIfEmpty(-1).First();
                        if(choice>=0)engine.Execute(player,new PlayerCommand{kind=CommandKind.ChooseHexPiece,offer=choice});
                    }
                    else
                    {
                        int anchor=Enumerable.Range(0,board.Heights.Length).Where(c=>board.CanPlaceHexPiece(c)).DefaultIfEmpty(-1).First();
                        if(anchor>=0){var at=board.Definition.Cells[anchor];engine.Execute(player,new PlayerCommand{kind=CommandKind.PlaceHexPiece,x=at.x,y=at.y});}
                    }
                    return;
                }
                for(int offer=0;offer<board.Offers.Length;offer++)if(!board.Sold[offer]&&board.Offers[offer]!=OfferKind.RaiseHex)
                    for(int cell=0;cell<board.Heights.Length;cell++)if(board.CanApplyOffer(offer,cell)&&engine.Execute(player,Buy(offer,board.Definition.Cells[cell])))return;
                if((board.HexBoxesOpened==0||!Enumerable.Range(0,board.Heights.Length).Any(board.CanBuild))&&board.Gold>=board.HexBoxPrice&&engine.Execute(player,new PlayerCommand{kind=CommandKind.OpenHexBox}))return;
                if(board.Sold.All(s=>s)&&engine.Execute(player,new PlayerCommand{kind=CommandKind.Refresh}))return;
            }
            if(board.Towers.Any(t=>t)||!engine.CanBuild)
            {
                var choices=engine.SummonIds.Where(id=>{var offer=engine.SummonOffer(id);return offer.enabled&&offer.unlockWave<=engine.Clock.Round&&offer.price<=board.Gold;}).ToArray();
                if(choices.Length>0)engine.Execute(player,new PlayerCommand{kind=CommandKind.Summon,count=1,monsterId=choices[random.Next(choices.Length)]});
            }
        }
        private static PlayerCommand Buy(int offer,BoardDefinition.Cell cell)=>new PlayerCommand{kind=CommandKind.Buy,offer=offer,x=cell.x,y=cell.y};
    }
}
