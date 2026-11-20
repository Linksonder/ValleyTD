using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;

/// <summary>Small authoring panel for inspecting actual tower prefabs through the Game camera.</summary>
[InitializeOnLoad]
public sealed class TowerInspectionCamera : EditorWindow
{
    float padding=1.3f;
    static TowerInspectionCamera(){EditorApplication.delayCall+=FrameRequested;}
    [MenuItem("Tools/Tower Defense/Tower Viewer")]
    static void Open(){GetWindow<TowerInspectionCamera>("Tower Viewer").Show();}
    [MenuItem("Tools/Tower Defense/View/Frame Selected Tower %&f")]
    static void FrameSelected(){Frame(Selected(),null,1.3f);}
    [MenuItem("GameObject/Tower Defense/Frame in Game Camera",false,20)]
    static void ContextFrame(){FrameSelected();}
    static ModularTower Selected()
    {
        var selected=Selection.activeGameObject;
        return selected!=null?(selected.GetComponentInParent<ModularTower>()??selected.GetComponentInChildren<ModularTower>()):null;
    }
    void OnGUI()
    {
        EditorGUILayout.LabelField("Game camera inspection",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Select a tower and frame it, or jump to a trait. Works in Edit and Play Mode. Ctrl+Alt+F frames the selected tower without changing the viewing angle.",MessageType.Info);
        padding=EditorGUILayout.Slider("Framing margin",padding,1.05f,1.8f);
        using(new EditorGUI.DisabledScope(Selected()==null))
        {
            if(GUILayout.Button("Frame selected tower"))Frame(Selected(),null,padding);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Front"))Frame(Selected(),Quaternion.Euler(15,0,0),padding);
            if(GUILayout.Button("Three-quarter"))Frame(Selected(),Quaternion.Euler(25,-32,0),padding);
            if(GUILayout.Button("Back"))Frame(Selected(),Quaternion.Euler(15,180,0),padding);
            GUILayout.EndHorizontal();
        }
        EditorGUILayout.Space();EditorGUILayout.LabelField("Jump to base tower",EditorStyles.boldLabel);
        foreach(var kind in new[]{TowerKind.JusticarWatchtower,TowerKind.Wildfang,TowerKind.Runekeeper,TowerKind.Sporeborn})
        {
            var tower=InScene(kind);
            using(new EditorGUI.DisabledScope(tower==null))if(GUILayout.Button(TowerPresentation.TraitName(TowerPresentation.Trait(kind)))){Selection.activeGameObject=tower.gameObject;Frame(tower,Quaternion.Euler(25,-32,0),padding);}
        }
        var artTowers=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ModularTower>()).Where(t=>t.GetComponent<TowerIdentity>()==null).ToArray();
        if(artTowers.Length>0)
        {
            EditorGUILayout.Space();EditorGUILayout.LabelField("Art prototypes",EditorStyles.boldLabel);
            foreach(var tower in artTowers)if(GUILayout.Button(tower.name)){Selection.activeGameObject=tower.gameObject;Frame(tower,Quaternion.Euler(25,-32,0),padding);}
        }
    }
    static ModularTower InScene(TowerKind kind)=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<ModularTower>()).FirstOrDefault(t=>TowerIdentity.Read(t)==kind);
    public static void Frame(ModularTower tower,Quaternion? angle,float padding)
    {
        if(tower==null){Debug.LogWarning("Select a placed tower first.");return;}
        var camera=tower.gameObject.scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()).FirstOrDefault(c=>c.CompareTag("MainCamera"))??Camera.main;
        if(camera==null)throw new InvalidOperationException("No scene Game camera found.");
        var renderers=tower.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
        if(renderers.Length==0)throw new InvalidOperationException("Tower has no visible mesh.");
        var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        var facing=Vector3.ProjectOnPlane(tower.transform.forward,Vector3.up).normalized;
        var rotation=angle.HasValue?Quaternion.LookRotation(facing,Vector3.up)*angle.Value:camera.transform.rotation;var inverse=Quaternion.Inverse(rotation);Vector3 extents=Vector3.zero;
        for(int i=0;i<8;i++)
        {
            var corner=new Vector3((i&1)==0?-bounds.extents.x:bounds.extents.x,(i&2)==0?-bounds.extents.y:bounds.extents.y,(i&4)==0?-bounds.extents.z:bounds.extents.z);
            var local=inverse*corner;extents=Vector3.Max(extents,new Vector3(Mathf.Abs(local.x),Mathf.Abs(local.y),Mathf.Abs(local.z)));
        }
        float size=Mathf.Max(extents.y,extents.x/Mathf.Max(.1f,camera.aspect))*padding;
        float distance=camera.orthographic?Mathf.Max(5,extents.z+2):extents.z+size/Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad);
        var position=bounds.center-rotation*Vector3.forward*distance;
        if(!Application.isPlaying)Undo.RecordObjects(new UnityEngine.Object[]{camera,camera.transform},"Frame Tower in Game Camera");
        if(camera.TryGetComponent<MapCameraController>(out var controller))
        {
            controller.SetMap(tower.GetComponentInParent<HexMap>());controller.SetInspectionView(position,rotation,size);
        }
        else{camera.transform.SetPositionAndRotation(position,rotation);camera.orthographicSize=size;}
        camera.nearClipPlane=.03f;camera.farClipPlane=Mathf.Max(camera.farClipPlane,distance+extents.z+5);
        if(!Application.isPlaying)EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
        SceneView.RepaintAll();
    }
    static void FrameRequested()
    {
        const string request=".validation/frame-justicar.request";
        if(!File.Exists(request))return;
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||File.Exists(".validation/style-justicar.request")){EditorApplication.delayCall+=FrameRequested;return;}
        File.Delete(request);
        try
        {
            var tower=InScene(TowerKind.JusticarWatchtower);if(tower==null)throw new InvalidOperationException("No Justicar tower in active scene.");
            Selection.activeGameObject=tower.gameObject;Frame(tower,Quaternion.Euler(25,-32,0),1.3f);
            if(!Application.isPlaying)EditorSceneManager.SaveScene(tower.gameObject.scene);
            var camera=tower.gameObject.scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Camera>()).First(c=>c.CompareTag("MainCamera"));
            var render=new RenderTexture(1280,900,24);render.Create();var previous=RenderTexture.active;var target=camera.targetTexture;
            try
            {
                camera.targetTexture=render;camera.Render();RenderTexture.active=render;
                var texture=new Texture2D(1280,900,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,900),0,0);texture.Apply();File.WriteAllBytes("artifacts/JusticarGameCamera.png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
            }
            finally{camera.targetTexture=target;RenderTexture.active=previous;render.Release();UnityEngine.Object.DestroyImmediate(render);}
            File.WriteAllText(".validation/frame-justicar.result","OK: scene camera framed on Justicar, selection set, placement unchanged, scene saved; artifacts/JusticarGameCamera.png.");
        }
        catch(Exception ex){File.WriteAllText(".validation/frame-justicar.result",ex.ToString());Debug.LogException(ex);}
    }
}
