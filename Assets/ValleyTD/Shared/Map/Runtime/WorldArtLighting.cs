using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Edit-mode lighting controls on the existing sun; standard Unity scene saving applies.
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Light))]
public sealed class WorldArtLighting : MonoBehaviour
{
    [Range(0, 3), Tooltip("Brightness of the directional sunlight.")]
    public float sunlight = 1.15f;
    [Range(0, 2), Tooltip("Zero is neutral white; one is golden sunlight; two adds stronger warmth.")]
    public float warmth = .44f;
    [Range(0, 2), Tooltip("Brightness of the ambient fill in shaded areas.")]
    public float ambientFill = 1;
    [Range(0, 1)] public float shadowStrength = .53f;
    [Range(10, 85)] public float sunElevation = 45;
    [Range(-180, 180)] public float sunDirection = -35;
    private bool dirty;
    private void OnEnable() => dirty = true;
    private void OnValidate() => dirty = true;
    private void Update()
    {
        if (!dirty) return;
        dirty = false;
        var sun = GetComponent<Light>();
        sun.intensity = sunlight;
        sun.useColorTemperature = false;
        sun.color = Color.LerpUnclamped(Color.white, new Color(1, .9f, .75f), warmth);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = shadowStrength;
        transform.rotation = Quaternion.Euler(sunElevation, sunDirection, 0);
        // Do not change another active scene's environment when loaded additively.
        if (SceneManager.GetActiveScene() == gameObject.scene || RenderSettings.sun == sun)
        {
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.53f, .59f, .65f) * ambientFill;
            RenderSettings.ambientEquatorColor = new Color(.43f, .47f, .48f) * ambientFill;
            RenderSettings.ambientGroundColor = new Color(.23f, .22f, .21f) * ambientFill;
        }
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(sun);
            UnityEditor.EditorUtility.SetDirty(transform);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
            UnityEditor.SceneView.RepaintAll();
        }
#endif
    }
}
