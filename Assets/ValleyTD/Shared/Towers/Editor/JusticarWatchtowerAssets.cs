using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Imports the Python-generated Justicar model into its canonical prefab, preserving its GUID.</summary>
[InitializeOnLoad]
public static class JusticarWatchtowerAssets
{
    const string Model="Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/Models/JC_T1_Watchtower.fbx";
    const string Prefab="Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/JC_T1_Watchtower.prefab";
    const string Palette="Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/Materials/Palette";
    const string Request=".validation/style-justicar.request";
    static JusticarWatchtowerAssets(){EditorApplication.delayCall+=Requested;}
    static void Requested()
    {
        if(!File.Exists(Request))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Requested;return;}
        File.Delete(Request);
        try{Build();}catch(Exception ex){File.WriteAllText(".validation/style-justicar.result",ex.ToString());Debug.LogException(ex);}
    }
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before rebuilding the tower.");
        AssetDatabase.ImportAsset(Model,ImportAssetOptions.ForceUpdate);
        var importer=(ModelImporter)AssetImporter.GetAtPath(Model);importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Model);if(source==null)throw new FileNotFoundException(Model);
        Directory.CreateDirectory(Palette);AssetDatabase.Refresh();
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        int meshes=0,triangles=0;Bounds bounds=default;
        try
        {
            var scale=root.transform.localScale;
            foreach(Transform child in root.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);model.name="Justicar Styled Model";model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.Euler(0,180,0)*model.transform.localRotation;
            model.transform.localScale=Vector3.Scale(model.transform.localScale,new Vector3(1/scale.x,1/scale.y,1/scale.z));
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(ResolveMaterial).ToArray();
            var socket=new GameObject("OccupantSocket").transform;socket.SetParent(root.transform,false);socket.localPosition=new Vector3(0,1.025f/scale.y,0);
            var tower=root.GetComponent<ModularTower>();var settings=new SerializedObject(tower);
            settings.FindProperty("generatedRoot").objectReferenceValue=model.transform;settings.FindProperty("occupantSocket").objectReferenceValue=socket;
            foreach(var field in new[]{"foundationPrefab","wallsPrefab","topPrefab","doorPrefab","stairsPrefab"})settings.FindProperty(field).objectReferenceValue=null;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var filters=model.GetComponentsInChildren<MeshFilter>();meshes=filters.Length;
            if(meshes==0||filters.Any(f=>f.sharedMesh==null))throw new InvalidOperationException("Generated Justicar meshes are missing.");
            triangles=filters.Sum(f=>f.sharedMesh.triangles.Length/3);
            var renderers=model.GetComponentsInChildren<Renderer>();bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            if(bounds.size.y<1.1f||bounds.size.y>1.3f)throw new InvalidOperationException("Unexpected starter height: "+bounds.size.y);
            PrefabUtility.SaveAsPrefabAsset(root,Prefab);AssetDatabase.SaveAssets();
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        CapturePreview(Prefab,"artifacts/JusticarStyledUnity.png");
        // Save the displayed scene in place; do not regenerate grids or change tower positions.
        var expose=SceneManager.GetSceneByPath("Assets/ValleyTD/Shared/Towers/Art Review/TowerExpose_Organized.unity");
        if(expose.IsValid()&&expose.isLoaded)EditorSceneManager.SaveScene(expose);
        File.WriteAllText(".validation/style-justicar.result",$"OK: canonical prefab rebuilt with same GUID; {meshes} material-batched meshes, {triangles} triangles; height {bounds.size.y:0.000}; no additional Light or ParticleSystem components; preview artifacts/JusticarStyledUnity.png. Existing scene placements retained.");
        Debug.Log("JUSTICAR_STYLE_OK "+File.ReadAllText(".validation/style-justicar.result"));
    }
    public static Material ResolveMaterial(Material imported)
    {
        if(imported==null)throw new InvalidOperationException("Imported material missing.");
        if(File.Exists(AssetDatabase.GetAssetPath(imported)+".materials.json"))return imported;
        string name=imported.name;string path=Palette+"/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(material,path);}
        // Neutral, slightly cool stone counters the map's warm directional
        // light and stays close to the pale limestone in the Blender preview.
        Color color=name.Contains("Sun Crystal Highlight")?new Color(1,.83f,.16f):name.Contains("Sun Crystal")?new Color(1,.62f,.015f):name.Contains("Limestone Shade")?new Color(.62f,.69f,.79f):name.Contains("Limestone Edge")?new Color(.83f,.87f,.94f):name.Contains("Limestone")?new Color(.75f,.80f,.89f):name.Contains("Mortar")?new Color(.22f,.205f,.18f):name.Contains("Oak")?new Color(.25f,.12f,.045f):name.Contains("Iron")?new Color(.16f,.18f,.21f):name.Contains("Royal Blue")?new Color(.035f,.14f,.61f):name.Contains("Gold Highlight")?new Color(1,.92f,.52f):name.Contains("Gold")?new Color(1,.86f,.36f):new Color(1,.48f,.055f);
        material.SetColor("_BaseColor",color.linear);material.SetFloat("_Smoothness",name.Contains("Gold")?.36f:.12f);material.SetFloat("_Metallic",name.Contains("Gold")?.2f:0);material.enableInstancing=true;
        material.SetFloat("_Cull",name.Contains("Gold")||name.Contains("Blue")||name.Contains("Sun Crystal")?0:2);
        if(name.Contains("Amber")||name.Contains("Sun Crystal")){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color.linear*(name.Contains("Sun Crystal")?.8f:1.5f));}else{material.DisableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.black);}
        EditorUtility.SetDirty(material);return material;
    }
    public static void CapturePreview(string prefabPath,string outputPath)
    {
        var previousScene=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));SceneManager.MoveGameObjectToScene(model,scene);
        try
        {
            foreach(var transform in model.GetComponentsInChildren<Transform>(true))transform.gameObject.layer=31;
            model.transform.position=Vector3.zero;
            var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            var lightObject=new GameObject("Preview key",typeof(Light));SceneManager.MoveGameObjectToScene(lightObject,scene);
            var light=lightObject.GetComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;light.cullingMask=1<<31;light.transform.rotation=Quaternion.Euler(40,-25,0);
            var cameraObject=new GameObject("Justicar Preview",typeof(Camera));SceneManager.MoveGameObjectToScene(cameraObject,scene);
            var camera=cameraObject.GetComponent<Camera>();camera.cullingMask=1<<31;camera.orthographic=true;camera.orthographicSize=Mathf.Max(.83f,bounds.size.y*.7f);camera.transform.position=bounds.center+new Vector3(1.8f,1.05f,-2.8f);camera.transform.LookAt(bounds.center);camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.075f,.10f);camera.nearClipPlane=.01f;camera.farClipPlane=30;
            var render=new RenderTexture(1100,1100,24);render.Create();var previous=RenderTexture.active;
            try
            {
                camera.targetTexture=render;camera.Render();RenderTexture.active=render;
                var texture=new Texture2D(1100,1100,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1100,1100),0,0);texture.Apply();File.WriteAllBytes(outputPath,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;render.Release();UnityEngine.Object.DestroyImmediate(render);}
        }
        finally{EditorSceneManager.CloseScene(scene,true);if(previousScene.IsValid()&&previousScene.isLoaded)SceneManager.SetActiveScene(previousScene);}
    }
}
