using System.IO;

using System.Linq;

using UnityEditor;

using UnityEngine;

using ValleyTD.Match;



/// <summary>Bake real-model portraits for legacy towers and import the illustrated Justicar portraits.</summary>

[InitializeOnLoad]
public static class TowerIconAssets

{
    const string ReferenceRequest = ".validation/export-tower-references.request";
    static TowerIconAssets() { EditorApplication.delayCall += ExportRequestedReferences; }
    static void ExportRequestedReferences()
    {
        if (!File.Exists(ReferenceRequest)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += ExportRequestedReferences;
            return;
        }
        File.Delete(ReferenceRequest);
        try { ExportCurrentReferences(); }
        catch (System.Exception exception)
        {
            File.WriteAllText("artifacts/TowerReferences/export-error.txt", exception.ToString());
            Debug.LogException(exception);
        }
    }

    [MenuItem("Valley TD Tools/Towers/Export Current Tower References")]
    public static void ExportCurrentReferences()
    {
        const string output = "artifacts/TowerReferences";
        Directory.CreateDirectory(output);
        var catalogue = ValleyTD.Towers.TowerProgressionAsset.Load();
        var paths = catalogue.Forms.Where(form => form != null && form.Prefab != null)
            .Select(form => AssetDatabase.GetAssetPath(form.Prefab))
            .Concat(AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/ValleyTD/Shared/Towers" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.IndexOf("/Legacy/", System.StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ModularTower>() != null))
            .Distinct().OrderBy(path => path).ToArray();
        foreach (var relative in paths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(relative);
            if (prefab == null) throw new System.InvalidOperationException("Missing tower: " + relative);
            var model = Object.Instantiate(prefab);
            var preview = new PreviewRenderUtility();
            try
            {
                preview.AddSingleGO(model);
                var renderers = model.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
                if (renderers.Length == 0) throw new System.InvalidOperationException("No visible model: " + relative);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                preview.camera.orthographic = true;
                preview.camera.nearClipPlane = .01f;
                preview.camera.farClipPlane = 100;
                preview.camera.transform.position = bounds.center + new Vector3(1.5f, 1.1f, -1.8f).normalized * 15;
                preview.camera.transform.LookAt(bounds.center);
                // Fit all eight bounds corners to this exact camera angle.
                float extent = 0;
                for (int corner = 0; corner < 8; corner++)
                {
                    var point = bounds.center + Vector3.Scale(bounds.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    var local = preview.camera.transform.InverseTransformPoint(point);
                    extent = Mathf.Max(extent, Mathf.Abs(local.x), Mathf.Abs(local.y));
                }
                preview.camera.orthographicSize = extent * 1.12f;
                preview.camera.backgroundColor = new Color(.16f, .18f, .20f, 1);
                preview.camera.clearFlags = CameraClearFlags.SolidColor;
                preview.lights[0].intensity = 1.2f;
                preview.lights[0].color = Color.white;
                preview.lights[0].transform.rotation = Quaternion.Euler(40, -35, 0);
                preview.lights[1].intensity = .55f;
                preview.lights[1].color = Color.white;
                preview.ambientColor = new Color(.48f, .48f, .48f);
                preview.BeginStaticPreview(new Rect(0, 0, 1536, 1536));
                preview.Render(true);
                var texture = preview.EndStaticPreview();
                try { File.WriteAllBytes(output + "/" + Path.GetFileNameWithoutExtension(relative) + ".png", texture.EncodeToPNG()); }
                finally { Object.DestroyImmediate(texture); }
            }
            finally { preview.Cleanup(); }
        }
        File.WriteAllLines(output + "/prefab-sources.txt", paths);
        File.WriteAllText(output + "/export-complete.txt", paths.Length + " current prefab renders, 1536 x 1536 pixels, neutral background.");
        Debug.Log("Tower references exported to " + Path.GetFullPath(output));
    }


    private const string Root="Assets/ValleyTD/Shared/Resources/UI/Towers";

    [MenuItem("Valley TD Tools/Towers/Generate Missing Icons")]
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

                var prefab=i==0?ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/Roster/JusticarWatchtower"):ValleyTD.Towers.TowerProgressionAsset.LoadPrefab("Towers/"+models[i]);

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

    [MenuItem("Valley TD Tools/Monsters/Generate Missing Icons")]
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

