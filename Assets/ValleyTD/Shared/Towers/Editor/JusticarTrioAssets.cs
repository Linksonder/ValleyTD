using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using ValleyTD.Match;

/// <summary>Imports the three approved Justicar models and arranges their display prefabs.</summary>
[InitializeOnLoad]
public static class JusticarTrioAssets
{
    const string Request=".validation/justicar-trio-v3.request";
    const string Result=".validation/justicar-trio.result";
    const string SanctuaryRoot="Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T3_SanctuaryOfGrace";
    static readonly string[] Prefabs={
        "Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/JC_T1_Watchtower.prefab",
        "Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T2_SunspireBeacon/JC_T2_SunspireBeacon.prefab",
        SanctuaryRoot+"/SanctuaryOfGrace.prefab"};
    static double nextCheck;
    static JusticarTrioAssets(){EditorApplication.update+=CheckRequest;}

    static void CheckRequest()
    {
        if(EditorApplication.timeSinceStartup<nextCheck)return;
        nextCheck=EditorApplication.timeSinceStartup+.5;
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        File.Delete(Request);
        try{Build();}catch(Exception ex){File.WriteAllText(Result,ex.ToString());Debug.LogException(ex);}
    }

    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before rebuilding prefabs.");
        JusticarWatchtowerAssets.Build();
        SunspireBeaconAssets.Build();
        BuildSanctuary();
        var scene=ArrangeDisplay();
        VerifyAndCapture(scene);
    }

    static void BuildSanctuary()
    {
        string path=SanctuaryRoot+"/Models/SanctuaryOfGrace.fbx";
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
        var importer=(ModelImporter)AssetImporter.GetAtPath(path);
        importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(source==null)throw new FileNotFoundException(path);
        var preview=EditorSceneManager.NewPreviewScene();
        try
        {
            var root=new GameObject("SanctuaryOfGrace");SceneManager.MoveGameObjectToScene(root,preview);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);
            model.name="Sanctuary Model";model.transform.localPosition=Vector3.zero;
            model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(JusticarWatchtowerAssets.ResolveMaterial).ToArray();
            var socket=new GameObject("SanctuarySocket").transform;socket.SetParent(root.transform,false);socket.localPosition=Vector3.up*1.25f;
            var tower=root.AddComponent<ModularTower>();var settings=new SerializedObject(tower);
            settings.FindProperty("generatedRoot").objectReferenceValue=model.transform;
            settings.FindProperty("occupantSocket").objectReferenceValue=socket;settings.ApplyModifiedPropertiesWithoutUndo();
            var meshes=model.GetComponentsInChildren<MeshFilter>();
            if(meshes.Length==0||meshes.Any(m=>m.sharedMesh==null))throw new InvalidOperationException("Sanctuary meshes missing.");
            var bounds=ExactMeshBounds(model);
            if(bounds.size.y<1.8f||bounds.size.y>2.4f)throw new InvalidOperationException("Unexpected chapel height: "+bounds.size.y);
            var collider=root.AddComponent<BoxCollider>();collider.center=bounds.center;collider.size=bounds.size;
            var identity=root.AddComponent<TowerIdentity>();var identitySettings=new SerializedObject(identity);
            identitySettings.FindProperty("kind").enumValueIndex=(int)TowerKind.SanctuaryOfGrace;
            identitySettings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root,Prefabs[2]);AssetDatabase.SaveAssets();
        }
        finally{EditorSceneManager.ClosePreviewScene(preview);}
        JusticarWatchtowerAssets.CapturePreview(Prefabs[2],"artifacts/SanctuaryOfGraceUnity.png");
    }

    // Editor authoring check: rotated renderer boxes can overestimate a building's height.
    static Bounds ExactMeshBounds(GameObject model)
    {
        Bounds bounds=default;bool found=false;
        foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
            foreach(var vertex in filter.sharedMesh.vertices)
            {
                var world=filter.transform.TransformPoint(vertex);
                if(!found){bounds=new Bounds(world,Vector3.zero);found=true;}else bounds.Encapsulate(world);
            }
        if(!found)throw new InvalidOperationException("No vertices in generated model.");
        return bounds;
    }

    static Vector2Int Cell(HexTile tile)=>new SerializedObject(tile).FindProperty("gridPosition").vector2IntValue;

    static Scene ArrangeDisplay()
    {
        const string path="Assets/ValleyTD/Shared/Towers/Art Review/TowerExpose_Organized.unity";
        var scene=SceneManager.GetSceneByPath(path);
        if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
        var map=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<HexMap>()).First(m=>m.name=="Justicars");
        var instances=Prefabs.Select(path=>map.GetComponentsInChildren<ModularTower>().FirstOrDefault(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t)==path)).ToArray();
        var tiles=map.GetComponentsInChildren<HexTile>().Where(t=>!t.IsRiver&&t.TowerSlot!=null).ToArray();
        HexTile[] targets=null;
        foreach(var row in tiles.Select(t=>Cell(t).y).Distinct().OrderBy(y=>Math.Abs(y-2)))
        {
            var candidate=new[]{0,2,4}.Select(x=>tiles.FirstOrDefault(t=>Cell(t)==new Vector2Int(x,row))).ToArray();
            if(candidate.All(t=>t!=null&&(t.TowerSlot.Tower==null||instances.Contains(t.TowerSlot.Tower)))){targets=candidate;break;}
        }
        if(targets==null)throw new InvalidOperationException("No clear three-tower row on the Justicar display grid.");
        var oldTiles=instances.Where(t=>t!=null).Select(t=>t.GetComponentInParent<HexTile>()).Where(t=>t!=null).Distinct().ToArray();
        foreach(var tower in instances.Where(t=>t!=null))Undo.SetTransformParent(tower.transform,map.transform,"Arrange Justicar display");
        string[] names={"Justicar Watchtower","Sunspire Beacon","Sanctuary of Grace"};
        for(int index=0;index<3;index++)
        {
            var tile=targets[index];var settings=new SerializedObject(tile);settings.FindProperty("height").floatValue=2;settings.ApplyModifiedProperties();tile.SendMessage("Update");
            if(instances[index]==null)instances[index]=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[index]),tile.TowerSlot.transform)).GetComponent<ModularTower>();
            else Undo.SetTransformParent(instances[index].transform,tile.TowerSlot.transform,"Arrange Justicar display");
            instances[index].name=names[index];instances[index].transform.localPosition=Vector3.zero;instances[index].transform.localRotation=Quaternion.identity;
            tile.SendMessage("Update");
        }
        foreach(var tile in oldTiles)tile.SendMessage("Update");
        SceneManager.SetActiveScene(scene);Selection.activeGameObject=instances[2].gameObject;
        FrameTrio(scene,instances,map);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return scene;
    }

    static void FrameTrio(Scene scene,ModularTower[] towers,HexMap map)
    {
        var camera=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()).First(c=>c.CompareTag("MainCamera"));
        var renderers=towers.SelectMany(t=>t.GetComponentsInChildren<MeshRenderer>()).ToArray();
        var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        var facing=Vector3.ProjectOnPlane(towers[0].transform.forward,Vector3.up).normalized;
        var rotation=Quaternion.LookRotation(facing,Vector3.up)*Quaternion.Euler(22,-10,0);var inverse=Quaternion.Inverse(rotation);var extents=Vector3.zero;
        for(int i=0;i<8;i++)
        {
            var corner=new Vector3((i&1)==0?-bounds.extents.x:bounds.extents.x,(i&2)==0?-bounds.extents.y:bounds.extents.y,(i&4)==0?-bounds.extents.z:bounds.extents.z);
            var value=inverse*corner;extents=Vector3.Max(extents,new Vector3(Mathf.Abs(value.x),Mathf.Abs(value.y),Mathf.Abs(value.z)));
        }
        float size=Mathf.Max(extents.y,extents.x/1.6f)*1.22f;
        var position=bounds.center-rotation*Vector3.forward*14;
        camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.11f,.13f,.15f);
        if(camera.TryGetComponent<MapCameraController>(out var controller)){controller.SetMap(map);controller.SetInspectionView(position,rotation,size);}
        else{camera.transform.SetPositionAndRotation(position,rotation);camera.orthographicSize=size;}
        camera.nearClipPlane=.03f;
        // Keep another open test scene's objects/post-processing out of this art camera.
        const int displayLayer=28;
        foreach(var root in scene.GetRootGameObjects())foreach(var transform in root.GetComponentsInChildren<Transform>(true))transform.gameObject.layer=displayLayer;
        camera.cullingMask=1<<displayLayer;
        var cameraData=camera.GetUniversalAdditionalCameraData();cameraData.renderPostProcessing=false;cameraData.volumeLayerMask=1<<displayLayer;
        var fillObject=scene.GetRootGameObjects().FirstOrDefault(o=>o.name=="Tower Display Fill");
        if(fillObject==null){fillObject=new GameObject("Tower Display Fill",typeof(Light));SceneManager.MoveGameObjectToScene(fillObject,scene);}
        fillObject.layer=displayLayer;fillObject.transform.rotation=rotation;
        var fill=fillObject.GetComponent<Light>();fill.type=LightType.Directional;fill.intensity=.85f;fill.color=Color.white;fill.shadows=LightShadows.None;fill.cullingMask=1<<displayLayer;
    }

    static void VerifyAndCapture(Scene scene)
    {
        var report=new System.Text.StringBuilder();
        foreach(var path in Prefabs)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab==null)throw new FileNotFoundException(path);
            var filters=prefab.GetComponentsInChildren<MeshFilter>();
            if(filters.Any(f=>f.sharedMesh==null)||prefab.GetComponentsInChildren<MeshRenderer>().Any(r=>r.sharedMaterials.Any(m=>m==null)))throw new InvalidOperationException("Missing art dependency: "+path);
            report.AppendLine($"{prefab.name}: {filters.Length} batches / {filters.Sum(f=>f.sharedMesh.triangles.Length/3)} triangles.");
        }
        var map=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<HexMap>()).First(m=>m.name=="Justicars");
        if(map.GetComponentsInChildren<ModularTower>().Length!=3)throw new InvalidOperationException("Display must contain exactly three Justicar towers.");
        var camera=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()).First(c=>c.CompareTag("MainCamera"));
        var target=camera.targetTexture;var previous=RenderTexture.active;var render=new RenderTexture(1600,1000,24);render.Create();
        try
        {
            camera.targetTexture=render;camera.Render();RenderTexture.active=render;
            var texture=new Texture2D(1600,1000,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1600,1000),0,0);texture.Apply();File.WriteAllBytes("artifacts/JusticarTrioUnity.png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
        }
        finally{camera.targetTexture=target;RenderTexture.active=previous;render.Release();UnityEngine.Object.DestroyImmediate(render);}
        report.AppendLine("Layout version 3: grid-relative camera; display-only fill light and isolated camera layers; other open scenes untouched.");
        report.AppendLine("OK: all three current prefabs, exactly three display towers, shared materials resolved, scene saved. artifacts/JusticarTrioUnity.png");
        File.WriteAllText(Result,report.ToString());Debug.Log("JUSTICAR_TRIO_READY "+report);
    }
}
