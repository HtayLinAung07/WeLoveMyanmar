using System.IO;
using System.Linq;
using Eldoria;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eldoria.Editor
{
    public static class ProjectSetup
    {
        private const string ScenePath = "Assets/Scenes/Willowmere.unity";
        private const string ResourcePrefabPath = "Assets/Resources/Prefabs";
        private const string MaterialPath = "Assets/Materials";

        [MenuItem("Eldoria/Create Bagan panorama material")]
        public static void CreateBaganPanoramaMaterial()
        {
            const string materialPath = "Assets/Resources/Environment/BaganPanoramicSky.mat";
            const string texturePath = "Assets/Resources/Environment/BaganSunrisePanorama.png";
            Texture2D panorama = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            Shader shader = Shader.Find("Skybox/Panoramic");
            if (panorama == null || shader == null)
                throw new System.Exception("The Bagan panorama texture or Skybox/Panoramic shader is unavailable.");

            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "Bagan sunrise photographic panorama" };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else
            {
                material.shader = shader;
            }
            material.SetTexture("_MainTex", panorama);
            if (material.HasProperty("_Mapping")) material.SetFloat("_Mapping", 1f);
            if (material.HasProperty("_ImageType")) material.SetFloat("_ImageType", 0f);
            if (material.HasProperty("_Rotation")) material.SetFloat("_Rotation", 0f);
            if (material.HasProperty("_Tint")) material.SetColor("_Tint", Color.white);
            if (material.HasProperty("_Exposure")) material.SetFloat("_Exposure", 1f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Created and saved the Bagan panorama sky material.");
        }

        [MenuItem("Eldoria/Generate playable scene")]
        public static void GeneratePlayableProject()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Materials");
            Directory.CreateDirectory("Assets/Resources/Prefabs");
            CreateMaterial("BaganPlain", new Color(0.66f,0.53f,0.34f), 0.02f);
            CreateMaterial("Ayeyarwady", new Color(0.22f,0.39f,0.39f), 0.48f);
            CreateMaterial("Tamarind", new Color(0.40f,0.40f,0.20f), 0.04f);
            CreateMaterial("Bark", new Color(0.29f,0.20f,0.13f), 0.04f);
            CreateMaterial("Moonleaf", new Color(0.28f,0.75f,0.49f), 0.24f);
            CreatePrefabs();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject game = new GameObject("Eldoria Game");
            game.AddComponent<GameBootstrap>();
            game.AddComponent<GameUI>();
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 3f, -9f);
            cameraObject.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            // Runtime content, UI, camera and lighting are built by GameBootstrap.
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "Eldoria Studio";
            // Keep the established product name so Application.persistentDataPath
            // continues to resolve the existing account and save files.
            PlayerSettings.productName = "Eldoria: The Verdant Reach";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.eldoria.verdantreach");
            EditorSettings.serializationMode = SerializationMode.ForceText;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Eldoria project setup complete. Scene saved to " + ScenePath);
        }

        [MenuItem("Eldoria/Build Windows executable")]
        public static void BuildWindows()
        {
            GenerateIfMissing();
            MixamoAssetSetup.SetupMixamoCharacter();
            // Keep the new transit build isolated from a running Eldoria.exe and its
            // loaded data files. Unity's player data directory follows the exe name.
            string output = Path.GetFullPath("Builds/Windows/Eldoria_Bagan.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Windows build result: " + report.summary.result + " | output: " + output + " | size: " + report.summary.totalSize + " bytes");
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Windows build failed. Check the Unity editor log for details.");
        }

        [MenuItem("Eldoria/Build Web for Vercel")]
        public static void BuildWeb()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new System.Exception("Web Build Support is not installed for this Unity Editor. Add Web Build Support in Unity Hub, then run this command again.");

            // Unity can report a successful player build while its Web post-process
            // callback rejects the target if the Editor is still on Windows. Switch
            // the active platform first so the Web support module is fully loaded.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new System.Exception("Could not switch the active build target to Web. Open Build Profiles and select Web, then retry.");

            GenerateIfMissing();
            MixamoAssetSetup.SetupMixamoCharacter();
            PlayerSettings.companyName = "Eldoria Studio";
            PlayerSettings.productName = "Eldoria: The Verdant Reach";
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            string output = Path.GetFullPath("Builds/WebGL");
            Directory.CreateDirectory(output);
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Web build result: " + report.summary.result + " | output: " + output + " | size: " + report.summary.totalSize + " bytes");
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Web build failed. Check the Unity editor log for details.");
        }

        [MenuItem("Eldoria/Build Android APK")]
        public static void BuildAndroid()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new System.Exception("Android Build Support is not installed for this Unity Editor. Add Android Build Support, Android SDK & NDK Tools, and OpenJDK in Unity Hub, then run this command again.");

            GenerateIfMissing();
            PlayerSettings.companyName = "Eldoria Studio";
            PlayerSettings.productName = "Eldoria: The Verdant Reach";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.eldoria.verdantreach");
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;

            string output = Path.GetFullPath("Builds/Android/Eldoria_Bagan.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Android APK build result: " + report.summary.result + " | output: " + output + " | size: " + report.summary.totalSize + " bytes");
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Android APK build failed. Check the Unity editor log for details.");
        }

        private static void GenerateIfMissing()
        {
            if (!File.Exists(ScenePath)) GeneratePlayableProject();
        }

        private static Material CreateMaterial(string name, Color color, float smoothness)
        {
            string path = MaterialPath + "/" + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            Shader shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void CreatePrefabs()
        {
            Material bark = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/Bark.mat");
            Material tamarind = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/Tamarind.mat");
            Material moonleaf = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/Moonleaf.mat");

            GameObject tree = new GameObject("WorldTree");
            AddPrimitive(tree.transform, "Trunk", PrimitiveType.Cylinder, new Vector3(0f,3.6f,0f), new Vector3(0.38f,3.6f,0.38f), bark, true);
            AddPrimitive(tree.transform, "Open tamarind canopy", PrimitiveType.Sphere, new Vector3(0f,5.4f,0f), new Vector3(4.4f,1.8f,4f), tamarind, false);
            AddPrimitive(tree.transform, "Tamarind canopy cluster", PrimitiveType.Sphere, new Vector3(0.15f,5.1f,0.2f), new Vector3(2.5f,1.35f,2.2f), tamarind, false);
            SavePrefab(tree, ResourcePrefabPath + "/WorldTree.prefab");

            GameObject herb = new GameObject("Moonleaf");
            AddPrimitive(herb.transform, "Leaf cluster", PrimitiveType.Sphere, new Vector3(0f,0.28f,0f), new Vector3(0.65f,0.42f,0.65f), moonleaf, false);
            SphereCollider trigger = herb.AddComponent<SphereCollider>(); trigger.radius = 0.8f; trigger.isTrigger = true;
            herb.AddComponent<WorldInteractable>();
            SavePrefab(herb, ResourcePrefabPath + "/Moonleaf.prefab");
        }

        private static void AddPrimitive(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool keepCollider)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name; part.transform.SetParent(parent, false); part.transform.localPosition = position; part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            if (!keepCollider)
            {
                Collider collider = part.GetComponent<Collider>();
                if (collider != null) Object.DestroyImmediate(collider);
            }
        }

        private static void SavePrefab(GameObject prototype, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(prototype, path);
            Object.DestroyImmediate(prototype);
        }
    }
}
