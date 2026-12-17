using System.Collections.Generic;
using UnityEngine;
using ValleyTD.Match;

namespace ValleyTD.Monsters
{
    [System.Serializable] public sealed class MonsterPresentation
    {
        public float heightScale=1,animationReferenceSpeed=.9f,animationSpeed=.8667f;
        public bool preserveMaterials;
        public static Sprite Icon(string id)
        {
            string resource;
            switch(id)
            {
                case "justicar_soldier":resource="Monsters/soldier";break;
                case "justicar_paladin":resource="Monsters/Low-Poly Paladin with Golden Halo";break;
                case "justicar_knight":resource="Monsters/Low-Poly Knight and Banner Horse";break;
                case "runekeeper_mage":resource="Monsters/Cel-Shaded Crystal Mage Asset";break;
                case "runekeeper_guardian":resource="Monsters/Armoured Cyan Crystal Golem";break;
                case "scrapling_runner":resource="Monsters/Running Goblin Aviator Icon";break;
                case "scrapling_bomber":resource="Monsters/Goblin Bomb Carrier with Lit Fuse";break;
                case "sporeborn_forager":resource="Monsters/Mushroom Sprite in Motion";break;
                case "sporeborn_wizard":resource="Monsters/Purple Mushroom Mage with Slime Staff";break;
                case "wildfang_wolf":resource="Monsters/Snarling Low-Poly Wolfhound";break;
                case "wildfang_bear":resource="Monsters/Roaring Armoured Bear Warrior";break;
                default:resource="UI/Monsters/"+id;break;
            }
            return Resources.Load<Sprite>(resource);
        }
        public static string Description(string id)
        {
            switch(id)
            {
                case "justicar_soldier":return "A disciplined foot soldier with 10 physical armor. Strong against repeated small arrows and explosions; weak against magic and heavy individual hits.";
                case "justicar_paladin":return "Heals nearby units, including himself, for 20 HP every 2 seconds within 2 hexes. Healing does not stack. Strong in groups under steady fire; weak against concentrated burst damage.";
                case "justicar_knight":return "Heavy cavalry with 20 armor and a non-stacking +20% movement aura within 2 hexes. Strong against small physical hits and at leading groups; weak against magic and heavy bursts.";
                case "runekeeper_mage":return "A hooded mage with 10 flat magic resistance. Strong against repeated small magic hits; weak against physical attacks and large bursts.";
                case "runekeeper_guardian":return "Raises a 2-hex projectile shield for 0.75 seconds every 5 seconds. Strong against projectile volleys; weak against beams, damage over time and attacks between shield windows.";
                case "scrapling_runner":return "A quick goblin raider with 30% faster movement. Strong at slipping past slow-firing towers; weak against slows and concentrated splash damage.";
                case "scrapling_bomber":return "His bomb stuns towers within 2 hexes for 1 second when he dies. Strong against tightly grouped towers; weak against spread-out defenses that kill him at long range.";
                case "sporeborn_forager":return "Sporeborn tower hits heal this sturdy little forager instead of hurting him. Strong against Sporeborn defenses; weak against physical attacks and other magic.";
                case "sporeborn_wizard":return "Every 4 seconds, gives the lowest-health unshielded ally within 2 hexes a 30-damage shield. Shields do not stack. Strong at protecting wounded allies; weak against heavy burst and sustained focus fire.";
                case "wildfang_wolf":return "Packmates within 2 hexes grant up to +6 armor, +6 magic resistance and +15% speed, with stronger bonuses closer together. Strong in a tight pack; weak alone or against splash damage.";
                case "wildfang_bear":return "A slow, heavy beast with a huge health pool and only 5 armor. Strong at soaking up large hits; weak against sustained magic fire and slows.";
                default:return null;
            }
        }
        public MonsterPresentation Copy()=>(MonsterPresentation)MemberwiseClone();
    }
    [CreateAssetMenu(fileName = "NewMonster", menuName = "Tower Defense/Monster Definition")]
    public sealed class MonsterDefinitionAsset : ScriptableObject
    {
        [Tooltip("Stable ID: keep unchanged after release. Display name and asset filename may change.")]
        [SerializeField] private MonsterDefinition definition = new MonsterDefinition();
        [SerializeField] private GameObject prefab;
        [SerializeField] private MonsterPresentation presentation=new MonsterPresentation();
        public string Id => definition?.id;
        public GameObject Prefab => prefab;
        public MonsterDefinition CreateDefinition()
        {
            var copy=definition?.Copy();
            if(copy!=null)
            {
                copy.description=MonsterPresentation.Description(copy.id)??copy.description;
                if(copy.multiplayer!=null&&(copy.multiplayer.enabled||copy.solo?.enabled==true))copy.multiplayer.incomeGain=System.Math.Max(1,copy.multiplayer.incomeGain);
            }
            return copy;
        }
        public MonsterPresentation CreatePresentation()=>presentation?.Copy();
        public void Configure(MonsterDefinition data,GameObject visual,MonsterPresentation look)
        {definition=data?.Copy();prefab=visual;presentation=look?.Copy();}

        public IEnumerable<string> ValidationErrors()
        {
            if (definition == null) yield return "Monster definition is required.";
            else foreach (var error in definition.ValidationErrors()) yield return error;
            if (prefab == null) yield return "Visual prefab is required.";
            if(presentation==null||!Positive(presentation.heightScale)||!Positive(presentation.animationReferenceSpeed)||!Positive(presentation.animationSpeed))
                yield return "Presentation scale and animation speeds must be finite and positive.";
        }
        private static bool Positive(float value)=>value>0&&!float.IsNaN(value)&&!float.IsInfinity(value);
    }
}
