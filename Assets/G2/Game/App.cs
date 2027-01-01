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
        public Smooth Smooth { get; private set; }
        Transform _horizon;
        public float Scale { get; private set; }
        RectTransform _safe; GameObject _screen; Canvas _canvas; Vector2Int _size; Rect _area; Vector3 _homeAt; int _attempt; float _dpi;
        public DriveScreen Current { get; private set; }

        void Awake()
        {
            Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; QualitySettings.vSyncCount = 0; Platform.Prepare(); _dpi = Screen.dpi; foreach (var a in System.Environment.GetCommandLineArgs()) { if (a.StartsWith("-g2dpi=")) _dpi = float.Parse(a.Substring(7)); if (a.StartsWith("-g2shots=") || a.StartsWith("-g2views=") || a == "-g2touch") Application.runInBackground = true; }
            Map = RoadMap.Parse(Resources.Load<TextAsset>("Data/maps/block").text); Rules = new RuleSet(Resources.Load<TextAsset>("Data/rules").text);
            Daylight.Create(transform); World.Build(Map); _horizon = World.Horizon(transform); Daylight.Reflect(transform, new Vector3(2, 2.2f, -236)); Smooth = Smooth.Create(this); Car = CarView.Create(transform); Physics.simulationMode = SimulationMode.Script; Car.ReducedMotion = Settings.ReducedMotion; Sound = Sound.Create(transform); Actors = new ActorViews(transform);
            var c = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); c.transform.SetParent(transform); _canvas = c.GetComponent<Canvas>(); _canvas.renderMode = RenderMode.ScreenSpaceOverlay; _safe = Ui.Node("Safe area", c.transform); Fit(); Smooth.Show(_canvas);
            var e = new GameObject("Events", typeof(EventSystem), typeof(InputSystemUIInputModule)); e.transform.SetParent(transform); Car.Head.gameObject.AddComponent<AudioListener>();
            Home(); foreach (var a in System.Environment.GetCommandLineArgs()) { if (a.StartsWith("-g2shots=")) StartCoroutine(new Shots(this, a.Substring(9)).Run()); if (a.StartsWith("-g2views=")) StartCoroutine(new Shots(this, a.Substring(9)).Views()); if (a == "-g2touch") StartCoroutine(new TouchTest(this).Run()); }
        }

        void Fit()
        {
            _size = new Vector2Int(Screen.width, Screen.height); _area = Screen.safeArea; Scale = Ui.Scale(_dpi); _canvas.GetComponent<CanvasScaler>().scaleFactor = Scale;
            _safe.anchorMin = new Vector2(_area.xMin / Screen.width, _area.yMin / Screen.height); _safe.anchorMax = new Vector2(_area.xMax / Screen.width, _area.yMax / Screen.height); _safe.offsetMin = _safe.offsetMax = Vector2.zero;
        }
        void Update() { var c = Car.transform.position; _horizon.position = new Vector3(c.x, 0, c.z); if (_size.x != Screen.width || _size.y != Screen.height || _area != Screen.safeArea) Fit(); if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back(); }
        void Back() { if (Current) Current.Pause(true); else if (_screen && _screen.name != "Home") Home(); }
        void Clear() { if (_screen) Destroy(_screen); Current = null; Platform.Hush(); Car.Use(Cam.Driver); Smooth.High = false; Smooth.Watching = Actors.Audible = false; }
        public void View(int v) { Car.Use((Cam)v); Smooth.High = v == 2; }
        public void ShowFps(bool on) { Settings.ShowFps = on; Smooth.Show(_canvas); }

        public void Home()
        {
            Clear(); var spot = Map.Lane("maple_nb").At(Map.StartS + 150); var f = new ReplayFrame { X = spot.X, Y = spot.Y, Heading = System.Math.PI / 2, Actors = new (double, double, double)[0] }; Car.Show(f, 0, true); Car.RefreshMirrors(Look.Ahead); Actors.Show(f.Actors); Sound.Quiet(); Car.Use(Cam.Driver, true); _screen = HomeScreen.Create(this, _safe).gameObject;
        }
        public void Drive(Mode m) => Drive(m, _attempt++, Flaw.None, false);
        public DriveScreen Drive(Mode m, int attempt, Flaw flaw, bool auto)
        {
            Clear(); Smooth.Watching = Actors.Audible = true; View(Settings.View); Current = DriveScreen.Create(this, _safe, m, attempt, flaw, auto); _screen = Current.gameObject; Current.Quit = Home; Current.Finished = s => { if (m == Mode.Demo) Home(); else Review(s); }; return Current;
        }
        public void Review(DriveSession s) { Clear(); _screen = Debrief.Create(this, _safe, s).gameObject; }
    }

    public static class HomeScreen
    {
        public static RectTransform Create(App app, RectTransform canvas)
        {
            var r = Ui.Node("Home", canvas).Fill(); if (!Settings.SeenNotice) { Ui.Box("Background", r, Ui.Fade(Ui.Asphalt900, .86f), null).rectTransform.Fill(-200, -200, -200, -200); Notice(app, r); return r; }
            // Everything to press sits in a panel on the left. The car and the street stay visible on the right.
            var bg = Ui.Box("Panel", r, Ui.Fade(Ui.Asphalt900, .90f), null).rectTransform; bg.anchorMin = Vector2.zero; bg.anchorMax = new Vector2(.5f, 1); bg.offsetMin = new Vector2(-200, -200); bg.offsetMax = new Vector2(0, 200);
            var p = Ui.Node("Page", r); p.anchorMin = Vector2.zero; p.anchorMax = new Vector2(.5f, 1); p.offsetMin = new Vector2(16, 10); p.offsetMax = new Vector2(-16, -12); Ui.Label(p, "G2 Ready", 30, Ui.Overcast100, true).rectTransform.At(0, 1, 0, 0, 200, 36); var v = Ui.Label(p, Str.Get("home.slice"), 13, Ui.Overcast300, false, TextAnchor.MiddleRight); v.fontSize = 13; v.rectTransform.At(1, 1, 0, -4, 190, 32);
            RectTransform Cell(string t, System.Action a, float x0, float x1, float y, float h, bool lead = false, float size = 16) { var b = (RectTransform)Ui.Button(p, t, a, lead, size).transform; b.anchorMin = new Vector2(x0, 1); b.anchorMax = new Vector2(x1, 1); b.pivot = new Vector2(.5f, 1); b.offsetMin = new Vector2(x0 > 0 ? 3 : 0, y - h); b.offsetMax = new Vector2(x1 < 1 ? -3 : 0, y); return b; }
            var m = Cell("", () => app.Drive(Mode.Guided), 0, 1, -44, 84, true); Ui.Label(m, Str.Get("home.continue"), 24, Ui.Asphalt900, true, TextAnchor.LowerLeft).rectTransform.Fill(18, 42, 18, 6); Ui.Label(m, Str.Get("home.continue.sub"), 15, Ui.Asphalt900, false, TextAnchor.UpperLeft).rectTransform.Fill(18, 4, 18, 44);
            Cell(Str.Get("home.demo"), () => app.Drive(Mode.Demo), 0, .5f, -136, 54); Cell(Str.Get("home.alone"), () => app.Drive(Mode.Alone), .5f, 1, -136, 54);
            // Six settings, each a name with its value underneath. A press moves to the next value.
            void Choice(string key, string value, System.Action next, int col, int row)
            {
                var b = Cell("", () => { next(); app.Home(); }, col / 3f, (col + 1) / 3f, -198 - row * 52, 48); var name = Ui.Label(b, Str.Get(key), 11, Ui.Overcast300, false, TextAnchor.UpperCenter); name.fontSize = 11; name.rectTransform.Fill(2, 0, 2, 6);
                var v = Ui.Label(b, Str.Get(key + "." + value), 14, Ui.Overcast100, true, TextAnchor.LowerCenter); v.rectTransform.Fill(3, 7, 3, 0); v.resizeTextForBestFit = true; v.resizeTextMinSize = 9; v.resizeTextMaxSize = v.fontSize; v.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            Choice("set.steer", Settings.Manual ? "manual" : "auto", () => Settings.Manual = !Settings.Manual, 0, 0); Choice("set.view", Settings.View.ToString(), () => Settings.View = (Settings.View + 1) % 3, 1, 0); Choice("set.layout", Settings.LayoutB ? "on" : "off", () => Settings.LayoutB = !Settings.LayoutB, 2, 0);
            Choice("set.voice", Settings.Voice ? "on" : "off", () => Settings.Voice = !Settings.Voice, 0, 1); Choice("set.text", Settings.TextScale > 1.1f ? "on" : "off", () => Settings.TextScale = Settings.TextScale > 1.1f ? 1 : 1.3f, 1, 1); Choice("set.fps", Settings.ShowFps ? "on" : "off", () => app.ShowFps(!Settings.ShowFps), 2, 1);
            var n = Ui.Label(p, Str.Get("notice.short"), 11, Ui.Overcast300, false, TextAnchor.LowerLeft); n.fontSize = 11; n.rectTransform.anchorMin = Vector2.zero; n.rectTransform.anchorMax = new Vector2(1, 0); n.rectTransform.pivot = Vector2.zero; n.rectTransform.offsetMin = Vector2.zero; n.rectTransform.offsetMax = new Vector2(0, 16); return r;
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
            if (quick) { Application.Quit(); yield break; } _a.Review(s); yield return new WaitForSeconds(6.5f); yield return Snap("50_debrief");
            Debug.Log("G2 faults: " + string.Join(" ", System.Linq.Enumerable.Select(s.Score().Faults, f => f.ToString()))); Application.Quit();
        }
        /// <summary>The other views, with a look in each so the small driver picture shows, and then a crash.</summary>
        public IEnumerator Views()
        {
            System.IO.Directory.CreateDirectory(_dir); Time.captureDeltaTime = .1f; PlayerPrefs.DeleteAll(); Settings.SeenNotice = true; IEnumerator Look(DriveScreen x) { while (x.Session.Looks.Current == G2.Core.Look.Ahead || !x.Session.Looks.Settled(x.Session.T)) yield return null; yield return new WaitForSeconds(.3f); }
            Settings.View = 1; var d = _a.Drive(Mode.Guided, 1, Flaw.None, true); yield return new WaitForSeconds(7.2f); yield return Snap("60_behind"); yield return Look(d); yield return Snap("61_behind_look");
            Settings.View = 2; _a.View(2); yield return new WaitForSeconds(3); yield return Snap("62_above"); yield return Look(d); yield return Snap("63_above_look"); Settings.View = 0;
            Settings.Manual = true; d = _a.Drive(Mode.Alone, 2, Flaw.None, false); d.Session.Map.Obstacles.Add(new Box(new Vec2(1.75, -262), 0, 1, 1)); while (!d.Session.Done) d.Session.Step(new DriverInput { Gas = .6, Gear = Gear.D });
            yield return new WaitForSeconds(.4f); yield return Snap("70_crash"); Settings.Manual = false; _a.Drive(Mode.Guided, 0, Flaw.None, false); yield return new WaitForSeconds(1.5f); yield return Snap("71_easy_start"); Application.Quit();
        }
    }
}
