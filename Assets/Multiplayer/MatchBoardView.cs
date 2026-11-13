using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    private Vector3[] cameraPositions;
    private int viewed=-1,requestedSequence,shopSequence;
    public int ViewedPlayer=>viewed;
    public HexMap ViewedMap=>map;
    public bool IsReady { get; private set; }
    public int VisibleActors=>visual?.ActorCount??0;
    public double LastViewMilliseconds { get; private set; }
    public void Initialize(MatchRuntime value,Scene scene,HexMap sourceMap,HexEnemyRoute normalizer)
    {
        runtime=value;map=sourceMap;
        shop=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TowerShop>()).First();
        camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).First(c=>c.CompareTag("MainCamera"));pan=camera.GetComponent<MapCameraController>();pan.SetMap(map);
        cameraPositions=Enumerable.Repeat(camera.transform.position,runtime.Session.PlayerCount).ToArray();viewed=runtime.Session.LocalBoard;
        visual=new BoardVisual(map,normalizer,shop.ArrowTowerPrefab,scene);hud=gameObject.AddComponent<MatchHud>();hud.Initialize(runtime,this);
    }
    private void Update()
    {
        if(runtime.Session.Phase!=MatchSession.SessionPhase.Playing)return;
        long started=System.Diagnostics.Stopwatch.GetTimestamp();
        ApplyCurrent();
        visual.Update(Time.unscaledDeltaTime,camera);
        LastViewMilliseconds=(System.Diagnostics.Stopwatch.GetTimestamp()-started)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        bool readOnly=!IsReady||viewed!=runtime.Session.LocalBoard||runtime.Session.State.players[runtime.Session.LocalBoard].bot;
        if(shop.IsSpectating!=readOnly)shop.SetSpectating(readOnly);
    }
    private void ApplyCurrent()
    {
        if(runtime.Engine!=null)
        {
            IsReady=true;var board=runtime.Engine.Boards[viewed];
            visual.ApplyLive(board,viewed,runtime.Sequence,runtime.Engine.Rules.tickSeconds);
            if(viewed==runtime.Session.LocalBoard&&shopSequence!=runtime.Sequence){shopSequence=runtime.Sequence;shop.ApplyMatchBoard(board);}
            return;
        }
        var snapshot=runtime.GetBoard(viewed);IsReady=snapshot!=null&&snapshot.sequence>=requestedSequence;
        if(IsReady)
        {
            visual.Apply(snapshot,runtime.Engine!=null?runtime.Engine.Rules.tickSeconds:.2f);
            if(viewed==runtime.Session.LocalBoard&&snapshot.sequence!=shopSequence){shopSequence=snapshot.sequence;shop.ApplyMatchState(snapshot);}
        }
    }
    public bool ViewPlayer(int player)
    {
        if(player<0||player>=runtime.Session.PlayerCount||runtime.Session.Phase!=MatchSession.SessionPhase.Playing)return false;
        if(viewed>=0)cameraPositions[viewed]=camera.transform.position;
        viewed=player;requestedSequence=runtime.Summary?.sequence??0;runtime.Watch(player);
        camera.transform.position=cameraPositions[player];
        ApplyCurrent();if(IsReady)pan.RefreshBounds();
        shop.SetSpectating(!IsReady||player!=runtime.Session.LocalBoard||runtime.Session.State.players[runtime.Session.LocalBoard].bot);
        Debug.Log("MATCH_VIEW_CHANGED player="+player);return true;
    }
    private void OnGUI(){if(camera!=null)visual?.DrawBars(camera);}
    private void OnDestroy(){if(shop!=null)shop.SetSpectating(false);visual?.Dispose();if(hud!=null)Destroy(hud);}
}

