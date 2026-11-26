using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class SporebornAssets
{
    private const string Folder="Assets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/FX";
    public const string Prefab="Assets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/SB_T1_MushroomTower.prefab";
    public static void Build()
    {
        Directory.CreateDirectory(Folder);Directory.CreateDirectory("Assets/ValleyTD/Shared/Resources/Towers");AssetDatabase.Refresh();
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/Models/SB_T1_MushroomTower.fbx");
        var sporeSource=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/Models/SB_T1_P1_SporeBolt.fbx");
        if(source==null||sporeSource==null)throw new Exception("Sporeborn FBX files are missing.");
        var root=new GameObject("SporebornTower");
        try
        {
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);
            foreach(var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    if(File.Exists(AssetDatabase.GetAssetPath(mats[i])+".materials.json"))continue;
                    string name=mats[i].name;Color color=mats[i].color.gamma;
                    if(name.Contains("Royal Violet"))color=new Color(.52f,.18f,.58f);
                    if(name.Contains("Orchid"))color=new Color(.69f,.29f,.76f);
                    mats[i]=Lit(name.Replace('·','-'),color,name.Contains("Gills")?new Color(1,.42f,.025f)*1.0f:name.Contains("Spores")?new Color(.52f,1,.08f)*2:Color.black);
                    if(name.Contains("Banner")){mats[i].SetFloat("_Cull",0);EditorUtility.SetDirty(mats[i]);}
                }
                renderer.sharedMaterials=mats;
            }
            var socket=new GameObject("SporeEmitter FX").transform;socket.SetParent(root.transform,false);socket.localPosition=new Vector3(.56f,.94f,-.42f);
            var imported=sporeSource.GetComponentInChildren<MeshFilter>();var mesh=new Mesh{name="SporeDrop_Unity_YUp"};
            var matrix=sporeSource.transform.worldToLocalMatrix*imported.transform.localToWorldMatrix;
            mesh.vertices=imported.sharedMesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();mesh.triangles=imported.sharedMesh.triangles;mesh.RecalculateBounds();
            if(mesh.bounds.size.z>mesh.bounds.size.y)mesh.vertices=mesh.vertices.Select(v=>Quaternion.Euler(-90,0,0)*v).ToArray();
            mesh.RecalculateBounds();float normalize=.24f/mesh.bounds.size.y;mesh.vertices=mesh.vertices.Select(v=>v*normalize).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
            string meshPath=Folder+"/SporeDrop.asset";var oldMesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(oldMesh==null)AssetDatabase.CreateAsset(mesh,meshPath);else{EditorUtility.CopySerialized(mesh,oldMesh);UnityEngine.Object.DestroyImmediate(mesh);mesh=oldMesh;}
            var dropMaterial=Lit("Luminous Spore",new Color(.69f,.94f,.16f),new Color(.48f,.85f,.045f)*1.8f);
            var drops=new Transform[3];
            for(int i=0;i<drops.Length;i++)
            {
                var drop=new GameObject("Growing Spore "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));drop.transform.SetParent(root.transform,false);drop.transform.localPosition=new Vector3(.56f+(i-1)*.14f,.94f,-.42f);drop.transform.localScale=Vector3.one*.3f;
                drop.GetComponent<MeshFilter>().sharedMesh=mesh;drop.GetComponent<MeshRenderer>().sharedMaterial=dropMaterial;drop.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;drops[i]=drop.transform;
            }
            var attackMaterial=Lit("Purple Attack Spore",new Color(.57f,.12f,.9f),new Color(.6f,.08f,1)*2);
            var glow=GlowMaterial();var ambient=Particles("Ambient drifting spores",socket,glow,4);var rupture=Particles("Droplet rupture",root.transform,glow,0);var attack=Particles("Attack spores",root.transform,attackMaterial,0);
            var attackMain=attack.main;attackMain.gravityModifier=0;attackMain.startColor=Color.white;attackMain.startSpeed=0;attackMain.startRotation3D=true;
            var attackRenderer=attack.GetComponent<ParticleSystemRenderer>();attackRenderer.renderMode=ParticleSystemRenderMode.Mesh;attackRenderer.mesh=mesh;
            var impactMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/PurpleImpact.mat");if(impactMaterial==null){impactMaterial=new Material(glow);AssetDatabase.CreateAsset(impactMaterial,Folder+"/PurpleImpact.mat");}impactMaterial.SetColor("_BaseColor",new Color(1,.8f,1,1));EditorUtility.SetDirty(impactMaterial);
            var impact=Particles("Purple spores on enemy",root.transform,impactMaterial,0);var impactMain=impact.main;impactMain.startSpeed=new ParticleSystem.MinMaxCurve(.8f,1.4f);impactMain.startSize=new ParticleSystem.MinMaxCurve(.08f,.18f);impactMain.startLifetime=new ParticleSystem.MinMaxCurve(.75f,1.15f);
            var impactColor=impact.colorOverLifetime;var purple=new Gradient();purple.SetKeys(new[]{new GradientColorKey(new Color(.88f,.32f,1),0),new GradientColorKey(new Color(.38f,.08f,.72f),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.7f,.3f),new GradientAlphaKey(0,1)});impactColor.color=purple;impactMain.startColor=Color.white;
            var attackColor=attack.colorOverLifetime;attackColor.enabled=false;
            var effect=root.AddComponent<SporebornEffects>();var setup=new SerializedObject(effect);
            setup.FindProperty("emitter").objectReferenceValue=socket;setup.FindProperty("ambientSpores").objectReferenceValue=ambient;setup.FindProperty("ruptureSpores").objectReferenceValue=rupture;setup.FindProperty("attackSpores").objectReferenceValue=attack;setup.FindProperty("impactSpores").objectReferenceValue=impact;
            var array=setup.FindProperty("droplets");array.arraySize=3;for(int i=0;i<3;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=drops[i];
            var renderers=root.GetComponentsInChildren<Renderer>().Where(r=>r is MeshRenderer).ToArray();array=setup.FindProperty("glowRenderers");array.arraySize=renderers.Length;for(int i=0;i<renderers.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=renderers[i];setup.ApplyModifiedPropertiesWithoutUndo();
            var modular=root.AddComponent<ModularTower>();var modularSetup=new SerializedObject(modular);modularSetup.FindProperty("generatedRoot").objectReferenceValue=model.transform;modularSetup.FindProperty("occupantSocket").objectReferenceValue=socket;modularSetup.ApplyModifiedPropertiesWithoutUndo();
            var identity=root.AddComponent<TowerIdentity>();var identitySetup=new SerializedObject(identity);identitySetup.FindProperty("kind").enumValueIndex=(int)ValleyTD.Match.TowerKind.Sporeborn;identitySetup.ApplyModifiedPropertiesWithoutUndo();
            var collider=root.AddComponent<CapsuleCollider>();collider.center=Vector3.up*.75f;collider.height=1.55f;collider.radius=.48f;
            SporebornWeaponSetup.Configure(root);
            PrefabUtility.SaveAsPrefabAsset(root,Prefab);SporebornGameAssets.Register();AssetDatabase.SaveAssets();Debug.Log("SPOREBORN_ANIMATED_PREFAB_OK "+Prefab);
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    private static Material Lit(string name,Color color,Color emission)
    {
        string path=Folder+"/"+name.Replace('/','-')+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(material,path);}
        material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.15f);material.enableInstancing=true;
        if(emission.maxColorComponent>0){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",emission);}EditorUtility.SetDirty(material);return material;
    }
    private static Material GlowMaterial()
    {
        string path=Folder+"/SporeGlow.png";
        if(!File.Exists(path))
        {
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false);var pixels=new Color[1024];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++){float d=Vector2.Distance(new Vector2(x,y),Vector2.one*15.5f)/15.5f;pixels[y*32+x]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),2));}
            texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
        }
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
        string materialPath=Folder+"/SporeGlow.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));AssetDatabase.CreateAsset(material,materialPath);}
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));material.SetColor("_BaseColor",new Color(.63f,1,.13f,1));material.SetFloat("_Surface",1);material.SetFloat("_Blend",0);material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)BlendMode.One);material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;EditorUtility.SetDirty(material);return material;
    }
    private static ParticleSystem Particles(string name,Transform parent,Material material,float rate)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);var system=go.AddComponent<ParticleSystem>();system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=system.main;main.loop=true;main.playOnAwake=rate>0;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=180;main.startLifetime=new ParticleSystem.MinMaxCurve(.65f,1.25f);main.startSize=new ParticleSystem.MinMaxCurve(.025f,.065f);main.startSpeed=new ParticleSystem.MinMaxCurve(.08f,.22f);main.startColor=new Color(.7f,1,.2f,.8f);main.gravityModifier=-.025f;
        var emission=system.emission;emission.rateOverTime=rate;var shape=system.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.11f;
        var color=system.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(.8f,1,.23f),0),new GradientColorKey(new Color(.38f,.75f,.22f),1)},new[]{new GradientAlphaKey(.8f,0),new GradientAlphaKey(0,1)});color.color=gradient;
        var renderer=system.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return system;
    }
}
