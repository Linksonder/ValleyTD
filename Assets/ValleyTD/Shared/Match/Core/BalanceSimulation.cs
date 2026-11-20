using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace ValleyTD.Match
{
    [Serializable] public sealed class BalanceTower { public int x,y;public float height=2;public TowerKind kind; }
    [Serializable] public sealed class BalanceAction
    {
        public int tick,player,x,y,count=1;
        public CommandKind kind;
        public OfferKind offerKind;
    }
    [Serializable] public sealed class BalanceScenario
    {
        public string id="basis-01";
        public int version=2,startWave=1,rounds=5,players=1,maxTicks=200000,width=8,height=6;
        public bool stopOnDeath=true;
        public int spawnX,spawnY,goalX=7,goalY=5;
        public MatchRules rules=new MatchRules();
        public BalanceTower[] towers={new BalanceTower{x=3,y=2}};
        public BoardDefinition.Cell[] cells=Array.Empty<BoardDefinition.Cell>();
        public BalanceAction[] actions=Array.Empty<BalanceAction>();
        public BoardDefinition CreateBoard()
        {
            if(string.IsNullOrWhiteSpace(id)||version<1||startWave<1||startWave>1000||rounds<1||rounds>100||players<1||players>8||maxTicks<1||maxTicks>2000000)
                throw new ArgumentException("Invalid scenario identity, waves, players or tick limit.");
            rules.Validate();
            if(rules.tickSeconds>Math.Min(Math.Min(rules.buildSeconds,rules.rotationSeconds),Math.Min(rules.combatSeconds,rules.restSeconds)))
                throw new ArgumentException("Tick must not exceed the shortest phase.");
            BoardDefinition.Cell[] map;
            if(cells!=null&&cells.Length>0)
            {
                if(cells.Length>1024||cells.Any(c=>c==null||float.IsNaN(c.height)||float.IsInfinity(c.height)||c.height<.05f||c.height>1000||!Finite(c.position.x)||!Finite(c.position.y)||!Finite(c.position.z)))throw new ArgumentException("Invalid saved board cells.");
                map=cells.Select(c=>new BoardDefinition.Cell{x=c.x,y=c.y,position=c.position,height=c.height,river=c.river,crossing=c.crossing,tower=c.tower,towerKind=c.towerKind}).ToArray();
            }
            else
            {
                if(width<2||height<2||width*height>1024)throw new ArgumentException("Invalid synthetic map size.");
                map=Enumerable.Range(0,width).SelectMany(x=>Enumerable.Range(0,height).Select(y=>new BoardDefinition.Cell{x=x,y=y,height=1,position=new Vector3(x*1.5f,0,(y+(x&1)*.5f)*Mathf.Sqrt(3))})).ToArray();
                var used=new HashSet<Vector2Int>();
                foreach(var tower in towers??Array.Empty<BalanceTower>())
                {
                    if(tower==null||!used.Add(new Vector2Int(tower.x,tower.y))||tower.height<=1||!Finite(tower.height)||tower.height>1000||!Enum.IsDefined(typeof(TowerKind),tower.kind))throw new ArgumentException("Invalid/duplicate preplaced tower.");
                    var cell=map.FirstOrDefault(c=>c.x==tower.x&&c.y==tower.y);if(cell==null)throw new ArgumentException("Tower outside map.");
                    cell.height=tower.height;cell.tower=true;cell.towerKind=tower.kind;
                }
            }
            return new BoardDefinition(map,new Vector2Int(spawnX,spawnY),new Vector2Int(goalX,goalY));
        }
        private static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
    }
    [Serializable] public sealed class BalanceBreakdown { public string kind,monsterId,source;public int spawnRound,attacker,count; }
    [Serializable] public sealed class BalanceRow
    {
        public int round,board,startGold,endGold,income,killGold,spent,kills,leaks,lifeLoss,startLives,endLives;
        public BalanceBreakdown[] breakdown;
    }
    [Serializable] public sealed class BalanceCommandResult { public int tick,player;public string kind;public bool accepted; }
    [Serializable] public sealed class BalanceResult
    {
        public string scenarioId,configHash,engineSourceHash,engineVersion="horde-flow-v1",stopReason;
        public int scenarioVersion,seed,startWave,ticks,completedFightPhasesSurvived;
        public string scenarioJson,catalogJson;
        public SimulationEvent[] events;
        public BalanceCommandResult[] commands;
        public BalanceRow[] rows;
        public WavePlan[] plans;
        public BalanceBreakdown[] remaining;
        public BalanceBreakdown[] pending;
    }
    public sealed class BalanceSimulation
    {
        public MatchEngine Engine { get; }
        public BalanceResult Result { get; }
        public bool Finished { get; private set; }
        private readonly BalanceScenario scenario;
        private readonly List<SimulationEvent> events=new List<SimulationEvent>();
        private readonly List<BalanceCommandResult> commands=new List<BalanceCommandResult>();
        private readonly List<WavePlan> plans=new List<WavePlan>();
        private readonly int[] survived;
        private readonly BalanceAction[] actions;
        private int actionIndex,completed;

        public BalanceSimulation(BalanceScenario input,MonsterCatalog catalog,string engineSourceHash="unspecified")
        {
            if(input==null||catalog==null)throw new ArgumentNullException();
            scenario=JsonUtility.FromJson<BalanceScenario>(JsonUtility.ToJson(input));
            var board=scenario.CreateBoard();
            actions=(scenario.actions??Array.Empty<BalanceAction>()).OrderBy(a=>a?.tick??-1).ToArray();
            if(actions.Any(a=>a==null||a.tick<0||a.tick>=scenario.maxTicks||a.player<0||a.player>=scenario.players||a.kind==CommandKind.Spectate||!Enum.IsDefined(typeof(CommandKind),a.kind)))throw new ArgumentException("Invalid scenario action.");
            Engine=new MatchEngine(board,new bool[scenario.players],scenario.rules,catalog,scenario.startWave);
            survived=new int[scenario.players];
            foreach(var b in Engine.Boards)b.Observed+=e=>events.Add(e);
            Engine.Clock.Changed+=phase=>{if(phase==RoundPhase.Combat&&Engine.CurrentWave!=null)plans.Add(Engine.CurrentWave);};
            string data=string.Join("\n",catalog.Ids.Select(id=>{catalog.TryGet(id,out var d);return JsonUtility.ToJson(d);}));
            string scenarioJson=JsonUtility.ToJson(scenario);
            Result=new BalanceResult{scenarioId=scenario.id,scenarioVersion=scenario.version,seed=scenario.rules.seed,startWave=scenario.startWave,
                scenarioJson=scenarioJson,catalogJson=data,engineSourceHash=engineSourceHash,configHash=Hash(scenarioJson+"\n"+data+"\n"+engineSourceHash)};
        }
        public static string Hash(string text)
        {
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","");
        }
        public void Step(int count)
        {
            if(count<1||count>10000)throw new ArgumentOutOfRangeException(nameof(count));
            for(int i=0;i<count&&!Finished;i++)
            {
                while(actionIndex<actions.Length&&actions[actionIndex].tick==Result.ticks)
                {
                    var a=actions[actionIndex++];int offer=Array.FindIndex(Engine.Boards[a.player].Offers,o=>o==a.offerKind);
                    bool accepted=Engine.Execute(a.player,new PlayerCommand{kind=a.kind,offer=offer,x=a.x,y=a.y,count=a.count});
                    commands.Add(new BalanceCommandResult{tick=Result.ticks,player=a.player,kind=a.kind.ToString(),accepted=accepted});
                }
                var phase=Engine.Clock.Phase;
                Engine.Tick(scenario.rules.tickSeconds);Result.ticks++;
                if(phase==RoundPhase.Combat&&Engine.Clock.Phase==RoundPhase.Rest)
                {
                    completed++;for(int p=0;p<survived.Length;p++)if(Engine.Boards[p].Lives>0)survived[p]++;
                }
                if(Engine.Finished)Finish(Engine.Winner<0?"draw":"winner");
                else if(scenario.stopOnDeath&&Engine.Boards.Any(b=>b.Lives<=0))Finish("zero-lives");
                else if(completed>=scenario.rounds)Finish("round-limit");
                else if(Result.ticks>=scenario.maxTicks)Finish("tick-limit");
            }
        }
        public BalanceResult Run(){while(!Finished)Step(1000);return Result;}
        private static BalanceBreakdown[] RemainingBreakdown(System.Collections.Generic.IEnumerable<SimMinion> creatures,string kind)
        {
            return creatures.GroupBy(m=>$"{m.monsterId}|{m.spawnRound}|{m.attacker}")
                .Select(g=>{var m=g.First();return new BalanceBreakdown{kind=kind,monsterId=m.monsterId,source=m.attacker<0?"computer":"player",spawnRound=m.spawnRound,attacker=m.attacker,count=g.Count()};})
                .OrderBy(b=>b.monsterId).ThenBy(b=>b.spawnRound).ThenBy(b=>b.attacker).ToArray();
        }
        private void Finish(string reason)
        {
            Finished=true;Result.stopReason=reason;Result.completedFightPhasesSurvived=survived[0];
            Result.events=events.ToArray();Result.commands=commands.ToArray();Result.plans=plans.ToArray();
            Result.remaining=RemainingBreakdown(Engine.Boards.SelectMany(b=>b.Minions),"remaining");
            Result.pending=RemainingBreakdown(Engine.Boards.SelectMany(b=>b.PendingCreatures),"pending");
            var rows=new List<BalanceRow>();
            for(int board=0;board<scenario.players;board++)
            {
                int gold=scenario.rules.startingGold,lives=scenario.rules.startingLives;
                foreach(var group in events.Where(e=>e.board==board).GroupBy(e=>e.round).OrderBy(g=>g.Key))
                {
                    var row=new BalanceRow{board=board,round=group.Key,startGold=gold,startLives=lives};
                    foreach(var e in group)
                    {
                        if(e.kind=="income")row.income+=e.amount;
                        if(e.kind=="kill"){row.kills++;row.killGold+=e.amount;}
                        if(e.kind=="purchase")row.spent-=e.amount;
                        if(e.kind=="leak"){row.leaks++;row.lifeLoss+=e.lifeLoss;}
                        gold=e.gold;lives=e.lives;
                    }
                    row.endGold=gold;row.endLives=lives;
                    row.breakdown=group.Where(e=>e.kind=="spawn"||e.kind=="kill"||e.kind=="leak").GroupBy(e=>$"{e.kind}|{e.monsterId}|{e.source}|{e.spawnRound}|{e.attacker}")
                        .Select(g=>{var e=g.First();return new BalanceBreakdown{kind=e.kind,monsterId=e.monsterId,source=e.source,spawnRound=e.spawnRound,attacker=e.attacker,count=g.Count()};}).OrderBy(b=>b.kind).ThenBy(b=>b.monsterId).ThenBy(b=>b.spawnRound).ThenBy(b=>b.attacker).ToArray();
                    rows.Add(row);
                }
            }
            Result.rows=rows.OrderBy(r=>r.round).ThenBy(r=>r.board).ToArray();
        }
    }
}
