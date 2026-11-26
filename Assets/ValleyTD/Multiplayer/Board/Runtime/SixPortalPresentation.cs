using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using ValleyTD.Match;

/// <summary>One detailed board and five inexpensive terrain/tower silhouettes around a vacant hex.</summary>
public sealed class SixPortalPresentation : MonoBehaviour
{
    private MatchRuntime runtime;
    private MatchBoardView view;
    private SixPortalMap map;
    private Camera cameraView;
    private MapCameraController cameraControl;
    private NeighbourBoardViews neighbours;
    private readonly Dictionary<Renderer,bool> hiddenRenderers=new Dictionary<Renderer,bool>();
    private bool[] riverCells,crossingCells;
    private string watched;
    public int DetailedNeighbours=>neighbours?.VisibleCount??0;
    private Transform root,ringRoot;
    private Vector3 centre;
    private Vector3[] cells;
    private readonly GameObject[] previews=new GameObject[6],bridges=new GameObject[6];
    private readonly Mesh[] meshes=new Mesh[6];
    private readonly Renderer[][] ownGates=new Renderer[6][];
    private readonly int[] players=new int[6],meshPlayers=new int[6],meshRevisions=new int[6];
    private readonly Vector3[] portalPositions=new Vector3[6];
    private readonly Button[] portalButtons=new Button[6],boardButtons=new Button[6],zoomButtons=new Button[3];
    private readonly Text[] portalLabels=new Text[6],boardLabels=new Text[6];
    private Material dormant,incoming,outgoing,ground,raised,tower,water,bridge;
    private int shown=-1,entrance=-2,exit=-2,attacker=-2,target=-2,ownSlot,lastZoom=-1;
    private float nextMeshCheck;
    public Vector3 RingCentre { get; private set; }
    public int PreviewMeshRebuilds { get; private set; }
    public int DisplayedPlayer(int slot)=>players[slot];
    public Vector3 SlotCentre(int slot)=>RingCentre+PortalRingLayout.Offset(slot);

    public void Initialize(MatchRuntime match,MatchBoardView boardView,SixPortalMap source,Camera camera)
    {
        runtime=match;view=boardView;map=source;cameraView=camera;cameraControl=camera.GetComponent<MapCameraController>();
        centre=map.Centre;
        cells=map.GetComponentsInChildren<HexTile>().OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).Select(t=>t.transform.position-centre).ToArray();
        var sortedTiles=map.GetComponentsInChildren<HexTile>().OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
        riverCells=sortedTiles.Select(t=>t.IsRiver).ToArray();crossingCells=sortedTiles.Select(t=>t.TryGetComponent<RiverHex>(out var r)&&r.isCrossing).ToArray();
        root=new GameObject("V2 Ring (one detailed board)").transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject,map.gameObject.scene);
        ringRoot=new GameObject("Six seats around an empty hex").transform;ringRoot.SetParent(root,false);
        dormant=Material(new Color(.25f,.28f,.34f));incoming=Material(new Color(.15f,.65f,1));outgoing=Material(new Color(1,.48f,.08f));
        ground=Material(new Color(.27f,.35f,.29f));raised=Material(new Color(.44f,.51f,.36f));tower=Material(new Color(.77f,.76f,.66f));water=Material(new Color(.08f,.36f,.46f));bridge=Material(new Color(.47f,.30f,.14f));
        for(int slot=0;slot<6;slot++)
        {
            players[slot]=meshPlayers[slot]=-1;meshRevisions[slot]=-1;
            var preview=new GameObject("Board silhouette "+slot,typeof(MeshFilter),typeof(MeshRenderer));preview.transform.SetParent(ringRoot,false);preview.transform.localPosition=PortalRingLayout.Offset(slot);
            meshes[slot]=new Mesh{name="V2 terrain and tower silhouette "+slot};preview.GetComponent<MeshFilter>().sharedMesh=meshes[slot];
            var renderer=preview.GetComponent<MeshRenderer>();renderer.sharedMaterials=new[]{ground,raised,water,bridge};renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            previews[slot]=preview;RebuildPreview(slot,null);
            Quaternion boardRotation=Quaternion.Euler(0,-(slot-5)*60,0);preview.transform.localRotation=boardRotation;
            foreach(bool inlet in new[]{true,false})
            {
                int other=(slot+(inlet?5:1))%6;
                Vector3 direction=Quaternion.Inverse(boardRotation)*(PortalRingLayout.Offset(other)-PortalRingLayout.Offset(slot)).normalized;
                Gate("Preview "+(inlet?"incoming":"outgoing"),preview.transform,direction*12f+Vector3.up*1.08f,Quaternion.LookRotation(direction),inlet?incoming:outgoing);
            }
            Vector3 next=PortalRingLayout.Offset((slot+1)%6),current=PortalRingLayout.Offset(slot),forward=(next-current).normalized;
            bridges[slot]=Block("Ring connection "+slot,ringRoot,(current+next)*.5f+Vector3.up*.94f,new Vector3(1.3f,.15f,4),Quaternion.LookRotation(forward),outgoing);
            Vector3 socket=map.portals[slot].transform.position+Vector3.up*1.08f;
            Vector3 normal=socket-centre;normal.y=0;normal.Normalize();
            var gate=Gate("Portal "+(slot+1),root,socket,Quaternion.LookRotation(normal),dormant);
            if(slot!=3&&slot!=1)gate.SetActive(false);
            ownGates[slot]=gate.GetComponentsInChildren<Renderer>();portalPositions[slot]=socket+Vector3.up*3.1f;
        }
        neighbours=new NeighbourBoardViews(runtime,map.GetComponent<HexMap>(),UnityEngine.Object.FindFirstObjectByType<TowerShop>().ArrowTowerPrefab);
        BuildControls();
        cameraControl.ConfigureThreeLevelZoom(centre,centre-PortalRingLayout.Offset(0));
        Debug.Log("PORTAL_V2_READY sockets=6 detailedBoards=1 silhouettePreviews=5 zoomLevels=3");
    }
    private Material Material(Color color)
    {
        var template=Resources.Load<Material>("GameplayUnlit");
        return template!=null?new Material(template){color=color}:new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=color};
    }
    private GameObject Block(string name,Transform parent,Vector3 position,Vector3 scale,Quaternion rotation,Material material)
    {
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.name=name;block.transform.SetParent(parent,false);
        block.transform.localPosition=position;block.transform.localRotation=rotation;block.transform.localScale=scale;
        Destroy(block.GetComponent<Collider>());block.GetComponent<Renderer>().sharedMaterial=material;return block;
    }
    private GameObject Gate(string name,Transform parent,Vector3 position,Quaternion rotation,Material material)
    {
        var gate=new GameObject(name);gate.transform.SetParent(parent,false);gate.transform.localPosition=position;gate.transform.localRotation=rotation;
        foreach(float side in new[]{-1f,1f})Block("Portal pillar",gate.transform,new Vector3(side*.85f,1.05f,0),new Vector3(.32f,2.1f,.42f),Quaternion.identity,material);
        Block("Portal crown",gate.transform,Vector3.up*2.15f,new Vector3(2.05f,.35f,.42f),Quaternion.identity,material);return gate;
    }
    private void Update()
    {
        var summary=runtime.Summary;if(summary==null||view.ViewedPlayer<0)return;
        int player=view.ViewedPlayer;var state=summary.players[player];
        int nextAttacker=state.incoming,nextTarget=state.target;
        if(nextAttacker<0||summary.players[nextAttacker].eliminated)nextAttacker=-1;
        if(nextTarget<0||summary.players[nextTarget].eliminated)nextTarget=-1;
        int nextEntrance=state.eliminated?-1:state.incomingPortal,nextExit=state.eliminated?-1:state.outgoingPortal;
        if(shown!=player||entrance!=nextEntrance||exit!=nextExit||attacker!=nextAttacker||target!=nextTarget)
        {
            shown=player;entrance=nextEntrance;exit=nextExit;attacker=nextAttacker;target=nextTarget;
            ownSlot=exit>=0?PortalRingLayout.SlotFromOutgoing(exit):0;
            RingCentre=centre-PortalRingLayout.Offset(ownSlot);ringRoot.position=RingCentre;
            for(int i=0;i<6;i++)players[i]=-1;
            players[ownSlot]=shown;int current=shown;
            for(int step=1;step<6;step++)
            {
                current=summary.players[current].target;
                if(current<0||current==shown||summary.players[current].eliminated)break;
                players[(ownSlot+step)%6]=current;
            }
            // Smaller lobbies retain both local connections; unused seats stay generic.
            if(attacker>=0)players[(ownSlot+5)%6]=attacker;
            for(int i=0;i<6;i++)
            {
                previews[i].SetActive(i!=ownSlot);
                Material material=i==entrance?incoming:i==exit?outgoing:dormant;
                foreach(var renderer in ownGates[i])renderer.sharedMaterial=material;
                bool connected=i==entrance&&attacker>=0||i==exit&&target>=0;
                portalButtons[i].interactable=connected;portalButtons[i].GetComponent<Image>().raycastTarget=connected;
                portalButtons[i].GetComponent<Image>().color=connected?new Color(.05f,.13f,.20f,.96f):new Color(.06f,.08f,.1f,.65f);
                portalLabels[i].text=connected?(i==entrance?"IN: ":"OUT: ")+summary.players[i==entrance?attacker:target].name+"  >":i==entrance?"Wave entrance":i==exit?"Exit":"Portal "+(i+1)+" / dormant";
                bool canTravel=i!=ownSlot&&players[i]>=0;
                boardButtons[i].interactable=canTravel;boardButtons[i].GetComponent<Image>().raycastTarget=canTravel;
                boardLabels[i].text=players[i]<0?"Uncharted board":summary.players[players[i]].name+(i==ownSlot?" / detailed":" / preview  >");
            }
            cameraControl.SetRingOverview(centre,RingCentre);nextMeshCheck=0;
            Debug.Log("PORTAL_V2_RING board="+shown+" seat="+ownSlot+" in="+entrance+" out="+exit);
        }
        if(Time.unscaledTime>=nextMeshCheck)
        {
            nextMeshCheck=Time.unscaledTime+.25f;
            for(int i=0;i<6;i++)
            {

                var data=runtime.GetPreview(players[i]);int revision=data?.revision??0;
                if(meshPlayers[i]!=players[i]||meshRevisions[i]!=revision)
                {
                    RebuildPreview(i,data);meshPlayers[i]=players[i];meshRevisions[i]=revision;
                }
            }
        }
    }
    private void BuildControls()
    {
        var canvasObject=new GameObject("Ring controls",typeof(Canvas),typeof(GraphicRaycaster));canvasObject.transform.SetParent(root,false);
        var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=21;
        for(int i=0;i<6;i++)
        {
            int socket=i;
            portalButtons[i]=Button(canvasObject.transform,"Portal "+(i+1),172,out portalLabels[i]);portalButtons[i].onClick.AddListener(()=>TravelPortal(socket));
            boardButtons[i]=Button(canvasObject.transform,"Preview travel "+i,190,out boardLabels[i]);boardButtons[i].onClick.AddListener(()=>Travel(players[socket]));
        }
        for(int i=0;i<3;i++)
        {
            int level=i;Text label;
            zoomButtons[i]=Button(canvasObject.transform,"Zoom "+i,86,out label);label.text=new[]{"Close","Board","Map"}[i];
            var rect=(RectTransform)zoomButtons[i].transform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.anchoredPosition=new Vector2(59+i*90,-66);
            zoomButtons[i].onClick.AddListener(()=>cameraControl.SetZoomLevel(level));
        }
    }
    private Button Button(Transform parent,string name,float width,out Text label)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));obj.transform.SetParent(parent,false);
        var rect=obj.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=Vector2.zero;rect.sizeDelta=new Vector2(width,28);
        obj.GetComponent<Image>().color=new Color(.055f,.09f,.13f,.94f);
        var button=obj.GetComponent<Button>();button.navigation=new Navigation{mode=Navigation.Mode.None};
        var textObject=new GameObject("Label",typeof(RectTransform),typeof(Text));textObject.transform.SetParent(obj.transform,false);
        var textRect=textObject.GetComponent<RectTransform>();textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;textRect.offsetMin=textRect.offsetMax=Vector2.zero;
        label=textObject.GetComponent<Text>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=12;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;return button;
    }
    private void TravelPortal(int socket)
    {
        int player=socket==entrance?attacker:socket==exit?target:-1;
        if(player<0)return;
        if(socket==exit&&shown==runtime.Session.LocalBoard&&runtime.LocalCanSummon)view.ShowOffense();else Travel(player);
    }
    private void Travel(int player){if(player>=0&&player<runtime.Session.PlayerCount)view.ViewPlayer(player);}
    private void LateUpdate()
    {
        if(cameraView==null||runtime.Summary==null||shown<0)return;
        for(int i=0;i<6;i++)
        {
            PlaceLabel(portalButtons[i],portalPositions[i],cameraControl.ZoomLevel<2&&(i==3||i==1));
            PlaceLabel(boardButtons[i],SlotCentre(i)+Vector3.up*4,i!=ownSlot);
        }
        bool overview=cameraControl.ZoomLevel==2;
        for(int slot=0;slot<6;slot++)
        {
            bool detailed=!overview&&(slot==ownSlot||slot==(ownSlot+5)%6&&attacker>=0||slot==(ownSlot+1)%6&&target>=0);
            previews[slot].SetActive(slot!=ownSlot||overview);
            previews[slot].GetComponent<Renderer>().enabled=!detailed;
            foreach(var gate in ownGates[slot])gate.enabled=!overview;
        }
        // Hide only the detailed source renderers in overview. New towers are picked up too.
        if(overview)
        {
            foreach(var renderer in map.GetComponentsInChildren<Renderer>(true))
            {
                if(!hiddenRenderers.ContainsKey(renderer))hiddenRenderers.Add(renderer,renderer.enabled);
                renderer.enabled=false;
            }
        }
        else if(hiddenRenderers.Count>0)
        {
            foreach(var entry in hiddenRenderers)if(entry.Key!=null)entry.Key.enabled=entry.Value;
            hiddenRenderers.Clear();
        }
        int left=(ownSlot+5)%6,right=(ownSlot+1)%6;
        neighbours.Update(!overview,attacker,target,SlotCentre(left),Quaternion.Euler(0,-(left-ownSlot)*60,0),SlotCentre(right),Quaternion.Euler(0,-(right-ownSlot)*60,0),centre,cameraView);
        int[] visible=overview?new[]{shown}:new[]{shown,attacker,target}.Where(p=>p>=0).Distinct().ToArray();
        string subscription=string.Join(",",visible);
        if(watched!=subscription){watched=subscription;runtime.WatchVisibleBoards(shown,visible);}
        if(lastZoom!=cameraControl.ZoomLevel)
        {
            lastZoom=cameraControl.ZoomLevel;
            for(int i=0;i<3;i++)zoomButtons[i].GetComponent<Image>().color=i==lastZoom?new Color(.24f,.40f,.48f,.98f):new Color(.055f,.09f,.13f,.94f);
        }
    }
    private void PlaceLabel(Button button,Vector3 world,bool enabled)
    {
        Vector3 screen=cameraView.WorldToScreenPoint(world);
        bool visible=enabled&&screen.z>0&&screen.x>0&&screen.x<Screen.width&&screen.y>0&&screen.y<Screen.height;
        button.gameObject.SetActive(visible);
        if(visible)((RectTransform)button.transform).anchoredPosition=new Vector2(screen.x,screen.y);
    }
    private void RebuildPreview(int slot,BoardPreview data)
    {
        var vertices=new List<Vector3>(cells.Length*42);var triangles=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
        for(int i=0;i<cells.Length;i++)
        {
            float height=data!=null&&data.heights.Length==cells.Length?data.heights[i]:1;
            float top=height>1.01f?1+Mathf.Min(height-1,5)*.65f:1;
            int material=height>1.01f?1:0;
            if(riverCells[i]){top=crossingCells[i]?1:.5f;material=crossingCells[i]?3:2;}
            Prism(vertices,triangles[material],cells[i],.94f,0,top,6);
        }
        var mesh=meshes[slot];mesh.Clear();mesh.SetVertices(vertices);mesh.subMeshCount=4;
        for(int i=0;i<4;i++)mesh.SetTriangles(triangles[i],i);
        mesh.RecalculateNormals();mesh.RecalculateBounds();PreviewMeshRebuilds++;
    }
    private static void Prism(List<Vector3> vertices,List<int> triangles,Vector3 centre,float radius,float bottom,float top,int sides)
    {
        int start=vertices.Count;vertices.Add(centre+Vector3.up*top);
        for(int side=0;side<sides;side++)vertices.Add(centre+new Vector3(Mathf.Cos(side*Mathf.PI*2/sides)*radius,top,Mathf.Sin(side*Mathf.PI*2/sides)*radius));
        for(int side=0;side<sides;side++){triangles.Add(start);triangles.Add(start+1+(side+1)%sides);triangles.Add(start+1+side);}
        for(int side=0;side<sides;side++)
        {
            Vector3 a=vertices[start+1+side],b=vertices[start+1+(side+1)%sides];int wall=vertices.Count;
            vertices.Add(new Vector3(a.x,centre.y+bottom,a.z));vertices.Add(a);vertices.Add(b);vertices.Add(new Vector3(b.x,centre.y+bottom,b.z));
            triangles.Add(wall);triangles.Add(wall+1);triangles.Add(wall+2);triangles.Add(wall);triangles.Add(wall+2);triangles.Add(wall+3);
        }
    }
    private void OnDestroy()
    {
        neighbours?.Dispose();
        if(root!=null)Destroy(root.gameObject);
        foreach(var material in new[]{dormant,incoming,outgoing,ground,raised,tower,water,bridge})if(material!=null)Destroy(material);
        foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);
    }
}
