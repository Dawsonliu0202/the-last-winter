using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ConcreteWinter.Iso.Presentation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace ConcreteWinter.Iso.Editor
{
    /// <summary>
    /// Editor entry points for the 2D isometric slice: import the authored sprite/audio
    /// kit into a single registry asset, author the playable scene with real camera and
    /// event system objects, and build the Windows player.
    /// </summary>
    public static class IsoProjectBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/ConcreteWinter_Iso.unity";
        private const string LibraryPath = IsoArtImportSettings.LibraryPath;

        [MenuItem("ConcreteWinter/Build/2D Slice/Rebuild Art Registry & Scene")]
        public static void SetupSlice()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ReimportArt();
            BuildAssetLibrary();
            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Iso] Slice assets, registry and scene are ready.");
        }

        [MenuItem("ConcreteWinter/Build/2D Slice/Build Windows Player")]
        public static void BuildWindowsPlayer()
        {
            // Re-author the registry/scene only when they are missing. Re-importing every
            // PNG on each build is slow and risks invalidating the running Editor's asset
            // database; call SetupSlice explicitly after adding or changing art.
            if (!File.Exists(ScenePath) || !File.Exists(LibraryPath) || !AssetDatabase.LoadAssetAtPath<IsoAssetLibrary>(LibraryPath))
            {
                SetupSlice();
            }
            else
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            string outputPath = Path.GetFullPath("Build/ConcreteWinter/ConcreteWinter.exe");
            foreach (string arg in Environment.GetCommandLineArgs())
            {
                if (arg.StartsWith("-buildOutput=", StringComparison.OrdinalIgnoreCase))
                {
                    outputPath = Path.GetFullPath(arg.Substring("-buildOutput=".Length));
                }
            }
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? "Build/ConcreteWinter");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Iso] Build result: {report.summary.result}, errors={report.summary.totalErrors}, size={report.summary.totalSize}, output={outputPath}");
            if (report.summary.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw new Exception("Iso slice Windows build failed.");
            }
        }

        private static void ReimportArt()
        {
            string[] folders = { IsoArtImportSettings.WorldDir, IsoArtImportSettings.UiDir };
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    Debug.LogWarning("[Iso] Art folder missing: " + folder);
                    continue;
                }
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) continue;
                    IsoArtImportSettings.Configure(importer, path);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
        }

        private static void BuildAssetLibrary()
        {
            var world = new List<Sprite>();
            var ui = new List<Sprite>();
            var sheets = new List<Texture2D>();
            var clips = new List<AudioClip>();

            CollectSprites(IsoArtImportSettings.WorldDir, world);
            CollectSprites(IsoArtImportSettings.UiDir, ui);
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { IsoArtImportSettings.WorldDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (!fileName.EndsWith("_sheet", StringComparison.OrdinalIgnoreCase)) continue;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) sheets.Add(tex);
            }
            sheets.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (AssetDatabase.IsValidFolder(IsoArtImportSettings.AudioDir))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { IsoArtImportSettings.AudioDir }))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid));
                    if (clip != null) clips.Add(clip);
                }
            }
            world.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            ui.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            clips.Sort((a, b) => string.CompareOrdinal(a.name, b.name));

            var library = AssetDatabase.LoadAssetAtPath<IsoAssetLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<IsoAssetLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            library.SetContent(world.ToArray(), ui.ToArray(), sheets.ToArray(), clips.ToArray());
            EditorUtility.SetDirty(library);
            Debug.Log($"[Iso] Registry: {world.Count} world sprites, {ui.Count} UI sprites, {sheets.Count} sheets, {clips.Count} audio clips.");
        }

        private static void CollectSprites(string folder, List<Sprite> target)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sprite != null) target.Add(sprite);
            }
        }

        private static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

            var cameraGo = new GameObject("Iso Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 540f / (2f * 32f);
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.05f, 0.07f, 1f);
            cameraGo.AddComponent<AudioListener>();

            var eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();

            var gameGo = new GameObject("Iso_Game");
            gameGo.AddComponent<IsoGame>();

            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "ConcreteWinter";
            PlayerSettings.companyName = "ConcreteWinterStudio";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.usePlayerLog = true;
            AssetDatabase.SaveAssets();
        }
    }
}
