using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class SceneryBorderBuilder
{
    private const string Folder = "Assets/SceneryBorder";
    private const string PrefabPath = Folder + "/ValleyScenery.prefab";
    private static System.Random random;
    private static Material stone, grass;
    private static Mesh[] mountains, ledges;

    [MenuItem("Tools/Tower Defense/Build Valley Scenery")]
    public static void Build()
    {
        Build(UnityEngine.Object.FindFirstObjectByType<HexMap>());
    }

    public static void Build(HexMap map)
    {
        if (map == null || !map.TryGetWorldBounds(out Bounds bounds))
            throw new InvalidOperationException("Open a scene containing the hex map first.");
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before building scenery.");
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        stone = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/MountainStone.mat");
        if (stone == null)
        {
            stone = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/HexTile/HexRock.mat"));
            stone.name = "Mountain Stone";
            stone.SetColor("_BaseColor", new Color(.58f, .56f, .50f));
            stone.SetFloat("_BumpScale", .28f);
            AssetDatabase.CreateAsset(stone, Folder + "/MountainStone.mat");
        }
        grass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/HexTile/HexGrass.mat");
        mountains = new Mesh[5]; ledges = new Mesh[5];
        for (int i = 0; i < 5; i++)
        {
            mountains[i] = GetRockMesh(i, false);
            ledges[i] = GetRockMesh(i, true);
        }
        random = new System.Random(map.ScenerySeed);
        var root = new GameObject("Scenery");
        Transform north = Section(root.transform, "North - Mountain Wall");
        Transform west = Section(root.transform, "West - Cliff Ledges");
        Transform east = Section(root.transform, "East - Cliff Ledges");
        Transform south = Section(root.transform, "South - Open Foreground");
        float minX = bounds.min.x, maxX = bounds.max.x, minZ = bounds.min.z, maxZ = bounds.max.z;
        // All scenery footprints stay outside the playable rectangle, with a breathing strip at its edges.
        for (float x = minX - 3f; x <= maxX + 4f; x += 3.5f)
        {
            Rock(north, "Back ridge", new Vector3(x, -.1f, maxZ + 7.2f), new Vector3(Range(2.8f, 3.7f), Range(6f, 9f), Range(2.4f, 3.3f)), false);
            float height = Range(2.3f, 3.7f);
            Vector3 position = new Vector3(x + Range(-.6f,.6f), -.08f, maxZ + 3.3f);
            Vector3 scale = new Vector3(Range(1.8f,2.5f), height, Range(1.4f,2f));
            Rock(north, "Grassy cliff shelf", position, scale, true);
            Trees(north, position + Vector3.up * height, 3, 1.1f);
        }
        for (int side = 0; side < 2; side++)
        {
            Transform parent = side == 0 ? west : east;
            float sign = side == 0 ? -1f : 1f;
            float border = side == 0 ? minX : maxX;
            for (float z = minZ + 1f; z <= maxZ + 1f; z += 3.5f)
            {
                float progress = Mathf.InverseLerp(minZ, maxZ, z);
                float height = Mathf.Lerp(.75f, 3.4f, progress) * Range(.85f, 1.15f);
                Vector3 position = new Vector3(border + sign * 3.4f, -.08f, z);
                Rock(parent, "Grassy side cliff", position, new Vector3(Range(1.5f,2f), height, Range(1.8f,2.5f)), true);
                Trees(parent, position + Vector3.up * height, 2, .85f);
                if (progress > .25f)
                    Rock(parent, "Outer mountain", new Vector3(border + sign * 7f, -.1f, z + .7f), new Vector3(Range(2.6f,3.4f), Mathf.Lerp(2f,6f,progress) * Range(.8f,1.2f), Range(2.4f,3.1f)), false);
                Rock(parent, "Edge boulder", new Vector3(border + sign * 1.1f, -.02f, z - .5f), new Vector3(.48f,Range(.35f,.7f),.55f), false);
            }
        }
        for (float x = minX - 1f; x <= maxX + 1f; x += 2.7f)
        {
            Vector3 position = new Vector3(x, -.03f, minZ - Range(1.4f,2.2f));
            Rock(south, "Low foreground rock", position, new Vector3(Range(.35f,.7f),Range(.22f,.48f),Range(.35f,.6f)), false);
            // Keep the middle of the foreground open; trees only at the outer corners.
            if (x < minX + .5f || x > maxX - .5f) Trees(south,position + Vector3.back * .8f,1,.65f);
        }
        // Save ordinary editable objects and shared mesh assets; no generation runs during gameplay.
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        GameObject old = GameObject.Find("Scenery");
        if (old != null) Undo.DestroyObjectImmediate(old);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = "Scenery";
        Undo.RegisterCreatedObjectUndo(instance, "Build Valley Scenery");
        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("VALLEY_SCENERY_BUILT: " + instance.GetComponentsInChildren<MeshRenderer>().Length + " static scenery renderers in four border sections.");
    }

    private static Transform Section(Transform parent, string name)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform;
    }
    private static float Range(float min, float max) => min + (float)random.NextDouble() * (max-min);
    private static void Rock(Transform parent, string name, Vector3 position, Vector3 scale, bool shelf)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        // Small rotations keep side-cliff footprints inside their scenery strip.
        go.transform.rotation = Quaternion.Euler(0, Range(-10f,10f), 0);
        go.transform.localScale = scale;
        go.GetComponent<MeshFilter>().sharedMesh = (shelf ? ledges : mountains)[random.Next(5)];
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterials = shelf ? new[] {stone, grass} : new[] {stone};
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
    }
    private static void Trees(Transform parent, Vector3 center, int count, float spread)
    {
        for (int i=0; i<count; i++)
        {
            string path = "Assets/SimpleNaturePack/Prefabs/Tree_0" + random.Next(1,6) + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            tree.name = "Scenery Pine";
            tree.transform.position = center + new Vector3(Range(-spread*.55f,spread*.55f),0,Range(-spread*.55f,spread*.55f));
            tree.transform.rotation = Quaternion.Euler(0,Range(0,360),0);
            // Use the highest-detail mesh once: no runtime LOD transitions in this static backdrop.
            var lod = tree.GetComponent<LODGroup>();
            if (lod != null)
            {
                var levels = lod.GetLODs();
                for(int level=1;level<levels.Length;level++)
                    foreach(var renderer in levels[level].renderers) if(renderer!=null) renderer.enabled=false;
                UnityEngine.Object.DestroyImmediate(lod);
            }
            Renderer[] renderers=tree.GetComponentsInChildren<Renderer>();
            bool found=false; Bounds bounds=default;
            foreach(var renderer in renderers)
                if(renderer.enabled) { if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds); }
            if(!found || bounds.size.y<.001f) {UnityEngine.Object.DestroyImmediate(tree);continue;}
            float size=Range(.85f,1.65f)/bounds.size.y;
            tree.transform.localScale*=size;
            tree.transform.position+=Vector3.up*((center.y-bounds.min.y)*size);
            // Models in this pack have their origin at ground level; normalize the final bounds exactly.
            foreach(var renderer in renderers)
                if(renderer.enabled) {tree.transform.position+=Vector3.up*(center.y-renderer.bounds.min.y);break;}
        }
    }

    private static Mesh GetRockMesh(int variant, bool shelf)
    {
        string path=Folder+"/"+(shelf?"GrassCliff":"Mountain")+variant+".asset";
        Mesh existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing!=null) return existing;
        var rng=new System.Random(1729+variant*37);
        const int sides=7;
        var ring=new Vector3[3,sides];
        for(int i=0;i<sides;i++)
        {
            float a=i*Mathf.PI*2/sides;
            float r=.86f+(float)rng.NextDouble()*.14f;
            ring[0,i]=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
            ring[1,i]=new Vector3(Mathf.Cos(a+.10f)*r*.88f,.45f+(float)rng.NextDouble()*.16f,Mathf.Sin(a+.10f)*r*.88f);
            float top=shelf?.72f:.24f;
            ring[2,i]=new Vector3(Mathf.Cos(a-.06f)*r*top,shelf?1f:.85f+(float)rng.NextDouble()*.15f,Mathf.Sin(a-.06f)*r*top);
        }
        var vertices=new List<Vector3>(); var uv=new List<Vector2>();
        var stoneIndices=new List<int>(); var grassIndices=new List<int>();
        Action<Vector3,Vector3,Vector3,List<int>,bool> triangle=(a,b,c,indices,cap)=>
        {
            int start=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);
            foreach(var point in new[]{a,b,c}) uv.Add(cap?new Vector2(point.x,point.z):new Vector2(point.x+point.z,point.y));
            indices.Add(start);indices.Add(start+1);indices.Add(start+2);
        };
        for(int ringIndex=0;ringIndex<2;ringIndex++)
            for(int i=0;i<sides;i++)
            {
                int j=(i+1)%sides;
                triangle(ring[ringIndex,i],ring[ringIndex+1,i],ring[ringIndex+1,j],stoneIndices,false);
                triangle(ring[ringIndex,i],ring[ringIndex+1,j],ring[ringIndex,j],stoneIndices,false);
            }
        for(int i=0;i<sides;i++) triangle(new Vector3(shelf?0f:.06f,shelf?1f:1.15f,0),ring[2,(i+1)%sides],ring[2,i],shelf?grassIndices:stoneIndices,shelf);
        var mesh=new Mesh {name=(shelf?"Grass Cliff ":"Mountain ")+variant};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.subMeshCount=shelf?2:1;
        mesh.SetTriangles(stoneIndices,0);if(shelf)mesh.SetTriangles(grassIndices,1);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }

}

