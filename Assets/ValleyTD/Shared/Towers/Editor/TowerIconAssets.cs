using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ValleyTD.Match;

/// <summary>Bake real-model portraits for legacy towers and import the illustrated Justicar portraits.</summary>
public static class TowerIconAssets
{
    private const string Root="Assets/ValleyTD/Shared/Resources/UI/Towers";
    [MenuItem("Tools/Tower Defense/Icons/Build Tower Icons")]
    public static void Build()
    {
        Directory.CreateDirectory(Root);
        string[] models={"PaladinTower",null,"WildfangTower","RunekeeperTower","CannonTower","BallistaTower"};
        for(int i=0;i<6;i++)
        {
            string path=Root+"/"+(OfferKind)i+".png";if(File.Exists(path))continue;
            GameObject model;
            if(i==1)
            {
                model=GameObject.CreatePrimitive(PrimitiveType.Cylinder);model.transform.localScale=new Vector3(1,.3f,1);model.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/ValleyTD/Shared/Resources/HexTile/HexGrass.mat");
            }
            else
            {
                var prefab=i==0?(ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/Roster/JusticarWatchtower")??AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/Legacy/JC_T1_Watchtower_StylizedTower_Legacy.prefab")):Resources.Load<GameObject>("Towers/"+models[i]);
                if(prefab==null)throw new System.Exception("Missing portrait prefab: "+models[i]);
                model=Object.Instantiate(prefab);
            }
            var preview=new PreviewRenderUtility();
            try
            {
                preview.AddSingleGO(model);var renderers=model.GetComponentsInChildren<Renderer>();var bounds=new Bounds(model.transform.position,Vector3.zero);foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                preview.camera.orthographic=true;preview.camera.orthographicSize=Mathf.Max(bounds.extents.y,bounds.extents.magnitude*.78f)*1.18f;
                preview.camera.transform.position=bounds.center+new Vector3(1.5f,1.1f,-1.8f).normalized*10;preview.camera.transform.LookAt(bounds.center);
                preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=100;preview.camera.backgroundColor=new Color(.035f,.055f,.115f);preview.camera.clearFlags=CameraClearFlags.SolidColor;
                preview.lights[0].intensity=1.4f;preview.lights[0].transform.rotation=Quaternion.Euler(35,35,0);preview.lights[1].intensity=.7f;preview.ambientColor=new Color(.45f,.45f,.5f);
                preview.BeginStaticPreview(new Rect(0,0,512,512));preview.Render(true);var texture=preview.EndStaticPreview();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            }
            finally{preview.Cleanup();}
        }
        AssetDatabase.Refresh();
        foreach(string file in Directory.GetFiles(Root,"*.png"))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.maxTextureSize=512;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();Debug.Log("TOWER_ICONS_READY "+Directory.GetFiles(Root,"*.png").Length);
    }
}

/// <summary>Model portraits shared by every mode of the monster shop.</summary>
public static class MonsterIconAssets
{
    [MenuItem("Tools/Tower Defense/Icons/Build Monster Icons")]
    public static void Build()
    {
        const string root="Assets/ValleyTD/Shared/Resources/UI/Monsters";Directory.CreateDirectory(root);
        var catalog=Resources.Load<ValleyTD.Monsters.MonsterCatalogAsset>("Monsters/MonsterCatalog");
        foreach(var entry in catalog.Entries)
        {
            string path=root+"/"+entry.Id+".png";if(File.Exists(path))continue;
            var model=Object.Instantiate(entry.Prefab);var preview=new PreviewRenderUtility();
            try
            {
                preview.AddSingleGO(model);var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                preview.camera.orthographic=true;preview.camera.orthographicSize=Mathf.Max(bounds.extents.y,bounds.extents.magnitude*.8f)*1.15f;
                preview.camera.transform.position=bounds.center+new Vector3(1.2f,.7f,1.8f).normalized*10;preview.camera.transform.LookAt(bounds.center);
                preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=100;preview.camera.backgroundColor=new Color(.055f,.075f,.105f);preview.camera.clearFlags=CameraClearFlags.SolidColor;
                preview.lights[0].intensity=1.4f;preview.lights[0].transform.rotation=Quaternion.Euler(35,35,0);preview.lights[1].intensity=.7f;preview.ambientColor=new Color(.45f,.45f,.5f);
                preview.BeginStaticPreview(new Rect(0,0,256,256));preview.Render(true);var texture=preview.EndStaticPreview();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
            }
            finally{preview.Cleanup();}
        }
        AssetDatabase.Refresh();
        foreach(string file in Directory.GetFiles(root,"*.png"))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.maxTextureSize=256;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();Debug.Log("MONSTER_ICONS_READY "+catalog.Entries.Length);
    }
    public static void BuildAndExit(){Build();EditorApplication.Exit(0);}
}
