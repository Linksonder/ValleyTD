using System;
using UnityEngine;
using UnityEngine.Rendering;
using ValleyTD.ProjectileLab;

/// <summary>Visual beam shared by the projectile preview and gameplay.</summary>
public sealed class TowerLaserBeam : IDisposable
{
    internal const float StarterWidth = .042f;
    internal const float StarterIntensity = .45f;
    internal const float StarterSpread = .48f;
    const int RibbonPoints = 36;
    const int SparkCount = 48;
    static readonly Color Cyan = new Color(.20f, .83f, 1f);
    static readonly Color Violet = new Color(.48f, .31f, 1f);

    struct Spark
    {
        public Vector3 position, velocity;
        public float age, lifetime, width;
        public bool violet;
    }

    readonly GameObject root;
    readonly Transform contact;
    readonly ProjectileOrbFlare flare;
    readonly LineRenderer core, glow, ribbonA, ribbonB;
    readonly Material softMaterial, sharpMaterial;
    readonly Mesh sparkMesh;
    readonly Vector3[] ribbon = new Vector3[RibbonPoints];
    readonly Spark[] sparks = new Spark[SparkCount];
    readonly Vector3[] vertices = new Vector3[SparkCount * 6];
    readonly Color32[] colors = new Color32[SparkCount * 6];
    readonly System.Random random = new System.Random(2081);
    readonly float width;
    readonly float intensity;
    readonly float spread;
    readonly Color cyan;
    int nextSpark;
    float time, spawnCarry;
    bool firing, disposed;

    public TowerLaserBeam(Transform parent, float width = .055f, Color? tint = null,
        float intensity = 1f, float spread = 1f)
    {
        this.width = Mathf.Max(.003f, width);
        this.intensity = Mathf.Clamp01(intensity);
        this.spread = Mathf.Clamp(spread, .1f, 1f);
        cyan = tint ?? Cyan;
        root = new GameObject("Runekeeper laser");
        root.transform.SetParent(parent, false);
        softMaterial = ProjectileLabMaterials.Transparent(Color.white, 1f, softEdges: true);
        sharpMaterial = ProjectileLabMaterials.Transparent(Color.white * 1.55f, 1f);
        glow = CreateLine("Cyan halo", 2, this.width * 2.1f,
            new Color(cyan.r, cyan.g, cyan.b, Mathf.Lerp(.23f, .5f, this.intensity)), softMaterial);
        core = CreateLine("White-hot core", 2, this.width * .55f, new Color(.88f, .98f, 1f), sharpMaterial);
        ribbonA = CreateLine("Cyan helix", RibbonPoints, this.width * .36f, cyan, sharpMaterial);
        ribbonB = CreateLine("Violet helix", RibbonPoints, this.width * .28f, Violet, sharpMaterial);

        contact = new GameObject("Impact flare").transform;
        contact.SetParent(root.transform, false);
        flare = ProjectileOrbFlare.TryCreate(contact, cyan, this.width * Mathf.Lerp(5f, 10f, this.intensity),
            1.4f * this.intensity, 7f, .02f, .75f);

        var streaks = new GameObject("Arc sparks", typeof(MeshFilter), typeof(MeshRenderer));
        streaks.transform.SetParent(root.transform, false);
        sparkMesh = new Mesh { name = "Beam spark streaks", hideFlags = HideFlags.HideAndDontSave };
        sparkMesh.MarkDynamic();
        sparkMesh.vertices = vertices;
        var indices = new int[vertices.Length];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;
        sparkMesh.triangles = indices;
        streaks.GetComponent<MeshFilter>().sharedMesh = sparkMesh;
        var renderer = streaks.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = sharpMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Hide();
    }

    LineRenderer CreateLine(string name, int points, float lineWidth, Color color, Material material)
    {
        var go = new GameObject(name, typeof(LineRenderer));
        go.transform.SetParent(root.transform, false);
        var line = go.GetComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.positionCount = points;
        line.useWorldSpace = true;
        line.widthMultiplier = lineWidth;
        line.numCapVertices = 3;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.colorGradient = new Gradient
        {
            colorKeys = new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            alphaKeys = new[] { new GradientAlphaKey(color.a * .3f, 0f), new GradientAlphaKey(color.a, .15f),
                new GradientAlphaKey(color.a, .87f), new GradientAlphaKey(color.a * .55f, 1f) }
        };
        return line;
    }

    public void Show(Vector3 from, Vector3 to, float dt)
    {
        Vector3 span = to - from;
        if (span.sqrMagnitude < .0001f) { Hide(); return; }
        if (!root.activeSelf) root.SetActive(true);
        time += dt;
        Vector3 axis = span.normalized;
        Vector3 right = Perpendicular(axis);
        Vector3 up = Vector3.Cross(axis, right);
        SetLines(true);
        core.SetPosition(0, from);
        core.SetPosition(1, to);
        glow.SetPosition(0, from);
        glow.SetPosition(1, to);
        float pulse = .7f * Mathf.Sin(time * 16f) + .3f * Mathf.Sin(time * 27f);
        glow.widthMultiplier = width * Mathf.Lerp(1.15f, 2.1f, spread) *
            (1f + .13f * spread * pulse);
        DrawRibbon(ribbonA, from, span, right, up, 0f, 1f);
        DrawRibbon(ribbonB, from, span, right, up, Mathf.PI, .82f);
        contact.position = to;
        flare?.Tick(time);
        flare?.SetIntensity(intensity * (1.12f + .18f * pulse));

        AdvanceSparks(dt);
        if (!firing)
            for (int i = 0, burstCount = Mathf.RoundToInt(18f * intensity); i < burstCount; i++)
                Emit(to, axis, right, up, false);
        firing = true;
        spawnCarry += dt * 96f * intensity;
        int count = Mathf.Min(SparkCount, (int)spawnCarry);
        spawnCarry -= (int)spawnCarry;
        for (int i = 0; i < count; i++)
        {
            bool fromRibbon = nextSpark % 4 == 0;
            Emit(fromRibbon ? from + span * Range(.12f, .91f) : to, axis, right, up, fromRibbon);
        }
        UploadSparks();
    }

    void DrawRibbon(LineRenderer line, Vector3 from, Vector3 span, Vector3 right, Vector3 up, float phase, float scale)
    {
        float turns = Mathf.Clamp(span.magnitude * .43f, .5f, 3.6f);
        for (int i = 0; i < ribbon.Length; i++)
        {
            float t = i / (float)(ribbon.Length - 1);
            float angle = t * turns * 2f * Mathf.PI - time * 12f + phase;
            float taper = Mathf.Clamp01(Mathf.Min(t, 1f - t) * 7f);
            float radius = width * 3.15f * spread * scale * taper * (1f + .17f * Mathf.Sin(t * 26f + time * 19f));
            ribbon[i] = from + span * t + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
        }
        line.SetPositions(ribbon);
    }

    void Emit(Vector3 position, Vector3 axis, Vector3 right, Vector3 up, bool fromRibbon)
    {
        if (nextSpark == SparkCount) nextSpark = 0;
        float angle = Range(0f, 2f * Mathf.PI);
        Vector3 radial = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
        sparks[nextSpark++] = new Spark
        {
            position = position + radial * Range(0f, width * 1.7f),
            velocity = (radial * Range(.45f, 2.5f) - axis * Range(.2f, fromRibbon ? .85f : 2.2f)) *
                Mathf.Lerp(.55f, 1f, intensity),
            lifetime = Range(.11f, .29f),
            width = width * Range(.13f, .28f),
            violet = random.Next(4) == 0
        };
    }

    public void ReleaseSparks(float dt)
    {
        SetLines(false);
        firing = false;
        AdvanceSparks(dt);
        UploadSparks();
    }

    void AdvanceSparks(float dt)
    {
        for (int i = 0; i < sparks.Length; i++)
        {
            ref Spark spark = ref sparks[i];
            if (spark.age >= spark.lifetime) continue;
            spark.age += dt;
            spark.velocity += Vector3.down * (.9f * dt);
            spark.position += spark.velocity * dt;
        }
    }

    void UploadSparks()
    {
        for (int i = 0; i < sparks.Length; i++)
        {
            var spark = sparks[i];
            int first = i * 6;
            if (spark.age >= spark.lifetime)
            {
                Array.Clear(vertices, first, 6);
                continue;
            }
            float fade = 1f - spark.age / spark.lifetime;
            Vector3 head = root.transform.InverseTransformPoint(spark.position);
            Vector3 tail = root.transform.InverseTransformPoint(spark.position - spark.velocity * (.065f * fade));
            Vector3 direction = (head - tail).normalized;
            Vector3 side = Perpendicular(direction) * (spark.width * fade);
            Vector3 cross = Vector3.Cross(direction, side);
            vertices[first] = head + side;
            vertices[first + 1] = head - side;
            vertices[first + 2] = tail;
            vertices[first + 3] = head + cross;
            vertices[first + 4] = head - cross;
            vertices[first + 5] = tail;
            Color tint = spark.violet ? Violet : Color.Lerp(cyan, Color.white, .55f);
            tint.a = fade;
            Color32 bright = tint;
            tint.a = 0f;
            Color32 transparent = tint;
            colors[first] = colors[first + 1] = colors[first + 3] = colors[first + 4] = bright;
            colors[first + 2] = colors[first + 5] = transparent;
        }
        sparkMesh.SetVertices(vertices);
        sparkMesh.SetColors(colors);
    }

    static Vector3 Perpendicular(Vector3 axis) =>
        Vector3.Cross(Mathf.Abs(axis.y) > .92f ? Vector3.right : Vector3.up, axis).normalized;

    float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

    void SetLines(bool active)
    {
        core.enabled = glow.enabled = ribbonA.enabled = ribbonB.enabled = active;
        contact.gameObject.SetActive(active);
    }

    public void Hide()
    {
        if (root == null || !root.activeSelf) return;
        root.SetActive(false);
        Array.Clear(sparks, 0, sparks.Length);
        firing = false;
        spawnCarry = 0f;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        flare?.Dispose();
        ProjectileLabLifetime.Release(sparkMesh);
        ProjectileLabLifetime.Release(softMaterial);
        ProjectileLabLifetime.Release(sharpMaterial);
        if (root != null && Application.isPlaying) ProjectileLabLifetime.Release(root);
    }
}
