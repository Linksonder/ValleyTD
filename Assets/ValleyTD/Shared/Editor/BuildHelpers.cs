using System.IO;
using System;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the game player, including multiplayer and singleplayer scenes.
public static class BuildHelpers
{
    [MenuItem("Valley TD Tools/Build/Build Test Player")]
    public static void BuildPlayer()
    {
        string output=Path.GetFullPath("Builds/Multiplayer/ValleyDuels.exe");
        BuildWindowsPlayer(output, BuildOptions.Development);
    }

    public static void BuildWindowsPlayer(string output, BuildOptions options)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{MatchSetup.MenuScene,MatchSetup.BoardScene,MultiplayerSceneSetup.Overview,MatchSetup.SoloBoardScene},locationPathName=output,target=BuildTarget.StandaloneWindows64,
            options=options
        });
        if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(report.summary.result.ToString());
        Debug.Log("DUEL_PLAYER_BUILD_OK: "+output);
    }
}

// Kept beside the test build so both entry points use the same game scenes.
public sealed class GitHubReleaseWindow : EditorWindow
{
    [SerializeField] string version;
    [SerializeField] string releaseTitle;
    [SerializeField] string notes = "";
    [SerializeField] bool draft = true;
    bool busy;
    string status = "";
    Vector2 notesScroll;

    [MenuItem("Valley TD Tools/Build/Build and Upload GitHub Release", false, 1)]
    static void Open()
    {
        var window = GetWindow<GitHubReleaseWindow>("GitHub Release");
        window.minSize = new Vector2(440, 380);
        if (string.IsNullOrEmpty(window.version)) window.version = PlayerSettings.bundleVersion;
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Windows x64 release", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Builds the game, creates a ZIP, then uploads it with GitHub CLI (gh). Install gh and run 'gh auth login' once. Source commits are not pushed.", MessageType.Info);
        using (new EditorGUI.DisabledScope(busy))
        {
            version = EditorGUILayout.TextField("Version", version);
            releaseTitle = EditorGUILayout.TextField("Title (optional)", releaseTitle);
            EditorGUILayout.LabelField("Release notes");
            notesScroll = EditorGUILayout.BeginScrollView(notesScroll, GUILayout.MinHeight(100));
            notes = EditorGUILayout.TextArea(notes, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
            draft = EditorGUILayout.Toggle("Create as draft", draft);
            if (GUILayout.Button("Build & Upload")) BuildAndUpload();
        }
        EditorGUILayout.HelpBox(string.IsNullOrEmpty(status) ? "Output: Builds/Releases. Uses the GitHub repository for this checkout and its default branch." : status, MessageType.None);
    }

    async void BuildAndUpload()
    {
        string number = (version ?? "").Trim();
        if (number.StartsWith("v", StringComparison.Ordinal)) number = number.Substring(1);
        if (!Regex.IsMatch(number, @"^\d+\.\d+\.\d+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$"))
        {
            status = "Enter a version such as 0.2.0 or 0.2.0-beta.1.";
            return;
        }
        string tag = "v" + number;
        string title = string.IsNullOrWhiteSpace(releaseTitle) ? "Valley TD " + tag : releaseTitle.Trim();
        string releaseNotes = notes;
        bool createDraft = draft;
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        busy = true;
        // Prevent an assembly reload from interrupting the upload after the build.
        EditorApplication.LockReloadAssemblies();
        try
        {
            SetStatus("Checking GitHub CLI and repository...");
            await RunGh(root, "auth status");
            string repo = (await RunGh(root, "repo view --json nameWithOwner --jq .nameWithOwner")).Trim();
            if (!Regex.IsMatch(repo, @"^[\w.-]+/[\w.-]+$")) throw new Exception("Could not identify the GitHub repository.");
            string refsJson = await RunGh(root, "api repos/" + repo + "/git/matching-refs/tags/" + tag);
            var refs = JsonUtility.FromJson<TagRefs>("{\"items\":" + refsJson + "}");
            foreach (var entry in refs.items)
                if (entry.@ref == "refs/tags/" + tag) throw new Exception("Tag " + tag + " already exists. Choose a new version.");

            if (!EditorUtility.DisplayDialog("Build GitHub release", "Build " + tag + " and upload to " + repo + " as " + (createDraft ? "a draft" : "a published release") + "?\n\nThe tag will use the repository's default branch. Commit and push your source first if it should match this build.", "Build & Upload", "Cancel")) return;

            string releaseRoot = Path.Combine(root, "Builds", "Releases");
            // A fresh folder prevents stale files from earlier builds entering the ZIP.
            string outputFolder = Path.Combine(releaseRoot, tag + "-" + Guid.NewGuid().ToString("N"));
            string zip = outputFolder + "-Windows-x64.zip";
            SetStatus("Building Windows player...");
            string previousVersion = PlayerSettings.bundleVersion;
            try
            {
                PlayerSettings.bundleVersion = number;
                BuildHelpers.BuildWindowsPlayer(Path.Combine(outputFolder, "ValleyDuels.exe"), BuildOptions.None);
            }
            finally { PlayerSettings.bundleVersion = previousVersion; }

            SetStatus("Creating ZIP...");
            await Task.Run(() => ZipFile.CreateFromDirectory(outputFolder, zip, System.IO.Compression.CompressionLevel.Optimal, false));
            string notesPath = outputFolder + "-notes.txt";
            File.WriteAllText(notesPath, releaseNotes ?? "");
            SetStatus("Uploading " + tag + "...");
            string result = await RunGh(root, "release create " + Quote(tag) + " " + Quote(zip) + " --repo " + Quote(repo) + " --title " + Quote(title) + " --notes-file " + Quote(notesPath) + (createDraft ? " --draft" : ""));
            SetStatus("Release uploaded: " + result.Trim());
            Debug.Log("GITHUB_RELEASE_OK: " + result.Trim() + "\nZIP: " + zip);
        }
        catch (Exception ex)
        {
            SetStatus("Release failed: " + ex.Message + " Local build files are kept in Builds/Releases.");
            Debug.LogError(status);
        }
        finally
        {
            busy = false;
            EditorApplication.UnlockReloadAssemblies();
            Repaint();
        }
    }

    void SetStatus(string value) { status = value; Repaint(); }

    [Serializable] sealed class TagRef { public string @ref; }
    [Serializable] sealed class TagRefs { public TagRef[] items; }

    // Windows command-line quoting; no shell is used to execute user input.
    static string Quote(string value)
    {
        string escaped = Regex.Replace(value, @"(\\*)""", match =>
            new string('\\', (match.Length - 1) * 2 + 1) + "\"");
        escaped = Regex.Replace(escaped, @"\\+$", match => match.Value + match.Value);
        return "\"" + escaped + "\"";
    }

    static Task<string> RunGh(string root, string arguments)
    {
        return Task.Run(async () =>
        {
            using (var process = new System.Diagnostics.Process())
            {
                process.StartInfo = new System.Diagnostics.ProcessStartInfo("gh", arguments)
                {
                    WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true
                };
                process.StartInfo.EnvironmentVariables["GH_PROMPT_DISABLED"] = "1";
                process.StartInfo.EnvironmentVariables["GH_PAGER"] = "cat";
                process.Start();
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                process.WaitForExit();
                string output = await stdout;
                string error = await stderr;
                if (process.ExitCode != 0) throw new Exception("gh " + arguments + " failed:\n" + error);
                return output;
            }
        });
    }
}
