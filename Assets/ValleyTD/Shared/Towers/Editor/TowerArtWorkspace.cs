using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;
using ValleyTD.Towers;

/// <summary>Organizes the four current base assets and makes an independent exposition scene.</summary>
[InitializeOnLoad]
public static class TowerArtWorkspace
{
    const string Request=".validation/organize-towers.request";
    const string Result=".validation/organize-towers.result";
    static TowerArtWorkspace(){EditorApplication.delayCall+=RunRequested;EditorApplication.delayCall+=ValidateRequested;}
    static void RunRequested()
    {
        if(!File.Exists(Request))return;
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=RunRequested;return;}
        File.Delete(Request);
        try{Organize();}catch(Exception ex){File.WriteAllText(Result,ex.ToString());Debug.LogException(ex);}
    }
    public static void Organize()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first.");
        // GUID-preserving moves; manifest also records legacy builder sources explicitly.
        string[] pairs=new[]{"Assets/ValleyTD/Shared/Towers/WF_Wildfang/Models\tAssets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/Models","Assets/ValleyTD/Shared/Towers/WF_Wildfang/Materials\tAssets/ValleyTD/Shared/Towers/WF_Wildfang/Shared/Materials","Assets/ValleyTD/Shared/Resources/Towers/Roster/Wildfang.prefab\tAssets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/WF_T1_Lookout.prefab","Assets/ValleyTD/Shared/Resources/Towers/WildfangTower.prefab\tAssets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/Legacy/WF_T1_Lookout_Legacy.prefab","Assets/ValleyTD/Shared/Towers/RK_Runekeepers/Models\tAssets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Models","Assets/ValleyTD/Shared/Towers/RK_Runekeepers/Materials\tAssets/ValleyTD/Shared/Towers/RK_Runekeepers/Shared/Materials","Assets/ValleyTD/Shared/Resources/Towers/Roster/Runekeeper.prefab\tAssets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/RK_T1_Runekeeper.prefab","Assets/ValleyTD/Shared/Resources/Towers/RunekeeperTower.prefab\tAssets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Legacy/RK_T1_Runekeeper_Legacy.prefab","Assets/ValleyTD/Shared/Towers/Sporeborn/Models\tAssets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/Models","Assets/ValleyTD/Shared/Towers/Sporeborn/FX\tAssets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/FX","Assets/ValleyTD/Shared/Resources/Towers/SporebornTower.prefab\tAssets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/SB_T1_MushroomTower.prefab","Assets/ValleyTD/Shared/Towers/Models\tAssets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/Models","Assets/ValleyTD/Shared/Towers/Materials\tAssets/ValleyTD/Shared/Towers/JC_Justicars/Shared/Materials","Assets/ValleyTD/Shared/Towers/Prefabs/Modules\tAssets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/Modules","Assets/ValleyTD/Shared/Map/Prefabs/StylizedTower.prefab\tAssets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/Legacy/JC_T1_Watchtower_StylizedTower_Legacy.prefab","Assets/ValleyTD/Shared/Resources/Towers/Roster/JusticarWatchtower.prefab\tAssets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/JC_T1_Watchtower.prefab","Assets/ValleyTD/Shared/Towers/Roster/Blue.mat\tAssets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_Blue.mat","Assets/ValleyTD/Shared/Towers/Roster/Gold.mat\tAssets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_Gold.mat","Assets/ValleyTD/Shared/Towers/Roster/Banner.asset\tAssets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_Banner.asset","Assets/ValleyTD/Shared/Towers/Roster/GoldBand.asset\tAssets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_GoldBand.asset","Assets/ValleyTD/Shared/Resources/Towers/Roster/Definitions/justicar_watchtower.asset\tAssets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/JC_T1_Watchtower.asset","Assets/ValleyTD/Shared/Resources/Towers/Roster/Definitions/wildfang.asset\tAssets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/WF_T1_Lookout.asset","Assets/ValleyTD/Shared/Resources/Towers/Roster/Definitions/runekeeper.asset\tAssets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/RK_T1_Runekeeper.asset","Assets/ValleyTD/Shared/Resources/Towers/Roster/Definitions/sporeborn.asset\tAssets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/SB_T1_MushroomTower.asset"};
        foreach(string pair in pairs)
        {
            var paths=pair.Split('\t');string old=paths[0],next=paths[1];
            if(AssetDatabase.LoadMainAssetAtPath(next)!=null)continue;
            if(AssetDatabase.LoadMainAssetAtPath(old)==null)throw new FileNotFoundException(old);
            EnsureFolder(Path.GetDirectoryName(next).Replace('\\','/'));
            string error=AssetDatabase.MoveAsset(old,next);if(error.Length>0)throw new InvalidOperationException(error);
        }
        AssetDatabase.SaveAssets();
        CreateExposeCopy();
        File.WriteAllText(".validation/validate-tower-art.request", "render");EditorApplication.delayCall+=ValidateRequested;
    }
    static void ValidateRequested()
    {
        const string request=".validation/validate-tower-art.request";
        if(!File.Exists(request))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=ValidateRequested;return;}
        File.Delete(request);
        try
        {
            var scene=SceneManager.GetSceneByPath("Assets/ValleyTD/Shared/Towers/Art Review/TowerExpose_Organized.unity");
            if(!scene.IsValid()||!scene.isLoaded)throw new InvalidOperationException("Organized expose scene is not loaded.");
            var original=SceneManager.GetSceneByPath("Assets/ValleyTD/Shared/Towers/Art Review/TowerExpose.unity");
            if(original.IsValid()&&original.isLoaded)
            {
                if(original.isDirty&&!EditorSceneManager.SaveScene(original))throw new IOException("Could not preserve original scene edits.");
                EditorSceneManager.CloseScene(original,true);
            }
            SceneManager.SetActiveScene(scene);
            var prefabs=TowerProgressionAsset.Load().Forms.Where(f=>TowerProgressionSettings.IsBaseCard(f.CreateDefinition().card)).ToArray();
            foreach(var entry in prefabs)
            {
                var loaded=TowerProgressionAsset.LoadPrefab(entry.CreateDefinition().prefabResource);
                if(loaded!=entry.Prefab)throw new InvalidOperationException("Catalogue prefab lookup mismatch.");
                var meshes=loaded.GetComponentsInChildren<MeshFilter>(true);
                if(meshes.Length==0||meshes.Any(m=>m.sharedMesh==null))throw new InvalidOperationException("Missing imported mesh in "+loaded.name);
                if(loaded.GetComponentsInChildren<MeshRenderer>(true).Any(r=>r.sharedMaterials.Any(m=>m==null)))throw new InvalidOperationException("Missing material in "+loaded.name);
            }
            var roots=scene.GetRootGameObjects();
            var maps=roots.SelectMany(o=>o.GetComponentsInChildren<HexMap>()).ToArray();
            if(maps.Length!=4)throw new InvalidOperationException("Expected exactly four grids.");
            var justicarMap=maps.First(m=>m.name=="Justicars");
            var justicarTowers=justicarMap.GetComponentsInChildren<ModularTower>();
            if(justicarTowers.Length==0)
            {
                var manuallyPlaced=roots.SelectMany(o=>o.GetComponentsInChildren<ModularTower>()).FirstOrDefault(t=>t.GetComponentInParent<HexMap>()==null&&(TowerIdentity.Read(t)==TowerKind.JusticarWatchtower||PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t).Contains("Justicars/Watchtower")));
                if(manuallyPlaced!=null){Undo.SetTransformParent(manuallyPlaced.transform,justicarMap.transform,"Keep authored Justicar placement");justicarTowers=new[]{manuallyPlaced};}
            }
            if(justicarTowers.Length==0)
            {
                justicarMap.TryGetWorldBounds(out var gridBounds);
                var tile=justicarMap.GetComponentsInChildren<HexTile>().Where(t=>!t.IsRiver&&t.TowerSlot!=null&&t.TowerSlot.Tower==null).OrderBy(t=>(t.transform.position-gridBounds.center).sqrMagnitude).First();
                var settings=new SerializedObject(tile);settings.FindProperty("height").floatValue=2;settings.ApplyModifiedProperties();tile.SendMessage("Update");
                var prefab=TowerProgressionAsset.Load().Forms.First(f=>f.CreateDefinition().kind==TowerKind.JusticarWatchtower).Prefab;
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,tile.TowerSlot.transform);instance.name="Justicars — "+prefab.name;instance.transform.localPosition=Vector3.zero;tile.SendMessage("Update");
                justicarTowers=new[]{instance.GetComponent<ModularTower>()};
            }
            if(justicarTowers.Length>1)
            {
                // A user-placed replacement takes precedence over our auto-placed display instance.
                foreach(var generated in justicarTowers.Where(t=>t.name.StartsWith("Justicars — ")).ToArray())Undo.DestroyObjectImmediate(generated.gameObject);
                justicarTowers=justicarMap.GetComponentsInChildren<ModularTower>();
            }
            if(justicarTowers.Length==1&&!justicarTowers[0].TryGetComponent<TowerIdentity>(out _))
            {
                var identity=Undo.AddComponent<TowerIdentity>(justicarTowers[0].gameObject);var settings=new SerializedObject(identity);settings.FindProperty("kind").intValue=(int)TowerKind.JusticarWatchtower;settings.ApplyModifiedProperties();
            }
            foreach(var map in maps)if(map.GetComponentsInChildren<ModularTower>().Length!=1)throw new InvalidOperationException("Expected one tower per grid: "+map.name+"; actual: "+string.Join(", ",map.GetComponentsInChildren<ModularTower>().Select(t=>t.name)));

            // Align the remaining grids to the actual Justicar bounds, preserving its authored placement.
            var anchor=maps.First(m=>m.name=="Justicars");anchor.TryGetWorldBounds(out var anchorBounds);
            var layoutNames=new[]{"Justicars","Wildfang","Runekeepers","Sporeborn"};
            for(int i=1;i<4;i++)
            {
                var map=maps.First(m=>m.name==layoutNames[i]);map.TryGetWorldBounds(out var current);
                var target=anchorBounds.center+new Vector3((i%2)*(anchorBounds.size.x+5),0,-(i/2)*(anchorBounds.size.z+5));
                map.transform.position+=target-current.center;
            }
            var combined=anchorBounds;foreach(var map in maps)if(map.TryGetWorldBounds(out var bounds))combined.Encapsulate(bounds);
            var camera=roots.SelectMany(o=>o.GetComponentsInChildren<Camera>()).First();
            camera.transform.position=combined.center+new Vector3(0,35,-24);camera.transform.LookAt(combined.center);
            camera.orthographic=true;camera.orthographicSize=Mathf.Max(combined.size.z*.7f,combined.size.x*.45f)+4;
            var render=new RenderTexture(1600,1100,24);render.Create();var previous=camera.targetTexture;var active=RenderTexture.active;
            try
            {
                camera.targetTexture=render;camera.Render();RenderTexture.active=render;
                var texture=new Texture2D(1600,1100,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1600,1100),0,0);texture.Apply();File.WriteAllBytes("artifacts/TowerExposeOrganized.png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            }
            finally{camera.targetTexture=previous;RenderTexture.active=active;render.Release();UnityEngine.Object.DestroyImmediate(render);}
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(".validation/tower-art-validation.result","OK: four canonical prefabs resolve; no missing meshes/materials; four grids with one tower each; original edits saved and original scene closed to avoid overlap; preview artifacts/TowerExposeOrganized.png.");
        }
        catch(Exception ex){File.WriteAllText(".validation/tower-art-validation.result",ex.ToString());Debug.LogException(ex);}
    }
    static void EnsureFolder(string path)
    {
        if(AssetDatabase.IsValidFolder(path))return;
        string parent=Path.GetDirectoryName(path).Replace('\\','/');EnsureFolder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
    }
    public static void CreateExposeCopy()
    {
        const string source="Assets/ValleyTD/Shared/Towers/Art Review/TowerExpose.unity",output="Assets/ValleyTD/Shared/Towers/Art Review/TowerExpose_Organized.unity";
        var original=SceneManager.GetSceneByPath(source);
        if(original.IsValid()&&original.isLoaded)
        {
            // Save a copy, including the user's unsaved in-memory setup. Leave the original untouched.
            if(!EditorSceneManager.SaveScene(original,output,true))throw new IOException("Could not snapshot TowerExpose.");
        }
        else if(!File.Exists(output)&&!AssetDatabase.CopyAsset(source,output))throw new IOException("Could not copy TowerExpose.");
        var scene=SceneManager.GetSceneByPath(output);
        if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene(output,OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var maps=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<HexMap>(true)).ToArray();
        var first=maps.FirstOrDefault();
        if(first==null){var go=new GameObject("Justicars");SceneManager.MoveGameObjectToScene(go,scene);first=go.AddComponent<HexMap>();}
        Configure(first,true);first.name="Justicars";
        var tilePrefab=AssetDatabase.LoadAssetAtPath<HexTile>("Assets/ValleyTD/Shared/Map/Prefabs/HexTile.prefab");
        var names=new[]{"Justicars","Wildfang","Runekeepers","Sporeborn"};
        var kinds=new[]{TowerKind.JusticarWatchtower,TowerKind.Wildfang,TowerKind.Runekeeper,TowerKind.Sporeborn};
        first.TryGetWorldBounds(out var firstBounds);Vector3 origin=first.transform.position;
        float dx=Mathf.Max(14,firstBounds.size.x+5),dz=Mathf.Max(12,firstBounds.size.z+5);
        int towerCount=0;
        for(int i=0;i<4;i++)
        {
            var map=i==0?first:maps.FirstOrDefault(m=>m.name==names[i]);
            if(map==null){var go=new GameObject(names[i]);SceneManager.MoveGameObjectToScene(go,scene);map=go.AddComponent<HexMap>();Configure(map,true);}
            map.transform.position=origin+new Vector3((i%2)*dx,0,-(i/2)*dz);
            var tiles=map.GetComponentsInChildren<HexTile>();
            if(tiles.Length==0)throw new InvalidOperationException("Empty trait grid: "+names[i]);
            var prefab=TowerProgressionAsset.Load().Forms.First(f=>f.CreateDefinition().kind==kinds[i]).Prefab;
            if(prefab==null)throw new InvalidOperationException("Missing base prefab for "+names[i]);
            foreach(var oldTower in map.GetComponentsInChildren<ModularTower>())
                if(!oldTower.TryGetComponent<TowerIdentity>(out var identity)||identity.Kind!=kinds[i])Undo.DestroyObjectImmediate(oldTower.gameObject);
            var existing=map.GetComponentsInChildren<TowerIdentity>().FirstOrDefault(t=>t.Kind==kinds[i]);
            if(existing==null)
            {
                var center=tiles.OrderBy(t=>(t.transform.position-(map.TryGetWorldBounds(out var b)?b.center:map.transform.position)).sqrMagnitude).First(t=>t.TowerSlot!=null&&t.TowerSlot.Tower==null&&!t.IsRiver);
                var settings=new SerializedObject(center);settings.FindProperty("height").floatValue=2;settings.ApplyModifiedProperties();center.SendMessage("Update");
                var tower=(GameObject)PrefabUtility.InstantiatePrefab(prefab,center.TowerSlot.transform);tower.name=names[i]+" — "+prefab.name;tower.transform.localPosition=Vector3.zero;
                center.SendMessage("Update");
            }
            var label=map.transform.Find("Trait Label");
            if(label==null){var go=new GameObject("Trait Label",typeof(TextMesh));label=go.transform;label.SetParent(map.transform,false);}
            map.TryGetWorldBounds(out var bounds);label.position=new Vector3(bounds.center.x,bounds.max.y+.05f,bounds.min.z-1.3f);label.rotation=Quaternion.Euler(90,0,0);
            var text=label.GetComponent<TextMesh>();text.text=names[i].ToUpperInvariant();text.fontSize=64;text.characterSize=.075f;text.anchor=TextAnchor.MiddleCenter;text.color=TowerPresentation.TraitColour(i);
            towerCount+=map.GetComponentsInChildren<TowerIdentity>().Count(t=>t.Kind==kinds[i]);
        }
        var allBounds=firstBounds;
        foreach(var map in scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<HexMap>()))if(map.TryGetWorldBounds(out var b))allBounds.Encapsulate(b);
        var camera=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()).FirstOrDefault();
        if(camera!=null){camera.transform.position=allBounds.center+new Vector3(0,35,-24);camera.transform.LookAt(allBounds.center);camera.orthographic=true;camera.orthographicSize=Mathf.Max(allBounds.size.z*.7f,allBounds.size.x*.45f)+4;}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        // Do not put gameplay runtime into this display scene. Keep the original scene loaded as authored.
        File.WriteAllText(Result,"OK: "+output+"; four trait grids; "+towerCount+" base tower identities. Original scene retained. All moved GUIDs preserved.");
        Debug.Log("TOWER_ART_WORKSPACE_OK "+File.ReadAllText(Result));
    }
    static void Configure(HexMap map,bool newMap)
    {
        var settings=new SerializedObject(map);settings.FindProperty("tilePrefab").objectReferenceValue=AssetDatabase.LoadAssetAtPath<HexTile>("Assets/ValleyTD/Shared/Map/Prefabs/HexTile.prefab");
        if(newMap||map.GetComponentsInChildren<HexTile>().Length==0){settings.FindProperty("columns").intValue=6;settings.FindProperty("rows").intValue=5;}
        settings.ApplyModifiedProperties();map.BuildGrid();
    }
}
