using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class DioramaSurfaceTextures
{
    public static void Apply()
    {
        ApplyGrass();
        ApplyRock();
    }

    [MenuItem("Tools/Tower Defense/Update Rock Relief")]
    public static void ApplyRock()
    {
        Texture2D rock = GetTexture("DioramaRockPlates", Rock, 1024);
        SetTexture("HexRock", rock, GetNormal("DioramaRockPlatesNormal", RockRelief, rebuild: true), .75f);
        Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/HexTile/HexRock.mat");
        if (material != null)
        {
            Color stone = new Color(.56f, .54f, .46f);
            material.SetColor("_BaseColor", stone);
            material.SetColor("_Color", stone);
            EditorUtility.SetDirty(material);
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Tower Defense/Update Faceted Grass")]
    public static void ApplyGrass()
    {
        Texture2D grass = GetTexture("DioramaFacetedGrass", FacetedGrass, 1024);
        SetTexture("HexGrass", grass, GetNormal("DioramaFacetedGrassNormal", Grass, rebuild: true), .16f);
        ApplyGroundGrass();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Tower Defense/Match Ground Grass To Hexes")]
    public static void ApplyGroundGrass()
    {
        Material grass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/HexTile/HexGrass.mat");
        Material ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/HexTile/DioramaGround.mat");
        GameObject floor = GameObject.Find("Diorama Ground");
        if (grass == null || ground == null || floor == null ||
            !floor.TryGetComponent(out MeshFilter mesh) || mesh.sharedMesh == null)
            return;

        // Hex top UVs are measured in grid units. A plane maps its entire width to 0..1.
        Vector3 size = mesh.sharedMesh.bounds.size;
        Vector3 scale = floor.transform.lossyScale;
        Vector2 density = grass.GetTextureScale("_BaseMap");
        Vector2 tiling = new Vector2(size.x * Mathf.Abs(scale.x) * density.x,
            size.z * Mathf.Abs(scale.z) * density.y);
        Undo.RecordObject(ground, "Match Ground Grass To Hexes");
        ground.SetColor("_BaseColor", grass.GetColor("_BaseColor"));
        ground.SetColor("_Color", grass.GetColor("_BaseColor"));
        foreach (string property in new[] { "_BaseMap", "_MainTex" })
        {
            ground.SetTexture(property, grass.GetTexture("_BaseMap"));
            ground.SetTextureScale(property, tiling);
            ground.SetTextureOffset(property, Vector2.zero);
        }
        ground.SetTexture("_BumpMap", grass.GetTexture("_BumpMap"));
        ground.SetFloat("_BumpScale", grass.GetFloat("_BumpScale"));
        if (grass.IsKeywordEnabled("_NORMALMAP")) ground.EnableKeyword("_NORMALMAP");
        else ground.DisableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssets();
    }
    private static Texture2D GetTexture(string name, Func<float, float, Color> sample, int size = 512)
    {
        string path = "Assets/Resources/HexTile/" + name + ".asset";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        bool createAsset = texture == null;
        if (createAsset)
        {
            texture = new Texture2D(size, size, TextureFormat.RGB24, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
        }
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = sample((float)x / size, (float)y / size);
        texture.SetPixels(pixels);
        texture.Apply();
        if (createAsset)
            AssetDatabase.CreateAsset(texture, path);
        else
            EditorUtility.SetDirty(texture);
        return texture;
    }

    private static Color Grass(float u, float v)
    {
        float broad = Mathf.PerlinNoise(u * 7f + 12f, v * 7f + 31f);
        float grain = Mathf.PerlinNoise(u * 180f + 4f, v * 180f + 8f);
        float value = .82f + .15f * broad + .06f * grain;
        int x = Mathf.FloorToInt(u * 512);
        int y = Mathf.FloorToInt(v * 512);
        uint hash = unchecked((uint)((x / 8) * 73856093 ^ (y / 8) * 19349663));
        float localX = x % 8 - (2f + ((hash >> 4) & 3));
        float localY = y % 8 - (2f + ((hash >> 8) & 3));
        float baseAngle = (hash & 1023) / 1023f * Mathf.PI * 2f;
        for (int blade = 0; blade < 2; blade++)
        {
            float angle = baseAngle + blade * 1.2f;
            float along = localX * Mathf.Cos(angle) + localY * Mathf.Sin(angle);
            float across = -localX * Mathf.Sin(angle) + localY * Mathf.Cos(angle);
            float length = 2.5f + ((hash >> 12) & 3);
            if (along > 0f && along < length && Mathf.Abs(across) < .65f - along * .06f)
                value += .08f;
        }
        return new Color(value, value, value * (.91f + .08f * broad));
    }

    private static Color FacetedGrass(float u, float v)
    {
        Vector2 point = new Vector2(u, v) * 8f;
        int column = Mathf.FloorToInt(point.x);
        int row = Mathf.FloorToInt(point.y);
        for (int y = row - 1; y <= row + 1; y++)
        {
            for (int x = column - 1; x <= column + 1; x++)
            {
                Vector2 a = GrassCorner(x, y);
                Vector2 b = GrassCorner(x + 1, y);
                Vector2 c = GrassCorner(x + 1, y + 1);
                Vector2 d = GrassCorner(x, y + 1);
                uint seed = GrassHash(x, y);
                float shade;
                bool found;
                if (((x + y) & 1) == 0)
                    found = TryGrassTriangle(point, a, b, c, seed, out shade) ||
                            TryGrassTriangle(point, a, c, d, seed + 317, out shade);
                else
                    found = TryGrassTriangle(point, a, b, d, seed, out shade) ||
                            TryGrassTriangle(point, b, c, d, seed + 317, out shade);
                if (found)
                    return Grass(u, v) * new Color(shade, shade, shade * .97f);
            }
        }
        return Grass(u, v);
    }

    private static uint GrassHash(int x, int y)
    {
        uint value = unchecked((uint)((x & 7) * 73856093 ^ (y & 7) * 19349663 ^ 83492791));
        value ^= value >> 13;
        return unchecked(value * 1274126177u);
    }

    private static Vector2 GrassCorner(int x, int y)
    {
        uint hash = GrassHash(x, y);
        float offsetX = ((hash & 255) / 255f - .5f) * .42f;
        float offsetY = (((hash >> 8) & 255) / 255f - .5f) * .42f;
        return new Vector2(x + offsetX, y + offsetY);
    }

    private static bool TryGrassTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c, uint seed, out float shade)
    {
        float area = Cross(b - a, c - a);
        float first = Cross(b - point, c - point) / area;
        float second = Cross(c - point, a - point) / area;
        float third = 1f - first - second;
        shade = 1f;
        if (first < -.00001f || second < -.00001f || third < -.00001f)
            return false;
        float edgeDistance = Mathf.Min(first * area / (b - c).magnitude,
            Mathf.Min(second * area / (c - a).magnitude, third * area / (a - b).magnitude));
        float edgeHighlight = (1f - Mathf.SmoothStep(0f, .02f, edgeDistance)) * .035f;
        shade = .86f + (seed % 1009) / 1008f * .24f + edgeHighlight;
        return true;
    }

    private static float Cross(Vector2 first, Vector2 second)
    {
        return first.x * second.y - first.y * second.x;
    }

    private static Color Rock(float u, float v)
    {
        return RockSurface(u, v, false);
    }

    private static Color RockRelief(float u, float v)
    {
        return RockSurface(u, v, true);
    }

    private static Color RockSurface(float u, float v, bool heightMap)
    {
        float layer = v * 3f + .025f * Mathf.Sin(u * Mathf.PI * 8f);
        int row = Mathf.FloorToInt(layer);
        float y = Mathf.Repeat(layer, 1f);
        float rowShift = (GrassHash(0, row) & 255) / 255f;
        float column = u * 4f + rowShift + .08f * (y - .5f);
        int index = Mathf.FloorToInt(column);
        float x = Mathf.Repeat(column, 1f);
        uint hash = GrassHash(index, row);
        float variation = (hash % 1009) / 1008f;
        float distanceToEdge = Mathf.Min(Mathf.Min(x, 1f - x), Mathf.Min(y, 1f - y));
        float bevel = Mathf.Clamp01(distanceToEdge / .035f);
        float grain = Mathf.PerlinNoise(u * 90f + 8f, v * 90f + 3f);
        float slopeX = ((hash & 1) == 0 ? 1f : -1f) * (x - .5f);
        float slopeY = ((hash & 2) == 0 ? 1f : -1f) * (y - .5f);
        float slope = slopeX * .10f + slopeY * .07f;
        float value;
        if (heightMap)
            value = .22f + bevel * (.28f + variation * .18f) + slope + grain * .015f;
        else
            value = .81f + variation * .20f + slope + grain * .025f - (1f - bevel) * .10f;
        return new Color(value, value, value);
    }

    private static Texture2D GetNormal(string name, Func<float, float, Color> sample, bool rebuild = false)
    {
        const int size = 512;
        string path = "Assets/Resources/HexTile/" + name + ".png";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null && !rebuild)
            return existing;
        var texture = new Texture2D(size, size, TextureFormat.RGB24, false, true);
        var pixels = new Color[size * size];
        const float step = 1f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float v = (float)y / size;
                float dx = sample(Mathf.Repeat(u + step, 1f), v).grayscale - sample(Mathf.Repeat(u - step, 1f), v).grayscale;
                float dy = sample(u, Mathf.Repeat(v + step, 1f)).grayscale - sample(u, Mathf.Repeat(v - step, 1f)).grayscale;
                Vector3 normal = new Vector3(-dx * 5f, -dy * 5f, 1f).normalized;
                pixels[y * size + x] = new Color(normal.x * .5f + .5f, normal.y * .5f + .5f, normal.z * .5f + .5f);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.NormalMap;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 4;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void SetTexture(string materialName, Texture texture, Texture normal, float scale)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/HexTile/" + materialName + ".mat");
        if (material == null)
            return;
        material.SetTexture("_BaseMap", texture);
        material.SetTextureScale("_BaseMap", Vector2.one * scale);
        material.SetTexture("_BumpMap", normal);
        material.SetFloat("_BumpScale", .65f);
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);
    }
}


