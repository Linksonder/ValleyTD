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
    private const string CommandMessage="match.command.v25",SummaryMessage="match.summary.v25",BoardMessage="match.board.v25";
    private const string PreviewMessage="match.preview.v1";
    private MatchSession session;
    private MatchRuntime runtime;
    private readonly Dictionary<ulong,int> watching=new Dictionary<ulong,int>(),lastSequence=new Dictionary<ulong,int>();
    private readonly Dictionary<ulong,(double time,int count)> rate=new Dictionary<ulong,(double,int)>();
    private readonly Dictionary<ulong,int[]> visibleBoards=new Dictionary<ulong,int[]>();
    private int sequence;
    private bool registered;
    private readonly Dictionary<int,string> boardJson=new Dictionary<int,string>();
    public void Initialize(MatchSession owner,MatchRuntime value)
    {
        session=owner;runtime=value;if(!owner.Net.IsListening)return;
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(CommandMessage,ReceiveCommand);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(SummaryMessage,ReceiveSummary);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(BoardMessage,ReceiveBoard);
        owner.Net.CustomMessagingManager.RegisterNamedMessageHandler(PreviewMessage,ReceivePreviews);registered=true;
    }
    public void Send(PlayerCommand command)
    {
        if(!session.Net.IsConnectedClient)return;command.sequence=++sequence;SendJson(CommandMessage,0,JsonUtility.ToJson(command));
    }
    public void Watch(int board)
    {
        if(!session.IsAuthority)Send(new PlayerCommand{kind=CommandKind.Spectate,view=board});
    }
    public void WatchVisible(int primary,int[] boards)
    {
        if(!session.IsAuthority)Send(new PlayerCommand{kind=CommandKind.Spectate,view=primary,views=boards});
    }
    private IEnumerable<int> Watched(ulong client,int fallback)
    {
        if(visibleBoards.TryGetValue(client,out var boards))return boards;
        return new[]{watching.TryGetValue(client,out int selected)?selected:fallback};
    }
    public bool NeedsBoard(int board)
    {
        if(!session.Net.IsServer)return false;
        foreach(var player in session.State.players)
            if(!player.bot&&player.clientId!=session.Net.LocalClientId&&
                Watched(player.clientId,player.board).Contains(board))return true;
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
            foreach(int board in Watched(player.clientId,player.board))
            if(snapshots.TryGetValue(board,out var snapshot))
            {
                if(!boardJson.TryGetValue(board,out string detail)){detail=JsonUtility.ToJson(snapshot);boardJson.Add(board,detail);}
                SendJson(BoardMessage,player.clientId,detail);
            }
        }
    }
    public void PublishPreviews(BoardPreviewBatch batch)
    {
        if(!session.Net.IsServer||batch==null)return;
        string json=JsonUtility.ToJson(batch);
        foreach(var player in session.State.players)
            if(!player.bot&&player.clientId!=session.Net.LocalClientId)SendJson(PreviewMessage,player.clientId,json);
    }
    private void ReceivePreviews(ulong sender,FastBufferReader reader)
    {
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
            runtime.Execute(player.board,command,true);
        }
        catch(Exception e){Debug.LogWarning("Invalid match command: "+e.GetType().Name);}
    }
    private bool Trusted(ulong sender,FastBufferReader reader)=>!session.IsAuthority&&sender==0&&reader.Length<=2097152;
    private void ReceiveSummary(ulong sender,FastBufferReader reader)
    {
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
        if(!Trusted(sender,reader))return;
        try{reader.ReadValueSafe(out string json);runtime.ReceiveBoard(JsonUtility.FromJson<BoardSnapshot>(json));}
        catch(Exception e){Debug.LogWarning("Invalid board state: "+e.GetType().Name);}
    }
    private void SendJson(string name,ulong recipient,string json)
    {
        if(json.Length>1048500){Debug.LogWarning("Match snapshot exceeds the supported message size.");return;}
        using(var writer=new FastBufferWriter(json.Length*2+32,Allocator.Temp)){writer.WriteValueSafe(json);session.Net.CustomMessagingManager.SendNamedMessage(name,recipient,writer,NetworkDelivery.ReliableFragmentedSequenced);}
    }
    private void OnDestroy()
    {
        if(!registered||session==null||session.Net==null||session.Net.CustomMessagingManager==null)return;
        session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(CommandMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(SummaryMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(BoardMessage);session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(PreviewMessage);
    }
}




