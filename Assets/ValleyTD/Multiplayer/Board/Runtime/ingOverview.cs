using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Six lightweight island meshes built from board previews, without gameplay objects.</summary>
public sealed class V2RingOverview : MonoBehaviour
{
    private sealed class Cell
    {
        public Vector2Int coordinate;
        public Vector3 position;
        public int slot,source;
    }
    public const float InnerRadius=13f,OuterRadius=36f;
    public int TerritoryCount=>6;
    private float Sector=>360f/TerritoryCount;
    private float CentreAngle(int slot)=>270-(TerritoryCount-1-slot)*Sector;
    private MatchRuntime runtime;
    private Camera cameraView;
    private RingOverviewCameraPose cameraPose;
    private Vector4 lastCameraPose;
    private Action<int> open;
    private bool[] rivers,crossings;
    private float previewScale=1f;
    private bool presentationActive=true;
    public void SetPresentationActive(bool value)
    {
        presentationActive=value;
        foreach(var renderer in GetComponentsInChildren<MeshRenderer>(true))renderer.enabled=value&&renderer!=wallMeshRenderer;
        foreach(var canvas in GetComponentsInChildren<Canvas>(true))canvas.enabled=value;
    }
    private readonly List<Cell> cells=new List<Cell>();
    private readonly List<Cell> wallCells=new List<Cell>();
    private Mesh wallMesh;
    private Dictionary<Vector2Int,Cell> cellLookup;
    public int WallHexCount=>wallCells.Count;
    public bool WallReservationsVisible=>wallMesh!=null&&wallMeshRenderer!=null&&wallMeshRenderer.enabled;
    private MeshRenderer wallMeshRenderer;
    private readonly List<Cell>[] territories=Enumerable.Range(0,6).Select(_=>new List<Cell>()).ToArray();
    private readonly Mesh[] meshes=new Mesh[6];
    private readonly int[] players=new int[6],shownPlayers=new int[6],revisions=new int[6];
    private readonly Vector3[] labelPositions=new Vector3[6];
    private readonly Button[] buttons=new Button[6];
    private readonly Text[] labels=new Text[6];
    private readonly Material[] land=new Material[6];
    private readonly List<Material> materials=new List<Material>();
    private readonly Color[] colours={new Color(.40f,.53f,.36f),new Color(.27f,.49f,.45f),new Color(.33f,.45f,.57f),new Color(.48f,.41f,.54f),new Color(.56f,.48f,.30f),new Color(.42f,.57f,.30f)};
    private Button viewButton;
    private Text viewLabel;
    private float nextRefresh,lastAspect;
    private float overviewSize,overviewZoom=1f,targetOverviewZoom=1f;
    public void InspectPlayer(int player){SelectedPlayer=player;overviewZoom=targetOverviewZoom=1f;}
    public int SelectedPlayer { get; private set; }
    public float ScrollEnabledAfter { get; set; }
    public bool IsTopDown { get; private set; }
    public int TotalHexCount=>cells.Count;
    public int TerritoryHexCount(int slot)=>territories[slot].Count;
    public int SlotForPlayer(int player)=>Array.IndexOf(players,player);
    public static int TerritoryAt(Vector3 position,int territoryCount=6)
    {
        float radius=new Vector2(position.x,position.z).magnitude;
        if(radius<InnerRadius||radius>OuterRadius)return -1;
        float sector=360f/territoryCount;float start=270-(territoryCount-1)*sector-sector*.5f;
        float angle=Mathf.Repeat(Mathf.Atan2(position.z,position.x)*Mathf.Rad2Deg-start,360);
        return Mathf.FloorToInt(angle/sector)%territoryCount;
    }
    public static Vector2Int CoordinateAt(Vector3 point)
    {
        float q=point.x/1.5f,r=point.z/Mathf.Sqrt(3)-q*.5f,y=-q-r;
        int x=Mathf.RoundToInt(q),z=Mathf.RoundToInt(r),cubeY=Mathf.RoundToInt(y);
        float dx=Mathf.Abs(x-q),dy=Mathf.Abs(cubeY-y),dz=Mathf.Abs(z-r);
        if(dx>dy&&dx>dz)x=-cubeY-z;else if(dz>dy)z=-x-cubeY;
        return new Vector2Int(x,z);
    }
    public int OwnerAt(Vector3 point)
    {
        float nearest=previewScale*previewScale;int owner=-1;
        foreach(var cell in cells)
        {
            float dx=point.x-cell.position.x,dz=point.z-cell.position.z,distance=dx*dx+dz*dz;
            if(distance<nearest){nearest=distance;owner=cell.slot;}
        }
        return owner;
    }
    private static Vector3 Direction(float degrees)=>new Vector3(Mathf.Cos(degrees*Mathf.Deg2Rad),0,Mathf.Sin(degrees*Mathf.Deg2Rad));
    public void Initialize(MatchRuntime value,HexMap map,Camera camera,Action<int> callback)
    {
        runtime=value;cameraView=camera;cameraPose=camera.GetComponent<RingOverviewCameraPose>();if(cameraPose==null)cameraPose=camera.gameObject.AddComponent<RingOverviewCameraPose>();open=callback;SelectedPlayer=value.Session.LocalBoard;
        PrepareMap(map);
        var water=Material(new Color(.07f,.35f,.45f));var wood=Material(new Color(.46f,.28f,.12f));
        var incoming=Material(new Color(.15f,.65f,1));var outgoing=Material(new Color(1,.48f,.08f));
        var canvas=new GameObject("Overview labels",typeof(Canvas),typeof(GraphicRaycaster));canvas.transform.SetParent(transform,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=20;
        for(int slot=0;slot<TerritoryCount;slot++)
        {
            int seat=slot;players[slot]=shownPlayers[slot]=-1;revisions[slot]=-1;
            CreateTerritoryMesh(slot,water,wood);
            labelPositions[slot]=Direction(CentreAngle(slot))*24+Vector3.up*3;
            buttons[slot]=Button(canvas.transform,"Visit board "+slot,new Vector2(170,32),out labels[slot]);buttons[slot].onClick.AddListener(()=>{if(players[seat]>=0)open(players[seat]);});
            Build(slot,null);
        }
        BuildWalls();
        viewButton=Button(canvas.transform,"Overview angle",new Vector2(180,32),out viewLabel);
        var rect=(RectTransform)viewButton.transform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(16,-98);viewButton.onClick.AddListener(ToggleView);
        SetTopDown(false);
        Debug.Log("V2_SHARED_GRID_READY hexes="+TotalHexCount+" territories="+TerritoryCount+" inner="+InnerRadius+" outer="+OuterRadius+" tilesPerTerritory="+TerritoryHexCount(0)+" reservedWallHexes="+WallHexCount+" detailedBoardsUnchanged=true");
    }
    private float[] PrepareMap(HexMap map)
    {
        var tiles=map.GetComponentsInChildren<HexTile>(true).OrderBy(t=>t.GridPosition.x).ThenBy(t=>t.GridPosition.y).ToArray();
        if(tiles.Length==0)throw new InvalidOperationException("The overview source map contains no hex tiles.");
        Vector3[] source=tiles.Select(t=>map.transform.InverseTransformPoint(t.transform.position)).ToArray();
        rivers=tiles.Select(t=>t.IsRiver).ToArray();crossings=tiles.Select(t=>t.TryGetComponent<RiverHex>(out var r)&&r.isCrossing).ToArray();
        float minX=source.Min(p=>p.x),maxX=source.Max(p=>p.x),minZ=source.Min(p=>p.z),maxZ=source.Max(p=>p.z);
        var sourceUV=source.Select(p=>new Vector2(Mathf.InverseLerp(minX,maxX,p.x),Mathf.InverseLerp(minZ,maxZ,p.z))).ToArray();
        cells.Clear();wallCells.Clear();cellLookup=null;
        Vector3 centre=new Vector3((minX+maxX)*.5f,0,(minZ+maxZ)*.5f);
        float radius=source.Max(p=>new Vector2(p.x-centre.x,p.z-centre.z).magnitude)+1f;
        previewScale=10f/Mathf.Max(1f,radius);
        for(int slot=0;slot<TerritoryCount;slot++)
        {
            territories[slot].Clear();var rotation=Quaternion.Euler(0,-slot*60,0);
            for(int index=0;index<source.Length;index++)
            {
                var cell=new Cell{source=index,slot=slot,position=Direction(CentreAngle(slot))*24+rotation*(source[index]-centre)*previewScale};
                cells.Add(cell);territories[slot].Add(cell);
            }
        }
        return tiles.Select(t=>t.SurfaceHeight).ToArray();
    }
    private void CreateTerritoryMesh(int slot,Material water,Material wood)
    {
        land[slot]=Material(colours[slot]);var raised=Material(Color.Lerp(colours[slot],new Color(.85f,.86f,.65f),.4f));var side=Material(colours[slot]*.62f);
        var territory=new GameObject("Shared grid territory "+slot,typeof(MeshFilter),typeof(MeshRenderer));territory.transform.SetParent(transform,false);
        meshes[slot]=new Mesh{name="Overview terrain "+slot};territory.GetComponent<MeshFilter>().sharedMesh=meshes[slot];
        var renderer=territory.GetComponent<MeshRenderer>();renderer.sharedMaterials=new[]{land[slot],raised,water,wood,side,Material(new Color(.74f,.53f,.30f)),Material(new Color(.82f,.78f,.65f))};renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
#if UNITY_EDITOR
    public void RenderEditorPreview(HexMap map,Camera camera)
    {
        if(Application.isPlaying)throw new InvalidOperationException("The overview preview can only be rendered in Edit Mode.");
        if(map==null)throw new ArgumentNullException(nameof(map));
        if(camera==null)throw new ArgumentNullException(nameof(camera));
        ClearEditorPreview();
        cameraView=camera;cameraPose=camera.GetComponent<RingOverviewCameraPose>();
        if(cameraPose==null)throw new InvalidOperationException("The overview camera needs a RingOverviewCameraPose component.");
        float[] heights=PrepareMap(map);
        var water=Material(new Color(.07f,.35f,.45f));var wood=Material(new Color(.46f,.28f,.12f));
        for(int slot=0;slot<TerritoryCount;slot++)
        {
            CreateTerritoryMesh(slot,water,wood);
            Build(slot,new BoardPreview{heights=heights});
        }
        BuildWalls();
        cameraPose.Apply(camera,false,OuterRadius);
        Debug.Log("V2_RING_OVERVIEW_EDIT_PREVIEW_READY territories="+TerritoryCount+" sourceHexes="+heights.Length);
    }
    private void ClearEditorPreview()
    {
        for(int i=transform.childCount-1;i>=0;i--)DestroyImmediate(transform.GetChild(i).gameObject);
        if(wallMesh!=null)DestroyImmediate(wallMesh);
        foreach(var mesh in meshes)if(mesh!=null)DestroyImmediate(mesh);
        foreach(var material in materials)if(material!=null)DestroyImmediate(material);
        materials.Clear();cells.Clear();wallCells.Clear();cellLookup=null;wallMesh=null;wallMeshRenderer=null;
        for(int slot=0;slot<TerritoryCount;slot++)
        {
            territories[slot].Clear();meshes[slot]=null;land[slot]=null;
        }
    }
#endif
    public static Vector2Int RotateHex(Vector2Int coordinate,int steps)
    {
        steps=(steps%6+6)%6;
        for(int i=0;i<steps;i++)coordinate=new Vector2Int(-coordinate.y,coordinate.x+coordinate.y);
        return coordinate;
    }
    private static Vector3 AxialPosition(Vector2Int c)=>new Vector3(c.x*1.5f,0,(c.y+c.x*.5f)*Mathf.Sqrt(3));
    private void BuildSymmetricSix()
    {
        var coordinates=new HashSet<Vector2Int>();
        for(int q=-28;q<=28;q++)for(int r=-32;r<=32;r++)
        {
            int radiusSquared=3*(q*q+q*r+r*r);
            if(radiusSquared>=InnerRadius*InnerRadius&&radiusSquared<=OuterRadius*OuterRadius)coordinates.Add(new Vector2Int(q,r));
        }
        // A canonical 60-degree wedge. Integer half-planes leave two grey cells
        // along the shortest hex path to the next territory (graph distance >=3).
        var template=coordinates.Where(c=>c.x+2*c.y<=-3&&2*c.x+c.y>=3).OrderBy(c=>c.x).ThenBy(c=>c.y).ToArray();
        var ownership=new Dictionary<Vector2Int,int>();
        for(int slot=0;slot<6;slot++)foreach(var coordinate in template)
        {
            var rotated=RotateHex(coordinate,slot);ownership.Add(rotated,slot);
            var cell=new Cell{coordinate=rotated,position=AxialPosition(rotated),slot=slot};cells.Add(cell);territories[slot].Add(cell);
        }
        foreach(var coordinate in coordinates.Where(c=>!ownership.ContainsKey(c)).OrderBy(c=>c.x).ThenBy(c=>c.y))
        {
            var cell=new Cell{coordinate=coordinate,position=AxialPosition(coordinate),slot=-1};cells.Add(cell);wallCells.Add(cell);
        }
    }
    private void ProjectSources(Vector2[] sourceUV)
    {
        foreach(var cell in cells)
        {
            if(cell.slot<0||(TerritoryCount==6&&cell.slot!=0))continue;
            float angle=Mathf.Atan2(cell.position.z,cell.position.x)*Mathf.Rad2Deg;
            Vector2 uv=new Vector2(Mathf.DeltaAngle(CentreAngle(cell.slot),angle)/Sector+.5f,1-Mathf.InverseLerp(InnerRadius,OuterRadius,cell.position.magnitude));
            float distance=float.MaxValue;
            for(int i=0;i<sourceUV.Length;i++){float next=(uv-sourceUV[i]).sqrMagnitude;if(next<distance){distance=next;cell.source=i;}}
        }
        if(TerritoryCount==6)
        {
            var template=territories[0].ToDictionary(c=>c.coordinate,c=>c.source);
            for(int slot=1;slot<6;slot++)foreach(var cell in territories[slot])cell.source=template[RotateHex(cell.coordinate,-slot)];
        }
    }
    private void BuildWalls()
    {
        var vertices=new List<Vector3>();var top=new List<int>();var side=new List<int>();
        foreach(var cell in wallCells)AddHex(vertices,top,side,cell.position,1);
        wallMesh=new Mesh{name="Reserved wall strip"};wallMesh.SetVertices(vertices);wallMesh.subMeshCount=2;wallMesh.SetTriangles(top,0);wallMesh.SetTriangles(side,1);wallMesh.RecalculateNormals();wallMesh.RecalculateBounds();
        var obj=new GameObject("Two-hex grey wall reservation",typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(transform,false);obj.GetComponent<MeshFilter>().sharedMesh=wallMesh;obj.GetComponent<MeshRenderer>().sharedMaterials=new[]{Material(new Color(.42f,.44f,.46f)),Material(new Color(.24f,.26f,.28f))};obj.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;wallMeshRenderer=obj.GetComponent<MeshRenderer>();wallMeshRenderer.enabled=false;
    }
    private static void AddHex(List<Vector3> vertices,List<int> top,List<int> sides,Vector3 position,float height,float radius=.94f)
    {
        int start=vertices.Count;vertices.Add(position+Vector3.up*height);
        for(int side=0;side<6;side++)vertices.Add(position+new Vector3(Mathf.Cos(side*Mathf.PI/3)*radius,height,Mathf.Sin(side*Mathf.PI/3)*radius));
        for(int side=0;side<6;side++)
        {
            top.Add(start);top.Add(start+1+(side+1)%6);top.Add(start+1+side);
            Vector3 a=vertices[start+1+side],b=vertices[start+1+(side+1)%6];int wall=vertices.Count;
            vertices.Add(new Vector3(a.x,0,a.z));vertices.Add(a);vertices.Add(b);vertices.Add(new Vector3(b.x,0,b.z));sides.AddRange(new[]{wall,wall+1,wall+2,wall,wall+2,wall+3});
        }
    }
    private Material Material(Color colour)
    {
        var material=new Material(Resources.Load<Material>("GameplayUnlit")){color=colour};materials.Add(material);return material;
    }
    private Button Button(Transform parent,string name,Vector2 size,out Text label)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));obj.transform.SetParent(parent,false);
        var rect=obj.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=Vector2.zero;rect.sizeDelta=size;obj.GetComponent<Image>().color=new Color(.04f,.08f,.12f,.95f);
        var text=new GameObject("Label",typeof(RectTransform),typeof(Text));text.transform.SetParent(obj.transform,false);var tr=text.GetComponent<RectTransform>();tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=tr.offsetMax=Vector2.zero;
        label=text.GetComponent<Text>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.alignment=TextAnchor.MiddleCenter;label.fontSize=14;label.raycastTarget=false;
        var button=obj.GetComponent<Button>();button.navigation=new Navigation{mode=Navigation.Mode.None};return button;
    }
    public void ToggleView()=>SetTopDown(!IsTopDown);
    public void SetTopDown(bool value)
    {
        IsTopDown=value;lastAspect=cameraView.aspect;lastCameraPose=cameraPose.Signature;cameraPose.Apply(cameraView,value,OuterRadius);
        overviewSize=cameraView.orthographicSize;
        if(viewLabel!=null)viewLabel.text=value?"Tilted view":"Top-down view";
    }
    private void Update()
    {
        if(!Application.isPlaying||runtime==null||cameraView==null||cameraPose==null)return;
        if(runtime.Summary==null||runtime.Session.LocalBoard<0||runtime.Session.LocalBoard>=runtime.Summary.players.Length)return;
        if(Mathf.Abs(lastAspect-cameraView.aspect)>.01f||lastCameraPose!=cameraPose.Signature)SetTopDown(IsTopDown);
        overviewZoom=Mathf.Lerp(overviewZoom,targetOverviewZoom,1f-Mathf.Exp(-10f*Time.unscaledDeltaTime));
        cameraView.orthographicSize=overviewSize*overviewZoom;
        if(Time.unscaledTime>=nextRefresh)
        {
            nextRefresh=Time.unscaledTime+.25f;
            for(int i=0;i<TerritoryCount;i++)players[i]=-1;
            int current=runtime.Session.LocalBoard;players[TerritoryCount-1]=current;
            for(int step=1;step<TerritoryCount;step++){current=runtime.Summary.players[current].target;if(current<0||current==runtime.Session.LocalBoard)break;players[(TerritoryCount-1+step)%TerritoryCount]=current;}
            for(int i=0;i<TerritoryCount;i++)
            {
                var data=runtime.GetPreview(players[i]);int revision=data?.revision??0;
                if(players[i]!=shownPlayers[i]||revision!=revisions[i]){Build(i,data);shownPlayers[i]=players[i];revisions[i]=revision;}
                labels[i].text=players[i]>=0?runtime.Summary.players[players[i]].name+"  >":"Empty seat";buttons[i].interactable=players[i]>=0;
                land[i].color=players[i]>=0?colours[i]:Color.Lerp(colours[i],new Color(.3f,.34f,.31f),.65f);
            }
        }
        // Labels stay facing the screen in either camera angle, including headless checks.
        for(int i=0;i<TerritoryCount;i++)
        {
            Vector3 p=cameraView.WorldToScreenPoint(labelPositions[i]);buttons[i].gameObject.SetActive(p.z>0);((RectTransform)buttons[i].transform).anchoredPosition=new Vector2(p.x,p.y);
            buttons[i].GetComponent<Image>().color=players[i]==SelectedPlayer?new Color(.24f,.38f,.25f,.98f):new Color(.04f,.08f,.12f,.95f);
        }
        if(!presentationActive)return;
        Vector2 pointer;float scroll;
#if ENABLE_INPUT_SYSTEM
        if(Mouse.current==null)return;pointer=Mouse.current.position.ReadValue();scroll=Mouse.current.scroll.ReadValue().y;
#else
        pointer=Input.mousePosition;scroll=Input.mouseScrollDelta.y;
#endif
        var ray=cameraView.ScreenPointToRay(pointer);var ground=new Plane(Vector3.up,Vector3.up);
        int hovered=-1;
        if(ground.Raycast(ray,out float distance))
        {
            hovered=OwnerAt(ray.GetPoint(distance));if(hovered>=0&&players[hovered]>=0)SelectedPlayer=players[hovered];
        }
        bool overUI=EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject();
        if(Application.isFocused&&!overUI&&Time.unscaledTime>=ScrollEnabledAfter&&scroll!=0)
        {
            if(scroll>0&&targetOverviewZoom<=1.001f)
                open(SelectedPlayer>=0&&SelectedPlayer<runtime.Session.PlayerCount?SelectedPlayer:runtime.Session.LocalBoard);
            else targetOverviewZoom=Mathf.Clamp(targetOverviewZoom+(scroll>0?-.15f:.15f),1f,1.6f);
            ScrollEnabledAfter=Time.unscaledTime+.18f;
        }
    }
    private static void Block(Transform parent,Vector3 position,Vector3 size,Material material)
    {
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.transform.SetParent(parent,false);block.transform.localPosition=position;block.transform.localScale=size;block.GetComponent<Renderer>().sharedMaterial=material;Destroy(block.GetComponent<Collider>());
    }
    private void Gate(Vector3 position,Vector3 normal,Material material,string name)
    {
        var gate=new GameObject(name).transform;gate.SetParent(transform,false);gate.localPosition=position+Vector3.up;gate.localRotation=Quaternion.LookRotation(normal);
        foreach(float side in new[]{-.55f,.55f})Block(gate,new Vector3(side,.75f,0),new Vector3(.22f,1.5f,.3f),material);
        Block(gate,Vector3.up*1.5f,new Vector3(1.4f,.25f,.3f),material);
    }
    private void Build(int slot,BoardPreview data)
    {
        var vertices=new List<Vector3>();var triangles=Enumerable.Range(0,7).Select(_=>new List<int>()).ToArray();
        foreach(var cell in territories[slot])
        {
            int source=cell.source;float height=data!=null&&source<data.heights.Length?data.heights[source]:1;int kind=height>1.01f?1:0;
            if(rivers[source]){height=crossings[source]?1:.5f;kind=crossings[source]?3:2;}
            height=Mathf.Min(height,4)*previewScale;AddHex(vertices,triangles[kind],triangles[4],cell.position,height,.94f*previewScale);
            if(data?.towers!=null&&source<data.towers.Length&&data.towers[source])
                AddHex(vertices,triangles[6],triangles[6],cell.position,height+1.6f*previewScale,.28f*previewScale);
        }
        if(data?.route!=null)
        for(int i=1;i<data.route.Length;i++)
        {
            int from=data.route[i-1],to=data.route[i];
            if(from<0||to<0||from>=territories[slot].Count||to>=territories[slot].Count||rivers[from]||rivers[to])continue;
            Vector3 a=territories[slot][from].position+Vector3.up*(Mathf.Min(data.heights[from],4)*previewScale+.015f);
            Vector3 b=territories[slot][to].position+Vector3.up*(Mathf.Min(data.heights[to],4)*previewScale+.015f);
            Vector3 side=Vector3.Cross(Vector3.up,b-a).normalized*(.4f*previewScale);int start=vertices.Count;
            vertices.Add(a-side);vertices.Add(a+side);vertices.Add(b+side);vertices.Add(b-side);
            triangles[5].AddRange(new[]{start,start+2,start+1,start,start+3,start+2});
        }
        var mesh=meshes[slot];mesh.Clear();mesh.indexFormat=vertices.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;mesh.SetVertices(vertices);mesh.subMeshCount=7;for(int i=0;i<7;i++)mesh.SetTriangles(triangles[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();
    }
    private void OnDestroy()
    {
        if(Application.isPlaying)
        {
            if(wallMesh!=null)Destroy(wallMesh);
            foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);
            foreach(var material in materials)Destroy(material);
        }
        else
        {
            if(wallMesh!=null)DestroyImmediate(wallMesh);
            foreach(var mesh in meshes)if(mesh!=null)DestroyImmediate(mesh);
            foreach(var material in materials)if(material!=null)DestroyImmediate(material);
        }
    }
}
