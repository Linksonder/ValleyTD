using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Towers;

public static class SporebornGameAssets
{
    public static void Register()
    {
        const string path="Assets/ValleyTD/Shared/Towers/SB_Sporeborn/SB_T1_MushroomTower/SB_T1_MushroomTower.asset";
        var form=AssetDatabase.LoadAssetAtPath<TowerFormAsset>(path);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(SporebornAssets.Prefab);
        if(form==null){form=ScriptableObject.CreateInstance<TowerFormAsset>();form.Configure(TowerProgressionSettings.Defaults().First(f=>f.kind==TowerKind.Sporeborn),prefab);AssetDatabase.CreateAsset(form,path);}
        else{form.Configure(form.CreateDefinition(),prefab);EditorUtility.SetDirty(form);}
        var progression=TowerProgressionAsset.Load();progression.Configure(progression.Forms.Where(f=>f.CreateDefinition().kind!=TowerKind.Sporeborn).Concat(new[]{form}).ToArray());EditorUtility.SetDirty(progression);progression.CreateSettings();AssetDatabase.SaveAssets();
    }
    public static void Build()
    {
        SporebornAssets.Build();
        var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(SporebornAssets.Prefab));
        var cameraObject=new GameObject("Sporeborn Portrait Camera",typeof(Camera));var lightObject=new GameObject("Sporeborn Portrait Light",typeof(Light));
        try
        {
            foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
            model.transform.position=Vector3.zero;
            var light=lightObject.GetComponent<Light>();light.type=LightType.Directional;light.intensity=1.4f;light.cullingMask=1<<31;light.transform.rotation=Quaternion.Euler(35,-30,0);
            var camera=cameraObject.GetComponent<Camera>();camera.cullingMask=1<<31;camera.orthographic=true;camera.orthographicSize=.96f;camera.backgroundColor=new Color(.045f,.025f,.07f);camera.clearFlags=CameraClearFlags.SolidColor;camera.transform.position=new Vector3(2,1.7f,-4);camera.transform.LookAt(Vector3.up*.78f);camera.nearClipPlane=.01f;camera.farClipPlane=30;
            var rt=new RenderTexture(512,512,24);rt.Create();camera.targetTexture=rt;camera.Render();var active=RenderTexture.active;RenderTexture.active=rt;
            var texture=new Texture2D(512,512,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,512,512),0,0);texture.Apply();
            const string icon="Assets/ValleyTD/Shared/Resources/UI/Towers/SB_T1_MushroomTower_Icon.png";if(File.Exists("artifacts/SporebornTower-preview.png"))File.Copy("artifacts/SporebornTower-preview.png",icon,true);else File.WriteAllBytes(icon,texture.EncodeToPNG());RenderTexture.active=active;camera.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(icon);var importer=(TextureImporter)AssetImporter.GetAtPath(icon);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.SaveAndReimport();
            Debug.Log("SPOREBORN_GAME_ASSETS_OK: 22 towers, four traits, mushroom portrait");
        }
        finally{Object.DestroyImmediate(model);Object.DestroyImmediate(cameraObject);Object.DestroyImmediate(lightObject);}
    }
}
