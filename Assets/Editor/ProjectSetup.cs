using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZeroDay.EditorTools
{
    /// <summary>One-click project setup: mission data, materials, scenes, build settings and player settings.</summary>
    public static class ProjectSetup
    {
        const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        const string SocScenePath = "Assets/Scenes/SOC.unity";
        const string MaterialDir = "Assets/Resources/Materials";

        [MenuItem("ZERO-DAY/Setup Project (Run This First)")]
        public static void SetupAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            MissionAssetGenerator.Generate();
            CreateMaterials();
            ConfigurePlayerSettings();
            CreateScenes();

            EditorSceneManager.OpenScene(MenuScenePath);
            EditorUtility.DisplayDialog("ZERO//DAY",
                "Setup complete.\n\nThe MainMenu scene is open. Press Play to start the game.\n" +
                "Check the Console for any warnings.", "OK");
        }

        [MenuItem("ZERO-DAY/Create Materials")]
        public static void CreateMaterials()
        {
            EnsureFolder(MaterialDir);
            foreach (MaterialLibrary.Def def in MaterialLibrary.Definitions)
            {
                string path = MaterialDir + "/" + def.name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Standard"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                MaterialLibrary.Configure(mat, def);
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[ZERO//DAY] Materials created in " + MaterialDir);
        }

        [MenuItem("ZERO-DAY/Create Scenes")]
        public static void CreateScenes()
        {
            EnsureFolder("Assets/Scenes");

            var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Main Menu Controller").AddComponent<MainMenuController>();
            EditorSceneManager.SaveScene(menu, MenuScenePath);

            var soc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("SOC Scene Controller").AddComponent<SOCSceneController>();
            EditorSceneManager.SaveScene(soc, SocScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(SocScenePath, true)
            };
            Debug.Log("[ZERO//DAY] Scenes created and added to Build Settings: MainMenu, SOC");
        }

        [MenuItem("ZERO-DAY/Configure Player Settings")]
        public static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "ZERO-DAY";
            PlayerSettings.productName = "ZERO-DAY";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            Debug.Log("[ZERO//DAY] Player settings configured (1920x1080, windowed fullscreen, Linear colour space).");
        }

        [MenuItem("ZERO-DAY/Build Windows Player")]
        public static void BuildWindows()
        {
            if (!File.Exists(MenuScenePath) || !File.Exists(SocScenePath))
            {
                EditorUtility.DisplayDialog("ZERO//DAY", "Scenes are missing. Run 'ZERO-DAY > Setup Project' first.", "OK");
                return;
            }

            string dir = "Builds/Windows";
            Directory.CreateDirectory(dir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MenuScenePath, SocScenePath },
                locationPathName = dir + "/ZERO-DAY.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[ZERO//DAY] Build succeeded: " + Path.GetFullPath(options.locationPathName) + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB)");
                EditorUtility.RevealInFinder(options.locationPathName);
            }
            else
            {
                Debug.LogError("[ZERO//DAY] Build failed: " + report.summary.result + " (" + report.summary.totalErrors + " errors). See the Console.");
            }
        }

        static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
