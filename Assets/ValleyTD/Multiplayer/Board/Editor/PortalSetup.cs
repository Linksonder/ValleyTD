using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Compatibility entry points for existing validation helpers. Normal multiplayer owns setup/build menus.
public static class PortalV2Setup
{
    public const string BoardScene=MultiplayerSceneSetup.Detail;
    public const string MenuScene=MatchSetup.MenuScene;
    public static void Open()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(MenuScene);
    }
    public static void Generate()=>MultiplayerSceneSetup.Generate();
    public static void BuildPlayer()=>BuildHelpers.BuildPlayer();
}

/// <summary>Installs the imported Blender model into the shared map used by gameplay scenes.</summary>
[InitializeOnLoad]
internal sealed class StonePortalInstaller : AssetPostprocessor
{
    private const string Model="Assets/ValleyTD/Shared/Resources/Portals/StonePortal.fbx";
    private const string Map="Assets/ValleyTD/Shared/Map/Prefabs/TowerDefenseMap.prefab";
    private const string Materials="Assets/ValleyTD/Shared/Resources/Portals/Materials";
    private const string FrameName="Stone portal frame";
    private static bool queued;
    static StonePortalInstaller(){Queue();EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)Queue();};}
    private static void Queue()
    {
        if(queued)return;queued=true;
        EditorApplication.delayCall+=()=>{queued=false;if(!EditorApplication.isPlayingOrWillChangePlaymode)Install();};
    }
    private static void OnPostprocessAllAssets(string[] imported,string[] deleted,string[] moved,string[] old)
    {
        if(imported.Contains(Model))Queue();
    }
    [MenuItem("Valley TD Tools/Multiplayer/Install Stone Portal Model")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Model);if(model==null)return;
        var template=Resources.Load<Material>("GameplayUnlit");if(template==null)return;
        if(!AssetDatabase.IsValidFolder(Materials))AssetDatabase.CreateFolder("Assets/ValleyTD/Shared/Resources/Portals","Materials");
        // Existing prefab instances retain material overrides when the FBX is reimported.
        var limestone=new[]{new Color(.58f,.54f,.42f),new Color(.67f,.62f,.49f),new Color(.73f,.68f,.54f),new Color(.63f,.59f,.47f),new Color(.79f,.73f,.59f)};
        for(int i=0;i<limestone.Length;i++)
        {
            var stone=AssetDatabase.LoadAssetAtPath<Material>(Materials+"/Stone_"+i+".mat");if(stone==null)continue;
            if(stone.HasProperty("_BaseColor"))stone.SetColor("_BaseColor",limestone[i]);if(stone.HasProperty("_Color"))stone.SetColor("_Color",limestone[i]);EditorUtility.SetDirty(stone);
        }
        var root=PrefabUtility.LoadPrefabContents(Map);bool changed=false;
        try
        {
            foreach(var anchor in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Incoming portal"||t.name=="Outgoing portal"))
            {
                if(anchor.Find(FrameName)!=null)continue;
                bool incoming=anchor.name=="Incoming portal";Color accent=incoming?new Color(.12f,.48f,1):new Color(1,.36f,.035f);
                // Preserve the old frame as a disabled fallback; retain the gameplay anchor itself.
                foreach(Transform child in anchor)child.gameObject.SetActive(false);
                var frame=(GameObject)PrefabUtility.InstantiatePrefab(model,root.scene);frame.name=FrameName;frame.transform.SetParent(anchor,false);
                foreach(var renderer in frame.GetComponentsInChildren<Renderer>(true))
                {
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)
                    {
                        var source=slots[i];if(source==null)continue;
                        bool tinted=source.name.IndexOf("Portal_Accent",StringComparison.OrdinalIgnoreCase)>=0;
                        string safe=new string(source.name.Where(c=>char.IsLetterOrDigit(c)||c=='_').ToArray());
                        string path=Materials+"/"+safe+(tinted?(incoming?"_Blue":"_Orange"):"")+".mat";
                        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                        if(material==null)
                        {
                            material=new Material(template){name=safe};
                            Color colour=tinted?accent:source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.GetColor("_Color"):Color.gray;
                            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",colour);
                            if(material.HasProperty("_Color"))material.SetColor("_Color",colour);
                            if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",.12f);
                            if(tinted||safe.StartsWith("Flame",StringComparison.OrdinalIgnoreCase))
                            {
                                Color glow=tinted?accent:safe.IndexOf("gold",StringComparison.OrdinalIgnoreCase)>=0?new Color(1,.65f,.08f):new Color(1,.2f,.015f);
                                material.EnableKeyword("_EMISSION");if(material.HasProperty("_EmissionColor"))material.SetColor("_EmissionColor",glow*2);
                            }
                            AssetDatabase.CreateAsset(material,path);
                        }
                        slots[i]=material;
                    }
                    renderer.sharedMaterials=slots;
                }
                changed=true;
            }
            if(changed){PrefabUtility.SaveAsPrefabAsset(root,Map);Debug.Log("STONE_PORTALS_INSTALLED: Shared map now uses the Blender portal model, blue incoming / orange outgoing.");}
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
}
