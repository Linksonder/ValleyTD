using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using ValleyTD.Match;

/// <summary>Host-sequenced commands for all locally simulated boards.</summary>
public sealed class LockstepController : IDisposable
{
    [Serializable] public sealed class OrderedCommand { public int player,order;public PlayerCommand command; }
    [Serializable] public sealed class Batch { public string matchId;public int tick,botMask;public double executeAt;public OrderedCommand[] commands; }
    [Serializable] private sealed class Request { public string matchId;public int sequence;public PlayerCommand command; }
    [Serializable] private sealed class DiagnosticMessage
    {
        public string matchId,kind,hash,text;public int tick,offset;public bool done;public LockstepState.Field[] fields;
    }
    private const string InputChannel="td.lockstep.input.v1",BatchChannel="td.lockstep.batch.v1",DiagnosticChannel="td.lockstep.diagnostic.v1";
    private readonly MatchRuntime runtime;
    private readonly MatchSession session;
    private readonly Queue<OrderedCommand> pending=new Queue<OrderedCommand>();
    private readonly SortedDictionary<int,Batch> batches=new SortedDictionary<int,Batch>();
    private readonly Dictionary<ulong,int> requestSequences=new Dictionary<ulong,int>();
    private readonly SortedDictionary<int,LockstepState> states=new SortedDictionary<int,LockstepState>();
    private readonly Dictionary<int,string> peerHashes=new Dictionary<int,string>();
    private int requestSequence,commandOrder,appliedOrder,producedTick,latestReceivedTick;
    private int commandsSent,commandsReceived,stalls,firstDifference=-1,differences;
    private int lastComparedTick=-1;
    private long bytesSent,bytesReceived,diagnosticSent,diagnosticReceived,historyBytes;
    private double origin=-1,nextDiagnosticAt,waitingSince=-1,stalledSeconds;
    private bool initialized,waiting,faulted,diagnosticsStopped;
    private string fault="",diagnosticStatus="",commandResults="";
    private LockstepState divergentLocal,detailState;
    private ulong detailPeer;
    private int detailOffset;
    private readonly HashSet<string> comparedFields=new HashSet<string>(StringComparer.Ordinal);
    private string firstFieldReport;
    private GUIStyle overlayStyle;
    internal string FrameReport { get; set; }
    private double Now=>session.Net.ServerTime.Time;
    private ulong DiagnosticPeer=>session.State.players.First(p=>!p.bot&&p.clientId!=session.Net.LocalClientId).clientId;
    public LockstepController(MatchRuntime runtime,MatchSession session)
    {
        this.runtime=runtime;this.session=session;
        session.Net.CustomMessagingManager.RegisterNamedMessageHandler(InputChannel,ReceiveInput);
        session.Net.CustomMessagingManager.RegisterNamedMessageHandler(BatchChannel,ReceiveBatch);
        session.Net.CustomMessagingManager.RegisterNamedMessageHandler(DiagnosticChannel,ReceiveDiagnostic);
    }
    public void InitializeState()
    {
        initialized=true;CaptureState(0);
        Debug.Log($"LOCKSTEP_INIT boards={runtime.Engine.Boards.Length} seed={runtime.Engine.Rules.seed} tick_seconds={runtime.Engine.Rules.tickSeconds:R} buffer_ms={session.State.lockstepBufferSeconds*1000:F0} diagnostics={session.State.lockstepDiagnostics}");
    }
    public bool Submit(PlayerCommand command)
    {
        if(!initialized||faulted||session.Phase!=MatchSession.SessionPhase.Playing||!runtime.GameplayStarted||runtime.Engine.Finished||command==null)return false;
        // Copy input: UI callers must not mutate an action after submission.
        var copy=JsonUtility.FromJson<PlayerCommand>(JsonUtility.ToJson(command));
        var request=new Request{matchId=session.State.matchId,sequence=++requestSequence,command=copy};
        commandsSent++;
        if(session.IsAuthority)return Enqueue(session.Net.LocalClientId,request);
        Send(InputChannel,0,request);return true; // Queued, not necessarily valid at execution time.
    }
    private bool ValidCommand(PlayerCommand command)=>command!=null&&Enum.IsDefined(typeof(CommandKind),command.kind)&&
        command.kind!=CommandKind.Spectate&&(command.monsterId==null||command.monsterId.Length<=64)&&
        (command.views==null||command.views.Length<=6);
    private bool Enqueue(ulong sender,Request request)
    {
        if(request==null||request.matchId!=session.State.matchId||!ValidCommand(request.command)||pending.Count>=256)return false;
        var player=session.State.players.FirstOrDefault(p=>!p.bot&&p.clientId==sender);
        if(player==null||request.sequence<=0||requestSequences.TryGetValue(sender,out int last)&&request.sequence<=last)return false;
        requestSequences[sender]=request.sequence;
        pending.Enqueue(new OrderedCommand{player=player.board,order=++commandOrder,command=request.command});
        return true;
    }
    private void ReceiveInput(ulong sender,FastBufferReader reader)
    {
        if(!session.IsAuthority||!runtime.GameplayStarted)return;
        var request=Read<Request>(reader,4096,false);
        Enqueue(sender,request);
    }
    private void ReceiveBatch(ulong sender,FastBufferReader reader)
    {
        if(session.IsAuthority||sender!=0)return;
        var batch=Read<Batch>(reader,32768,false);
        AcceptBatch(batch);
    }
    private void AcceptBatch(Batch batch)
    {
        if(faulted||batch==null||batch.matchId!=session.State.matchId)return;
        if(batch.tick!=latestReceivedTick+1||batch.commands==null||batch.commands.Length>32||
            double.IsNaN(batch.executeAt)||double.IsInfinity(batch.executeAt)||batches.Count>=2048)
        {Fail("Invalid/missing tick batch or receive buffer limit reached; no ticks were skipped.");return;}
        foreach(var item in batch.commands)
            if(item==null||item.player<0||item.player>=session.PlayerCount||!ValidCommand(item.command))
            {Fail("Invalid ordered command in batch.");return;}
        latestReceivedTick=batch.tick;batches.Add(batch.tick,batch);commandsReceived+=batch.commands.Length;
        expectedNextAt=batch.executeAt+runtime.Engine.Rules.tickSeconds;
        runtime.ReleaseLockstepStart();
    }
    public void Update()
    {
        if(!initialized||faulted)return;
        if(session.IsAuthority)
        {
            if(origin<0)origin=Now;
            int budget=8;
            while(Now>=origin+producedTick*runtime.Engine.Rules.tickSeconds&&budget-->0)
            {
                var commands=new List<OrderedCommand>();while(pending.Count>0&&commands.Count<32)commands.Add(pending.Dequeue());
                var batch=new Batch{matchId=session.State.matchId,tick=++producedTick,
                    executeAt=origin+(producedTick-1)*runtime.Engine.Rules.tickSeconds+session.State.lockstepBufferSeconds,commands=commands.ToArray()};
                foreach(var player in session.State.players)
                    if(player.replacement)batch.botMask|=1<<player.board;
                Send(BatchChannel,0,batch);
                if(faulted)return;
                AcceptBatch(batch);
            }
        }
        int ticks=0;var timer=System.Diagnostics.Stopwatch.StartNew();
        while(ticks<8&&batches.TryGetValue(runtime.SimulationTick+1,out var next)&&Now>=next.executeAt)
        {
            // Yield between complete ticks so catch-up cannot monopolize input.
            // Keep every unconsumed batch queued; never skip simulation ticks.
            if(ticks>0&&timer.Elapsed.TotalMilliseconds>=6)break;
            foreach(var item in next.commands)
            {
                if(item.order!=appliedOrder+1){Fail("Command order gap; simulation stopped.");return;}
                appliedOrder=item.order;
            }
            commandResults="";
            runtime.AdvanceLockstepTick(next);batches.Remove(next.tick);ticks++;
            CaptureState(next.tick);
        }
        if(ticks>0)runtime.RefreshLockstepPresentation();
        runtime.SetLockstepMeasurements(ticks,timer.Elapsed.TotalMilliseconds);
        bool missing=latestReceivedTick>0&&runtime.SimulationTick>=latestReceivedTick&&Now>=
            (origin>=0?origin+runtime.SimulationTick*runtime.Engine.Rules.tickSeconds+session.State.lockstepBufferSeconds:expectedNextAt);
        if(missing&&!waiting){waiting=true;waitingSince=Now;stalls++;}
        if(!missing&&waiting){stalledSeconds+=Now-waitingSince;waiting=false;}
        PumpDiagnostics();
    }
    private double expectedNextAt;
    public void RecordTransportBytes(int sent,int received){bytesSent+=sent;bytesReceived+=received;}
    private void Send<T>(string channel,ulong recipient,T message)
    {
        string json=JsonUtility.ToJson(message);
        int capacity=json.Length*2+32;
        if(capacity>32768){Fail("Lockstep message exceeds 32 KB limit.");return;}
        using(var writer=new FastBufferWriter(capacity,Allocator.Temp))
        {
            writer.WriteValueSafe(json);
            var messaging=session.Net.CustomMessagingManager;
            if(channel==BatchChannel)
            {
                foreach(var player in session.State.players)
                {
                    if(player.bot||player.clientId==session.Net.LocalClientId)continue;
                    messaging.SendNamedMessage(channel,player.clientId,writer,NetworkDelivery.ReliableFragmentedSequenced);
                    bytesSent+=writer.Length;
                }
                return;
            }
            if(channel==DiagnosticChannel)diagnosticSent+=writer.Length;else bytesSent+=writer.Length;
            messaging.SendNamedMessage(channel,recipient,writer,NetworkDelivery.ReliableFragmentedSequenced);
        }
    }
    private T Read<T>(FastBufferReader reader,int limit,bool diagnostic) where T:class
    {
        if(diagnostic)diagnosticReceived+=reader.Length;else bytesReceived+=reader.Length;
        if(reader.Length>limit)return null;
        try{reader.ReadValueSafe(out string json);return JsonUtility.FromJson<T>(json);}
        catch(Exception error){Fail("Invalid lockstep message: "+error.GetType().Name);return null;}
    }
    public void RecordCommandResult(int order,bool result){commandResults+=order+":"+(result?"accepted":"rejected")+";";}
    private void CaptureState(int tick)
    {
        if(!session.State.lockstepDiagnostics||diagnosticsStopped||firstDifference>=0)return;
        try
        {
            var state=LockstepState.Capture(runtime.Engine,tick,commandResults);
            states.Add(tick,state);historyBytes+=state.Bytes;
            while(states.Count>128||historyBytes>64L*1024*1024)
            {var oldest=states.First();historyBytes-=oldest.Value.Bytes;states.Remove(oldest.Key);}
            Send(DiagnosticChannel,DiagnosticPeer,new DiagnosticMessage{matchId=session.State.matchId,kind="hash",tick=tick,hash=state.Hash});
            if(peerHashes.TryGetValue(tick,out var hash)){CompareHash(tick,hash);peerHashes.Remove(tick);}
        }
        catch(Exception error){diagnosticsStopped=true;diagnosticStatus="Diagnostics unavailable: "+error.Message;Debug.LogError("LOCKSTEP_DIAGNOSTIC_LIMIT "+diagnosticStatus);}
    }
    private void ReceiveDiagnostic(ulong sender,FastBufferReader reader)
    {
        if(!session.State.players.Any(p=>p.clientId==sender&&sender!=session.Net.LocalClientId)||!session.State.lockstepDiagnostics)return;
        var message=Read<DiagnosticMessage>(reader,8192,true);
        if(message==null||message.matchId!=session.State.matchId)return;
        if(message.kind=="hash")
        {
            if(states.ContainsKey(message.tick))CompareHash(message.tick,message.hash);
            else if(message.tick>runtime.SimulationTick&&peerHashes.Count<128)peerHashes[message.tick]=message.hash;
            else if(message.tick<runtime.SimulationTick&&firstDifference<0)
            {diagnosticStatus="Diagnostic history expired at tick "+message.tick;Debug.LogWarning("LOCKSTEP_DIAGNOSTIC_HISTORY_EXPIRED tick="+message.tick);}
        }
        else if(message.kind=="request"&&detailState==null)
        {
            if(states.TryGetValue(message.tick,out detailState)){detailPeer=sender;detailOffset=0;}
            else Send(DiagnosticChannel,sender,new DiagnosticMessage{matchId=session.State.matchId,kind="unavailable",tick=message.tick});
        }
        else if(message.kind=="fields"&&message.tick==firstDifference&&divergentLocal!=null)CompareFields(message);
        else if(message.kind=="report")Debug.LogError("LOCKSTEP_PEER_DIFFERENCES tick="+message.tick+" "+message.text);
        else if(message.kind=="unavailable")Debug.LogError("LOCKSTEP_FIELD_DETAILS_UNAVAILABLE tick="+message.tick+" (history expired; no correction applied)");
    }
    private void CompareHash(int tick,string hash)
    {
        if(firstDifference>=0||!states.TryGetValue(tick,out var local))return;
        lastComparedTick=Math.Max(lastComparedTick,tick);
        if(local.Hash==hash)return;
        firstDifference=tick;divergentLocal=local;
        Debug.LogError($"LOCKSTEP_FIRST_DIVERGENCE tick={tick} local={local.Hash} peer={hash}; requesting field differences; no correction applied.");
        Send(DiagnosticChannel,DiagnosticPeer,new DiagnosticMessage{matchId=session.State.matchId,kind="request",tick=tick});
    }
    private void PumpDiagnostics()
    {
        if(!session.State.lockstepDiagnostics||detailState==null||Now<nextDiagnosticAt)return;
        // A first-desync dump is capped at 4 KB per 100 ms (40 KB/s),
        // independently of the small per-tick hashes and normal gameplay batches.
        nextDiagnosticAt=Now+.1;
        var fields=new List<LockstepState.Field>();
        var message=new DiagnosticMessage{matchId=session.State.matchId,kind="fields",tick=detailState.Tick,offset=detailOffset};
        while(fields.Count<64&&detailOffset+fields.Count<detailState.Fields.Length)
        {
            fields.Add(detailState.Fields[detailOffset+fields.Count]);message.fields=fields.ToArray();
            if(JsonUtility.ToJson(message).Length*2+32>4096){fields.RemoveAt(fields.Count-1);break;}
        }
        if(fields.Count==0){diagnosticStatus="A diagnostic field exceeds the 4 KB page limit";Debug.LogError("LOCKSTEP_DIAGNOSTIC_LIMIT "+diagnosticStatus);detailState=null;return;}
        detailOffset+=fields.Count;bool done=detailOffset>=detailState.Fields.Length;
        message.fields=fields.ToArray();message.done=done;
        Send(DiagnosticChannel,detailPeer,message);
        if(done)detailState=null;
    }
    private void CompareFields(DiagnosticMessage message)
    {
        if(message.fields==null||message.fields.Length>64)return;
        foreach(var field in message.fields)
        {
            comparedFields.Add(field.path);
            if(!divergentLocal.ByPath.TryGetValue(field.path,out var local))Difference(field.path,"<missing>",field.value,"");
            else if(local.value!=field.value||local.kind!=field.kind)
            {
                string magnitude=local.kind=="float"&&field.kind=="float"?" absolute_delta="+Math.Abs(local.number-field.number).ToString("R",CultureInfo.InvariantCulture):" (discrete/exact)";
                Difference(field.path,local.value,field.value,magnitude);
            }
        }
        if(message.done)
        {
            foreach(var local in divergentLocal.Fields)if(!comparedFields.Contains(local.path))Difference(local.path,local.value,"<missing>","");
            diagnosticStatus=$"First divergent tick {firstDifference}: {differences} field differences (first 64 logged)";
            Debug.LogError("LOCKSTEP_COMPARE_COMPLETE "+diagnosticStatus);
            if(firstFieldReport!=null)Send(DiagnosticChannel,DiagnosticPeer,new DiagnosticMessage{matchId=session.State.matchId,kind="report",tick=firstDifference,text=firstFieldReport});
        }
    }
    private void Difference(string path,string local,string peer,string magnitude)
    {
        differences++;
        string text=path+" local="+local+" peer="+peer+magnitude;
        if(differences<=64)Debug.LogError("LOCKSTEP_FIELD_DIFFERENCE tick="+firstDifference+" "+text);
        if(differences<=4&&(firstFieldReport??"").Length+text.Length<2500)firstFieldReport=(firstFieldReport??"")+text+"\n";
    }
    private void Fail(string message){if(faulted)return;faulted=true;fault=message;Debug.LogError("LOCKSTEP_STOPPED "+message);}
    public void DrawOverlay()
    {
        if(!initialized||Event.current.type!=EventType.Repaint)return;
        if(!MatchPerformanceOverlay.Expanded&&!faulted&&firstDifference<0&&!diagnosticsStopped)return;
        float x=MatchPerformanceOverlay.Expanded?Mathf.Max(12,Screen.width-462):12;
        if(overlayStyle==null)overlayStyle=new GUIStyle(GUI.skin.label){font=PlaytestUi.SoftFont,fontSize=16,wordWrap=true};
        GUI.Box(new Rect(x,86,450,240),"");
        double due=expectedNextAt-(latestReceivedTick-runtime.SimulationTick)*(double)runtime.Engine.Rules.tickSeconds;
        int overdue=latestReceivedTick==0||Now<due?0:1+(int)((Now-due)/runtime.Engine.Rules.tickSeconds);
        GUI.Label(new Rect(x+12,277,425,48),$"{FrameReport} · overdue {overdue}",overlayStyle);
        double stalled=stalledSeconds+(waiting?Now-waitingSince:0);
        string diagnostic=!session.State.lockstepDiagnostics?"disabled":firstDifference<0?$"compared through tick {lastComparedTick}":$"first divergence {firstDifference}; differences {differences}";
        GUI.Label(new Rect(x+12,92,425,180),$"LOCKSTEP · {(session.IsAuthority?"Host":"Client")}\nTick {runtime.SimulationTick} · Latest {latestReceivedTick} · Buffered {batches.Count} ({session.State.lockstepBufferSeconds*1000:F0} ms)\nStalls {stalls} · Waiting {stalled:F2}s · Commands sent/received {commandsSent}/{commandsReceived}\nGameplay bytes sent/received {bytesSent}/{bytesReceived}\nDiagnostic bytes sent/received {diagnosticSent}/{diagnosticReceived}\nDiagnostics: {diagnostic}\n{(faulted?fault:diagnosticStatus)}",overlayStyle);
    }
    public void Dispose()
    {
        if(session.Net==null||session.Net.CustomMessagingManager==null)return;
        session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(InputChannel);
        session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(BatchChannel);
        session.Net.CustomMessagingManager.UnregisterNamedMessageHandler(DiagnosticChannel);
    }
}

/// <summary>Read-only canonical diagnostic walk; does not sample/advance random generators.</summary>
internal sealed class LockstepState
{
    [Serializable] internal sealed class Field { public string path,kind,value;public double number; }
    public int Tick;
    public Field[] Fields;
    public Dictionary<string,Field> ByPath;
    public string Hash;
    public long Bytes;
    private readonly List<Field> fields=new List<Field>();
    private readonly Dictionary<object,string> seen=new Dictionary<object,string>(ReferenceComparer.Instance);
    private static readonly HashSet<string> Excluded=new HashSet<string>(StringComparer.Ordinal)
    {"Rules","rules","Definition","definition","Progression","progression","catalog","monsters","waveTypes","spatial","bucketPool","minionPool","shotPool"};
    public static LockstepState Capture(MatchEngine engine,int tick,string results)
    {
        var state=new LockstepState{Tick=tick};state.Add("commands.results","discrete",results??"");state.Visit("engine",engine,0);
        state.Fields=state.fields.OrderBy(f=>f.path,StringComparer.Ordinal).ToArray();
        state.ByPath=state.Fields.ToDictionary(f=>f.path,StringComparer.Ordinal);
        using(var sha=SHA256.Create())
        {
            string canonical=string.Join("\n",state.Fields.Select(f=>f.path+"|"+f.kind+"|"+f.value));
            state.Hash=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(canonical))).Replace("-","");
        }
        return state;
    }
    private void Add(string path,string kind,string value,double number=0)
    {
        if(fields.Count>=100000||path.Length>512||value.Length>1024)throw new InvalidOperationException("State coverage limit exceeded; diagnostic capture stopped, not reported as equal.");
        fields.Add(new Field{path=path,kind=kind,value=value,number=number});Bytes+=(path.Length+value.Length)*2+96;
    }
    private void Visit(string path,object value,int depth)
    {
        if(depth>32)throw new InvalidOperationException("State diagnostic depth exceeded at "+path);
        if(value==null){Add(path,"discrete","null");return;}
        Type type=value.GetType();
        if(value is float f){Add(path,"float",f.ToString("R",CultureInfo.InvariantCulture)+" bits="+BitConverter.ToInt32(BitConverter.GetBytes(f),0).ToString("X8"),f);return;}
        if(value is double d){Add(path,"float",d.ToString("R",CultureInfo.InvariantCulture)+" bits="+BitConverter.DoubleToInt64Bits(d).ToString("X16"),d);return;}
        if(type.IsPrimitive||type.IsEnum||value is string||value is decimal){Add(path,"discrete",Convert.ToString(value,CultureInfo.InvariantCulture));return;}
        if(value is Delegate||value is UnityEngine.Object)return;
        if(!type.IsValueType)
        {
            if(seen.TryGetValue(value,out var first)){Add(path,"reference",first);return;}
            seen.Add(value,path);
        }
        if(value is IDictionary dictionary)
        {
            var entries=new List<DictionaryEntry>();foreach(DictionaryEntry item in dictionary)entries.Add(item);
            Add(path+".count","discrete",entries.Count.ToString(CultureInfo.InvariantCulture));
            foreach(var item in entries.OrderBy(item=>Key(item.Key),StringComparer.Ordinal))Visit(path+"["+Key(item.Key)+"]",item.Value,depth+1);
            return;
        }
        if(value is IEnumerable enumerable)
        {
            var items=new List<object>();foreach(var item in enumerable)items.Add(item);
            if(type.IsGenericType&&type.GetGenericTypeDefinition()==typeof(HashSet<>))items=items.OrderBy(Key,StringComparer.Ordinal).ToList();
            Add(path+".count","discrete",items.Count.ToString(CultureInfo.InvariantCulture));
            for(int i=0;i<items.Count;i++)Visit(path+"["+i+"]",items[i],depth+1);
            return;
        }
        var members=type.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).OrderBy(f=>f.Name,StringComparer.Ordinal);
        bool any=false;
        foreach(var member in members)
        {
            string name=member.Name;
            if(name.StartsWith("<",StringComparison.Ordinal)&&name.Contains(">"))name=name.Substring(1,name.IndexOf('>')-1);
            if(Excluded.Contains(name)||typeof(Delegate).IsAssignableFrom(member.FieldType))continue;
            any=true;Visit(path+"."+name,member.GetValue(value),depth+1);
        }
        if(!any)Add(path,"discrete",type.FullName+" (no accessible instance fields)");
    }
    private static string Key(object value)
    {
        if(value is Vector2Int cell)return cell.x+","+cell.y;
        return Convert.ToString(value,CultureInfo.InvariantCulture)??"null";
    }
    private sealed class ReferenceComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceComparer Instance=new ReferenceComparer();
        public new bool Equals(object a,object b)=>ReferenceEquals(a,b);
        public int GetHashCode(object value)=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value);
    }
}
