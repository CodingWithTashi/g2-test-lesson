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
        PlayerSettings.companyName = "G2 Ready"; PlayerSettings.productName = "G2 Ready"; PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.colorSpace = ColorSpace.Linear;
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
        pipe.msaaSampleCount = 4; pipe.renderScale = 1; pipe.shadowDistance = 60; pipe.supportsHDR = false; pipe.shadowCascadeCount = 2; pipe.supportsCameraDepthTexture = false; pipe.supportsCameraOpaqueTexture = false; pipe.mainLightShadowmapResolution = 2048; EditorUtility.SetDirty(pipe);
        GraphicsSettings.defaultRenderPipeline = pipe; for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipe; }

        Material M(string n, string shader, Action<Material> set) { string p = $"{Mats}/{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, p); } set(m); EditorUtility.SetDirty(m); return m; }
        M("Lit", "Universal Render Pipeline/Lit", m => { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; });
        M("Unlit", "Universal Render Pipeline/Unlit", m => m.SetFloat("_Cull", 0));
        M("Cutout", "Universal Render Pipeline/Lit", m => { m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", .5f); m.SetFloat("_Smoothness", .2f); m.renderQueue = (int)RenderQueue.AlphaTest; });
        M("Fade", "Universal Render Pipeline/Unlit", m => { m.SetFloat("_Surface", 1); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent; });
        M("WorldText", "GUI/Text Shader", m => { });
        M("Sky", "Skybox/Procedural", m => { m.SetFloat("_SunSize", .03f); m.SetFloat("_AtmosphereThickness", .75f); m.SetColor("_SkyTint", new Color(.52f, .55f, .58f)); m.SetColor("_GroundColor", new Color(.72f, .77f, .82f)); m.SetFloat("_Exposure", 1.15f); });

        if (!File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("App").AddComponent<G2.Game.App>(); EditorSceneManager.SaveScene(s, Scene); }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) }; AssetDatabase.SaveAssets();
    }

    static void Build(BuildTarget t, string path, BuildOptions o)
    {
        Setup(); Directory.CreateDirectory(Path.GetDirectoryName(path)); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = t, targetGroup = BuildPipeline.GetBuildTargetGroup(t), locationPathName = path, options = o });
        Debug.Log($"G2 build {r.summary.result}: {path}, {r.summary.totalSize / 1048576} MB, {r.summary.totalErrors} errors"); if (r.summary.result != BuildResult.Succeeded) { if (Application.isBatchMode) EditorApplication.Exit(1); throw new Exception("Build failed"); }
    }
    static string Arg(string name, string fallback) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback; }
    public static void BuildAndroid() { EditorUserBuildSettings.buildAppBundle = false; Build(BuildTarget.Android, Arg("-g2out", "Builds/G2Ready.apk"), BuildOptions.CompressWithLz4HC); }
    /// <summary>A desktop copy of the same game, used to check screens where there is no phone.</summary>
    public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, Arg("-g2out", "Builds/Linux/G2Ready"), BuildOptions.None);
}

/// <summary>Import settings for models, signs and fonts, applied the same way on every machine.</summary>
public sealed class G2Import : AssetPostprocessor
{
    void OnPreprocessModel() { if (!assetPath.Contains("/G2/")) return; var m = (ModelImporter)assetImporter; m.materialImportMode = ModelImporterMaterialImportMode.None; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None; m.importCameras = m.importLights = false; m.meshCompression = ModelImporterMeshCompression.Off; m.isReadable = true; }
    void OnPreprocessTexture() { if (!assetPath.Contains("/G2/Resources/Signs")) return; var t = (TextureImporter)assetImporter; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 8; t.mipMapsPreserveCoverage = true; t.npotScale = TextureImporterNPOTScale.None; }
}
