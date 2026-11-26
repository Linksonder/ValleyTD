using System;
using UnityEngine;

/// <summary>Cosmetic motion for named parts in a tower's imported model.</summary>
[DisallowMultipleComponent]
public sealed class TowerIdleMotion : MonoBehaviour
{
    [SerializeField] string[] rotatingParts = Array.Empty<string>();
    [SerializeField] float degreesPerSecond = 24f;
    [SerializeField] Vector3 rotationAxis = Vector3.up;
    [SerializeField] string[] risingRings = Array.Empty<string>();
    [SerializeField, Min(.1f)] float ringPeriod = 2.6f;
    [SerializeField, Min(0f)] float ringRise = .76f;

    sealed class Pose
    {
        public Transform part;
        public Vector3 position, scale, pivot, axis, rise;
        public Quaternion rotation;

        public Pose(Transform part)
        {
            this.part = part;
            position = part.localPosition;
            rotation = part.localRotation;
            scale = part.localScale;
        }

        public void Restore()
        {
            if (part == null) return;
            part.localPosition = position;
            part.localRotation = rotation;
            part.localScale = scale;
        }
    }

    Pose[] spin, rings;
    float enabledAt;

    void OnEnable() => enabledAt = Time.unscaledTime;
    void Update() => Sample(Time.unscaledTime - enabledAt);
    void OnDisable() => Restore();

    public void Sample(float seconds)
    {
        if(spin==null||NeedsRebind(spin)||NeedsRebind(rings)||spin.Length==0&&rotatingParts.Length>0||rings.Length==0&&risingRings.Length>0)
        {Restore();Capture();}
        float angle = Mathf.Repeat(seconds * degreesPerSecond, 360f);
        foreach (var pose in spin)
        {
            if (pose.part == null) continue;
            var turn = Quaternion.AngleAxis(angle, pose.axis);
            pose.part.localPosition = pose.pivot + turn * (pose.position - pose.pivot);
            pose.part.localRotation = turn * pose.rotation;
        }
        for (int i = 0; i < rings.Length; i++)
        {
            var pose = rings[i];
            if (pose.part == null) continue;
            float phase = Mathf.Repeat(seconds / ringPeriod + i / (float)rings.Length, 1f);
            float diameter = .08f + .92f * Mathf.Sin(phase * Mathf.PI);
            pose.part.localPosition = pose.pivot + pose.rise * phase;
            var scale = pose.scale * diameter;
            pose.part.localScale = scale;
        }
    }

    public void Restore()
    {
        if (spin == null) return;
        foreach (var pose in spin) pose.Restore();
        foreach (var pose in rings) pose.Restore();
        spin = null;
        rings = null;
    }

    void Capture()
    {
        var parts = GetComponentsInChildren<Transform>(true);
        spin = Find(parts, rotatingParts);
        rings = Find(parts, risingRings);
        if (spin.Length > 0)
        {
            Vector3 center = spin[0].part.position;
            foreach (var pose in spin)
            {
                pose.pivot = pose.part.parent.InverseTransformPoint(center);
                pose.axis = pose.part.parent.InverseTransformDirection(transform.TransformDirection(rotationAxis.normalized));
            }
        }
        if (rings.Length == 0) return;
        float bottom = float.MaxValue;
        foreach (var pose in rings)
            bottom = Mathf.Min(bottom, transform.InverseTransformPoint(pose.part.position).y);
        bottom -= .12f;
        foreach (var pose in rings)
        {
            float y = transform.InverseTransformPoint(pose.part.position).y;
            var parent = pose.part.parent;
            pose.pivot = pose.position + parent.InverseTransformVector(transform.TransformVector(Vector3.up * (bottom - y)));
            pose.rise = parent.InverseTransformVector(transform.TransformVector(Vector3.up * ringRise));
        }
    }

    static Pose[] Find(Transform[] parts, string[] names)
    {
        var poses = new System.Collections.Generic.List<Pose>(names.Length);
        foreach (string name in names)
        {
            // Artists can use either the FBX's batched motion meshes or the
            // original Blender hierarchy. Never animate a hidden duplicate.
            var part = Array.Find(parts, candidate => candidate.parent != null && candidate.gameObject.activeInHierarchy && candidate.name == name);
            if(part==null)
                part=Array.Find(parts,candidate=>candidate.parent!=null&&candidate.gameObject.activeInHierarchy&&PartName(candidate.name)==PartName(name));
            if (part != null) poses.Add(new Pose(part));
        }
        return poses.ToArray();
    }
    static string PartName(string name)=>name.Replace("SunspireMotion_","").Replace('_',' ').Trim();
    static bool NeedsRebind(Pose[] poses)=>poses!=null&&Array.Exists(poses,p=>p.part==null||!p.part.gameObject.activeInHierarchy);
}
