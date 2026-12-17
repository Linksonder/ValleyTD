using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName="UpgradeIconCatalog",menuName="Tower Defense/Upgrade Icon Catalog")]
public sealed class UpgradeIconCatalog : ScriptableObject
{
    [Serializable] public sealed class Entry
    {
        public string key;
        public Texture2D texture;
    }

    [SerializeField] private Entry[] entries=Array.Empty<Entry>();
    private static Dictionary<string,Sprite> sprites;

    public static Sprite Load(string key)
    {
        if(string.IsNullOrEmpty(key))return null;
        if(sprites==null)
        {
            var catalog=Resources.Load<UpgradeIconCatalog>("UI/UpgradeIconCatalog");
            if(catalog==null)throw new InvalidOperationException("Missing upgrade icon catalog at Resources/UI/UpgradeIconCatalog.");
            sprites=new Dictionary<string,Sprite>(StringComparer.Ordinal);
            foreach(var entry in catalog.entries)
            {
                if(entry==null||string.IsNullOrEmpty(entry.key)||entry.texture==null)continue;
                var texture=entry.texture;
                sprites[entry.key]=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            }
        }
        return sprites.TryGetValue(key,out var sprite)?sprite:null;
    }
}
