using UnityEngine;
using ValleyTD.Match;

namespace ValleyTD.Towers
{
    [CreateAssetMenu(fileName="TowerForm",menuName="Tower Defense/Tower Form")]
    public sealed class TowerFormAsset : ScriptableObject
    {
        [SerializeField] private TowerFormDefinition definition=new TowerFormDefinition();
        [SerializeField] private GameObject prefab;
        public GameObject Prefab=>prefab;
        public TowerFormDefinition CreateDefinition()=>definition.Copy();
        public void Configure(TowerFormDefinition data,GameObject model){definition=data.Copy();prefab=model;}
    }
}
