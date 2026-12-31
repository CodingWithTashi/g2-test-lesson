using System.Collections.Generic;
using G2.Core;
using UnityEngine;

namespace G2.Game
{
    /// <summary>Colours and shared materials. Core plane (x, y) maps to Unity (x, 0, z).</summary>
    public static class Mat
    {
        public const int CabinLayer = 8, ShellLayer = 9, OverlayLayer = 10;
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static readonly Dictionary<string, (Color c, float smooth)> Look = new Dictionary<string, (Color, float)>
        {
            ["asphalt"] = (Hex(0x4A4D50), .1f), ["concrete"] = (Hex(0xA9A79F), .1f), ["curb"] = (Hex(0xBDBBB3), .1f), ["grass"] = (Hex(0x6B7F45), 0), ["paintwhite"] = (Hex(0xE4E4DE), .2f), ["paintyellow"] = (Hex(0xE0AE1C), .2f), ["pole"] = (Hex(0x8C9194), .3f), ["wood"] = (Hex(0x6A5747), 0),
            ["paint"] = (Hex(0x4E6478), .75f), ["glass"] = (Hex(0x1A2228), .9f), ["dark"] = (Hex(0x17181A), .3f), ["tyre"] = (Hex(0x141414), .1f), ["rim"] = (Hex(0x9DA1A4), .6f), ["lampw"] = (Hex(0xE8E8DD), .8f), ["lampr"] = (Hex(0x7E1512), .6f), ["dash"] = (Hex(0x25282B), .15f), ["trim"] = (Hex(0x3A3D40), .2f), ["cloth"] = (Hex(0x47494C), 0), ["headliner"] = (Hex(0xA8A69E), 0),
            ["wall"] = (Hex(0x9C6B52), 0), ["roof"] = (Hex(0x4B4648), 0), ["window"] = (Hex(0x3A4852), .8f), ["door"] = (Hex(0x6B2F28), .3f), ["white"] = (Hex(0xDEDDD6), .1f), ["leaf"] = (Hex(0x587A3A), 0), ["bark"] = (Hex(0x57483B), 0)
        };
        public static Color Hex(int v) => new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);

        public static Material Get(string name)
        {
            if (Cache.TryGetValue(name, out var m) && m) return m;
            var (c, s) = Look.TryGetValue(name, out var l) ? l : (Color.grey, 0f);
            return Cache[name] = Lit(c, s, name);
        }
        public static Material Lit(Color c, float smooth, string name = "")
        {
            var m = new Material(Resources.Load<Material>("Materials/Lit")) { name = name }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); return m;
        }
        public static Material Unlit(Color c, Texture t = null)
        {
            var m = new Material(Resources.Load<Material>("Materials/Unlit")); m.SetColor("_BaseColor", c); if (t) m.SetTexture("_BaseMap", t); return m;
        }
        public static Material Sign(string file)
        {
            if (Cache.TryGetValue("sign:" + file, out var m) && m) return m;
            m = new Material(Resources.Load<Material>("Materials/Cutout")); m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Signs/" + file)); return Cache["sign:" + file] = m;
        }
        public static Vector3 W(Vec2 p, float y = 0) => new Vector3((float)p.X, y, (float)p.Y);
        public static Quaternion Yaw(double heading) => Quaternion.Euler(0, 90 - (float)heading * Mathf.Rad2Deg, 0);

        public static GameObject Model(string name, Transform parent, Dictionary<string, Material> swap = null, int layer = 0, bool shadows = true)
        {
            var go = Object.Instantiate(Resources.Load<GameObject>("Models/" + name), parent); go.name = name; go.transform.localRotation = Quaternion.Euler(0, 180, 0) * go.transform.localRotation;   // Blender's forward arrives as -Z
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                string key = r.name.Split('.')[0]; r.sharedMaterial = swap != null && swap.TryGetValue(key, out var m) ? m : Get(key);
                r.gameObject.layer = layer; if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return go;
        }
    }

    /// <summary>Flat and extruded shapes collected per material, so a whole street is a handful of draw calls.</summary>
    public sealed class MeshBag
    {
        readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>(); readonly List<int> _t = new List<int>();
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = _v.Count; var n = Vector3.Cross(b - a, c - a).normalized; _v.AddRange(new[] { a, b, c, d }); for (int k = 0; k < 4; k++) _n.Add(n); _t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        /// <summary>A strip on the ground from a to b, drawn at the given height.</summary>
        public void Strip(Vec2 a, Vec2 b, double width, float y)
        {
            var side = (b - a) * (1 / (b - a).Length); side = side.Left * (width / 2);
            Quad(Mat.W(a + side, y), Mat.W(b + side, y), Mat.W(b - side, y), Mat.W(a - side, y));
        }
        /// <summary>A line painted along a lane, solid or dashed.</summary>
        public void Line(Lane l, double from, double to, double left, double width, double dash = 0, double gap = 0)
        {
            for (double s = from; s < to; s += dash > 0 ? dash + gap : 20) Strip(l.At(s, left), l.At(System.Math.Min(to, s + (dash > 0 ? dash : 20)), left), width, .012f);
        }
        public void Fan(IReadOnlyList<Vector3> ring)
        {
            var c = Vector3.zero; foreach (var p in ring) c += p; c /= ring.Count; int i = _v.Count; _v.Add(c); _n.Add(Vector3.up);
            foreach (var p in ring) { _v.Add(p); _n.Add(Vector3.up); }
            for (int k = 0; k < ring.Count; k++) _t.AddRange(new[] { i, i + 1 + (k + 1) % ring.Count, i + 1 + k });
        }
        public void Band(IReadOnlyList<Vector3> outer, IReadOnlyList<Vector3> inner)
        {
            for (int k = 0; k < outer.Count; k++) { int j = (k + 1) % outer.Count; Quad(outer[j], outer[k], inner[k], inner[j]); }
        }
        public void Box(Vector3 c, Vector3 s)
        {
            Vector3 x = Vector3.right * s.x / 2, y = Vector3.up * s.y / 2, z = Vector3.forward * s.z / 2;
            Quad(c - x - z - y, c - x - z + y, c + x - z + y, c + x - z - y); Quad(c + x + z - y, c + x + z + y, c - x + z + y, c - x + z - y);
            Quad(c - x + z - y, c - x + z + y, c - x - z + y, c - x - z - y); Quad(c + x - z - y, c + x - z + y, c + x + z + y, c + x + z - y); Quad(c - x + y - z, c - x + y + z, c + x + y + z, c + x + y - z);
        }
        public GameObject Build(string name, Material m, Transform parent)
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = name }; mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetTriangles(_t, 0); mesh.RecalculateBounds();
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m; return go;
        }
    }

    /// <summary>Builds the visible street from the same map data the scoring uses, so what you see is what is judged.</summary>
    public static class World
    {
        const float CurbHeight = .15f;

        public static Transform Build(RoadMap map)
        {
            var root = new GameObject("World").transform;
            MeshBag road = new MeshBag(), curb = new MeshBag(), walk = new MeshBag(), grass = new MeshBag(), white = new MeshBag(), yellow = new MeshBag(), pole = new MeshBag(), wood = new MeshBag();
            road.Quad(new Vector3(-800, 0, -500), new Vector3(-800, 0, 200), new Vector3(800, 0, 200), new Vector3(800, 0, -500));
            foreach (var c in map.Curbs)
            {
                var o = Ring(c, 0, CurbHeight); curb.Band(Ring(c, 0, 0), o); var i = Ring(c, .18, CurbHeight); curb.Band(o, i);
                var b = Ring(c, 1.6, CurbHeight); grass.Band(i, b); var w = Ring(c, 3.2, CurbHeight + .01f); walk.Band(b, w); grass.Fan(w);
            }

            Lane nb = map.Lane("maple_nb"), eb0 = map.Lane("orchard_eb0"), eb1 = map.Lane("orchard_eb1"), wb0 = map.Lane("orchard_wb0"), wb1 = map.Lane("orchard_wb1");
            var stop = map.Stops[0]; double cross = -eb0.Points[0].X;                         // distance along Orchard to the crossing
            // Yellow separates directions, white separates lanes going the same way.
            yellow.Line(nb, 0, stop.LineS, nb.Width / 2, .12, 3, 6);
            yellow.Line(nb, stop.LineS - 30, stop.LineS, nb.Width / 2, .12);
            foreach (var (a, b) in new[] { (0.0, cross - 10), (cross + 10, eb1.Length) }) { yellow.Line(eb1, a, b, eb1.Width / 2 - .11, .11); yellow.Line(eb1, a, b, eb1.Width / 2 + .11, .11); white.Line(eb1, a, b, -eb1.Width / 2, .12, 3, 6); }
            double wbCross = wb1.Points[0].X; foreach (var (a, b) in new[] { (0.0, wbCross - 10), (wbCross + 10, wb1.Length) }) white.Line(wb1, a, b, -wb1.Width / 2, .12, 3, 6);
            white.Strip(nb.At(stop.LineS + .25, nb.Width / 2), nb.At(stop.LineS + .25, -nb.Width / 2), .45, .013f);
            for (int k = 0; k < 2; k++) white.Strip(new Vec2(-3.5, -12.2 + k * 2.6), new Vec2(3.5, -12.2 + k * 2.6), .15, .013f);

            Post(pole, new Vec2(4.3, -14.2), 3.0f); SignAt(root, "stop", new Vec2(4.3, -14.2), 2.45f, .75f, .75f, 180);
            SignAt(root, "maple", new Vec2(4.36, -14.2), 3.15f, .9f, .19f, 90); SignAt(root, "orchard", new Vec2(4.3, -14.15), 3.35f, .9f, .19f, 180); SignAt(root, "maple", new Vec2(4.24, -14.2), 3.15f, .9f, .19f, 270);
            foreach (var l in new[] { nb, eb0 })
                for (int k = 0; k < l.Limits.Length; k++)
                {
                    double s = k == 0 ? (l == eb0 ? cross + 45 : 16) : l.Limits[k].FromS; var at = l.At(s, -l.Width / 2 - .9); float yaw = 270 - (float)(l.Project(at).heading * Mathf.Rad2Deg);
                    bool school = l.Limits[k].School; Post(pole, at, school ? 3.1f : 2.5f); SignAt(root, "max" + (int)l.Limits[k].Kmh, at, 2.05f, .6f, .8f, yaw); if (school) SignAt(root, "school", at, 2.85f, .75f, .75f, yaw);
                }

            // Streetscape. A fixed seed keeps every run identical.
            var rng = new System.Random(5); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var walls = new[] { 0x9C6B52, 0x8A5A48, 0xB59C84, 0xA9A294, 0x7D6B62 }; var wallMats = new List<Material>(); foreach (var w in walls) wallMats.Add(Mat.Lit(Mat.Hex(w), 0));
            void House(float x, float z, float yaw)
            {
                bool two = rng.NextDouble() < .55; var h = Mat.Model(two ? "house1" : "house2", root, new Dictionary<string, Material> { ["wall"] = wallMats[rng.Next(wallMats.Count)] }); h.transform.SetPositionAndRotation(new Vector3(x, CurbHeight, z), Quaternion.Euler(0, yaw, 0) * h.transform.rotation);
            }
            void Tree(float x, float z)
            {
                var t = Mat.Model(rng.NextDouble() < .6 ? "tree1" : "tree2", root); t.transform.SetPositionAndRotation(new Vector3(x, CurbHeight, z), Quaternion.Euler(0, R(0, 360), 0) * t.transform.rotation); t.transform.localScale *= R(.85f, 1.45f);
            }
            void Drive(float x0, float z0, float x1, float z1) => walk.Quad(new Vector3(x0, .172f, z0), new Vector3(x0, .172f, z1), new Vector3(x1, .172f, z1), new Vector3(x1, .172f, z0));
            for (int k = 0; k < 14; k++)
            {
                float z = -42 - k * 18.5f; House(17 + R(0, 2), z, 90); House(-17 - R(0, 2), z - 6, -90); Drive(3.7f, z - 8.5f, 13, z - 5.5f); Drive(-13, z - 14.5f, -3.7f, z - 11.5f);
                Tree(8.6f + R(0, 1.5f), z + 5 + R(-2, 2)); if (k % 2 == 0) Tree(-9 - R(0, 1.5f), z + R(-2, 2)); Tree(30 + R(0, 6), z + R(-6, 6)); Tree(-30 - R(0, 6), z + R(-6, 6));
            }
            for (int k = 0; k < 30; k++)
            {
                float x = -268 + k * 22; House(x, 24 + R(0, 3), 0); Tree(x + 9, 13 + R(0, 3)); Tree(x + R(-6, 6), 40 + R(0, 6));
                if (Mathf.Abs(x) > 34) { House(x + 5, -24 - R(0, 3), 180); Tree(x - 5, -13 - R(0, 3)); }
                Post(wood, new Vec2(x + 4, 8.6), 9, .26f); wood.Box(new Vector3(x + 4, 8.3f, 8.6f), new Vector3(.12f, .12f, 2.2f));
            }
            road.Build("Road", Mat.Get("asphalt"), root); curb.Build("Curb", Mat.Get("curb"), root); walk.Build("Sidewalk", Mat.Get("concrete"), root); grass.Build("Grass", Mat.Get("grass"), root);
            white.Build("White paint", Mat.Get("paintwhite"), root); yellow.Build("Yellow paint", Mat.Get("paintyellow"), root); pole.Build("Sign posts", Mat.Get("pole"), root); wood.Build("Utility poles", Mat.Get("wood"), root);
            StaticBatchingUtility.Combine(root.gameObject);
            return root;
        }

        static List<Vector3> Ring(CurbBlock c, double inset, float y)
        {
            var r = new List<Vector3>(); double rad = System.Math.Max(.3, c.Radius - inset), x0 = c.X0 + inset + rad, x1 = c.X1 - inset - rad, y0 = c.Y0 + inset + rad, y1 = c.Y1 - inset - rad; const int n = 10;
            foreach (var (cx, cy, a) in new[] { (x1, y1, 0.0), (x0, y1, 90.0), (x0, y0, 180.0), (x1, y0, 270.0) })
                for (int i = 0; i <= n; i++) { double t = (a + 90.0 * i / n) * System.Math.PI / 180; r.Add(new Vector3((float)(cx + rad * System.Math.Cos(t)), y, (float)(cy + rad * System.Math.Sin(t)))); }
            return r;
        }
        static void Post(MeshBag b, Vec2 p, float h, float w = .06f) => b.Box(new Vector3((float)p.X, h / 2, (float)p.Y), new Vector3(w, h, w));

        /// <summary>yaw is the way the sign faces. A grey back stops drivers behind it from reading it.</summary>
        static void SignAt(Transform root, string file, Vec2 p, float y, float w, float h, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); var face = q * Vector3.forward; var g = new GameObject("Sign " + file); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(Mat.W(p, y) + face * .045f, q);
            g.AddComponent<MeshFilter>().sharedMesh = CarView.QuadMesh(w, h, true); g.AddComponent<MeshRenderer>().sharedMaterial = Mat.Sign(file);
        }
    }
}
