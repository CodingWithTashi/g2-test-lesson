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
        public static void Create(Transform parent)
        {
            var l = new GameObject("Sun").AddComponent<Light>(); l.transform.SetParent(parent, false); l.type = LightType.Directional; l.color = new Color(1, .93f, .82f); l.intensity = 2.5f; l.shadows = LightShadows.Soft; l.shadowStrength = .88f; l.transform.rotation = Quaternion.Euler(44, 128, 0);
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
            var r = new GameObject("Street reflections").AddComponent<ReflectionProbe>(); r.transform.SetParent(parent, false); r.transform.position = at; r.mode = ReflectionProbeMode.Realtime; r.refreshMode = ReflectionProbeRefreshMode.ViaScripting; r.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing; r.resolution = 256; r.size = Vector3.one * 4000; r.hdr = true; r.farClipPlane = 600; r.shadowDistance = 0; r.cullingMask = 1; r.RenderProbe();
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
    /// until the phone keeps pace. It can show the numbers, so a problem can be reported exactly.
    /// </summary>
    public sealed class Smooth : MonoBehaviour
    {
        static readonly float[] Scales = { 1, .88f, .76f, .66f, .56f }; static readonly int[] Shadows = { 55, 45, 38, 30, 0 };
        UniversalRenderPipelineAsset _pipe; float _base, _sum, _worst; int _n, _level, _slow; UnityEngine.UI.Text _label; public int MirrorEvery { get; private set; } = 1; public bool Watching;
        public static Smooth Create(Transform parent) { var s = new GameObject("Smoothness").AddComponent<Smooth>(); s.transform.SetParent(parent, false); return s; }
        void Awake() { _pipe = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; _base = Mathf.Clamp(1080f / Mathf.Min(Screen.width, Screen.height), .5f, 1); _level = Settings.Quality; Apply(); }
        void Apply()
        {
            if (!_pipe) return; _pipe.renderScale = _base * Scales[_level]; _pipe.shadowDistance = Shadows[_level]; _pipe.msaaSampleCount = _level < 3 ? 4 : 2; Daylight.Glow = _level < 2; MirrorEvery = _level < 2 ? 1 : 2; QualitySettings.lodBias = _level < 2 ? 1.5f : 1;
        }
        public void Show(Canvas c)
        {
            if (_label) Destroy(_label.transform.parent.gameObject); if (!Settings.ShowFps) return; var b = Ui.Box("Frame rate", c.transform, Ui.Fade(Ui.Asphalt900, .7f)).rectTransform.At(0, 1, 64, -8, 220, 24); _label = Ui.Label(b, "", 12, Ui.Overcast100, false, TextAnchor.MiddleCenter); _label.fontSize = 12; _label.rectTransform.Fill(4, 0, 4, 0);
        }
        void Update()
        {
            float ms = Time.unscaledDeltaTime * 1000; if (ms > 400) return; _sum += ms; _n++; _worst = Mathf.Max(_worst, ms); if (_sum < 1000) return;
            float mean = _sum / _n; if (_label) _label.text = $"{1000 / mean:F0} fps   slowest {_worst:F0} ms   detail {Scales.Length - _level}/{Scales.Length}"; _sum = _n = 0; _worst = 0;
            if (!Watching || !Application.isMobilePlatform) { _slow = 0; return; } _slow = mean > 18.4f ? _slow + 1 : 0;      // 60 frames a second is 16.7 ms
            if (_slow >= 3 && _level < Scales.Length - 1) { _level++; _slow = 0; Settings.Quality = _level; Apply(); }
        }
    }
}
