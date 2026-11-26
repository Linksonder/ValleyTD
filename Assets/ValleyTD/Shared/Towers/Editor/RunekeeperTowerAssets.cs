using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using ValleyTD.Match;

public sealed class RunekeeperTowerAssets : AssetPostprocessor
{
    public const string ModelPath="Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Models/RK_T1_Runekeeper.fbx";
    public const string PrefabPath="Assets/ValleyTD/Shared/Towers/RK_Runekeepers/RK_T1_Runekeeper/Legacy/RK_T1_Runekeeper_Legacy.prefab";
    private void OnPreprocessModel()
    {
        if(assetPath!=ModelPath)return;
        var importer=(ModelImporter)assetImporter;importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;
        importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
    }
    [InitializeOnLoadMethod]
    private static void Queue(){EditorApplication.delayCall+=()=>{if(!EditorApplication.isPlayingOrWillChangePlaymode&&!File.Exists(PrefabPath)&&File.Exists(ModelPath))Build();};}
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);if(source==null)throw new InvalidOperationException("Import RunekeeperTower.fbx first.");
        Directory.CreateDirectory("Assets/ValleyTD/Shared/Towers/RK_Runekeepers/Shared/Materials");Directory.CreateDirectory("Assets/ValleyTD/Shared/Resources/Towers");AssetDatabase.Refresh();
        var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        try
        {
            var root=new GameObject("RunekeeperTower");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,preview);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);
            foreach(var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var imported=materials[i];if(File.Exists(ModelPath+".materials.json"))continue;string name=imported!=null?imported.name:"Wood";string path="Assets/ValleyTD/Shared/Towers/RK_Runekeepers/Shared/Materials/"+name+".mat";
                    var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(material==null)
                    {
                        material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};material.SetColor("_BaseColor",imported!=null?imported.color.gamma:new Color(.5f,.25f,.1f));material.SetFloat("_Smoothness",.08f);
                        if(name.Contains("Cloth"))material.SetFloat("_Cull",0);
                        if(name.Contains("Crystal")){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(.04f,.7f,1.5f));}
                        AssetDatabase.CreateAsset(material,path);
                    }
                    material.enableInstancing=true;EditorUtility.SetDirty(material);materials[i]=material;
                }
                renderer.sharedMaterials=materials;
            }
            var crystal=Array.Find(model.GetComponentsInChildren<Transform>(true),t=>t.name=="FloatingCrystal");
            if(crystal==null)throw new InvalidOperationException("FloatingCrystal mesh is missing.");
            var floating=root.AddComponent<FloatingCrystal>();var floatSetup=new SerializedObject(floating);floatSetup.FindProperty("crystal").objectReferenceValue=crystal;floatSetup.FindProperty("bobHeight").floatValue=.06f;floatSetup.ApplyModifiedPropertiesWithoutUndo();
            var socket=new GameObject("ArrowSocket");socket.transform.SetParent(root.transform,false);socket.transform.localPosition=new Vector3(0,1.1842f,0);
            var tower=root.AddComponent<ModularTower>();var setup=new SerializedObject(tower);setup.FindProperty("generatedRoot").objectReferenceValue=model.transform;setup.FindProperty("occupantSocket").objectReferenceValue=socket.transform;setup.ApplyModifiedPropertiesWithoutUndo();
            var identity=root.AddComponent<TowerIdentity>();setup=new SerializedObject(identity);setup.FindProperty("kind").enumValueIndex=(int)TowerKind.Runekeeper;setup.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<RunekeeperLaserTower>();
            var collider=root.AddComponent<CapsuleCollider>();collider.center=Vector3.up*.7f;collider.height=1.45f;collider.radius=.43f;
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);AssetDatabase.SaveAssets();Debug.Log("RUNEKEEPER_ASSET_OK: "+PrefabPath);
        }
        finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);}
    }
}


