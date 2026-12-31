using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Slap.EditorTools
{
    /// Sets every project setting from code, so the project can always be set up again.
    public static class ProjectSetup
    {
        const string Settings = "Assets/Settings";
        public const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Slap/Set up project")]
        public static string Run()
        {
            Directory.CreateDirectory(Settings);
            MakePipeline();
            Player();
            CollectAssets.Run();
            MakeScene();
            AssetDatabase.SaveAssets();
            return "setup ok";
        }

        static void MakePipeline()
        {
            string rp = Settings + "/Renderer2D.asset", pp = Settings + "/URP.asset";
            var data = AssetDatabase.LoadAssetAtPath<Renderer2DData>(rp);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(data, rp);
                ResourceReloader.TryReloadAllNullIn(data, "Packages/com.unity.render-pipelines.universal");
            }
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pp);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(data);
                AssetDatabase.CreateAsset(urp, pp);
            }
            urp.supportsHDR = false;
            urp.msaaSampleCount = 1;
            urp.renderScale = 1f;
            urp.supportsCameraDepthTexture = false;
            urp.supportsCameraOpaqueTexture = false;
            urp.shadowDistance = 0;
            EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
                QualitySettings.vSyncCount = 1;
                QualitySettings.antiAliasing = 0;
            }
        }

        static void Player()
        {
            var web = NamedBuildTarget.WebGL;
            PlayerSettings.companyName = "Khaled Alkhawaldeh";
            PlayerSettings.productName = GameName.Working;
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(250, 249, 246, 255);
            PlayerSettings.runInBackground = false;
            PlayerSettings.defaultWebScreenWidth = 720;
            PlayerSettings.defaultWebScreenHeight = 1280;
            PlayerSettings.defaultScreenWidth = 720;
            PlayerSettings.defaultScreenHeight = 1280;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.stripUnusedMeshComponents = false;
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.High);
            PlayerSettings.SetIl2CppCodeGeneration(web, Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.WebGL.template = "PROJECT:Pen";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.WebGL.initialMemorySize = 96;
        }

        static void MakeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var c = cam.GetComponent<Camera>();
            c.orthographic = true;
            c.orthographicSize = 20;                 // 320 u high, 1 Unity unit = 8 u
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color32(250, 249, 246, 255);
            c.nearClipPlane = -50;
            c.farClipPlane = 50;
            c.allowHDR = false;
            c.allowMSAA = false;
            c.transform.position = new Vector3(0, 0, -10);
            new GameObject("Game", typeof(Game));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
