using System.Collections;
using G2.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace G2.Game
{
    /// <summary>Starts the game and moves between Home, Drive and Debrief.</summary>
    public sealed class App : MonoBehaviour
    {
        public RoadMap Map { get; private set; }
        public RuleSet Rules { get; private set; }
        public CarView Car { get; private set; }
        public ActorViews Actors { get; private set; }
        public Sound Sound { get; private set; }
        public float Scale { get; private set; }
        RectTransform _safe; GameObject _screen; Canvas _canvas; Vector2Int _size; Rect _area; Vector3 _homeAt; int _attempt; float _dpi;
        public DriveScreen Current { get; private set; }

        void Awake()
        {
            Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; QualitySettings.vSyncCount = 0; Platform.Prepare(); _dpi = Screen.dpi; foreach (var a in System.Environment.GetCommandLineArgs()) { if (a.StartsWith("-g2dpi=")) _dpi = float.Parse(a.Substring(7)); if (a.StartsWith("-g2shots=") || a == "-g2touch") Application.runInBackground = true; }
            Map = RoadMap.Parse(Resources.Load<TextAsset>("Data/maps/block").text); Rules = new RuleSet(Resources.Load<TextAsset>("Data/rules").text);
            Sun(); World.Build(Map); Car = CarView.Create(transform); Car.ReducedMotion = Settings.ReducedMotion; Actors = new ActorViews(transform); Sound = Sound.Create(transform);
            var c = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); c.transform.SetParent(transform); _canvas = c.GetComponent<Canvas>(); _canvas.renderMode = RenderMode.ScreenSpaceOverlay; _safe = Ui.Node("Safe area", c.transform); Fit();
            var e = new GameObject("Events", typeof(EventSystem), typeof(InputSystemUIInputModule)); e.transform.SetParent(transform); Car.Head.gameObject.AddComponent<AudioListener>();
            Home(); foreach (var a in System.Environment.GetCommandLineArgs()) { if (a.StartsWith("-g2shots=")) StartCoroutine(new Shots(this, a.Substring(9)).Run()); if (a == "-g2touch") StartCoroutine(new TouchTest(this).Run()); }
        }

        static void Sun()
        {
            var l = new GameObject("Sun").AddComponent<Light>(); l.type = LightType.Directional; l.color = new Color(1, .955f, .88f); l.intensity = 1.5f; l.shadows = LightShadows.Soft; l.shadowStrength = .72f; l.transform.rotation = Quaternion.Euler(47, 148, 0);
            RenderSettings.skybox = Resources.Load<Material>("Materials/Sky"); RenderSettings.sun = l; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.62f, .70f, .80f); RenderSettings.ambientEquatorColor = new Color(.55f, .57f, .58f); RenderSettings.ambientGroundColor = new Color(.30f, .30f, .27f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(.74f, .80f, .86f); RenderSettings.fogStartDistance = 110; RenderSettings.fogEndDistance = 420;
        }

        void Fit()
        {
            _size = new Vector2Int(Screen.width, Screen.height); _area = Screen.safeArea; Scale = Ui.Scale(_dpi); _canvas.GetComponent<CanvasScaler>().scaleFactor = Scale;
            _safe.anchorMin = new Vector2(_area.xMin / Screen.width, _area.yMin / Screen.height); _safe.anchorMax = new Vector2(_area.xMax / Screen.width, _area.yMax / Screen.height); _safe.offsetMin = _safe.offsetMax = Vector2.zero;
        }
        void Update() { if (_size.x != Screen.width || _size.y != Screen.height || _area != Screen.safeArea) Fit(); if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back(); }
        void Back() { if (Current) Current.Pause(true); else if (_screen && _screen.name != "Home") Home(); }
        void Clear() { if (_screen) Destroy(_screen); Current = null; Platform.Hush(); }

        public void Home()
        {
            Clear(); var f = new ReplayFrame { X = Map.Lane("maple_nb").At(Map.StartS).X, Y = Map.Lane("maple_nb").At(Map.StartS).Y, Heading = System.Math.PI / 2, Actors = new (double, double, double)[0] }; Car.Show(f, 0, true); Car.RefreshMirrors(Look.Ahead); Actors.Show(f.Actors); Sound.Quiet(); _screen = HomeScreen.Create(this, _safe).gameObject;
        }
        public void Drive(Mode m) => Drive(m, _attempt++, Flaw.None, false);
        public DriveScreen Drive(Mode m, int attempt, Flaw flaw, bool auto)
        {
            Clear(); Current = DriveScreen.Create(this, _safe, m, attempt, flaw, auto); _screen = Current.gameObject; Current.Quit = Home; Current.Finished = s => { if (m == Mode.Demo) Home(); else Review(s); }; return Current;
        }
        public void Review(DriveSession s) { Clear(); _screen = Debrief.Create(this, _safe, s).gameObject; }
    }

    public static class HomeScreen
    {
        public static RectTransform Create(App app, RectTransform canvas)
        {
            var r = Ui.Node("Home", canvas).Fill(); var bg = Ui.Box("Background", r, Ui.Asphalt900, null); bg.rectTransform.Fill(-200, -200, -200, -200); if (!Settings.SeenNotice) { Notice(app, r); return r; }
            var p = Ui.Node("Page", r).Fill(24, 16, 24, 16); Ui.Label(p, "G2 Ready", 28, Ui.Overcast100, true).rectTransform.At(0, 1, 0, 0, 300, 36); Ui.Label(p, Str.Get("home.slice"), 16, Ui.Overcast300, false, TextAnchor.MiddleRight).rectTransform.At(1, 1, 0, 0, 420, 36);
            var main = Ui.Button(p, "", () => app.Drive(Mode.Guided), true); var m = (RectTransform)main.transform; m.anchorMin = new Vector2(0, 1); m.anchorMax = Vector2.one; m.pivot = new Vector2(.5f, 1); m.offsetMin = new Vector2(0, -144); m.offsetMax = new Vector2(0, -48);
            Ui.Label(m, Str.Get("home.continue"), 26, Ui.Asphalt900, true).rectTransform.Fill(20, 40, 20, 8); Ui.Label(m, Str.Get("home.continue.sub"), 17, Ui.Asphalt900).rectTransform.Fill(20, 10, 20, 52);
            RectTransform Half(string t, System.Action a, float x0, float x1, float y, float h) { var b = (RectTransform)Ui.Button(p, t, a).transform; b.anchorMin = new Vector2(x0, 1); b.anchorMax = new Vector2(x1, 1); b.pivot = new Vector2(.5f, 1); b.offsetMin = new Vector2(x0 > 0 ? 6 : 0, y - h); b.offsetMax = new Vector2(x1 < 1 ? -6 : 0, y); return b; }
            Half(Str.Get("home.demo"), () => app.Drive(Mode.Demo), 0, .5f, -156, 60); Half(Str.Get("home.alone"), () => app.Drive(Mode.Alone), .5f, 1, -156, 60);
            void Toggle(string key, bool v, System.Action flip, float x0, float x1) => Half(Str.Get(key + (v ? ".on" : ".off")), () => { flip(); app.Home(); }, x0, x1, -228, 54);
            Toggle("set.layout", Settings.LayoutB, () => Settings.LayoutB = !Settings.LayoutB, 0, .5f); Toggle("set.voice", Settings.Voice, () => Settings.Voice = !Settings.Voice, .5f, .75f); Toggle("set.text", Settings.TextScale > 1.1f, () => Settings.TextScale = Settings.TextScale > 1.1f ? 1 : 1.3f, .75f, 1);
            Ui.Label(p, Str.Get("notice.short"), 13, Ui.Overcast300, false, TextAnchor.LowerLeft).rectTransform.At(0, 0, 0, 0, 760, 20); return r;
        }
        static void Notice(App app, RectTransform r)
        {
            Ui.Label(r, "G2 Ready", 28, Ui.Overcast100, true, TextAnchor.MiddleCenter).rectTransform.At(.5f, .5f, 0, 110, 500, 40); Ui.Label(r, Str.Get("notice"), 18, Ui.Overcast100, false, TextAnchor.MiddleCenter).rectTransform.At(.5f, .5f, 0, 25, 560, 110);
            ((RectTransform)Ui.Button(r, Str.Get("notice.start"), () => { Settings.SeenNotice = true; app.Drive(Mode.Guided); }, true, 20).transform).At(.5f, .5f, 0, -84, 280, 64);
        }
    }

    /// <summary>Drives the real game with a scripted driver and saves pictures, so the screens can be inspected without a phone.</summary>
    public sealed class Shots
    {
        readonly App _a; readonly string _dir; public Shots(App a, string dir) { _a = a; _dir = dir; }
        IEnumerator Snap(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(_dir, n + ".png"), t.EncodeToPNG()); Object.Destroy(t); }
        public IEnumerator Run()
        {
            System.IO.Directory.CreateDirectory(_dir); Time.captureDeltaTime = .1f; PlayerPrefs.DeleteAll(); _a.Home(); yield return new WaitForSeconds(.5f); yield return Snap("01_notice"); bool quick = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-g2b") >= 0; Settings.LayoutB = quick; Settings.TextScale = quick ? 1.3f : 1; Settings.SeenNotice = true; _a.Home(); yield return new WaitForSeconds(.3f); yield return Snap("02_home");
            var d = _a.Drive(Mode.Guided, 1, Flaw.SkipsShoulderOnLaneChange, true); DriveSession s = d.Session; bool done = false; d.Finished = x => done = true; int n = 3; var seen = new System.Collections.Generic.HashSet<string>(); yield return new WaitForSeconds(1); yield return Snap("03_start");
            while (!done && !(quick && s.T > 12))
            {
                string k = s.Eval.NextTask + "_" + s.Looks.Current; if (s.T > 4 && s.Looks.Settled(s.T) && (s.Looks.Current == Look.Ahead || s.T - s.Looks.All[s.Looks.All.Count - 1].Start > .42) && seen.Add(k)) yield return Snap((++n).ToString("00") + "_drive_" + k);
                yield return null;
            }
            if (quick) { Application.Quit(); yield break; } _a.Review(s); yield return new WaitForSeconds(6.5f); yield return Snap("50_debrief"); Debug.Log("G2 faults: " + string.Join(" ", System.Linq.Enumerable.Select(s.Score().Faults, f => f.ToString()))); Application.Quit();
        }
    }
}
