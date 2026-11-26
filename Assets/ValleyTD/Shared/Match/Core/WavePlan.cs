using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValleyTD.Match
{
    public enum StageRoundKind { Attack, Gift, Boss, Portal }
    public enum StageReward { None, HexBox }
    [Serializable] public sealed class StageRound
    {
        public StageRoundKind kind;
        [Min(1)] public int wave=1;
        [Min(1)] public float seconds=30;
        [Tooltip("Preparation time between rounds.")] [Min(1)] public float buildSeconds=8;
        public StageReward reward;
        [Min(0)] public int rewardCount=1;
        [Min(1)] public float healthMultiplier=1;
        [Min(1)] public float visualScale=1;
        public StageRound Copy()=>(StageRound)MemberwiseClone();
    }
    [Serializable] public sealed class MatchStage
    {
        public string name;
        public StageRound[] rounds=Array.Empty<StageRound>();
        public MatchStage Copy()=>new MatchStage{name=name,rounds=rounds.Select(r=>r.Copy()).ToArray()};
    }
    [Serializable] public sealed class WaveGroup
    {
        public string monsterId;
        public int count;
        public WaveGroup Copy()=>(WaveGroup)MemberwiseClone();
    }
    [Serializable] public sealed class WaveRecipe
    {
        public WaveGroup[] groups=Array.Empty<WaveGroup>();
        public WaveRecipe Copy()=>new WaveRecipe{groups=groups.Select(g=>g.Copy()).ToArray()};
    }
    [Serializable] public sealed class WaveSettings
    {
        public bool enabled;
        public bool useStages;
        public MatchStage[] stages=Array.Empty<MatchStage>();
        public StageRound RoundAt(int round)
        {
            if(!useStages||round<1)return null;
            foreach(var stage in stages){if(round<=stage.rounds.Length)return stage.rounds[round-1];round-=stage.rounds.Length;}
            return null;
        }
        public int TotalRounds=>stages.Sum(s=>s.rounds.Length);
        public int StageNumber(int round){int n=1;foreach(var stage in stages){if(round<=stage.rounds.Length)return n;round-=stage.rounds.Length;n++;}return stages.Length;}
        public int StageSlot(int round){foreach(var stage in stages){if(round<=stage.rounds.Length)return Math.Max(1,round);round-=stage.rounds.Length;}return 1;}

        public int baseBudget=170,maxUnits=256,maxConsecutive=1;
        public float budgetGrowth=.35f,spawnJitter=.1f,compositionVariation=.05f;
        public bool useProgression;
        public float spawnWindowSeconds=20, endlessCountGrowth=.12f;
        public int progressionPackSize=12;
        public int progressionUnitCap=192;
        public float healthGrowthPerWave=.08f,speedGrowthPerWave=.005f;
        public float packReleaseSeconds=.6f;
        public float progressionStatGrowthMultiplier;
        public WaveRecipe[] progression=Array.Empty<WaveRecipe>();
        public WaveSettings Copy(){var copy=(WaveSettings)MemberwiseClone();copy.progression=progression?.Select(r=>r.Copy()).ToArray();copy.stages=stages?.Select(s=>s.Copy()).ToArray();return copy;}
        static bool FinitePositive(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&v>0;
        public void Validate()
        {
            if(useStages&&(stages==null||stages.Length!=5||stages.Any(s=>s==null||s.rounds==null||s.rounds.Length==0||s.rounds.Any(r=>r==null||!Enum.IsDefined(typeof(StageRoundKind),r.kind)||!Enum.IsDefined(typeof(StageReward),r.reward)||r.rewardCount<0||r.rewardCount>100||!FinitePositive(r.seconds)||!FinitePositive(r.buildSeconds)||!FinitePositive(r.healthMultiplier)||!FinitePositive(r.visualScale)||r.visualScale>100||r.healthMultiplier>1000000||r.seconds>3600||r.buildSeconds>3600||r.wave<1||r.wave>(progression?.Length??0)))))
                throw new ArgumentException("Configure five stages with valid rounds, recipe numbers, timings and multipliers.");
            if(baseBudget<1||baseBudget>1000000||maxUnits<1||maxUnits>4096||maxConsecutive<1||maxConsecutive>100||
                float.IsNaN(budgetGrowth)||float.IsInfinity(budgetGrowth)||budgetGrowth<0||budgetGrowth>2||
                float.IsNaN(spawnJitter)||spawnJitter<0||spawnJitter>.45f||float.IsNaN(compositionVariation)||compositionVariation<0||compositionVariation>1)
                throw new ArgumentException("Invalid wave budget, growth, unit cap or jitter.");
            if(float.IsNaN(spawnWindowSeconds)||float.IsInfinity(spawnWindowSeconds)||spawnWindowSeconds<=0||
                float.IsNaN(endlessCountGrowth)||float.IsInfinity(endlessCountGrowth)||endlessCountGrowth<0||endlessCountGrowth>1||
                float.IsNaN(progressionStatGrowthMultiplier)||progressionStatGrowthMultiplier<0||progressionStatGrowthMultiplier>1)
                throw new ArgumentException("Invalid spawn window or endless count growth.");
            if(useProgression&&(progression==null||progression.Length==0||progression.Any(r=>r==null||r.groups==null||r.groups.Length==0||
                r.groups.Any(g=>g==null||string.IsNullOrEmpty(g.monsterId)||g.count<1||g.count>4096))))
                throw new ArgumentException("Wave progression requires valid creature groups.");
            if(progressionUnitCap<1||progressionUnitCap>4096||float.IsNaN(healthGrowthPerWave)||float.IsInfinity(healthGrowthPerWave)||healthGrowthPerWave<0||healthGrowthPerWave>1||float.IsNaN(speedGrowthPerWave)||float.IsInfinity(speedGrowthPerWave)||speedGrowthPerWave<0||speedGrowthPerWave>1)throw new ArgumentException("Invalid endless wave limits.");
            if(progressionPackSize<1||progressionPackSize>64||float.IsNaN(packReleaseSeconds)||float.IsInfinity(packReleaseSeconds)||packReleaseSeconds<=0)
                throw new ArgumentException("Invalid wave pack size or release time.");
        }
    }
    [Serializable] public sealed class MonsterWaveProfile
    {
        public bool enabled=true;
        public int threatCost=10,unlockWave=1,weight=1;
        public MonsterWaveProfile Copy()=>(MonsterWaveProfile)MemberwiseClone();
    }
    [Serializable] public sealed class WaveSpawn { public string monsterId; public float at; public int cost; }
    [Serializable] public sealed class WavePlan
    {
        public int round,seed,budget,spent;
        public bool capped;
        public WaveSpawn[] spawns;
    }
    public static class WavePlanner
    {
        public static WavePlan Generate(MonsterCatalog catalog,WaveSettings settings,int seed,int round,float duration)
        {
            settings.Validate();
            if(round<1||round>1000||duration<=0||float.IsNaN(duration)||float.IsInfinity(duration))throw new ArgumentException("Invalid wave round/duration.");
            if(settings.useProgression)return GenerateProgression(catalog,settings,seed,round,duration);
            double raw=settings.baseBudget*Math.Pow(1+settings.budgetGrowth,round-1);
            if(raw>1000000)throw new ArgumentException("Wave budget exceeds 1,000,000; reduce growth or start wave.");
            var plan=new WavePlan{round=round,seed=seed,budget=(int)Math.Round(raw,MidpointRounding.AwayFromZero)};
            var entries=new List<(MonsterDefinition monster,int cost)>();
            foreach(var id in catalog.Ids)
            {
                catalog.TryGet(id,out var m);if(!m.wave.enabled||m.wave.unlockWave>round)continue;
                // Price the actual spawn strength, including type-specific HP/speed growth.
                double hp=Math.Max(1,Mathf.RoundToInt(m.stats.health*Mathf.Pow(1+m.stats.healthGrowthPerWave,round-1)))/(double)m.stats.health;
                double speed=Math.Pow(1+m.stats.speedGrowthPerWave,round-1);
                double cost=Math.Ceiling(m.wave.threatCost*hp*speed);
                if(cost<=plan.budget)entries.Add((m,(int)cost));
            }
            if(entries.Count==0)throw new ArgumentException("No unlocked monster fits this wave budget.");
            var random=new System.Random(unchecked(seed*73856093 ^ round*19349663 ^ 83492791));
            var chosen=new List<WaveSpawn>();
            var spentByType=entries.ToDictionary(e=>e.monster.id,e=>0);
            int totalWeight=entries.Sum(e=>e.monster.wave.weight);
            while(chosen.Count<settings.maxUnits)
            {
                var affordable=entries.Where(e=>e.cost<=plan.budget-plan.spent&&
                    spentByType[e.monster.id]+e.cost<=Math.Ceiling(plan.budget*(e.monster.wave.weight/(double)totalWeight+settings.compositionVariation))).ToArray();
                // For a tiny budget a single expensive species may exceed its share by itself.
                if(affordable.Length==0&&chosen.Count==0)affordable=entries.Where(e=>e.cost<=plan.budget).ToArray();
                if(affordable.Length==0)break;
                if(chosen.Count>=settings.maxConsecutive)
                {
                    string last=chosen[chosen.Count-1].monsterId;
                    bool streak=true;for(int n=chosen.Count-settings.maxConsecutive;n<chosen.Count;n++)if(chosen[n].monsterId!=last)streak=false;
                    var other=affordable.Where(e=>e.monster.id!=last).ToArray();
                    if(streak&&other.Length>0)affordable=other;
                }
                int total=affordable.Sum(e=>e.monster.wave.weight),pick=random.Next(total);
                var selected=affordable[0];
                foreach(var entry in affordable){pick-=entry.monster.wave.weight;if(pick<0){selected=entry;break;}}
                chosen.Add(new WaveSpawn{monsterId=selected.monster.id,cost=selected.cost});plan.spent+=selected.cost;spentByType[selected.monster.id]+=selected.cost;
            }
            plan.capped=chosen.Count==settings.maxUnits&&entries.Any(e=>e.cost<=plan.budget-plan.spent);
            float slot=duration/chosen.Count;
            for(int i=0;i<chosen.Count;i++)chosen[i].at=i==0?0:(i+(float)(random.NextDouble()*2-1)*settings.spawnJitter)*slot;
            plan.spawns=chosen.ToArray();return plan;
        }
        public static float ProgressionHealthScale(WaveSettings settings,int round)
        {
            return (float)Math.Min(1000000d,Math.Pow(1+settings.healthGrowthPerWave,Math.Max(0,round-1)));
        }
        public static float ProgressionSpeedScale(WaveSettings settings,int round)=>1+settings.speedGrowthPerWave*Math.Max(0,round-1);
        private static WavePlan GenerateProgression(MonsterCatalog catalog,WaveSettings settings,int seed,int round,float duration)
        {
            // After the authored opening, repeat its final five recipes with steadily growing totals.
            int length=settings.progression.Length,cycle=Math.Min(5,length);
            int index=round<=length?round-1:length-cycle+(round-length-1)%cycle;
            var groups=settings.progression[index].groups;
            foreach(var group in groups)
                if(!catalog.TryGet(group.monsterId,out _))throw new ArgumentException("Unknown progression creature: "+group.monsterId);
            long baseline=groups.Sum(g=>(long)g.count);
            long last=settings.progression[length-1].groups.Sum(g=>(long)g.count);
            double requested=round<=length?baseline:last*Math.Pow(1+settings.endlessCountGrowth,round-length);
            int cap=Math.Min(settings.maxUnits,settings.progressionUnitCap);
            bool capped=requested>cap;
            int total=(int)Math.Min(cap,Math.Round(requested,MidpointRounding.AwayFromZero));
            var counts=groups.Select(g=>(int)Math.Floor(total*g.count/(double)baseline)).ToArray();
            var fractions=Enumerable.Range(0,groups.Length).OrderByDescending(i=>total*groups[i].count/(double)baseline-counts[i]).ToArray();
            for(int i=0,remainder=total-counts.Sum();i<remainder;i++)counts[fractions[i]]++;
            var chosen=new List<WaveSpawn>(total);
            for(int i=0;i<groups.Length;i++)for(int n=0;n<counts[i];n++)chosen.Add(new WaveSpawn{monsterId=groups[i].monsterId});
            var random=new System.Random(unchecked(seed*73856093 ^ round*19349663 ^ 83492791));
            // Shuffle only the order: each seed retains the same creature counts and strength.
            for(int i=chosen.Count-1;i>0;i--){int other=random.Next(i+1);var temp=chosen[i];chosen[i]=chosen[other];chosen[other]=temp;}
            int packs=(total+settings.progressionPackSize-1)/settings.progressionPackSize;
            float period=Math.Min(duration,settings.spawnWindowSeconds)/packs;
            float slot=Math.Min(settings.packReleaseSeconds,period*.6f)/settings.progressionPackSize;
            for(int i=0;i<chosen.Count;i++)
            {
                int pack=i/settings.progressionPackSize,member=i%settings.progressionPackSize;
                chosen[i].at=i==0?0:pack*period+(member+(float)(random.NextDouble()*2-1)*settings.spawnJitter)*slot;
            }
            return new WavePlan{round=round,seed=seed,capped=capped,spawns=chosen.ToArray()};
        }
    }
}
