using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValleyTD.ProjectileLab;

[CustomEditor(typeof(ProjectileLabController))]
public sealed class ProjectileLabControllerEditor : Editor
{
    const string PresetFolder = "Assets/ValleyTD/Playtests/ProjectileLab/Draft Presets";
    const string ExportFolder = "Assets/ValleyTD/Shared/Projectiles/Exports";
    const float OverviewSize = 8.25f;
    Editor presetEditor;
    bool sceneSetup;
    bool targetMotion;
    bool compareTurrets;

    void OnEnable() => EditorApplication.delayCall += StartDefaultLoop;

    void StartDefaultLoop()
    {
        if (!ProjectileLabPreview.IsRunning && target is ProjectileLabController lab &&
            lab != null && lab.gameObject.scene.IsValid() && lab.loopPreview && !Application.isPlaying)
            ProjectileLabPreview.Fire(lab, true);
    }

    static void RefreshPreview(ProjectileLabController lab)
    {
        if (Application.isPlaying) return;
        if (lab.loopPreview) ProjectileLabPreview.Fire(lab, true, continueTargetMotion: true);
        else ProjectileLabPreview.Stop();
    }

    public override void OnInspectorGUI()
    {
        var lab = (ProjectileLabController)target;
        serializedObject.Update();
        EditorGUILayout.LabelField("Projectile", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("comparisonSlot"), new GUIContent("Preview From"));
        if (lab.UsesSceneTower)
            DrawSceneTower(lab);
        if (EditorGUI.EndChangeCheck())
        {
            serializedObject.ApplyModifiedProperties();
            RefreshPreview(lab);
        }

        if (lab.comparisonSlot == ProjectileLabController.ComparisonSlot.Default)
            EditorGUILayout.PropertyField(serializedObject.FindProperty("preset"));
        else if (lab.UsesSceneTower && lab.sceneTower != null &&
            !EditorUtility.IsPersistent(lab.sceneTower) && lab.sceneTower.gameObject.scene == lab.gameObject.scene)
        {
            var tower = new SerializedObject(lab.sceneTower);
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(tower.FindProperty("projectilePrefab"));
            if(EditorGUI.EndChangeCheck())
            {
                // Choosing a new launcher should use that launcher's preset.
                tower.FindProperty("projectilePreset").objectReferenceValue=null;
                if(tower.ApplyModifiedProperties())RefreshPreview(lab);
            }
            EditorGUI.BeginChangeCheck();
            var preset=(ProjectilePreset)EditorGUILayout.ObjectField(new GUIContent("Projectile Preset", "The asset whose flight and impact settings are edited below."),lab.CurrentPreset,typeof(ProjectilePreset),false);
            if(EditorGUI.EndChangeCheck())tower.FindProperty("projectilePreset").objectReferenceValue=preset;
            if (tower.ApplyModifiedProperties()) RefreshPreview(lab);
        }
        else if (IsSceneTurret(lab, lab.SelectedTurret))
        {
            var launcher = new SerializedObject(lab.SelectedTurret);
            EditorGUILayout.PropertyField(launcher.FindProperty("preset"));
            launcher.ApplyModifiedProperties();
        }
        serializedObject.ApplyModifiedProperties();
        DrawPresetLibrary(lab);
        serializedObject.Update();
        compareTurrets = EditorGUILayout.Foldout(compareTurrets, "Compare Turrets", true);
        if (compareTurrets)
        {
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("turretA"), new GUIContent("Turret A"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("turretB"), new GUIContent("Turret B"));
            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
                RefreshPreview(lab);
            }
            DrawTurretToggle(lab, lab.turretA, "A");
            DrawTurretToggle(lab, lab.turretB, "B");
            if (!lab.UsesSceneTower && lab.comparisonSlot != ProjectileLabController.ComparisonSlot.Default && !lab.CanPreview)
                EditorGUILayout.HelpBox("Assign and enable the selected scene turret to preview.", MessageType.Info);
        }
        sceneSetup = EditorGUILayout.Foldout(sceneSetup, "Scene References", true);
        if (sceneSetup)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(serializedObject.FindProperty("muzzle"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("target"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("turretPivot"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("towerGroup"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("previewCamera"));
            EditorGUI.indentLevel--;
        }
        targetMotion = EditorGUILayout.Foldout(targetMotion, "Target Motion", true);
        if (targetMotion)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(serializedObject.FindProperty("autoFire"), new GUIContent("Auto Fire in Play Mode"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("moveTarget"), new GUIContent("Zigzag Target"));
            if (serializedObject.FindProperty("moveTarget").boolValue)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("movementWidth"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("movementSpeed"));
            }
            EditorGUI.indentLevel--;
        }
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.Space();
        DrawCamera(lab);
        EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
        if (lab.UsesSceneTower && lab.sceneTower != null && lab.CurrentPreset == null)
            EditorGUILayout.HelpBox("Assign a Projectile Preset above to preview this tower's shots.", MessageType.Info);
        if (!Application.isPlaying)
        {
            using (new EditorGUI.DisabledScope(!lab.CanPreview || lab.CurrentPreset == null || lab.target == null))
                if (GUILayout.Button("Preview Impact")) ProjectileLabPreview.Impact(lab);
            EditorGUILayout.HelpBox("Tune, then click Fire volley. Preview runs in Scene View without Play Mode. Each click restarts with your latest settings.", MessageType.None);
            using (new EditorGUI.DisabledScope(!lab.CanPreview || lab.CurrentPreset == null || lab.CurrentMuzzle == null || lab.target == null))
            {
                if (GUILayout.Button("Fire volley (preview)")) ProjectileLabPreview.Fire(lab, lab.loopPreview);
            }
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("loopPreview"), new GUIContent("Loop Preview"));
            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
                RefreshPreview(lab);
            }
            using (new EditorGUI.DisabledScope(!ProjectileLabPreview.IsRunning))
                if (GUILayout.Button("Stop / Clear preview")) ProjectileLabPreview.Stop();
        }
        else
        {
            if (GUILayout.Button("Fire volley")) lab.Fire();
            if (GUILayout.Button("Clear shots")) lab.ClearShots();
        }
        if (lab.CurrentPreset != null)
        {
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(lab.UsesSceneTower
                ? "Edits apply to the prefab's preset. Export Prefab makes a separate version you can assign above."
                : "Edits apply to the selected preset asset. Use Save As to keep a separate version.", MessageType.Info);
            CreateCachedEditor(lab.CurrentPreset, null, ref presetEditor);
            presetEditor.OnInspectorGUI();
        }
    }

    static void DrawCamera(ProjectileLabController lab)
    {
        var camera = lab.previewCamera;
        if (camera == null || !camera.orthographic || lab.target == null) return;

        EditorGUILayout.LabelField("Lab Camera", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        float zoom = EditorGUILayout.Slider("Zoom", OverviewSize / camera.orthographicSize, .5f, 6f);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(camera, "Zoom Lab Camera");
            camera.orthographicSize = OverviewSize / zoom;
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(!lab.UsesSceneTower || lab.sceneTower == null))
            {
                if (GUILayout.Button("Frame Tower + Target"))
                {
                    float span = lab.moveTarget ? 1f + 2f * lab.movementWidth : 1f;
                    var bounds = new Bounds(ProjectileLabPreview.TargetCenter(lab.target), new Vector3(span, 1f, span));
                    foreach (var renderer in lab.sceneTower.GetComponentsInChildren<MeshRenderer>())
                        if (renderer.enabled) bounds.Encapsulate(renderer.bounds);
                    SetCameraFrame(camera, bounds);
                }
            }
            if (GUILayout.Button("Reset Overview"))
                SetCameraFrame(camera, new Bounds(ProjectileLabPreview.TargetCenter(lab.target) - Vector3.up * .5f, Vector3.zero),
                    OverviewSize);
        }
    }

    static void SetCameraFrame(Camera camera, Bounds bounds, float overviewSize = 0f)
    {
        Undo.RecordObjects(new UnityEngine.Object[] { camera, camera.transform }, "Frame Lab Camera");
        var right = camera.transform.right;
        var up = camera.transform.up;
        var offset = bounds.center - camera.transform.position;
        camera.transform.position += right * Vector3.Dot(offset, right) + up * Vector3.Dot(offset, up);
        var extents = bounds.extents;
        float halfWidth = Mathf.Abs(right.x) * extents.x + Mathf.Abs(right.y) * extents.y + Mathf.Abs(right.z) * extents.z;
        float halfHeight = Mathf.Abs(up.x) * extents.x + Mathf.Abs(up.y) * extents.y + Mathf.Abs(up.z) * extents.z;
        camera.orthographicSize = overviewSize > 0f ? overviewSize :
            Mathf.Max(1.25f, Mathf.Max(halfWidth / Mathf.Max(.2f, camera.aspect), halfHeight) + .45f);
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    void DrawSceneTower(ProjectileLabController lab)
    {
        var selected = serializedObject.FindProperty("sceneTower");
        if (lab.towerGroup == null)
        {
            EditorGUILayout.PropertyField(selected, new GUIContent("Scene Tower"));
            return;
        }

        var towers = lab.towerGroup.GetComponentsInChildren<ModularTower>(true);
        var labels = new string[towers.Length + 1];
        labels[0] = "Select a tower";
        for (int i = 0; i < towers.Length; i++)
        {
            var tower = towers[i].transform;
            labels[i + 1] = tower.parent != lab.towerGroup ? tower.parent.name + "/" + tower.name : tower.name;
        }

        int index = Array.IndexOf(towers, lab.sceneTower) + 1;
        int choice = EditorGUILayout.Popup("Scene Tower", index, labels);
        if (choice != index) selected.objectReferenceValue = choice == 0 ? null : towers[choice - 1];
    }

    static void DrawPresetLibrary(ProjectileLabController lab)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            if (!lab.UsesSceneTower)
            {
                using (new EditorGUI.DisabledScope(lab.comparisonSlot != ProjectileLabController.ComparisonSlot.Default &&
                    !IsSceneTurret(lab, lab.SelectedTurret)))
                    if (GUILayout.Button("Preset Library")) OpenLibrary(lab);
            }
            using (new EditorGUI.DisabledScope(lab.CurrentPreset == null))
            {
                if (!lab.UsesSceneTower && GUILayout.Button("Save As…")) SaveAs(lab);
                if (GUILayout.Button("Ping Asset")) EditorGUIUtility.PingObject(lab.CurrentPreset);
            }
        }
        using (new EditorGUI.DisabledScope(lab.CurrentPreset == null || Application.isPlaying))
            if (GUILayout.Button("Export Prefab")) ExportPrefab(lab.CurrentPreset);
    }

    static bool IsSceneTurret(ProjectileLabController lab, ProjectileLauncher turret) =>
        turret != null && !EditorUtility.IsPersistent(turret) && turret.gameObject.scene == lab.gameObject.scene;

    static void DrawTurretToggle(ProjectileLabController lab, ProjectileLauncher turret, string slot)
    {
        if (!IsSceneTurret(lab, turret) || lab.transform.IsChildOf(turret.transform)) return;
        var turretObject = turret.gameObject;
        bool active = EditorGUILayout.Toggle("Show Turret " + slot, turretObject.activeSelf);
        if (active == turretObject.activeSelf) return;
        Undo.RecordObject(turretObject, "Toggle Turret " + slot);
        turretObject.SetActive(active);
        PrefabUtility.RecordPrefabInstancePropertyModifications(turretObject);
        ProjectileLabPreview.Stop();
    }

    static void OpenLibrary(ProjectileLabController lab)
    {
        var menu = new GenericMenu { allowDuplicateNames = true };
        var entries = AssetDatabase.FindAssets("t:ProjectilePreset", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Distinct()
            .OrderBy(path => Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase)
            .ThenBy(path => path, StringComparer.Ordinal);
        foreach (string path in entries)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ProjectilePreset>(path);
            if (asset == null) continue;
            var label = new GUIContent(Path.GetFileNameWithoutExtension(path), path);
            menu.AddItem(label, lab.CurrentPreset == asset, () => AssignPreset(lab, asset));
        }
        if (menu.GetItemCount() == 0) menu.AddDisabledItem(new GUIContent("No projectile presets found"));
        menu.ShowAsContext();
    }

    static void SaveAs(ProjectileLabController lab)
    {
        var source = lab.CurrentPreset;
        if (source == null) return;
        string folder = AssetDatabase.IsValidFolder(PresetFolder) ? PresetFolder : "Assets";
        string path = EditorUtility.SaveFilePanelInProject(
            "Save Projectile Preset", source.name + " Variant", "asset", "Choose a name for this version.", folder);
        if (string.IsNullOrEmpty(path)) return;

        path = AssetDatabase.GenerateUniqueAssetPath(path);
        var copy = Instantiate(source);
        copy.name = Path.GetFileNameWithoutExtension(path);
        copy.hideFlags = HideFlags.None;
        AssetDatabase.CreateAsset(copy, path);
        AssetDatabase.SaveAssetIfDirty(copy);
        AssignPreset(lab, copy);
        EditorGUIUtility.PingObject(copy);
    }

    static void AssignPreset(ProjectileLabController lab, ProjectilePreset preset)
    {
        if (lab == null || preset == null) return;
        UnityEngine.Object owner = lab;
        if (lab.comparisonSlot != ProjectileLabController.ComparisonSlot.Default)
        {
            if (!IsSceneTurret(lab, lab.SelectedTurret)) return;
            owner = lab.SelectedTurret;
        }
        var ownerObject = new SerializedObject(owner);
        ownerObject.FindProperty("preset").objectReferenceValue = preset;
        ownerObject.ApplyModifiedProperties();
        ProjectileLabPreview.Stop();
    }

    static void ExportPrefab(ProjectilePreset source)
    {
        if (!AssetDatabase.IsValidFolder("Assets/ValleyTD/Shared/Projectiles")) AssetDatabase.CreateFolder("Assets/ValleyTD/Shared", "Projectiles");
        if (!AssetDatabase.IsValidFolder(ExportFolder)) AssetDatabase.CreateFolder("Assets/ValleyTD/Shared/Projectiles", "Exports");
        string presets = ExportFolder + "/Presets";
        if (!AssetDatabase.IsValidFolder(presets)) AssetDatabase.CreateFolder(ExportFolder, "Presets");

        string name = source.name;
        foreach (char invalid in Path.GetInvalidFileNameChars()) name = name.Replace(invalid, '_');
        string prefabPath = AssetDatabase.GenerateUniqueAssetPath(ExportFolder + "/" + name + ".prefab");
        name = Path.GetFileNameWithoutExtension(prefabPath);
        string presetPath = AssetDatabase.GenerateUniqueAssetPath(presets + "/" + name + ".asset");
        var copy = Instantiate(source);
        copy.name = name;
        copy.hideFlags = HideFlags.None;
        AssetDatabase.CreateAsset(copy, presetPath);
        var previewScene = EditorSceneManager.NewPreviewScene();
        bool saved = false;
        try
        {
            var root = new GameObject(name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, previewScene);
            root.AddComponent<ProjectileLauncher>().preset = copy;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out saved);
            if (saved && prefab != null) EditorGUIUtility.PingObject(prefab);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(previewScene);
            if (!saved) AssetDatabase.DeleteAsset(presetPath);
        }
    }

    void OnDisable()
    {
        EditorApplication.delayCall -= StartDefaultLoop;
        if (presetEditor != null) DestroyImmediate(presetEditor);
    }
}
