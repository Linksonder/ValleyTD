using System;
using UnityEngine;
using ValleyTD.Match;

namespace ValleyTD.Monsters
{
    [CreateAssetMenu(fileName="WaveSettings",menuName="Tower Defense/Wave Settings")]
    public sealed class WaveSettingsAsset : ScriptableObject
    {
        [SerializeField] private WaveSettings settings=new WaveSettings{enabled=true};
        [SerializeField] private MazeSettings maze=new MazeSettings{enabled=true};
        public static MazeSettings LoadMazeSettings(){var asset=Resources.Load<WaveSettingsAsset>("Monsters/WaveSettings");if(asset==null)throw new InvalidOperationException("Wave settings missing.");asset.maze.Validate();return asset.maze.Copy();}
        public WaveSettings CreateSettings(){if(settings==null)throw new InvalidOperationException("Wave settings missing.");settings.Validate();return settings.Copy();}
        public static WaveSettings LoadSettings()
        {
            var asset=Resources.Load<WaveSettingsAsset>("Monsters/WaveSettings");
            if(asset==null)throw new InvalidOperationException("Missing Resources/Monsters/WaveSettings asset.");
            return asset.CreateSettings();
        }
    }
}
