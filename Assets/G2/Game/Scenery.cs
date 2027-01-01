using G2.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace G2.Game
{
    /// <summary>Daylight: sun, photographic sky, reflections of the real street, distance haze and colour grading.</summary>
    public static class Daylight
    {
        static Bloom _bloom;
        public static Light Sun { get; private set; }
        public static void Create(Transform parent)
        {
            var l = new GameObject("Sun").AddComponent<Light>(); l.transform.SetParent(parent, false); l.type = LightType.Directional; l.color = new Color(1, .93f, .82f); l.intensity = 2.5f; l.shadows = LightShadows.Soft; l.shadowStrength = .88f; l.transform.rotation = Quaternion.Euler(44, 128, 0); Sun = l;
            RenderSettings.skybox = Resources.Load<Material>("Materials/SkyPhoto"); RenderSettings.sun = l; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.58f, .70f, .88f); RenderSettings.ambientEquatorColor = new Color(.48f, .52f, .56f); RenderSettings.ambientGroundColor = new Color(.24f, .24f, .21f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(.70f, .79f, .88f); RenderSettings.fogStartDistance = 90; RenderSettings.fogEndDistance = 760;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = CabinLight(); RenderSettings.reflectionIntensity = 1;

            var p = ScriptableObject.CreateInstance<VolumeProfile>(); var tone = p.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.Neutral); var grade = p.Add<ColorAdjustments>(true); grade.postExposure.Override(.12f); grade.contrast.Override(12); grade.saturation.Override(2); grade.colorFilter.Override(Color.white); grade.hueShift.Override(0);
            _bloom = p.Add<Bloom>(true); _bloom.threshold.Override(1.15f); _bloom.intensity.Override(.22f); _bloom.scatter.Override(.55f); _bloom.highQualityFiltering.Override(false); _bloom.maxIterations.Override(4);
            var v = new GameObject("Grading").AddComponent<Volume>(); v.transform.SetParent(parent, false); v.isGlobal = true; v.sharedProfile = p;
        }
        public static bool Glow { set { if (_bloom) _bloom.active = value; } }

        /// <summary>Takes one all-round picture of the street for car paint and windows to reflect.</summary>
        public static void Reflect(Transform parent, Vector3 at)
        {
            var r = new GameObject("Street reflections").AddComponent<ReflectionProbe>(); r.transform.SetParent(parent, false); r.transform.position = at; r.mode = ReflectionProbeMode.Realtime; r.refreshMode = ReflectionProbeRefreshMode.ViaScripting; r.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; r.resolution = 256; r.size = Vector3.one * 4000; r.hdr = true; r.farClipPlane = 600; r.shadowDistance = 0; r.cullingMask = 1 | 1 << Mat.FarLayer | 1 << Mat.DetailLayer; r.RenderProbe();
        }

        /// <summary>What shiny things inside the car reflect: a dim cabin with bright windows all round.</summary>
        static Cubemap CabinLight()
        {
            const int n = 32; var c = new Cubemap(n, TextureFormat.RGBA32, true); var px = new Color[n * n];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    {
                        float v = 1 - (y + .5f) / n * 2, u = (x + .5f) / n * 2 - 1; float up = f == 2 ? 1 : f == 3 ? -1 : v / Mathf.Sqrt(1 + u * u + v * v); float window = Mathf.Clamp01(1 - Mathf.Abs(up - .18f) * 3.2f) * (f < 4 && f > 1 ? 0 : f == 5 ? .5f : 1);
                        px[y * n + x] = Color.Lerp(new Color(.07f, .07f, .075f) * (1 + Mathf.Max(0, up)), new Color(.72f, .80f, .90f), window * .85f);
                    }
                c.SetPixels(px, (CubemapFace)f);
            }
            c.Apply(true); c.SmoothEdges(2); return c;
        }
    }

    /// <summary>
    /// Keeps the drive smooth. It measures the real frame time and gives up picture detail, in order of how little it is missed,
    /// until the phone keeps pace. A phone starts one step down. It can show the numbers, so a problem can be reported exactly.
    /// </summary>
    public sealed class Smooth : MonoBehaviour
    {
        // Height of the 3D picture in pixels, edge smoothing, shadow distance, colour grading, glow, surface bumps,
        // frames between mirror pictures, how far houses and small trim are drawn, and the width of a mirror picture.
        static readonly (int height, int msaa, int shadow, bool post, bool glow, bool bump, int mirrorEvery, float world, float detail, int mirror)[] Levels =
        {
            (1080, 4, 55, true, true, true, 1, 420, 90, 640), (864, 2, 40, true, false, true, 2, 360, 80, 448), (720, 2, 30, true, false, false, 2, 300, 70, 384),
            (648, 1, 22, false, false, false, 3, 260, 60, 320), (540, 1, 0, false, false, false, 3, 220, 50, 256)
        };
        UniversalRenderPipelineAsset _pipe; App _app; float _sum, _worst; int _n, _level, _slow, _grace; bool _half, _high; UnityEngine.UI.Text _label;
        public int MirrorEvery => Levels[_level].mirrorEvery; public bool Watching;
        /// <summary>The view from above is far from the ground, so shadows have to reach further.</summary>
        public bool High { set { if (_high == value) return; _high = value; if (_app.Car) Apply(); } }
        public static Smooth Create(App app) { var s = new GameObject("Smoothness").AddComponent<Smooth>(); s.transform.SetParent(app.transform, false); s._app = app; return s; }
        void Start()
        {
            _pipe = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; bool phone = Application.isMobilePlatform; _level = phone ? Mathf.Clamp(Settings.Quality, 1, 4) : 0; _half = phone && Settings.Quality > 4;
            foreach (var a in System.Environment.GetCommandLineArgs()) if (a.StartsWith("-g2level=")) _level = Mathf.Clamp(int.Parse(a.Substring(9)), 0, 4);
            Apply();
        }
        void Apply()
        {
            if (!_pipe) return; var l = Levels[_level]; _pipe.renderScale = Mathf.Clamp((float)l.height / Mathf.Min(Screen.width, Screen.height), .4f, 1); _pipe.msaaSampleCount = l.msaa; _pipe.supportsHDR = _level == 0; _pipe.shadowCascadeCount = _level == 0 ? 2 : 1;
            _pipe.shadowDistance = l.shadow == 0 ? 0 : l.shadow + (_high ? 45 : 0); _pipe.mainLightShadowmapResolution = _level == 0 ? 2048 : 1024; Daylight.Sun.shadows = l.shadow == 0 ? LightShadows.None : _level < 2 ? LightShadows.Soft : LightShadows.Hard;
            Daylight.Glow = l.glow; Mat.Bumps(l.bump); QualitySettings.lodBias = _level < 2 ? 1.5f : 1; _app.Car.Quality(l.mirror, l.post, l.world, l.detail); Application.targetFrameRate = _half ? 30 : 60;
        }
        public void Show(Canvas c)
        {
            if (_label) Destroy(_label.transform.parent.gameObject); if (!Settings.ShowFps) return; var b = Ui.Box("Frame rate", c.transform, Ui.Fade(Ui.Asphalt900, .7f)).rectTransform.At(1, 1, -8, -6, 236, 22); _label = Ui.Label(b, "", 12, Ui.Overcast100, false, TextAnchor.MiddleCenter); _label.fontSize = 12; _label.rectTransform.Fill(4, 0, 4, 0);
        }
        void Update()
        {
            float ms = Time.unscaledDeltaTime * 1000; if (ms > 400) return; _sum += ms; _n++; _worst = Mathf.Max(_worst, ms); if (_sum < 1000) return;
            float mean = _sum / _n; if (_label) _label.text = $"{1000 / mean:F0} fps · slowest {_worst:F0} ms · detail {Levels.Length - _level}/{Levels.Length}{(_half ? " · 30" : "")}"; _sum = _n = 0; _worst = 0;
            if (!Watching || !Application.isMobilePlatform) { _slow = 0; return; } if (_grace > 0) { _grace--; return; }         // let a change settle first
            float budget = _half ? 36 : 19.5f; _slow = mean > budget ? _slow + (mean > budget * 1.35f ? 2 : 1) : 0; if (_slow < 2) return; _slow = 0; _grace = 1;
            // When even the lowest detail is too slow, a steady 30 frames a second feels better than an uneven 45.
            if (_level < Levels.Length - 1) Settings.Quality = ++_level; else if (!_half) { _half = true; Settings.Quality = 5; } else return; Apply();
        }
    }
}
