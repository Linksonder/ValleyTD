using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ValleyTD.Match;
using ValleyTD.Towers;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

public sealed partial class TowerShop
{
    private bool menuJournalMode;
    private HexMap menuJournalMap;
    private UnityEngine.Rendering.VolumeProfile menuLightingProfile;
    private MenuMazeExample[] menuMazes;
    private string mazeLibraryNotice="";
    public bool MenuJournalOpen=>treePanel!=null&&treePanel.activeSelf;

    public static TowerShop CreateMenuJournal(HexMap map,bool maze,UnityEngine.Rendering.VolumeProfile lightingProfile=null)
    {
        // Configure before activation so no gameplay shop, board or economy is started.
        var host=new GameObject("Menu journals");host.SetActive(false);
        var journal=host.AddComponent<TowerShop>();journal.menuJournalMode=true;journal.menuJournalMap=map;
        journal.menuLightingProfile=lightingProfile;
        journal.progression=TowerProgressionAsset.Load().CreateSettings();journal.tiles=Array.Empty<HexTile>();
        if(EventSystem.current==null)
        {
            journal.ownedEventSystem=new GameObject("Journal Event System",typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            journal.ownedEventSystem.AddComponent<InputSystemUIInputModule>();
#else
            journal.ownedEventSystem.AddComponent<StandaloneInputModule>();
#endif
        }
        journal.uiRoot=new GameObject("Journal canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        journal.uiRoot.transform.SetParent(host.transform,false);
        var canvas=journal.uiRoot.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
        var scaler=journal.uiRoot.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
        var sky=Resources.Load<Texture2D>("Atmosphere/FloatingIslandSky");
        if(sky!=null)
        {
            var artwork=new GameObject("Floating island backdrop",typeof(RectTransform),typeof(RawImage),typeof(AspectRatioFitter));artwork.transform.SetParent(journal.uiRoot.transform,false);
            var image=artwork.GetComponent<RawImage>();image.texture=sky;image.color=new Color(.38f,.62f,.60f);image.raycastTarget=false;
            var fit=artwork.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fit.aspectRatio=(float)sky.width/sky.height;
        }
        var background=Panel("Journal background",journal.uiRoot.transform,new Color(.015f,.065f,.07f,.7f));
        var trim=background.GetComponent<FantasyPanelBorder>();if(trim!=null)trim.enabled=false;
        Layout(background,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        // The reused details widget expects a shop anchor; this is only an invisible anchor.
        journal.shopPanel=Panel("Journal details anchor",journal.uiRoot.transform,Color.clear);
        journal.shopPanel.GetComponent<Image>().raycastTarget=false;
        Layout(journal.shopPanel,new Vector2(.5f,0),new Vector2(.5f,0),Vector2.zero,Vector2.zero);
        host.SetActive(true);
        Canvas.ForceUpdateCanvases();
        if(maze)journal.OpenMenuMazeJournal();else journal.OpenTree();
        return journal;
    }
    private void UpdateMenuJournal()
    {
        if(MenuJournalOpen&&treePanel.name!="Maze Journal")
        {
            var canvas=(RectTransform)uiRoot.transform;
            float scale=Mathf.Min(1,(canvas.rect.width-32)/900,(canvas.rect.height-32)/740);
            if(scale>0)treePanel.transform.localScale=Vector3.one*scale;
        }
        RefreshBuyHover();
#if ENABLE_INPUT_SYSTEM
        bool close=Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool close=Input.GetKeyDown(KeyCode.Escape);
#endif
        if(close&&treePanel!=null){HideTraitTowerHover();treePanel.SetActive(false);}
    }
    private void ApplyJournalTheme(RectTransform panel)
    {
        var gold=new Color(1,.82f,.48f);
        foreach(var frame in panel.GetComponentsInChildren<TowerBuyFrame>(true))
        {
            frame.JournalSurface=true;frame.StoneFrame=frame.transform==panel&&treePanel!=null&&panel.gameObject==treePanel;
            frame.color=Color.white;frame.SetVerticesDirty();
            var button=frame.GetComponent<Button>();
            if(button!=null)
            {
                button.targetGraphic=frame;button.transition=Selectable.Transition.ColorTint;
                var colors=button.colors;colors.normalColor=new Color(.86f,.86f,.86f);colors.highlightedColor=Color.white;colors.selectedColor=Color.white;colors.pressedColor=new Color(.65f,.7f,.65f);colors.fadeDuration=.12f;button.colors=colors;
                button.navigation=new Navigation{mode=Navigation.Mode.None};
            }
        }
        foreach(var text in panel.GetComponentsInChildren<Text>(true))
        {
            if(text.name=="Trait title"||text.name=="Maze journal heading"||text.name=="Guide title")
            {
                text.color=gold;text.fontStyle=FontStyle.Bold;text.fontSize=32;text.resizeTextMaxSize=32;
            }
            else if(text.name=="Unlocks"||text.name=="Tower name"||text.name=="Affinity required"||text.name=="Layout name")text.color=gold;
        }
    }
    private sealed class MenuMazeExample
    {
        public BoardDefinition map;
        public int[] raised,path,towers;
        public string title,hint;
        public MazeLayout layout;
    }
    private void BuildMenuMazes()
    {
        if(menuMazes!=null||menuJournalMap==null)return;
        var route=menuJournalMap.GetComponentInChildren<HexEnemyRoute>(true);
        if(route==null||route.SpawnTile==null||route.GoalTile==null)return;
        var definition=SceneBoardDefinition.Read(menuJournalMap,route);
        var saved=Resources.Load<TextAsset>(MazeLibrary.ResourcePath);
        if(saved!=null)
        {
            try
            {
                var library=MazeLibrary.Parse(saved.text);var examples=new List<MenuMazeExample>();
                foreach(var layout in library.mazes)
                {
                    var draft=new MazeDraft(definition);
                    if(!draft.TryLoad(layout,out string reason))throw new ArgumentException(layout.name+": "+reason);
                    examples.Add(new MenuMazeExample{map=definition,raised=draft.Raised,path=draft.Path,towers=Array.Empty<int>(),title=layout.name,hint=layout.description,layout=layout});
                }
                if(examples.Count>0){menuMazes=examples.ToArray();return;}
            }
            catch(Exception error){mazeLibraryNotice="Saved mazes could not be loaded: "+error.Message;}
        }
        menuMazes=new[]{new MenuMazeExample{map=definition,raised=Array.Empty<int>(),path=Array.Empty<int>(),towers=Array.Empty<int>(),title="Basic island",hint="",layout=new MazeLayout{id="basic-island",name="Basic island"}}};
    }
    private void OpenMenuMazeJournal(int example=0)
    {
        CancelPlacement();HideTraitTowerHover();
        if(treePanel!=null)Destroy(treePanel);
        treeText=null;traitMilestones.Clear();treeNodes.Clear();BuildMenuMazes();
        var panel=(RectTransform)new GameObject("Maze Journal",typeof(RectTransform)).transform;panel.SetParent(uiRoot.transform,false);treePanel=panel.gameObject;
        Layout(panel,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var back=HoverFrame("Back to menu",panel);back.GetComponent<TowerBuyFrame>().raycastTarget=true;
        Layout(back,new Vector2(0,1),new Vector2(0,1),new Vector2(48,-86),new Vector2(200,-40));
        back.gameObject.AddComponent<Button>().onClick.AddListener(()=>{HideTraitTowerHover();treePanel.SetActive(false);});
        var backLabel=Label("Back label",back,20,TextAnchor.MiddleCenter);backLabel.text="Back";
        Layout(backLabel.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var title=Label("Maze journal heading",panel,30,TextAnchor.MiddleLeft);title.text="MAZE JOURNAL";
        Layout(title.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(48,-165),new Vector2(360,-115));
        var explanation=Label("Mazing explanation",panel,20,TextAnchor.UpperLeft);
        explanation.text="Guide enemies along a longer route, giving your towers more time to attack.\n\nRaise hexes to create bends and bring the road past your towers more than once. Always keep a path open between entry and exit.\n\nTry your own layout, or explore Maze leaf for inspiration.";
        explanation.resizeTextMinSize=18;
        Layout(explanation.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(48,-425),new Vector2(350,-185));
        var hint=Label("Island controls",panel,16,TextAnchor.MiddleLeft);hint.text="Left-drag to raise · Right-drag to erase · Esc to return";
        hint.text="Left-drag: raise a hex\nRight-drag: erase a hex\nEsc: return to menu";
        Layout(hint.rectTransform,new Vector2(0,1),new Vector2(0,1),new Vector2(48,-660),new Vector2(350,-570));
        var status=Label("Road status",panel,15,TextAnchor.MiddleLeft);
        Layout(status.rectTransform,Vector2.zero,Vector2.zero,new Vector2(48,24),new Vector2(350,100));
        if(menuMazes==null){status.text="Island prefab is unavailable.";ApplyJournalTheme(panel);return;}
        example=Mathf.Clamp(example,0,menuMazes.Length-1);var sample=menuMazes[example];
        var draft=new MazeDraft(sample.map);
        var viewport=new GameObject("Island scene preview",typeof(RectTransform),typeof(CanvasRenderer),typeof(MazeIslandPreview));viewport.transform.SetParent(panel,false);
        var preview=viewport.GetComponent<MazeIslandPreview>();
        Layout(preview.rectTransform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        viewport.transform.SetAsFirstSibling();
        preview.Initialize(menuJournalMap,draft,menuLightingProfile);
        string Summary()=>draft.Raised.Length+" raised hexes · Road: "+draft.Path.Length+" hexes";
        status.text=Summary();
        preview.EditCell=(cell,erase)=>
        {
            if(draft.TryPaint(cell,!erase,out string reason)){preview.RefreshTerrain();status.text=Summary();}
            else status.text=reason;
        };
        void Action(string caption,float top,UnityEngine.Events.UnityAction clicked)
        {
            var button=HoverFrame(caption,panel);button.GetComponent<TowerBuyFrame>().raycastTarget=true;
            Layout(button,new Vector2(0,1),new Vector2(0,1),new Vector2(48,-top-46),new Vector2(350,-top));
            button.gameObject.AddComponent<Button>().onClick.AddListener(clicked);
            var label=Label("Action",button,18,TextAnchor.MiddleCenter);label.text=caption;
            Layout(label.rectTransform,Vector2.zero,Vector2.one,new Vector2(8,0),new Vector2(-8,0));
        }
        Action("Empty maze",446,()=>{draft.Clear();preview.RefreshTerrain();status.text=Summary();});
        Action("Maze leaf",506,()=>
        {
            menuMazes=null;mazeLibraryNotice="";BuildMenuMazes();
            var leaf=menuMazes?.FirstOrDefault(m=>m.layout.id=="example-maze-leaf");
            if(leaf==null){status.text=string.IsNullOrEmpty(mazeLibraryNotice)?"example maze leaf was not found in CommonMazes.json.":mazeLibraryNotice;return;}
            if(!draft.TryLoad(leaf.layout,out string reason)){status.text=reason;return;}
            preview.RefreshTerrain();status.text="Maze leaf. "+Summary();
        });
        if(!string.IsNullOrEmpty(mazeLibraryNotice))status.text=mazeLibraryNotice;
        ApplyJournalTheme(panel);
    }
}

// A camera view of the existing island prefab, with the game's own terrain and road rendering.
public sealed class MazeIslandPreview : RawImage,IPointerDownHandler,IDragHandler,IPointerMoveHandler,IPointerExitHandler
{
    public Action<int,bool> EditCell;
    private GameObject world;
    private Camera previewCamera;
    private RenderTexture target;
    private HexTile[] tiles;
    private BoardVisual terrain;
    private MazeDraft draft;
    private LineRenderer hoverOutline;
    private Material hoverMaterial;
    private int hovered=-1;
    private int revision,lastPainted=-1;
    public void Initialize(HexMap prefab,MazeDraft value,UnityEngine.Rendering.VolumeProfile lightingProfile=null)
    {
        draft=value;world=new GameObject("Journal island preview");world.SetActive(false);
        world.transform.position=new Vector3(5000,0,5000);
        var island=Instantiate(prefab,world.transform,false);island.name="Island (existing TowerDefenseMap prefab)";
        foreach(var route in island.GetComponentsInChildren<HexEnemyRoute>(true))route.enabled=false;
        foreach(var tower in island.GetComponentsInChildren<ModularTower>(true))tower.gameObject.SetActive(false);
        foreach(var camera in island.GetComponentsInChildren<Camera>(true))camera.enabled=false;
        foreach(var item in island.GetComponentsInChildren<Transform>(true))item.gameObject.layer=31;
        world.SetActive(true);
        tiles=island.GetComponentsInChildren<HexTile>(true).OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
        terrain=new BoardVisual(island);
        var cameraRoot=new GameObject("Island preview camera",typeof(Camera));cameraRoot.transform.SetParent(world.transform,false);
        previewCamera=cameraRoot.GetComponent<Camera>();previewCamera.orthographic=true;previewCamera.cullingMask=1<<31;
        previewCamera.clearFlags=CameraClearFlags.SolidColor;previewCamera.backgroundColor=Color.clear;previewCamera.nearClipPlane=.1f;previewCamera.farClipPlane=250;
        float aspect=Mathf.Max(.1f,rectTransform.rect.width/Mathf.Max(1,rectTransform.rect.height));
        target=new RenderTexture(1280,Mathf.RoundToInt(1280/aspect),24,RenderTextureFormat.ARGB32){name="Maze island preview"};target.Create();
        texture=target;color=Color.white;raycastTarget=true;previewCamera.targetTexture=target;previewCamera.aspect=aspect;previewCamera.depth=-2000;
        var cameraData=previewCamera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        cameraData.renderShadows=true;
        cameraData.renderPostProcessing=lightingProfile!=null;cameraData.volumeLayerMask=1<<31;cameraData.dithering=true;
        cameraData.antialiasing=UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        if(lightingProfile!=null)
        {
            world.layer=31;var volume=world.AddComponent<UnityEngine.Rendering.Volume>();volume.isGlobal=true;volume.sharedProfile=lightingProfile;
        }
        var lightRoot=new GameObject("Island preview light",typeof(Light));lightRoot.transform.SetParent(world.transform,false);
        var light=lightRoot.GetComponent<Light>();light.type=LightType.Directional;light.intensity=.55f;light.color=new Color(1,.94509804f,.8745098f);light.cullingMask=1<<31;light.shadows=LightShadows.Soft;
        light.shadowBias=0;light.shadowNormalBias=0;light.shadowStrength=1;
        lightRoot.transform.rotation=new Quaternion(.36497167f,-.27781594f,.11507513f,.88111955f);
        RefreshTerrain();
        island.TryGetWorldBounds(out var bounds);
        previewCamera.transform.rotation=new Quaternion(.3805871f,-.09657171f,.040001318f,.9188185f);
        // Fit each visible mesh in camera space rather than a loose world-space bounding box.
        var inverse=Quaternion.Inverse(previewCamera.transform.rotation);var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
        float minDepth=float.PositiveInfinity,maxDepth=float.NegativeInfinity;
        foreach(var renderer in island.GetComponentsInChildren<MeshRenderer>())if(renderer.enabled)
        {
            var box=renderer.bounds;
            for(int corner=0;corner<8;corner++)
            {
                var point=inverse*(box.center+Vector3.Scale(box.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1))-bounds.center);
                min=Vector2.Min(min,new Vector2(point.x,point.y));max=Vector2.Max(max,new Vector2(point.x,point.y));
                minDepth=Mathf.Min(minDepth,point.z);maxDepth=Mathf.Max(maxDepth,point.z);
            }
        }
        var centre=(min+max)*.5f;
        // Orthographic zoom is independent of distance. Keep the island inside URP's shadow range.
        float cameraDistance=Mathf.Max(2,-minDepth+2);
        previewCamera.transform.position=bounds.center+previewCamera.transform.rotation*new Vector3(centre.x,centre.y,0)-previewCamera.transform.forward*cameraDistance;
        previewCamera.farClipPlane=Mathf.Max(10,cameraDistance+maxDepth+5);
        previewCamera.orthographicSize=Mathf.Max((max.y-min.y)*.5f,(max.x-min.x)*.5f/aspect)*1.02f;
        // Leave a quiet left column for the journal explanation and layout choices.
        previewCamera.transform.position-=previewCamera.transform.right*(previewCamera.orthographicSize*aspect*.2f);
        var outline=new GameObject("Hovered hex",typeof(LineRenderer));outline.layer=31;outline.transform.SetParent(world.transform,false);
        hoverOutline=outline.GetComponent<LineRenderer>();hoverOutline.useWorldSpace=true;hoverOutline.loop=true;hoverOutline.positionCount=6;
        hoverOutline.startWidth=hoverOutline.endWidth=.055f;hoverOutline.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;hoverOutline.receiveShadows=false;
        hoverMaterial=new Material(Resources.Load<Material>("GameplayUnlit")){color=new Color(1,.83f,.32f)};hoverOutline.sharedMaterial=hoverMaterial;hoverOutline.enabled=false;
    }
    public void RefreshTerrain(){terrain.ApplyMazeTerrain(draft,++revision);ShowHover(hovered);}
    public void OnPointerDown(PointerEventData e){lastPainted=-1;Paint(e);}
    public void OnDrag(PointerEventData e)=>Paint(e);
    public void OnPointerMove(PointerEventData e)=>ShowHover(PickHex(e.position,e.enterEventCamera));
    public void OnPointerExit(PointerEventData e)=>ShowHover(-1);
    private void ShowHover(int cell)
    {
        hovered=cell;if(hoverOutline==null)return;hoverOutline.enabled=cell>=0;if(cell<0)return;
        hoverMaterial.color=draft.CanPaint(cell,true)?new Color(1,.83f,.32f):new Color(1,.2f,.15f);
        var tile=tiles[cell];
        for(int side=0;side<6;side++){float angle=side*Mathf.PI/3;hoverOutline.SetPosition(side,tile.transform.TransformPoint(new Vector3(Mathf.Cos(angle)*.97f,tile.WalkSurfaceHeight+.055f,Mathf.Sin(angle)*.97f)));}
    }
    private void Paint(PointerEventData e)
    {
        if(previewCamera==null||EditCell==null||e.button==PointerEventData.InputButton.Middle)return;
        int hit=PickHex(e.position,e.pressEventCamera);ShowHover(hit);
        if(hit<0||hit==lastPainted)return;lastPainted=hit;EditCell(hit,e.button==PointerEventData.InputButton.Right);
    }
    private int PickHex(Vector2 screen,Camera eventCamera)
    {
        if(previewCamera==null||!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,eventCamera,out var point)||!rectTransform.rect.Contains(point))return -1;
        var rect=rectTransform.rect;var ray=previewCamera.ViewportPointToRay(new Vector3((point.x-rect.xMin)/rect.width,(point.y-rect.yMin)/rect.height,0));
        int hit=-1;float nearest=float.PositiveInfinity;
        for(int cell=0;cell<tiles.Length;cell++)
        {
            var tile=tiles[cell];var plane=new Plane(tile.transform.up,tile.transform.TransformPoint(Vector3.up*tile.SurfaceHeight));
            if(!plane.Raycast(ray,out float distance)||distance>=nearest)continue;
            var local=tile.transform.InverseTransformPoint(ray.GetPoint(distance));float x=Mathf.Abs(local.x),z=Mathf.Abs(local.z);
            if(x>1||z>.866026f||1.732051f*x+z>1.732051f)continue;
            nearest=distance;hit=cell;
        }
        return hit;
    }
    protected override void OnEnable(){base.OnEnable();if(world!=null)world.SetActive(true);}
    protected override void OnDisable(){if(world!=null)world.SetActive(false);base.OnDisable();}
    protected override void OnDestroy()
    {
        terrain?.DisposeMazeTerrain();
        if(previewCamera!=null)previewCamera.targetTexture=null;
        if(target!=null){target.Release();Destroy(target);}
        if(world!=null)Destroy(world);
        if(hoverMaterial!=null)Destroy(hoverMaterial);
        base.OnDestroy();
    }
}
