using UnityEngine;

namespace G2.Game
{
    /// <summary>All sounds are made in code: engine, tyres, wind, birds, signal relay and curb. Pitch and level follow speed, so the ear helps judge it.</summary>
    public sealed class Sound : MonoBehaviour
    {
        const int Rate = 44100;
        AudioSource _idle, _pull, _road, _wind, _fx; AudioClip _tick, _tock, _thud, _crash; AudioClip[] _birds; bool _blink; float _rev = 800, _bird = 3; int _gear = 1;
        /// <summary>Tyres on asphalt, shared with the other cars.</summary>
        public static AudioClip Tyres { get; private set; }
        public static Sound Create(Transform parent) { var s = new GameObject("Sound").AddComponent<Sound>(); s.transform.SetParent(parent, false); return s; }

        static AudioClip Clip(string name, float[] d) { float top = .001f; foreach (var x in d) top = Mathf.Max(top, Mathf.Abs(x)); for (int i = 0; i < d.Length; i++) d[i] *= .85f / top; var c = AudioClip.Create(name, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }
        static AudioClip Make(string name, float seconds, System.Func<float, float> f) { var d = new float[(int)(Rate * seconds)]; for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)Rate); return Clip(name, d); }
        AudioSource Loop(AudioClip c) { var a = gameObject.AddComponent<AudioSource>(); a.clip = c; a.loop = true; a.volume = 0; a.spatialBlend = 0; a.Play(); return a; }

        /// <summary>A four cylinder engine at 1200 rpm: forty firings a second, each a short thump through the exhaust. Tails wrap round, so the loop has no seam.</summary>
        static AudioClip Engine(string name, System.Random rng, (float hz, float decay, float level)[] parts, float rough)
        {
            var d = new float[Rate]; int gap = Rate / 40; float[] cylinder = { 1, .86f, .95f, .80f };
            for (int k = 0; k < 40; k++)
            {
                float level = cylinder[k % 4] * (1 + rough * ((float)rng.NextDouble() - .5f)); int start = k * gap + (int)(rough * 40 * ((float)rng.NextDouble() - .5f)) + d.Length;
                for (int i = 0; i < gap * 5; i++) { float t = i / (float)Rate, v = 0; foreach (var (hz, decay, l) in parts) v += l * Mathf.Exp(-t * decay) * Mathf.Sin(2 * Mathf.PI * hz * t); d[(start + i) % d.Length] += v * level * Mathf.Min(1, i / 60f); }
            }
            return Clip(name, d);
        }
        /// <summary>Filtered noise whose end fades into its own start.</summary>
        static AudioClip Noise(string name, System.Random rng, float low, float high)
        {
            int n = Rate * 3, m = Rate / 4; var d = new float[n + m]; float a = 0, b = 0, c = 0; for (int i = 0; i < d.Length; i++) { float x = (float)rng.NextDouble() * 2 - 1; a += (x - a) * high; b += (a - b) * high; c += (b - c) * low; d[i] = b - c; }
            var e = new float[n]; for (int i = 0; i < n; i++) e[i] = i < m ? d[i] * Mathf.Sqrt(i / (float)m) + d[n + i] * Mathf.Sqrt(1 - i / (float)m) : d[i]; return Clip(name, e);
        }
        static AudioClip Bird(string name, float hz, int notes, float sweep)
        {
            float phase = 0; return Make(name, notes * .16f, t => { float u = t % .16f / .11f; if (u > 1) return 0; phase += 2 * Mathf.PI * (hz + sweep * Mathf.Sin(u * Mathf.PI) + sweep * .3f * (int)(t / .16f)) / Rate; return Mathf.Sin(phase) * Mathf.Sin(u * Mathf.PI); });
        }
        void Awake()
        {
            var rng = new System.Random(3); const float w = 2 * Mathf.PI;
            _idle = Loop(Engine("Engine idle", rng, new[] { (62f, 38f, 1f), (124f, 60f, .35f) }, .10f)); _pull = Loop(Engine("Engine pulling", rng, new[] { (70f, 34f, .9f), (148f, 48f, .6f), (290f, 90f, .32f), (520f, 160f, .14f) }, .22f));
            Tyres = Noise("Tyres", rng, .012f, .11f); _road = Loop(Tyres); _wind = Loop(Noise("Wind", rng, .05f, .32f));
            _tick = Make("Tick", .05f, t => Mathf.Exp(-t * 210) * (Mathf.Sin(w * 2300 * t) + .5f * Mathf.Sin(w * 3900 * t))); _tock = Make("Tock", .05f, t => Mathf.Exp(-t * 190) * (Mathf.Sin(w * 1600 * t) + .4f * Mathf.Sin(w * 2900 * t)));
            _thud = Make("Thud", .26f, t => Mathf.Exp(-t * 20) * Mathf.Sin(w * (72 - 80 * t) * t) + Mathf.Exp(-t * 90) * .3f * Mathf.Sin(w * 310 * t)); float low = 0; _crash = Make("Crash", .9f, t => { low += (((float)rng.NextDouble() * 2 - 1) - low) * .45f; return low * Mathf.Exp(-t * 7) * 1.4f + Mathf.Exp(-t * 16) * Mathf.Sin(w * (64 - 40 * t) * t) + Mathf.Exp(-t * 30) * .4f * Mathf.Sin(w * 2900 * t); }); _birds = new[] { Bird("Bird 1", 3300, 3, 500), Bird("Bird 2", 4200, 5, -350), Bird("Bird 3", 2700, 2, 800) }; _fx = gameObject.AddComponent<AudioSource>(); _fx.spatialBlend = 0;
        }
        public void Drive(float speed, float gas, bool signal, double t)
        {
            // An ordinary automatic: the engine climbs, shifts and settles. Shifting down happens lower than shifting up, so it never hunts.
            float v = Mathf.Abs(speed), dt = Time.deltaTime; float[] ratio = { 330, 190, 132, 100, 80 }; while (_gear < 5 && v * ratio[_gear - 1] > 1900 + gas * 1300) _gear++; while (_gear > 1 && v * ratio[_gear - 1] < 1050 + gas * 250) _gear--;
            float want = Mathf.Max(780 + gas * 700, v * ratio[_gear - 1]); _rev = Mathf.Lerp(_rev, want, 1 - Mathf.Exp(-dt * 7)); float load = Mathf.Clamp01(gas * 1.3f), k = 1 - Mathf.Exp(-dt * 8);
            _idle.pitch = _pull.pitch = _rev / 1200; _idle.volume = Mathf.Lerp(_idle.volume, .20f * (1 - load * .6f), k); _pull.volume = Mathf.Lerp(_pull.volume, load * .30f + Mathf.InverseLerp(900, 3000, _rev) * .07f, k);
            _road.volume = Mathf.Clamp01(v / 20) * .42f; _road.pitch = .65f + v / 34; _wind.volume = Mathf.Pow(Mathf.Clamp01(v / 26), 2) * .22f;
            bool b = signal && Mathf.Repeat((float)t, .72f) < .36f; if (b != _blink) { if (signal || _blink) _fx.PlayOneShot(b ? _tick : _tock, .42f); _blink = b; }
            if ((_bird -= dt) < 0) { _bird = Random.Range(3f, 9f); if (v < 9) _fx.PlayOneShot(_birds[Random.Range(0, 3)], Random.Range(.015f, .045f)); }
        }
        public void Crash() { Quiet(); _fx.PlayOneShot(_crash, 1); Platform.Bump(); }
        public void Thud() { _fx.PlayOneShot(_thud); Platform.Bump(); }
        public void Quiet() { _idle.volume = _pull.volume = _road.volume = _wind.volume = 0; _blink = false; _gear = 1; _rev = 800; }
    }
}
