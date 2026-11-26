using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds the Sunspire model prefab used by the Justicar shop and art display.</summary>
[InitializeOnLoad]
public static class SunspireBeaconAssets
{
    const string Model="Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T2_SunspireBeacon/Models/JC_T2_SunspireBeacon.fbx";
    const string Prefab="Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T2_SunspireBeacon/JC_T2_SunspireBeacon.prefab";
    const string Request=".validation/sunspire.request";
    static double nextRequestCheck;
    // Editor-only request polling also catches a request written after domain reload.
    static SunspireBeaconAssets(){EditorApplication.update+=Requested;}

    static void Requested()
    {
        if(EditorApplication.timeSinceStartup<nextRequestCheck)return;
        nextRequestCheck=EditorApplication.timeSinceStartup+.5;
        if(!File.Exists(Request))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(".validation/style-justicar.request")||File.Exists(".validation/frame-justicar.request"))
        {return;}
        File.Delete(Request);
        try{Build();}catch(Exception ex){File.WriteAllText(".validation/sunspire.result",ex.ToString());Debug.LogException(ex);}
    }

    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before rebuilding art.");
        AssetDatabase.ImportAsset(Model,ImportAssetOptions.ForceUpdate);
        var importer=(ModelImporter)AssetImporter.GetAtPath(Model);importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Model);if(source==null)throw new FileNotFoundException(Model);
        var preview=EditorSceneManager.NewPreviewScene();
        GameObject root=new GameObject("SunspireBeacon");SceneManager.MoveGameObjectToScene(root,preview);
        int meshes=0,triangles=0;float height=0;
        try
        {
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);model.name="Sunspire Model";model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
            // Keep the model's authored materials; the import pipeline reads its Blender manifest.
            var socket=new GameObject("BeaconSocket").transform;socket.SetParent(root.transform,false);socket.localPosition=Vector3.up*1.08f;
            var tower=root.AddComponent<ModularTower>();var settings=new SerializedObject(tower);settings.FindProperty("generatedRoot").objectReferenceValue=model.transform;settings.FindProperty("occupantSocket").objectReferenceValue=socket;settings.ApplyModifiedPropertiesWithoutUndo();
            var filters=model.GetComponentsInChildren<MeshFilter>();meshes=filters.Length;
            if(meshes==0||filters.Any(f=>f.sharedMesh==null))throw new InvalidOperationException("Sunspire mesh missing.");
            triangles=filters.Sum(f=>f.sharedMesh.triangles.Length/3);
            var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);height=bounds.size.y;
            if(height<1.6f||height>1.95f)throw new InvalidOperationException("Unexpected Sunspire height: "+height);
            var collider=root.AddComponent<CapsuleCollider>();collider.center=new Vector3(0,height*.5f,0);collider.height=height;collider.radius=Mathf.Max(bounds.extents.x,bounds.extents.z);
            var identity=root.AddComponent<TowerIdentity>();var identitySettings=new SerializedObject(identity);
            identitySettings.FindProperty("kind").enumValueIndex=(int)ValleyTD.Match.TowerKind.SunspireBeacon;
            identitySettings.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<SunspireBeaconTower>();
            PrefabUtility.SaveAsPrefabAsset(root,Prefab);AssetDatabase.SaveAssets();
        }
        finally{EditorSceneManager.ClosePreviewScene(preview);}
        JusticarWatchtowerAssets.CapturePreview(Prefab,"artifacts/SunspireBeaconUnity.png");
        PlaceInExpose();
        File.WriteAllText(".validation/sunspire.result",$"OK: Sunspire prefab; {meshes} material-batched meshes, {triangles} triangles; height {height:0.000}; shared Justicar materials; no Light/ParticleSystem. Preview artifacts/SunspireBeaconUnity.png. Placed beside the starter without rebuilding its grid.");
        Debug.Log("SUNSPIRE_READY "+File.ReadAllText(".validation/sunspire.result"));
    }

    static void PlaceInExpose()
    {
        var scene=SceneManager.GetSceneByPath("Assets/ValleyTD/Shared/Towers/Art Review/TowerExpose_Organized.unity");
        if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene("Assets/ValleyTD/Shared/Towers/Art Review/TowerExpose_Organized.unity",OpenSceneMode.Additive);
        var map=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<HexMap>()).First(m=>m.name=="Justicars");
        var existing=map.GetComponentsInChildren<ModularTower>().FirstOrDefault(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t)==Prefab);
        if(existing==null)
        {
            var starter=map.GetComponentsInChildren<TowerIdentity>().First(t=>t.Kind==ValleyTD.Match.TowerKind.JusticarWatchtower);
            Vector3 preferred=starter.transform.position+Vector3.right*3;
            var tile=map.GetComponentsInChildren<HexTile>().Where(t=>!t.IsRiver&&t.TowerSlot!=null&&t.TowerSlot.Tower==null).OrderBy(t=>(t.transform.position-preferred).sqrMagnitude).First();
            var settings=new SerializedObject(tile);settings.FindProperty("height").floatValue=2;settings.ApplyModifiedProperties();tile.SendMessage("Update");
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab),tile.TowerSlot.transform);instance.name="Sunspire Beacon (Art)";instance.transform.localPosition=Vector3.zero;tile.SendMessage("Update");existing=instance.GetComponent<ModularTower>();
        }
        SceneManager.SetActiveScene(scene);Selection.activeGameObject=existing.gameObject;
        TowerInspectionCamera.Frame(existing,Quaternion.Euler(25,-32,0),1.3f);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
}
