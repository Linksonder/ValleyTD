using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class RiverBuilder
{
    private const string Folder="Assets/River";
    private static readonly Vector2Int[] Even={new Vector2Int(0,1),new Vector2Int(1,0),new Vector2Int(1,-1),new Vector2Int(0,-1),new Vector2Int(-1,-1),new Vector2Int(-1,0)};
    private static readonly Vector2Int[] Odd={new Vector2Int(0,1),new Vector2Int(1,1),new Vector2Int(1,0),new Vector2Int(0,-1),new Vector2Int(-1,0),new Vector2Int(-1,1)};
    private static Vector2Int Cell(HexTile tile)=>new SerializedObject(tile).FindProperty("gridPosition").vector2IntValue;
    private static float Height(HexTile tile)=>new SerializedObject(tile).FindProperty("height").floatValue;
    private static void Height(HexTile tile,float height)
    {
        var so=new SerializedObject(tile);so.FindProperty("height").floatValue=height;so.ApplyModifiedProperties();
        tile.SendMessage("Update");
        EditorUtility.SetDirty(tile);
    }
    private static GameObject Decorations(HexTile tile)=>new SerializedObject(tile).FindProperty("decorationRoot").objectReferenceValue is Transform t?t.gameObject:null;

    [MenuItem("Tools/Tower Defense/Generate Centre River")]
    public static void Build()=>Build(UnityEngine.Object.FindFirstObjectByType<HexMap>());
    public static void Build(HexMap map)
    {
        if(map==null || Application.isPlaying)throw new InvalidOperationException("Select a map outside Play Mode.");
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Generate Centre River");
        // Rebuilding first restores only tiles changed by the previous river pass.
        foreach(var river in map.GetComponentsInChildren<RiverHex>(true))
        {
            var tile=river.GetComponent<HexTile>();
            Undo.RecordObject(tile,"Restore River Bed");
            Height(tile,river.originalHeight);
            var renderer=tile.GetComponent<MeshRenderer>();Undo.RecordObject(renderer,"Restore River Surface");
            renderer.enabled=river.rendererWasEnabled;
            var materials=renderer.sharedMaterials;materials[0]=river.originalSurface;renderer.sharedMaterials=materials;
            var decor=Decorations(tile);if(decor!=null){Undo.RecordObject(decor,"Restore River Decorations");decor.SetActive(river.decorationsWereActive);}
            Undo.DestroyObjectImmediate(river);
        }
        var all=map.GetComponentsInChildren<HexTile>().ToDictionary(Cell);
        int top=all.Keys.Max(p=>p.y), bottom=all.Keys.Min(p=>p.y);
        int mid=(all.Keys.Min(p=>p.x)+all.Keys.Max(p=>p.x))/2;
        var available=all.Where(p=>Mathf.Abs(p.Key.x-mid)<=2 && (p.Value.TowerSlot==null || p.Value.TowerSlot.Tower==null)).ToDictionary(p=>p.Key,p=>p.Value);
        var cells=new List<Vector2Int>();
        for(int row=top;row>=bottom;row--)
        {
            int target=mid+Mathf.RoundToInt(Mathf.Sin((top-row)*.85f));
            var choices=available.Keys.Where(p=>p.y==row).OrderBy(p=>Mathf.Abs(p.x-target)).ToArray();
            if(choices.Length==0)throw new InvalidOperationException("The centre corridor is occupied by towers; free a hex on row "+row+".");
            Vector2Int end=choices[0];
            if(cells.Count==0){cells.Add(end);continue;}
            var connection=Connect(cells[cells.Count-1],end,available);
            if(connection==null)throw new InvalidOperationException("No connected river corridor through the centre.");
            foreach(var p in connection.Skip(1))if(!cells.Contains(p))cells.Add(p);
        }
        var rivers=cells.Select(p=>available[p]).ToArray();
        var riverSet=new HashSet<HexTile>(rivers);
        var routes=UnityEngine.Object.FindObjectsByType<HexEnemyRoute>(FindObjectsSortMode.None);
        if(rivers.Length<5)throw new InvalidOperationException("A river needs room for the three-hex tunnel and exposed water at both ends.");
        var crossings=new HashSet<HexTile>(rivers.Skip((rivers.Length-3)/2).Take(3));
        foreach(var route in routes)
        {
            var path=route.FindPath();
            if(path==null)throw new InvalidOperationException("The orc route is already disconnected. Connect its spawn and goal with height-1 tiles first.");
        }
        Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        var water=MaterialAsset("RiverWater",Shader.Find("Tower Defense/Flowing River"),new Color(.08f,.43f,.49f));
        var bed=MaterialAsset("RiverBed",Shader.Find("Universal Render Pipeline/Lit"),new Color(.22f,.30f,.26f));
        var grass=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/HexTile/HexGrass.mat");
        var rock=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/HexTile/HexRock.mat");
        var wood=MaterialAsset("BridgeWood",Shader.Find("Universal Render Pipeline/Lit"),new Color(.39f,.24f,.12f));
        var old=GameObject.Find("River");if(old!=null)Undo.DestroyObjectImmediate(old);
        var root=new GameObject("River");Undo.RegisterCreatedObjectUndo(root,"Generate Centre River");
        var bridgeGroup=new GameObject("Wooden Bridge - 3 Hex Crossing");bridgeGroup.transform.SetParent(root.transform,false);
        var tunnelGroup=new GameObject("Grass Tunnel - 3 Hex Crossing");tunnelGroup.transform.SetParent(root.transform,false);
        var vertices=new List<Vector3>();var triangles=new List<int>();var colours=new List<Color>();
        foreach(var tile in rivers)
        {
            Undo.RecordObject(tile,"Lower River Bed");
            var metadata=Undo.AddComponent<RiverHex>(tile.gameObject);
            metadata.originalHeight=Height(tile);
            metadata.originalSurface=tile.GetComponent<MeshRenderer>().sharedMaterials[0];
            metadata.rendererWasEnabled=tile.GetComponent<MeshRenderer>().enabled;
            var decor=Decorations(tile);metadata.decorationsWereActive=decor!=null && decor.activeSelf;
            if(decor!=null){Undo.RecordObject(decor,"Clear River Channel");decor.SetActive(false);}
            metadata.isCrossing=crossings.Contains(tile);metadata.crossingHeight=1f;
            Height(tile,metadata.isCrossing?1f:.22f);
            var renderer=tile.GetComponent<MeshRenderer>();Undo.RecordObject(renderer,"Set River Bed");
            var materials=renderer.sharedMaterials;materials[0]=bed;renderer.sharedMaterials=materials;
            renderer.enabled=!metadata.isCrossing;
            PrefabUtility.RecordPrefabInstancePropertyModifications(tile);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            Vector3 centre=tile.transform.TransformPoint(Vector3.up*.50f);
            for(int side=0;side<6;side++)
            {
                float a=side*Mathf.PI/3,b=(side+1)*Mathf.PI/3;
                Vector3 ca=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)), cb=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                Vector3 neighbour=tile.transform.TransformPoint(ca+cb);
                bool shared=rivers.Any(t=>(t.transform.position-neighbour).sqrMagnitude<.01f);
                Vector3 outerA=tile.transform.TransformPoint(ca+Vector3.up*.50f),outerB=tile.transform.TransformPoint(cb+Vector3.up*.50f);
                Vector3 innerA=Vector3.Lerp(centre,outerA,.82f),innerB=Vector3.Lerp(centre,outerB,.82f);
                int start=vertices.Count;
                vertices.AddRange(new[]{centre,innerB,innerA,innerA,innerB,outerB,innerA,outerB,outerA});
                colours.AddRange(new[]{Color.black,Color.black,Color.black,Color.black,Color.black,shared?Color.black:Color.white,Color.black,shared?Color.black:Color.white,shared?Color.black:Color.white});
                for(int i=0;i<9;i++)triangles.Add(start+i);
            }
            if(metadata.isCrossing)
            {
                Bridge(bridgeGroup.transform,tile,wood);
                TunnelRoof(tunnelGroup.transform,tile,grass,rock);
            }
        }
        var mesh=new Mesh {name="Connected River Surface"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetColors(colours);mesh.RecalculateNormals();mesh.RecalculateBounds();
        Mesh asset=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/RiverSurface.asset");
        if(asset==null){AssetDatabase.CreateAsset(mesh,Folder+"/RiverSurface.asset");asset=mesh;}
        else{EditorUtility.CopySerialized(mesh,asset);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(asset);}
        var surface=new GameObject("Flowing Water",typeof(MeshFilter),typeof(MeshRenderer));surface.transform.SetParent(root.transform,false);
        surface.GetComponent<MeshFilter>().sharedMesh=asset;surface.GetComponent<MeshRenderer>().sharedMaterial=water;
        surface.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        root.AddComponent<RiverCrossingStyle>().Configure(bridgeGroup,tunnelGroup);
        foreach(var route in routes)if(route.FindPath()==null)throw new Exception("River blocked an orc route.");
        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);AssetDatabase.SaveAssets();Undo.CollapseUndoOperations(group);
        Debug.Log("RIVER_GENERATED_OK: "+rivers.Length+" connected river hexes, "+crossings.Count+" tunnel crossing hexes, grid unchanged.");
    }
    private static List<Vector2Int> Connect(Vector2Int start,Vector2Int goal,Dictionary<Vector2Int,HexTile> allowed)
    {
        var queue=new Queue<Vector2Int>();var parents=new Dictionary<Vector2Int,Vector2Int>{{start,start}};queue.Enqueue(start);
        while(queue.Count>0)
        {
            var cell=queue.Dequeue();if(cell==goal){var path=new List<Vector2Int>{cell};while(cell!=start){cell=parents[cell];path.Add(cell);}path.Reverse();return path;}
            foreach(var offset in ((cell.x&1)==0?Even:Odd).OrderBy(d=>Vector2Int.Distance(cell+d,goal)))
            {var next=cell+offset;if(allowed.ContainsKey(next)&&parents.TryAdd(next,cell))queue.Enqueue(next);}
        }
        return null;
    }
    private static Material MaterialAsset(string name,Shader shader,Color colour)
    {
        if(shader==null)throw new Exception("River shader missing");
        var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/"+name+".mat");
        if(material!=null)return material;
        material=new Material(shader){name=name};if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",colour);
        if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.05f);
        AssetDatabase.CreateAsset(material,Folder+"/"+name+".mat");return material;
    }
    private static void Bridge(Transform parent,HexTile tile,Material wood)
    {
        var root=new GameObject("Wooden Crossing "+Cell(tile));root.transform.SetParent(parent,false);
        root.transform.position=tile.transform.position;
        for(int i=0;i<10;i++)
        {
            float z=-.78f+i*.1732f;
            float width=2f*(1f-(Mathf.Abs(z)+.07f)/1.732051f);
            var board=GameObject.CreatePrimitive(PrimitiveType.Cube);board.name="Bridge Plank";board.transform.SetParent(root.transform,false);
            board.transform.localPosition=new Vector3(0,.96f,z);board.transform.localScale=new Vector3(width,.08f,.1632f);
            UnityEngine.Object.DestroyImmediate(board.GetComponent<Collider>());board.GetComponent<Renderer>().sharedMaterial=wood;
        }
        foreach(float x in new[]{-.60f,.60f})foreach(float z in new[]{-.55f,.55f})
        {
            var post=GameObject.CreatePrimitive(PrimitiveType.Cube);post.name="Bridge Support";post.transform.SetParent(root.transform,false);
            post.transform.localPosition=new Vector3(x,.70f,z);post.transform.localScale=new Vector3(.10f,.60f,.10f);
            UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());post.GetComponent<Renderer>().sharedMaterial=wood;
        }
    }

    private static void TunnelRoof(Transform parent,HexTile tile,Material grass,Material rock)
    {
        const string path=Folder+"/TunnelRoof.asset";
        Mesh mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh==null)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();
            var top=new List<int>();var walls=new List<int>();
            Action<Vector3,Vector3,Vector3,List<int>> tri=(a,b,c,indices)=>
            {
                int start=vertices.Count;vertices.AddRange(new[]{a,b,c});
                foreach(var p in new[]{a,b,c})uv.Add(new Vector2(p.x,p.z));
                indices.AddRange(new[]{start,start+1,start+2});
            };
            for(int side=0;side<6;side++)
            {
                float a=side*Mathf.PI/3,b=(side+1)*Mathf.PI/3;
                Vector3 p=new Vector3(Mathf.Cos(a),1,Mathf.Sin(a)),q=new Vector3(Mathf.Cos(b),1,Mathf.Sin(b));
                tri(Vector3.up,q,p,top);
                tri(p-Vector3.up*.18f,p,q,walls);tri(p-Vector3.up*.18f,q,q-Vector3.up*.18f,walls);
                tri(new Vector3(0,.82f,0),p-Vector3.up*.18f,q-Vector3.up*.18f,walls);
            }
            mesh=new Mesh{name="Grassy Tunnel Roof"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=2;
            mesh.SetTriangles(top,0);mesh.SetTriangles(walls,1);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,path);
        }
        var roof=new GameObject("Tunnel Roof "+Cell(tile),typeof(MeshFilter),typeof(MeshRenderer));
        roof.transform.SetParent(parent,false);roof.transform.position=tile.transform.position;
        roof.GetComponent<MeshFilter>().sharedMesh=mesh;roof.GetComponent<MeshRenderer>().sharedMaterials=new[]{grass,rock};
    }
}


