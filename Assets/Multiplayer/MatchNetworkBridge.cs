using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using ValleyTD.Match;

/// <summary>Transport adapter. Commands are bound to the sending connection, never a supplied player ID.</summary>
public sealed class MatchNetworkBridge : MonoBehaviour
{
    private const string CommandMessage="match.command.v6",SummaryMessage="match.summary.v6",BoardMessage="match.board.v6";
    private MatchSession session;
    private MatchRuntime runtime;
    private readonly Dictionary<ulong,int> watching=new Dictionary<ulong,int>(),lastSequence=new Dictionary<ulong,int>();
    private readonly Dictionary<ulong,(double time,int count)> rate=new Dictionary<ulong,(double,int)>();
    private int sequence;
    private bool registered;
    private readonly Dictionary<int,string> boardJson=new Dictionary<int,string>();
    public void Initialize(MatchSession owner,MatchRuntime value)
    {
        session=owner;runtime=value;if(!owner.Net.IsListening)return;
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(CommandMessage,ReceiveCommand);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(SummaryMessage,ReceiveSummary);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(BoardMessage,ReceiveBoard);registered=true;
    }
    public void Send(PlayerCommand command)
    {
        if(!session.Net.IsConnectedClient)return;command.sequence=++sequence;SendJson(CommandMessage,0,JsonUtility.ToJson(command));
    }
    public void Watch(int board)
    {
        if(!session.IsAuthority)Send(new PlayerCommand{kind=CommandKind.Spectate,view=board});
    }
    public bool NeedsBoard(int board)
    {
        if(!session.Net.IsServer)return false;
        foreach(var player in session.State.players)
            if(!player.bot&&player.clientId!=session.Net.LocalClientId&&
                (watching.TryGetValue(player.clientId,out int selected)?selected:player.board)==board)return true;
        return false;
    }
    public void Publish(MatchSummary summary,Dictionary<int,BoardSnapshot> snapshots)
    {
        if(!session.Net.IsServer)return;
        string json=JsonUtility.ToJson(summary);
        boardJson.Clear();
        foreach(var player in session.State.players.Where(p=>!p.bot&&p.clientId!=session.Net.LocalClientId))
        {
            SendJson(SummaryMessage,player.clientId,json);
            int board=watching.TryGetValue(player.clientId,out int selected)?selected:player.board;
            if(snapshots.TryGetValue(board,out var snapshot))
            {
                if(!boardJson.TryGetValue(board,out string detail)){detail=JsonUtility.ToJson(snapshot);boardJson.Add(board,detail);}
                SendJson(BoardMessage,player.clientId,detail);
            }
        }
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
            if(command.kind==CommandKind.Spectate){if(command.view>=0&&command.view<session.PlayerCount)watching[sender]=command.view;return;}
            runtime.Execute(player.board,command,true);
        }
        catch(Exception e){Debug.LogWarning("Invalid match command: "+e.GetType().Name);}
    }
    private bool Trusted(ulong sender,FastBufferReader reader)=>!session.IsAuthority&&sender==0&&reader.Length<=65536;
    private void ReceiveSummary(ulong sender,FastBufferReader reader)
    {
        if(!Trusted(sender,reader))return;
        try
        {
            reader.ReadValueSafe(out string json);var summary=JsonUtility.FromJson<MatchSummary>(json);
            if(summary==null||summary.players==null||summary.players.Length!=session.PlayerCount||summary.players.Any(p=>p==null||p.id<0||p.id>=session.PlayerCount||p.lives<0||p.gold<0))return;
            if(!PortalRingPlanner.IsSingleRing(summary.players.OrderBy(p=>p.id).Select(p=>p.target).ToArray()))return;
            runtime.ReceiveSummary(summary);
        }
        catch(Exception e){Debug.LogWarning("Invalid match summary: "+e.GetType().Name);}
    }
    private void ReceiveBoard(ulong sender,FastBufferReader reader)
    {
        if(!Trusted(sender,reader))return;
        try{reader.ReadValueSafe(out string json);runtime.ReceiveBoard(JsonUtility.FromJson<BoardSnapshot>(json));}
        catch(Exception e){Debug.LogWarning("Invalid board state: "+e.GetType().Name);}
    }
    private void SendJson(string name,ulong recipient,string json)
    {
        if(json.Length>32000)return;
        using(var writer=new FastBufferWriter(65536,Allocator.Temp)){writer.WriteValueSafe(json);session.Net.CustomMessagingManager.SendNamedMessage(name,recipient,writer,NetworkDelivery.ReliableFragmentedSequenced);}
    }
    private void OnDestroy()
    {
        if(!registered||session==null||session.Net==null||session.Net.CustomMessagingManager==null)return;
        session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(CommandMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(SummaryMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(BoardMessage);
    }
}




