using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using ValleyTD.Match;
using ValleyTD.Monsters;

public sealed class CreatureCatalogWindow : EditorWindow
{
    private string search="";
    private int family,sort;
    private Vector2 scroll;
    private GUIStyle headingStyle,subtitle;
    private MonsterCatalogAsset catalog;
    
    [MenuItem("Valley TD Tools/Monsters/Creature Catalog")]
    public static void Open()=>GetWindow<CreatureCatalogWindow>("Creature Catalog");
    private void OnEnable(){minSize=new Vector2(850,550);catalog=Resources.Load<MonsterCatalogAsset>("Monsters/MonsterCatalog");}
    private void OnGUI()
    {
        if(catalog==null){EditorGUILayout.HelpBox("Import the creature catalog first.",MessageType.Info);return;}
        if(headingStyle==null){headingStyle=new GUIStyle(EditorStyles.boldLabel){fontSize=23};subtitle=new GUIStyle(EditorStyles.wordWrappedMiniLabel){normal={textColor=new Color(.65f,.7f,.72f)}};}
        var all=catalog.Entries.Where(e=>e!=null&&e.CreateDefinition()!=null).ToArray();
        EditorGUILayout.Space(12);EditorGUILayout.LabelField("CREATURE CATALOG",headingStyle,GUILayout.Height(32));
        int animals=all.Count(e=>e.CreateDefinition().family==CreatureFamily.Animal);
        EditorGUILayout.LabelField($"{all.Length} creatures  /  {all.Length-animals} monsters  /  {animals} animals",subtitle);EditorGUILayout.Space(10);
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        search=GUILayout.TextField(search,GUI.skin.FindStyle("ToolbarSearchTextField")??EditorStyles.toolbarTextField,GUILayout.MinWidth(180));
        family=EditorGUILayout.Popup(family,new[]{"All creatures","Monsters","Animals"},EditorStyles.toolbarPopup,GUILayout.Width(130));
        sort=EditorGUILayout.Popup(sort,new[]{"Sort: Wave","Sort: Name","Sort: Health","Sort: Speed"},EditorStyles.toolbarPopup,GUILayout.Width(130));
        if(GUILayout.Button("Validate",EditorStyles.toolbarButton,GUILayout.Width(70)))MonsterCatalogInspector.ValidateCatalogs();
        EditorGUILayout.EndHorizontal();
        var filtered=all.Where(a=>{var d=a.CreateDefinition();return (family==0||(int)d.family==family-1)&&(string.IsNullOrEmpty(search)||(d.displayName+" "+d.role+" "+d.id).IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0);});
        filtered=sort==1?filtered.OrderBy(a=>a.CreateDefinition().displayName):sort==2?filtered.OrderByDescending(a=>a.CreateDefinition().stats.health):sort==3?filtered.OrderByDescending(a=>a.CreateDefinition().stats.speed):filtered.OrderBy(a=>a.CreateDefinition().wave.unlockWave).ThenBy(a=>a.CreateDefinition().displayName);
        var entries=filtered.ToArray();int columns=Math.Max(2,(int)(position.width/285));float width=(position.width-32)/columns-8;
        scroll=EditorGUILayout.BeginScrollView(scroll);
        for(int i=0;i<entries.Length;i+=columns)
        {
            EditorGUILayout.BeginHorizontal();
            for(int c=0;c<columns&&i+c<entries.Length;c++)DrawCard(entries[i+c],width);
            EditorGUILayout.EndHorizontal();
        }
        if(entries.Length==0)EditorGUILayout.HelpBox("No creatures match your search.",MessageType.Info);
        EditorGUILayout.EndScrollView();
        EditorGUILayout.HelpBox("Prototype balance. Roles describe movement and durability; special abilities are not implemented. Edit an asset to tune stats; restart the match to apply changes.",MessageType.None);
    }
    private void DrawCard(MonsterDefinitionAsset asset,float width)
    {
        var d=asset.CreateDefinition();var look=asset.CreatePresentation();
        EditorGUILayout.BeginVertical(EditorStyles.helpBox,GUILayout.Width(width),GUILayout.Height(278));
        var previous=GUI.color;GUI.color=d.family==CreatureFamily.Animal?new Color(.5f,.85f,.73f):new Color(1f,.76f,.42f);
        EditorGUILayout.LabelField(d.family.ToString().ToUpperInvariant()+"  ·  "+d.role,EditorStyles.miniBoldLabel);GUI.color=previous;
        EditorGUILayout.LabelField(new GUIContent(d.displayName,d.description),EditorStyles.boldLabel);
        if(asset.Prefab==null)
        {
            EditorGUILayout.HelpBox("Assign a visual prefab in the definition asset.",MessageType.Error);
            if(GUILayout.Button("Edit stats"))Selection.activeObject=asset;
            EditorGUILayout.EndVertical();return;
        }
        if(look==null)look=new MonsterPresentation();
        EditorGUILayout.BeginHorizontal();
        var preview=AssetPreview.GetAssetPreview(asset.Prefab)??AssetPreview.GetMiniThumbnail(asset.Prefab);
        GUILayout.Label(preview,GUILayout.Width(90),GUILayout.Height(88));
        EditorGUILayout.BeginVertical();
        EditorGUILayout.LabelField($"Wave HP    {d.stats.health}");EditorGUILayout.LabelField($"Wave speed {d.stats.speed:0.##}");
        EditorGUILayout.LabelField($"Kill gold   {d.stats.killGold}");EditorGUILayout.LabelField($"Threat     {d.wave.threatCost}");
        EditorGUILayout.EndVertical();EditorGUILayout.EndHorizontal();
        var mp=d.multiplayer;
        EditorGUILayout.LabelField($"MP L{mp.tier} / wave {mp.unlockWave}: {(mp.useAttackStats?mp.attackHealth:d.stats.health)} base HP · {(mp.useAttackStats?mp.attackSpeed:d.stats.speed):0.##} speed",EditorStyles.miniLabel);
        EditorGUILayout.LabelField($"{mp.price} gold · {(mp.incomeGain>0?"+"+mp.incomeGain+" income":"ATTACK ONLY / no income")} · {(mp.useAttackStats?mp.attackLeakDamage:d.stats.leakDamage)} leak",EditorStyles.miniBoldLabel);
        bool animated=asset.Prefab!=null&&asset.Prefab.GetComponentsInChildren<Animator>(true).Any(a=>a.runtimeAnimatorController!=null);
        EditorGUILayout.LabelField($"Wave {d.wave.unlockWave}+  ·  {(animated?"Walk animation":"Bob movement")}  ·  Scale ×{look.heightScale:0.##}",EditorStyles.miniLabel);
        EditorGUILayout.LabelField($"Ground radius {d.stats.groundRadius:0.##}",EditorStyles.miniLabel);
        EditorGUILayout.BeginHorizontal();
        if(GUILayout.Button("Edit stats")){Selection.activeObject=asset;EditorGUIUtility.PingObject(asset);}
        if(GUILayout.Button("Preview model")){Selection.activeObject=asset.Prefab;EditorGUIUtility.PingObject(asset.Prefab);}
        EditorGUILayout.EndHorizontal();EditorGUILayout.EndVertical();
        if(AssetPreview.IsLoadingAssetPreview(asset.Prefab.GetInstanceID()))Repaint();
    }
}

