using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using ValleyTD.Match;

[Serializable] public sealed class OwnerBoardReport
{
    public BoardSnapshot snapshot;
    public PlayerSummary player;
    public int[] giftRewards;
}
[Serializable] public sealed class BoardTransfer
{
    public int source,target,round,sequence;
    public string monsterId;
    public float multiplier=1;
    public bool hasTraveller;
    public PortalTraveller traveller;
}
[Serializable] public sealed class BoardTransferBatch
{
    public string matchId;
    public BoardTransfer[] units;
}
[Serializable] public class SimulationReady
{
    public string matchId;
    public bool configured;
    public bool openingReady,introFinished;
}
[Serializable] public sealed class SimulationHandshake : SimulationReady
{
    public MatchRules rules;
}

/// <summary>Transport adapter. Commands are bound to the sending connection, never a supplied player ID.</summary>
public sealed class MatchNetworkBridge : MonoBehaviour
{
    private const string CommandMessage="match.command.v25",SummaryMessage="match.summary.v25",BoardMessage="match.board.v25";
    private const string PreviewMessage="match.preview.v1";
    private const string SimulationMessage="match.simulation.v27",ReportMessage="match.owner.v27",TransferMessage="match.transfer.v27";
    private readonly HashSet<ulong> ready=new HashSet<ulong>();
    private readonly HashSet<ulong> rulesSent=new HashSet<ulong>();
    private readonly HashSet<ulong> openingReady=new HashSet<ulong>(),introFinished=new HashSet<ulong>();
    private readonly List<BoardTransfer> outgoing=new List<BoardTransfer>();
    private readonly Dictionary<ulong,List<BoardTransfer>> relays=new Dictionary<ulong,List<BoardTransfer>>();
    private readonly Dictionary<int,int> transferSequences=new Dictionary<int,int>();
    private int transferSequence,relaySequence;
    public bool AllBoardsReady=>!session.Net.IsListening||session.State.players.All(p=>p.bot||p.clientId==session.Net.LocalClientId||ready.Contains(p.clientId));
    public bool AllOpeningsReady=>AllBoardsReady&&session.State.players.All(p=>p.bot||p.clientId==session.Net.LocalClientId||openingReady.Contains(p.clientId));
    public bool AllIntrosFinished=>session.State.players.All(p=>p.bot||p.clientId==session.Net.LocalClientId||introFinished.Contains(p.clientId));
    private MatchSession session;
    private MatchRuntime runtime;
    private readonly Dictionary<ulong,int> watching=new Dictionary<ulong,int>(),lastSequence=new Dictionary<ulong,int>();
    private readonly Dictionary<ulong,(double time,int count)> rate=new Dictionary<ulong,(double,int)>();
    private readonly Dictionary<ulong,int[]> visibleBoards=new Dictionary<ulong,int[]>();
    private int sequence;
    private float nextReportWarning;
    private bool registered;
    private readonly Dictionary<int,(int revision,string json)> boardJson=new Dictionary<int,(int,string)>();
    private readonly Dictionary<(ulong client,int board),int> sentBoardRevisions=new Dictionary<(ulong,int),int>();
    public void Initialize(MatchSession owner,MatchRuntime value)
    {
        session=owner;runtime=value;if(!owner.Net.IsListening)return;
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(CommandMessage,ReceiveCommand);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(SummaryMessage,ReceiveSummary);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(BoardMessage,ReceiveBoard);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(PreviewMessage,ReceivePreviews);registered=true;
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(SimulationMessage,ReceiveSimulation);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(ReportMessage,ReceiveReport);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(TransferMessage,ReceiveTransfers);
    }
    public void RequestSimulation(bool configured)
    {
        if(session.Net.IsConnectedClient&&!session.IsAuthority)SendJson(SimulationMessage,0,JsonUtility.ToJson(new SimulationReady{matchId=session.State.matchId,configured=configured,openingReady=runtime.PresentationPrepared,introFinished=runtime.PresentationPrepared&&!runtime.IntroPlaying}));
    }
    private void ReceiveSimulation(ulong sender,FastBufferReader reader)
    {
        runtime.Lockstep?.RecordTransportBytes(0,reader.Length);
        if(reader.Length>262144||session.Phase!=MatchSession.SessionPhase.Playing)return;
        try
        {
            reader.ReadValueSafe(out string json);
            SimulationReady message=session.IsAuthority?JsonUtility.FromJson<SimulationReady>(json):JsonUtility.FromJson<SimulationHandshake>(json);
            if(message==null||message.matchId!=session.State.matchId)return;
            if(session.IsAuthority)
            {
                if(!session.State.players.Any(p=>!p.bot&&p.clientId==sender)||runtime.Engine==null)return;
                if(message.configured)
                {
                    ready.Add(sender);
                    if(message.openingReady)openingReady.Add(sender);
                    if(message.openingReady&&message.introFinished)introFinished.Add(sender);
                }
                else if(rulesSent.Add(sender))
                {
                    // This is already reliable delivery. Repeated ready polls
                    // must not enqueue another large rules document while loading.
                    string rulesJson=JsonUtility.ToJson(new SimulationHandshake{matchId=message.matchId,rules=runtime.Engine.Rules});
                    Debug.Log("MATCH_RULES_SENT client="+sender+" payload_bytes="+(rulesJson.Length*2+4));
                    SendJson(SimulationMessage,sender,rulesJson);
                }
            }
            else if(sender==0&&message is SimulationHandshake response&&response.rules!=null)runtime.ConfigureSimulation(response.rules);
        }
        catch(Exception e){Debug.LogWarning("Invalid simulation handshake: "+e.GetType().Name);}
    }
    public void ReportBoard(OwnerBoardReport report)
    {
        if(session.LockstepActive)return;
        if(session.Net.IsConnectedClient)SendJson(ReportMessage,0,JsonUtility.ToJson(report));
    }
    private void ReceiveReport(ulong sender,FastBufferReader reader)
    {
        if(session.LockstepActive)return;
        if(!session.IsAuthority||reader.Length>2097152||session.Phase!=MatchSession.SessionPhase.Playing)return;
        var player=session.State.players.FirstOrDefault(p=>!p.bot&&p.clientId==sender);if(player==null||!ready.Contains(sender))return;
        try
        {
            reader.ReadValueSafe(out string json);
            if(!runtime.ReceiveOwnerReport(player.board,JsonUtility.FromJson<OwnerBoardReport>(json))&&Time.unscaledTime>=nextReportWarning)
            {
                nextReportWarning=Time.unscaledTime+5;Debug.LogWarning("MATCH_OWNER_REPORT_REJECTED board="+player.board+" reason="+runtime.LastBoardRejection);
            }
        }
        catch(Exception e){Debug.LogWarning("Invalid owner report: "+e.GetType().Name);}
    }
    public void Transfer(int source,string monsterId,int round,float multiplier,PortalTraveller traveller)
    {
        if(session.LockstepActive)return;
        outgoing.Add(new BoardTransfer{source=source,monsterId=monsterId,round=round,multiplier=multiplier,hasTraveller=traveller!=null,traveller=traveller,sequence=++transferSequence});
    }
    public void FlushTransfers()
    {
        // Bound each fragmented packet, including large groups escaping in one simulation step.
        for(int start=0;start<outgoing.Count;start+=128)
        {
            var batch=new BoardTransferBatch{matchId=session.State.matchId,units=outgoing.Skip(start).Take(128).ToArray()};
            if(session.IsAuthority)foreach(var unit in batch.units)RouteTransfer(unit);
            else SendJson(TransferMessage,0,JsonUtility.ToJson(batch));
        }
        outgoing.Clear();
        foreach(var relay in relays)
            for(int start=0;start<relay.Value.Count;start+=128)
                SendJson(TransferMessage,relay.Key,JsonUtility.ToJson(new BoardTransferBatch{matchId=session.State.matchId,units=relay.Value.Skip(start).Take(128).ToArray()}));
        relays.Clear();
    }
    private void RouteTransfer(BoardTransfer unit)
    {
        var engine=runtime.Engine;if(engine==null||engine.Finished)return;
        int target=engine.Targets[unit.source],steps=0;
        while(target>=0&&engine.Boards[target].Eliminated&&steps++<session.PlayerCount)target=engine.Targets[target];
        if(target<0||target==unit.source||engine.Boards[target].Eliminated)return;
        unit.target=target;
        unit.sequence=++relaySequence;
        // Paid attacks use the coordinator's current wave even if a peer projected over a boundary.
        if(unit.traveller==null){unit.round=engine.Clock.Round;unit.multiplier=engine.OrcMultiplier;}
        if(runtime.OwnsBoard(target))ApplyTransfer(unit);
        else
        {
            var player=session.State.players[target];
            if(!relays.TryGetValue(player.clientId,out var units))relays[player.clientId]=units=new List<BoardTransfer>();
            units.Add(unit);
        }
    }
    private void ApplyTransfer(BoardTransfer unit)
    {
        if(unit.traveller!=null)runtime.Engine.ReceiveTraveller(unit.target,unit.traveller);
        else runtime.Engine.ReceiveSummon(unit.target,unit.source,unit.monsterId,unit.round,unit.multiplier);
    }
    private void ReceiveTransfers(ulong sender,FastBufferReader reader)
    {
        if(session.LockstepActive)return;
        if(runtime.Engine==null||reader.Length>262144||session.Phase!=MatchSession.SessionPhase.Playing)return;
        var player=session.State.players.FirstOrDefault(p=>!p.bot&&p.clientId==sender);
        if(session.IsAuthority?(player==null||!ready.Contains(sender)):sender!=0)return;
        try
        {
            reader.ReadValueSafe(out string json);var batch=JsonUtility.FromJson<BoardTransferBatch>(json);
            if(batch==null||batch.matchId!=session.State.matchId||batch.units==null||batch.units.Length>128)return;
            foreach(var unit in batch.units)
            {
                if(unit==null||unit.source<0||unit.source>=session.PlayerCount||unit.sequence<=0||session.IsAuthority&&unit.source!=player.board)continue;
                if(!unit.hasTraveller)unit.traveller=null;
                else if(unit.traveller==null)continue;
                if(!ValidTransfer(unit))continue;
                if(transferSequences.TryGetValue(unit.source,out int previous)&&unit.sequence<=previous)continue;
                transferSequences[unit.source]=unit.sequence;
                if(session.IsAuthority)RouteTransfer(unit);
                else if(unit.target==session.LocalBoard)ApplyTransfer(unit);
            }
        }
        catch(Exception e){Debug.LogWarning("Invalid board transfer: "+e.GetType().Name);}
    }
    private bool ValidTransfer(BoardTransfer unit)
    {
        // Clock projection/network latency can straddle one phase transition.
        if(unit.round<0||unit.round>Math.Max(runtime.Engine.Clock.Round,runtime.Summary?.round??0)+1||!Finite(unit.multiplier)||unit.multiplier<=0)return false;
        string monster=unit.traveller?.monsterId??unit.monsterId;
        if(string.IsNullOrEmpty(monster)||!runtime.Engine.SummonIds.Contains(monster))return false;
        var u=unit.traveller;
        if(u==null)
        {
            var offer=runtime.Engine.SummonOffer(monster);
            return offer.enabled&&(session.IsAuthority?runtime.Engine.Clock.Round:unit.round)>=offer.unlockWave&&unit.multiplier<=runtime.Engine.OrcMultiplier*(1+runtime.Engine.Rules.orcGrowthPerRound)+.001f;
        }
        return u.shield>=0&&u.HasValidAbilityTimers()&&u.hp>0&&u.maxHp>=u.hp&&u.maxHp<=1000000000&&u.attacker>=-1&&u.attacker<session.PlayerCount&&u.killGold>=0&&u.leakDamage>=0&&Finite(u.speed)&&u.speed>0&&Finite(u.visualScale)&&u.visualScale>=1&&u.visualScale<=100&&Finite(u.slowRemaining)&&u.slowRemaining>=0&&Finite(u.slowMultiplier)&&u.slowMultiplier>=0&&u.slowMultiplier<=1;
    }
    private static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
    public void Send(PlayerCommand command)
    {
        if(!session.Net.IsConnectedClient)return;command.sequence=++sequence;SendJson(CommandMessage,0,JsonUtility.ToJson(command));
    }
    public void Watch(int board)
    {
        if(session.LockstepActive)return;
        if(!session.IsAuthority)Send(new PlayerCommand{kind=CommandKind.Spectate,view=board});
    }
    public void WatchVisible(int primary,int[] boards)
    {
        if(session.LockstepActive)return;
        if(!session.IsAuthority)Send(new PlayerCommand{kind=CommandKind.Spectate,view=primary,views=boards});
    }
    private IEnumerable<int> Watched(ulong client,int fallback)
    {
        if(visibleBoards.TryGetValue(client,out var boards))return boards;
        return new[]{watching.TryGetValue(client,out int selected)?selected:fallback};
    }
    private bool IsWatching(ulong client,int board,int fallback)
    {
        if(visibleBoards.TryGetValue(client,out var boards))return Array.IndexOf(boards,board)>=0;
        return (watching.TryGetValue(client,out int selected)?selected:fallback)==board;
    }
    public bool NeedsBoard(int board)
    {
        if(!session.Net.IsServer)return false;
        foreach(var player in session.State.players)
            if(!player.bot&&player.clientId!=session.Net.LocalClientId&&
                IsWatching(player.clientId,board,player.board))return true;
        return false;
    }
    public void Publish(MatchSummary summary,Dictionary<int,BoardSnapshot> snapshots)
    {
        if(!session.Net.IsServer)return;
        string json=JsonUtility.ToJson(summary);
        foreach(var player in session.State.players.Where(p=>!p.bot&&p.clientId!=session.Net.LocalClientId))
        {
            SendJson(SummaryMessage,player.clientId,json);
            foreach(int board in Watched(player.clientId,player.board))
            if(board!=player.board)
            if(snapshots.TryGetValue(board,out var snapshot))
            {
                var key=(player.clientId,board);
                if(sentBoardRevisions.TryGetValue(key,out int sent)&&sent==snapshot.sequence)continue;
                if(!boardJson.TryGetValue(board,out var detail)||detail.revision!=snapshot.sequence)
                {
                    detail=(snapshot.sequence,JsonUtility.ToJson(snapshot));boardJson[board]=detail;
                }
                SendJson(BoardMessage,player.clientId,detail.json);sentBoardRevisions[key]=snapshot.sequence;
            }
        }
    }
    public void PublishPreviews(BoardPreviewBatch batch)
    {
        if(session.LockstepActive)return;
        if(!session.Net.IsServer||batch==null)return;
        string json=JsonUtility.ToJson(batch);
        foreach(var player in session.State.players)
            if(!player.bot&&player.clientId!=session.Net.LocalClientId)SendJson(PreviewMessage,player.clientId,json);
    }
    private void ReceivePreviews(ulong sender,FastBufferReader reader)
    {
        if(session.LockstepActive)return;
        if(!Trusted(sender,reader))return;
        try{reader.ReadValueSafe(out string json);runtime.ReceivePreviews(JsonUtility.FromJson<BoardPreviewBatch>(json));}
        catch(Exception e){Debug.LogWarning("Invalid board previews: "+e.GetType().Name);}
    }
    private void ReceiveCommand(ulong sender,FastBufferReader reader)
    {
        if(!session.Net.IsServer||session.Phase!=MatchSession.SessionPhase.Playing||reader.Length>1024)return;
        var player=session.State.players.FirstOrDefault(p=>!p.bot&&p.clientId==sender);if(player==null)return;
        double now=Time.realtimeSinceStartupAsDouble;
        if(!rate.TryGetValue(sender,out var limit)||now-limit.time>=1)limit=(now,0);
        limit.count++;rate[sender]=limit;if(limit.count>20)return;
        try
        {
            reader.ReadValueSafe(out string json);var command=JsonUtility.FromJson<PlayerCommand>(json);if(command==null||command.sequence<=0)return;
            if(lastSequence.TryGetValue(sender,out int previous)&&command.sequence<=previous)return;lastSequence[sender]=command.sequence;
            if(command.kind==CommandKind.Spectate)
            {
                if(command.view<0||command.view>=session.PlayerCount)return;
                if(command.views!=null&&command.views.Length>0&&(command.views.Length>3||command.views.Distinct().Count()!=command.views.Length||!command.views.Contains(command.view)||command.views.Any(b=>b<0||b>=session.PlayerCount)))return;
                watching[sender]=command.view;
                if(command.views==null||command.views.Length==0)visibleBoards.Remove(sender);else visibleBoards[sender]=command.views;
                return;
            }
            // Gameplay commands execute on the owning peer. Only subscriptions go to the host.
        }
        catch(Exception e){Debug.LogWarning("Invalid match command: "+e.GetType().Name);}
    }
    private bool Trusted(ulong sender,FastBufferReader reader)=>!session.IsAuthority&&sender==0&&reader.Length<=2097152;
    private void ReceiveSummary(ulong sender,FastBufferReader reader)
    {
        runtime.Lockstep?.RecordTransportBytes(0,reader.Length);
        if(!Trusted(sender,reader))return;
        try
        {
            reader.ReadValueSafe(out string json);var summary=JsonUtility.FromJson<MatchSummary>(json);
            if(summary==null||!summary.IsValid(session.PlayerCount))return;
            runtime.ReceiveSummary(summary);
        }
        catch(Exception e){Debug.LogWarning("Invalid match summary: "+e.GetType().Name);}
    }
    private void ReceiveBoard(ulong sender,FastBufferReader reader)
    {
        if(session.LockstepActive)return;
        if(!Trusted(sender,reader))return;
        try{reader.ReadValueSafe(out string json);runtime.ReceiveBoard(JsonUtility.FromJson<BoardSnapshot>(json));}
        catch(Exception e){Debug.LogWarning("Invalid board state: "+e.GetType().Name);}
    }
    private void SendJson(string name,ulong recipient,string json)
    {
        if(json.Length>1048500){Debug.LogWarning("Match snapshot exceeds the supported message size.");return;}
        using(var writer=new FastBufferWriter(json.Length*2+32,Allocator.Temp)){writer.WriteValueSafe(json);runtime.Lockstep?.RecordTransportBytes(writer.Length,0);session.Net.CustomMessagingManager.SendNamedMessage(name,recipient,writer,NetworkDelivery.ReliableFragmentedSequenced);}
    }
    private void OnDestroy()
    {
        if(!registered||session==null||session.Net==null||session.Net.CustomMessagingManager==null)return;
        session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(CommandMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(SummaryMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(BoardMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(PreviewMessage);
        session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(SimulationMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(ReportMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(TransferMessage);
    }
}




