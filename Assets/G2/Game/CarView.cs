using System.Collections.Generic;
using G2.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace G2.Game
{
    public enum Cam { Driver, Behind, Above }

    /// <summary>The player's car: cabin, wheel, speedometer, three working mirrors and the driver's head.</summary>
    public sealed class CarView : MonoBehaviour
    {
        public static readonly Vector3 Eye = new Vector3(-.37f, 1.19f, 1.10f);
        static readonly Vector3[] MirrorAt = { new Vector3(-.98f, .93f, 1.945f), new Vector3(-.02f, 1.322f, 1.625f), new Vector3(.98f, .93f, 1.945f) };
        static readonly Vector2[] MirrorSize = { new Vector2(.195f, .135f), new Vector2(.232f, .062f), new Vector2(.195f, .135f) };
        static readonly float[] MirrorYaw = { 180 + 9, 180, 180 - 10 }, MirrorFov = { 21, 24, 24 };

        public Camera Head { get; private set; }
        public Camera[] Mirrors { get; } = new Camera[3];
        public float BaseFov = 56; public bool ReducedMotion;
        Transform _wheel, _needle; Material _tailMat, _leftMat, _rightMat, _leftTell, _rightTell; TextMesh _gear, _speed; float _yaw, _pitch, _fov; int _frame; Look _look; float _lastSpeed, _push, _dive, _lastHeading, _lean; Camera _show; float _orbit; Transform _shell, _cone; readonly Material[] _glass = new Material[3]; int _mirrorPx; Cam _view; bool _orbiting; float _camYaw, _pipFor, _crash = 9, _kick;
        /// <summary>What the driver sees, as a small picture for the outside views.</summary>
        public RenderTexture Pip { get; private set; }
        public bool PipOn => !_orbiting && _view != Cam.Driver && _pipFor > 0;

        public static Mesh QuadMesh(float w, float h, bool flipU)
        {
            // Faces +Z. flipU mirrors the picture left to right, as real glass does.
            var m = new Mesh(); float x = w / 2, y = h / 2, l = flipU ? 1 : 0, r = 1 - l;
            m.vertices = new[] { new Vector3(-x, -y), new Vector3(x, -y), new Vector3(x, y), new Vector3(-x, y) }; m.uv = new[] { new Vector2(l, 0), new Vector2(r, 0), new Vector2(r, 1), new Vector2(l, 1) };
            m.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; return m;
        }

        /// <summary>The same picture with rounded corners, for mirror glass and its frame.</summary>
        static Mesh Rounded(float w, float h, float r)
        {
            const int n = 6; var v = new List<Vector3> { Vector3.zero }; var u = new List<Vector2> { Vector2.one / 2 }; var t = new List<int>(); foreach (var (sx, sy, a) in new[] { (1, 1, 0f), (-1, 1, 90f), (-1, -1, 180f), (1, -1, 270f) }) for (int i = 0; i <= n; i++) { float q = (a + 90f * i / n) * Mathf.Deg2Rad; var p = new Vector3(sx * (w / 2 - r) + r * Mathf.Cos(q), sy * (h / 2 - r) + r * Mathf.Sin(q)); v.Add(p); u.Add(new Vector2(p.x / w + .5f, p.y / h + .5f)); }
            for (int i = 1, c = v.Count - 1; i <= c; i++) t.AddRange(new[] { 0, i, i % c + 1 }); var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); return m;
        }

        public static CarView Create(Transform parent)
        {
            var go = new GameObject("Player car"); go.transform.SetParent(parent, false); var v = go.AddComponent<CarView>(); v.Build(); return v;
        }

        static Material Glow(Color c) { var m = Mat.Lit(c * .35f, .5f); m.EnableKeyword("_EMISSION"); return m; }
        static void Light(Material m, bool on, Color c) => m.SetColor("_EmissionColor", on ? c * 2.2f : Color.black);

        void Build()
        {
            _tailMat = Glow(new Color(.75f, .06f, .05f)); var paint = Mat.Get("paint");
            foreach (var r in Mat.Model("cabin", transform, null, Mat.CabinLayer, false).GetComponentsInChildren<Renderer>()) if (r.sharedMaterial == paint) r.receiveShadows = false; else r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            _shell = Mat.Model("sedan", transform, new Dictionary<string, Material> { ["lampr"] = _tailMat, ["paint"] = paint }, Mat.ShellLayer).transform; Mat.Contact(transform, Mat.ShellLayer);
            // A light copy that only casts shadow: sun comes through the windows but not through the roof.
            foreach (var r in Mat.Model("sedan_lo", transform, null, Mat.CabinLayer).GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; if (r.name.StartsWith("glass")) r.enabled = false; }
            var pivot = new GameObject("Wheel pivot").transform; pivot.SetParent(transform, false); pivot.localPosition = new Vector3(-.37f, .785f, 1.68f); pivot.localRotation = Quaternion.Euler(24, 0, 0);
            _wheel = new GameObject("Wheel turn").transform; _wheel.SetParent(pivot, false); foreach (var r in Mat.Model("wheel", _wheel, null, Mat.CabinLayer, false).GetComponentsInChildren<Renderer>()) r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;

            Head = new GameObject("Head camera").AddComponent<Camera>(); Head.transform.SetParent(transform, false); Head.transform.localPosition = Eye; Head.nearClipPlane = .06f; Head.farClipPlane = 800; Head.cullingMask = ~((1 << Mat.ShellLayer) | (1 << Mat.OverlayLayer));
            Head.fieldOfView = _fov = BaseFov; var d = Head.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.None;
            for (int i = 0; i < 3; i++)
            {
                var c = Mirrors[i] = new GameObject("Mirror camera " + i).AddComponent<Camera>(); c.transform.SetParent(transform, false); c.transform.localPosition = MirrorAt[i] + (i == 1 ? Vector3.zero : Vector3.back * .1f); c.transform.localRotation = Quaternion.Euler(i == 1 ? 3 : 2.5f, MirrorYaw[i], 0);
                float aspect = MirrorSize[i].x / MirrorSize[i].y; c.aspect = aspect; c.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(MirrorFov[i] * Mathf.Deg2Rad / 2) / aspect) * Mathf.Rad2Deg; c.nearClipPlane = i == 1 ? .1f : .05f; c.farClipPlane = 620; c.enabled = false; c.allowMSAA = false;
                c.cullingMask = i == 1 ? ~((1 << Mat.ShellLayer) | (1 << Mat.OverlayLayer)) : ~((1 << Mat.CabinLayer) | (1 << Mat.OverlayLayer)); c.GetUniversalAdditionalCameraData().renderShadows = false;
                var q = new GameObject("Mirror glass " + i); q.layer = Mat.CabinLayer; q.transform.SetParent(transform, false); var at = MirrorAt[i] + (i == 1 ? Vector3.zero : new Vector3(0, 0, -.012f)); q.transform.localPosition = at;
                q.transform.localRotation = i == 1 ? Quaternion.LookRotation(new Vector3(Eye.x * .6f, -.03f, Eye.z - at.z)) : Quaternion.Euler(0, 180, 0);
                q.AddComponent<MeshFilter>().sharedMesh = Rounded(MirrorSize[i].x, MirrorSize[i].y, i == 1 ? .018f : .03f); q.AddComponent<MeshRenderer>().sharedMaterial = _glass[i] = Mat.Unlit(Color.white);
                var frame = new GameObject("Mirror frame") { layer = Mat.CabinLayer }; frame.transform.SetParent(q.transform, false); frame.transform.localPosition = Vector3.back * .002f; float edge = i == 1 ? .012f : .01f; frame.AddComponent<MeshFilter>().sharedMesh = Rounded(MirrorSize[i].x + edge, MirrorSize[i].y + edge, i == 1 ? .024f : .035f); frame.AddComponent<MeshRenderer>().sharedMaterial = Mat.Unlit(new Color(.012f, .012f, .013f));
            }

            // Instruments, in the hood above the wheel: speed in the middle, signal arrows at the sides, gear on the right.
            _speed = Label("0", Dial(0, .012f), .066f); Label("km/h", Dial(0, -.027f), .017f, .7f); _gear = Label("D", Dial(.082f, .010f), .040f); Color off = new Color(.10f, .14f, .12f); _leftTell = Tell(Dial(-.125f, .012f), 90, off); _rightTell = Tell(Dial(.125f, .012f), -90, off);
            _bar = Bar(Dial(0, -.044f, .0160f), .26f, .0025f, new Color(.16f, .19f, .21f)); _fill = Bar(Dial(0, -.044f, .0165f), .26f, .0025f, new Color(.25f, .72f, .95f));
            _clock = Label("", new Vector3(.03f, .945f, 1.890f), .024f); _clock.transform.localRotation = Quaternion.Euler(8, 0, 0); var park = Label("G2 Ready", new Vector3(.03f, .905f, 1.895f), .011f, .55f); park.transform.localRotation = Quaternion.Euler(8, 0, 0);

            _show = new GameObject("Outside camera").AddComponent<Camera>(); _show.transform.SetParent(transform, false); _show.cullingMask = ~((1 << Mat.CabinLayer) | (1 << Mat.OverlayLayer)); _show.nearClipPlane = .2f; _show.farClipPlane = 800; _show.fieldOfView = 34; _show.enabled = false; _show.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Pip = new RenderTexture(512, 288, 24) { name = "Driver picture" }; Quality(640, true, 420, 90);
            // In the outside views a wedge on the road shows where the driver is looking.
            var cone = new GameObject("Look wedge") { layer = Mat.ShellLayer }; _cone = cone.transform; _cone.SetParent(transform, false); _cone.localPosition = new Vector3(Eye.x, .08f, Eye.z); cone.AddComponent<MeshFilter>().sharedMesh = new Mesh { vertices = new[] { Vector3.zero, new Vector3(-3.2f, 0, 13), new Vector3(3.2f, 0, 13) }, triangles = new[] { 0, 1, 2 } };
            var wedge = cone.AddComponent<MeshRenderer>(); wedge.sharedMaterial = Mat.Fade(new Color(.95f, .72f, .02f, .5f)); wedge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cone.SetActive(false);
        }

        /// <summary>Picture detail for this phone: mirror size, colour grading, and how far houses and small trim are drawn.</summary>
        public void Quality(int mirrorPx, bool post, float world, float detail)
        {
            if (mirrorPx != _mirrorPx)
            {
                _mirrorPx = mirrorPx;
                for (int i = 0; i < 3; i++)
                {
                    int w = i == 1 ? mirrorPx * 6 / 5 : mirrorPx; var rt = new RenderTexture(w, Mathf.RoundToInt(w * MirrorSize[i].y / MirrorSize[i].x), 24) { name = "Mirror " + i }; var old = Mirrors[i].targetTexture;
                    Mirrors[i].targetTexture = rt; _glass[i].SetTexture("_BaseMap", rt); if (old) { old.Release(); Destroy(old); }
                }
            }
            Head.GetUniversalAdditionalCameraData().renderPostProcessing = _show.GetUniversalAdditionalCameraData().renderPostProcessing = post;
            Cull(Head, world, detail); Cull(_show, world, detail); foreach (var m in Mirrors) Cull(m, Mathf.Min(world, 170), detail * .5f);
        }
        static void Cull(Camera c, float world, float detail) { var d = new float[32]; d[0] = world; d[Mat.DetailLayer] = detail; c.layerCullDistances = d; c.layerCullSpherical = true; }
        Transform _bar, _fill; TextMesh _clock;
        /// <summary>A point on the instrument panel, which leans back to face the driver.</summary>
        static Vector3 Dial(float x, float y, float lift = .0165f) => new Vector3(-.37f, .985f, 1.895f) + Quaternion.Euler(14, 0, 0) * new Vector3(x, y, -lift);
        static Transform Strip(GameObject go, Color c, Mesh m) { go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = Mat.Unlit(c); return go.transform; }
        Transform Bar(Vector3 at, float w, float h, Color c)
        {
            var go = new GameObject("Bar") { layer = Mat.CabinLayer }; go.transform.SetParent(transform, false); go.transform.localPosition = at - Vector3.right * w / 2; go.transform.localRotation = Quaternion.Euler(14, 0, 0); return Strip(go, c, new Mesh { vertices = new[] { new Vector3(0, -h / 2), new Vector3(0, h / 2), new Vector3(w, h / 2), new Vector3(w, -h / 2) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } });
        }

        TextMesh Label(string s, Vector3 at, float size, float bright = .95f)
        {
            var t = new GameObject("Label").AddComponent<TextMesh>(); t.gameObject.layer = Mat.CabinLayer; t.transform.SetParent(transform, false); t.transform.localPosition = at; t.transform.localRotation = Quaternion.Euler(14, 0, 0);
            var f = Resources.Load<Font>("Fonts/Atkinson-Bold"); t.font = f; t.fontSize = 96; t.characterSize = size / 9.6f; t.anchor = TextAnchor.MiddleCenter; t.color = new Color(bright, bright, bright); t.text = s;
            var m = new Material(Resources.Load<Material>("Materials/WorldText")); m.mainTexture = f.material.mainTexture; t.GetComponent<MeshRenderer>().sharedMaterial = m; Font.textureRebuilt += ff => { if (ff == f && m) m.mainTexture = f.material.mainTexture; }; return t;
        }
        Material Tell(Vector3 at, float turn, Color c)
        {
            var go = new GameObject("Tell-tale") { layer = Mat.CabinLayer }; go.transform.SetParent(transform, false); go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(14, 0, turn);
            Strip(go, c, new Mesh { vertices = new[] { new Vector3(-.012f, 0), new Vector3(0, .015f), new Vector3(.012f, 0), new Vector3(-.005f, 0), new Vector3(.005f, 0), new Vector3(.005f, -.013f), new Vector3(-.005f, -.013f) }, triangles = new[] { 0, 1, 2, 3, 4, 5, 3, 5, 6 } }); return go.GetComponent<MeshRenderer>().sharedMaterial;
        }

        /// <summary>Shows the car from outside, slowly going round it, behind the home screen.</summary>
        /// <summary>Chooses the camera. orbit is the slow circle round the car behind the home screen.</summary>
        public void Use(Cam view, bool orbit = false)
        {
            _view = view; _orbiting = orbit; bool outside = orbit || view != Cam.Driver; _show.enabled = outside; _show.ResetProjectionMatrix(); _show.fieldOfView = orbit ? 34 : view == Cam.Above ? 46 : 50;
            Head.targetTexture = outside ? Pip : null; Head.enabled = !outside; _pipFor = 0; _camYaw = transform.eulerAngles.y; _cone.gameObject.SetActive(false);
        }
        /// <summary>A crash throws the driver forward.</summary>
        public void Jolt() => _crash = 0;

        void LateUpdate()
        {
            if (!_show.enabled) return;
            if (_orbiting)
            {
                if (!ReducedMotion) _orbit += Time.deltaTime * 2.2f; float a = (28 + 16 * Mathf.Sin(_orbit * .12f)) * Mathf.Deg2Rad; var mid = new Vector3(0, .62f, 1.35f);
                var at = mid + new Vector3(-Mathf.Sin(a) * 9.2f, .78f, Mathf.Cos(a) * 9.2f); _show.transform.localPosition = at; _show.transform.localRotation = Quaternion.LookRotation(mid - at); _show.ResetProjectionMatrix(); var p = _show.projectionMatrix; p[0, 2] = -.42f; p[1, 2] = -.06f; _show.projectionMatrix = p; return;
            }
            // The camera follows the car's direction a little late, so a turn can be seen.
            var car = transform.position; _camYaw = Mathf.LerpAngle(_camYaw, transform.eulerAngles.y, ReducedMotion ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 4.5f)); var q = Quaternion.Euler(0, _camYaw, 0); var shake = Vector3.up * _kick * .35f;
            if (_view == Cam.Behind) { var at = car + q * new Vector3(0, 3.1f, -6.4f); _show.transform.SetPositionAndRotation(at + shake, Quaternion.LookRotation(car + q * new Vector3(0, 1.1f, 10) - at)); }
            else _show.transform.SetPositionAndRotation(car + q * new Vector3(0, 46, -3) + q * Vector3.forward * _kick, Quaternion.Euler(72, _camYaw, 0));
        }
        static float Toward(Look l)
        {
            switch (l) { case Look.LeftMirror: return 190; case Look.CentreMirror: return 180; case Look.RightMirror: return 170; case Look.LeftSide: return -65; case Look.RightSide: return 65; case Look.LeftShoulder: return -122; case Look.RightShoulder: return 125; case Look.RearWindow: return 178; default: return 0; }
        }

        static Vector3 Aim(Look l)
        {
            // Yaw, pitch, field of view as a share of normal.
            if (l >= Look.LeftMirror && l <= Look.RightMirror)
            {
                var d = MirrorAt[(int)l - 1] - Eye; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; return new Vector3(yaw * .97f, pitch * .9f, l == Look.CentreMirror ? .44f : .36f);
            }
            switch (l)
            {
                case Look.LeftSide: return new Vector3(-62, 2, 1); case Look.RightSide: return new Vector3(62, 2, 1);
                case Look.LeftShoulder: return new Vector3(-112, 5, 1); case Look.RightShoulder: return new Vector3(118, 5, 1);
                case Look.RearWindow: return new Vector3(172, 4, 1); default: return new Vector3(0, 2.5f, 1);
            }
        }

        public void Show(in ReplayFrame f, float dt, bool snap = false)
        {
            // The body dips under braking, squats under gas and leans in turns. The head stays nearly level, as it does in a real car.
            float v = (float)f.Speed, h = (float)f.Heading; if (snap || dt <= 0) { _push = _dive = _lean = 0; } else { float acc = Mathf.Clamp((v - _lastSpeed) / dt, -8, 5), side = Mathf.Clamp(v * Mathf.DeltaAngle(_lastHeading * Mathf.Rad2Deg, h * Mathf.Rad2Deg) * Mathf.Deg2Rad / dt, -6, 6); _push = Mathf.Lerp(_push, acc, 1 - Mathf.Exp(-dt * 7)); _dive = Mathf.Lerp(_dive, _push * -.18f, 1 - Mathf.Exp(-dt * 6)); _lean = Mathf.Lerp(_lean, side * .2f, 1 - Mathf.Exp(-dt * 5)); }
            _lastSpeed = v; _lastHeading = h; if (ReducedMotion) _push = _dive = _lean = 0; transform.SetPositionAndRotation(new Vector3((float)f.X, 0, (float)f.Y), Mat.Yaw(f.Heading) * Quaternion.Euler(_dive, 0, _lean));
            _wheel.localRotation = Quaternion.Euler(0, 0, (float)f.Steer / .61f * 470);
            int kmh = Mathf.RoundToInt((float)System.Math.Abs(f.Speed) * 3.6f); if (kmh != _kmh) _speed.text = (_kmh = kmh).ToString(); _fill.localScale = new Vector3(Mathf.Clamp01(Mathf.Abs(v) * 3.6f / 80), 1, 1); var now = System.DateTime.Now; if (_clock.text.Length == 0 || now.Second == 0) _clock.text = now.ToString("h:mm");
            bool blink = Mathf.Repeat((float)f.T, .72f) < .36f; _leftTell.SetColor("_BaseColor", f.Signal == Signal.Left && blink ? new Color(.25f, 1.3f, .45f) : new Color(.07f, .09f, .08f)); _rightTell.SetColor("_BaseColor", f.Signal == Signal.Right && blink ? new Color(.25f, 1.3f, .45f) : new Color(.07f, .09f, .08f));
            Light(_tailMat, f.BrakeLights, new Color(1, .1f, .07f));
            _crash += dt; _kick = _crash < 1.5f && !ReducedMotion ? Mathf.Exp(-_crash * 5) * Mathf.Cos(_crash * 28) : 0; Turn(f.Look, dt, snap);
            if (_orbiting || _view == Cam.Driver) return;
            // Outside the car a look still counts. A small picture shows what the driver sees, and a wedge shows where.
            bool looking = f.Look != Look.Ahead; _pipFor = looking ? .35f : _pipFor - dt; Head.enabled = _pipFor > 0; if (_cone.gameObject.activeSelf != looking) _cone.gameObject.SetActive(looking); if (looking) _cone.localRotation = Quaternion.Euler(0, Toward(f.Look), 0);
        }
        int _kmh = -1;
        public void SetGear(Gear g) => _gear.text = g.ToString();

        void Turn(Look l, float dt, bool snap)
        {
            var a = Aim(l); float time = (float)GlanceLog.TravelSeconds(l == Look.Ahead ? _look : l); if (time < .05f) time = .2f; if (l != Look.Ahead) _look = l;
            float k = snap || ReducedMotion ? 1 : 1 - Mathf.Exp(-dt * 3.2f / time); _yaw = Mathf.Lerp(_yaw, a.x, k); _pitch = Mathf.Lerp(_pitch, a.y, k); _fov = Mathf.Lerp(_fov, BaseFov * a.z, k);
            // Turning to look over a shoulder also leans the head a little, which is how people see past the pillar.
            float lean = Mathf.Clamp01(Mathf.Abs(_yaw) / 110); Head.transform.localPosition = Eye + new Vector3(Mathf.Sign(_yaw) * .05f * lean, 0, .10f * lean - _push * .004f) + new Vector3(0, -.03f, .2f) * _kick; Head.transform.localRotation = Quaternion.Euler(-_dive * .6f, 0, -_lean * .6f) * Quaternion.Euler(_pitch, _yaw, 0); Head.fieldOfView = _fov;
        }

        /// <summary>One mirror per frame. The one being looked at refreshes every frame.</summary>
        public void RefreshMirrors(Look l, int every = 1)
        {
            _frame++; for (int i = 0; i < 3; i++) Mirrors[i].enabled = Head.enabled && ((int)l == i + 1 || ((int)l < 1 || (int)l > 3) && _frame % (3 * every) == i * every);
        }
    }

    /// <summary>Other cars, one model each, placed from the simulation.</summary>
    public sealed class ActorViews
    {
        readonly List<Transform> _cars = new List<Transform>(); readonly Transform _root;
        static readonly int[] Paints = { 0x7A1F1C, 0xC4C7C9, 0x1E2E44, 0x59636B, 0xE6E6E1, 0x2F4638 }; static readonly string[] Kinds = { "suv", "sedan", "hatch", "sedan", "suv", "hatch", "sedan" };
        readonly List<AudioSource> _noise = new List<AudioSource>(); readonly List<Vector3> _last = new List<Vector3>();
        /// <summary>Other cars can be heard coming and going while driving, but not in a replay.</summary>
        public bool Audible;
        public ActorViews(Transform parent) { _root = new GameObject("Traffic").transform; _root.SetParent(parent, false); }
        public void Show((double x, double y, double heading)[] at)
        {
            while (_cars.Count < at.Length)
            {
                int k = _cars.Count; var pivot = new GameObject("Car").transform; pivot.SetParent(_root, false); Mat.Car(Kinds[k % Kinds.Length], pivot, Mat.Make("paint", Mat.Hex(Paints[k % Paints.Length]))).localPosition = Vector3.back * 1.35f; _cars.Add(pivot); _last.Add(Vector3.zero);
                var a = pivot.gameObject.AddComponent<AudioSource>(); a.clip = Sound.Tyres; a.loop = true; a.spatialBlend = 1; a.minDistance = 3; a.maxDistance = 70; a.rolloffMode = AudioRolloffMode.Linear; a.volume = 0; a.dopplerLevel = .6f; _noise.Add(a);
            }
            for (int i = 0; i < _cars.Count; i++)
            {
                bool on = i < at.Length; if (_cars[i].gameObject.activeSelf != on) _cars[i].gameObject.SetActive(on); if (!on) continue; var p = new Vector3((float)at[i].x, 0, (float)at[i].y); _cars[i].SetPositionAndRotation(p, Mat.Yaw(at[i].heading));
                float v = Time.deltaTime > 0 ? (p - _last[i]).magnitude / Time.deltaTime : 0; _last[i] = p; _noise[i].volume = Audible && v < 60 ? Mathf.Lerp(_noise[i].volume, Mathf.Clamp01(v / 16) * .5f, Time.deltaTime * 5) : 0; if (Audible && !_noise[i].isPlaying) _noise[i].Play();
            }
        }
    }
}
