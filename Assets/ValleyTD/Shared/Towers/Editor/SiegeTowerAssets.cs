using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ValleyTD.Match;

/// <summary>Reproducible, native low-poly models. Does not modify the existing tower assets.</summary>
public static class SiegeTowerAssets
{
    private const string Root="Assets/ValleyTD/Shared/Towers/Siege";
    private static Material stone,wood,iron,rope,bore;
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory("Assets/ValleyTD/Shared/Resources/Towers");AssetDatabase.Refresh();
        stone=Material("Stone",new Color(.43f,.46f,.45f));wood=Material("Oak",new Color(.32f,.18f,.085f));
        iron=Material("Iron",new Color(.14f,.17f,.19f),.55f);rope=Material("Rope",new Color(.57f,.48f,.32f));bore=Material("Bore",new Color(.025f,.03f,.035f));
        var scene=EditorSceneManager.NewPreviewScene();
        try{Create(TowerKind.Cannon,scene);Create(TowerKind.Ballista,scene);AssetDatabase.SaveAssets();Debug.Log("SIEGE_TOWERS_READY cannon,ballista");}
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
    private static Material Material(string name,Color color,float metallic=0)
    {
        string path=Root+"/Materials/"+name+".mat";var value=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(value!=null)return value;
        value=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};value.SetColor("_BaseColor",color);value.SetFloat("_Metallic",metallic);value.SetFloat("_Smoothness",.18f);AssetDatabase.CreateAsset(value,path);return value;
    }
    private static void Create(TowerKind kind,Scene scene)
    {
        string name=kind+"Tower",path="Assets/ValleyTD/Shared/Resources/Towers/"+name+".prefab";
        // Preserve deliberate manual prefab edits on subsequent imports.
        if(File.Exists(path)&&!Array.Exists(Environment.GetCommandLineArgs(),a=>a=="--rebuild-siege-towers"))return;
        var root=new GameObject(name);SceneManager.MoveGameObjectToScene(root,scene);
        var body=new GameObject("Tower Parts").transform;body.SetParent(root.transform,false);
        Part(body,"Footing",PrimitiveType.Cylinder,new Vector3(0,.08f,0),new Vector3(.94f,.08f,.94f),stone);
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.PI/4;var block=Part(body,"Foundation stone",PrimitiveType.Cube,new Vector3(Mathf.Sin(angle)*.32f,.2f,Mathf.Cos(angle)*.32f),new Vector3(.29f,.2f,.21f),stone);
            block.localRotation=Quaternion.Euler(0,i*45,0);
        }
        for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
        {
            Part(body,"Oak upright",PrimitiveType.Cube,new Vector3(x*.25f,.59f,z*.25f),new Vector3(.16f,.73f,.16f),wood);
            Part(body,"Iron collar",PrimitiveType.Cube,new Vector3(x*.25f,.4f,z*.25f),new Vector3(.175f,.065f,.175f),iron);
        }
        Part(body,"Lower platform",PrimitiveType.Cube,new Vector3(0,.32f,0),new Vector3(.68f,.1f,.68f),wood);
        for(int i=0;i<5;i++)Part(body,"Deck plank",PrimitiveType.Cube,new Vector3((i-2)*.15f,.95f,0),new Vector3(.14f,.12f,.76f),wood);
        Link(body,"Front brace",new Vector3(-.25f,.4f,-.335f),new Vector3(.25f,.87f,-.335f),.07f,iron);
        var pivot=new GameObject("Weapon Pivot").transform;pivot.SetParent(body,false);pivot.localPosition=Vector3.up*(kind==TowerKind.Cannon?1.12f:1.2f);
        if(kind==TowerKind.Cannon)Cannon(pivot);else Ballista(pivot);
        var socket=new GameObject("Muzzle").transform;socket.SetParent(pivot,false);socket.localPosition=Vector3.forward*.5f;
        var tower=root.AddComponent<ModularTower>();var settings=new SerializedObject(tower);settings.FindProperty("generatedRoot").objectReferenceValue=body;settings.FindProperty("occupantSocket").objectReferenceValue=socket;settings.ApplyModifiedPropertiesWithoutUndo();
        var identity=root.AddComponent<TowerIdentity>();settings=new SerializedObject(identity);settings.FindProperty("kind").enumValueIndex=(int)kind;settings.ApplyModifiedPropertiesWithoutUndo();
        var weapon=root.AddComponent<TowerWeaponView>();settings=new SerializedObject(weapon);settings.FindProperty("weaponPivot").objectReferenceValue=pivot;settings.ApplyModifiedPropertiesWithoutUndo();
        var collider=root.AddComponent<CapsuleCollider>();collider.center=Vector3.up*.65f;collider.height=1.45f;collider.radius=.44f;
        if(PrefabUtility.SaveAsPrefabAsset(root,path)==null)throw new InvalidOperationException("Could not save "+path);
    }
    private static void Cannon(Transform pivot)
    {
        Part(pivot,"Carriage",PrimitiveType.Cube,new Vector3(0,-.08f,-.04f),new Vector3(.48f,.18f,.42f),wood);
        for(int side=-1;side<=1;side+=2)
        {
            var wheel=Part(pivot,"Trunnion",PrimitiveType.Cylinder,new Vector3(side*.25f,0,0),new Vector3(.23f,.06f,.23f),iron);wheel.localRotation=Quaternion.Euler(0,0,90);
        }
        var barrel=new GameObject("Hollow iron barrel").transform;barrel.SetParent(pivot,false);barrel.localRotation=Quaternion.Euler(-8,0,0);
        string meshPath=Root+"/CannonBarrel.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if(mesh==null){mesh=BarrelMesh();AssetDatabase.CreateAsset(mesh,meshPath);}
        barrel.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;barrel.gameObject.AddComponent<MeshRenderer>().sharedMaterial=iron;
        var plug=Part(barrel,"Dark bore",PrimitiveType.Cylinder,new Vector3(0,0,.08f),new Vector3(.255f,.01f,.255f),bore);plug.localRotation=Quaternion.Euler(90,0,0);
        Part(barrel,"Breech",PrimitiveType.Sphere,new Vector3(0,0,-.27f),new Vector3(.31f,.31f,.2f),iron);
        for(int i=0;i<3;i++)Part(pivot,"Stored cannonball",PrimitiveType.Sphere,new Vector3((i-1)*.16f,-.13f,-.32f),Vector3.one*.14f,iron);
    }
    private static void Ballista(Transform pivot)
    {
        Part(pivot,"Stock",PrimitiveType.Cube,new Vector3(0,0,-.02f),new Vector3(.14f,.13f,.88f),wood);
        Part(pivot,"Rail",PrimitiveType.Cube,new Vector3(0,.07f,-.02f),new Vector3(.07f,.035f,.85f),iron);
        for(int side=-1;side<=1;side+=2)
        {
            Link(pivot,"Bow inner",new Vector3(0,0,.18f),new Vector3(side*.34f,0,.28f),.075f,wood);
            Link(pivot,"Bow outer",new Vector3(side*.34f,0,.28f),new Vector3(side*.58f,0,.1f),.065f,wood);
            Link(pivot,"String",new Vector3(side*.58f,0,.1f),new Vector3(0,0,-.31f),.018f,rope);
            Part(pivot,"Iron bow tip",PrimitiveType.Cube,new Vector3(side*.57f,0,.1f),new Vector3(.085f,.085f,.1f),iron);
        }
        Link(pivot,"Loaded bolt",new Vector3(0,.12f,-.36f),new Vector3(0,.12f,.44f),.028f,wood);
        var head=Part(pivot,"Bolt head",PrimitiveType.Cube,new Vector3(0,.12f,.43f),new Vector3(.065f,.035f,.16f),iron);head.localRotation=Quaternion.Euler(0,45,0);
        Part(pivot,"Winding drum",PrimitiveType.Cylinder,new Vector3(0,-.1f,-.28f),new Vector3(.22f,.06f,.22f),iron);
    }
    private static Transform Part(Transform parent,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
    {
        var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;
    }
    private static void Link(Transform parent,string name,Vector3 a,Vector3 b,float width,Material material)
    {
        var part=Part(parent,name,PrimitiveType.Cube,(a+b)*.5f,new Vector3(width,width,(b-a).magnitude),material);part.localRotation=Quaternion.LookRotation(b-a);
    }
    private static Mesh BarrelMesh()
    {
        const int sides=12;var vertices=new Vector3[sides*4];var triangles=new int[sides*24];int t=0;
        for(int ring=0;ring<4;ring++)for(int i=0;i<sides;i++)
        {
            float angle=i*Mathf.PI*2/sides;float radius=ring==0?.15f:ring==1?.21f:.13f;float z=ring==0?-.27f:ring==3?.08f:.49f;
            vertices[ring*sides+i]=new Vector3(Mathf.Sin(angle)*radius,Mathf.Cos(angle)*radius,z);
        }
        for(int ring=0;ring<4;ring++)for(int i=0;i<sides;i++)
        {
            int a=ring*sides+i,b=ring*sides+(i+1)%sides,c=((ring+1)%4)*sides+i,d=((ring+1)%4)*sides+(i+1)%sides;
            triangles[t++]=a;triangles[t++]=c;triangles[t++]=b;triangles[t++]=b;triangles[t++]=c;triangles[t++]=d;
        }
        var mesh=new Mesh{name="Twelve-sided hollow cannon barrel"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
}
