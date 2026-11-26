using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Refreshes shared stone and gold materials without rebuilding tower geometry.</summary>
[InitializeOnLoad]
public static class JusticarPaletteRefresh
{
    const string Request = ".validation/justicar-palette.request";
    const string Result = ".validation/justicar-palette.result";
    static JusticarPaletteRefresh() { EditorApplication.update += Check; }

    static void Check()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        try { Refresh(); File.WriteAllText(Result, "OK: shared limestone and gold materials refreshed; geometry and scene lighting unchanged."); }
        catch (Exception error) { File.WriteAllText(Result, error.ToString()); Debug.LogException(error); }
    }

    public static void Refresh()
    {
        const string folder = "Assets/ValleyTD/Shared/Towers/JC_Justicars/Shared/Materials/Palette/";
        foreach (var name in new[] { "Justicar Limestone", "Justicar Limestone Shade", "Justicar Limestone Edge", "Justicar Gold", "Justicar Gold Highlight" })
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(folder + name + ".mat");
            if (material == null) throw new FileNotFoundException(name);
            JusticarWatchtowerAssets.ResolveMaterial(material);
        }
        AssetDatabase.SaveAssets();
        JusticarWatchtowerAssets.CapturePreview("Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T1_Watchtower/JC_T1_Watchtower.prefab", "artifacts/JusticarStoneCheck.png");
        JusticarWatchtowerAssets.CapturePreview("Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T2_SunspireBeacon/JC_T2_SunspireBeacon.prefab", "artifacts/SunspireStoneCheck.png");
        JusticarWatchtowerAssets.CapturePreview("Assets/ValleyTD/Shared/Towers/JC_Justicars/JC_T3_SanctuaryOfGrace/JC_T3_SanctuaryOfGrace.prefab", "artifacts/SanctuaryStoneCheck.png");
    }
}
