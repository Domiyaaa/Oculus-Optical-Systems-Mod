using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class BuildSeeThroughAirframeBundle
{
    private static readonly string[] ShaderPaths =
    {
        "Assets/SeeThroughAirframe/PilotVisionFeed.shader",
        "Assets/SeeThroughAirframe/PilotVisionMeter.shader",
        "Assets/SeeThroughAirframe/TargetMask.shader",
        "Assets/SeeThroughAirframe/ThermalPlume.shader",
        "Assets/SeeThroughAirframe/ThermalBodyMask.shader",
        "Assets/SeeThroughAirframe/ExplosionMask.shader",
        "Assets/SeeThroughAirframe/DepthCopy.shader",
        "Assets/SeeThroughAirframe/DepthPrefill.shader"
    };

    private static readonly string[] FontPaths =
    {
        "Assets/SeeThroughAirframe/Fonts/regular.otf",
        "Assets/SeeThroughAirframe/Fonts/regular_cozy.otf",
        "Assets/SeeThroughAirframe/Fonts/Barlow-Regular.ttf",
        "Assets/SeeThroughAirframe/Fonts/Barlow-Medium.ttf"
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
        // Import any newly added font assets before resolving their importers.
        AssetDatabase.Refresh();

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

        foreach (string path in FontPaths)
        {
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                throw new FileNotFoundException(
                    "See-Through Airframe: missing font asset at " + path);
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
                BuildAssetBundleOptions.ChunkBasedCompression,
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
