using G2.Core;
using UnityEngine;
using UnityEngine.UI;

namespace G2.Game
{
    public enum Mode { Demo, Guided, Alone }

    /// <summary>One drive: runs the simulation at its fixed step, shows it smoothly, and keeps the screen quiet.</summary>
    public sealed class DriveScreen : MonoBehaviour
    {
        public DriveSession Session { get; private set; }
        public System.Action<DriveSession> Finished; public System.Action Quit;
        App _app; Mode _mode; Controls _controls; Coach _coach; ScriptedDriver _auto; Assist _assist; Text _say, _caption, _limit, _speed; RectTransform _sayBox, _captionBox, _pause; Image _limitSign, _sayFace; RawImage _pip;
        public DriverInput Last { get; private set; }
        public Controls Pads => _controls;
        double _acc; ReplayFrame _a, _b; (double, double, double)[] _mix; int _task = -1, _kmh = -1, _max = -1; Cue _cue; float _cueFor, _sayFor, _end = -1; bool _paused, _ended; float _curb; Lane _shiftFrom;

        public static DriveScreen Create(App app, RectTransform canvas, Mode mode, int attempt, Flaw flaw = Flaw.None, bool auto = false)
        {
            var r = Ui.Node("Drive", canvas).Fill(); var s = r.gameObject.AddComponent<DriveScreen>(); s.Begin(app, r, mode, attempt, flaw, auto); return s;
        }

        void Begin(App app, RectTransform root, Mode mode, int attempt, Flaw flaw, bool auto)
        {
            _app = app; _mode = mode; Session = new DriveSession(app.Map, app.Rules); Scene(Session, mode, attempt); _coach = new Coach(Session); if (mode == Mode.Demo || auto) _auto = new ScriptedDriver(Session, flaw);
            _controls = Controls.Create(root, Session.Car, app.Scale); if (_auto == null && _controls.Easy) _assist = new Assist(Session);
            _pip = Ui.Node("Driver picture", root).gameObject.AddComponent<RawImage>(); _pip.texture = app.Car.Pip; _pip.raycastTarget = false; _pip.rectTransform.At(.5f, 1, 0, -100, 224, 126); _pip.gameObject.SetActive(false);
            _sayFace = Ui.Box("Instruction", root, Ui.Fade(Ui.Asphalt900, .86f)); _sayBox = _sayFace.rectTransform.At(.5f, 1, 0, -8, 430 * Settings.TextScale, 44); _say = Ui.Label(_sayBox, "", 20, Ui.Overcast100, true, TextAnchor.MiddleCenter); _say.rectTransform.Fill(12, 2, 12, 2); _say.resizeTextForBestFit = true; _say.resizeTextMinSize = 12; _say.resizeTextMaxSize = _say.fontSize; _say.verticalOverflow = VerticalWrapMode.Truncate; _sayBox.gameObject.SetActive(false);
            _captionBox = Ui.Box("Caption", root, Ui.Yellow).rectTransform.At(.5f, 1, 0, -58, 330 * Settings.TextScale, 38); _caption = Ui.Label(_captionBox, "", 18, Ui.Asphalt900, true, TextAnchor.MiddleCenter); _caption.rectTransform.Fill(8, 2, 8, 2); _caption.resizeTextForBestFit = true; _caption.resizeTextMinSize = 11; _caption.resizeTextMaxSize = _caption.fontSize; _captionBox.gameObject.SetActive(false);
            var sp = Ui.Box("Speed", root, Ui.Fade(Ui.Asphalt900, .72f)).rectTransform.At(.5f, 0, mode == Mode.Alone ? 0 : -34, 8, 104, 54); _speed = Ui.Label(sp, "0", 40, Ui.Overcast100, true, TextAnchor.MiddleRight); _speed.rectTransform.Fill(4, 0, 46, 0); _speed.fontSize = 40; _speed.horizontalOverflow = HorizontalWrapMode.Overflow; var unit = Ui.Label(sp, "km/h", 14, Ui.Overcast300, false, TextAnchor.LowerLeft); unit.fontSize = 14; unit.rectTransform.Fill(62, 12, 0, 0);
            if (mode != Mode.Alone) { _limitSign = Ui.Box("Limit", root, Color.white); _limitSign.rectTransform.At(.5f, 0, 54, 8, 48, 54); var max = Ui.Label(_limitSign.transform, Str.Get("hud.limit"), 11, Ui.Asphalt900, true, TextAnchor.UpperCenter); max.fontSize = 11; max.rectTransform.Fill(0, 0, 0, 5); _limit = Ui.Label(_limitSign.transform, "", 26, Ui.Asphalt900, true, TextAnchor.LowerCenter); _limit.fontSize = 26; _limit.rectTransform.Fill(0, 3, 0, 0); }
            Corner(root, "pause", 8, () => Pause(true)); Corner(root, "view", 62, NextView);
            Capture(ref _b, null); _a = _b; _a.Actors = ((double, double, double)[])_b.Actors.Clone(); app.Car.Show(_b, 0, true); app.Actors.Show(_b.Actors);
            if (mode == Mode.Demo) Say(Str.Get("drive.demo"), false); else if (_assist != null) Say(Str.Get("drive.easy"), false, 7);
        }
        static void Corner(RectTransform root, string icon, float x, System.Action press)
        {
            var b = Ui.Button(root, "", press, false, 18); b.image.color = Ui.Fade(Ui.Asphalt900, .55f); ((RectTransform)b.transform).At(0, 1, x, -8, 48, 48); Ui.Icon(b.transform, icon, Ui.Overcast100).rectTransform.Fill(11, 11, 11, 11);
        }
        void NextView() { Settings.View = (Settings.View + 1) % 3; _app.View(Settings.View); Say(Str.Get("view." + Settings.View), false, 2); }

        /// <summary>Traffic for this attempt. A car waits in the blind spot often enough that looking matters, but not always.</summary>
        static void Scene(DriveSession s, Mode mode, int attempt)
        {
            void Car(string id, string lane, double at, double v) => s.Traffic.Actors.Add(new Actor { Id = id, Lane = s.Map.Lane(lane), S = at, Speed = v, Desired = v });
            for (int i = 0; i < 6; i++) Car("wb" + i, i % 2 == 0 ? "orchard_wb0" : "orchard_wb1", 20 + i * 95 + attempt % 3 * 17, 13 + i % 3 * .4);
            Car("sb", "maple_sb", 20 + attempt % 4 * 20, 10); s.Traffic.Actors[s.Traffic.Actors.Count - 1].Desired = 10.5;
            if (attempt % 3 != 2) for (int i = 0; i < 4; i++) Car("eb" + i, i % 2 == 0 ? "orchard_eb0" : "orchard_eb1", 90 - i * 70 - attempt % 2 * 25, 13.2);
            if (mode == Mode.Alone ? attempt % 2 == 0 : attempt % 2 == 1)
                s.Traffic.Actors.Add(new Actor { Id = "blind", Lane = s.Map.Lane("orchard_eb1"), S = 325, Speed = 0, Desired = 0, PaceOffset = -4, PaceSeconds = 9, PaceFromS = 308 });
        }

        /// <summary>Writes the present moment into f. The list of other cars goes into a spare array, so driving makes no garbage.</summary>
        void Capture(ref ReplayFrame f, (double, double, double)[] spare)
        {
            var c = Session.Car; var actors = Session.Traffic.Actors; if (spare == null || spare.Length != actors.Count) spare = new (double, double, double)[actors.Count];
            for (int i = 0; i < spare.Length; i++) { var b = actors[i].Body; spare[i] = (b.Centre.X, b.Centre.Y, b.Heading); }
            f = new ReplayFrame { T = Session.T, X = c.Rear.X, Y = c.Rear.Y, Heading = c.Heading, Speed = c.Speed, Steer = c.Steer, Look = Session.Looks.Current, Signal = c.Signal, BrakeLights = c.BrakeLights, Actors = spare };
        }
        public static ReplayFrame Blend(in ReplayFrame a, in ReplayFrame b, double k, (double, double, double)[] into = null)
        {
            var f = b; f.T = a.T + (b.T - a.T) * k; f.X = a.X + (b.X - a.X) * k; f.Y = a.Y + (b.Y - a.Y) * k; f.Heading = a.Heading + MathG.WrapAngle(b.Heading - a.Heading) * k; f.Speed = a.Speed + (b.Speed - a.Speed) * k; f.Steer = a.Steer + (b.Steer - a.Steer) * k;
            f.Actors = into != null && into.Length == b.Actors.Length ? into : new (double, double, double)[b.Actors.Length]; for (int i = 0; i < f.Actors.Length; i++) { var p = a.Actors[i]; var q = b.Actors[i]; f.Actors[i] = (p.x + (q.x - p.x) * k, p.y + (q.y - p.y) * k, p.heading + MathG.WrapAngle(q.heading - p.heading) * k); }
            return f;
        }

        void Update()
        {
            if (_paused) return; float dt = Mathf.Min(Time.deltaTime, .1f);
            var raw = _auto != null ? default : _controls.Sample(dt); var u = raw; if (_assist != null) u = Last; int shifted = 0; _acc += dt;
            while (_acc >= DriveSession.Dt && _end < 0)
            {
                _acc -= DriveSession.Dt;
                if (_auto != null) u = _auto.Drive();
                else if (_assist != null)
                {
                    int move = _controls.TakeMove(); u = _assist.Drive(new EasyInput { Gas = raw.Gas > .5, Brake = raw.Brake > .5, Move = move, Signal = raw.Signal, Look = raw.Look });
                    if (move != 0 && _assist.Refused) Say(Str.Get("drive.nolane"), false, 3);
                }
                var spare = _a.Actors; _a = _b; Session.Step(u); Capture(ref _b, spare); if (Session.Done) _end = 0;
            }
            Last = u; if (_auto != null) { var lane = Session.Map.Locate(Session.Car.Centre, Session.Car.Heading, .3); if (lane != null && _shiftFrom != null && lane != _shiftFrom && lane.Road == _shiftFrom.Road) shifted = lane.Index > _shiftFrom.Index ? -1 : 1; if (lane != null) _shiftFrom = lane; _controls.Mimic(u, shifted); } else _controls.Applied();
            if (_mix == null || _mix.Length != _b.Actors.Length) _mix = new (double, double, double)[_b.Actors.Length];
            var f = _end < 0 ? Blend(_a, _b, _acc / DriveSession.Dt, _mix) : _b; f.Look = Session.Looks.Current; _app.Car.Show(f, dt); _app.Car.RefreshMirrors(f.Look, _app.Smooth.MirrorEvery); _app.Actors.Show(f.Actors);
            if (_pip.gameObject.activeSelf != _app.Car.PipOn) _pip.gameObject.SetActive(_app.Car.PipOn);
            if (_end < 0) _app.Sound.Drive((float)f.Speed, (float)u.Gas, f.Signal != Signal.Off, f.T); Hud(f, dt);
            if (_end >= 0 && !_ended)
            {
                _ended = true; _captionBox.gameObject.SetActive(false); _controls.Hint(Cue.None, Signal.Off);
                if (Session.Eval.Ended) { _app.Sound.Crash(); _app.Car.Jolt(); _sayFace.color = Ui.Red; Say(Str.Get("drive.crash"), false, 9); } else { _app.Sound.Quiet(); Say(Str.Get("say.end"), true, 9); }
            }
            if (_end >= 0 && (_end += dt) > (Session.Eval.Ended ? 2.2f : 2.4f)) { _app.Sound.Quiet(); Finished?.Invoke(Session); }
        }

        void Hud(in ReplayFrame f, float dt)
        {
            int kmh = Mathf.RoundToInt((float)System.Math.Abs(f.Speed) * 3.6f); if (kmh != _kmh) _speed.text = (_kmh = kmh).ToString();
            var lane = Session.Map.Locate(Session.Car.Centre, Session.Car.Heading, 1.05); if (_limit != null && lane != null) { int max = (int)lane.LimitAt(lane.Project(Session.Car.Centre).s).Kmh; if (max != _max) _limit.text = (_max = max).ToString(); }
            if ((_sayFor -= dt) <= 0 && _sayBox.gameObject.activeSelf) _sayBox.gameObject.SetActive(false);
            if (_end >= 0) return;
            var task = Session.Task; if (Session.Eval.NextTask != _task && Ready(task)) { _task = Session.Eval.NextTask; Say(Str.Get(task.Say), true); }

            float c = float.MaxValue; for (int i = 0; i < 4; i++) c = Mathf.Min(c, (float)Session.Map.CurbClearance(Session.Car.Wheel(i))); if (c < 0 && _curb >= 0) _app.Sound.Thud(); _curb = c;
            if (_mode == Mode.Alone) return;
            var cue = _coach.Next(); if (cue != _cue) { _cue = cue; _cueFor = 0; } _cueFor += dt; bool show = cue != Cue.None && _cueFor > .12f; if (_captionBox.gameObject.activeSelf != show) _captionBox.gameObject.SetActive(show); _controls.Hint(show ? cue : Cue.None, _coach.Side);
            if (!show || _cueFor - dt > .12f) return;                       // the words only change when the cue does
            string key = "cue." + cue; if (_controls.Easy && Str.Has(key + ".easy")) key += ".easy"; _caption.text = Str.Get(key).Replace("{side}", Str.Get(_coach.Side == Signal.Right ? "side.right" : "side.left"));
        }
        /// <summary>Directions come early enough to act on, but not before they make sense.</summary>
        bool Ready(RouteTask t)
        {
            if (t.Kind == TaskKind.End) return false; var c = Session.Car.Centre; var lane = Session.Map.Lane(t.Kind == TaskKind.Turn ? Session.Map.Stop(t.Stop).Lane : t.Lane); double s = lane.Project(c).s; return s >= t.AtS - (t.Kind == TaskKind.Turn ? 60 : 12);
        }
        void Say(string s, bool aloud, float seconds = 5.5f) { _say.text = s; _sayFor = seconds; _sayBox.gameObject.SetActive(true); if (aloud) Platform.Say(s); }

        public void Pause(bool on)
        {
            if (_end >= 0 || on == _paused) return; _paused = on; AudioListener.pause = on; _app.Sound.Quiet(); if (!on) { Destroy(_pause.gameObject); return; }
            _pause = Ui.Box("Pause", transform, Ui.Fade(Ui.Asphalt900, .94f), null).rectTransform.Fill(); _pause.GetComponent<Image>().raycastTarget = true; Ui.Label(_pause, Str.Get("pause.title"), 28, Ui.Overcast100, true, TextAnchor.MiddleCenter).rectTransform.At(.5f, .5f, 0, 96, 400, 40);
            ((RectTransform)Ui.Button(_pause, Str.Get("pause.resume"), () => Pause(false), true).transform).At(.5f, .5f, 0, 30, 280, 56); ((RectTransform)Ui.Button(_pause, Str.Get("pause.quit"), () => { AudioListener.pause = false; Quit?.Invoke(); }).transform).At(.5f, .5f, 0, -38, 280, 56);
        }
        void OnApplicationPause(bool away) { if (away) Pause(true); }
    }
}
