using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;

public class Forge
{
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>("Assets/Universe.asset");
        if (!asset)
        {
            asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(asset, "Assets/Universe.asset");
        }

        GraphicsSettings.defaultRenderPipeline = asset;
        QualitySettings.renderPipeline = asset;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.companyName = "Astral";
        PlayerSettings.productName = "Bluetooth Universe V3";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.runInBackground = true;
        PlayerSettings.usePlayerLog = true;
        var go = new GameObject("Universe");
        PlayerSettings.bundleVersion = "3.0.0";
        go.AddComponent(typeof(Universe));
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        EditorSceneManager.SaveScene(scene, "Assets/Main.unity");
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Main.unity" }, "../../outputs/UniverseV3/Bluetooth Universe V3.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("BUILD RESULT " + report.summary.result);
        if (report.summary.totalErrors > 0)
            EditorApplication.Exit(1);
    }
}
