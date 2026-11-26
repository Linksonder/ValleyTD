using System;

using System.IO;

using UnityEditor;

using UnityEngine;

using ValleyTD.Match;



public sealed class WildfangTowerAssets : AssetPostprocessor

{

    public const string ModelPath="Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/Models/WF_T1_Lookout.fbx";

    public const string PrefabPath="Assets/ValleyTD/Shared/Towers/WF_Wildfang/WF_T1_Lookout/Legacy/WF_T1_Lookout_Legacy.prefab";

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

        var source=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);if(source==null)throw new InvalidOperationException("Import WildfangTower.fbx first.");

        Directory.CreateDirectory("Assets/ValleyTD/Shared/Towers/WF_Wildfang/Shared/Materials");Directory.CreateDirectory("Assets/ValleyTD/Shared/Resources/Towers");AssetDatabase.Refresh();

        var preview=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();

        try

        {

            var root=new GameObject("WildfangTower");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,preview);

            var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);

            foreach(var renderer in model.GetComponentsInChildren<Renderer>())

            {

                var materials=renderer.sharedMaterials;

                for(int i=0;i<materials.Length;i++)

                {

                    var imported=materials[i];if(File.Exists(ModelPath+".materials.json"))continue;string name=imported!=null?imported.name:"Wood";string path="Assets/ValleyTD/Shared/Towers/WF_Wildfang/Shared/Materials/"+name+".mat";

                    var material=AssetDatabase.LoadAssetAtPath<Material>(path);

                    if(material==null)

                    {

                        material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};material.SetColor("_BaseColor",imported!=null?imported.color.gamma:new Color(.5f,.25f,.1f));material.SetFloat("_Smoothness",.08f);

                        if(name.Contains("Cloth"))material.SetFloat("_Cull",0);

                        AssetDatabase.CreateAsset(material,path);

                    }

                    material.enableInstancing=true;EditorUtility.SetDirty(material);materials[i]=material;

                }

                renderer.sharedMaterials=materials;

            }

            var socket=new GameObject("ArrowSocket");socket.transform.SetParent(root.transform,false);socket.transform.localPosition=new Vector3(-.025f,.893f,-.15f);

            var tower=root.AddComponent<ModularTower>();var setup=new SerializedObject(tower);setup.FindProperty("generatedRoot").objectReferenceValue=model.transform;setup.FindProperty("occupantSocket").objectReferenceValue=socket.transform;setup.ApplyModifiedPropertiesWithoutUndo();

            var identity=root.AddComponent<TowerIdentity>();setup=new SerializedObject(identity);setup.FindProperty("kind").enumValueIndex=(int)TowerKind.Wildfang;setup.ApplyModifiedPropertiesWithoutUndo();

            var attack=root.AddComponent<ArrowTower>();setup=new SerializedObject(attack);setup.FindProperty("damage").intValue=10;setup.FindProperty("shotsPerSecond").floatValue=2.5f;setup.FindProperty("range").intValue=4;setup.FindProperty("arrowSpeed").floatValue=12;setup.ApplyModifiedPropertiesWithoutUndo();

            var collider=root.AddComponent<CapsuleCollider>();collider.center=Vector3.up*.7f;collider.height=1.45f;collider.radius=.43f;

            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);AssetDatabase.SaveAssets();Debug.Log("WILDFANG_ASSET_OK: "+PrefabPath);

        }

        finally{UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);}

    }

}



