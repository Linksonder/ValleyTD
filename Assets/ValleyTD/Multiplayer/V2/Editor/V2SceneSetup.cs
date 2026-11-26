using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;

public static class V2SceneSetup
{
    public const string Detail="Assets/ValleyTD/Multiplayer/V2/Scenes/TowerDefenseV2.unity";
    public const string Overview="Assets/ValleyTD/Multiplayer/V2/Scenes/TowerDefenseV2Overview.unity";
    private static readonly Vector2Int[] Directions={new Vector2Int(1,0),new Vector2Int(1,-1),new Vector2Int(0,-1),new Vector2Int(-1,0),new Vector2Int(-1,1),new Vector2Int(0,1)};
    private static Vector3 Position(Vector2Int p)=>new Vector3(p.x*1.5f,0,(p.y+p.x*.5f)*Mathf.Sqrt(3));
    private static List<Vector2Int> Path(Vector2Int start,Vector2Int goal,HashSet<Vector2Int> cells,HashSet<Vector2Int> blocked=null)
    {
        var queue=new Queue<Vector2Int>();var parents=new Dictionary<Vector2Int,Vector2Int>{{start,start}};queue.Enqueue(start);
        while(queue.Count>0)
        {
            var p=queue.Dequeue();if(p==goal){var path=new List<Vector2Int>{p};while(p!=start){p=parents[p];path.Add(p);}path.Reverse();return path;}
            foreach(var n in Directions.Select(d=>p+d).OrderBy(n=>(Position(n)-Position(goal)).sqrMagnitude))
                if(cells.Contains(n)&&(blocked==null||!blocked.Contains(n))&&!parents.ContainsKey(n)){parents.Add(n,p);queue.Enqueue(n);}
        }
        return null;
    }
    private static void Block(Transform parent,string name,Vector3 position,Vector3 size,Material material)
    {
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.name=name;block.transform.SetParent(parent,false);block.transform.localPosition=position;block.transform.localScale=size;block.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(block.GetComponent<Collider>());
    }
    private static Material PortalMaterial(string name,Color color)
    {
        string path="Assets/ValleyTD/Multiplayer/V2/Scenes/V2"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=color};AssetDatabase.CreateAsset(material,path);}return material;
    }
    private static void Portal(Transform map,Vector3 position,Vector3 normal,Material material,string name)
    {
        var gate=new GameObject(name+" portal").transform;gate.SetParent(map,false);gate.localPosition=position+Vector3.up;gate.localRotation=Quaternion.LookRotation(normal);
        foreach(float side in new[]{-.7f,.7f})Block(gate,"Portal pillar",new Vector3(side,1,0),new Vector3(.3f,2,.4f),material);
        Block(gate,"Portal crown",Vector3.up*2,new Vector3(1.8f,.3f,.4f),material);
    }
    public static void ConfigureOverviewCamera()
    {
        var scene=EditorSceneManager.OpenScene(Overview);var camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).First();
        var settings=camera.GetComponent<RingOverviewCameraPose>();if(settings==null)settings=camera.gameObject.AddComponent<RingOverviewCameraPose>();
        settings.Apply(camera,false,V2RingOverview.OuterRadius);EditorSceneManager.SaveScene(scene);
        Debug.Log("OVERVIEW_CAMERA_POSE_OK tilt="+settings.tilt+" yaw="+settings.yaw+" roll="+settings.roll);
    }
    [MenuItem("Tools/Tower Defense/Multiplayer/Rebuild Maps")]
    public static void Generate()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.OpenScene(MatchSetup.LegacyBoardScene);EditorSceneManager.SaveScene(scene,Detail);
        var originalMap=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<HexMap>()).First();originalMap.TryGetWorldBounds(out var oldBounds);
        var originalShop=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TowerShop>()).First();
        var shop=new GameObject("Tower Shop").AddComponent<TowerShop>();EditorUtility.CopySerialized(originalShop,shop);
        var camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>()).First(c=>c.CompareTag("MainCamera"));camera.transform.position-=new Vector3(oldBounds.center.x,0,oldBounds.center.z);
        // Preserve camera/light/post-processing only. Scenery is deliberately not generated.
        foreach(var root in scene.GetRootGameObjects())
            if(root!=shop.gameObject&&root.GetComponentInChildren<Camera>(true)==null&&root.GetComponentInChildren<Light>(true)==null&&root.GetComponentInChildren<UnityEngine.Rendering.Volume>(true)==null&&root.GetComponent<UnityEngine.EventSystems.EventSystem>()==null)UnityEngine.Object.DestroyImmediate(root);
        const float apothem=12.2f;float radius=apothem*2/Mathf.Sqrt(3);
        var shape=new HashSet<Vector2Int>();
        for(int q=-12;q<=12;q++)for(int r=-16;r<=16;r++)
        {
            var p=new Vector2Int(q,r);Vector3 v=Position(p);
            if(Mathf.Abs(v.z)<=apothem+.001f&&Mathf.Sqrt(3)*Mathf.Abs(v.x)+Mathf.Abs(v.z)<=2*apothem+.001f)shape.Add(p);
        }
        var removed=new HashSet<Vector2Int>();
        for(int corner=0;corner<6;corner++)
        {
            Vector3 vertex=new Vector3(Mathf.Cos(corner*Mathf.PI/3)*radius,0,Mathf.Sin(corner*Mathf.PI/3)*radius);
            foreach(var p in shape.OrderBy(p=>(Position(p)-vertex).sqrMagnitude).ThenBy(p=>p.x).ThenBy(p=>p.y).Take(3))removed.Add(p);
        }
        shape.ExceptWith(removed);if(shape.Count!=193)throw new Exception("Expected 193 map cells, found "+shape.Count);
        var map=new GameObject("V2 board - flat top - 193 hexes",typeof(HexMap)).GetComponent<HexMap>();var grid=new GameObject("Hex Grid").transform;grid.SetParent(map.transform,false);grid.localPosition=new Vector3(-18,0,-12*Mathf.Sqrt(3));
        var tiles=new Dictionary<Vector2Int,HexTile>();
        foreach(var p in shape.OrderBy(p=>p.x).ThenBy(p=>p.y))
        {
            int x=p.x+12,y=p.y+(p.x-(p.x&1))/2+12;
            var tile=new GameObject("Hex ("+x+", "+y+")",typeof(HexTile)).GetComponent<HexTile>();tile.transform.SetParent(grid,false);
            var settings=new SerializedObject(tile);settings.FindProperty("gridPosition").vector2IntValue=new Vector2Int(x,y);settings.FindProperty("height").floatValue=1;settings.ApplyModifiedPropertiesWithoutUndo();tile.enabled=false;tile.enabled=true;tiles.Add(p,tile);
        }
        var mapSettings=new SerializedObject(map);mapSettings.FindProperty("generatedGrid").objectReferenceValue=grid;mapSettings.ApplyModifiedPropertiesWithoutUndo();
        Vector3 incoming=new Vector3(-.8660254f,0,.5f),outgoing=new Vector3(.8660254f,0,.5f);
        Vector2Int inlet=shape.OrderBy(p=>(Position(p)-incoming*12).sqrMagnitude).First(),outlet=shape.OrderBy(p=>(Position(p)-outgoing*12).sqrMagnitude).First();
        Vector2Int north=shape.OrderByDescending(p=>Position(p).z).ThenBy(p=>Mathf.Abs(Position(p).x)).First();
        Vector2Int south=shape.OrderBy(p=>Position(p).z).ThenBy(p=>Mathf.Abs(Position(p).x)).First();
        var channel=new List<Vector2Int>{north};var previous=north;
        for(int segment=1;segment<=8;segment++)
        {
            Vector3 target=segment==8?Position(south):new Vector3(segment%2==0?-1.5f:1.5f,0,Mathf.Lerp(Position(north).z,Position(south).z,segment/8f));
            var waypoint=shape.OrderBy(p=>(Position(p)-target).sqrMagnitude).First();var path=Path(previous,waypoint,shape);foreach(var p in path.Skip(1))if(!channel.Contains(p))channel.Add(p);previous=waypoint;
        }
        var waterCells=new HashSet<Vector2Int>(channel);Vector2Int bridgeCell=channel[channel.Count*2/3];
        foreach(var candidate in channel.OrderBy(p=>Mathf.Abs(channel.IndexOf(p)/(float)(channel.Count-1)-2f/3)))
        {
            var blocked=new HashSet<Vector2Int>(waterCells);blocked.Remove(candidate);if(Path(inlet,outlet,shape,blocked)!=null){bridgeCell=candidate;break;}
        }
        BuildRiver(map.transform,tiles,channel,bridgeCell);
        var route=map.gameObject.AddComponent<HexEnemyRoute>();var routeSettings=new SerializedObject(route);routeSettings.FindProperty("spawnTile").objectReferenceValue=tiles[inlet];routeSettings.FindProperty("goalTile").objectReferenceValue=tiles[outlet];routeSettings.ApplyModifiedPropertiesWithoutUndo();
        var definition=SceneBoardDefinition.Read(map,route);var rules=new MatchRules();rules.waves.enabled=false;var simulation=new BoardSimulation(definition,rules,123);
        int bridgeIndex=definition.Index(new SerializedObject(tiles[bridgeCell]).FindProperty("gridPosition").vector2IntValue.x,new SerializedObject(tiles[bridgeCell]).FindProperty("gridPosition").vector2IntValue.y);
        if(!simulation.PreferredHordePath.Contains(bridgeIndex))throw new Exception("The maze must use the southern bridge.");
        var blue=PortalMaterial("Incoming",new Color(.15f,.65f,1));var orange=PortalMaterial("Outgoing",new Color(1,.48f,.08f));Portal(map.transform,Position(inlet),incoming,blue,"Incoming");Portal(map.transform,Position(outlet),outgoing,orange,"Outgoing");
        float spacing=Vector3.Dot(Position(inlet),incoming)*2+4;var neighbours=new HexMap[2];
        for(int i=0;i<2;i++)
        {
            var clone=UnityEngine.Object.Instantiate(map.gameObject);clone.name=i==0?"Attacker board - rotated 60":"Target board - rotated minus 60";clone.AddComponent<NeighbourBoardMarker>();neighbours[i]=clone.GetComponent<HexMap>();
            Quaternion rotation=Quaternion.Euler(0,i==0?60:-60,0);clone.transform.SetPositionAndRotation((i==0?incoming:outgoing)*spacing,rotation);foreach(var preview in clone.GetComponentsInChildren<HexEnemyRoute>(true))preview.enabled=false;
        }
        foreach(var normal in new[]{incoming,outgoing})
        {
            var link=new GameObject("Portal connection").transform;link.SetParent(map.transform,false);link.localPosition=normal*spacing*.5f+Vector3.up*.94f;link.localRotation=Quaternion.LookRotation(normal);Block(link,"Link deck",Vector3.zero,new Vector3(1,.15f,4),orange);
        }
        var detail=map.gameObject.AddComponent<V2DetailScene>();detail.neighbours=neighbours;detail.spacing=spacing;detail.ringRotation=30;
        if(camera.TryGetComponent<MapCameraController>(out var pan))pan.SetMap(map);
        EditorSceneManager.SaveScene(scene,Detail);
        var overview=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var overviewCamera=new GameObject("Overview Camera",typeof(Camera)).GetComponent<Camera>();overviewCamera.clearFlags=CameraClearFlags.SolidColor;overviewCamera.backgroundColor=new Color(.025f,.04f,.065f);overviewCamera.orthographic=true;overviewCamera.orthographicSize=46;overviewCamera.transform.rotation=Quaternion.Euler(58,0,0);overviewCamera.transform.position=-overviewCamera.transform.forward*100;overviewCamera.gameObject.AddComponent<RingOverviewCameraPose>().Apply(overviewCamera,false,V2RingOverview.OuterRadius);EditorSceneManager.SaveScene(overview,Overview);
        var menu=EditorSceneManager.OpenScene(PortalV2Setup.MenuScene);var session=UnityEngine.Object.FindFirstObjectByType<MatchSession>();var config=new SerializedObject(session);config.FindProperty("boardScene").stringValue="TowerDefenseV2";config.FindProperty("boardRevision").stringValue="flat-top-v4-"+AssetDatabase.GetAssetDependencyHash(Detail);config.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(menu);
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(s=>s.path!=Detail&&s.path!=Overview).Concat(new[]{new EditorBuildSettingsScene(Detail,true),new EditorBuildSettingsScene(Overview,true)}).ToArray();AssetDatabase.SaveAssets();
        Debug.Log("V2_FLAT_TOP_OK maps=3 cells=193 bridgeFraction="+channel.IndexOf(bridgeCell)/(float)(channel.Count-1)+" scenery=0");
    }
    private static void BuildRiver(Transform map,Dictionary<Vector2Int,HexTile> tiles,List<Vector2Int> channel,Vector2Int bridge)
    {
        var root=new GameObject("North-south zigzag river").transform;root.SetParent(map,false);
        var vertices=new List<Vector3>();var triangles=new List<int>();var bed=AssetDatabase.LoadAssetAtPath<Material>("Assets/ValleyTD/Shared/Map/River/RiverBed.mat");
        foreach(var p in channel)
        {
            var tile=tiles[p];var metadata=tile.gameObject.AddComponent<RiverHex>();metadata.isCrossing=p==bridge;metadata.crossingHeight=1;metadata.originalHeight=1;
            var settings=new SerializedObject(tile);settings.FindProperty("height").floatValue=p==bridge?1:.22f;settings.ApplyModifiedPropertiesWithoutUndo();tile.enabled=false;tile.enabled=true;var renderer=tile.GetComponent<MeshRenderer>();var materials=renderer.sharedMaterials;materials[0]=bed;renderer.sharedMaterials=materials;renderer.enabled=p!=bridge;
            int start=vertices.Count;Vector3 centre=Position(p)+Vector3.up*.5f;vertices.Add(centre);for(int side=0;side<6;side++)vertices.Add(centre+new Vector3(Mathf.Cos(side*Mathf.PI/3),0,Mathf.Sin(side*Mathf.PI/3)));for(int side=0;side<6;side++){triangles.Add(start);triangles.Add(start+1+(side+1)%6);triangles.Add(start+1+side);}
        }
        var mesh=new Mesh{name="V2 north-south zigzag water"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.colors=Enumerable.Repeat(Color.black,vertices.Count).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();string path="Assets/ValleyTD/Multiplayer/V2/Scenes/V2ZigzagRiver.asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved==null){AssetDatabase.CreateAsset(mesh,path);saved=mesh;}else{EditorUtility.CopySerialized(mesh,saved);UnityEngine.Object.DestroyImmediate(mesh);}
        var water=new GameObject("Flowing water",typeof(MeshFilter),typeof(MeshRenderer));water.transform.SetParent(root,false);water.GetComponent<MeshFilter>().sharedMesh=saved;water.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/ValleyTD/Shared/Map/River/RiverWater.mat");
        var crossing=new GameObject("Wooden bridge - southern two-thirds").transform;crossing.SetParent(root,false);crossing.localPosition=Position(bridge);var wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/ValleyTD/Shared/Map/River/BridgeWood.mat");
        // Original RiverBuilder crossing: low planks follow the hex footprint.
        for(int plank=0;plank<10;plank++)
        {
            float z=-.78f+plank*.1732f;
            float width=2f*(1f-(Mathf.Abs(z)+.07f)/1.732051f);
            Block(crossing,"Bridge Plank",new Vector3(0,.96f,z),new Vector3(width,.08f,.1632f),wood);
        }
        foreach(float x in new[]{-.60f,.60f})foreach(float z in new[]{-.55f,.55f})
            Block(crossing,"Bridge Support",new Vector3(x,.70f,z),new Vector3(.10f,.60f,.10f),wood);
    }
}
