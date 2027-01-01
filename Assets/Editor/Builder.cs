using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>One-command builds. Everything the project needs is created by Setup, so nothing depends on clicks in the editor.</summary>
public static class Builder
{
    const string Scene = "Assets/G2/Main.unity", Gen = "Assets/G2/Generated", Mats = "Assets/G2/Resources/Materials";

    [MenuItem("G2/Set up project")]
    public static void Setup()
    {
        Directory.CreateDirectory(Gen); Directory.CreateDirectory(Mats); AssetDatabase.Refresh();
        PlayerSettings.companyName = "G2 Ready"; PlayerSettings.productName = "G2 Ready"; PlayerSettings.bundleVersion = "0.2.0"; PlayerSettings.Android.bundleVersionCode = 2; PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed; PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "ca.g2ready.trainer"); PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "ca.g2ready.trainer");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.Android.forceInternetPermission = false; PlayerSettings.Android.forceSDCardPermission = false; PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); ps.FindProperty("activeInputHandler").intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo();

        // Shapes are saved once and reused, so file ids stay stable in Git.
        string rp = Gen + "/Renderer.asset", pp = Gen + "/Pipeline.asset"; var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pp);
        if (!pipe)
        {
            var data = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(data, rp); ResourceReloader.TryReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath); EditorUtility.SetDirty(data);
            pipe = UniversalRenderPipelineAsset.Create(data); AssetDatabase.CreateAsset(pipe, pp);
        }
        pipe.msaaSampleCount = 4; pipe.renderScale = 1; pipe.shadowDistance = 55; pipe.supportsHDR = true; pipe.colorGradingMode = ColorGradingMode.LowDynamicRange; pipe.shadowCascadeCount = 2; pipe.cascade2Split = .22f; pipe.shadowDepthBias = .8f; pipe.shadowNormalBias = .6f; pipe.supportsCameraDepthTexture = false; pipe.supportsCameraOpaqueTexture = false; pipe.mainLightShadowmapResolution = 2048; EditorUtility.SetDirty(pipe);
        var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp); if (!rd.postProcessData) { rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); EditorUtility.SetDirty(rd); }
        GraphicsSettings.defaultRenderPipeline = pipe; for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipe; QualitySettings.realtimeReflectionProbes = true; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable; QualitySettings.lodBias = 1.5f; }

        Material M(string n, string shader, Action<Material> set) { string p = $"{Mats}/{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); } set(m); EditorUtility.SetDirty(m); return m; }
        M("Lit", "Universal Render Pipeline/Lit", m => { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; });
        M("LitBump", "Universal Render Pipeline/Lit", m => { m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/G2/Resources/Tex/asphalt_n.png")); m.EnableKeyword("_NORMALMAP"); });
        M("Leaf", "Universal Render Pipeline/Lit", m => { m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", .42f); m.SetFloat("_AlphaToMask", 1); m.SetFloat("_Smoothness", 0); m.SetFloat("_Cull", 0); m.SetFloat("_SpecularHighlights", 0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.SetFloat("_EnvironmentReflections", 0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); m.doubleSidedGI = true; m.renderQueue = (int)RenderQueue.AlphaTest; });
        M("Unlit", "Universal Render Pipeline/Unlit", m => m.SetFloat("_Cull", 0));
        M("Cutout", "Universal Render Pipeline/Lit", m => { m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", .5f); m.SetFloat("_Smoothness", .2f); m.renderQueue = (int)RenderQueue.AlphaTest; });
        M("Fade", "Universal Render Pipeline/Unlit", m => { m.SetFloat("_Surface", 1); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent; });
        M("WorldText", "GUI/Text Shader", m => { });
        M("SkyPhoto", "Skybox/Panoramic", m => { m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/G2/Resources/Tex/sky.jpg")); m.SetFloat("_Exposure", 1.15f); m.SetFloat("_Mapping", 1); });

        if (!File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("App").AddComponent<G2.Game.App>(); EditorSceneManager.SaveScene(s, Scene); }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) }; AssetDatabase.SaveAssets();
    }

    static void Build(BuildTarget t, string path, BuildOptions o)
    {
        Setup(); Directory.CreateDirectory(Path.GetDirectoryName(path)); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = t, targetGroup = BuildPipeline.GetBuildTargetGroup(t), locationPathName = path, options = o });
        Debug.Log($"G2 build {r.summary.result}: {path}, {r.summary.totalSize / 1048576} MB, {r.summary.totalErrors} errors"); if (r.summary.result != BuildResult.Succeeded) { if (Application.isBatchMode) EditorApplication.Exit(1); throw new Exception("Build failed"); }
    }
    static string Arg(string name, string fallback) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback; }
    /// <summary>Start the editor with "-buildTarget Android". Otherwise AndroidManifestFix is not compiled in, and the app would ask for Internet access.</summary>
    public static void BuildAndroid()
    {
#if !UNITY_ANDROID
        Debug.LogError("G2 build stopped: start the editor with -buildTarget Android"); if (Application.isBatchMode) EditorApplication.Exit(2); return;
#else
        EditorUserBuildSettings.buildAppBundle = false; Build(BuildTarget.Android, Arg("-g2out", "Builds/G2Ready.apk"), BuildOptions.CompressWithLz4HC);
#endif
    }
    /// <summary>A desktop copy of the same game, used to check screens where there is no phone.</summary>
    public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, Arg("-g2out", "Builds/Linux/G2Ready"), BuildOptions.None);
}

/// <summary>Import settings for models, signs and fonts, applied the same way on every machine.</summary>
public sealed class G2Import : AssetPostprocessor
{
    void OnPreprocessModel() { if (!assetPath.Contains("/G2/")) return; var m = (ModelImporter)assetImporter; m.materialImportMode = ModelImporterMaterialImportMode.None; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importCameras = m.importLights = false; m.meshCompression = ModelImporterMeshCompression.Off; m.isReadable = true; }
    void OnPreprocessTexture()
    {
        if (assetPath.Contains("/G2/Resources/Icons")) { var i = (TextureImporter)assetImporter; i.alphaIsTransparency = true; i.wrapMode = TextureWrapMode.Clamp; i.textureCompression = TextureImporterCompression.Uncompressed; i.mipmapEnabled = true; return; }
        if (assetPath.Contains("/G2/Resources/Tex"))
        {
            var x = (TextureImporter)assetImporter; string n = Path.GetFileNameWithoutExtension(assetPath); x.anisoLevel = n == "asphalt" || n == "concrete" || n == "grass" ? 8 : 3; x.maxTextureSize = 2048;
            if (n.EndsWith("_n")) x.textureType = TextureImporterType.NormalMap; else x.alphaIsTransparency = assetPath.EndsWith(".png");
            if (n.StartsWith("leaves")) { x.mipMapsPreserveCoverage = true; x.alphaTestReferenceValue = .42f; } if (n == "blob" || n.StartsWith("leaves")) x.wrapMode = TextureWrapMode.Clamp; if (n == "sky") x.mipmapEnabled = false; if (n == "treeline") { x.wrapModeU = TextureWrapMode.Repeat; x.wrapModeV = TextureWrapMode.Clamp; }
            return;
        }
        if (!assetPath.Contains("/G2/Resources/Signs")) return; var t = (TextureImporter)assetImporter; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 8; t.mipMapsPreserveCoverage = true; t.npotScale = TextureImporterNPOTScale.None;
    }
}
