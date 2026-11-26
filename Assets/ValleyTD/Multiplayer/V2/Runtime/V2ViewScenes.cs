using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ValleyTD.Match;

/// <summary>Swaps presentation scenes while the session, simulation and network remain alive.</summary>
public sealed class V2ViewScenes : MonoBehaviour
{
    public const string OverviewName="TowerDefenseV2Overview";
    private MatchRuntime runtime;
    private Scene detailScene,overviewScene;
    private HexMap map;
    private Camera cameraView;
    private MapCameraController pan;
    private NeighbourBoardViews neighbours;
    private V2RingOverview overview;
    private Vector3 centre,basePosition;
    private Quaternion baseRotation;
    private float baseSize,spacing,wholeSize,ringRotation;
    private V2DetailScene detailSettings;
    private int framed=-1,framedSlot=-1;
    private string watching;
    private GameObject controls;
    private readonly PortalMinimapSector[] minimapSectors=new PortalMinimapSector[6];
    private readonly Button[] minimapButtons=new Button[6];
    private readonly int[] minimapPlayers=new int[6];
    private RectTransform minimap;
    private MatchSummary minimapSummary;
    private AsyncOperation loading;
    public bool IsOverview { get; private set; }
    public bool IsReady=>overview!=null;
    public int DetailedNeighbours=>neighbours?.VisibleCount??0;
    public void Initialize(MatchRuntime value,Scene scene,HexMap source,HexMap[] authoredNeighbours)
    {
        runtime=value;detailScene=scene;map=source;
        cameraView=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).First(c=>c.CompareTag("MainCamera"));pan=cameraView.GetComponent<MapCameraController>();
        map.TryGetWorldBounds(out var bounds);centre=bounds.center;centre.y=0;var settings=map.GetComponent<V2DetailScene>();detailSettings=settings;spacing=settings.spacing;ringRotation=settings.ringRotation;
        basePosition=cameraView.transform.position;baseRotation=cameraView.transform.rotation;baseSize=cameraView.orthographicSize;wholeSize=Mathf.Max(baseSize*1.5f,bounds.extents.z*.85f/.65f+1);
        var shop=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TowerShop>(true)).First();
        neighbours=new NeighbourBoardViews(runtime,map,shop.ArrowTowerPrefab,authoredNeighbours);
        controls=new GameObject("V2 scene navigation",typeof(Canvas),typeof(GraphicRaycaster));controls.transform.SetParent(transform,false);controls.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;controls.GetComponent<Canvas>().sortingOrder=40;
        var scaler=controls.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
        var panel=new GameObject("Portal minimap",typeof(RectTransform),typeof(Image));panel.transform.SetParent(controls.transform,false);
        minimap=panel.GetComponent<RectTransform>();minimap.anchorMin=minimap.anchorMax=new Vector2(1,0);minimap.pivot=new Vector2(1,0);minimap.anchoredPosition=new Vector2(-16,16);minimap.sizeDelta=new Vector2(212,212);
        panel.GetComponent<Image>().color=Color.clear;panel.GetComponent<Image>().raycastTarget=false;
        for(int slot=0;slot<6;slot++)
        {
            int seat=slot;minimapPlayers[slot]=-1;
            var territory=new GameObject("Minimap territory "+slot,typeof(RectTransform),typeof(CanvasRenderer),typeof(PortalMinimapSector),typeof(Button));territory.transform.SetParent(panel.transform,false);
            var rect=territory.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=Vector2.one*5;rect.offsetMax=-Vector2.one*5;
            minimapSectors[slot]=territory.GetComponent<PortalMinimapSector>();minimapSectors[slot].Slot=slot;minimapSectors[slot].color=new Color(.18f,.24f,.27f);
            minimapButtons[slot]=territory.GetComponent<Button>();minimapButtons[slot].targetGraphic=minimapSectors[slot];minimapButtons[slot].navigation=new Navigation{mode=Navigation.Mode.None};
            minimapButtons[slot].onClick.AddListener(()=>{if(minimapPlayers[seat]>=0)ShowDetail(minimapPlayers[seat]);});
            territory.AddComponent<TowerHover>().Content=()=>MinimapHint(seat);
        }
        var centreButton=new GameObject("Minimap world overview",typeof(RectTransform),typeof(Image),typeof(Button));centreButton.transform.SetParent(panel.transform,false);
        var centreRect=centreButton.GetComponent<RectTransform>();centreRect.anchorMin=centreRect.anchorMax=new Vector2(.5f,.5f);centreRect.sizeDelta=new Vector2(58,58);centreRect.anchoredPosition=Vector2.zero;
        centreButton.GetComponent<Image>().color=new Color(.09f,.15f,.19f);PlaytestUi.Frame(centreButton.GetComponent<Image>());
        HudIcon.Add(centreButton.transform,HudIconKind.World,new Color(.7f,.85f,.9f),13);
        centreButton.GetComponent<Button>().onClick.AddListener(ShowOverview);centreButton.AddComponent<TowerHover>().Content=()=>"World overview · Click a territory to visit its board";
        StartCoroutine(LoadOverview());
    }
    private IEnumerator LoadOverview()
    {
        loading=SceneManager.LoadSceneAsync(OverviewName,LoadSceneMode.Additive);yield return loading;loading=null;
        overviewScene=SceneManager.GetSceneByName(OverviewName);
        var camera=overviewScene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).First();
        var root=new GameObject("V2 overview presentation");SceneManager.MoveGameObjectToScene(root,overviewScene);
        overview=root.AddComponent<V2RingOverview>();overview.Initialize(runtime,map,camera,ShowDetail);
        SetSceneVisible(overviewScene,false);SceneManager.SetActiveScene(detailScene);
        Debug.Log("V2_SCENES_READY detail="+detailScene.name+" overview="+overviewScene.name+" maps=3");
    }
    private static void SetSceneVisible(Scene scene,bool visible)
    {
        if(!scene.IsValid()||!scene.isLoaded)return;
        foreach(var root in scene.GetRootGameObjects())if(root.GetComponent<EventSystem>()==null)root.SetActive(visible);
    }
    private int TerritoryCount=>6;
    private int Slot(int player)
    {
        int anchor=TerritoryCount-1;
        if(runtime.Summary==null)return anchor;
        int current=runtime.Session.LocalBoard;if(current==player)return anchor;
        for(int step=1;step<TerritoryCount;step++){current=runtime.Summary.players[current].target;if(current<0||current==runtime.Session.LocalBoard)break;if(current==player)return (anchor+step)%TerritoryCount;}
        return anchor;
    }
    public void ShowOverview()
    {
        if(!IsReady||IsOverview)return;
        minimapSummary=null;IsOverview=true;overview.ScrollEnabledAfter=Time.unscaledTime+.2f;runtime.View.SetPresentationActive(false);
        neighbours.Update(false,-1,-1,Vector3.zero,Quaternion.identity,Vector3.zero,Quaternion.identity,centre,cameraView);
        SetSceneVisible(detailScene,false);SetSceneVisible(overviewScene,true);SceneManager.SetActiveScene(overviewScene);
        runtime.Watch(runtime.View.ViewedPlayer);watching=null;
    }
    public void ShowDetail(int player)
    {
        if(player<0||player>=runtime.Session.PlayerCount)return;
        SetSceneVisible(overviewScene,false);SetSceneVisible(detailScene,true);SceneManager.SetActiveScene(detailScene);
        minimapSummary=null;bool fromOverview=IsOverview;IsOverview=false;runtime.View.SetPresentationActive(true);runtime.View.ViewPlayer(player);framed=-1;FrameDetail();if(fromOverview)pan.SetZoomLevel(1);
    }
    private void FrameDetail()
    {
        int player=runtime.View.ViewedPlayer,slot=Slot(player);if(player==framed&&slot==framedSlot)return;
        framed=player;framedSlot=slot;
        Quaternion rotation=Quaternion.Euler(0,-(slot-(TerritoryCount-1))*(360f/TerritoryCount),0);map.transform.SetPositionAndRotation(centre-rotation*centre,rotation);
        int level=pan.UsesSceneZoom?pan.ZoomLevel:0;cameraView.orthographic=true;pan.SetInspectionView(basePosition,baseRotation,baseSize);pan.ConfigureSceneZoom(Mathf.Max(1f,detailSettings.closeGameplaySize),wholeSize,centre,ShowOverview,level);pan.SetMap(map);
        runtime.View.InvalidateVisual();runtime.View.RefreshPresentation();
    }
    private void LateUpdate()
    {
        if(runtime==null||runtime.Summary==null||runtime.Session.Phase!=MatchSession.SessionPhase.Playing)return;
        UpdateMinimap();if(IsOverview)return;
        FrameDetail();
        var state=runtime.Summary.players[runtime.View.ViewedPlayer];int attacker=state.incoming,target=state.target;
        if(attacker>=0&&runtime.Summary.players[attacker].eliminated)attacker=-1;
        if(target>=0&&runtime.Summary.players[target].eliminated)target=-1;
        Quaternion rotation=map.transform.rotation;
        Vector3 left=centre+rotation*Quaternion.Euler(0,ringRotation,0)*Vector3.left*spacing,right=centre+rotation*Quaternion.Euler(0,ringRotation,0)*new Vector3(.5f,0,.8660254f)*spacing;
        neighbours.Update(true,attacker,target,left,rotation*Quaternion.Euler(0,60,0),right,rotation*Quaternion.Euler(0,-60,0),centre,cameraView);
        int[] boards=new[]{runtime.View.ViewedPlayer,attacker,target}.Where(p=>p>=0).Distinct().ToArray();string next=string.Join(",",boards);
        if(watching!=next){watching=next;runtime.WatchVisibleBoards(runtime.View.ViewedPlayer,boards);}

    }
    private string MinimapHint(int slot)
    {
        int player=minimapPlayers[slot];if(player<0||runtime.Summary==null)return "Empty territory";
        var state=runtime.Summary.players[player];
        return (player==runtime.Session.LocalBoard?"Your board":state.name)+"\n"+state.lives+" lives · "+state.minions+" enemies\n"+(state.target>=0?"Attacks "+runtime.Summary.players[state.target].name+"\n":"")+(state.eliminated?"Eliminated · Click to inspect":"Click to visit this board");
    }
    private void UpdateMinimap()
    {
        var summary=runtime.Summary;if(ReferenceEquals(summary,minimapSummary))return;minimapSummary=summary;
        for(int i=0;i<6;i++)minimapPlayers[i]=-1;
        int local=runtime.Session.LocalBoard,current=local;minimapPlayers[5]=local;
        for(int step=1;step<6;step++){current=summary.players[current].target;if(current<0||current==local)break;minimapPlayers[(5+step)%6]=current;}
        var me=summary.players[local];
        for(int i=0;i<6;i++)
        {
            int player=minimapPlayers[i];minimapButtons[i].interactable=player>=0;
            var sector=minimapSectors[i];sector.Selected=player==runtime.View.ViewedPlayer&&!IsOverview;
            sector.Health=player>=0?(float)summary.players[player].lives/summary.maxLives:0;
            sector.color=player<0?new Color(.12f,.17f,.2f):summary.players[player].eliminated?new Color(.18f,.18f,.19f):player==local?new Color(.86f,.64f,.25f):player==me.target?new Color(.8f,.3f,.25f):player==me.incoming?new Color(.25f,.6f,.85f):new Color(.4f,.57f,.48f);
            sector.SetVerticesDirty();
        }
    }
    private void OnDestroy()
    {
        if(controls!=null)Destroy(controls);neighbours?.Dispose();
        var scene=SceneManager.GetSceneByName(OverviewName);
        if(scene.IsValid()&&scene.isLoaded){SetSceneVisible(scene,false);SceneManager.UnloadSceneAsync(scene);}
        else if(loading!=null)loading.completed+=_=>{var loaded=SceneManager.GetSceneByName(OverviewName);if(loaded.IsValid()&&loaded.isLoaded)SceneManager.UnloadSceneAsync(loaded);};
    }
}
