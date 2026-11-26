using UnityEditor;
using UnityEngine;
using ValleyTD.ProjectileLab;

[CustomEditor(typeof(ProjectilePreset))]
[CanEditMultipleObjects]
public sealed class ProjectilePresetEditor : Editor
{
    bool appearance = true, flight = true, volley = true, trail = true, impact = true, spores = true, particles = true, explosion = true;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.LabelField("Sliders show suggested ranges. Type a value to go beyond them.", EditorStyles.wordWrappedMiniLabel);
        var shape = serializedObject.FindProperty("shape");
        bool mixed = shape.hasMultipleDifferentValues;
        bool beam = (ProjectilePreset.Shape)shape.enumValueIndex == ProjectilePreset.Shape.Beam;
        bool spore = (ProjectilePreset.Shape)shape.enumValueIndex == ProjectilePreset.Shape.SporeMortar;
        bool orb = (ProjectilePreset.Shape)shape.enumValueIndex == ProjectilePreset.Shape.Orb;
        var impactStyle = serializedObject.FindProperty("impactStyle");
        bool burst = impactStyle.enumValueIndex == (int)ProjectilePreset.ImpactStyle.StylizedExplosion;

        if (Group(ref appearance, "Appearance"))
        {
            Field("shape", "Type");
            Field("visualPrefab", "Visual Prefab");
            if(serializedObject.FindProperty("visualPrefab").objectReferenceValue!=null)
                Field("visualSpinSpeed", "Visual Spin (degrees/s)");
            if (shape.enumValueIndex == (int)ProjectilePreset.Shape.Arrow || mixed)
                Field("heavyArrow", "Ballista Javelin");
            Field("color", "Color");
            Field("size", "Size");
            if (orb || mixed)
            {
                Field("orbFlareIntensity", "Flare Intensity");
                var flare = serializedObject.FindProperty("orbFlareIntensity");
                if (flare.hasMultipleDifferentValues || flare.floatValue > 0f)
                {
                    Field("orbFlareScale", "Flare Size");
                    Field("orbFlarePulse", "Flare Pulse (Hz)");
                    Field("orbFlareStar", "Star Flare");
                }
            }
        }
        EndGroup();
        if (Group(ref flight, beam && !mixed ? "Laser" : "Flight"))
        {
            if (!beam || mixed)
            {
                Field("speed", "Speed");
                Field("arcHeight", "Arc Height");
            }
            if (beam || mixed)
            {
                Field("beamDuration", "Beam Duration (s)");
                Field("beamArcEffects", "Spiral Trails and Sparks");
                if (Show("beamArcEffects"))
                {
                    Field("beamSpread", "Halo and Spiral Spread");
                    Field("beamIntensity", "Spark and Flash Intensity");
                }
            }
            Field("continueDistance", "Continue Past Target");
        }
        EndGroup();
        if (Group(ref volley, "Volley & Timing"))
        {
            Field("fireInterval", "Fire Interval (s)");
            Field("volleyCount", "Projectiles per Volley");
            var count = serializedObject.FindProperty("volleyCount");
            if (count.hasMultipleDifferentValues || count.intValue > 1) Field("spreadDegrees", "Spread (degrees)");
        }
        EndGroup();
        if (!beam || mixed)
        {
            if (Group(ref trail, "Trail"))
            {
                Field("trailTime", "Trail Duration (s)");
                Field("trailWidth", "Relative Width");
                Field("trailOpacity", "Opacity");
                Field("trailVapor", "Vapor Trail");
                if (Show("trailVapor")) Field("trailSplitWake", "Split Wake");
                if (Show("heavyArrow"))
                {
                    Field("javelinTipWake", "Shoulder Wakes");
                    Field("javelinWakeFadeInDistance", "Wake Fade-In Distance");
                }
                Field("trailHotCore", "Hot Core");
            }
            EndGroup();
            if (Group(ref particles, "Flight Particles"))
            {
                Field("flightParticles", "Enabled");
                var enabled = serializedObject.FindProperty("flightParticles");
                if (enabled.boolValue || enabled.hasMultipleDifferentValues)
                {
                    Field("flightParticleStreaks", "Luminous Streaks");
                    Field("flightParticleRate", "Particles per Second");
                    Field("flightParticleSize", "Relative Size");
                    Field("flightParticleLifetime", "Lifetime (s)");
                    Field("flightParticleSpeed", "Scatter Speed");
                    Field("flightParticleSpread", "Scatter Spread");
                    Field("flightParticleInheritVelocity", "Inherit Flight Velocity");
                    Field("flightParticleOpacity", "Opacity");
                }
            }
            EndGroup();
        }
        if (Group(ref impact, "Impact & Landing"))
        {
            Field("impactStyle", "Effect Style");
            Field("groundImpact", "Land on Ground");
            var ground = serializedObject.FindProperty("groundImpact");
            if (Show("heavyArrow"))
            {
                Field("javelinGroundFinish", "Ground Finish");
                if (Show("javelinGroundFinish")) Field("javelinShockwaveRadius", "Ground Shockwave Radius");
            }
            if (ground.hasMultipleDifferentValues || ground.boolValue || (Show("heavyArrow") && Show("javelinGroundFinish")))
                Field("groundHeight", "Ground Height");
            Field("impactRadius", "Impact / Cloud Radius");
            Field("impactOpacity", "Opacity");
            if (spore && !ground.boolValue) Field("targetMarkDuration", "Target Mark Time (s)");
            if ((!spore || mixed) && !burst) Field("impactDuration", "Impact Duration (s)");
            if (shape.enumValueIndex == (int)ProjectilePreset.Shape.Arrow || mixed)
            {
                Field("arrowStickTime", "Stick Time (s)");
                var stick = serializedObject.FindProperty("arrowStickTime");
                if (stick.floatValue > 0f || stick.hasMultipleDifferentValues)
                    Field("arrowImpactWobble", "Impact Wobble (°)");
            }
        }
        EndGroup();
        if ((spore || mixed) && !burst)
        {
            if (Group(ref spores, "Spores & Cloud"))
            {
                Field("satelliteCount", "Impact Droplets");
                Field("cloudLobes", "Cloud Lobes");
                Field("cloudHeight", "Cloud Height");
                Field("cloudDuration", "Cloud Duration (s)");
            }
            EndGroup();
        }
        if (burst || impactStyle.hasMultipleDifferentValues)
        {
            if (Group(ref explosion, "Stylized Explosion"))
            {
                Field("explosionHotColor", "Hot Color");
                Field("explosionSmokeColor", "Smoke Color");
                Field("explosionDuration", "Duration (s)");
                Field("explosionFlash", "Flash");
                if (Show("explosionFlash"))
                {
                    Field("explosionFlashDuration", "Flash Duration (s)");
                    if (Show("groundImpact")) Field("explosionGroundFlash", "Ground Flash");
                }
                Field("explosionShockwave", "Shockwave");
                if (Show("explosionShockwave")) Field("explosionShockwaveDuration", "Shockwave Duration (s)");
                Field("explosionSmoke", "Smoke");
                if (Show("explosionSmoke"))
                {
                    Field("explosionSmokeDelay", "Smoke Delay (s)");
                    Field("explosionPuffs", "Smoke Puffs");
                    Field("explosionRise", "Smoke Rise Speed");
                    Field("explosionErosion", "Erosion Amount");
                    Field("explosionErosionSpeed", "Erosion Speed");
                    Field("explosionNoiseScale", "Noise Scale");
                    Field("explosionCoreLight", "Core Light");
                }
                Field("explosionSparkBurst", "Sparks");
                if (Show("explosionSparkBurst"))
                {
                    Field("explosionSparks", "Spark Count");
                    Field("explosionSparkSpeed", "Spark Speed");
                    Field("explosionSparkLifetime", "Spark Lifetime (s)");
                }
            }
            EndGroup();
        }
        serializedObject.ApplyModifiedProperties();
    }

    bool Group(ref bool open, string label)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        open = EditorGUILayout.Foldout(open, label, true, EditorStyles.foldoutHeader);
        EditorGUI.indentLevel++;
        return open;
    }
    void EndGroup() { EditorGUI.indentLevel--; EditorGUILayout.EndVertical(); }
    bool Show(string name)
    {
        var property = serializedObject.FindProperty(name);
        return property.boolValue || property.hasMultipleDifferentValues;
    }
    void Field(string name, string label)
    {
        var property = serializedObject.FindProperty(name);
        switch (name)
        {
            case "size": Slider(property, label, .05f, 2f, .01f); break;
            case "speed": Slider(property, label, 1f, 20f, .1f); break;
            case "arcHeight": Slider(property, label, 0f, 5f, 0f); break;
            case "continueDistance": Slider(property, label, 0f, 8f, 0f); break;
            case "beamDuration": Slider(property, label, .02f, 1f, .02f); break;
            case "fireInterval": Slider(property, label, .1f, 6f, .05f); break;
            case "volleyCount": Slider(property, label, 1f, 8f, 1f, 20f); break;
            case "spreadDegrees": Slider(property, label, 0f, 45f, 0f, 90f); break;
            case "trailTime": Slider(property, label, 0f, 1f, 0f); break;
            case "trailWidth": Slider(property, label, 0f, .8f, 0f); break;
            case "javelinWakeFadeInDistance": Slider(property, label, 0f, 3f, 0f); break;
            case "trailHotCore": Slider(property, label, 0f, 2f, 0f); break;
            case "arrowStickTime": Slider(property, label, 0f, 2f, 0f); break;
            case "targetMarkDuration": Slider(property, label, 0f, 3f, 0f); break;
            case "javelinShockwaveRadius": Slider(property, label, 0f, 3f, 0f); break;
            case "arrowImpactWobble": Slider(property, label, 0f, 25f, 0f); break;
            case "groundHeight": Slider(property, label, -1f, 2f, float.NegativeInfinity); break;
            case "impactRadius": Slider(property, label, 0f, 5f, 0f); break;
            case "impactDuration": Slider(property, label, .05f, 2f, .05f); break;
            case "satelliteCount": Slider(property, label, 0f, 12f, 0f, 24f); break;
            case "cloudLobes": Slider(property, label, 4f, 24f, 4f, 40f); break;
            case "cloudHeight": Slider(property, label, .05f, 4f, .05f); break;
            case "cloudDuration": Slider(property, label, .1f, 6f, .05f); break;
            case "explosionDuration": Slider(property, label, .5f, 5f, .1f); break;
            case "explosionPuffs": Slider(property, label, 1f, 32f, 1f, 128f); break;
            case "explosionSparks": Slider(property, label, 0f, 80f, 0f, 512f); break;
            case "explosionRise": Slider(property, label, 0f, 4f, 0f); break;
            case "explosionErosion": Slider(property, label, 0f, 1f, 0f, 1f); break;
            case "explosionErosionSpeed": Slider(property, label, .5f, 5f, .1f); break;
            case "explosionNoiseScale": Slider(property, label, .5f, 8f, .1f); break;
            case "explosionCoreLight": Slider(property, label, 0f, 3f, 0f); break;
            case "explosionFlashDuration": Slider(property, label, .02f, .5f, .01f); break;
            case "explosionGroundFlash": Slider(property, label, 0f, 2f, 0f); break;
            case "orbFlareIntensity": Slider(property, label, 0f, 2f, 0f); break;
            case "orbFlareScale": Slider(property, label, 1f, 5f, .1f); break;
            case "orbFlarePulse": Slider(property, label, 0f, 6f, 0f); break;
            case "orbFlareStar": Slider(property, label, 0f, 1f, 0f, 1f); break;
            case "explosionShockwaveDuration": Slider(property, label, .1f, 1f, .01f); break;
            case "explosionSmokeDelay": Slider(property, label, 0f, .5f, 0f); break;
            case "explosionSparkSpeed": Slider(property, label, 0f, 10f, 0f); break;
            case "explosionSparkLifetime": Slider(property, label, .1f, 2f, .01f); break;
            case "trailOpacity":
            case "impactOpacity":
            case "flightParticleOpacity": Slider(property, label, 0f, 1f, 0f, 1f); break;
            case "flightParticleRate": Slider(property, label, 0f, 80f, 0f); break;
            case "flightParticleSize": Slider(property, label, .05f, .5f, .01f); break;
            case "flightParticleLifetime": Slider(property, label, .05f, 2f, .01f); break;
            case "flightParticleSpeed": Slider(property, label, 0f, 5f, 0f); break;
            case "flightParticleSpread": Slider(property, label, 0f, 1f, 0f, 1f); break;
            case "flightParticleInheritVelocity": Slider(property, label, 0f, 1f, 0f, 1f); break;
            default: EditorGUILayout.PropertyField(property, new GUIContent(label, property.tooltip), true); break;
        }
    }

    void Slider(SerializedProperty property, string label, float suggestedMin, float suggestedMax,
        float minimum, float maximum = float.PositiveInfinity)
    {
        bool integer = property.propertyType == SerializedPropertyType.Integer;
        float current = integer ? property.intValue : property.floatValue;
        string tooltip = property.tooltip + $"\nSuggested slider range: {suggestedMin} to {suggestedMax}. Type a value to override.";
        if (!float.IsPositiveInfinity(maximum)) tooltip += $"\nHard limit: {minimum} to {maximum}.";
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PrefixLabel(new GUIContent(label, tooltip));
        bool previousMixed = EditorGUI.showMixedValue;
        EditorGUI.showMixedValue = property.hasMultipleDifferentValues;
        // Clamp only the thumb position. Repainting must never clamp a typed override.
        EditorGUI.BeginChangeCheck();
        float thumb = GUILayout.HorizontalSlider(Mathf.Clamp(current, suggestedMin, suggestedMax), suggestedMin, suggestedMax);
        if (EditorGUI.EndChangeCheck())
        {
            current = integer ? Mathf.Round(thumb) : thumb;
            if (integer) property.intValue = (int)current;
            else property.floatValue = current;
        }
        EditorGUI.BeginChangeCheck();
        float typed = integer
            ? EditorGUILayout.IntField((int)current, GUILayout.Width(65f))
            : EditorGUILayout.FloatField(current, GUILayout.Width(65f));
        if (EditorGUI.EndChangeCheck() && !float.IsNaN(typed) && !float.IsInfinity(typed))
        {
            typed = Mathf.Clamp(typed, minimum, maximum);
            if (integer) property.intValue = (int)typed;
            else property.floatValue = typed;
        }
        EditorGUI.showMixedValue = previousMixed;
        EditorGUILayout.EndHorizontal();
    }
}
