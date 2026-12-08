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
    private GameObject controls;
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
    }
    private void LayoutBoards()
    {
        int viewed=runtime.View.ViewedPlayer,own=Slot(viewed);Quaternion rotation=map.transform.rotation;
        for(int player=0;player<runtime.Session.PlayerCount;player++)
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
        int anchor=TerritoryCount-1;
        if(runtime.Summary==null)return anchor;
        int current=runtime.Session.LocalBoard;if(current==player)return anchor;
        for(int step=1;step<TerritoryCount;step++){if(current<0||current>=runtime.Summary.players.Length)break;current=runtime.Summary.players[current].target;if(current<0||current==runtime.Session.LocalBoard)break;if(current==player)return (anchor+step)%TerritoryCount;}
        return anchor;
    }
    public void ShowOverview()
    {
        if(!IsReady||IsOverview||transitioning)return;
        EnterOverview();
    }
    private void EnterOverview()
    {
        minimapSummary=null;IsOverview=true;runtime.View.WorldOverview=true;LayoutBoards();
        Vector3 focus=Vector3.zero;for(int i=0;i<runtime.Session.PlayerCount;i++)focus+=boardCentres[i];focus/=Mathf.Max(1,runtime.Session.PlayerCount);
        map.TryGetWorldBounds(out var bounds);float extent=spacing*1.15f+bounds.extents.magnitude;
        float size=extent/Mathf.Min(1f,Mathf.Max(.25f,cameraView.aspect));
        pan.ShowWorld(size,focus,LeaveOverview);
        runtime.Watch(runtime.View.ViewedPlayer);watching=null;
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
    public void ShowDetail(int player)
    {
        if(player<0||player>=runtime.Session.PlayerCount||transitioning)return;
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
        if(!transitioning&&pan.ZoomLevel>=1&&Application.isFocused&&(EventSystem.current==null||!EventSystem.current.IsPointerOverGameObject()))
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
            if(IsOverview)
            {
#if ENABLE_INPUT_SYSTEM
                bool zoomIn=Mouse.current!=null&&Mouse.current.scroll.ReadValue().y>0;
#else
                bool zoomIn=Input.mouseScrollDelta.y>0;
#endif
                if(zoomIn){int selected=neighbours.PlayerAt(cameraView.ScreenPointToRay(pointer));if(selected>=0)ShowDetail(selected);}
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
        if(transitionCanvas!=null)Destroy(transitionCanvas);if(transitionFrame!=null){transitionFrame.Release();Destroy(transitionFrame);}
        if(controls!=null)Destroy(controls);nameBanners?.Dispose();neighbours?.Dispose();
    }
}

/// <summary>Lightweight cloth name banners attached to the visible rim of each island.</summary>
internal sealed class IslandNameBanners : System.IDisposable
{
    private const int Columns=16,Rows=3;
    private const float Width=6.2f;
    private static readonly Color[] Palette={new Color(.24f,.43f,.73f),new Color(.69f,.24f,.16f),new Color(.49f,.29f,.62f),new Color(.17f,.53f,.43f),new Color(.78f,.55f,.19f),new Color(.48f,.56f,.23f)};
    public static Color PlayerColour(int player)=>Palette[Mathf.Abs(player)%Palette.Length];
    private sealed class Banner
    {
        public Transform root;public Mesh mesh;public Vector3[] vertices;public LineRenderer trim,rail;public Text label;public CanvasGroup textGroup;
        public Material[] materials;public Color[] colours;public float alpha=-1;public string name;
    }
    private readonly GameObject root;
    private readonly Banner[] banners=new Banner[6];
    private readonly Vector3[] rim;
    private readonly System.Collections.Generic.List<Material> ownedMaterials=new System.Collections.Generic.List<Material>();
    public IslandNameBanners(HexMap map,Vector3 centre,Scene scene)
    {
        root=new GameObject("Island name banners");SceneManager.MoveGameObjectToScene(root,scene);
        rim=map.GetComponentsInChildren<HexTile>(true).Select(t=>map.transform.InverseTransformPoint(t.transform.position)-centre).ToArray();
    }
    private Material MakeMaterial(string name,Color colour)
    {
        var material=new Material(Resources.Load<Material>("GameplayUnlit")){name=name};
        if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",colour);
        if(material.HasProperty("_Color"))material.SetColor("_Color",colour);
        if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.08f);
        if(material.HasProperty("_Cull"))material.SetFloat("_Cull",0);
        ownedMaterials.Add(material);return material;
    }
    private Banner Create(int player)
    {
        var banner=new Banner();var obj=new GameObject("Player "+(player+1)+" cloth name banner");obj.transform.SetParent(root.transform,false);banner.root=obj.transform;
        Color colour=PlayerColour(player);
        banner.colours=new[]{colour,Color.Lerp(colour,Color.black,.25f),Color.Lerp(colour,new Color(1,.84f,.55f),.10f),new Color(.69f,.44f,.16f),new Color(.27f,.15f,.065f)};
        banner.materials=banner.colours.Select((c,i)=>MakeMaterial("Banner "+player+" material "+i,c)).ToArray();
        var cloth=new GameObject("Faceted cloth",typeof(MeshFilter),typeof(MeshRenderer));cloth.transform.SetParent(banner.root,false);
        banner.mesh=new Mesh{name="Soft pennant cloth "+player};banner.mesh.MarkDynamic();banner.vertices=new Vector3[(Columns+1)*(Rows+1)];
        var uv=new Vector2[banner.vertices.Length];var triangles=Enumerable.Range(0,3).Select(_=>new System.Collections.Generic.List<int>()).ToArray();
        for(int row=0;row<=Rows;row++)for(int col=0;col<=Columns;col++)uv[row*(Columns+1)+col]=new Vector2(col/(float)Columns,1-row/(float)Rows);
        for(int row=0;row<Rows;row++)for(int col=0;col<Columns;col++)
        {
            int start=row*(Columns+1)+col,shade=col<2||col>=Columns-2?1:col%5==0?2:0;
            triangles[shade].AddRange(new[]{start,start+1,start+Columns+2,start,start+Columns+2,start+Columns+1});
        }
        FillCloth(banner,player,0);banner.mesh.uv=uv;banner.mesh.subMeshCount=3;for(int i=0;i<3;i++)banner.mesh.SetTriangles(triangles[i],i);
        cloth.GetComponent<MeshFilter>().sharedMesh=banner.mesh;var renderer=cloth.GetComponent<MeshRenderer>();renderer.sharedMaterials=banner.materials.Take(3).ToArray();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        var trimObject=new GameObject("Warm woven top trim",typeof(LineRenderer));trimObject.transform.SetParent(banner.root,false);banner.trim=trimObject.GetComponent<LineRenderer>();banner.trim.useWorldSpace=false;banner.trim.positionCount=Columns+1;banner.trim.startWidth=banner.trim.endWidth=.055f;banner.trim.sharedMaterial=banner.materials[3];banner.trim.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        var railObject=new GameObject("Curved wooden rail",typeof(LineRenderer));railObject.transform.SetParent(banner.root,false);banner.rail=railObject.GetComponent<LineRenderer>();banner.rail.useWorldSpace=false;banner.rail.positionCount=Columns+1;banner.rail.startWidth=banner.rail.endWidth=.13f;banner.rail.sharedMaterial=banner.materials[4];banner.rail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach(float side in new[]{-1f,1f})
        {
            Wood("Small wooden peg",banner,new Vector3(side*(Width*.5f+.11f),.11f,.87f),new Vector3(.13f,.38f,.3f));
            Wood("Cloth fastening",banner,new Vector3(side*(Width*.5f-.15f),.035f,.63f),new Vector3(.085f,.24f,.065f));
        }
        var canvasObject=new GameObject("Player name",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup));canvasObject.transform.SetParent(banner.root,false);
        var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;banner.textGroup=canvasObject.GetComponent<CanvasGroup>();banner.textGroup.blocksRaycasts=false;banner.textGroup.interactable=false;
        var rect=canvasObject.GetComponent<RectTransform>();rect.sizeDelta=new Vector2(550,120);rect.localScale=Vector3.one*.01f;rect.localPosition=new Vector3(0,-.88f,-.17f);
        var textObject=new GameObject("Name",typeof(RectTransform),typeof(Text),typeof(Outline));textObject.transform.SetParent(canvasObject.transform,false);
        var textRect=textObject.GetComponent<RectTransform>();textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;textRect.offsetMin=textRect.offsetMax=Vector2.zero;
        banner.label=textObject.GetComponent<Text>();banner.label.font=PlaytestUi.SoftFont;banner.label.fontStyle=FontStyle.Bold;banner.label.fontSize=78;banner.label.alignment=TextAnchor.MiddleCenter;banner.label.color=new Color(1,.90f,.70f);banner.label.supportRichText=false;banner.label.raycastTarget=false;
        textObject.GetComponent<Outline>().effectColor=new Color(.15f,.08f,.035f,.8f);textObject.GetComponent<Outline>().effectDistance=new Vector2(1.5f,-1.5f);
        banners[player]=banner;return banner;
    }
    private void Wood(string name,Banner banner,Vector3 position,Vector3 scale)
    {
        var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.SetParent(banner.root,false);obj.transform.localPosition=position;obj.transform.localScale=scale;
        var collider=obj.GetComponent<Collider>();collider.enabled=false;UnityEngine.Object.Destroy(collider);obj.GetComponent<Renderer>().sharedMaterial=banner.materials[4];obj.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    private static void FillCloth(Banner banner,int player,float time)
    {
        for(int row=0;row<=Rows;row++)for(int col=0;col<=Columns;col++)
        {
            float u=col/(float)Columns,v=row/(float)Rows,x=u*2-1;
            float top=-.13f*(1-x*x),bottom=-1.80f-.48f*(1-Mathf.Abs(x));
            float ripple=(Mathf.Sin(u*Mathf.PI*3+time*1.6f+player*.7f)*.045f+Mathf.Sin(u*12+time)*.015f)*v;
            banner.vertices[row*(Columns+1)+col]=new Vector3(x*Width*.5f,Mathf.Lerp(top,bottom,v),.72f*x*x+ripple);
        }
        banner.mesh.vertices=banner.vertices;banner.mesh.RecalculateNormals();banner.mesh.RecalculateBounds();
        if(banner.trim!=null)for(int col=0;col<=Columns;col++)banner.trim.SetPosition(col,banner.vertices[col]+Vector3.back*.025f);
        if(banner.rail!=null)for(int col=0;col<=Columns;col++)banner.rail.SetPosition(col,banner.vertices[col]+new Vector3(0,.13f,.055f));
    }
    public void Update(MatchRuntime runtime,Vector3[] centres,Quaternion[] rotations,int viewed,NeighbourBoardViews neighbours,Camera camera)
    {
        Vector3 outward=Vector3.ProjectOnPlane(-camera.transform.forward,Vector3.up).normalized;
        if(outward.sqrMagnitude<.1f)outward=Vector3.back;
        Vector3 right=Vector3.Cross(Vector3.up,outward);
        for(int player=0;player<runtime.Session.PlayerCount;player++)
        {
            float alpha=player==viewed?1:neighbours.VisibleAmount(player);var banner=banners[player];
            if(alpha<=0){if(banner!=null)banner.root.gameObject.SetActive(false);continue;}
            if(banner==null)banner=Create(player);banner.root.gameObject.SetActive(true);
            Vector3 edge=Vector3.zero;float score=float.NegativeInfinity;
            foreach(var point in rim)
            {
                Vector3 offset=rotations[player]*point;float next=Vector3.Dot(offset,outward)-Mathf.Abs(Vector3.Dot(offset,right))*.45f;
                if(next>score){score=next;edge=offset;}
            }
            edge.y=0;banner.root.position=centres[player]+edge+outward*2.3f+Vector3.up*1.10f;
            banner.root.rotation=Quaternion.LookRotation(-outward,Vector3.up);
            string name=runtime.Summary.players[player].name;if(banner.name!=name){banner.name=name;banner.label.text=name;}
            FillCloth(banner,player,Time.unscaledTime);
            if(Mathf.Abs(banner.alpha-alpha)>.001f)
            {
                banner.alpha=alpha;banner.textGroup.alpha=alpha;
                for(int i=0;i<banner.materials.Length;i++)
                {
                    var material=banner.materials[i];var colour=banner.colours[i];colour.a=alpha;
                    if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",colour);if(material.HasProperty("_Color"))material.SetColor("_Color",colour);
                    bool fading=alpha<.999f;material.renderQueue=fading?3000:2000;
                    if(material.HasProperty("_Surface"))material.SetFloat("_Surface",fading?1:0);
                    if(material.HasProperty("_SrcBlend"))material.SetFloat("_SrcBlend",fading?5:1);
                    if(material.HasProperty("_DstBlend"))material.SetFloat("_DstBlend",fading?10:0);
                    if(material.HasProperty("_ZWrite"))material.SetFloat("_ZWrite",fading?0:1);
                    if(fading)material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
            }
        }
    }
    public void Dispose()
    {
        if(root!=null)UnityEngine.Object.Destroy(root);foreach(var banner in banners)if(banner!=null)UnityEngine.Object.Destroy(banner.mesh);
        foreach(var material in ownedMaterials)UnityEngine.Object.Destroy(material);
    }
}
