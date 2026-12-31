using UnityEngine;

namespace G2.Game
{
    /// <summary>All sounds are made in code: engine, tyres, wind, signal relay and curb. Pitch and level follow speed, so the ear helps judge it.</summary>
    public sealed class Sound : MonoBehaviour
    {
        AudioSource _engine, _road, _fx; AudioClip _tick, _tock, _thud; bool _blink;
        public static Sound Create(Transform parent) { var s = new GameObject("Sound").AddComponent<Sound>(); s.transform.SetParent(parent, false); return s; }

        static AudioClip Make(string name, float seconds, System.Func<int, float, float> f)
        {
            int n = (int)(44100 * seconds); var d = new float[n]; for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i, i / 44100f), -1, 1); var c = AudioClip.Create(name, n, 1, 44100, false); c.SetData(d, 0); return c;
        }
        AudioSource Loop(AudioClip c) { var a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.volume = 0; a.spatialBlend = 0; a.Play(); return a; }
        void Awake()
        {
            var rng = new System.Random(3); float low = 0, lower = 0; const float w = 2 * Mathf.PI;
            // Whole numbers of cycles, so the loop has no click.
            _engine = Loop(Make("Engine", 1, (i, t) => .32f * Mathf.Sin(w * 44 * t) + .22f * Mathf.Sin(w * 88 * t + .4f) + .10f * Mathf.Sin(w * 132 * t) + .06f * Mathf.Sin(w * 22 * t) * Mathf.Sin(w * 176 * t)));
            var noise = Make("Road", 2, (i, t) => { low += (((float)rng.NextDouble() * 2 - 1) - low) * .09f; lower += (low - lower) * .25f; return lower * 2.4f; }); var d = new float[noise.samples]; noise.GetData(d, 0); int m = 4410; for (int i = 0; i < m; i++) { float k = i / (float)m; d[d.Length - m + i] = d[d.Length - m + i] * (1 - k) + d[i] * k; } var e = new float[d.Length - m]; System.Array.Copy(d, m, e, 0, e.Length); noise = AudioClip.Create("Road", e.Length, 1, 44100, false); noise.SetData(e, 0); _road = Loop(noise);
            _tick = Make("Tick", .04f, (i, t) => Mathf.Exp(-t * 190) * Mathf.Sin(w * 2300 * t) * .5f); _tock = Make("Tock", .04f, (i, t) => Mathf.Exp(-t * 190) * Mathf.Sin(w * 1700 * t) * .5f);
            _thud = Make("Thud", .22f, (i, t) => Mathf.Exp(-t * 22) * Mathf.Sin(w * (70 - 90 * t) * t) * .9f); _fx = gameObject.AddComponent<AudioSource>(); _fx.spatialBlend = 0;
        }
        public void Drive(float speed, float gas, bool signal, double t)
        {
            float v = Mathf.Abs(speed), gearTop = v < 5 ? 5 : v < 10 ? 10 : v < 16 ? 16 : 30, floor = v < 5 ? 0 : v < 10 ? 3 : v < 16 ? 6 : 10, rev = Mathf.InverseLerp(floor, gearTop, v);
            _engine.pitch = Mathf.Lerp(_engine.pitch, .8f + rev * .75f + gas * .22f, Time.deltaTime * 6); _engine.volume = Mathf.Lerp(_engine.volume, .16f + gas * .22f + rev * .06f, Time.deltaTime * 8); _road.volume = Mathf.Clamp01(v / 22) * .75f; _road.pitch = .7f + v / 30;
            bool b = signal && Mathf.Repeat((float)t, .72f) < .36f; if (b != _blink) { if (signal || _blink) _fx.PlayOneShot(b ? _tick : _tock, .6f); _blink = b; }
        }
        public void Thud() { _fx.PlayOneShot(_thud); Platform.Bump(); }
        public void Quiet() { _engine.volume = _road.volume = 0; _blink = false; }
    }
}
