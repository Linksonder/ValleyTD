using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;
using ValleyTD.Towers;

public static class JusticarPrototypeAssets
{
    private const string Root="Assets/ValleyTD/Shared/Resources/Towers/Justicars";
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        Directory.CreateDirectory(Root);AssetDatabase.Refresh();
        var stone=Material("Stone",new Color(.55f,.58f,.6f));var blue=Material("Blue",new Color(.12f,.28f,.48f));var light=Material("Light",new Color(1,.83f,.45f));
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var entries=TowerProgressionSettings.Defaults().Select(data=>
            {
                string prefabPath="Assets/ValleyTD/Shared/Resources/"+data.prefabResource+".prefab";
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if(prefab==null)
                {
                    var root=new GameObject(data.name);SceneManager.MoveGameObjectToScene(root,scene);
                    var body=new GameObject("Prototype Parts").transform;body.SetParent(root.transform,false);
                    Part(body,PrimitiveType.Cylinder,new Vector3(0,.12f,0),new Vector3(.82f,.12f,.82f),stone);
                    Part(body,PrimitiveType.Cylinder,new Vector3(0,.5f,0),new Vector3(.52f,.32f,.52f),stone);
                    Part(body,PrimitiveType.Cylinder,new Vector3(0,.81f,0),new Vector3(.7f,.07f,.7f),blue);
                    var crystal=Part(body,PrimitiveType.Cube,new Vector3(0,1.1f,0),new Vector3(.23f,.32f,.23f),light);crystal.localRotation=Quaternion.Euler(0,45,45);
                    if(data.kind==TowerKind.SunArbalest)Part(body,PrimitiveType.Cube,new Vector3(0,1.05f,0),new Vector3(.72f,.08f,.1f),blue);
                    if(data.kind==TowerKind.VotiveChapel)for(int x=-1;x<=1;x+=2)Part(body,PrimitiveType.Cube,new Vector3(x*.3f,.58f,0),new Vector3(.1f,.8f,.12f),stone);
                    var socket=new GameObject("Muzzle").transform;socket.SetParent(body,false);socket.localPosition=Vector3.up*1.1f;
                    var tower=root.AddComponent<ModularTower>();var setup=new SerializedObject(tower);setup.FindProperty("generatedRoot").objectReferenceValue=body;setup.FindProperty("occupantSocket").objectReferenceValue=socket;setup.ApplyModifiedPropertiesWithoutUndo();
                    var identity=root.AddComponent<TowerIdentity>();setup=new SerializedObject(identity);setup.FindProperty("kind").enumValueIndex=(int)data.kind;setup.ApplyModifiedPropertiesWithoutUndo();
                    var floating=root.AddComponent<FloatingCrystal>();setup=new SerializedObject(floating);setup.FindProperty("crystal").objectReferenceValue=crystal;setup.FindProperty("bobHeight").floatValue=.04f;setup.ApplyModifiedPropertiesWithoutUndo();
                    var collider=root.AddComponent<CapsuleCollider>();collider.center=Vector3.up*.6f;collider.height=1.3f;collider.radius=.4f;
                    prefab=PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
                }
                string path=Root+"/"+data.id+".asset";var form=AssetDatabase.LoadAssetAtPath<TowerFormAsset>(path);
                if(form==null){form=ScriptableObject.CreateInstance<TowerFormAsset>();form.Configure(data,prefab);AssetDatabase.CreateAsset(form,path);}return form;
            }).ToArray();
            var progression=AssetDatabase.LoadAssetAtPath<TowerProgressionAsset>(Root+"/Progression.asset");
            if(progression==null){progression=ScriptableObject.CreateInstance<TowerProgressionAsset>();progression.Configure(entries);AssetDatabase.CreateAsset(progression,Root+"/Progression.asset");}
            progression.CreateSettings();AssetDatabase.SaveAssets();Debug.Log("JUSTICAR_PROTOTYPES_READY three forms, preserved existing definitions");
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
    private static Material Material(string name,Color color)
    {
        string path=Root+"/"+name+".mat";var result=AssetDatabase.LoadAssetAtPath<Material>(path);if(result!=null)return result;
        result=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};result.SetColor("_BaseColor",color);result.SetFloat("_Smoothness",.15f);AssetDatabase.CreateAsset(result,path);return result;
    }
    private static Transform Part(Transform parent,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(type);go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
    }
}

/// <summary>Creates the playable 3 x 7 roster using the three established art styles.</summary>
public static class SevenTowerRosterAssets
{
    public static void Build()
    {
        const string root="Assets/ValleyTD/Shared/Resources/Towers/Roster";Directory.CreateDirectory(root+"/Definitions");Directory.CreateDirectory("Assets/ValleyTD/Shared/Towers/Roster");AssetDatabase.Refresh();
        var source=new[]{AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/Legacy/JC_T1_Watchtower_StylizedTower_Legacy.prefab"),ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/WildfangTower"),ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/RunekeeperTower")};
        var gold=AssetDatabase.LoadAssetAtPath<Material>("Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_Gold.mat");
        if(gold==null){gold=new Material(Resources.Load<Material>("GameplayUnlit")){name="Paladin Gold",enableInstancing=true};gold.SetColor("_BaseColor",new Color(.95f,.65f,.12f));AssetDatabase.CreateAsset(gold,"Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_Gold.mat");}
        var blue=AssetDatabase.LoadAssetAtPath<Material>("Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_Blue.mat");
        if(blue==null){blue=new Material(gold){name="Paladin Royal Blue"};blue.SetColor("_BaseColor",new Color(.055f,.2f,.75f));AssetDatabase.CreateAsset(blue,"Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_Blue.mat");}
        var banner=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_Banner.asset");
        if(banner==null){banner=new Mesh{name="Paladin swallowtail banner"};banner.vertices=new[]{new Vector3(-.14f,.2f,0),new Vector3(.14f,.2f,0),new Vector3(.14f,-.2f,0),new Vector3(0,-.12f,0),new Vector3(-.14f,-.2f,0)};banner.triangles=new[]{0,1,3,1,2,3,0,3,4,3,1,0,3,2,1,4,3,0};banner.RecalculateNormals();banner.RecalculateBounds();AssetDatabase.CreateAsset(banner,"Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_Banner.asset");}
        var ring=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_GoldBand.asset");
        if(ring==null){ring=Ring();AssetDatabase.CreateAsset(ring,"Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/JC_Shared_GoldBand.asset");}
        var forms=new System.Collections.Generic.List<TowerFormAsset>();var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            foreach(var data in TowerProgressionSettings.Defaults())
            {
                if(data.kind==TowerKind.FangBallista||data.kind==TowerKind.FalconRoost)
                {
                    string wildfangPath="Assets/ValleyTD/Shared/Towers/WF_Wildfang/"+data.kind+"/"+data.kind+".prefab";
                    var wildfangPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(wildfangPath);
                    if(wildfangPrefab==null)throw new System.InvalidOperationException("Build "+data.kind+" before rebuilding the roster.");
                    string wildfangDefinition=root+"/Definitions/"+data.id+".asset";
                    var wildfangForm=AssetDatabase.LoadAssetAtPath<TowerFormAsset>(wildfangDefinition);
                    if(wildfangForm==null){wildfangForm=ScriptableObject.CreateInstance<TowerFormAsset>();AssetDatabase.CreateAsset(wildfangForm,wildfangDefinition);}
                    wildfangForm.Configure(data,wildfangPrefab);EditorUtility.SetDirty(wildfangForm);forms.Add(wildfangForm);
                    continue;
                }
                var model=Object.Instantiate(source[data.trait]);SceneManager.MoveGameObjectToScene(model,scene);model.name=data.name;
                try
                {
                    var identity=model.GetComponent<TowerIdentity>()??model.AddComponent<TowerIdentity>();var serialized=new SerializedObject(identity);serialized.FindProperty("kind").intValue=(int)data.kind;serialized.ApplyModifiedPropertiesWithoutUndo();
                    if(data.trait==0)
                    {
                        var regalia=new GameObject("Paladin Regalia").transform;regalia.SetParent(model.transform,false);var scale=model.transform.localScale;regalia.localScale=new Vector3(1/scale.x,1/scale.y,1/scale.z);
                        Decor(regalia,"Banner Gold Border",banner,gold,new Vector3(0,.7f,-.486f)).localScale=Vector3.one*1.1f;
                        Decor(regalia,"Royal Blue Banner",banner,blue,new Vector3(0,.7f,-.49f));
                        Decor(regalia,"Golden Battlement Band",ring,gold,new Vector3(0,1.02f,0)).localScale=new Vector3(1.4f,1,1.4f);
                        var crest=GameObject.CreatePrimitive(PrimitiveType.Cube);crest.name="Golden Sun Emblem";crest.transform.SetParent(regalia,false);crest.transform.localPosition=new Vector3(0,.72f,-.5f);crest.transform.localScale=new Vector3(.085f,.085f,.015f);crest.transform.localRotation=Quaternion.Euler(0,0,45);Object.DestroyImmediate(crest.GetComponent<Collider>());crest.GetComponent<Renderer>().sharedMaterial=gold;
                    }
                    string prefabPath="Assets/ValleyTD/Shared/Resources/"+data.prefabResource+".prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(model,prefabPath);
                    string path=root+"/Definitions/"+data.id+".asset";var asset=AssetDatabase.LoadAssetAtPath<TowerFormAsset>(path);
                    if(asset==null){asset=ScriptableObject.CreateInstance<TowerFormAsset>();AssetDatabase.CreateAsset(asset,path);}asset.Configure(data,prefab);EditorUtility.SetDirty(asset);forms.Add(asset);
                }
                finally{Object.DestroyImmediate(model);}
            }
            var progression=TowerProgressionAsset.Load();progression.Configure(forms.ToArray());EditorUtility.SetDirty(progression);progression.CreateSettings();AssetDatabase.SaveAssets();
            TowerIconAssets.Build();
            Debug.Log("TOWER_ROSTER_READY 21 towers; 2/3/2 per trait; affinity 0/10/30");
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
    private static Transform Decor(Transform parent,string name,Mesh mesh,Material material,Vector3 position)
    {var item=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));item.transform.SetParent(parent,false);item.transform.localPosition=position;item.GetComponent<MeshFilter>().sharedMesh=mesh;item.GetComponent<MeshRenderer>().sharedMaterial=material;return item.transform;}
    private static Mesh Ring()
    {
        var vertices=new System.Collections.Generic.List<Vector3>();var triangles=new System.Collections.Generic.List<int>();
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;int n=vertices.Count;
            vertices.Add(new Vector3(Mathf.Sin(a)*.365f,-.018f,Mathf.Cos(a)*.365f));vertices.Add(new Vector3(Mathf.Sin(b)*.365f,-.018f,Mathf.Cos(b)*.365f));vertices.Add(new Vector3(Mathf.Sin(b)*.365f,.018f,Mathf.Cos(b)*.365f));vertices.Add(new Vector3(Mathf.Sin(a)*.365f,.018f,Mathf.Cos(a)*.365f));
            triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        var mesh=new Mesh{name="Paladin gold trim"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    public static void BuildAndExit(){Build();EditorApplication.Exit(0);}
}
