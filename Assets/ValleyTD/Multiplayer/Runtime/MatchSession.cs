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
using ValleyTD.Monsters;
using ValleyTD.Towers;

/// <summary>Session membership and loading only. Match rules, commands, rendering and networking live in separate services.</summary>
[DisallowMultipleComponent]
public sealed partial class MatchSession : MonoBehaviour
{
    public enum SessionPhase { Menu, Connecting, Lobby, Playing, Ended }
    public enum NetworkingMode { OwnerSnapshots = 0, Lockstep = 1 }
    [Serializable] public sealed class Player { public ulong clientId;public int board;public bool ready,bot,replacement;public string name; }
    [Serializable] private sealed class JoinIdentity { public string token,name; }
    [Serializable] public sealed class LobbyState { public string matchId,reason;public SessionPhase phase;public Player[] players=Array.Empty<Player>();public bool lockstep,lockstepDiagnostics;public float lockstepBufferSeconds=.2f; }
    [Serializable] private sealed class ReadyCommand { public bool ready; }
    private const string StateMessage="match.lobby.v25",ReadyMessage="match.ready.v25",Protocol="valley-match/37:";
    private string playerName="Player";
    private readonly Dictionary<ulong,string> approvedNames=new Dictionary<ulong,string>();
    private static string CleanName(string value)
    {
        var name=new string((value??"").Where(c=>!char.IsControl(c)&&!char.IsSurrogate(c)&&c!='<'&&c!='>').ToArray()).Trim();
        return name.Length==0?"Player":name.Substring(0,Math.Min(10,name.Length));
    }
    public string PlayerName(Player player)=>player.bot?"Bot":CleanName(player.name);
    private string compatibilityToken;
    [SerializeField] private string boardScene="TowerDefense",boardRevision="development";
    [SerializeField] private ushort defaultPort=7777;
    [SerializeField] private MatchRules rules=new MatchRules();
    [SerializeField,Tooltip("New seed for each normal match. Disable to replay Rules.seed.")] private bool randomizeSeed=true;
    [SerializeField] private NetworkingMode networkingMode=NetworkingMode.Lockstep;
    [SerializeField,Range(.05f,1f)] private float lockstepBufferSeconds=.2f;
    [SerializeField,Tooltip("Expensive per-tick state comparison. Only for short tests with two human players.")] private bool lockstepDiagnostics;
    public bool LockstepActive=>state.lockstep;
    private NetworkManager network;
    private UnityTransport transport;
    private LobbyState state=new LobbyState{phase=SessionPhase.Menu};
    private readonly HashSet<ulong> pending=new HashSet<ulong>();
    private string address="127.0.0.1",portText="7777",status="";
    private bool registered,closing,boardLoading,returnPending,localSimulation,testMode,autoReady;
    private AsyncOperation boardLoadOperation;
    private float loadingStarted;
    private bool soundSettingsOpen,matchMenuOpen;
    private GameObject settingsInputShield;
    public bool SoundSettingsOpen=>soundSettingsOpen;
    private bool directSoloScene;
    private string LoadedBoardScene => !directSoloScene && localSimulation && PlayerCount == 1 ? "Singleplayer" : boardScene;
    private float deadline,exitAt,nextAddress;
    private string[] hostAddresses=Array.Empty<string>();
    private MatchRuntime runtime;
    private GUIStyle titleStyle,bodyStyle,buttonStyle,fieldStyle,menuStyle;
    private GUIStyle sectionStyle,hintStyle,subtitleStyle;
    private GUIStyle menuActionStyle,menuJournalStyle,menuTabStyle,selectedMenuTabStyle,menuHeadingStyle,menuTitleStyle,menuInfoStyle;
    private Vector2 menuActionScroll;
    private int menuTab;
    [SerializeField] private HexMap journalMap;
    [SerializeField] private UnityEngine.Rendering.VolumeProfile journalLightingProfile;
    private TowerShop menuJournal;
    private void OpenMenuJournal(bool maze)
    {
        if(menuJournal!=null)Destroy(menuJournal.gameObject);
        menuJournal=TowerShop.CreateMenuJournal(journalMap,maze,journalLightingProfile);
        menuJournal.transform.SetParent(transform,false);
    }
    public SessionPhase Phase=>state.phase;
    public int PlayerCount=>state.players.Length;
    private int Capacity=>6;
    public int LocalBoard=>localSimulation?0:network!=null&&network.IsConnectedClient?state.players.FirstOrDefault(p=>!p.bot&&p.clientId==network.LocalClientId)?.board??-1:-1;
    public bool IsAuthority=>localSimulation||(network!=null&&network.IsServer);
    public NetworkManager Net=>network;
    public LobbyState State=>state;
    public MatchRules Rules=>rules;
    public MatchRuntime Runtime=>runtime;
    internal void StartDirectSolo(Scene scene)
    {
        localSimulation=true;directSoloScene=true;boardScene=scene.name;ChooseSeed();
        state=new LobbyState{phase=SessionPhase.Playing,matchId=Guid.NewGuid().ToString("N"),players=new[]{new Player{board=0,ready=true,name=CleanName(playerName)}}};
        runtime=gameObject.AddComponent<MatchRuntime>();
        try{runtime.Initialize(this,scene);}catch(Exception e){Debug.LogException(e);Failure("Solo could not initialize: "+e.Message);}
    }
    private void Awake()
    {
        DontDestroyOnLoad(gameObject);if(rules==null)rules=new MatchRules();rules.UpgradeLegacyOpening();rules.openingFreeRaises=0;
        transport=gameObject.AddComponent<UnityTransport>();network=gameObject.AddComponent<NetworkManager>();
        transport.MaxPacketQueueSize=1024;
        network.NetworkConfig=new NetworkConfig{NetworkTransport=transport,EnableSceneManagement=false,ConnectionApproval=true,PlayerPrefab=null,TickRate=30,ClientConnectionBufferTimeout=10,ProtocolVersion=33};
        network.ConnectionApprovalCallback+=Approve;network.OnClientConnectedCallback+=Connected;network.OnClientDisconnectCallback+=Disconnected;network.OnTransportFailure+=TransportFailed;
        portText=defaultPort.ToString(CultureInfo.InvariantCulture);
        playerName=CleanName(PlayerPrefs.GetString("ValleyTD.PlayerName","Player"));
    }
    private IEnumerator Start()
    {
        yield return null;var args=Environment.GetCommandLineArgs();testMode=args.Contains("--td-test");autoReady=args.Contains("--td-ready");
#if UNITY_EDITOR
        if(!args.Contains("--td-host")&&Argument(args,"--td-join")==null&&!args.Contains("--td-solo")&&!args.Contains("--td-bots"))
        {
            string role=EditorMultiplayerRole();
            if(role!=null)
            {
                yield return StartEditorLockstep(role);
                yield break;
            }
        }
#endif
        string port=Argument(args,"--td-port");if(port!=null)portText=port;
        if(float.TryParse(Argument(args,"--td-exit-after"),NumberStyles.Float,CultureInfo.InvariantCulture,out float seconds))exitAt=Time.unscaledTime+seconds;
        if(args.Contains("--td-host"))StartHost();string join=Argument(args,"--td-join");if(join!=null){address=join;Join();}
        if(args.Contains("--td-bots"))StartSimulation(Capacity,args.Contains("--td-all-bots"));
        if(args.Contains("--td-solo"))StartSimulation(1);
    }
#if UNITY_EDITOR
    private static string EditorMultiplayerRole()
    {
        // The package is editor tooling and may still be resolving after a checkout.
        // Call its public tag API without making player builds depend on that assembly.
        var type=Type.GetType("Unity.Multiplayer.Playmode.CurrentPlayer, Unity.Multiplayer.Playmode");
        var readTags=type?.GetMethod("ReadOnlyTags",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static);
        if(readTags==null)return null;
        try
        {
            var tags=readTags.Invoke(null,null) as string[];
            bool host=tags!=null&&tags.Contains("ValleyTD-Host"),client=tags!=null&&tags.Contains("ValleyTD-Client");
            if(host&&client){Debug.LogError("Assign only one ValleyTD role tag per editor player.");return null;}
            return host?"host":client?"client":null;
        }
        catch(Exception error){Debug.LogWarning("Could not read Multiplayer Play Mode tags: "+error.GetBaseException().Message);return null;}
    }
    private IEnumerator StartEditorLockstep(string role)
    {
        networkingMode=NetworkingMode.Lockstep;autoReady=true;
        playerName=role=="host"?"EditorHost":"EditorPeer";
        address="127.0.0.1";portText=defaultPort.ToString(CultureInfo.InvariantCulture);
        Application.runInBackground=true;
        Debug.Log("LOCKSTEP_EDITOR_AUTOSTART role="+role+" port="+portText);
        if(role=="host")
        {
            StartHost();yield break;
        }
        // Virtual Players may enter Play Mode before the main editor finishes loading.
        double stopAt=Time.realtimeSinceStartupAsDouble+45;
        double nextAttempt=0;
        while(Time.realtimeSinceStartupAsDouble<stopAt&&!closing)
        {
            if(state.phase==SessionPhase.Lobby||state.phase==SessionPhase.Playing)yield break;
            if(state.phase==SessionPhase.Ended&&!returnPending)
            {
                ReturnToMenu();
                while(returnPending)yield return null;
            }
            if(state.phase==SessionPhase.Menu&&!returnPending&&!network.ShutdownInProgress&&Time.realtimeSinceStartupAsDouble>=nextAttempt)
            {
                Join();nextAttempt=Time.realtimeSinceStartupAsDouble+2;
            }
            yield return null;
        }
        Debug.LogWarning("Lockstep editor client could not find the host. Check the main editor's ValleyTD-Host tag and LAN port.");
    }
#endif
    private static string Argument(string[] args,string key){int i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:null;}
    private void ChooseSeed(){rules.UpgradeLegacyOpening();rules.openingFreeRaises=0;if(randomizeSeed&&!Environment.GetCommandLineArgs().Contains("--td-test"))rules.seed=Guid.NewGuid().GetHashCode();}
    private string BuildCompatibilityToken()
    {
        var catalog=Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if(catalog==null)throw new InvalidOperationException("Monster catalog is missing.");
        return Protocol+boardRevision+":six-ring-v1"+":"+catalog.CompatibilityHash()+":"+BalanceSimulation.Hash(JsonUtility.ToJson(WaveSettingsAsset.LoadSettings()))+":"+TowerProgressionAsset.Load().CompatibilityHash();
    }
    private bool Configure(bool online=false)
    {
        if(onlineBusy||onlineSession!=null||network.IsListening||network.ShutdownInProgress||boardLoading||returnPending||closing)return false;
        ushort port=defaultPort;
        if(!online&&(!ushort.TryParse(portText,out port)||port==0)){status="Enter a port from 1 to 65535.";return false;}
        address=address.Trim();if(!online&&address.Length==0){status="Enter the host address.";return false;}
        localSimulation=false;pending.Clear();registered=false;
        try{compatibilityToken=BuildCompatibilityToken();}
        catch(Exception e){status=e.Message;return false;}
        playerName=CleanName(playerName);PlayerPrefs.SetString("ValleyTD.PlayerName",playerName);approvedNames.Clear();
        network.NetworkConfig.ConnectionData=Encoding.UTF8.GetBytes(JsonUtility.ToJson(new JoinIdentity{token=compatibilityToken,name=playerName}));
        if(!online)transport.SetConnectionData(address,port,"0.0.0.0");
        state=new LobbyState{phase=SessionPhase.Connecting};status="Connecting…";deadline=Time.unscaledTime+12;return true;
    }
    public bool StartHost()
    {
        if(!Configure())return false;ChooseSeed();state=new LobbyState{phase=SessionPhase.Lobby,matchId=Guid.NewGuid().ToString("N")};
        if(!network.StartHost()){Failure("Could not host. Check whether the port is already in use.");return false;}
        Register();Broadcast();hostAddresses=LanAddress.GetIPv4Addresses();Debug.Log("MATCH_HOST_STARTED port="+portText);return true;
    }
    public bool Join()
    {
        if(!Configure())return false;if(!network.StartClient()){Failure("Could not connect to the host.");return false;}Register();return true;
    }
    public bool StartSimulation(int count,bool allBots=false)
    {
        if(onlineBusy||onlineSession!=null||count<1||count>Capacity||network.IsListening||boardLoading||returnPending||closing||state.phase!=SessionPhase.Menu)return false;
        ChooseSeed();
        localSimulation=true;state=new LobbyState{phase=SessionPhase.Lobby,matchId=Guid.NewGuid().ToString("N"),players=Enumerable.Range(0,count).Select(i=>new Player{board=i,bot=allBots||i>0,ready=true,clientId=(ulong)i,name=CleanName(playerName)}).ToArray()};
        return StartMatch();
    }
    public bool AddBot()
    {
        if(!network.IsServer||state.phase!=SessionPhase.Lobby||PlayerCount+pending.Count>=Capacity)return false;
        var list=state.players.ToList();list.Add(new Player{board=list.Count,bot=true,ready=true,clientId=ulong.MaxValue-(ulong)list.Count});state.players=list.ToArray();Broadcast();return true;
    }
    public bool StartMatch()
    {
        if(onlineBusy||!IsAuthority||state.phase!=SessionPhase.Lobby||pending.Count>0||PlayerCount<(localSimulation?1:2)||PlayerCount>Capacity||!state.players.All(p=>p.ready))return false;
        var launchArgs=Environment.GetCommandLineArgs();
        state.lockstep=!localSimulation&&(networkingMode==NetworkingMode.Lockstep||launchArgs.Contains("--td-lockstep"));
        float selectedBuffer=lockstepBufferSeconds;
        if(float.TryParse(Argument(launchArgs,"--td-lockstep-buffer-ms"),NumberStyles.Float,CultureInfo.InvariantCulture,out float bufferMs)&&!float.IsNaN(bufferMs)&&!float.IsInfinity(bufferMs))selectedBuffer=bufferMs/1000f;
        state.lockstepBufferSeconds=Mathf.Clamp(selectedBuffer,.05f,1f);
        state.lockstepDiagnostics=state.lockstep&&lockstepDiagnostics&&!launchArgs.Contains("--td-lockstep-no-diagnostics");
        if(state.lockstepDiagnostics&&state.players.Count(p=>!p.bot)!=2)
        {
            state.lockstepDiagnostics=false;
            Debug.LogWarning("Full lockstep diagnostics require two human players. Starting without diagnostics.");
        }
        state.phase=SessionPhase.Playing;Broadcast();Debug.Log($"MATCH_STARTED players={PlayerCount} seed={rules.seed} lockstep={state.lockstep} diagnostics={state.lockstepDiagnostics}");return true;
    }
    private void Register()
    {
        if(registered||network.CustomMessagingManager==null)return;
        network.CustomMessagingManager.RegisterNamedMessageHandler(StateMessage,ReceiveState);network.CustomMessagingManager.RegisterNamedMessageHandler(ReadyMessage,ReceiveReady);registered=true;
    }
    private void Approve(NetworkManager.ConnectionApprovalRequest request,NetworkManager.ConnectionApprovalResponse response)
    {
        JoinIdentity identity=null;
        try{if(request.Payload!=null&&request.Payload.Length<=1024)identity=JsonUtility.FromJson<JoinIdentity>(Encoding.UTF8.GetString(request.Payload));}catch(ArgumentException){}
        string peerToken=identity?.token;
        bool host=request.ClientNetworkId==0,compatible=peerToken==compatibilityToken;
        response.Approved=compatible&&(host||(state.phase==SessionPhase.Lobby&&PlayerCount+pending.Count<Capacity));response.CreatePlayerObject=false;response.Pending=false;
        response.Reason=compatible?"Match full or already started.":CompatibilityMismatch(peerToken);
        if(!compatible&&!host){status="Join rejected: "+response.Reason;Debug.LogWarning(status);}
        if(response.Approved&&!host)pending.Add(request.ClientNetworkId);
        if(response.Approved)approvedNames[request.ClientNetworkId]=CleanName(identity?.name);
    }
    private string CompatibilityMismatch(string peerToken)
    {
        string[] local=(compatibilityToken??"").Split(':'),peer=(peerToken??"").Split(':');
        if(local.Length!=6||peer.Length!=6)return "Different network protocol or missing compatibility data. Use the same build.";
        string[] parts={"Network protocol","Map revision","Board layout","Monster catalog","Wave settings","Tower settings"};
        var differences=new List<string>();
        for(int i=0;i<parts.Length;i++)
        {
            if(local[i]==peer[i])continue;
            // Hash prefixes identify the differing data without filling the menu.
            string ours=local[i],theirs=peer[i];
            if(i>=3){ours=ours.Substring(0,Math.Min(12,ours.Length));theirs=theirs.Substring(0,Math.Min(12,theirs.Length));}
            differences.Add(parts[i]+" differs (host: "+ours+", joining player: "+theirs+")");
        }
        return string.Join("; ",differences)+". Open the same Multiplayer scene and use matching game data.";
    }
    private void Connected(ulong id)
    {
        Register();if(!network.IsServer)return;pending.Remove(id);
        if(state.players.Any(p=>!p.bot&&p.clientId==id))return;
        string name=approvedNames.TryGetValue(id,out var approved)?approved:id==network.LocalClientId?CleanName(playerName):"Player";approvedNames.Remove(id);
        state.players=state.players.Concat(new[]{new Player{clientId=id,board=PlayerCount,name=name}}).ToArray();Broadcast();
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
        using(var writer=new FastBufferWriter(4096,Allocator.Temp)){writer.WriteValueSafe(json);network.CustomMessagingManager.SendNamedMessage(message,recipient,writer,NetworkDelivery.ReliableFragmentedSequenced);}
    }
    private void Broadcast()
    {
        RequestOnlineListingUpdate();
        if(network.IsServer)foreach(var player in state.players.Where(p=>!p.bot&&p.clientId!=network.LocalClientId))Send(StateMessage,player.clientId,JsonUtility.ToJson(state));
        ApplyState(state);
    }
    private void ReceiveState(ulong sender,FastBufferReader reader)
    {
        if(network.IsServer||sender!=0||reader.Length>4096)return;
        try
        {
            reader.ReadValueSafe(out string json);var update=JsonUtility.FromJson<LobbyState>(json);
            if(update==null||update.players==null||update.players.Length>Capacity||update.players.Where((p,i)=>p==null||p.board!=i).Any())return;ApplyState(update);
        }
        catch(Exception e){Debug.LogWarning(e.Message);}
    }
    private void ApplyState(LobbyState update)
    {
        state=update;
        if(state.phase==SessionPhase.Lobby)status=PlayerCount+" / "+Capacity+" spelers verbonden";
        if(state.phase==SessionPhase.Playing&&runtime==null&&!boardLoading)StartCoroutine(LoadBoard());
        if(state.phase==SessionPhase.Ended){status=state.reason;StopBoard();}
    }
    private IEnumerator LoadBoard()
    {
        double loadStarted=Time.realtimeSinceStartupAsDouble;
        boardLoading=true;loadingStarted=Time.unscaledTime;
        // Paint the loading screen before starting scene deserialization.
        yield return null;
        yield return new WaitForEndOfFrame();
        if(closing||state.phase!=SessionPhase.Playing){boardLoading=false;yield break;}
        boardLoadOperation=SceneManager.LoadSceneAsync(LoadedBoardScene,LoadSceneMode.Additive);
        yield return boardLoadOperation;
        boardLoadOperation=null;
        Debug.Log($"TD_PERF scene_load scene={LoadedBoardScene} ms={(Time.realtimeSinceStartupAsDouble-loadStarted)*1000:F1}");
        if(closing||state.phase!=SessionPhase.Playing){boardLoading=false;StopBoard();yield break;}
        Scene scene=SceneManager.GetSceneByName(LoadedBoardScene);SceneManager.SetActiveScene(scene);
        runtime=gameObject.AddComponent<MatchRuntime>();
        try{runtime.Initialize(this,scene);}catch(Exception e){Debug.LogException(e);Failure("The match could not initialize: "+e.Message);}
        finally{boardLoading=false;}
    }
    private void StopBoard()
    {
        if(runtime!=null){Destroy(runtime);runtime=null;}
        Scene scene=SceneManager.GetSceneByName(LoadedBoardScene);if(scene.IsValid()&&scene.isLoaded)foreach(var root in scene.GetRootGameObjects())root.SetActive(false);
    }
    private void Disconnected(ulong id)
    {
        if(closing||state.phase==SessionPhase.Ended)return;pending.Remove(id);approvedNames.Remove(id);
        if(network.IsServer)
        {
            var player=state.players.FirstOrDefault(p=>!p.bot&&p.clientId==id);if(player==null)return;
            if(state.phase==SessionPhase.Playing)
            {
                if(id==network.LocalClientId)return;
                player.bot=true;player.ready=true;
                if(state.lockstep)
                {
                    // Stop waiting for the guest now. Only a host batch can change the simulator.
                    player.replacement=true;
                    state.lockstepDiagnostics=false;
                }
                else runtime?.TakeOverBoard(player.board);
                Broadcast();
            }
            else{state.players=state.players.Where(p=>p!=player).ToArray();for(int i=0;i<PlayerCount;i++){state.players[i].board=i;if(!state.players[i].bot)state.players[i].ready=false;}Broadcast();}
        }
        else if(id==network.LocalClientId)Failure(string.IsNullOrEmpty(network.DisconnectReason)?"Connection to the host was lost.":network.DisconnectReason);
    }
    private void TransportFailed()=>Failure("The network connection failed.");
    private void Failure(string reason){state.phase=SessionPhase.Ended;state.reason=reason;status=reason;StopBoard();bool managed=onlineSession!=null;if(!onlineBusy)_=LeaveOnlineAsync();if(!managed)network.Shutdown();Debug.LogWarning("MATCH_FAILED "+reason);}
    public void ReturnToMenu(){if(returnPending)return;SetSoundSettings(false);returnPending=true;closing=true;state.phase=SessionPhase.Ended;status="Leaving game…";bool managed=onlineSession!=null;if(managed)_=LeaveOnlineAsync();else network.Shutdown();StopBoard();if(directSoloScene){SceneManager.LoadScene("Multiplayer");Destroy(gameObject);return;}StartCoroutine(ReturnRoutine());}
    private IEnumerator ReturnRoutine()
    {
        while(onlineBusy)yield return null;
        var leave=LeaveOnlineAsync();while(!leave.IsCompleted)yield return null;
        while(boardLoading)yield return null;var scene=SceneManager.GetSceneByName(LoadedBoardScene);if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        while(network.ShutdownInProgress)yield return null;state=new LobbyState{phase=SessionPhase.Menu};status="";registered=false;closing=false;localSimulation=false;returnPending=false;onlineMode=false;onlineNotice="";
    }
    private void Update()
    {
        if(network.IsHost&&Time.unscaledTime>=nextAddress){nextAddress=Time.unscaledTime+5;hostAddresses=LanAddress.GetIPv4Addresses();}
        if(!onlineBusy&&state.phase==SessionPhase.Connecting&&Time.unscaledTime>deadline)Failure("No response from the host.");
        if(autoReady&&state.phase==SessionPhase.Lobby&&network.IsConnectedClient)
        {
            var me=state.players.FirstOrDefault(p=>!p.bot&&p.clientId==network.LocalClientId);if(me!=null&&!me.ready)SetReady(true);
            if(network.IsServer&&PlayerCount>=2&&state.players.All(p=>p.ready))StartMatch();
        }
        if(testMode&&exitAt>0&&Time.unscaledTime>=exitAt)Application.Quit();
    }
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    private void OnApplicationQuit(){closing=true;_=LeaveOnlineAsync();if(network!=null&&network.IsListening)network.Shutdown();}
    private void OnDestroy()
    {
        closing=true;
        GameSoundSettings.MenuOpen=false;GameSoundSettings.Save();
        if(network==null)return;
        network.ConnectionApprovalCallback-=Approve;network.OnClientConnectedCallback-=Connected;
        network.OnClientDisconnectCallback-=Disconnected;network.OnTransportFailure-=TransportFailed;
        // Scene/session destruction must release the LAN listener as well as menu exits.
        if(network.IsListening&&!network.ShutdownInProgress)network.Shutdown();
    }
    // Informational labels should not compete with editable fields for keyboard focus.
    private static void SelectableMenuText(string text,GUIStyle style)
    {
        GUILayout.Label(text??"",style);
    }
    private void MenuSection(string title,string hint=null)
    {
        GUILayout.Space(18);GUILayout.Label(title,sectionStyle);
        if(!string.IsNullOrEmpty(hint))GUILayout.Label(hint,hintStyle);
        GUILayout.Space(6);
    }
    private void DrawPlayMenu()
    {
        GUILayout.Label("PLAY",menuHeadingStyle);GUILayout.Space(22);
        if(GUILayout.Button("Start solo game",menuActionStyle))StartSimulation(1);
        GUILayout.Space(20);
        if(GUILayout.Button("Play against "+(Capacity-1)+" bots",menuActionStyle))StartSimulation(Capacity);
        GUILayout.Space(14);GUILayout.Label("Build a maze. Discover your favorite towers.",hintStyle);
    }
    private void DrawLanMenu()
    {
        MenuSection("LOCAL NETWORK","Connect with players on the same network. The host shares their IP address.");
        GUILayout.BeginHorizontal();
        GUILayout.BeginVertical();GUILayout.Label("Host address",hintStyle);GUI.SetNextControlName("LAN address");address=GUILayout.TextField(address,64,fieldStyle);GUILayout.EndVertical();
        GUILayout.Space(12);GUILayout.BeginVertical(GUILayout.Width(100));GUILayout.Label("Port",hintStyle);GUI.SetNextControlName("LAN port");portText=GUILayout.TextField(portText,5,fieldStyle);GUILayout.EndVertical();
        GUILayout.EndHorizontal();GUILayout.Space(10);
        bool validPort=ushort.TryParse(portText,out var port)&&port>0;
        GUI.enabled=!returnPending&&!onlineBusy&&validPort;
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("Host LAN game",buttonStyle))StartHost();
        GUI.enabled=!returnPending&&!onlineBusy&&validPort&&!string.IsNullOrWhiteSpace(address);
        if(GUILayout.Button("Join LAN game",buttonStyle))Join();
        GUILayout.EndHorizontal();GUI.enabled=!returnPending&&!onlineBusy;
        if(!validPort)GUILayout.Label("Enter a port between 1 and 65535.",hintStyle);
    }
    private void DrawStyledMainMenu()
    {
        // One design-space transform keeps the frame, text and hit targets aligned at every resolution.
        var oldMatrix=GUI.matrix;bool oldEnabled=GUI.enabled;
        float scale=Mathf.Min(Screen.width/1600f,Screen.height/1000f);
        GUI.matrix=oldMatrix*Matrix4x4.TRS(new Vector3((Screen.width-940*scale)*.5f,(Screen.height-880*scale)*.5f,0),Quaternion.identity,Vector3.one*scale);
        try
        {
            PlaytestUi.MenuFrame(new Rect(0,0,940,880));
            GUI.Label(new Rect(60,40,820,65),"VALLEY BATTLES",menuTitleStyle);
            GUI.Label(new Rect(60,106,820,30),"Build your defense. Break their line.",new GUIStyle(subtitleStyle){fontSize=22});
            PlaytestUi.MenuRule(new Rect(135,121,90,1),.6f);PlaytestUi.MenuRule(new Rect(715,121,90,1),.6f);
            GUI.enabled=!returnPending&&!onlineBusy;
            GUILayout.BeginArea(new Rect(68,166,804,46));GUILayout.BeginHorizontal();
            GUILayout.Label("PLAYER NAME",new GUIStyle(sectionStyle){fontSize=19,alignment=TextAnchor.MiddleLeft},GUILayout.Width(150),GUILayout.Height(42));
            GUI.SetNextControlName("Player name");playerName=GUILayout.TextField(playerName,10,fieldStyle,GUILayout.Height(42));
            GUILayout.EndHorizontal();GUILayout.EndArea();
            GUILayout.BeginArea(new Rect(68,236,804,54));GUILayout.BeginHorizontal();
            string[] tabs={"Solo & practice","Online","LAN"};
            for(int i=0;i<tabs.Length;i++)
                if(GUILayout.Button(tabs[i],menuTab==i?selectedMenuTabStyle:menuTabStyle)&&menuTab!=i){menuTab=i;menuActionScroll=Vector2.zero;GUI.FocusControl(null);}
            GUILayout.EndHorizontal();GUILayout.EndArea();
            PlaytestUi.MenuRule(new Rect(524,322,1,382),.45f);PlaytestUi.MenuDiamond(new Vector2(524,513),8);
            GUILayout.BeginArea(new Rect(68,320,428,396));
            menuActionScroll=GUILayout.BeginScrollView(menuActionScroll,false,false,GUIStyle.none,GUI.skin.verticalScrollbar);
            if(menuTab==0)DrawPlayMenu();else if(menuTab==1)DrawOnlineMenu();else DrawLanMenu();
            GUILayout.EndScrollView();GUILayout.EndArea();
            GUI.enabled=!returnPending&&!onlineBusy;
            GUILayout.BeginArea(new Rect(552,320,320,440));
            GUILayout.Label("JOURNALS",menuHeadingStyle);GUILayout.Space(12);
            if(GUILayout.Button("Tower Journal",menuJournalStyle))OpenMenuJournal(false);
            GUILayout.Space(10);
            if(GUILayout.Button("Maze Journal",menuJournalStyle))OpenMenuJournal(true);
            GUILayout.Space(24);GUILayout.Label("GAME INFO",menuHeadingStyle);GUILayout.Space(10);
            GUILayout.Label("Up to "+Capacity+" players",menuInfoStyle);
            GUILayout.Label(rules.startingGold+" starting gold",menuInfoStyle);
            GUILayout.Label(rules.buildSeconds.ToString("0.#")+"s opening preparation",menuInfoStyle);
            GUILayout.Space(12);
            if(GUILayout.Button("Save debug report",menuJournalStyle))SaveDebugReport();
            GUILayout.EndArea();
            GUI.enabled=true;
            if(!string.IsNullOrWhiteSpace(status))GUI.Label(new Rect(68,734,428,44),status,bodyStyle);
            GUI.enabled=!returnPending&&!onlineBusy;
            if(GUI.Button(new Rect(68,792,390,52),"Sound settings",menuJournalStyle))SetSoundSettings(true);
            if(GUI.Button(new Rect(482,792,390,52),"Quit game",menuJournalStyle))QuitGame();
        }
        finally{GUI.matrix=oldMatrix;GUI.enabled=oldEnabled;}
    }
    private void SetSoundSettings(bool open)
    {
        soundSettingsOpen=open;GameSoundSettings.MenuOpen=open;
        if(open&&settingsInputShield==null)
        {
            settingsInputShield=new GameObject("Sound settings input shield",typeof(Canvas),typeof(UnityEngine.UI.GraphicRaycaster));settingsInputShield.transform.SetParent(transform,false);
            var canvas=settingsInputShield.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=5000;
            var shade=new GameObject("Shade",typeof(RectTransform),typeof(UnityEngine.UI.Image));shade.transform.SetParent(settingsInputShield.transform,false);
            var rect=shade.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            shade.GetComponent<UnityEngine.UI.Image>().color=new Color(.01f,.025f,.03f,.72f);
        }
        if(settingsInputShield!=null)settingsInputShield.SetActive(open);
        if(!open){matchMenuOpen=false;GameSoundSettings.Save();}
    }
    private string debugReportNotice;
    private void SaveDebugReport()
    {
        try
        {
            string folder=System.IO.Path.Combine(Application.persistentDataPath,"DebugReports");
            System.IO.Directory.CreateDirectory(folder);
            string file=System.IO.Path.Combine(folder,"ValleyTD-report-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+".txt");
            using(var output=new System.IO.StreamWriter(file,false,Encoding.UTF8))
            {
                output.WriteLine("ValleyTD debug report (UTC): "+DateTime.UtcNow.ToString("O"));
                output.WriteLine("Build: "+Application.version+" | GUID: "+Application.buildGUID+" | Unity: "+Application.unityVersion);
                output.WriteLine("Platform: "+Application.platform+" | OS: "+SystemInfo.operatingSystem);
                output.WriteLine("Protocol: "+Protocol+" | Board revision: "+boardRevision);
                output.WriteLine("Current session: "+state.matchId+" | Phase: "+state.phase+" | Host: "+IsAuthority+" | Online: "+onlineMode);
                if(runtime!=null&&runtime.Summary!=null)
                {
                    var summary=runtime.Summary;
                    output.WriteLine("Current round: "+summary.round+" | Phase: "+summary.phase+" | Local board: "+LocalBoard);
                }
                string current=Application.consoleLogPath;
                string previous=string.IsNullOrEmpty(current)?null:System.IO.Path.Combine(System.IO.Path.GetDirectoryName(current),System.IO.Path.GetFileNameWithoutExtension(current)+"-prev"+System.IO.Path.GetExtension(current));
                foreach(string log in new[]{previous,current})
                {
                    output.WriteLine();output.WriteLine("--- "+(log==previous?"PREVIOUS RUN":"CURRENT RUN")+" ---");
                    if(string.IsNullOrEmpty(log)||!System.IO.File.Exists(log)){output.WriteLine("Log unavailable.");continue;}
                    using(var input=new System.IO.FileStream(log,System.IO.FileMode.Open,System.IO.FileAccess.Read,System.IO.FileShare.ReadWrite|System.IO.FileShare.Delete))
                    using(var reader=new System.IO.StreamReader(input))
                    {
                        char[] buffer=new char[8192];int count;
                        while((count=reader.Read(buffer,0,buffer.Length))>0)output.Write(buffer,0,count);
                    }
                }
            }
            GUIUtility.systemCopyBuffer=file;
            debugReportNotice="Report saved. File path copied; send the report file.";
            status=debugReportNotice;
            Application.OpenURL(new Uri(folder+System.IO.Path.DirectorySeparatorChar).AbsoluteUri);
        }
        catch(Exception error)
        {
            debugReportNotice="Could not save report: "+error.Message;status=debugReportNotice;
        }
    }
    private void DrawMatchMenu()
    {
        if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape){SetSoundSettings(false);Event.current.Use();return;}
        var matrix=GUI.matrix;int depth=GUI.depth;
        try
        {
            GUI.depth=-10000;
            float scale=Mathf.Min(1,Screen.width/460f,Screen.height/450f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-420*scale)*.5f,(Screen.height-410*scale)*.5f,0),Quaternion.identity,Vector3.one*scale);
            PlaytestUi.MenuFrame(new Rect(0,0,420,410));
            GUILayout.BeginArea(new Rect(30,20,360,370));
            GUILayout.Label("MENU",new GUIStyle(titleStyle){fontSize=30});GUILayout.Space(15);
            if(GUILayout.Button("Sound settings",buttonStyle))matchMenuOpen=false;
            GUILayout.Space(10);if(GUILayout.Button("Leave match",buttonStyle))ReturnToMenu();
            GUILayout.Space(10);if(GUILayout.Button("Save debug report",buttonStyle))SaveDebugReport();
            GUILayout.Space(10);if(GUILayout.Button("Resume",buttonStyle))SetSoundSettings(false);
            if(!string.IsNullOrEmpty(debugReportNotice))GUILayout.Label(debugReportNotice,hintStyle);
            GUILayout.EndArea();
        }
        finally{GUI.matrix=matrix;GUI.depth=depth;}
    }
    private void DrawSoundSettings()
    {
        if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape){SetSoundSettings(false);Event.current.Use();return;}
        var matrix=GUI.matrix;int depth=GUI.depth;bool enabled=GUI.enabled;
        try
        {
            GUI.depth=-10000;GUI.enabled=true;
            float scale=Mathf.Min(1,Screen.width/740f,Screen.height/540f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-700*scale)*.5f,(Screen.height-500*scale)*.5f,0),Quaternion.identity,Vector3.one*scale);
            PlaytestUi.MenuFrame(new Rect(0,0,700,500));
            GUILayout.BeginArea(new Rect(40,30,620,440));
            GUILayout.Label("SOUND SETTINGS",new GUIStyle(titleStyle){fontSize=30});GUILayout.Space(6);
            GUILayout.Label("Adjust your sound mix.",bodyStyle);GUILayout.Space(14);
            float Slider(string label,float value)
            {
                GUILayout.BeginHorizontal();GUILayout.Label(label,sectionStyle);GUILayout.Label(Mathf.RoundToInt(value*100)+"%",bodyStyle,GUILayout.Width(54));GUILayout.EndHorizontal();
                float result=GUILayout.HorizontalSlider(value,0,1,GUILayout.Height(24));GUILayout.Space(10);return result;
            }
            float master=Slider("Master",GameSoundSettings.Master);if(!Mathf.Approximately(master,GameSoundSettings.Master))GameSoundSettings.Master=master;
            float shots=Slider("Tower shots",GameSoundSettings.TowerShots);if(!Mathf.Approximately(shots,GameSoundSettings.TowerShots))GameSoundSettings.TowerShots=shots;
            float ui=Slider("UI & purchases",GameSoundSettings.Interface);if(!Mathf.Approximately(ui,GameSoundSettings.Interface))GameSoundSettings.Interface=ui;
            float rounds=Slider("Round cues",GameSoundSettings.RoundCues);if(!Mathf.Approximately(rounds,GameSoundSettings.RoundCues))GameSoundSettings.RoundCues=rounds;
            GUILayout.Space(10);if(GUILayout.Button("Back",buttonStyle))SetSoundSettings(false);
            GUILayout.EndArea();
        }
        finally{GUI.matrix=matrix;GUI.depth=depth;GUI.enabled=enabled;}
    }
    private void DrawLoadingScreen()
    {
        var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
        try
        {
            GUI.depth=-10000;GUI.matrix=Matrix4x4.identity;
            GUI.color=new Color(.025f,.055f,.065f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;
            float scale=Mathf.Min(Screen.width/760f,Screen.height/460f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-760*scale)*.5f,(Screen.height-460*scale)*.5f,0),Quaternion.identity,Vector3.one*scale);
            PlaytestUi.MenuFrame(new Rect(30,40,700,380));
            GUI.Label(new Rect(70,87,620,64),"PREPARING YOUR REALM",new GUIStyle(titleStyle){fontSize=30});
            GUI.Label(new Rect(90,166,580,32),boardLoadOperation!=null?"Loading the islands…":"Preparing the battlefield…",new GUIStyle(subtitleStyle){fontSize=19});
            float elapsed=Time.unscaledTime-loadingStarted;
            for(int i=0;i<3;i++)PlaytestUi.MenuDiamond(new Vector2(352+i*28,224),i==(int)(elapsed*3)%3?16:9);
            PlaytestUi.MenuRule(new Rect(160,265,440,4),.18f);
            if(boardLoadOperation!=null)PlaytestUi.MenuRule(new Rect(160,265,440*Mathf.Clamp01(boardLoadOperation.progress/.9f),4));
            string[] tips={"Leave room to grow your maze.","Combine tower traits to strengthen your build.","Refresh the shop to discover new options."};
            GUI.Label(new Rect(100,311,560,60),tips[(int)(elapsed/5)%tips.Length],new GUIStyle(bodyStyle){fontSize=19,alignment=TextAnchor.MiddleCenter});
        }
        finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;}
    }
    private void OnGUI()
    {
        if(testMode)return;
        if(titleStyle==null)
        {
            titleStyle=new GUIStyle(GUI.skin.label){font=PlaytestUi.SoftFont,fontSize=42,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};titleStyle.normal.textColor=new Color(1,.79f,.4f);
            bodyStyle=new GUIStyle(GUI.skin.label){font=PlaytestUi.SoftFont,fontSize=14,wordWrap=true};bodyStyle.normal.textColor=new Color(.85f,.86f,.8f);
            buttonStyle=new GUIStyle(GUI.skin.button){font=PlaytestUi.SoftFont,fontSize=17,fixedHeight=42};fieldStyle=new GUIStyle(GUI.skin.textField){font=PlaytestUi.SoftFont,fontSize=18,fixedHeight=38};
            menuStyle=new GUIStyle(GUI.skin.box);PlaytestUi.Menu(menuStyle,buttonStyle,fieldStyle);
            sectionStyle=new GUIStyle(bodyStyle){fontSize=17,fontStyle=FontStyle.Bold};sectionStyle.normal.textColor=new Color(1,.82f,.48f);
            hintStyle=new GUIStyle(bodyStyle){fontSize=13};hintStyle.normal.textColor=new Color(.62f,.70f,.71f);
            subtitleStyle=new GUIStyle(hintStyle){alignment=TextAnchor.MiddleCenter};
            menuTitleStyle=new GUIStyle(titleStyle){fontSize=54};
            menuHeadingStyle=new GUIStyle(sectionStyle){fontSize=27,fixedHeight=40};
            menuInfoStyle=new GUIStyle(bodyStyle){fontSize=20,fixedHeight=34};
            menuActionStyle=new GUIStyle(buttonStyle){fontSize=25,fixedHeight=64};
            menuJournalStyle=new GUIStyle(buttonStyle){fontSize=23,fixedHeight=52};
            menuTabStyle=new GUIStyle(buttonStyle){fontSize=23,fixedHeight=48};
            selectedMenuTabStyle=new GUIStyle(menuTabStyle);selectedMenuTabStyle.normal.background=buttonStyle.hover.background;selectedMenuTabStyle.normal.textColor=new Color(1,.93f,.66f);
        }
        if(boardLoading||state.phase==SessionPhase.Playing&&runtime!=null&&!runtime.OpeningReady){DrawLoadingScreen();return;}
        if(matchMenuOpen){DrawMatchMenu();return;}
        if(soundSettingsOpen){DrawSoundSettings();return;}
        if(state.phase==SessionPhase.Playing)
        {
            if(GUI.Button(new Rect(Screen.width-162,10,150,42),"Menu",buttonStyle)){SetSoundSettings(true);matchMenuOpen=true;}
            if(network.IsHost)GUI.Label(new Rect(12,12,300,36),onlineMode?"Online host":"Host: "+hostAddresses.FirstOrDefault()+":"+portText,bodyStyle);return;
        }
        if(menuJournal!=null)
        {
            // IMGUI renders over overlay canvases: do not paint the menu behind a journal here.
            if(menuJournal.MenuJournalOpen&&state.phase==SessionPhase.Menu)return;
            Destroy(menuJournal.gameObject);menuJournal=null;
        }
        // The Lobby Background camera renders the authored menu scenery behind these controls.
        if(state.phase==SessionPhase.Menu){DrawStyledMainMenu();return;}
        float width=Mathf.Min(660,Screen.width-24),height=Mathf.Min(790,Screen.height-24);GUILayout.BeginArea(new Rect((Screen.width-width)/2,(Screen.height-height)/2,width,height),menuStyle);
        menuScroll=GUILayout.BeginScrollView(menuScroll);
        GUILayout.Space(8);GUILayout.Label("VALLEY BATTLES",titleStyle);GUILayout.Label("Build your defense. Break their line.",subtitleStyle);GUILayout.Space(12);
        GUI.enabled=!returnPending&&!onlineBusy;
        {
            MenuSection(state.phase==SessionPhase.Lobby?"LOBBY  ·  "+PlayerCount+" / "+Capacity+" PLAYERS":"CONNECTING");
            SelectableMenuText(status,bodyStyle);
            DrawOnlineLobby();
            if(network.IsHost&&!onlineMode){SelectableMenuText("Local IP: "+hostAddresses.FirstOrDefault()+" · Port "+portText,bodyStyle);if(GUILayout.Button("Copy IP address",buttonStyle))GUIUtility.systemCopyBuffer=hostAddresses.FirstOrDefault()??"";}
            GUILayout.Space(12);
            foreach(var player in state.players)
            {
                GUILayout.BeginHorizontal();GUILayout.Label(PlayerName(player),bodyStyle);GUILayout.FlexibleSpace();GUILayout.Label(player.ready?"Ready":"Not ready",hintStyle);GUILayout.EndHorizontal();GUILayout.Space(5);
            }
            GUILayout.Space(12);
            if(state.phase==SessionPhase.Lobby)
            {
                var me=state.players.FirstOrDefault(p=>!p.bot&&p.clientId==network.LocalClientId);if(me!=null&&GUILayout.Button(me.ready?"Mark as not ready":"I'm ready",buttonStyle))SetReady(!me.ready);
                if(network.IsServer)
                {
                    GUI.enabled=!returnPending&&!onlineBusy&&PlayerCount+pending.Count<Capacity;if(GUILayout.Button("Add bot",buttonStyle))AddBot();
                    GUI.enabled=!returnPending&&!onlineBusy&&PlayerCount>=2&&state.players.All(p=>p.ready);if(GUILayout.Button("Start match",buttonStyle))StartMatch();
                }
            }
            GUILayout.Space(12);GUI.enabled=!returnPending&&!onlineBusy;if(GUILayout.Button("Back to menu",buttonStyle))ReturnToMenu();
        }
        GUI.enabled=true;GUILayout.EndScrollView();GUILayout.EndArea();
    }
}
