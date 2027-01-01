using System.Collections.Generic;
using G2.Core;
using UnityEngine;

namespace G2.Game
{
    /// <summary>Colours and shared materials. Core plane (x, y) maps to Unity (x, 0, z).</summary>
    public static class Mat
    {
        /// <summary>Detail is small trim that is only drawn close by. Far is the ground and the horizon, which are always drawn.</summary>
        public const int CabinLayer = 8, ShellLayer = 9, OverlayLayer = 10, DetailLayer = 11, FarLayer = 12;
        static readonly List<Material> Bumped = new List<Material>();
        /// <summary>Surface bumps cost a phone real time, so the lower detail steps turn them off.</summary>
        public static void Bumps(bool on) { foreach (var m in Bumped) if (m) { if (on) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP"); } }
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        /// <summary>colour, smoothness, metal, texture, metres covered by one texture, normal map, bump strength.</summary>
        static readonly Dictionary<string, (int c, float smooth, float metal, string tex, float size, string bump, float depth)> Look = new Dictionary<string, (int, float, float, string, float, string, float)>
        {
            ["asphalt"] = (0xB9BBBE, .16f, 0, "asphalt", 4, "asphalt", .8f), ["concrete"] = (0xDAD7CF, .12f, 0, "concrete", 1.6f, "concrete", .6f), ["curb"] = (0xE2DFD8, .12f, 0, "concrete", 1.6f, "concrete", .6f), ["grass"] = (0xA9AF93, 0, 0, "grass", 3, "grass", .9f), ["paintwhite"] = (0xDADAD4, .2f, 0, null, 1, null, 0), ["paintyellow"] = (0xE2A91A, .2f, 0, null, 1, null, 0), ["pole"] = (0x9AA0A3, .45f, .6f, null, 1, null, 0), ["wood"] = (0xB0A08F, 0, 0, "bark", 1.2f, "bark", 1), ["wire"] = (0x17181A, 0, 0, null, 1, null, 0), ["tower"] = (0xE8E6E0, .2f, 0, "tower", 26, null, 0),
            ["paint"] = (0x2C4A66, .84f, .08f, null, 1, null, 0), ["glass"] = (0x0C1013, .95f, 0, null, 1, null, 0), ["dark"] = (0x121314, .35f, 0, null, 1, null, 0), ["tyre"] = (0x131313, .18f, 0, null, 1, null, 0), ["rim"] = (0xB4B7BA, .78f, .8f, null, 1, null, 0), ["chrome"] = (0xD2D4D6, .88f, 1, null, 1, null, 0), ["lampw"] = (0xB3B9BD, .94f, .35f, null, 1, null, 0), ["lampr"] = (0x6E100E, .85f, 0, null, 1, null, 0), ["plate"] = (0xB4B6B2, .4f, 0, null, 1, null, 0),
            ["dash"] = (0x26282B, .30f, 0, null, .25f, "grain", .7f), ["trim"] = (0x404347, .28f, 0, null, .25f, "grain", .6f), ["satin"] = (0x8E9297, .68f, .75f, null, 1, null, 0), ["cloth"] = (0xA4A6AA, 0, 0, "fabric", .12f, "fabric", .8f), ["headliner"] = (0xBDB9B0, 0, 0, null, 1, null, 0), ["screen"] = (0x0B1219, .9f, 0, null, 1, null, 0),
            ["brick"] = (0xE6DFDA, .05f, 0, "brick", 1.1f, "brick", .9f), ["brick2"] = (0xE2DED8, .05f, 0, "brick2", 1.1f, "brick2", .9f), ["siding"] = (0xF2F0EA, .15f, 0, "siding", 1.2f, "siding", .8f), ["shingles"] = (0xC9C4C2, .05f, 0, "shingles", 2.3f, "shingles", .9f), ["window"] = (0x1B242B, .93f, 0, null, 1, null, 0), ["door"] = (0x6B2420, .5f, 0, null, 1, null, 0), ["white"] = (0xE6E4DC, .3f, 0, null, 1, null, 0), ["garage"] = (0xD8D5CC, .3f, 0, null, 1, null, 0), ["stone"] = (0xC9C5BC, .1f, 0, "concrete", 2.3f, null, 0), ["lamp"] = (0xF2E6C8, .6f, 0, null, 1, null, 0), ["bark"] = (0xB8AA9C, 0, 0, "bark", 1.2f, "bark", 1)
        };
        public static Color Hex(int v) => new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);

        public static Material Get(string name)
        {
            if (Cache.TryGetValue(name, out var m) && m) return m;
            return Cache[name] = Make(name, null);
        }
        /// <summary>A material from the table, in its own colour or another one.</summary>
        public static Material Make(string name, Color? tint)
        {
            if (!Look.TryGetValue(name, out var l)) { Debug.LogError("No material called " + name); l = (0x808080, 0, 0, null, 1, null, 0); }
            var m = new Material(Resources.Load<Material>(l.bump != null ? "Materials/LitBump" : "Materials/Lit")) { name = name }; m.SetColor("_BaseColor", tint ?? Hex(l.c)); m.SetFloat("_Smoothness", l.smooth); m.SetFloat("_Metallic", l.metal);
            var tile = Vector2.one / l.size; if (l.tex != null) m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Tex/" + l.tex)); m.SetTextureScale("_BaseMap", tile);
            if (l.bump != null) { m.SetTexture("_BumpMap", Resources.Load<Texture2D>("Tex/" + l.bump + "_n")); m.SetFloat("_BumpScale", l.depth); Bumped.Add(m); }
            return m;
        }
        public static Material Leaf(string tex, Color c)
        {
            string k = "leaf:" + tex + c; if (Cache.TryGetValue(k, out var m) && m) return m;
            m = new Material(Resources.Load<Material>("Materials/Leaf")) { name = "leaf" }; m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Tex/" + tex)); m.SetColor("_BaseColor", c); return Cache[k] = m;
        }
        public static Material Fade(Color c, string tex = null)
        {
            var m = new Material(Resources.Load<Material>("Materials/Fade")); m.SetColor("_BaseColor", c); if (tex != null) m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Tex/" + tex)); return m;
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
                string key = r.gameObject == go ? "leaf" : r.name.Split('.')[0];      // a one-part model loses its part name, and only the shrub has one part
                 r.sharedMaterial = swap != null && swap.TryGetValue(key, out var m) ? m : Get(key);
                r.gameObject.layer = layer; if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return go;
        }

        /// <summary>A car seen from outside: full detail close by, a light copy further off, and a soft dark patch where it meets the road.</summary>
        public static Transform Car(string kind, Transform parent, Material paint, Material tail = null)
        {
            var root = new GameObject("Car " + kind).transform; root.SetParent(parent, false); var swap = new Dictionary<string, Material> { ["paint"] = paint }; if (tail) swap["lampr"] = tail;
            var near = Model(kind, root, swap); var far = Model(kind + "_lo", root, new Dictionary<string, Material>(swap) { ["tyre"] = Get("dark") }); foreach (var r in far.GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("rim") || r.name.StartsWith("chrome") || r.name.StartsWith("plate") || r.name.StartsWith("lampw")) Object.DestroyImmediate(r.gameObject);      // too small to see from there
            var g = root.gameObject.AddComponent<LODGroup>(); g.SetLODs(new[] { new LOD(.28f, near.GetComponentsInChildren<Renderer>()), new LOD(.006f, far.GetComponentsInChildren<Renderer>()) }); g.RecalculateBounds(); Contact(root, 0); return root;
        }
        static Mesh _flat; static Material _contact;
        public static void Contact(Transform car, int layer)
        {
            if (!_flat) { _flat = new Mesh { vertices = new[] { new Vector3(-1.25f, 0, -1.35f), new Vector3(-1.25f, 0, 4.05f), new Vector3(1.25f, 0, 4.05f), new Vector3(1.25f, 0, -1.35f) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; _flat.RecalculateBounds(); _contact = Fade(new Color(0, 0, 0, .8f), "blob"); }
            var q = new GameObject("Contact shadow") { layer = layer }; q.transform.SetParent(car, false); q.transform.localPosition = Vector3.up * .022f; q.AddComponent<MeshFilter>().sharedMesh = _flat; var r = q.AddComponent<MeshRenderer>(); r.sharedMaterial = _contact; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>Flat and extruded shapes collected per material, so a whole street is a handful of draw calls.</summary>
    public sealed class MeshBag
    {
        readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>(); readonly List<Vector2> _u = new List<Vector2>(); readonly List<int> _t = new List<int>();
        /// <summary>Texture position in metres, seen square on.</summary>
        static Vector2 Uv(Vector3 p, Vector3 n) => Mathf.Abs(n.y) > .5f ? new Vector2(p.x, p.z) : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool unit = false)
        {
            int i = _v.Count; var n = Vector3.Cross(b - a, c - a).normalized; _v.AddRange(new[] { a, b, c, d }); for (int k = 0; k < 4; k++) _n.Add(n); if (unit) _u.AddRange(new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }); else foreach (var p in new[] { a, b, c, d }) _u.Add(Uv(p, n)); _t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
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
            var c = Vector3.zero; foreach (var p in ring) c += p; c /= ring.Count; int i = _v.Count; _v.Add(c); _n.Add(Vector3.up); _u.Add(Uv(c, Vector3.up));
            foreach (var p in ring) { _v.Add(p); _n.Add(Vector3.up); _u.Add(Uv(p, Vector3.up)); }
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
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = name }; mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetUVs(0, _u); mesh.SetTriangles(_t, 0); mesh.RecalculateBounds(); if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap")) mesh.RecalculateTangents();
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
            MeshBag road = new MeshBag(), curb = new MeshBag(), walk = new MeshBag(), grass = new MeshBag(), white = new MeshBag(), yellow = new MeshBag(), pole = new MeshBag(), wood = new MeshBag(), gutter = new MeshBag(), wear = new MeshBag(), wire = new MeshBag(), tower = new MeshBag(), lamp = new MeshBag(), tar = new MeshBag();
            road.Quad(new Vector3(-800, 0, -500), new Vector3(-800, 0, 200), new Vector3(800, 0, 200), new Vector3(800, 0, -500));
            foreach (var c in map.Curbs)
            {
                var o = Ring(c, 0.03, CurbHeight); curb.Band(Ring(c, 0, 0), o); gutter.Band(Ring(c, -.38, .005f), Ring(c, 0, .008f)); var i = Ring(c, .18, CurbHeight); curb.Band(o, i);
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

            // Years of traffic leave two darker tracks in every lane, and repairs leave patches.
            foreach (var l in map.Lanes) { var tail = l.At(0) - l.At(l.Length); foreach (float side in new[] { -.78f, .78f }) { var d = tail * (-1 / tail.Length); var n = d.Left * .5; Vec2 a = l.At(0, side), b = l.At(l.Length, side); wear.Quad(Mat.W(a + n, .006f), Mat.W(b + n, .006f), Mat.W(b - n, .006f), Mat.W(a - n, .006f), true); } }

            // Streetscape. A fixed seed keeps every run identical.
            var rng = new System.Random(5); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); T Pick<T>(T[] from) => from[rng.Next(from.Length)];
            void Patch(float x, float z, float w, float d) => tar.Quad(new Vector3(x - w, .004f, z - d), new Vector3(x - w, .004f, z + d), new Vector3(x + w, .004f, z + d), new Vector3(x + w, .004f, z - d));
            Patch(1.9f, -214, 1.1f, 2.6f); Patch(-1.4f, -121, .8f, 1.5f); Patch(2.3f, -58, .7f, 3.1f); Patch(44, -4.9f, 2.4f, .8f); Patch(131, -2.2f, 3.6f, .7f); Patch(208, -5.4f, 1.5f, 1.1f);
            void Cover(float x, float z) { var ring = new List<Vector3>(); for (int k = 0; k < 20; k++) ring.Add(new Vector3(x + .34f * Mathf.Cos(k * Mathf.PI / 10), .010f, z + .34f * Mathf.Sin(k * Mathf.PI / 10))); tar.Fan(ring); }
            Cover(0.1f, -180); Cover(.2f, -84); Cover(12, -3.4f); Cover(96, -3.6f); Cover(180, 3.4f);

            Material[] brick = { Mat.Get("brick"), Mat.Get("brick2"), Mat.Make("brick", Mat.Hex(0xC9B4A6)), Mat.Make("brick2", Mat.Hex(0xF6EBD8)) }, board = { Mat.Get("siding"), Mat.Make("siding", Mat.Hex(0xB9C3C6)), Mat.Make("siding", Mat.Hex(0xD6CBB4)), Mat.Make("siding", Mat.Hex(0x9DA899)) }, roof = { Mat.Get("shingles"), Mat.Make("shingles", Mat.Hex(0xA79C95)), Mat.Make("shingles", Mat.Hex(0x9AA0A8)) };
            Material[] doors = { Mat.Get("door"), Mat.Make("door", Mat.Hex(0x24384A)), Mat.Make("door", Mat.Hex(0x2E3F33)), Mat.Make("door", Mat.Hex(0xE2E0D8)) }; Color[] greens = { Mat.Hex(0xBAC2A4), Mat.Hex(0xA6B392), Mat.Hex(0xC6C29C) };
            Material[] paints = { Mat.Make("paint", Mat.Hex(0x7A1F1C)), Mat.Make("paint", Mat.Hex(0xC4C7C9)), Mat.Make("paint", Mat.Hex(0x1C2126)), Mat.Make("paint", Mat.Hex(0xE6E6E1)), Mat.Make("paint", Mat.Hex(0x59636B)) }; string[] kinds = { "sedan", "suv", "hatch" };
            void Put(GameObject g, Vector3 at, float yaw, float scale = 1) { g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0) * g.transform.rotation); g.transform.localScale *= scale; }
            GameObject Detail(GameObject g) { foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.gameObject.layer = Mat.DetailLayer; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } return g; }
            void Tree(float x, float z, bool spruce = false)
            {
                string kind = spruce ? "tree3" : rng.NextDouble() < .6 ? "tree1" : "tree2"; var t = Mat.Model(kind, root, new Dictionary<string, Material> { ["leaf"] = Mat.Leaf(spruce ? "leaves2" : "leaves", spruce ? Mat.Hex(0x93A392) : Pick(greens)) }); Put(t, new Vector3(x, CurbHeight, z), R(0, 360), R(.95f, 1.4f)); map.Obstacles.Add(new Box(new Vec2(x, z), 0, .5, .5));
            }
            void Shrub(Vector3 at) => Put(Detail(Mat.Model("shrub", root, new Dictionary<string, Material> { ["leaf"] = Mat.Leaf("leaves2", Mat.Hex(0xA9B59B)) })), at, R(0, 360), R(.8f, 1.35f));
            // A house with its driveway, path and planting. front is how far the front wall is from the curb.
            void House(float x, float z, float yaw, float front)
            {
                int kind = 1 + rng.Next(3); var q = Quaternion.Euler(0, yaw, 0); var c = new Vector3(x, CurbHeight, z); Vector3 P(float lx, float lz, float y = 0) => c + q * new Vector3(lx, 0, lz) + Vector3.up * y;
                var h = Mat.Model("house" + kind, root, new Dictionary<string, Material> { ["brick"] = Pick(brick), ["siding"] = Pick(board), ["shingles"] = Pick(roof), ["door"] = Pick(doors) }); Put(h, c, yaw);
                foreach (var r in h.GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("white") || r.name.StartsWith("stone") || r.name.StartsWith("chrome") || r.name.StartsWith("lamp")) { r.gameObject.layer = Mat.DetailLayer; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                // The same shapes, for the crash check.
                void Solid(float lx, float lz, float w, float d) { var at = P(lx, lz); map.Obstacles.Add(new Box(new Vec2(at.x, at.z), (90 - yaw) * Mathf.Deg2Rad, d, w)); }
                if (kind == 1) { Solid(0, 0, 8.6f, 9); Solid(5.9f, .8f, 3.4f, 6.5f); } else if (kind == 2) Solid(0, 0, 12, 8.4f); else Solid(0, -.3f, 9.4f, 9.2f);
                float wall = kind == 1 ? -4.5f : kind == 2 ? -4.2f : -4.3f, gx = kind == 1 ? 5.9f : kind == 2 ? 7.7f : 3.1f, gz = kind == 1 ? -2.45f : kind == 2 ? 1 : -4.3f, door = kind == 1 ? -.3f : kind == 2 ? -.5f : .6f, street = wall - front;
                void Slab(float x0, float x1, float z0, float z1, float y) => walk.Quad(P(x0, z0, y), P(x0, z1, y), P(x1, z1, y), P(x1, z0, y));
                Slab(gx - 1.45f, gx + 1.45f, street + .2f, gz, .018f); Slab(door - .55f, gx - 1.4f, wall - 2.6f, wall - 1.5f, .016f);
                if (rng.NextDouble() < .55) { var car = Mat.Car(Pick(kinds), root, Pick(paints)); car.SetPositionAndRotation(P(gx, gz - 4.6f, .02f), q); Solid(gx, gz - 3.25f, 1.8f, 4.6f); }
                foreach (float sx in new[] { -3.6f, -2.6f, -1.7f }) Shrub(P(sx, wall - .75f - (kind == 3 ? 1.1f : 0)));
            }
            for (int k = 0; k < 14; k++)
            {
                float z = -40 - k * 19.5f; House(17.6f, z, 90, 9.6f); House(-17.6f, z - 5, -90, 9.6f);
                Tree(8.8f + R(0, 1), z + 7 + R(-1, 1)); if (k % 2 == 0) Tree(-9 - R(0, 1), z + 3 + R(-1, 1)); Tree(30 + R(0, 6), z + R(-6, 6), k % 3 == 0); Tree(-30 - R(0, 6), z + R(-6, 6), k % 3 == 1);
            }
            for (int k = 0; k < 30; k++)
            {
                float x = -268 + k * 22; House(x, 23.5f, 0, 12); Tree(x + 10.5f, 13 + R(0, 1)); Tree(x + R(-6, 6), 40 + R(0, 6), k % 3 == 0);
                if (Mathf.Abs(x) > 34) { House(x + 5, -23.5f, 180, 12); Tree(x - 5.6f, -13 - R(0, 1)); }
            }
            // Wooden poles along the north side carry sagging wires, and every second one a street lamp.
            for (int k = 0; k < 20; k++)
            {
                float x = -270 + k * 34, z = 8.7f; Post(wood, new Vec2(x, z), 9.5f, .26f); map.Obstacles.Add(new Box(new Vec2(x, z), 0, .3, .3)); wood.Box(new Vector3(x, 8.7f, z), new Vector3(.12f, .14f, 2.2f)); tar.Box(new Vector3(x + .32f, 7.6f, z), new Vector3(k % 3 == 1 ? .46f : .01f, k % 3 == 1 ? .9f : .01f, k % 3 == 1 ? .46f : .01f));
                if (k % 2 == 0) { pole.Box(new Vector3(x, 7.35f, z - 1.2f), new Vector3(.07f, .07f, 2.4f)); pole.Box(new Vector3(x, 7.34f, z - 2.6f), new Vector3(.26f, .12f, .62f)); lamp.Box(new Vector3(x, 7.27f, z - 2.62f), new Vector3(.2f, .03f, .46f)); }
                foreach (var (wz, wy, sag) in new[] { (-.95f, 8.82f, .55f), (0f, 8.82f, .6f), (.95f, 8.82f, .5f), (.15f, 6.6f, .8f) })
                    for (int i = 0; i < 10; i++) { Vector3 W(float t) => new Vector3(x + 34 * t, wy - sag * 4 * t * (1 - t), z + wz); Vector3 a = W(i / 10f), b = W((i + 1) / 10f), w = Vector3.up * .014f, d = Vector3.forward * .014f; wire.Quad(a - w, a + w, b + w, b - w); wire.Quad(b - w, b + w, a + w, a - w); wire.Quad(b - d, b + d, a + d, a - d); }
            }
            foreach (var (x, z, w, d, h) in new[] { (-60f, 250f, 26f, 18f, 52f), (10f, 285f, 24f, 22f, 72f), (92f, 262f, 30f, 18f, 44f), (190f, 300f, 24f, 24f, 64f), (330f, 240f, 32f, 18f, 46f), (430f, 300f, 24f, 20f, 78f), (-190f, 290f, 28f, 18f, 58f) }) tower.Box(new Vector3(x, h / 2, z), new Vector3(w, h, d));

            road.Build("Road", Mat.Get("asphalt"), root); gutter.Build("Gutter", Mat.Get("concrete"), root); tar.Build("Patches", Mat.Make("asphalt", Mat.Hex(0x6C6E71)), root); curb.Build("Curb", Mat.Get("curb"), root); walk.Build("Sidewalk", Mat.Get("concrete"), root); grass.Build("Grass", Mat.Get("grass"), root); wear.Build("Tyre tracks", Mat.Fade(new Color(0, 0, 0, .22f), "blob"), root);
            white.Build("White paint", Mat.Get("paintwhite"), root); yellow.Build("Yellow paint", Mat.Get("paintyellow"), root); pole.Build("Sign posts", Mat.Get("pole"), root); wood.Build("Utility poles", Mat.Get("wood"), root); wire.Build("Wires", Mat.Get("wire"), root); tower.Build("Towers", Mat.Get("tower"), root); lamp.Build("Lamps", Mat.Get("lamp"), root);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) if (r.sharedMaterial.renderQueue > 2900 || r.name == "Road" || r.name == "Wires" || r.name == "Grass" || r.name == "Gutter") r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (Transform c in root) if (c.GetComponent<MeshFilter>() && !c.name.StartsWith("Sign") && !c.name.StartsWith("shrub")) c.gameObject.layer = Mat.FarLayer;
            Merge(root); return root;
        }

        /// <summary>Joins houses, trees and posts into one mesh per material for every 70 metre square. Hundreds of small draws become a few, which is what a phone needs.</summary>
        static void Merge(Transform root)
        {
            var groups = new Dictionary<(Material, int, int, bool, int), List<MeshFilter>>(); int before = 0;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>())
            {
                before++; if (f.GetComponentInParent<LODGroup>() || f.transform.parent == root && !f.name.StartsWith("shrub")) continue; var r = f.GetComponent<MeshRenderer>(); var c = r.bounds.center; var k = (r.sharedMaterial, Mathf.FloorToInt(c.x / 70), Mathf.FloorToInt(c.z / 70), r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off, f.gameObject.layer); if (!groups.TryGetValue(k, out var l)) groups[k] = l = new List<MeshFilter>(); l.Add(f);
            }
            foreach (var g in groups)
            {
                var parts = new CombineInstance[g.Value.Count]; for (int i = 0; i < parts.Length; i++) parts[i] = new CombineInstance { mesh = g.Value[i].sharedMesh, transform = g.Value[i].transform.localToWorldMatrix };
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = g.Key.Item1.name }; m.CombineMeshes(parts, true, true); m.UploadMeshData(true); var go = new GameObject("Block " + m.name) { layer = g.Key.Item5 }; go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = g.Key.Item1; r.shadowCastingMode = g.Key.Item4 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (var f in g.Value) Object.DestroyImmediate(f.gameObject);
            }
            Debug.Log($"G2 street: {before} parts joined into {root.GetComponentsInChildren<MeshFilter>().Length}");
        }

        /// <summary>A ring of distant trees that stays around the driver, so the street never ends in empty sky.</summary>
        public static Transform Horizon(Transform parent)
        {
            const int n = 48; const float r = 520, h = 34; var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); for (int i = 0; i <= n; i++) { float a = i * 2 * Mathf.PI / n; foreach (float y in new[] { -3f, h }) { v.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); u.Add(new Vector2(i * 12f / n, y > 0 ? 1 : 0)); } if (i < n) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 3, k, k + 3, k + 2 }); } }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); var g = new GameObject("Horizon") { layer = Mat.FarLayer }; g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = m; var e = g.AddComponent<MeshRenderer>(); e.sharedMaterial = Mat.Fade(new Color(.9f, .95f, 1), "treeline"); e.sharedMaterial.renderQueue = 2950; e.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform;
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
