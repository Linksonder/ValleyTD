using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Opt-in import of Blender-authored Principled values, without palette substitutions.</summary>
public sealed class BlenderModelMaterialImport : AssetPostprocessor
{
    static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] movedFrom)
    {
        if(Array.Exists(imported,p=>p.StartsWith("Assets/ValleyTD/Shared/Monsters/",StringComparison.Ordinal)&&(p.EndsWith("/JusticarSoldier.fbx",StringComparison.Ordinal)||p.EndsWith("/JusticarPaladin.fbx",StringComparison.Ordinal)||p.EndsWith("/JusticarKnight.fbx",StringComparison.Ordinal)||p.EndsWith("/RunekeeperMage.fbx",StringComparison.Ordinal)||p.EndsWith("/ScraplingRunner.fbx",StringComparison.Ordinal)||p.EndsWith("/ScraplingBomber.fbx",StringComparison.Ordinal)||p.EndsWith("/SporebornForager.fbx",StringComparison.Ordinal)||p.EndsWith("/SporebornWizard.fbx",StringComparison.Ordinal)||p.EndsWith("/WildfangWolf.fbx",StringComparison.Ordinal)||p.EndsWith("/WildfangBear.fbx",StringComparison.Ordinal)||p.EndsWith("/RunekeeperGuardian.fbx",StringComparison.Ordinal))))
            EditorApplication.delayCall+=CreatureCatalogBuilder.InstallJusticarSoldier;
    }
#pragma warning disable 0649 // These fields are populated by JsonUtility from the Blender export.
    [Serializable] sealed class Manifest
    {
        public int schemaVersion;
        public Entry[] materials;
    }
    [Serializable] sealed class Entry
    {
        public string name;
        public float[] baseColorLinear,emissionLinear;
        public float metallic,roughness,alpha=1;
        public bool doubleSided;
    }
#pragma warning restore 0649

    Manifest ReadManifest()
    {
        var path=assetPath+".materials.json";
        if(!File.Exists(path))return null;
        context.DependsOnSourceAsset(path);
        var data=JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
        if(data==null||data.schemaVersion!=1||data.materials==null)
            throw new InvalidDataException("Unsupported Blender material manifest: "+path);
        return data;
    }
    void OnPreprocessModel()
    {
        if(ReadManifest()==null)return;
        var importer=(ModelImporter)assetImporter;
        importer.importCameras=false;importer.importLights=false;
        importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation=ModelImporterMaterialLocation.InPrefab;
    }
    void OnPostprocessMaterial(Material material)
    {
        var manifest=ReadManifest();if(manifest==null)return;
        var entry=Array.Find(manifest.materials,m=>m.name==material.name);
        if(entry==null)throw new InvalidDataException("Missing Blender material: "+material.name+" in "+assetPath);
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(shader==null)throw new InvalidOperationException("URP Lit is required for Blender material import.");
        material.shader=shader;
        // Blender node colors are scene-linear; Unity material color properties use sRGB.
        var color=LinearColor(entry.baseColorLinear).gamma;color.a=entry.alpha;
        material.SetColor("_BaseColor",color);material.SetColor("_Color",color);
        material.SetFloat("_Metallic",entry.metallic);
        material.SetFloat("_Smoothness",1-entry.roughness);
        material.SetFloat("_Cull",entry.doubleSided?0:2);
        material.SetFloat("_Surface",0);material.SetFloat("_ZWrite",1);
        material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=-1;
        var emission=LinearColor(entry.emissionLinear);
        bool emits=emission.maxColorComponent>0;
        if(emits)material.EnableKeyword("_EMISSION");else material.DisableKeyword("_EMISSION");
        material.SetColor("_EmissionColor",emits?emission.gamma:Color.black);
        material.globalIlluminationFlags=emits?MaterialGlobalIlluminationFlags.BakedEmissive:MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        material.enableInstancing=true;
    }
    Material OnAssignMaterialModel(Material imported,Renderer renderer)
    {
        // Opt-in models must not silently pick up an unrelated shared material
        // merely because it has the same name (for example, "Wood" or "Cloth").
        return ReadManifest()!=null?imported:null;
    }
    static Color LinearColor(float[] value)
    {
        if(value==null||value.Length!=4)throw new InvalidDataException("Blender color must contain RGBA.");
        return new Color(value[0],value[1],value[2],value[3]);
    }
}
