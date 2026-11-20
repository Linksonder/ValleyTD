using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Monsters;

public static class CreatureCatalogBuilder
{
    [Serializable] private sealed class Manifest { public int version;public Entry[] entries; }
    [Serializable] private sealed class Entry
    {
        public string id,title,source,role,description,walk;
        public int family,health,threatCost,unlockWave,killGold,leakDamage;
        public float speed,heightScale,healthGrowth,speedGrowth;public float groundRadius=.10f;
    }
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before importing creatures.");
        var file=Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/Monsters/catalogue.json"));
        var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(file));
        if(manifest.version!=1||manifest.entries==null||manifest.entries.Select(e=>e.id).Distinct().Count()!=manifest.entries.Length)throw new InvalidOperationException("Invalid creature import manifest.");
        foreach(var entry in manifest.entries)
        {
            if(AssetDatabase.LoadAssetAtPath<GameObject>(entry.source)==null)throw new InvalidOperationException("Missing source prefab: "+entry.source);
            if(entry.family==1&&AssetDatabase.LoadAssetAtPath<AnimationClip>(entry.walk)==null)throw new InvalidOperationException("Missing walking clip: "+entry.walk);
        }
        foreach(var dir in new[]{"Assets/ValleyTD/Shared/Monsters/Units","Assets/ValleyTD/Shared/Monsters/WalkCycles","Assets/ValleyTD/Shared/Monsters/Materials"})Directory.CreateDirectory(dir);
        AssetDatabase.Refresh();
        var entries=new List<MonsterDefinitionAsset>();
        foreach(var entry in manifest.entries)
        {
            string name=string.Concat(entry.id.Split('_').Select(s=>char.ToUpperInvariant(s[0])+s.Substring(1)));
            string assetPath="Assets/ValleyTD/Shared/Resources/Monsters/"+name+".asset";
            var asset=AssetDatabase.LoadAssetAtPath<MonsterDefinitionAsset>(assetPath);
            bool isNew=asset==null;
            if(isNew)asset=ScriptableObject.CreateInstance<MonsterDefinitionAsset>();
            var definition=isNew?new MonsterDefinition{id=entry.id,displayName=entry.title,family=(CreatureFamily)entry.family,role=entry.role,description=entry.description}:asset.CreateDefinition();
            if(isNew)
            {
                definition.stats=new MonsterStats{health=entry.health,speed=entry.speed,groundRadius=entry.groundRadius,killGold=entry.killGold,leakDamage=entry.leakDamage,healthGrowthPerWave=entry.healthGrowth,speedGrowthPerWave=entry.speedGrowth};
                definition.wave=new MonsterWaveProfile{enabled=true,threatCost=entry.threatCost,unlockWave=entry.unlockWave,weight=1};
            }
            else if(string.IsNullOrEmpty(definition.description)){definition.description=entry.description;definition.role=entry.role;}
            var look=isNew?new MonsterPresentation{heightScale=entry.heightScale,preserveMaterials=entry.family==1,animationReferenceSpeed=entry.speed,animationSpeed=1}:asset.CreatePresentation()??new MonsterPresentation();
            GameObject prefab=VisualPrefab(entry,name);
            asset.Configure(definition,prefab,look);
            if(isNew)AssetDatabase.CreateAsset(asset,assetPath);else EditorUtility.SetDirty(asset);
            entries.Add(asset);
        }
        string catalogPath="Assets/ValleyTD/Shared/Resources/Monsters/MonsterCatalog.asset";
        var catalog=AssetDatabase.LoadAssetAtPath<MonsterCatalogAsset>(catalogPath);
        if(catalog==null){catalog=ScriptableObject.CreateInstance<MonsterCatalogAsset>();AssetDatabase.CreateAsset(catalog,catalogPath);}
        // Keep user-created creatures too; never reset existing balances when importing missing entries.
        entries.AddRange(catalog.Entries.Where(e=>e!=null&&!entries.Any(added=>added.Id==e.Id)));
        catalog.Configure(entries.ToArray());EditorUtility.SetDirty(catalog);
        var errors=catalog.ValidationErrors().ToArray();if(errors.Length>0)throw new InvalidOperationException(string.Join("\n",errors));
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        Debug.Log("CREATURE_CATALOG_READY count="+catalog.Entries.Length+" animals="+manifest.entries.Count(e=>e.family==1));
    }
    private static GameObject VisualPrefab(Entry entry,string name)
    {
        string path="Assets/ValleyTD/Shared/Monsters/Units/"+name+".prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(existing!=null&&!Environment.GetCommandLineArgs().Contains("--rebuild-creature-visuals"))return existing;
        AnimatorController controller=null;
        if(entry.family==1)
        {
        string clipPath="Assets/ValleyTD/Shared/Monsters/WalkCycles/"+name+"Walk.anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if(clip==null)
        {
            clip=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<AnimationClip>(entry.walk));clip.name=name+" Walk";clip.wrapMode=WrapMode.Loop;
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);AssetDatabase.CreateAsset(clip,clipPath);
        }
        string controllerPath="Assets/ValleyTD/Shared/Monsters/WalkCycles/"+name+"Walk.controller";
        controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(controller==null)
        {
            controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine=controller.layers[0].stateMachine;var state=machine.AddState("Walk");state.motion=clip;machine.defaultState=state;EditorUtility.SetDirty(controller);
        }
        }
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(entry.source),scene);
            PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);root.name=name;
            // Unity adds required components before their dependants; remove dependants first.
            foreach(var script in root.GetComponentsInChildren<MonoBehaviour>(true).Reverse())UnityEngine.Object.DestroyImmediate(script);
            foreach(var collider in root.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(collider);
            foreach(var rigidbody in root.GetComponentsInChildren<Rigidbody>(true))UnityEngine.Object.DestroyImmediate(rigidbody);
            var animator=root.GetComponentInChildren<Animator>(true);
            if(entry.family==1&&animator==null)throw new InvalidOperationException("Animal prefab has no Animator: "+entry.id);
            if(animator!=null){if(controller!=null)animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;}
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
                renderer.sharedMaterials=entry.family==1?renderer.sharedMaterials.Select(UrpMaterial).ToArray():Enumerable.Repeat(Resources.Load<Material>("MonsterPalette"),Math.Max(1,renderer.sharedMaterials.Length)).ToArray();
            return PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
    private static Material UrpMaterial(Material source)
    {
        if(source==null)throw new InvalidOperationException("Animal renderer has no material.");
        if(source.shader!=null&&source.shader.name.StartsWith("Universal Render Pipeline/",StringComparison.Ordinal))return source;
        string path="Assets/ValleyTD/Shared/Monsters/Materials/AnimalPalette-"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source)).Substring(0,8)+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material!=null)return material;
        var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new InvalidOperationException("URP/Lit shader missing.");
        material=new Material(shader){name=source.name+" URP"};
        var texture=source.HasProperty("_BaseMap")?source.GetTexture("_BaseMap"):null;
        if(texture==null&&source.HasProperty("_MainTex"))texture=source.GetTexture("_MainTex");
        material.SetTexture("_BaseMap",texture);
        material.SetColor("_BaseColor",source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.GetColor("_Color"):Color.white);
        material.SetFloat("_Smoothness",.1f);AssetDatabase.CreateAsset(material,path);return material;
    }
}
