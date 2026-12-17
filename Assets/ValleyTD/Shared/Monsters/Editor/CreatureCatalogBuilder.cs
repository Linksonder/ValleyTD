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
    [InitializeOnLoadMethod]
    private static void ScheduleSoldierImport()=>EditorApplication.delayCall+=InstallJusticarSoldier;
    public static void InstallJusticarSoldier()
    {
        InstallTraitUnit("JusticarSoldier","Justicar Soldier",null);
        var soldier=Resources.Load<MonsterDefinitionAsset>("Monsters/JusticarSoldier");
        if(soldier!=null)
        {
            var paladin=soldier.CreateDefinition();paladin.id="justicar_paladin";paladin.displayName="Justicar Paladin";
            paladin.shopAffinityRequired=6;paladin.stats.auraHealAmount=20;paladin.stats.auraHealRadius=2;
            paladin.multiplayer.tier=3;paladin.solo.price=paladin.multiplayer.price=30;
            paladin.role="Healer";paladin.description="Heals nearby units, including himself, for 20 HP every 2 seconds within 2 hexes. Healing does not stack. Requires 6 Justicar affinity.";
            InstallTraitUnit("JusticarPaladin","Justicar Paladin",paladin);
            var knight=soldier.CreateDefinition();knight.id="justicar_knight";knight.displayName="Justicar Knight";
            knight.shopAffinityRequired=9;knight.stats.physicalArmor=20;knight.stats.health*=2;
            knight.multiplayer.attackHealth*=2;knight.stats.speedAuraBonus=.2f;knight.stats.speedAuraRadius=2;
            knight.multiplayer.tier=3;knight.solo.price=knight.multiplayer.price=50;knight.role="Heavy cavalry";
            knight.description="20 physical armor and twice the Soldier's health. Grants +20% movement speed within 2 hexes, including himself. Knight auras do not stack. Requires 9 Justicar affinity.";
            InstallTraitUnit("JusticarKnight","Justicar Knight",knight);
            var guardian=soldier.CreateDefinition();guardian.id="runekeeper_guardian";guardian.displayName="Runekeeper Guardian";
            guardian.shopTrait=2;guardian.shopAffinityRequired=9;guardian.stats.health*=2;guardian.multiplayer.attackHealth*=2;
            guardian.stats.physicalArmor=8;guardian.stats.magicResistance=10;guardian.stats.projectileShieldRadius=2;
            guardian.multiplayer.tier=3;guardian.solo.price=guardian.multiplayer.price=50;guardian.role="Projectile shield";
            guardian.description="Every 5 seconds, projects a 2-hex shield for 0.75 seconds. Projectiles impacting within it do nothing; beams and damage over time still work. Requires 9 Runekeeper affinity.";
            InstallTraitUnit("RunekeeperGuardian","Runekeeper Guardian",guardian);
            var bear=soldier.CreateDefinition();bear.id="wildfang_bear";bear.displayName="Wildfang Bear";
            bear.shopTrait=1;bear.shopAffinityRequired=9;bear.stats.health*=4;bear.multiplayer.attackHealth*=4;
            bear.stats.physicalArmor=5;bear.stats.magicResistance=0;bear.stats.speed=.8f;bear.multiplayer.attackSpeed=.8f;
            bear.multiplayer.tier=3;bear.multiplayer.role=SummonRole.Tank;bear.solo.price=bear.multiplayer.price=50;bear.role="Heavy beast";
            bear.description="Huge health pool, 5 armor and slow, steady movement. Requires 9 Wildfang affinity.";
            InstallTraitUnit("WildfangBear","Wildfang Bear",bear);
        }
        var baseline=Resources.Load<MonsterDefinitionAsset>("Monsters/Cat");
        if(baseline==null)return;
        foreach(var unit in new[]{("RunekeeperMage","runekeeper_mage","Runekeeper Mage",2),("ScraplingRunner","scrapling_runner","Scrapling Runner",4),("SporebornForager","sporeborn_forager","Sporeborn Forager",3)})
        {
            var data=baseline.CreateDefinition();data.id=unit.Item2;data.displayName=unit.Item3;data.family=CreatureFamily.Monster;
            data.shopTrait=unit.Item4;data.shopAffinityRequired=3;data.multiplayer.unlockWave=1;data.wave.enabled=false;
            data.stats.physicalArmor=0;data.stats.magicResistance=unit.Item4==2?10:0;data.stats.healsFromSporeborn=unit.Item4==3;
            if(unit.Item4==2){data.stats.speed=1.35f;data.multiplayer.attackSpeed=1.35f;}
            if(unit.Item4==4){data.stats.speed*=1.3f;data.multiplayer.attackSpeed*=1.3f;}
            data.role=unit.Item4==2?"Magic resistant":unit.Item4==4?"Fast runner":"Spore-fed";
            data.multiplayer.role=unit.Item4==4?SummonRole.Fast:SummonRole.Normal;
            data.description=unit.Item4==2?"10 flat magic resistance.":unit.Item4==4?"30% faster movement.":"Sporeborn tower hits heal this creature instead of hurting it.";
            data.description+=" Can appear after earning 3 affinity in its own trait.";
            InstallTraitUnit(unit.Item1,unit.Item3,data);
        }
        var wolf=baseline.CreateDefinition();wolf.id="wildfang_wolf";wolf.displayName="Wildfang Wolf";wolf.family=CreatureFamily.Monster;
        wolf.shopTrait=1;wolf.shopAffinityRequired=6;wolf.wave.enabled=false;wolf.stats.health=200;wolf.multiplayer.attackHealth=200;wolf.stats.physicalArmor=3;wolf.stats.magicResistance=3;wolf.stats.packWolf=true;
        wolf.multiplayer.tier=2;wolf.multiplayer.unlockWave=1;wolf.solo.price=wolf.multiplayer.price=15;wolf.role="Pack Instinct";
        wolf.description="3 armor and magic resistance. Each other wolf within 1 hex grants +2 defenses and +5% speed; within 2 hexes grants half. Capped at +6 defenses and +15% speed. Requires 6 Wildfang affinity.";
        InstallTraitUnit("WildfangWolf","Wildfang Wolf",wolf);
        var forager=Resources.Load<MonsterDefinitionAsset>("Monsters/SporebornForager");
        if(forager!=null)
        {
            var wizard=forager.CreateDefinition();wizard.id="sporeborn_wizard";wizard.displayName="Sporeborn Wizard";
            wizard.shopAffinityRequired=6;wizard.stats.healsFromSporeborn=false;wizard.stats.sporeShieldAmount=30;wizard.stats.sporeShieldRadius=2;
            wizard.multiplayer.tier=3;wizard.solo.price=wizard.multiplayer.price=15;wizard.role="Spore Shield";
            wizard.description="Every 4 seconds, shields the unshielded unit with the lowest health percentage within 2 hexes. Absorbs 30 damage; shields do not stack. Requires 6 Sporeborn affinity.";
            InstallTraitUnit("SporebornWizard","Sporeborn Wizard",wizard);
        }
        var runner=Resources.Load<MonsterDefinitionAsset>("Monsters/ScraplingRunner");
        if(runner!=null)
        {
            var bomber=runner.CreateDefinition();bomber.id="scrapling_bomber";bomber.displayName="Scrapling Bomber";
            bomber.shopAffinityRequired=6;bomber.stats.speed/=1.3f;bomber.multiplayer.attackSpeed/=1.3f;
            bomber.stats.deathStunRadius=2;bomber.multiplayer.tier=2;bomber.multiplayer.role=SummonRole.Normal;
            bomber.solo.price=bomber.multiplayer.price=10;bomber.role="Death stun";
            bomber.description="On death, explodes and stuns towers within 2 hexes for 1 second. Each explosion expires independently. Requires 6 Scraplings affinity.";
            InstallTraitUnit("ScraplingBomber","Scrapling Bomber",bomber);
        }
    }
    // Defaults for newly installed trait units; existing assets remain editable.
    private static void ApplyTraitBalance(MonsterDefinition definition)
    {
        int level=definition.shopAffinityRequired/3;
        int scale=1<<level;
        int health=60*scale;
        switch(definition.id)
        {
            case "scrapling_runner":case "justicar_paladin":case "sporeborn_wizard":health=health*4/5;break;
            case "justicar_knight":case "runekeeper_guardian":health=health*3/2;break;
            case "wildfang_bear":health*=2;break;
        }
        definition.solo.price=definition.multiplayer.price=3*scale;
        definition.multiplayer.incomeGain=scale;
        definition.stats.health=definition.multiplayer.attackHealth=health;
    }
    private static void InstallTraitUnit(string key,string title,MonsterDefinition unitDefinition)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ValleyTD/Shared/Monsters/"+key+"/"+key+".fbx");
        var catalog=Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");
        if(model==null||catalog==null)return;
        string definitionPath="Assets/ValleyTD/Shared/Resources/Monsters/"+key+".asset";
        var existingSoldier=AssetDatabase.LoadAssetAtPath<MonsterDefinitionAsset>(definitionPath);
        if(existingSoldier!=null)
        {
            var data=existingSoldier.CreateDefinition();
            if(key=="JusticarSoldier"&&data.stats.physicalArmor!=10)
            {
                data.stats.physicalArmor=10;
                existingSoldier.Configure(data,existingSoldier.Prefab,existingSoldier.CreatePresentation());
                EditorUtility.SetDirty(existingSoldier);AssetDatabase.SaveAssets();
            }
            if(key=="SporebornWizard"&&data.shopAffinityRequired!=6)
            {
                data.shopAffinityRequired=6;data.description=data.description.Replace("Requires 9 Sporeborn affinity.","Requires 6 Sporeborn affinity.");
                existingSoldier.Configure(data,existingSoldier.Prefab,existingSoldier.CreatePresentation());EditorUtility.SetDirty(existingSoldier);AssetDatabase.SaveAssets();
            }
            var serialized=new SerializedObject(existingSoldier);var description=serialized.FindProperty("definition.description");
            string prose=MonsterPresentation.Description(data.id);
            if(prose!=null&&description.stringValue!=prose){description.stringValue=prose;serialized.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();}
            return;
        }
        string folder="Assets/ValleyTD/Shared/Monsters/"+key+"/";
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var root=(GameObject)PrefabUtility.InstantiatePrefab(model,scene);
            PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            root.name=title;
            var clip=new AnimationClip{name=title+" Walk",frameRate=30};
            foreach(string part in key=="JusticarSoldier"?new[]{"LeftLeg","RightLeg","SwordArm","ShieldArm"}:new[]{"LeftLeg","RightLeg","LeftArm","RightArm"})
            {
                var limb=root.GetComponentsInChildren<Transform>().First(t=>t.name==part);
                string path=AnimationUtility.CalculateTransformPath(limb,root.transform);
                var curves=new[]{new AnimationCurve(),new AnimationCurve(),new AnimationCurve(),new AnimationCurve()};
                var rest=limb.localRotation;
                for(int i=0;i<=32;i++)
                {
                    float t=i/32f,angle=Mathf.Sin(t*Mathf.PI*2)*(part.EndsWith("Leg")||key=="WildfangWolf"||key=="JusticarKnight"||key=="WildfangBear"?24:part=="ShieldArm"?5:12);
                    if(part=="RightLeg"||part=="ShieldArm"||part=="LeftArm")angle=-angle;
                    var q=rest*Quaternion.AngleAxis(angle,Vector3.right);
                    for(int axis=0;axis<4;axis++)curves[axis].AddKey(t*.8f,q[axis]);
                }
                for(int axis=0;axis<4;axis++)clip.SetCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[axis],curves[axis]);
            }
            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
            string clipPath=folder+key+"Walk.anim";
            var existingClip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if(existingClip==null)AssetDatabase.CreateAsset(clip,clipPath);
            else
            {
                EditorUtility.CopySerialized(clip,existingClip);UnityEngine.Object.DestroyImmediate(clip);
                clip=existingClip;EditorUtility.SetDirty(clip);
            }
            string controllerPath=folder+key+"Walk.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(controller==null)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine=controller.layers[0].stateMachine;
            var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name=="Walk");
            if(state==null)state=machine.AddState("Walk");
            state.motion=clip;machine.defaultState=state;
            EditorUtility.SetDirty(state);EditorUtility.SetDirty(machine);EditorUtility.SetDirty(controller);
            var animator=root.GetComponent<Animator>();
            if(animator==null)animator=root.AddComponent<Animator>();
            animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,folder+key+".prefab");
            var definition=unitDefinition??new MonsterDefinition{id="justicar_soldier",displayName="Justicar Soldier",shopTrait=0,shopAffinityRequired=3,
                role="Armored soldier",description="A Justicar foot soldier. Can appear in the shop after earning 3 Justicar affinity.",
                stats=new MonsterStats{health=100,physicalArmor=10,speed=.9f,groundRadius=.075f},
                solo=new SoloMonsterOffer{enabled=true,price=20,totalKillGold=1},
                multiplayer=new MultiplayerMonsterOffer{enabled=true,incomeGain=1,price=20,tier=2,unlockWave=1,useAttackStats=true,attackHealth=800,attackSpeed=.9f,attackLeakDamage=1,attackKillGold=1},
                wave=new MonsterWaveProfile{enabled=false,threatCost=8,unlockWave=1,weight=1}};
            ApplyTraitBalance(definition);
            var asset=ScriptableObject.CreateInstance<MonsterDefinitionAsset>();
            definition.description=MonsterPresentation.Description(definition.id)??definition.description;
            asset.Configure(definition,prefab,new MonsterPresentation{heightScale=key=="RunekeeperGuardian"?1.6f:key=="WildfangBear"?1.55f:key=="JusticarKnight"?1.7f:key=="JusticarSoldier"||key=="JusticarPaladin"?1.3f:key=="RunekeeperMage"?1.15f:key=="WildfangWolf"?1.1f:.9f,preserveMaterials=true,animationReferenceSpeed=definition.stats.speed,animationSpeed=key=="ScraplingRunner"?1.3f:1});
            AssetDatabase.CreateAsset(asset,definitionPath);
            catalog.Configure(catalog.Entries.Concat(new[]{asset}).ToArray());EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            Debug.Log(title+" ready.");
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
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
