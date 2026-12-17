using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ValleyTD.Match;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Shares one gameplay scene between detailed boards and lightweight world previews.</summary>
public sealed class V2ViewScenes : MonoBehaviour
{
    public const string OverviewName="TowerDefenseOverview";
    private MatchRuntime runtime;
    private Scene detailScene;
    private readonly Vector3[] boardCentres=new Vector3[6];
    private readonly Quaternion[] boardRotations=new Quaternion[6];
    private HexMap map;
    private Camera cameraView;
    private MapCameraController pan;
    private NeighbourBoardViews neighbours;
    private IslandNameBanners nameBanners;
    private Vector3 centre,basePosition;
    private Quaternion baseRotation;
    private float baseSize,spacing,wholeSize,ringRotation;
    private V2DetailScene detailSettings;
    private int framed=-1,framedSlot=-1;
    private string watching;
    private int scrollTargetPlayer=-1;
    private GameObject controls;
    private GameObject worldCrystal;
    private Transform mainCrystal,crystalOrbit;
    private Quaternion crystalHomeRotation;
    private Vector3 crystalHomePosition,crystalLongAxis,crystalOrbitAxis;
    private readonly PortalMinimapSector[] minimapSectors=new PortalMinimapSector[6];
    private readonly Button[] minimapButtons=new Button[6];
    private readonly Text[] minimapNames=new Text[6];
    private readonly int[] minimapPlayers=new int[6];
    private RectTransform minimap;
    private MatchSummary minimapSummary;
    private bool transitioning;
    private GameObject transitionCanvas;
    private RenderTexture transitionFrame;
    private RawImage transitionImage;
    private RectTransform transitionRect;
    private void PrepareTransition()
    {
        if(transitionCanvas==null)
        {
            transitionCanvas=new GameObject("Board view transition",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=transitionCanvas.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
            var frame=new GameObject("Previous view",typeof(RectTransform),typeof(RawImage));frame.transform.SetParent(transitionCanvas.transform,false);
            transitionRect=frame.GetComponent<RectTransform>();transitionRect.anchorMin=Vector2.zero;transitionRect.anchorMax=Vector2.one;transitionRect.offsetMin=transitionRect.offsetMax=Vector2.zero;
            transitionImage=frame.GetComponent<RawImage>();transitionCanvas.SetActive(false);
        }
        if(transitionFrame!=null&&transitionFrame.width==Screen.width&&transitionFrame.height==Screen.height)return;
        if(transitionFrame!=null){transitionFrame.Release();Destroy(transitionFrame);}
        transitionFrame=new RenderTexture(Mathf.Max(1,Screen.width),Mathf.Max(1,Screen.height),0){name="Board transition frame"};
        transitionFrame.Create();transitionImage.texture=transitionFrame;
    }
    private void Transition(System.Action change,float scale,Vector2 slide)
    {
        if(!transitioning)StartCoroutine(BlendView(change,scale,slide));
    }
    private IEnumerator BlendView(System.Action change,float scale,Vector2 slide)
    {
        transitioning=true;
        double requestedAt=Time.realtimeSinceStartupAsDouble;
        yield return new WaitForEndOfFrame();
        var perf=System.Diagnostics.Stopwatch.StartNew();
        PrepareTransition();
        // Keep the captured frame on the GPU; CPU readback stalls rendering on every switch.
        ScreenCapture.CaptureScreenshotIntoRenderTexture(transitionFrame);
        transitionImage.texture=transitionFrame;
        double captureMs=perf.Elapsed.TotalMilliseconds;
        transitionRect.localScale=Vector3.one;transitionRect.anchoredPosition=Vector2.zero;transitionImage.color=Color.white;
        transitionCanvas.SetActive(true);
        change();
        double changeMs=perf.Elapsed.TotalMilliseconds-captureMs;
        float worstFrame=0;int frames=0;
        for(float elapsed=0;elapsed<.4f;elapsed+=Time.unscaledDeltaTime)
        {
            float t=Mathf.SmoothStep(0,1,elapsed/.4f);
            transitionRect.localScale=Vector3.one*Mathf.Lerp(1,scale,t);transitionRect.anchoredPosition=slide*t;
            transitionImage.color=new Color(1,1,1,1-t);
            yield return null;
            worstFrame=Mathf.Max(worstFrame,Time.unscaledDeltaTime*1000);frames++;
        }
        transitionCanvas.SetActive(false);transitioning=false;
        Debug.Log($"TD_PERF transition player={runtime.View.ViewedPlayer} overview={IsOverview} capture_ms={captureMs:F1} change_ms={changeMs:F1} frames={frames} worst_frame_ms={worstFrame:F1} total_ms={(Time.realtimeSinceStartupAsDouble-requestedAt)*1000:F1}");
    }
    public bool IsOverview { get; private set; }
    public bool IntroPlaying { get; private set; }=true;
    public bool OpeningReady { get; private set; }
    public bool IsReady=>neighbours!=null;
    public int DetailedNeighbours=>neighbours?.VisibleCount??0;
    public void Initialize(MatchRuntime value,Scene scene,HexMap source,HexMap[] authoredNeighbours)
    {
        runtime=value;detailScene=scene;map=source;
        cameraView=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).First(c=>c.CompareTag("MainCamera"));pan=cameraView.GetComponent<MapCameraController>();
        map.TryGetWorldBounds(out var bounds);centre=bounds.center;centre.y=0;var settings=map.GetComponent<V2DetailScene>();detailSettings=settings;spacing=settings.spacing;ringRotation=settings.ringRotation;
        basePosition=cameraView.transform.position;baseRotation=cameraView.transform.rotation;baseSize=cameraView.orthographicSize;wholeSize=baseSize; // Middle zoom uses the authored own-board framing, with only neighbouring edges visible.
        var shop=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TowerShop>(true)).First();
        var neighbourPerf=System.Diagnostics.Stopwatch.StartNew();
        neighbours=new NeighbourBoardViews(runtime,map,shop.ArrowTowerPrefab,authoredNeighbours);
        nameBanners=new IslandNameBanners(map,centre,detailScene);
        var crystalAsset=Resources.Load<GameObject>("Scenery/WorldCrystal");
        if(crystalAsset!=null)
        {
            worldCrystal=Instantiate(crystalAsset);worldCrystal.name="World crystal";
            SceneManager.MoveGameObjectToScene(worldCrystal,detailScene);
            worldCrystal.transform.localScale=Vector3.one*3.5f;
            Vector3 leanDirection=Vector3.ProjectOnPlane(baseRotation*Vector3.forward,Vector3.up).normalized;
            worldCrystal.transform.rotation=Quaternion.AngleAxis(25f,Vector3.Cross(Vector3.up,leanDirection));
            crystalOrbit=new GameObject("Orbiting crystal shards").transform;
            crystalOrbit.SetParent(worldCrystal.transform,false);
            foreach(var mesh in worldCrystal.GetComponentsInChildren<MeshFilter>())
            {
                var part=mesh.transform;
                if(part.name=="WorldCrystal")
                {
                    mainCrystal=part;crystalHomeRotation=part.localRotation;crystalHomePosition=part.localPosition;
                    // FBX axis conversion can leave the mesh's long axis on Y or Z.
                    Vector3 size=mesh.sharedMesh.bounds.size;
                    crystalLongAxis=size.z>size.y&&size.z>size.x?Vector3.forward:size.x>size.y?Vector3.right:Vector3.up;
                    crystalOrbitAxis=worldCrystal.transform.InverseTransformDirection(part.TransformDirection(crystalLongAxis)).normalized;
                }
                else
                {
                    part.SetParent(crystalOrbit,true);
                    part.localPosition*=1.7f;
                }
            }
        }
        Debug.Log($"TD_PERF neighbour_init ms={neighbourPerf.Elapsed.TotalMilliseconds:F1}");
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
            var nameObject=new GameObject("Player name",typeof(RectTransform),typeof(Text),typeof(Outline));nameObject.transform.SetParent(territory.transform,false);
            var nameRect=nameObject.GetComponent<RectTransform>();nameRect.anchorMin=nameRect.anchorMax=new Vector2(.5f,.5f);nameRect.sizeDelta=new Vector2(76,24);
            float angle=minimapSectors[slot].Angle*Mathf.Deg2Rad;nameRect.anchoredPosition=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*68;
            var nameLabel=minimapNames[slot]=nameObject.GetComponent<Text>();nameLabel.font=PlaytestUi.SoftFont;nameLabel.fontSize=11;nameLabel.fontStyle=FontStyle.Bold;nameLabel.alignment=TextAnchor.MiddleCenter;nameLabel.color=Color.white;nameLabel.raycastTarget=false;nameLabel.supportRichText=false;
            nameObject.GetComponent<Outline>().effectColor=new Color(0,0,0,.85f);
        }
        var centreButton=new GameObject("Minimap world overview",typeof(RectTransform),typeof(Image),typeof(Button));centreButton.transform.SetParent(panel.transform,false);
        var centreRect=centreButton.GetComponent<RectTransform>();centreRect.anchorMin=centreRect.anchorMax=new Vector2(.5f,.5f);centreRect.sizeDelta=new Vector2(58,58);centreRect.anchoredPosition=Vector2.zero;
        centreButton.GetComponent<Image>().color=new Color(.09f,.15f,.19f);PlaytestUi.Frame(centreButton.GetComponent<Image>());
        HudIcon.Add(centreButton.transform,HudIconKind.World,new Color(.7f,.85f,.9f),13);
        centreButton.GetComponent<Button>().onClick.AddListener(ShowOverview);centreButton.AddComponent<TowerHover>().Content=()=>"World overview · Click a territory to visit its board";
        panel.SetActive(false); // Player names, gold and attack order now live in the HUD list.
        PrepareTransition();
        StartCoroutine(PlayOpening());
    }
    private IEnumerator PlayOpening()
    {
        while(runtime.Summary==null||runtime.Session.LocalBoard<0||runtime.Session.Phase!=MatchSession.SessionPhase.Playing)yield return null;
        FrameDetail();EnterOverview();pan.FinishZoom();
        bool cameraEnabled=pan.enabled;pan.enabled=false;
        var welcome=new GameObject("Match welcome",typeof(RectTransform),typeof(Text),typeof(CanvasGroup));
        welcome.transform.SetParent(controls.transform,false);
        var rect=welcome.GetComponent<RectTransform>();rect.anchorMin=new Vector2(.1f,.42f);rect.anchorMax=new Vector2(.9f,.62f);rect.offsetMin=rect.offsetMax=Vector2.zero;
        var label=welcome.GetComponent<Text>();label.font=PlaytestUi.SoftFont;label.fontSize=32;label.alignment=TextAnchor.MiddleCenter;
        label.color=new Color(1f,.9f,.65f);label.text="Welcome to Valley TD\nLet the games begin!";label.raycastTarget=false;
        var fade=welcome.GetComponent<CanvasGroup>();fade.blocksRaycasts=false;
        // Let the welcome render before starting its reading time; the loading
        // frame's unscaledDeltaTime can otherwise consume the entire pause.
        yield return null;
        OpeningReady=true;
        while(!runtime.IntroReleased)yield return null;
        yield return new WaitForSecondsRealtime(3f);
        float elapsed=0;
        var start=pan.CaptureView();
        EnterDetail(runtime.Session.LocalBoard);pan.FinishZoom();var destination=pan.CaptureView();
        // Keep all simplified islands visible until the camera reaches the board.
        IsOverview=true;runtime.View.WorldOverview=true;pan.RestoreView(start);
        const float duration=2.4f;
        for(elapsed=0;elapsed<duration;elapsed+=Time.unscaledDeltaTime)
        {
            float t=Mathf.SmoothStep(0,1,elapsed/duration);
            fade.alpha=1-Mathf.Clamp01(elapsed/.45f);
            pan.RestoreView(new MapCameraController.ViewState{position=Vector3.Lerp(start.position,destination.position,t),zoom=Mathf.Lerp(start.zoom,destination.zoom,t)});
            yield return null;
        }
        pan.RestoreView(destination);IsOverview=false;runtime.View.WorldOverview=false;minimapSummary=null;
        Destroy(welcome);IntroPlaying=false;pan.enabled=cameraEnabled;
    }
    private void LayoutBoards()
    {
        int viewed=runtime.View.ViewedPlayer,own=Slot(viewed);Quaternion rotation=map.transform.rotation;
        if(worldCrystal!=null)
        {
            // Centre of the full six-position ring, independent of player count.
            Vector3 offset=Vector3.zero,ringCentre=Vector3.zero;
            for(int step=0;step<6;step++)
            {
                ringCentre+=offset;
                offset+=Quaternion.Euler(0,-60*step,0)*new Vector3(.5f,0,.8660254f)*spacing;
            }
            worldCrystal.transform.position=centre+rotation*Quaternion.Euler(0,ringRotation,0)*(ringCentre/6f)+Vector3.up*1.5f;
        }
        for(int player=0;player<6;player++)
        {
            int steps=(Slot(player)-own+6)%6;Vector3 offset=Vector3.zero;
            for(int step=0;step<steps;step++)offset+=Quaternion.Euler(0,-60*step,0)*new Vector3(.5f,0,.8660254f)*spacing;
            boardCentres[player]=centre+rotation*Quaternion.Euler(0,ringRotation,0)*offset;
            boardRotations[player]=rotation*Quaternion.Euler(0,-60*steps,0);
        }
    }
    private int TerritoryCount=>6;
    private int Slot(int player)
    {
        return (player-runtime.Session.LocalBoard+11)%6;
    }
    public Vector2 MinimapPosition(int player)
    {
        Vector3 midpoint=Vector3.zero;for(int i=0;i<6;i++)midpoint+=boardCentres[i];midpoint/=6f;
        Vector3 offset=boardCentres[player]-midpoint;
        return new Vector2(Vector3.Dot(offset,cameraView.transform.right),Vector3.Dot(offset,cameraView.transform.up)).normalized*88f;
    }
    public void ShowOverview()
    {
        if(!IsReady||IsOverview||transitioning)return;
        EnterOverview();
    }
    private void EnterOverview()
    {
        minimapSummary=null;IsOverview=true;runtime.View.WorldOverview=true;LayoutBoards();
        Vector3 focus=Vector3.zero;for(int i=0;i<6;i++)focus+=boardCentres[i];focus/=6f;
        map.TryGetWorldBounds(out var bounds);float extent=spacing+bounds.extents.magnitude;
        float size=extent*.9f/Mathf.Min(1f,Mathf.Max(.25f,cameraView.aspect));
        scrollTargetPlayer=-1;
        pan.ShowWorld(size,focus,LeaveOverview,SelectScrollTarget,EnterScrollTarget);
        runtime.Watch(runtime.View.ViewedPlayer);watching=null;
    }
    private Vector3? SelectScrollTarget(Vector2 pointer)
    {
        var ray=cameraView.ScreenPointToRay(pointer);
        int selected=neighbours.PlayerAt(ray);
        if(selected<0)
        {
            // The currently detailed island has no cached neighbour copy.
            foreach(var tile in map.GetComponentsInChildren<HexTile>())
            {
                var plane=new Plane(Vector3.up,tile.transform.TransformPoint(Vector3.up*tile.SurfaceHeight));
                if(!plane.Raycast(ray,out float distance))continue;
                Vector3 point=tile.transform.InverseTransformPoint(ray.GetPoint(distance));
                if(Mathf.Abs(point.x)>1f||Mathf.Abs(point.z)>.8661f||Mathf.Abs(point.x)*.8660254f+Mathf.Abs(point.z)*.5f>.8661f)continue;
                selected=runtime.View.ViewedPlayer;break;
            }
        }
        scrollTargetPlayer=selected;
        return selected>=0?(Vector3?)boardCentres[selected]:null;
    }
    private void EnterScrollTarget()
    {
        if(IsOverview&&scrollTargetPlayer>=0)ShowDetail(scrollTargetPlayer);
    }
    private void LeaveOverview(int level)
    {
#if ENABLE_INPUT_SYSTEM
        Vector2 pointer=Mouse.current!=null?Mouse.current.position.ReadValue():Vector2.zero;
#else
        Vector2 pointer=Input.mousePosition;
#endif
        int selected=neighbours.PlayerAt(cameraView.ScreenPointToRay(pointer));
        if(selected>=0)ShowDetail(selected);
        else{IsOverview=false;runtime.View.WorldOverview=false;minimapSummary=null;watching=null;}
    }
    public void SetZoomLevel(int level)
    {
        if(transitioning||IntroPlaying)return;
        level=Mathf.Clamp(level,0,2);
        if(level==2){if(IsOverview)pan.SetZoomLevel(2);else ShowOverview();return;}
        if(IsOverview||runtime.View.ViewedPlayer!=runtime.Session.LocalBoard)EnterDetail(runtime.Session.LocalBoard);
        pan.SetZoomLevel(level);
    }
    public void ShowDetail(int player)
    {
        if(player<0||player>=runtime.Session.PlayerCount||transitioning||IntroPlaying)return;
        if(!IsOverview&&player==runtime.View.ViewedPlayer)return;
        if(IsOverview)
        {
            var currentView=pan.CaptureView();currentView.position-=boardCentres[player]-centre;
            EnterDetail(player);pan.AnimateFrom(currentView);return;
        }
        if(!IsOverview&&pan.ZoomLevel==1&&runtime.Summary!=null)
        {
            var current=runtime.Summary.players[runtime.View.ViewedPlayer];
            if(player==current.incoming||player==current.target)
            {
                Vector3 offset=player==current.incoming?Vector3.left:new Vector3(.5f,0,.8660254f);
                Vector3 travel=map.transform.rotation*Quaternion.Euler(0,ringRotation,0)*offset*spacing;
                StartCoroutine(GlideToNeighbour(player,travel));return;
            }
        }
        float direction=Slot(player)>Slot(runtime.View.ViewedPlayer)?-1f:1f;
        Transition(()=>EnterDetail(player),IsOverview?1.25f:1.03f,IsOverview?Vector2.zero:new Vector2(direction*Screen.width*.12f,0));
    }
    private IEnumerator GlideToNeighbour(int player,Vector3 travel)
    {
        transitioning=true;
        var original=pan.CaptureView();float size=cameraView.orthographicSize;
        bool panEnabled=pan.enabled;pan.enabled=false;
        PrepareTransition();transitionImage.texture=null;transitionImage.color=Color.clear;transitionCanvas.SetActive(true);
        // Move over the already-rendered neighbour. Rebase the world halfway through
        // so the destination becomes the detailed board without moving it on screen.
        bool changed=false;
        const float duration=.95f;
        for(float elapsed=0;elapsed<duration;elapsed+=Time.unscaledDeltaTime)
        {
            float t=Mathf.SmoothStep(0,1,elapsed/duration);
            if(!changed&&t>=.5f){EnterDetail(player);changed=true;}
            cameraView.transform.position=original.position+travel*(t-(changed?1f:0f));
            cameraView.orthographicSize=size*(1f+.14f*Mathf.Sin(Mathf.PI*t));
            yield return null;
        }
        if(!changed)EnterDetail(player);
        pan.RestoreView(original);cameraView.orthographicSize=size;pan.enabled=panEnabled;
        transitionCanvas.SetActive(false);transitioning=false;
    }
    private void EnterDetail(int player)
    {
        if(IsOverview)
        {
            pan.LeaveWorld();runtime.View.WorldOverview=false;
        }
        minimapSummary=null;bool fromOverview=IsOverview;IsOverview=false;runtime.View.SetPresentationActive(true);runtime.View.ViewPlayer(player,deferPresentation:true);framed=-1;FrameDetail();if(fromOverview)pan.SetZoomLevel(1);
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
        if(mainCrystal!=null)
        {
            float seconds=Time.unscaledTime;
            // Spin in mesh space so the long axis retains its authored lean.
            mainCrystal.localRotation=crystalHomeRotation*Quaternion.AngleAxis(seconds*18f,crystalLongAxis);
            mainCrystal.localPosition=crystalHomePosition+crystalHomeRotation*crystalLongAxis*(Mathf.Sin(seconds*1.8f)*.09f);
            crystalOrbit.localRotation=Quaternion.AngleAxis(seconds*12f,crystalOrbitAxis);
        }
        int local=runtime.Session.LocalBoard,viewed=runtime.View.ViewedPlayer;
        if(local<0||local>=runtime.Summary.players.Length||viewed<0||viewed>=runtime.Summary.players.Length)return;
        UpdateMinimap();
        FrameDetail();
        var state=runtime.Summary.players[runtime.View.ViewedPlayer];int attacker=state.incoming,target=state.target;
        if(attacker>=0&&runtime.Summary.players[attacker].eliminated)attacker=-1;
        if(target>=0&&runtime.Summary.players[target].eliminated)target=-1;
        Quaternion rotation=map.transform.rotation;
        Vector3 left=centre+rotation*Quaternion.Euler(0,ringRotation,0)*Vector3.left*spacing,right=centre+rotation*Quaternion.Euler(0,ringRotation,0)*new Vector3(.5f,0,.8660254f)*spacing;
        LayoutBoards();neighbours.UpdateRing(viewed,attacker,target,IsOverview,boardCentres,boardRotations,centre,cameraView);
        nameBanners.Update(runtime,boardCentres,boardRotations,viewed,neighbours,cameraView);
        if(!transitioning&&!IntroPlaying&&pan.ZoomLevel>=1&&Application.isFocused&&(EventSystem.current==null||!EventSystem.current.IsPointerOverGameObject()))
        {
#if ENABLE_INPUT_SYSTEM
            bool clicked=Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame;
            Vector2 pointer=Mouse.current!=null?Mouse.current.position.ReadValue():Vector2.zero;
#else
            bool clicked=Input.GetMouseButtonDown(0);Vector2 pointer=Input.mousePosition;
#endif
            if(clicked&&cameraView.pixelRect.Contains(pointer))
            {
                int selected=neighbours.PlayerAt(cameraView.ScreenPointToRay(pointer));
                if(selected>=0)ShowDetail(selected);
            }

        }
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
        if(minimap==null||!minimap.gameObject.activeSelf)return;
        var summary=runtime.Summary;if(ReferenceEquals(summary,minimapSummary))return;minimapSummary=summary;
        for(int i=0;i<6;i++)minimapPlayers[i]=-1;
        int local=runtime.Session.LocalBoard,current=local;minimapPlayers[5]=local;
        for(int step=1;step<6;step++){current=summary.players[current].target;if(current<0||current==local)break;minimapPlayers[(5+step)%6]=current;}
        var me=summary.players[local];
        for(int i=0;i<6;i++)
        {
            int player=minimapPlayers[i];minimapButtons[i].interactable=player>=0;
            minimapNames[i].text=player>=0?summary.players[player].name:"";
            var sector=minimapSectors[i];sector.Selected=player==runtime.View.ViewedPlayer&&!IsOverview;
            sector.Health=player>=0?(float)summary.players[player].lives/summary.maxLives:0;
            sector.color=player<0?new Color(.12f,.17f,.2f):summary.players[player].eliminated?Color.Lerp(IslandNameBanners.PlayerColour(player),Color.gray,.7f):IslandNameBanners.PlayerColour(player);
            sector.SetVerticesDirty();
        }
    }
    private void OnDestroy()
    {
        if(worldCrystal!=null)Destroy(worldCrystal);
        if(transitionCanvas!=null)Destroy(transitionCanvas);if(transitionFrame!=null){transitionFrame.Release();Destroy(transitionFrame);}
        if(controls!=null)Destroy(controls);nameBanners?.Dispose();neighbours?.Dispose();
    }
}

/// <summary>Flat UI nameplates anchored to the visible front edge of each island.</summary>
internal sealed class IslandNameBanners : System.IDisposable
{
    private static readonly Color[] Palette={new Color(.24f,.43f,.73f),new Color(.69f,.24f,.16f),new Color(.49f,.29f,.62f),new Color(.17f,.53f,.43f),new Color(.78f,.55f,.19f),new Color(.48f,.56f,.23f)};
    public static Color PlayerColour(int player)=>Palette[Mathf.Abs(player)%Palette.Length];
    private sealed class Nameplate
    {
        public RectTransform rect;
        public Text label;
        public CanvasGroup fade;
    }
    private readonly GameObject root;
    private readonly RectTransform canvasRect;
    private readonly Nameplate[] plates=new Nameplate[6];
    private readonly Vector3[] rim;
    public IslandNameBanners(HexMap map,Vector3 centre,Scene scene)
    {
        root=new GameObject("Island nameplates",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        SceneManager.MoveGameObjectToScene(root,scene);
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=15;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
        canvasRect=root.GetComponent<RectTransform>();
        rim=map.GetComponentsInChildren<HexTile>(true).Select(t=>map.transform.InverseTransformPoint(t.transform.position)-centre).ToArray();
    }
    private Nameplate Create(int player)
    {
        var obj=new GameObject("Player "+(player+1)+" nameplate",typeof(RectTransform),typeof(Image),typeof(CanvasGroup));obj.transform.SetParent(root.transform,false);
        var plate=new Nameplate{rect=obj.GetComponent<RectTransform>(),fade=obj.GetComponent<CanvasGroup>()};
        plate.rect.anchorMin=plate.rect.anchorMax=new Vector2(.5f,.5f);plate.rect.sizeDelta=new Vector2(140,28);
        var background=obj.GetComponent<Image>();background.color=new Color(.055f,.065f,.08f,.92f);background.raycastTarget=false;
        PlaytestUi.Frame(background);
        plate.fade.blocksRaycasts=false;plate.fade.interactable=false;
        var strip=new GameObject("Player colour",typeof(RectTransform),typeof(Image));strip.transform.SetParent(obj.transform,false);
        var stripRect=strip.GetComponent<RectTransform>();stripRect.anchorMin=Vector2.zero;stripRect.anchorMax=new Vector2(0,1);stripRect.pivot=new Vector2(0,.5f);stripRect.sizeDelta=new Vector2(4,0);
        var stripImage=strip.GetComponent<Image>();stripImage.color=PlayerColour(player);stripImage.raycastTarget=false;
        var textObject=new GameObject("Name",typeof(RectTransform),typeof(Text));textObject.transform.SetParent(obj.transform,false);
        var textRect=textObject.GetComponent<RectTransform>();textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;textRect.offsetMin=new Vector2(10,2);textRect.offsetMax=new Vector2(-8,-2);
        plate.label=textObject.GetComponent<Text>();plate.label.font=PlaytestUi.SoftFont;plate.label.fontStyle=FontStyle.Bold;plate.label.fontSize=18;plate.label.alignment=TextAnchor.MiddleCenter;
        plate.label.color=new Color(1,.94f,.8f);plate.label.supportRichText=false;plate.label.raycastTarget=false;
        plate.label.resizeTextForBestFit=true;plate.label.resizeTextMinSize=14;plate.label.resizeTextMaxSize=18;
        plates[player]=plate;return plate;
    }
    public void Update(MatchRuntime runtime,Vector3[] centres,Quaternion[] rotations,int viewed,NeighbourBoardViews neighbours,Camera camera)
    {
        Vector3 outward=Vector3.ProjectOnPlane(-camera.transform.forward,Vector3.up).normalized;
        if(outward.sqrMagnitude<.1f)outward=Vector3.back;
        Vector3 right=Vector3.Cross(Vector3.up,outward);
        for(int player=0;player<runtime.Session.PlayerCount;player++)
        {
            float alpha=player==viewed?1:neighbours.VisibleAmount(player);var plate=plates[player];
            if(alpha<=0){if(plate!=null)plate.rect.gameObject.SetActive(false);continue;}
            if(plate==null)plate=Create(player);
            Vector3 edge=Vector3.zero;float score=float.NegativeInfinity;
            foreach(var point in rim)
            {
                Vector3 offset=rotations[player]*point;float next=Vector3.Dot(offset,outward)-Mathf.Abs(Vector3.Dot(offset,right))*.45f;
                if(next>score){score=next;edge=offset;}
            }
            edge.y=0;
            Vector3 screen=camera.WorldToScreenPoint(centres[player]+edge+outward*1.5f-Vector3.up*1.1f);
            bool visible=screen.z>0&&camera.pixelRect.Contains(new Vector2(screen.x,screen.y));
            plate.rect.gameObject.SetActive(visible);if(!visible)continue;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,screen,null,out var position);
            plate.rect.anchoredPosition=position+Vector2.down*24f;
            plate.label.text=runtime.Summary.players[player].name;
            plate.rect.sizeDelta=new Vector2(Mathf.Clamp(plate.label.preferredWidth+24f,72f,190f),28f);
            plate.fade.alpha=alpha;
        }
    }
    public void Dispose(){if(root!=null)UnityEngine.Object.Destroy(root);}
}
