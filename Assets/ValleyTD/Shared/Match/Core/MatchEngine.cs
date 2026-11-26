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
        public int id,attacker,cell,next=-1,previousCell=-1,hp=50,maxHp=50;
        public float visualScale=1;
        public float speed=.9f,slowMultiplier=1,slowRemaining;
        public float MovementSpeed=>speed*(slowRemaining>0?slowMultiplier:1);
        public float groundRadius=.14f,lane;
        public float laneDecisionRemaining;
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
        public int id,targetId,range;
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
        public const float RaiseHeightIncrement = 0.8f;
        public readonly BoardDefinition Definition;
        public int SpawnCell { get; private set; }
        public int GoalCell { get; private set; }
        public int IncomingPortal { get; private set; }=-1;
        public int OutgoingPortal { get; private set; }=-1;
        public readonly float[] Heights;
        public readonly bool[] Towers,Sold=new bool[TowerStats.OfferCount];
        public readonly TowerKind[] TowerKinds;
        public readonly OfferKind[] Offers=new OfferKind[TowerStats.OfferCount];
        public readonly List<SimMinion> Minions=new List<SimMinion>();
        public readonly List<SimShot> Shots=new List<SimShot>();
        public const int FeedbackCapacity=128;
        public readonly List<KillFeedback> RecentKills=new List<KillFeedback>();
        public bool AllowNewSpawns {get;internal set;}=true;
        public bool RelayEscapes {get;internal set;}
        public readonly List<PortalTraveller> EscapedUnits=new List<PortalTraveller>();
        private int killFeedbackSequence;
        public int IncomePayments {get;private set;}
        public int LastIncomePayment {get;private set;}
        public int SummonPurchases {get;private set;}
        public string LastPurchasedMonster {get;private set;}
        public int Gold,Lives,Income;
        public bool IgnoreZeroLives {get;internal set;}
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
        public void AddIncome(int amount){if(amount>0){IncomePayments++;LastIncomePayment=amount;}Gold+=amount;Emit("income","round",amount);}
        public void PaySummon(int price,int count,string monsterId="orc",bool combat=false,int target=-1,int incomeGain=0)
        {
            SummonPurchases+=count;LastPurchasedMonster=monsterId;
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
            Definition=definition;SpawnCell=definition.Spawn;GoalCell=definition.Goal;this.rules=rules;random=new System.Random(seed);Gold=rules.startingGold;Lives=rules.startingLives;Income=rules.roundIncome;
            Heights=definition.Cells.Select(c=>c.height).ToArray();Towers=definition.Cells.Select(c=>c.tower).ToArray();TowerKinds=definition.Cells.Select(c=>c.towerKind).ToArray();cooldown=new float[Heights.Length];
            BeamTargets=new int[Heights.Length];BeamEnds=new Vector3[Heights.Length];laserLocks=new SimMinion[Heights.Length];
            Distances=Flow(-1);if(Distances[definition.Spawn]<0)throw new ArgumentException("The map has no route from spawn to goal.");RebuildHordeRoute();InitializeProgression();InitializeMaze();OpeningRaisesRemaining=0;GrantGift();Roll();
        }
        private bool Walkable(int cell,int blocked)=>cell!=blocked&&!Towers[cell]&&(!Definition.Cells[cell].river||Definition.Cells[cell].crossing)&&Mathf.Approximately(Heights[cell],1f);
        private int[] Flow(int blocked)
        {
            int[] distances=Enumerable.Repeat(-1,Heights.Length).ToArray();search.Clear();
            if(!Walkable(GoalCell,blocked))return distances;
            distances[GoalCell]=0;search.Enqueue(GoalCell);
            while(search.Count>0){int cell=search.Dequeue();foreach(int next in Definition.Neighbours[cell])if(distances[next]<0&&Walkable(next,blocked)){distances[next]=distances[cell]+1;search.Enqueue(next);}}
            return distances;
        }
        public void Eliminate()
        {
            if(IgnoreZeroLives)return;
            Eliminated=true;Lives=0;
            foreach(var m in Minions)UnindexCrowd(m);
            Minions.Clear();waitingToEnter.Clear();priorityToEnter.Clear();
            foreach (var shot in Shots)
            {
                shot.trackingTarget = null;
                shotPool.Push(shot);
            }
            Shots.Clear();
            illumination.Clear();
            Array.Clear(BeamTargets,0,BeamTargets.Length);Array.Clear(laserLocks,0,laserLocks.Length);
        }
        public bool CanRaise(int cell)
        {
            if(cell<0||cell>=Heights.Length||Definition.Cells[cell].river||cell==SpawnCell||cell==GoalCell||(!Definition.FixedPortalRoute&&Definition.Portals.Contains(cell))||Heights[cell]>=1000)return false;
            if(Minions.Any(m=>m.cell==cell||m.next==cell||TouchesHex(m.position,cell,m.groundRadius)))return false;
            if(!Mathf.Approximately(Heights[cell],1f))return true;
            int[] proposed=Flow(cell);return proposed[SpawnCell]>=0&&(Definition.FixedPortalRoute||Definition.Portals.All(p=>proposed[p]>=0))&&Minions.All(m=>proposed[m.cell]>=0&&(m.next<0||proposed[m.next]>=0));
        }
        public bool CanBuild(int cell)=>cell>=0&&cell<Heights.Length&&!Definition.Cells[cell].river&&Heights[cell]>1.01f&&!Towers[cell];
        public bool Buy(int offer,int cell)
        {
            if(offer>=0&&offer<Offers.Length&&Offers[offer]==OfferKind.HexBox)
            {if(Sold[offer]||PendingHexPiece>=0||!BuyHexBox())return false;Sold[offer]=true;return true;}
            if(offer>=0&&offer<Offers.Length&&IsShard(Offers[offer]))
            {
                if(!OfferUsable(Offers[offer])||Sold[offer]||Gold<OfferPrice(Offers[offer]))return false;
                int trait=ShardTrait(Offers[offer]);if(TraitShards[trait]==int.MaxValue)return false;
                Gold-=OfferPrice(Offers[offer]);TraitShards[trait]++;Sold[offer]=true;Emit("purchase",Offers[offer].ToString(),-OfferPrice(Offers[offer]));return true;
            }
            if(!CanApplyOffer(offer,cell))return false;
            int price=OfferPrice(Offers[offer]);var form=Progression.Card(Offers[offer]);
            if(form!=null)ApplyProgression(form,cell);
            else
            if(Offers[offer]!=OfferKind.RaiseHex){if(!CanBuild(cell))return false;Towers[cell]=true;TowerKinds[cell]=TowerStats.FromOffer(Offers[offer]);}
            else{if(!CanRaise(cell))return false;Heights[cell]+=RaiseHeightIncrement;Distances=Flow(-1);RebuildHordeRoute();RouteRevision++;}
            Gold-=price;Sold[offer]=true;Emit("purchase",Offers[offer]==OfferKind.RaiseHex?"raise":Offers[offer].ToString(),-price);
            if(OpeningRaisesRemaining>0){OpeningRaisesRemaining--;if(OpeningRaisesRemaining==0){Roll();Emit("opening-complete","free-refresh",0);}}
            return true;
        }
        public bool Refresh(){if(GiftBlocking||PendingHexPiece>=0||Gold<rules.refreshPrice)return false;Gold-=rules.refreshPrice;Roll();Emit("purchase","refresh",-rules.refreshPrice);return true;}
        private void Roll()
        {
            var baseCards=Progression.forms.Where(f=>TowerProgressionSettings.IsBaseCard(f.card)).Select(f=>f.card).ToList();
            // Reserve one slot for finished towers, shards and hex offers.
            var starters=baseCards.OrderBy(_=>random.Next()).Take(Offers.Length-1).ToList();
            var extras=new[]{OfferKind.SunspireBeacon,OfferKind.SanctuaryOfGrace,OfferKind.FangBallista,OfferKind.FalconRoost,OfferKind.SpiralTotem,OfferKind.SporeMortar,OfferKind.ScraplingBoomcannon,OfferKind.ScraplingSawspitter};
            if(starters.Count<Offers.Length)starters.Add(extras[random.Next(extras.Length)]);
            var shardTraits=Enumerable.Range(0,TowerStats.TraitCount).Where(t=>UnlockedAffinities[t]>=10).ToArray();
            if(shardTraits.Length>0&&random.NextDouble()<.2)starters[starters.Count-1]=ShardCard(shardTraits[random.Next(shardTraits.Length)]);
            if(!MazeRules.enabled&&random.NextDouble()<.45)starters[starters.Count-1]=OfferKind.HexBox;
            if(!MazeRules.enabled&&random.NextDouble()<HexPieces.SingleHexShopChance)starters[starters.Count-1]=OfferKind.RaiseHex;
            while(starters.Count<Offers.Length)starters.Add(baseCards[random.Next(baseCards.Count)]);
            for(int i=0;i<Offers.Length;i++){Sold[i]=false;Offers[i]=starters[i];}
            for(int i=Offers.Length-1;i>0;i--){int j=random.Next(i+1);var temp=Offers[i];Offers[i]=Offers[j];Offers[j]=temp;}
        }
        public SimMinion Spawn(int id,int attacker,float multiplier=1f,string monsterId="orc",int round=0,bool priority=false,bool playerAttack=false,
            int? healthOverride=null,float? speedOverride=null,float healthMultiplier=1,float visualScale=1)
        {
            if(!monsters.TryGetValue(monsterId,out var definition))throw new ArgumentException("Unknown monster ID: "+monsterId);
            var stats=definition.stats;var attack=definition.multiplayer;bool assault=playerAttack&&attack.useAttackStats;
            float growth=rules.waves.enabled&&rules.waves.useProgression?rules.waves.progressionStatGrowthMultiplier:1f;
            float hpScale=round>0?Mathf.Pow(1f+stats.healthGrowthPerWave*growth,round-1):multiplier;
            float speedScale=round>0?Mathf.Pow(1f+stats.speedGrowthPerWave*growth,round-1):multiplier;
            if(rules.waves.enabled&&rules.waves.useProgression){hpScale=WavePlanner.ProgressionHealthScale(rules.waves,round);speedScale=WavePlanner.ProgressionSpeedScale(rules.waves,round);}
            var minion=minionPool.Count>0?minionPool.Pop():new SimMinion();minion.id=id;minion.attacker=attacker;minion.cell=SpawnCell;minion.next=-1;
            minion.maxHp=healthOverride??(int)Math.Max(1,Math.Min(1000000000d,Math.Round((assault?attack.attackHealth:stats.health)*(double)hpScale)));
            minion.maxHp=(int)Math.Min(1000000000d,minion.maxHp*(double)healthMultiplier);minion.visualScale=visualScale;
            minion.hp=minion.maxHp;
            minion.speed=speedOverride??(assault?attack.attackSpeed:stats.speed)*speedScale;
            minion.slowMultiplier=1;minion.slowRemaining=0;minion.monsterId=monsterId;minion.killGold=assault?attack.attackKillGold:stats.killGold;minion.leakDamage=assault?attack.attackLeakDamage:stats.leakDamage;
            minion.spawnRound=round>0?round:CurrentRound;
            minion.position=Definition.Ground(SpawnCell);minion.yaw=0;minion.facingVelocity=Vector3.zero;minion.flockBias=Vector3.zero;minion.blockedSeconds=0;minion.rerouteCooldown=0;minion.groundRadius=stats.groundRadius;
            minion.previousCell=-1;minion.crowdOrder=Spawned++;minion.lane=0;minion.laneDecisionRemaining=0;
            (priority?priorityToEnter:waitingToEnter).Enqueue(minion);AdmitHorde();return minion;
        }
        public void Tick(float dt)
        {
            foreach(var m in Minions)m.slowRemaining=Mathf.Max(0,m.slowRemaining-dt);
            MoveHorde(dt);
            TickIllumination(dt);
            TickBlessings(dt);
            foreach(var bucket in spatial.Values){bucket.Clear();bucketPool.Push(bucket);}spatial.Clear();
            foreach(var m in Minions)
            {
                var key=Bucket(m.position);if(!spatial.TryGetValue(key,out var bucket)){bucket=bucketPool.Count>0?bucketPool.Pop():new List<SimMinion>();spatial.Add(key,bucket);}bucket.Add(m);
            }
            AdvanceShots(dt);
            for(int cell=0;cell<Towers.Length;cell++)
            {
                if(Towers[cell]&&TowerKinds[cell]==TowerKind.SunspireBeacon)continue;
                if(Towers[cell]&&Progression.Find(TowerKinds[cell])?.attack==TowerAttack.Support)continue;
                bool laser=Progression.Find(TowerKinds[cell])?.attack==TowerAttack.Beam;
                float previousCooldown=cooldown[cell];
                cooldown[cell]-=dt;
                if(!Towers[cell]){BeamTargets[cell]=0;laserLocks[cell]=null;continue;}
                if(!laser&&cooldown[cell]>.00001f)continue;
                var kind=TowerKinds[cell];var form=Progression.Find(kind);int range=AttackRange(cell),minimum=form?.minimumRange??0;float worldReach=HexRange.WorldReach(range);
                Vector3 position=Definition.Cells[cell].position;var key=Bucket(position);SimMinion target=laser?laserLocks[cell]:null;float nearest=float.PositiveInfinity;
                if(target!=null&&(target.id!=BeamTargets[cell]||target.hp<=0||!HexRange.Contains(position,target.position,range,minimum)))target=null;
                int reach=Mathf.CeilToInt(worldReach/2f);
                if(target==null)for(int x=-reach;x<=reach;x++)for(int y=-reach;y<=reach;y++)if(spatial.TryGetValue(key+new Vector2Int(x,y),out var bucket))foreach(var m in bucket)
                {float dx=m.position.x-position.x,dz=m.position.z-position.z,distance=dx*dx+dz*dz;if(m.hp>0&&HexRange.Contains(position,m.position,range,minimum)&&distance<=nearest){target=m;nearest=distance;}}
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
                    end=new Vector3(position.x+direction.x*worldReach,target.position.y+.3f,position.z+direction.y*worldReach);
                }
                if (attack != TowerAttack.Splash && attack != TowerAttack.Pierce)
                    Damage(target, attackDamage, cell, form);
                float interval=AttackInterval(cell);
                // Carry tick overshoot for the aura so +20% remains +20% at the normal .1s tick.
                cooldown[cell]=laser||InfluenceSpeedBonus(cell)>0&&previousCooldown>0?cooldown[cell]+interval:interval;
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
            shot.range = AttackRange(sourceCell);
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
                        if (victim.hp > 0 && HexRange.Contains(Definition.Cells[shot.sourceCell].position,victim.position,shot.range) && along >= start && along <= end && Mathf.Abs(across) <= width &&
                            shot.hits.Add(victim.id))
                            Damage(victim, shot.damage, shot.sourceCell, shot.form);
                    }
        }
        private static Vector2Int Bucket(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/2f),Mathf.FloorToInt(p.z/2f));
        private static float FlatDistanceSquared(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
        private void Damage(SimMinion victim,int amount,int sourceCell,TowerFormDefinition form=null)
        {
            if(victim.hp<=0)return;
            amount=Mathf.RoundToInt(amount*IlluminationDamageMultiplier(victim.position,sourceCell));
            if(form!=null&&form.slowMultiplier<1){victim.slowMultiplier=victim.slowRemaining>0?Mathf.Min(victim.slowMultiplier,form.slowMultiplier):form.slowMultiplier;victim.slowRemaining=Mathf.Max(victim.slowRemaining,form.slowDuration);}
            int applied=Mathf.Min(victim.hp,amount);
            victim.hp=Mathf.Max(0,victim.hp-amount);
            if(applied>0)TowerDamageApplied?.Invoke(sourceCell,applied,victim.hp==0);
            if(victim.hp==0){if(RecentKills.Count==FeedbackCapacity)RecentKills.RemoveAt(0);RecentKills.Add(new KillFeedback{sequence=++killFeedbackSequence,amount=victim.killGold,position=victim.position,size=victim.visualScale});Gold+=victim.killGold;Emit("kill",victim.attacker<0?"computer":"player",victim.killGold,victim);}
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
            for(int i=0;i<bots.Length;i++){Boards[i]=new BoardSimulation(definition,Rules,unchecked(Rules.seed+i*7919),catalog){BoardId=i,CurrentRound=startRound-1,IgnoreZeroLives=Rules.keepPlayersAliveForTesting||Rules.keepBotsAliveForTesting&&bots[i],RelayEscapes=bots.Length>1};if(bots[i])agents[i]=new BotAgent(unchecked(Rules.seed+i*3571));}
            Clock=new PhaseClock(Rules,startRound);UpdateSpawnWindow();Clock.Changed+=phase=>
            {
                UpdateSpawnWindow();
                if(definition.Portals.Length==6&&phase==RoundPhase.PortalRotation)RotateTargets();
                foreach(var b in Boards){b.CurrentRound=Clock.Round;b.EventTime=Clock.Elapsed;}

                if(phase==RoundPhase.Rest)
                    foreach(var b in Boards)if(!b.Eliminated&&(b.Lives>0||b.IgnoreZeroLives))b.AddIncome(b.Income);
                if(phase==RoundPhase.Combat)foreach(var b in Boards){b.WaveTimer=0;b.WaveSpawnIndex=0;b.PlannedSendTimer=0;b.PlannedSendInterval=Rules.combatSeconds/Math.Max(1,b.SavedSummons);}
                if(phase==RoundPhase.Combat)
                {
                    combatElapsed=0;plannedSpawn=0;var entry=Clock.Entry;
                    if(entry!=null&&entry.reward==StageReward.HexBox)foreach(var b in Boards)b.GrantGift(entry.rewardCount);
                    CurrentWave=entry!=null&&(entry.kind==StageRoundKind.Gift)?new WavePlan{spawns=Array.Empty<WaveSpawn>()}:
                        entry!=null&&entry.kind==StageRoundKind.Boss?new WavePlan{spawns=new[]{new WaveSpawn{monsterId="orc"}}}:
                        Rules.waves.enabled?WavePlanner.Generate(catalog,Rules.waves,Rules.seed,entry?.wave??Clock.Round,entry?.seconds??Rules.combatSeconds):null;
                }
            };
            if(Rules.waves.useStages&&Clock.Round==0)CurrentWave=new WavePlan{spawns=Array.Empty<WaveSpawn>()};
            UpdatePortalRoutes();
        }
        private void UpdateSpawnWindow()
        {
            bool open=Clock.Phase==RoundPhase.Combat&&(!Rules.waves.useStages||Clock.Entry?.kind==StageRoundKind.Attack||Clock.Entry?.kind==StageRoundKind.Boss);
            foreach(var board in Boards)board.AllowNewSpawns=open;
        }
        private void UpdatePortalRoutes()
        {
            for(int i=0;i<Boards.Length;i++)
            {
                if(Boards[i].Definition.Portals.Length!=6||Boards[i].Eliminated)continue;
                if(Boards[i].Definition.FixedPortalRoute)
                {
                    if(Boards[i].IncomingPortal<0)Boards[i].SetPortalRoute(3,1);
                    continue;
                }
                int slot=PortalRingLayout.SlotForPlayer(i,Targets,Clock.Round);
                int entrance=PortalRingLayout.Incoming(slot);
                int exit=PortalRingLayout.Outgoing(slot);
                Boards[i].SetPortalRoute(entrance,exit);
            }
        }
        private void RotateTargets()
        {
            var active=Enumerable.Range(0,Boards.Length).Where(i=>!Boards[i].Eliminated).ToArray();
            Targets=Enumerable.Repeat(-1,Boards.Length).ToArray();
            if(active.Length<2){UpdatePortalRoutes();return;}
            var links=planner.Next(active.Length);
            for(int n=0;n<active.Length;n++)Targets[active[n]]=active[links[n]];
            if(Rules.waves.useStages&&Clock.Round==0)CurrentWave=new WavePlan{spawns=Array.Empty<WaveSpawn>()};
            UpdatePortalRoutes();
        }
        public System.Collections.Generic.IReadOnlyList<string> SummonIds=>waveTypes;
        public bool CanBuild=>!Finished;
        public float OrcMultiplier=>Mathf.Pow(1f+Rules.orcGrowthPerRound,Mathf.Max(0,Clock.Round-1));
        public void EnableBot(int player)
        {
            if(player<0||player>=Boards.Length)return;Bots[player]=true;Boards[player].IgnoreZeroLives=Rules.keepPlayersAliveForTesting||Rules.keepBotsAliveForTesting;
            if(agents[player]==null)agents[player]=new BotAgent(unchecked(Rules.seed+player*3571));
        }
        public bool Execute(int player,PlayerCommand command)
        {
            if(Finished||player<0||player>=Boards.Length||command==null||Boards[player].Eliminated||Boards[player].Lives<=0&&!Boards[player].IgnoreZeroLives)return false;var board=Boards[player];
            if(board.GiftBlocking&&command.kind!=CommandKind.OpenGift&&command.kind!=CommandKind.PlaceHexPiece&&command.kind!=CommandKind.ChooseGiftPiece)return false;
            if(board.PendingHexPiece>=0&&command.kind!=CommandKind.PlaceHexPiece&&command.kind!=CommandKind.ReturnHexPiece)return false;
            switch(command.kind)
            {
                case CommandKind.BuyPlaceNormalHex:return CanBuild&&board.BuyPlaceNormalHex(board.Definition.Index(command.x,command.y));
                case CommandKind.BuyNormalHex:return CanBuild&&board.BuyNormalHex();
                case CommandKind.PlaceInventoryItem:return CanBuild&&board.PlaceInventory(command.offer,board.Definition.Index(command.x,command.y));
                case CommandKind.ChooseGiftPiece:return CanBuild&&board.ChooseGiftPiece(command.offer);
                case CommandKind.Buy:return CanBuild&&board.Buy(command.offer,board.Definition.Index(command.x,command.y));
                case CommandKind.Upgrade:return CanBuild&&board.Upgrade(board.Definition.Index(command.x,command.y),command.offer);
                case CommandKind.Refresh:return CanBuild&&board.Refresh();
                case CommandKind.StoreHexPiece:return CanBuild&&board.StoreHexPiece(command.offer);
                case CommandKind.EquipHexPiece:return CanBuild&&board.EquipHexPiece(command.offer);
                case CommandKind.ReturnHexPiece:return CanBuild&&board.ReturnHexPiece();
                case CommandKind.OpenGift:return CanBuild&&board.OpenGift();
                case CommandKind.ClaimGift:return CanBuild&&board.ClaimGift();
                case CommandKind.OpenHexBox:return CanBuild&&board.OpenHexBox();
                case CommandKind.ChooseHexPiece:return CanBuild&&board.ChooseHexPiece(command.offer);
                case CommandKind.PlaceHexPiece:return CanBuild&&board.PlaceHexPiece(board.Definition.Index(command.x,command.y));
                case CommandKind.Summon:
                    if(!CanBuild||Clock.Phase!=RoundPhase.Combat||Rules.waves.useStages&&Clock.Entry.kind!=StageRoundKind.Attack&&Clock.Entry.kind!=StageRoundKind.Boss||command.count<1||command.count>20||board.Queued>1000-command.count)return false;
                    string monsterId=string.IsNullOrEmpty(command.monsterId)?"orc":command.monsterId;
                    if(!waveTypes.Contains(monsterId))return false;
                    int target=Boards.Length==1?player:Targets[player];
                    if(target<0||Boards[target].Eliminated||Boards[target].Lives<=0&&!Boards[target].IgnoreZeroLives)return false;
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
            if(order.target>=0&&!Boards[order.target].Eliminated&&(Boards[order.target].Lives>0||Boards[order.target].IgnoreZeroLives))
                Boards[order.target].Spawn(++minionId,board.BoardId,multiplier,order.monsterId,Clock.Round,priority,true);
        }
        public void Tick(float dt)
        {
            if(Finished)return;
            // Reapply from authoritative rules, including bots enabled after match startup.
            for(int i=0;i<Boards.Length;i++)Boards[i].IgnoreZeroLives=Rules.keepPlayersAliveForTesting||Rules.keepBotsAliveForTesting&&Bots[i];
            var previousPhase=Clock.Phase;
            // Attacks run on a fixed schedule. Surviving enemies carry into Preparation and later waves.
            bool giftRound=Rules.waves.useStages&&Clock.Phase==RoundPhase.Combat&&Clock.Entry?.kind==StageRoundKind.Gift;
            bool hold=giftRound&&Boards.Any(b=>!b.Eliminated&&(b.GiftsClaimed<b.GiftsGranted||b.HexBoxPending));
            Clock.Advance(dt,hold,giftRound&&!hold);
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
                    if(!board.Eliminated&&CurrentWave!=null){for(int n=spawnFrom;n<plannedSpawn;n++)board.Spawn(++minionId,-1,1f,CurrentWave.spawns[n].monsterId,Clock.Entry?.wave??Clock.Round,healthMultiplier:Clock.Entry?.healthMultiplier??1,visualScale:Clock.Entry?.visualScale??1);}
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
            if(Rules.waves.useStages&&(Clock.Complete||Boards.All(b=>b.Eliminated||b.Lives<=0&&!b.IgnoreZeroLives)))
            {foreach(var board in Boards)if(board.Lives<=0&&!board.Eliminated&&!board.IgnoreZeroLives)board.Eliminate();Finished=true;Winner=Clock.Complete?Enumerable.Range(0,Boards.Length).Where(i=>!Boards[i].Eliminated&&(Boards[i].Lives>0||Boards[i].IgnoreZeroLives)).OrderByDescending(i=>Boards[i].Lives).ThenByDescending(i=>Boards[i].Gold).ThenBy(i=>i).DefaultIfEmpty(-1).First():-1;}
            if(Boards.Length>1)
            {
                foreach(var board in Boards)if(!board.Eliminated&&board.Lives<=0&&!board.IgnoreZeroLives)board.Eliminate();
                var survivors=Enumerable.Range(0,Boards.Length).Where(i=>!Boards[i].Eliminated).ToArray();
                if(survivors.Length<=1){Finished=true;Winner=survivors.Length==1?survivors[0]:-1;}
            }
            TransferEscapedUnits();
            if(previousPhase==RoundPhase.Combat&&Clock.Phase==RoundPhase.Rest&&Boards.Length>1&&!Finished&&Boards[0].Definition.Portals.Length==0)RotateTargets();
            if(Clock.Phase==RoundPhase.Combat)combatElapsed+=dt;
        }
        private void TransferEscapedUnits()
        {
            foreach(var source in Boards)
            {
                if(!Finished&&Boards.Length>1)
                {
                    int target=Targets[source.BoardId],steps=0;
                    while(target>=0&&target!=source.BoardId&&Boards[target].Eliminated&&steps++<Boards.Length)target=Targets[target];
                    if(target>=0&&target!=source.BoardId&&!Boards[target].Eliminated)
                        foreach(var unit in source.EscapedUnits)
                        {
                            var continued=Boards[target].Spawn(++minionId,unit.attacker,monsterId:unit.monsterId,round:unit.spawnRound,healthOverride:unit.maxHp,speedOverride:unit.speed,visualScale:unit.visualScale);
                            continued.hp=unit.hp;continued.killGold=unit.killGold;continued.leakDamage=unit.leakDamage;continued.slowMultiplier=unit.slowMultiplier;continued.slowRemaining=unit.slowRemaining;
                        }
                }
                source.EscapedUnits.Clear();
            }
        }
        private float SecondsUntilNextAttack()
        {
            if(Finished)return 0;
            if(!Rules.waves.useStages)return Clock.Phase==RoundPhase.Combat?0:Clock.Remaining+(Clock.Phase==RoundPhase.PortalRotation?0:Rules.rotationSeconds);
            if(Clock.Phase==RoundPhase.Combat&&(Clock.Entry.kind==StageRoundKind.Attack||Clock.Entry.kind==StageRoundKind.Boss))return 0;
            float seconds=Clock.Remaining;
            if(Clock.Phase!=RoundPhase.Build&&Clock.Phase!=RoundPhase.Rest)seconds+=Clock.Entry.buildSeconds;
            for(int round=Clock.Round+1;round<=Rules.waves.TotalRounds;round++)
            {
                var entry=Rules.waves.RoundAt(round);
                if(entry.kind==StageRoundKind.Attack||entry.kind==StageRoundKind.Boss)return seconds;
                seconds+=entry.seconds+entry.buildSeconds;
            }
            return 0;
        }
        public MatchSummary Summary(string matchId)
        {
            var orcOffer=SummonOffer("orc");
            return new MatchSummary{completedStages=Clock.Complete,finished=Finished,winner=Winner,summonIncomeGain=orcOffer.incomeGain,staged=Rules.waves.useStages,stage=Rules.waves.StageNumber(Math.Max(1,Clock.Round)),stageSlot=Rules.waves.StageSlot(Math.Max(1,Clock.Round)),stageRounds=Rules.waves.useStages&&Clock.Round==0?new[]{StageRoundKind.Gift}:Rules.waves.useStages?Rules.waves.stages[Rules.waves.StageNumber(Math.Max(1,Clock.Round))-1].rounds.Select(r=>r.kind).ToArray():null,roundKind=Clock.Entry?.kind??StageRoundKind.Attack,matchId=matchId,phaseDuration=Clock.Duration,stageName=Rules.waves.useStages?Rules.waves.stages[Rules.waves.StageNumber(Math.Max(1,Clock.Round))-1].name:null,phase=Clock.Phase,round=Clock.Round,remaining=Clock.Remaining,elapsed=Clock.Elapsed,
                secondsUntilSummon=SecondsUntilNextAttack(),
                summonHealthScale=Rules.waves.enabled&&Rules.waves.useProgression?WavePlanner.ProgressionHealthScale(Rules.waves,Clock.Phase==RoundPhase.Build||Clock.Phase==RoundPhase.Rest?Clock.Round+1:Clock.Round):1,
                summonSpeedScale=Rules.waves.enabled&&Rules.waves.useProgression?WavePlanner.ProgressionSpeedScale(Rules.waves,Clock.Phase==RoundPhase.Build||Clock.Phase==RoundPhase.Rest?Clock.Round+1:Clock.Round):1,
                maxLives=Rules.startingLives,towerPrice=Rules.towerPrice,raisePrice=Rules.raisePrice,refreshPrice=Rules.refreshPrice,summonPrice=orcOffer.price,
                players=Boards.Select((b,i)=>new PlayerSummary{incomePayments=b.IncomePayments,lastIncomePayment=b.LastIncomePayment,summonPurchases=b.SummonPurchases,lastPurchasedMonster=b.LastPurchasedMonster,id=i,name=Bots[i]?"Bot "+(i+1):"Player "+(i+1),bot=Bots[i],eliminated=b.Eliminated,income=b.Income,gold=b.Gold,lives=b.Lives,target=Targets[i],
                    incomingPortal=b.IncomingPortal,outgoingPortal=b.OutgoingPortal,incoming=Array.IndexOf(Targets,i),queued=b.Queued,towers=b.Towers.Count(t=>t),minions=b.Minions.Count,pendingSpawns=b.PendingSpawns,justicarAffinity=b.JusticarAffinity,unlockedJusticarAffinity=b.UnlockedJusticarAffinity}).ToArray()};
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
                        if(choice>=0)engine.Execute(player,new PlayerCommand{kind=board.MazeRules.enabled?CommandKind.ChooseGiftPiece:CommandKind.ChooseHexPiece,offer=board.MazeRules.enabled?Array.IndexOf(board.HexBoxChoices,choice):choice});
                    }
                    else
                    {
                        int anchor=Enumerable.Range(0,board.Heights.Length).Where(c=>board.CanPlaceHexPiece(c)).DefaultIfEmpty(-1).First();
                        if(anchor>=0){var at=board.Definition.Cells[anchor];engine.Execute(player,new PlayerCommand{kind=CommandKind.PlaceHexPiece,x=at.x,y=at.y});}
                    }
                    return;
                }
                if(board.MazeRules.enabled)
                {
                    for(int slot=0;slot<board.Inventory.Length;slot++)if(board.Inventory[slot]!=null)
                        for(int cell=0;cell<board.Heights.Length;cell++)if(board.CanPlaceInventory(slot,cell)){var at=board.Definition.Cells[cell];engine.Execute(player,new PlayerCommand{kind=CommandKind.PlaceInventoryItem,offer=slot,x=at.x,y=at.y});return;}
                    if(!Enumerable.Range(0,board.Heights.Length).Any(board.CanBuild)&&board.Gold>=board.MazeRules.normalHexPrice)
                    {
                        if(board.MazeRules.inventoryVisible&&board.CanStoreItem(OfferKind.RaiseHex)){engine.Execute(player,new PlayerCommand{kind=CommandKind.BuyNormalHex});return;}
                        int cell=Enumerable.Range(0,board.Heights.Length).Where(board.CanBuyPlaceNormalHex).DefaultIfEmpty(-1).First();
                        if(cell>=0){var at=board.Definition.Cells[cell];engine.Execute(player,new PlayerCommand{kind=CommandKind.BuyPlaceNormalHex,x=at.x,y=at.y});return;}
                    }
                }
                for(int offer=0;offer<board.Offers.Length;offer++)if(!board.Sold[offer])
                    for(int cell=0;cell<board.Heights.Length;cell++)if(board.CanApplyOffer(offer,cell)&&engine.Execute(player,Buy(offer,board.Definition.Cells[cell])))return;
                if(board.GiftsClaimed<board.GiftsGranted){engine.Execute(player,new PlayerCommand{kind=board.MazeRules.enabled?CommandKind.OpenGift:CommandKind.ClaimGift});return;}
                if(board.HexBoxes>0&&(board.HexBoxesOpened==0||!Enumerable.Range(0,board.Heights.Length).Any(board.CanBuild))&&engine.Execute(player,new PlayerCommand{kind=CommandKind.OpenHexBox}))return;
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
