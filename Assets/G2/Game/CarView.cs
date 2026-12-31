using System.Collections.Generic;
using G2.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace G2.Game
{
    /// <summary>The player's car: cabin, wheel, speedometer, three working mirrors and the driver's head.</summary>
    public sealed class CarView : MonoBehaviour
    {
        public static readonly Vector3 Eye = new Vector3(-.37f, 1.19f, 1.10f);
        static readonly Vector3[] MirrorAt = { new Vector3(-.98f, .93f, 1.945f), new Vector3(-.02f, 1.325f, 1.72f), new Vector3(.98f, .93f, 1.945f) };
        static readonly Vector2[] MirrorSize = { new Vector2(.195f, .135f), new Vector2(.25f, .068f), new Vector2(.195f, .135f) };
        static readonly float[] MirrorYaw = { 180 + 9, 180, 180 - 10 }, MirrorFov = { 21, 24, 24 };

        public Camera Head { get; private set; }
        public Camera[] Mirrors { get; } = new Camera[3];
        public float BaseFov = 56; public bool ReducedMotion;
        Transform _wheel, _needle; Material _tailMat, _leftMat, _rightMat, _leftTell, _rightTell; TextMesh _gear, _speed; float _yaw, _pitch, _fov; int _frame; Look _look;

        public static Mesh QuadMesh(float w, float h, bool flipU)
        {
            // Faces +Z. flipU mirrors the picture left to right, as real glass does.
            var m = new Mesh(); float x = w / 2, y = h / 2, l = flipU ? 1 : 0, r = 1 - l;
            m.vertices = new[] { new Vector3(-x, -y), new Vector3(x, -y), new Vector3(x, y), new Vector3(-x, y) }; m.uv = new[] { new Vector2(l, 0), new Vector2(r, 0), new Vector2(r, 1), new Vector2(l, 1) };
            m.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 }; return m;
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
            Mat.Model("cabin", transform, null, Mat.CabinLayer, false);
            Mat.Model("sedan", transform, new Dictionary<string, Material> { ["lampr"] = _tailMat, ["paint"] = paint }, Mat.ShellLayer);
            var pivot = new GameObject("Wheel pivot").transform; pivot.SetParent(transform, false); pivot.localPosition = new Vector3(-.37f, .81f, 1.70f); pivot.localRotation = Quaternion.Euler(24, 0, 0);
            _wheel = new GameObject("Wheel turn").transform; _wheel.SetParent(pivot, false); Mat.Model("wheel", _wheel, null, Mat.CabinLayer, false);

            Head = new GameObject("Head camera").AddComponent<Camera>(); Head.transform.SetParent(transform, false); Head.transform.localPosition = Eye; Head.nearClipPlane = .06f; Head.farClipPlane = 420; Head.cullingMask = ~((1 << Mat.ShellLayer) | (1 << Mat.OverlayLayer));
            Head.fieldOfView = _fov = BaseFov; var d = Head.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.antialiasing = AntialiasingMode.None;
            for (int i = 0; i < 3; i++)
            {
                var rt = new RenderTexture(i == 1 ? 768 : 640, i == 1 ? 208 : 443, 24) { name = "Mirror " + i };
                var c = Mirrors[i] = new GameObject("Mirror camera " + i).AddComponent<Camera>(); c.transform.SetParent(transform, false); c.transform.localPosition = MirrorAt[i] + (i == 1 ? Vector3.zero : Vector3.back * .1f); c.transform.localRotation = Quaternion.Euler(i == 1 ? 3 : 2.5f, MirrorYaw[i], 0);
                float aspect = MirrorSize[i].x / MirrorSize[i].y; c.aspect = aspect; c.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(MirrorFov[i] * Mathf.Deg2Rad / 2) / aspect) * Mathf.Rad2Deg; c.nearClipPlane = i == 1 ? .1f : .05f; c.farClipPlane = 160; c.targetTexture = rt; c.enabled = false;
                c.cullingMask = i == 1 ? ~((1 << Mat.ShellLayer) | (1 << Mat.OverlayLayer)) : ~((1 << Mat.CabinLayer) | (1 << Mat.OverlayLayer)); c.GetUniversalAdditionalCameraData().renderShadows = false;
                var q = new GameObject("Mirror glass " + i); q.layer = Mat.CabinLayer; q.transform.SetParent(transform, false); var at = MirrorAt[i] + (i == 1 ? Vector3.zero : new Vector3(0, 0, -.005f)); q.transform.localPosition = at;
                q.transform.localRotation = i == 1 ? Quaternion.LookRotation(new Vector3(Eye.x * .6f, -.03f, Eye.z - at.z)) : Quaternion.Euler(0, 180, 0);
                q.AddComponent<MeshFilter>().sharedMesh = QuadMesh(MirrorSize[i].x, MirrorSize[i].y, false); q.AddComponent<MeshRenderer>().sharedMaterial = Mat.Unlit(Color.white, rt);
                if (i == 1) { var back = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(back.GetComponent<Collider>()); back.layer = Mat.CabinLayer; back.transform.SetParent(q.transform, false); back.transform.localScale = new Vector3(.27f, .088f, .02f); back.transform.localPosition = new Vector3(0, 0, -.013f); back.GetComponent<Renderer>().sharedMaterial = Mat.Get("dark"); }
            }

            // Instruments: a needle-free digital speed, the gear and the signal arrows, seen through the wheel.
            _speed = Label("--", new Vector3(-.37f, .985f, 1.925f), .028f); _gear = Label("D", new Vector3(-.225f, .982f, 1.925f), .018f);
            Color g = new Color(.2f, .85f, .35f); _leftTell = Tell(-.47f, "◄", g); _rightTell = Tell(-.27f, "►", g);
        }

        TextMesh Label(string s, Vector3 at, float size)
        {
            var t = new GameObject("Label").AddComponent<TextMesh>(); t.gameObject.layer = Mat.CabinLayer; t.transform.SetParent(transform, false); t.transform.localPosition = at; t.transform.localRotation = Quaternion.Euler(12, 0, 0);
            var f = Resources.Load<Font>("Fonts/Atkinson-Bold"); t.font = f; t.fontSize = 96; t.characterSize = size / 9.6f; t.anchor = TextAnchor.MiddleCenter; t.color = new Color(.93f, .95f, .95f); t.text = s;
            var m = new Material(Resources.Load<Material>("Materials/WorldText")); m.mainTexture = f.material.mainTexture; t.GetComponent<MeshRenderer>().sharedMaterial = m; Font.textureRebuilt += ff => { if (ff == f && m) m.mainTexture = f.material.mainTexture; }; return t;
        }
        Material Tell(float x, string s, Color c)
        {
            var go = new GameObject("Tell-tale"); go.layer = Mat.CabinLayer; go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(x, .985f, 1.925f); go.transform.localRotation = Quaternion.Euler(12, 0, s == "◄" ? 90 : -90);
            var m = new Mesh { vertices = new[] { new Vector3(-.011f, -.008f), new Vector3(0, .012f), new Vector3(.011f, -.008f) }, triangles = new[] { 0, 1, 2 } }; go.AddComponent<MeshFilter>().sharedMesh = m; var mat = Mat.Unlit(c); go.AddComponent<MeshRenderer>().sharedMaterial = mat; return mat;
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
            transform.SetPositionAndRotation(new Vector3((float)f.X, 0, (float)f.Y), Mat.Yaw(f.Heading));
            _wheel.localRotation = Quaternion.Euler(0, 0, (float)f.Steer / .61f * 470);
            _speed.text = Mathf.RoundToInt((float)System.Math.Abs(f.Speed) * 3.6f).ToString();
            bool blink = Mathf.Repeat((float)f.T, .72f) < .36f; _leftTell.SetColor("_BaseColor", f.Signal == Signal.Left && blink ? new Color(.25f, .95f, .4f) : new Color(.1f, .14f, .12f)); _rightTell.SetColor("_BaseColor", f.Signal == Signal.Right && blink ? new Color(.25f, .95f, .4f) : new Color(.1f, .14f, .12f));
            Light(_tailMat, f.BrakeLights, new Color(1, .1f, .07f));
            Turn(f.Look, dt, snap);
        }
        public void SetGear(Gear g) => _gear.text = g.ToString();

        void Turn(Look l, float dt, bool snap)
        {
            var a = Aim(l); float time = (float)GlanceLog.TravelSeconds(l == Look.Ahead ? _look : l); if (time < .05f) time = .2f; if (l != Look.Ahead) _look = l;
            float k = snap || ReducedMotion ? 1 : 1 - Mathf.Exp(-dt * 3.2f / time); _yaw = Mathf.Lerp(_yaw, a.x, k); _pitch = Mathf.Lerp(_pitch, a.y, k); _fov = Mathf.Lerp(_fov, BaseFov * a.z, k);
            // Turning to look over a shoulder also leans the head a little, which is how people see past the pillar.
            float lean = Mathf.Clamp01(Mathf.Abs(_yaw) / 110); Head.transform.localPosition = Eye + new Vector3(Mathf.Sign(_yaw) * .05f * lean, 0, .10f * lean); Head.transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0); Head.fieldOfView = _fov;
        }

        /// <summary>One mirror per frame. The one being looked at refreshes every frame.</summary>
        public void RefreshMirrors(Look l)
        {
            _frame++; for (int i = 0; i < 3; i++) Mirrors[i].enabled = (int)l == i + 1 || ((int)l < 1 || (int)l > 3) && _frame % 3 == i;
        }
    }

    /// <summary>Other cars, one model each, placed from the simulation.</summary>
    public sealed class ActorViews
    {
        readonly List<Transform> _cars = new List<Transform>(); readonly Transform _root;
        static readonly int[] Paints = { 0x8E2F2A, 0xC9CBCB, 0x2F3B4C, 0x6C7074, 0xE4E2DA, 0x3F5B46 };
        public ActorViews(Transform parent) { _root = new GameObject("Traffic").transform; _root.SetParent(parent, false); }
        public void Show((double x, double y, double heading)[] at)
        {
            while (_cars.Count < at.Length)
            {
                var pivot = new GameObject("Car").transform; pivot.SetParent(_root, false); var m = Mat.Model("sedan", pivot, new Dictionary<string, Material> { ["paint"] = Mat.Lit(Mat.Hex(Paints[_cars.Count % Paints.Length]), .7f) }); m.transform.localPosition += Vector3.back * 1.35f; _cars.Add(pivot);
            }
            for (int i = 0; i < _cars.Count; i++)
            {
                _cars[i].gameObject.SetActive(i < at.Length); if (i < at.Length) _cars[i].SetPositionAndRotation(new Vector3((float)at[i].x, 0, (float)at[i].y), Mat.Yaw(at[i].heading));
            }
        }
    }
}
