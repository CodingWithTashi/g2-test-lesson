using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace G2.Game
{
    /// <summary>Colour and type tokens from docs/UX.md, and small helpers to lay out screens in dp.</summary>
    public static class Ui
    {
        public static readonly Color Asphalt900 = Mat.Hex(0x1E2225), Asphalt700 = Mat.Hex(0x33393D), Asphalt500 = Mat.Hex(0x5C656B), Overcast100 = Mat.Hex(0xEEF1F2), Overcast300 = Mat.Hex(0xC3CACE), Yellow = Mat.Hex(0xF2B705), Green = Mat.Hex(0x0B6B3A), Red = Mat.Hex(0xC8281E);
        static Font _regular, _bold; static readonly Dictionary<string, Sprite> Shapes = new Dictionary<string, Sprite>();
        public static Font Regular => _regular ? _regular : _regular = Resources.Load<Font>("Fonts/Atkinson-Regular");
        public static Font Bold => _bold ? _bold : _bold = Resources.Load<Font>("Fonts/Atkinson-Bold");
        public static Color Fade(Color c, float a) { c.a = a; return c; }

        /// <summary>Pixels per dp. Never lets a phone fall under 340 dp of height, so the controls always fit.</summary>
        public static float Scale(float dpi) => Mathf.Min((dpi > 0 ? dpi : 160) / 160f, Screen.height / 340f);

        /// <summary>White shapes with a soft edge, drawn from distance fields: circle, ring, round, octagon, triangle, arrow, tick, cross.</summary>
        public static Sprite Shape(string kind)
        {
            if (Shapes.TryGetValue(kind, out var s) && s) return s;
            const int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { var p = new Vector2(x + .5f - n / 2f, y + .5f - n / 2f); px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(.5f - Distance(kind, p)))); }
            t.SetPixels32(px); t.Apply(false, true);
            return Shapes[kind] = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, kind == "round" ? Vector4.one * 40 : Vector4.zero);
        }
        static float Distance(string k, Vector2 p)
        {
            float Seg(Vector2 a, Vector2 b, float w) { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).magnitude - w; }
            float Poly(int n, float r, float rot) { float m = -999; for (int i = 0; i < n; i++) { float a = rot + i * 2 * Mathf.PI / n; m = Mathf.Max(m, p.x * Mathf.Cos(a) + p.y * Mathf.Sin(a) - r); } return m; }
            switch (k)
            {
                case "circle": return p.magnitude - 62;
                case "ring": return Mathf.Abs(p.magnitude - 58) - 4;
                case "round": { var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - Vector2.one * 30; return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - 32; }
                case "octagon": return Poly(8, 58, 0);
                case "triangle": return Poly(3, 34, -Mathf.PI / 2 + Mathf.PI / 3 * 0);
                case "arrow": return Mathf.Min(Mathf.Max(Mathf.Abs(p.y) - 17, Mathf.Max(-p.x - 4, p.x - 56)), Mathf.Max(p.x, (Mathf.Abs(p.y) - (p.x + 58) * .85f) * .76f));
                case "tick": return Mathf.Min(Seg(new Vector2(-40, 0), new Vector2(-12, -30), 9), Seg(new Vector2(-12, -30), new Vector2(42, 34), 9));
                case "cross": return Mathf.Min(Seg(new Vector2(-34, -34), new Vector2(34, 34), 9), Seg(new Vector2(-34, 34), new Vector2(34, -34), 9));
                default: return -1;
            }
        }

        /// <summary>A control picture drawn by art/icons.py.</summary>
        public static Image Icon(Transform parent, string name, Color c, bool mirrored = false)
        {
            if (!Shapes.TryGetValue("icon:" + name, out var s) || !s) { var t = Resources.Load<Texture2D>("Icons/" + name); Shapes["icon:" + name] = s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect); }
            var i = Node("Icon " + name, parent).gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; i.preserveAspect = true; if (mirrored) i.rectTransform.localScale = new Vector3(-1, 1, 1); return i;
        }
        public static RectTransform Node(string name, Transform parent)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); return r;
        }
        /// <summary>Places a box by one corner or edge. Anchor and pivot are the same point: (0,0) is bottom left.</summary>
        public static RectTransform At(this RectTransform r, float ax, float ay, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r;
        }
        public static RectTransform Fill(this RectTransform r, float l = 0, float b = 0, float rt = 0, float t = 0) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t); return r; }

        public static Image Box(string name, Transform parent, Color c, string shape = "round")
        {
            var i = Node(name, parent).gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false;
            if (shape != null) { i.sprite = Shape(shape); if (shape == "round") { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 5f; } }
            return i;
        }
        public static Text Label(Transform parent, string s, float size, Color c, bool bold = false, TextAnchor a = TextAnchor.MiddleLeft)
        {
            var t = Node("Text", parent).gameObject.AddComponent<Text>(); t.font = bold ? Bold : Regular; t.text = s; t.fontSize = Mathf.RoundToInt(size * Settings.TextScale); t.color = c; t.alignment = a; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = 1.05f; return t;
        }
        public static Button Button(Transform parent, string s, Action click, bool main = false, float size = 18)
        {
            var i = Box("Button " + s, parent, main ? Yellow : Asphalt700); i.raycastTarget = true; var b = i.gameObject.AddComponent<Button>(); var c = b.colors; c.pressedColor = new Color(.8f, .8f, .8f); c.fadeDuration = .05f; b.colors = c; b.onClick.AddListener(() => click());
            Label(i.transform, s, size, main ? Asphalt900 : Overcast100, true, TextAnchor.MiddleCenter).rectTransform.Fill(8, 2, 8, 2); return b;
        }
    }

    public static class Settings
    {
        static float F(string k, float d) => PlayerPrefs.GetFloat(k, d); static void F(string k, float v, int _) { PlayerPrefs.SetFloat(k, v); PlayerPrefs.Save(); }
        public static float TextScale { get => F("text", 1); set => F("text", value, 0); }
        /// <summary>A keeps looks on both sides. B puts every look on the right, so the left thumb never leaves the wheel.</summary>
        public static bool LayoutB { get => F("layoutB", 0) > .5f; set => F("layoutB", value ? 1 : 0, 0); }
        public static float Sensitivity { get => F("sens", 1); set => F("sens", value, 0); }
        public static bool Voice { get => F("voice", 1) > .5f; set => F("voice", value ? 1 : 0, 0); }
        public static bool ReducedMotion { get => F("motion", 0) > .5f; set => F("motion", value ? 1 : 0, 0); }
        /// <summary>Manual steering with the thumb wheel. Off is easy driving, where the car steers itself.</summary>
        public static bool Manual { get => F("manual", 0) > .5f; set => F("manual", value ? 1 : 0, 0); }
        /// <summary>0 driver's seat, 1 behind the car, 2 from above.</summary>
        public static int View { get => Mathf.Clamp((int)F("view", 0), 0, 2); set => F("view", value, 0); }
        public static bool ShowFps { get => F("fps", 0) > .5f; set => F("fps", value ? 1 : 0, 0); }
        /// <summary>How much picture detail this phone had to give up to stay smooth. 0 is none.</summary>
        public static int Quality { get => Mathf.Clamp((int)F("quality", 0), 0, 5); set => F("quality", value, 0); }
        public static bool SeenNotice { get => F("notice", 0) > .5f; set => F("notice", value ? 1 : 0, 0); }
    }

    /// <summary>Every sentence the player reads, from Text/en.json.</summary>
    public static class Str
    {
        static Newtonsoft.Json.Linq.JObject _t;
        public static bool Has(string key) { Get("side.left"); return _t[key] != null; }
        public static string Get(string key)
        {
            _t ??= Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("Text/en").text); var v = _t[key]; if (v == null) { Debug.LogError("Missing text: " + key); return key; } return (string)v;
        }
        public static string Fault(Core.Fault f) => Get("fault." + f.Code).Replace("{speed}", Math.Round(f.SpeedKmh).ToString()).Replace("{limit}", Math.Round(f.LimitKmh).ToString()).Replace("{side}", Get(f.Side == Core.Signal.Right ? "side.right" : "side.left"));
    }
}
