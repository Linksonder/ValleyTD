using System;
using System.Collections.Generic;
using UnityEngine;

namespace ValleyTD.Towers.Behaviors
{
    /// <summary>Hex targeting rules, independent of the map renderer and projectile presentation.</summary>
    public static class SunspireBehavior
    {
        public const float Duration=3f,DamageTakenBonus=.4f;
        public static bool Contains(Vector3 point,Vector3 center)
        {
            float x=Mathf.Abs(point.x-center.x),z=Mathf.Abs(point.z-center.z);
            return z<=.8660254f+.00001f&&1.7320508f*x+z<=1.7320508f+.00001f;
        }
        public static int ChooseHex(Vector3 origin,int range,IReadOnlyList<Vector3> centers,IReadOnlyList<int> enemyCounts,Func<int,bool> illuminated,int current=-1,int minimumRange=0)
        {
            int best=-1,count=0;float distance=float.PositiveInfinity;
            for(int cell=0;cell<centers.Count;cell++)
            {
                var offset=centers[cell]-origin;float square=offset.x*offset.x+offset.z*offset.z;
                if(enemyCounts[cell]<=0||!ValleyTD.Match.HexRange.Contains(origin,centers[cell],range,minimumRange)||illuminated(cell))continue;
                if(enemyCounts[cell]>count||enemyCounts[cell]==count&&(cell==current||best!=current&&square<distance))
                {best=cell;count=enemyCounts[cell];distance=square;}
            }
            return best;
        }
    }

    [Serializable]
    public sealed class IlluminatedHex
    {
        public int sourceCell,cell,damage;
        public float remaining;
        [NonSerialized] internal float age,nextPulse=1f,expiresAt=SunspireBehavior.Duration,pulseInterval=1f;
    }

    /// <summary>Shared patch lifetime/pulse logic. A hex can hold only one illumination.</summary>
    public sealed class HexIlluminationField
    {
        readonly List<IlluminatedHex> patches=new List<IlluminatedHex>();
        public IReadOnlyList<IlluminatedHex> Patches=>patches;
        public bool IsIlluminated(int cell,int? exceptSource=null)
        {foreach(var patch in patches)if(patch.cell==cell&&patch.remaining>0&&patch.sourceCell!=exceptSource)return true;return false;}
        public int TargetFor(int source)
        {foreach(var patch in patches)if(patch.sourceCell==source&&patch.remaining>0)return patch.cell;return -1;}
        public void ClearSource(int source)=>patches.RemoveAll(p=>p.sourceCell==source);
        // Returns true only when a new target is selected, so staying on the
        // busiest hex does not repeatedly deal the initial damage burst.
        public bool Select(int source,int cell,int damage,float duration=SunspireBehavior.Duration,float pulseInterval=1f)
        {
            if(IsIlluminated(cell,source))return false;
            foreach(var patch in patches)if(patch.sourceCell==source&&patch.cell==cell)
            {
                patch.damage=damage;patch.remaining=duration;patch.pulseInterval=pulseInterval;
                patch.expiresAt=patch.age+duration;return false;
            }
            ClearSource(source);return Add(source,cell,damage,duration,pulseInterval);
        }
        public bool Add(int source,int cell,int damage,float duration=SunspireBehavior.Duration,float pulseInterval=1f)
        {
            if(IsIlluminated(cell))return false;
            ClearSource(source);
            patches.Add(new IlluminatedHex{sourceCell=source,cell=cell,damage=damage,remaining=duration,expiresAt=duration,pulseInterval=pulseInterval,nextPulse=pulseInterval});return true;
        }
        public void Advance(float dt,Func<int,bool> sourceActive,Action<IlluminatedHex> pulse)
        {
            for(int i=patches.Count-1;i>=0;i--)
            {
                var patch=patches[i];
                if(!sourceActive(patch.sourceCell)){patches.RemoveAt(i);continue;}
                patch.age+=dt;patch.remaining=Mathf.Max(0,patch.expiresAt-patch.age);
                while(patch.nextPulse<patch.expiresAt&&patch.nextPulse<=patch.age+.00001f)
                {pulse(patch);patch.nextPulse+=patch.pulseInterval;}
                if(patch.remaining<=0)patches.RemoveAt(i);
            }
        }
        public void Clear()=>patches.Clear();
    }
}
