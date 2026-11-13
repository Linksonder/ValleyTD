using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;

/// <summary>Session membership and loading only. Match rules, commands, rendering and networking live in separate services.</summary>
[DisallowMultipleComponent]
public sealed class MatchSession : MonoBehaviour
{
    public enum SessionPhase { Menu, Connecting, Lobby, Playing, Ended }
    [Serializable] public sealed class Player { public ulong clientId;public int board;public bool ready,bot; }
    [Serializable] public sealed class LobbyState { public string matchId,reason;public SessionPhase phase;public Player[] players=Array.Empty<Player>(); }
    [Serializable] private sealed class ReadyCommand { public bool ready; }
    private const string StateMessage="match.lobby.v6",ReadyMessage="match.ready.v6",Protocol="valley-match/6:";
    [SerializeField] private string boardScene="TowerDefenseMap",boardRevision="development";
    [SerializeField] private ushort defaultPort=7777;
    [SerializeField] private MatchRules rules=new MatchRules();
    private NetworkManager network;
    private UnityTransport transport;
    private LobbyState state=new LobbyState{phase=SessionPhase.Menu};
    private readonly HashSet<ulong> pending=new HashSet<ulong>();
    private string address="127.0.0.1",portText="7777",status="";
    private bool registered,closing,boardLoading,returnPending,localSimulation,testMode,autoReady;
    private float deadline,exitAt,nextAddress;
    private string[] hostAddresses=Array.Empty<string>();
    private MatchRuntime runtime;
    private GUIStyle titleStyle,bodyStyle,buttonStyle,fieldStyle;
    public SessionPhase Phase=>state.phase;
    public int PlayerCount=>state.players.Length;
    public int LocalBoard=>localSimulation?0:network!=null&&network.IsConnectedClient?state.players.FirstOrDefault(p=>!p.bot&&p.clientId==network.LocalClientId)?.board??-1:-1;
    public bool IsAuthority=>localSimulation||(network!=null&&network.IsServer);
    public NetworkManager Net=>network;
    public LobbyState State=>state;
    public MatchRules Rules=>rules;
    public MatchRuntime Runtime=>runtime;
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);if(rules==null)rules=new MatchRules();
        transport=gameObject.AddComponent<UnityTransport>();network=gameObject.AddComponent<NetworkManager>();
        network.NetworkConfig=new NetworkConfig{NetworkTransport=transport,EnableSceneManagement=false,ConnectionApproval=true,PlayerPrefab=null,TickRate=30,ClientConnectionBufferTimeout=10,ProtocolVersion=6};
        network.ConnectionApprovalCallback+=Approve;network.OnClientConnectedCallback+=Connected;network.OnClientDisconnectCallback+=Disconnected;network.OnTransportFailure+=TransportFailed;
        portText=defaultPort.ToString(CultureInfo.InvariantCulture);
    }
    private IEnumerator Start()
    {
        yield return null;var args=Environment.GetCommandLineArgs();testMode=args.Contains("--td-test");autoReady=args.Contains("--td-ready");
        string port=Argument(args,"--td-port");if(port!=null)portText=port;
        if(float.TryParse(Argument(args,"--td-exit-after"),NumberStyles.Float,CultureInfo.InvariantCulture,out float seconds))exitAt=Time.unscaledTime+seconds;
        if(args.Contains("--td-host"))StartHost();string join=Argument(args,"--td-join");if(join!=null){address=join;Join();}
        if(args.Contains("--td-bots"))StartSimulation(8,args.Contains("--td-all-bots"));
    }
    private static string Argument(string[] args,string key){int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
    private bool Configure()
    {
        if(network.IsListening||network.ShutdownInProgress||boardLoading||returnPending||closing)return false;
        if(!ushort.TryParse(portText,out ushort port)||port==0){status="Enter a port from 1 to 65535.";return false;}
        address=address.Trim();if(address.Length==0){status="Enter the host address.";return false;}
        localSimulation=false;pending.Clear();registered=false;
        network.NetworkConfig.ConnectionData=Encoding.UTF8.GetBytes(Protocol+boardRevision);transport.SetConnectionData(address,port,"0.0.0.0");
        state=new LobbyState{phase=SessionPhase.Connecting};status="Connecting…";deadline=Time.unscaledTime+12;return true;
    }
    public bool StartHost()
    {
        if(!Configure())return false;state=new LobbyState{phase=SessionPhase.Lobby,matchId=Guid.NewGuid().ToString("N")};
        if(!network.StartHost()){Failure("Could not host. Check whether the port is already in use.");return false;}
        Register();Broadcast();hostAddresses=LanAddress.GetIPv4Addresses();Debug.Log("MATCH_HOST_STARTED port="+portText);return true;
    }
    public bool Join()
    {
        if(!Configure())return false;if(!network.StartClient()){Failure("Could not connect to the host.");return false;}Register();return true;
    }
    public bool StartSimulation(int count,bool allBots=false)
    {
        if(count<2||count>8||network.IsListening||boardLoading||returnPending)return false;
        localSimulation=true;state=new LobbyState{phase=SessionPhase.Lobby,matchId=Guid.NewGuid().ToString("N"),players=Enumerable.Range(0,count).Select(i=>new Player{board=i,bot=allBots||i>0,ready=true,clientId=(ulong)i}).ToArray()};
        return StartMatch();
    }
    public bool AddBot()
    {
        if(!network.IsServer||state.phase!=SessionPhase.Lobby||PlayerCount+pending.Count>=8)return false;
        var list=state.players.ToList();list.Add(new Player{board=list.Count,bot=true,ready=true,clientId=ulong.MaxValue-(ulong)list.Count});state.players=list.ToArray();Broadcast();return true;
    }
    public bool StartMatch()
    {
        if(!IsAuthority||state.phase!=SessionPhase.Lobby||pending.Count>0||PlayerCount<2||PlayerCount>8||!state.players.All(p=>p.ready))return false;
        state.phase=SessionPhase.Playing;Broadcast();Debug.Log("MATCH_STARTED players="+PlayerCount);return true;
    }
    private void Register()
    {
        if(registered||network.CustomMessagingManager==null)return;
        network.CustomMessagingManager.RegisterNamedMessageHandler(StateMessage,ReceiveState);network.CustomMessagingManager.RegisterNamedMessageHandler(ReadyMessage,ReceiveReady);registered=true;
    }
    private void Approve(NetworkManager.ConnectionApprovalRequest request,NetworkManager.ConnectionApprovalResponse response)
    {
        bool host=request.ClientNetworkId==0,compatible=Encoding.UTF8.GetString(request.Payload??Array.Empty<byte>())==Protocol+boardRevision;
        response.Approved=compatible&&(host||(state.phase==SessionPhase.Lobby&&PlayerCount+pending.Count<8));response.CreatePlayerObject=false;response.Pending=false;
        response.Reason=compatible?"Match full or already started.":"Different game version or map. Use the same version.";
        if(response.Approved&&!host)pending.Add(request.ClientNetworkId);
    }
    private void Connected(ulong id)
    {
        Register();if(!network.IsServer)return;pending.Remove(id);
        if(state.players.Any(p=>!p.bot&&p.clientId==id))return;
        state.players=state.players.Concat(new[]{new Player{clientId=id,board=PlayerCount}}).ToArray();Broadcast();
    }
    public void SetReady(bool ready)
    {
        if(state.phase!=SessionPhase.Lobby||!network.IsConnectedClient)return;
        if(network.IsServer)ApplyReady(network.LocalClientId,ready);else Send(ReadyMessage,0,JsonUtility.ToJson(new ReadyCommand{ready=ready}));
    }
    private void ApplyReady(ulong sender,bool ready){var player=state.players.FirstOrDefault(p=>!p.bot&&p.clientId==sender);if(player==null||state.phase!=SessionPhase.Lobby)return;player.ready=ready;Broadcast();}
    private void ReceiveReady(ulong sender,FastBufferReader reader)
    {
        if(!network.IsServer||state.phase!=SessionPhase.Lobby||reader.Length>256)return;
        try{reader.ReadValueSafe(out string json);var command=JsonUtility.FromJson<ReadyCommand>(json);if(command!=null)ApplyReady(sender,command.ready);}catch(Exception e){Debug.LogWarning(e.Message);}
    }
    private void Send(string message,ulong recipient,string json)
    {
        using(var writer=new FastBufferWriter(4096,Allocator.Temp)){writer.WriteValueSafe(json);network.CustomMessagingManager.SendNamedMessage(message,recipient,writer,NetworkDelivery.ReliableSequenced);}
    }
    private void Broadcast()
    {
        if(network.IsServer)foreach(var player in state.players.Where(p=>!p.bot&&p.clientId!=network.LocalClientId))Send(StateMessage,player.clientId,JsonUtility.ToJson(state));
        ApplyState(state);
    }
    private void ReceiveState(ulong sender,FastBufferReader reader)
    {
        if(network.IsServer||sender!=0||reader.Length>4096)return;
        try
        {
            reader.ReadValueSafe(out string json);var update=JsonUtility.FromJson<LobbyState>(json);
            if(update==null||update.players==null||update.players.Length>8||update.players.Where((p,i)=>p==null||p.board!=i).Any())return;ApplyState(update);
        }
        catch(Exception e){Debug.LogWarning(e.Message);}
    }
    private void ApplyState(LobbyState update)
    {
        state=update;
        if(state.phase==SessionPhase.Lobby)status=PlayerCount+" / 8 spelers verbonden";
        if(state.phase==SessionPhase.Playing&&runtime==null&&!boardLoading)StartCoroutine(LoadBoard());
        if(state.phase==SessionPhase.Ended){status=state.reason;StopBoard();}
    }
    private IEnumerator LoadBoard()
    {
        boardLoading=true;var operation=SceneManager.LoadSceneAsync(boardScene,LoadSceneMode.Additive);yield return operation;boardLoading=false;
        if(closing||state.phase!=SessionPhase.Playing){StopBoard();yield break;}
        Scene scene=SceneManager.GetSceneByName(boardScene);SceneManager.SetActiveScene(scene);
        runtime=gameObject.AddComponent<MatchRuntime>();
        try{runtime.Initialize(this,scene);}catch(Exception e){Debug.LogException(e);Failure("The match could not initialize: "+e.Message);}
    }
    private void StopBoard()
    {
        if(runtime!=null){Destroy(runtime);runtime=null;}
        Scene scene=SceneManager.GetSceneByName(boardScene);if(scene.IsValid()&&scene.isLoaded)foreach(var root in scene.GetRootGameObjects())root.SetActive(false);
    }
    private void Disconnected(ulong id)
    {
        if(closing)return;pending.Remove(id);
        if(network.IsServer)
        {
            var player=state.players.FirstOrDefault(p=>!p.bot&&p.clientId==id);if(player==null)return;
            if(state.phase==SessionPhase.Playing)
            {
                player.bot=true;player.ready=true;runtime?.Engine?.EnableBot(player.board);Broadcast();
            }
            else{state.players=state.players.Where(p=>p!=player).ToArray();for(int i=0;i<PlayerCount;i++){state.players[i].board=i;if(!state.players[i].bot)state.players[i].ready=false;}Broadcast();}
        }
        else if(id==network.LocalClientId)Failure(string.IsNullOrEmpty(network.DisconnectReason)?"Connection to the host was lost.":network.DisconnectReason);
    }
    private void TransportFailed()=>Failure("The network connection failed.");
    private void Failure(string reason){state.phase=SessionPhase.Ended;state.reason=reason;status=reason;StopBoard();if(network.IsListening)network.Shutdown();Debug.LogWarning("MATCH_FAILED "+reason);}
    public void ReturnToMenu(){if(returnPending)return;returnPending=true;closing=true;state.phase=SessionPhase.Ended;if(network.IsListening)network.Shutdown();StopBoard();StartCoroutine(ReturnRoutine());}
    private IEnumerator ReturnRoutine()
    {
        while(boardLoading)yield return null;var scene=SceneManager.GetSceneByName(boardScene);if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        while(network.ShutdownInProgress)yield return null;state=new LobbyState{phase=SessionPhase.Menu};status="";registered=false;closing=false;localSimulation=false;returnPending=false;
    }
    private void Update()
    {
        if(network.IsHost&&Time.unscaledTime>=nextAddress){nextAddress=Time.unscaledTime+5;hostAddresses=LanAddress.GetIPv4Addresses();}
        if(state.phase==SessionPhase.Connecting&&Time.unscaledTime>deadline)Failure("No response from the host.");
        if(autoReady&&state.phase==SessionPhase.Lobby&&network.IsConnectedClient)
        {
            var me=state.players.FirstOrDefault(p=>!p.bot&&p.clientId==network.LocalClientId);if(me!=null&&!me.ready)SetReady(true);
            if(network.IsServer&&PlayerCount>=2&&state.players.All(p=>p.ready))StartMatch();
        }
        if(testMode&&exitAt>0&&Time.unscaledTime>=exitAt)Application.Quit();
    }
    private void OnApplicationQuit(){closing=true;if(network!=null&&network.IsListening)network.Shutdown();}
    private void OnDestroy(){if(network==null)return;network.ConnectionApprovalCallback-=Approve;network.OnClientConnectedCallback-=Connected;network.OnClientDisconnectCallback-=Disconnected;network.OnTransportFailure-=TransportFailed;}
    private void OnGUI()
    {
        if(testMode)return;
        if(titleStyle==null){titleStyle=new GUIStyle(GUI.skin.label){fontSize=30,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};bodyStyle=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true};buttonStyle=new GUIStyle(GUI.skin.button){fontSize=18,fixedHeight=37};fieldStyle=new GUIStyle(GUI.skin.textField){fontSize=20,fixedHeight=32};}
        if(state.phase==SessionPhase.Playing)
        {
            if(GUI.Button(new Rect(Screen.width-160,12,148,38),"Verlaat match"))ReturnToMenu();
            if(network.IsHost)GUI.Label(new Rect(12,12,300,36),"Host: "+hostAddresses.FirstOrDefault()+":"+portText,bodyStyle);return;
        }
        var old=GUI.color;GUI.color=new Color(.075f,.105f,.105f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=old;
        float width=Mathf.Min(560,Screen.width-24),height=Mathf.Min(650,Screen.height-24);GUILayout.BeginArea(new Rect((Screen.width-width)/2,(Screen.height-height)/2,width,height),GUI.skin.box);
        GUILayout.Label("VALLEY BATTLES",titleStyle);GUILayout.Label("2–8 spelers · testversie",bodyStyle);GUI.enabled=!returnPending;
        if(state.phase==SessionPhase.Menu)
        {
            GUILayout.Label("Host-adres",bodyStyle);address=GUILayout.TextField(address,64,fieldStyle);GUILayout.Label("Poort",bodyStyle);portText=GUILayout.TextField(portText,5,fieldStyle);
            if(GUILayout.Button("Host lokaal / LAN",buttonStyle))StartHost();if(GUILayout.Button("Join match",buttonStyle))Join();
            if(GUILayout.Button("Jij + 7 bots",buttonStyle))StartSimulation(8);if(GUILayout.Button("8 bots — observeren",buttonStyle))StartSimulation(8,true);
            if(GUILayout.Button("Solo",buttonStyle)){closing=true;Destroy(gameObject);SceneManager.LoadScene(boardScene);}
            GUILayout.Label("Bots draaien lokaal op de host; geen extra laptops nodig.",bodyStyle);
        }
        else
        {
            GUILayout.Label(status,bodyStyle);
            if(network.IsHost){GUILayout.Label("Lokaal IP: "+hostAddresses.FirstOrDefault()+" · Poort "+portText,bodyStyle);if(GUILayout.Button("Copy IP"))GUIUtility.systemCopyBuffer=hostAddresses.FirstOrDefault()??"";}
            foreach(var player in state.players)GUILayout.Label((player.bot?"Bot ":"Speler ")+(player.board+1)+" — "+(player.ready?"Ready":"Niet ready"),bodyStyle);
            if(state.phase==SessionPhase.Lobby)
            {
                var me=state.players.FirstOrDefault(p=>!p.bot&&p.clientId==network.LocalClientId);if(me!=null&&GUILayout.Button(me.ready?"Niet ready":"Ready",buttonStyle))SetReady(!me.ready);
                if(network.IsServer)
                {
                    GUI.enabled=PlayerCount+pending.Count<8;if(GUILayout.Button("+ Bot",buttonStyle))AddBot();
                    GUI.enabled=PlayerCount>=2&&state.players.All(p=>p.ready);if(GUILayout.Button("Start match",buttonStyle))StartMatch();GUI.enabled=true;
                }
            }
            if(GUILayout.Button("Terug naar menu",buttonStyle))ReturnToMenu();
        }
        GUI.enabled=true;GUILayout.EndArea();
    }
}




