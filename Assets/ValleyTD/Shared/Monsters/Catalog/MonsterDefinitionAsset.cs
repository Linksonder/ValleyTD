using System.Collections.Generic;
using UnityEngine;
using ValleyTD.Match;

namespace ValleyTD.Monsters
{
    [System.Serializable] public sealed class MonsterPresentation
    {
        public float heightScale=1,animationReferenceSpeed=.9f,animationSpeed=.8667f;
        public bool preserveMaterials;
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
        public MonsterDefinition CreateDefinition() => definition?.Copy();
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
