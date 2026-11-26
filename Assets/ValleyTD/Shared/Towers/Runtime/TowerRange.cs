using UnityEngine;
using ValleyTD.Match;

/// <summary>Tower-owned range presentation. Board visuals supply authoritative, buffed ranges.</summary>
[DisallowMultipleComponent]
public sealed class TowerRange : MonoBehaviour
{
    public int Maximum { get; private set; }
    public int Minimum { get; private set; }
    TowerRangeIndicator indicator;
    bool selected;
    public static TowerRange Ensure(ModularTower tower)
    {
        if(!tower.TryGetComponent<TowerRange>(out var value))
        {
            Read(tower,out int maximum,out int minimum);
            value=tower.gameObject.AddComponent<TowerRange>();
            value.Configure(maximum,minimum);
        }
        value.enabled=true;
        return value;
    }
    public static void Read(ModularTower tower,out int maximum,out int minimum)
    {
        maximum=minimum=0;
        if(tower==null)return;
        if(tower.TryGetComponent<TowerRange>(out var value)){maximum=value.Maximum;minimum=value.Minimum;return;}
        var definition=tower.Stats;
        if(definition!=null)
        {
            maximum=definition.attack==TowerAttack.Support?0:definition.range;
            minimum=Mathf.Clamp(definition.minimumRange,0,maximum);return;
        }
        // Unlinked standalone prefabs retain their local weapon settings.
        if(tower.TryGetComponent<ArrowTower>(out var arrow)){maximum=arrow.MaximumRange;minimum=arrow.MinimumRange;return;}
        if(tower.TryGetComponent<RunekeeperLaserTower>(out var laser)){maximum=laser.MaximumRange;minimum=laser.MinimumRange;return;}
        if(tower.TryGetComponent<SunspireBeaconTower>(out var beacon)){maximum=beacon.MaximumRange;minimum=beacon.MinimumRange;return;}
    }
    public static void ReadPlacement(ModularTower prefab,TowerProgressionSettings settings,BoardSimulation board,BoardSnapshot snapshot,int cell,out int maximum,out int minimum)
    {
        Read(prefab,out maximum,out minimum);
        if(board==null&&snapshot==null)return;
        var kind=TowerIdentity.Read(prefab);
        var form=settings.Find(kind);
        if(form?.attack==TowerAttack.Support){maximum=minimum=0;return;}
        maximum=form?.range??TowerStats.Range(kind);minimum=form?.minimumRange??0;
        bool reach=cell>=0&&(board!=null?board.EmpoweredHexes[cell]==HexEmpowerment.Reach:snapshot.empoweredHexes!=null&&cell<snapshot.empoweredHexes.Length&&snapshot.empoweredHexes[cell]==(int)HexEmpowerment.Reach);
        if(reach)maximum=HexRange.Empowered(maximum,(board?.MazeRules??snapshot.mazeSettings)?.reachBonus??0);
    }
    public static bool Contains(Transform tower,Vector3 target,int maximum,int minimum=0)
    {
        var tile=tower.GetComponentInParent<HexTile>();
        Vector3 offset=tile!=null?tile.transform.InverseTransformPoint(target):target-tower.position;
        return HexRange.Contains(Vector3.zero,offset,maximum,minimum);
    }
    public void Configure(int maximum,int minimum)
    {Maximum=Mathf.Max(0,maximum);Minimum=Mathf.Clamp(minimum,0,Maximum);}
    public void Show(bool visible){selected=visible;if(!visible)indicator?.Hide();}
    void LateUpdate()
    {
        if(!selected||Maximum<=0){indicator?.Hide();return;}
        if(indicator==null)indicator=new TowerRangeIndicator(transform);
        indicator.Show(GetComponentInParent<HexTile>(),Maximum,Minimum);
    }
    void OnDisable(){selected=false;indicator?.Hide();}
    void OnDestroy()=>indicator?.Dispose();
}

/// <summary>Hex-shaped overlays follow the existing tiles and their individual heights.</summary>
public sealed class TowerRangeIndicator
{
    readonly GameObject root;
    readonly System.Collections.Generic.List<GameObject> overlays=new System.Collections.Generic.List<GameObject>();
    readonly Mesh mesh;
    readonly Material gold,red,goldEdge,redEdge;
    Transform boardRoot;
    HexTile[] tiles;
    public TowerRangeIndicator(Transform parent)
    {
        root=new GameObject("Firing hex coverage");root.transform.SetParent(parent,false);
        mesh=new Mesh{name="Firing range hex"};
        var vertices=new Vector3[7];var triangles=new int[18];
        for(int i=0;i<6;i++)
        {
            float angle=i*Mathf.PI/3;
            vertices[i+1]=new Vector3(Mathf.Cos(angle)*.91f,0,Mathf.Sin(angle)*.91f);
            triangles[i*3]=0;triangles[i*3+1]=(i+1)%6+1;triangles[i*3+2]=i+1;
        }
        mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();
        var fill=Resources.Load<Material>("PlacementBuild");var edge=Resources.Load<Material>("GameplayUnlit");
        if(fill==null||edge==null){Debug.LogWarning("PlacementBuild and GameplayUnlit materials are required for firing coverage.");return;}
        gold=Fill(fill,new Color(1,.72f,.15f,.24f));red=Fill(fill,new Color(1,.12f,.1f,.3f));
        goldEdge=new Material(edge){color=new Color(1,.77f,.2f,1)};
        redEdge=new Material(edge){color=new Color(1,.16f,.12f,1)};
        Hide();
    }
    static Material Fill(Material template,Color color)
    {
        var material=new Material(template);material.SetColor("_BaseColor",color);material.SetFloat("_Cull",0);material.renderQueue=3010;return material;
    }
    public void Hide(){if(root!=null)root.SetActive(false);}
    public void Show(HexTile source,int maximum,int minimum)
    {
        if(source==null||maximum<=0||gold==null){Hide();return;}
        var map=source.GetComponentInParent<HexMap>();
        Transform owner=map!=null?map.transform:source.transform.parent;
        if(owner==null){Hide();return;}
        if(boardRoot!=owner||tiles==null){boardRoot=owner;tiles=owner.GetComponentsInChildren<HexTile>();}
        root.SetActive(true);int used=0;
        foreach(var tile in tiles)
        {
            if(tile==null||!tile.gameObject.activeInHierarchy)continue;
            int distance=HexRange.Distance(source.GridPosition,tile.GridPosition);
            if(distance>maximum||(distance==0&&minimum==0))continue;
            bool blocked=minimum>0&&distance<=minimum;
            GameObject hex;
            if(used<overlays.Count)hex=overlays[used];
            else
            {
                hex=new GameObject("Firing hex",typeof(MeshFilter),typeof(MeshRenderer));hex.transform.SetParent(root.transform,false);
                hex.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=hex.GetComponent<MeshRenderer>();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
                var line=hex.AddComponent<LineRenderer>();line.useWorldSpace=false;line.loop=true;line.positionCount=6;line.startWidth=line.endWidth=.035f;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
                for(int i=0;i<6;i++){float a=i*Mathf.PI/3;line.SetPosition(i,new Vector3(Mathf.Cos(a)*.93f,.009f,Mathf.Sin(a)*.93f));}
                overlays.Add(hex);
            }
            hex.GetComponent<MeshRenderer>().sharedMaterial=blocked?red:gold;
            hex.GetComponent<LineRenderer>().sharedMaterial=blocked?redEdge:goldEdge;
            hex.transform.position=tile.transform.TransformPoint(Vector3.up*(tile.SurfaceHeight+.055f));
            hex.transform.rotation=tile.transform.rotation;
            Vector3 scale=root.transform.lossyScale;
            hex.transform.localScale=Vector3.Scale(tile.transform.lossyScale,new Vector3(1/scale.x,1/scale.y,1/scale.z));
            hex.SetActive(true);used++;
        }
        for(int i=used;i<overlays.Count;i++)overlays[i].SetActive(false);
    }
    public void Dispose()
    {
        if(root!=null)Object.Destroy(root);if(mesh!=null)Object.Destroy(mesh);
        if(gold!=null)Object.Destroy(gold);if(red!=null)Object.Destroy(red);
        if(goldEdge!=null)Object.Destroy(goldEdge);if(redEdge!=null)Object.Destroy(redEdge);
    }
}
