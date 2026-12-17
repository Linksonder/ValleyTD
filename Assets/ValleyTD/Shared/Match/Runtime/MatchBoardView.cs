using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>One reusable visual board, regardless of the number of simulated players.</summary>
public sealed class MatchBoardView : MonoBehaviour
{
    private MatchRuntime runtime;
    private HexMap map;
    private TowerShop shop;
    private Camera camera;
    private MapCameraController pan;
    private BoardVisual visual;
    private MatchHud hud;
    private MapCameraController.ViewState[] cameraViews;
    private int viewed=-1,requestedSequence,shopSequence;
    private const float RemotePlaybackDelay=.2f;
    private readonly System.Collections.Generic.List<(BoardSnapshot state,float received)> remoteFrames=new System.Collections.Generic.List<(BoardSnapshot,float)>();
    private BoardSnapshot playbackFrom,playbackTo;
    private float playbackBlend;
    private bool mixedTypesReported,wasEliminated;
    private bool presentationActive=true;
    private double boardRequestedAt;
    private bool measureBoard=true;
    public void SetPresentationActive(bool value)
    {
        presentationActive=value;visual?.SetVisible(value);hud?.SetVisible(value);
        if(!value)shop.SetSpectating(true);
    }
    public void InvalidateVisual(){visual?.Invalidate();}
    public void RefreshPresentation(){ApplyCurrent();}
    public bool SendingPanelOpen { get; set; }
    public bool BlocksShopHotkeys=>shop==null||shop.BlocksShopHotkeys;
    public bool WorldOverview { get; set; }
    public int ViewedPlayer=>viewed;
    public bool IsOffense { get; private set; }
    public bool CanUseOffense=>runtime.LocalCanSummon;
    public bool IsAttackTarget=>runtime.Summary!=null&&viewed==(runtime.Session.PlayerCount==1?runtime.Session.LocalBoard:runtime.Summary.players[runtime.Session.LocalBoard].target);
    public bool ShowOffense()
    {
        if(!CanUseOffense)return false;
        IsOffense=true;return SelectBoard(runtime.Session.PlayerCount==1?runtime.Session.LocalBoard:runtime.Summary.players[runtime.Session.LocalBoard].target);
    }
    public int ZoomLevel=>pan!=null?pan.ZoomLevel:1;
    public bool HasZoomLevels=>pan!=null&&pan.UsesThreeLevelZoom;
    public void SetZoomLevel(int level)=>pan.SetZoomLevel(level);
    public bool ShowDefense(){IsOffense=false;return SelectBoard(runtime.Session.LocalBoard);}
    public HexMap ViewedMap=>map;
    public bool IsReady { get; private set; }
    public int VisibleActors=>visual?.ActorCount??0;
    public string[] VisibleMonsterTypes=>visual?.VisibleMonsterTypes??System.Array.Empty<string>();
    public double LastViewMilliseconds { get; private set; }
    public void Initialize(MatchRuntime value,Scene scene,HexMap sourceMap)
    {
        runtime=value;map=sourceMap;
        boardRequestedAt=Time.realtimeSinceStartupAsDouble;
        shop=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TowerShop>()).First();
        camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).First(c=>c.CompareTag("MainCamera"));pan=camera.GetComponent<MapCameraController>();
        if(pan==null)pan=camera.gameObject.AddComponent<MapCameraController>();
        pan.SetMap(map);pan.EnableMatchControls();pan.ScrollZoomEnabled=false;
        cameraViews=Enumerable.Repeat(pan.CaptureView(),runtime.Session.PlayerCount).ToArray();viewed=runtime.Session.LocalBoard;
        visual=new BoardVisual(map,shop.ArrowTowerPrefab,scene);hud=gameObject.AddComponent<MatchHud>();hud.Initialize(runtime,this);visual.GoldEarned=(position,amount,bossReward)=>{if(viewed==runtime.Session.LocalBoard)hud.ShowKillGold(position,amount,camera,bossReward);};
        if(map.TryGetComponent<SixPortalMap>(out var portals))map.gameObject.AddComponent<SixPortalPresentation>().Initialize(runtime,this,portals,camera);
    }
    private void Update()
    {
        if(!presentationActive||runtime.Session.Phase!=MatchSession.SessionPhase.Playing)return;
        int local=runtime.Session.LocalBoard;
        if(local<0||local>=runtime.Session.PlayerCount||runtime.Summary!=null&&local>=runtime.Summary.players.Length)return;
        #if ENABLE_INPUT_SYSTEM
        if(Keyboard.current!=null&&Keyboard.current.lKey.wasPressedThisFrame)visual.ShowTowerLabels=!visual.ShowTowerLabels;
#else
        if(Input.GetKeyDown(KeyCode.L))visual.ShowTowerLabels=!visual.ShowTowerLabels;
#endif
        var summary=runtime.Summary;
        if(summary!=null)
        {
            bool eliminated=summary.players[runtime.Session.LocalBoard].eliminated;
            if(eliminated&&!wasEliminated)
            {
                IsOffense=false;
                int survivor=System.Array.FindIndex(summary.players,p=>!p.eliminated);
                if(survivor>=0)SelectBoard(survivor);
            }
            wasEliminated=eliminated;
        }
        // Phase changes never move the camera. Offense explicitly selects the current target.
        long started=System.Diagnostics.Stopwatch.GetTimestamp();
        ApplyCurrent();
        if(!mixedTypesReported&&visual.VisibleMonsterTypes.Length>1){mixedTypesReported=true;Debug.Log("MATCH_MIXED_TYPES_VISIBLE board="+viewed+" types="+string.Join(",",visual.VisibleMonsterTypes));}
        bool overview=WorldOverview||map.GetComponent<SixPortalMap>()!=null&&pan.ZoomLevel==2;
        visual.SetVisible(!overview||WorldOverview);
        visual.SetActorsVisible((!overview||WorldOverview)&&!WorldOverview);
        if(!WorldOverview)visual.Update(runtime.CombatPaused?0:Time.unscaledDeltaTime*runtime.SimulationSpeed,camera,playbackFrom,playbackTo,playbackBlend);
        LastViewMilliseconds=(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        bool readOnly=overview||SendingPanelOpen||IsOffense||!IsReady||viewed!=runtime.Session.LocalBoard||runtime.Session.State.players[runtime.Session.LocalBoard].bot||runtime.Summary!=null&&(runtime.Summary.finished||runtime.Summary.players[runtime.Session.LocalBoard].eliminated);
        if(shop.IsSpectating!=readOnly)shop.SetSpectating(readOnly);
    }
    private void ApplyCurrent()
    {
        playbackFrom=playbackTo=null;
        bool measure=measureBoard;
        double started=measure?Time.realtimeSinceStartupAsDouble:0,visualMs=0,waitMs=measure?(started-boardRequestedAt)*1000:0;
        if(runtime.OwnsBoard(viewed))
        {
            IsReady=true;var board=runtime.Engine.Boards[viewed];
            visual.ApplyLive(board,viewed,runtime.Sequence,runtime.Engine.Rules.tickSeconds);
            if(measure)visualMs=(Time.realtimeSinceStartupAsDouble-started)*1000;
            if(viewed==runtime.Session.LocalBoard&&shopSequence!=runtime.Sequence){shopSequence=runtime.Sequence;shop.ApplyMatchBoard(board);}
            if(measure)LogBoardTiming(started,waitMs,visualMs);
            return;
        }
        var snapshot=runtime.GetBoard(viewed);IsReady=snapshot!=null;
        if(IsReady)
        {
            if(remoteFrames.Count==0||remoteFrames[remoteFrames.Count-1].state.sequence!=snapshot.sequence)
                remoteFrames.Add((snapshot,Time.unscaledTime));
            float playbackTime=Time.unscaledTime-RemotePlaybackDelay;
            while(remoteFrames.Count>1&&remoteFrames[1].received<=playbackTime)remoteFrames.RemoveAt(0);
            while(remoteFrames.Count>8)remoteFrames.RemoveAt(0);
            var from=remoteFrames[0];var to=remoteFrames.Count>1?remoteFrames[1]:from;
            playbackFrom=from.state;playbackTo=to.state;
            playbackBlend=to.received>from.received?Mathf.Clamp01((playbackTime-from.received)/(to.received-from.received)):0;
            visual.Apply(playbackFrom,runtime.Engine!=null?runtime.Engine.Rules.tickSeconds:.2f*runtime.SimulationSpeed);
            if(measure)visualMs=(Time.realtimeSinceStartupAsDouble-started)*1000;
            if(viewed==runtime.Session.LocalBoard&&snapshot.sequence!=shopSequence){shopSequence=snapshot.sequence;shop.ApplyMatchState(snapshot);}
            if(measure)LogBoardTiming(started,waitMs,visualMs);
        }
    }
    private void LogBoardTiming(double started,double waitMs,double visualMs)
    {
        double applyMs=(Time.realtimeSinceStartupAsDouble-started)*1000;measureBoard=false;
        Debug.Log($"TD_PERF board_ready player={viewed} authority={runtime.Session.IsAuthority} wait_ms={waitMs:F1} visual_ms={visualMs:F1} shop_ms={Mathf.Max(0,(float)(applyMs-visualMs)):F1} actors={VisibleActors}");
    }
    public bool ViewPlayer(int player,bool deferPresentation=false){IsOffense=false;return SelectBoard(player,deferPresentation);}
    private bool SelectBoard(int player,bool deferPresentation=false)
    {
        if(player<0||player>=runtime.Session.PlayerCount||runtime.Session.Phase!=MatchSession.SessionPhase.Playing)return false;
        measureBoard=true;boardRequestedAt=Time.realtimeSinceStartupAsDouble;
        if(viewed>=0)cameraViews[viewed]=pan.CaptureView();
        remoteFrames.Clear();playbackFrom=playbackTo=null;
        viewed=player;requestedSequence=runtime.Summary?.sequence??0;runtime.Watch(player);
        if(map.GetComponent<SixPortalMap>()==null&&map.GetComponent<V2DetailScene>()==null)pan.RestoreView(cameraViews[player]);
        else if(pan.ZoomLevel==2)pan.SetZoomLevel(1);
        if(deferPresentation)IsReady=false;
        else{ApplyCurrent();if(IsReady)pan.RefreshBounds();}
        shop.SetSpectating(IsOffense||!IsReady||player!=runtime.Session.LocalBoard||runtime.Session.State.players[runtime.Session.LocalBoard].bot||runtime.Summary!=null&&(runtime.Summary.finished||runtime.Summary.players[runtime.Session.LocalBoard].eliminated));
        Debug.Log("MATCH_VIEW_CHANGED player="+player);return true;
    }
    private void OnGUI(){if(presentationActive&&!WorldOverview&&camera!=null)visual?.DrawBars(camera);}
    private void OnDestroy(){if(shop!=null)shop.SetSpectating(false);visual?.Dispose();if(hud!=null)Destroy(hud);}
}

