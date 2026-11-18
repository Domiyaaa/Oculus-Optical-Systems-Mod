using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildSeeThroughAirframeBundle
{
    private static readonly string[] ShaderPaths =
    {
        "Assets/SeeThroughAirframe/PilotVisionFeed.shader",
        "Assets/SeeThroughAirframe/TargetMask.shader",
        "Assets/SeeThroughAirframe/CanopyDeadPixel.shader",
        "Assets/SeeThroughAirframe/ThermalEffectMask.shader"
    };

    [MenuItem("Tools/See-Through Airframe/Build Shader Bundle (D3D11)")]
    public static void BuildD3D11()
    {
        Build(
            new[] { GraphicsDeviceType.Direct3D11 },
            "Build",
            "D3D11");
    }

    [MenuItem("Tools/See-Through Airframe/Build Shader Bundle (Vulkan)")]
    public static void BuildVulkan()
    {
        Build(
            new[] { GraphicsDeviceType.Vulkan },
            "Build-Vulkan",
            "Vulkan");
    }

    // Kept for existing build invocations.
    public static void Build()
    {
        BuildD3D11();
    }

    private static void Build(
        GraphicsDeviceType[] graphicsApis,
        string outputFolder,
        string label)
    {
        foreach (string path in ShaderPaths)
        {
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                Debug.LogError("See-Through Airframe: missing shader asset at " + path);
                continue;
            }

            importer.assetBundleName = "seethroughairframe";
            importer.assetBundleVariant = string.Empty;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        BuildTarget target = BuildTarget.StandaloneWindows64;
        bool previousUseDefault = PlayerSettings.GetUseDefaultGraphicsAPIs(target);
        GraphicsDeviceType[] previousApis = PlayerSettings.GetGraphicsAPIs(target);
        try
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(target, false);
            PlayerSettings.SetGraphicsAPIs(target, graphicsApis);

            string outputDirectory = Path.GetFullPath(
                Path.Combine(Application.dataPath, "..", outputFolder));
            Directory.CreateDirectory(outputDirectory);

            AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(
                outputDirectory,
                BuildAssetBundleOptions.ChunkBasedCompression |
                BuildAssetBundleOptions.ForceRebuildAssetBundle,
                target);
            if (manifest == null)
            {
                Debug.LogError(
                    "See-Through Airframe: " + label +
                    " shader bundle build failed.");
                return;
            }

            Debug.Log(
                "See-Through Airframe: " + label +
                " shader bundle built at " + outputDirectory);
        }
        finally
        {
            PlayerSettings.SetGraphicsAPIs(target, previousApis);
            PlayerSettings.SetUseDefaultGraphicsAPIs(target, previousUseDefault);
        }
    }
}
