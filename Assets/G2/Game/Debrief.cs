using System.Collections.Generic;
using System.Linq;
using G2.Core;
using UnityEngine;
using UnityEngine.UI;

namespace G2.Game
{
    /// <summary>Result, one reason, then each fix with a 10 second replay: driver view beside overhead view, and where the eyes were.</summary>
    public sealed class Debrief : MonoBehaviour
    {
        App _app; DriveSession _s; ScoreSheet _sheet; List<Fault> _fixes; int _i; List<ReplayFrame> _clip; double _t; Fault _fault; RectTransform _root, _page, _cursor; Camera _over; RenderTexture _driverRt, _overRt; LineRenderer _gaze, _want; RectTransform _track; bool _sheetOpen;

        public static Debrief Create(App app, RectTransform canvas, DriveSession s) { var r = Ui.Node("Debrief", canvas).Fill(); var d = r.gameObject.AddComponent<Debrief>(); d.Begin(app, r, s); return d; }

        void Begin(App app, RectTransform root, DriveSession s)
        {
            _app = app; _s = s; _root = root; _sheet = s.Score(); _fixes = _sheet.TopFixes(); var bg = Ui.Box("Background", root, Ui.Asphalt900, null); bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one; bg.rectTransform.offsetMin = Vector2.one * -200; bg.rectTransform.offsetMax = Vector2.one * 200;
            _driverRt = new RenderTexture(960, 540, 24) { antiAliasing = 2 }; _overRt = new RenderTexture(720, 540, 24) { antiAliasing = 2 };
            _over = new GameObject("Overhead camera").AddComponent<Camera>(); _over.transform.SetParent(app.transform); _over.orthographic = true; _over.orthographicSize = 13; _over.farClipPlane = 80; _over.cullingMask = ~(1 << Mat.CabinLayer); _over.targetTexture = _overRt; _over.enabled = false;
            _gaze = Cone(Ui.Yellow, .75f); _want = Cone(Ui.Overcast100, .55f); Page();
        }
        LineRenderer Cone(Color c, float a)
        {
            var l = new GameObject("Look cone").AddComponent<LineRenderer>(); l.transform.SetParent(_app.transform); l.gameObject.layer = Mat.OverlayLayer; var m = new Material(Resources.Load<Material>("Materials/Fade")); m.SetColor("_BaseColor", Ui.Fade(c, a)); l.sharedMaterial = m; l.positionCount = 2; l.startWidth = .3f; l.endWidth = 5.5f; l.alignment = LineAlignment.TransformZ; l.transform.rotation = Quaternion.Euler(90, 0, 0); l.enabled = false; return l;
        }
        void OnDestroy() { if (_over) Destroy(_over.gameObject); if (_gaze) Destroy(_gaze.gameObject); if (_want) Destroy(_want.gameObject); if (_app && _app.Car) _app.Car.Head.targetTexture = null; if (_driverRt) _driverRt.Release(); if (_overRt) _overRt.Release(); }

        static string Mark(Severity s) => s == Severity.Critical ? "octagon" : s == Severity.Major ? "triangle" : "circle";
        static Color Tint(Severity s) => s == Severity.Critical ? Ui.Red : s == Severity.Major ? Ui.Yellow : Ui.Overcast300;

        void Page()
        {
            if (_page) Destroy(_page.gameObject); _page = Ui.Node("Page", _root).Fill(16, 10, 16, 10); if (_sheetOpen) { Sheet(); return; }
            string head = _fixes.Count == 0 ? "debrief.clean" : _sheet.Critical > 0 ? "debrief.critical" : _sheet.Major > 0 ? "debrief.fix" : "debrief.minor";
            Ui.Label(_page, Str.Get(head), 26, Ui.Overcast100, true).rectTransform.At(0, 1, 0, 0, 620, 34);
            if (_fixes.Count == 0)
            {
                Ui.Label(_page, Str.Get("debrief.cleanbody"), 18, Ui.Overcast300).rectTransform.At(0, 1, 0, -44, 560, 60); var tick = Ui.Box("Badge", _page, Ui.Green, "circle"); tick.rectTransform.At(.5f, .5f, 0, 0, 96, 96); Ui.Box("Tick", tick.transform, Ui.Overcast100, "tick").rectTransform.At(.5f, .5f, 0, 0, 60, 60); _clip = null; Buttons(false); return;
            }
            _fault = _fixes[_i]; _clip = _s.Clip(_fault); _t = _clip[0].T; _app.Car.Head.targetTexture = _driverRt; _over.enabled = true;
            var mark = Ui.Box("Mark", _page, Tint(_fault.Def.Severity), Mark(_fault.Def.Severity)); mark.rectTransform.At(0, 1, 0, -40, 26, 26);
            string body = Str.Fault(_fault); if (_fault.Causes.Count > 0) body += " " + Str.Get("debrief.because") + " " + Str.Fault(_fault.Causes.OrderByDescending(c => c.Def.Severity).First());
            var words = Ui.Label(_page, body, 17, Ui.Overcast100, false, TextAnchor.UpperLeft); var wr = words.rectTransform; wr.anchorMin = new Vector2(0, 1); wr.anchorMax = Vector2.one; wr.pivot = new Vector2(0, 1); wr.offsetMin = new Vector2(34, -86); wr.offsetMax = new Vector2(0, -40);

            // The two views share the space between the words and the look track.
            var views = Ui.Node("Views", _page).Fill(0, 122, 0, 92); View(views, _driverRt, 0, .575f, "debrief.driver"); View(views, _overRt, .585f, 1, "debrief.over");
            _track = Ui.Box("Look track", _page, Ui.Asphalt700).rectTransform; _track.anchorMin = Vector2.zero; _track.anchorMax = new Vector2(1, 0); _track.offsetMin = new Vector2(0, 66); _track.offsetMax = new Vector2(0, 116); Track(); Buttons(true);
        }
        void View(RectTransform parent, Texture t, float x0, float x1, string label)
        {
            var i = Ui.Node("View", parent).gameObject.AddComponent<RawImage>(); i.texture = t; i.raycastTarget = false; var r = i.rectTransform; r.anchorMin = new Vector2(x0, 0); r.anchorMax = new Vector2(x1, 1); r.offsetMin = r.offsetMax = Vector2.zero;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_root); Canvas.ForceUpdateCanvases(); float want = r.rect.width / Mathf.Max(1, r.rect.height), have = (float)t.width / t.height; i.uvRect = want > have ? new Rect(0, (1 - have / want) / 2, 1, have / want) : new Rect((1 - want / have) / 2, 0, want / have, 1);
            var tag = Ui.Box("Tag", r, Ui.Fade(Ui.Asphalt900, .8f)); tag.rectTransform.At(0, 1, 6, -6, 118, 24); Ui.Label(tag.transform, Str.Get(label), 13, Ui.Overcast100, true, TextAnchor.MiddleCenter).rectTransform.Fill();
        }

        float X(double t) => Mathf.Clamp01((float)((t - _clip[0].T) / System.Math.Max(.1, _clip[_clip.Count - 1].T - _clip[0].T)));
        void Track()
        {
            Image Bar(double a, double b, float y, float h, Color c) { var i = Ui.Box("Bar", _track, c, null); var r = i.rectTransform; r.anchorMin = new Vector2(X(a), 1); r.anchorMax = new Vector2(X(b), 1); r.pivot = new Vector2(.5f, 1); r.offsetMin = new Vector2(0, -y - h); r.offsetMax = new Vector2(0, -y); return i; }
            double t0 = _clip[0].T, t1 = _clip[_clip.Count - 1].T; float last = -1;
            foreach (var g in _s.Looks.All.Where(g => g.End > t0 && g.Start < t1))
            {
                Bar(System.Math.Max(t0, g.Start), System.Math.Min(t1, g.End), 6, 10, g.Seen >= _s.Rules.Num("obs.glance_min_s") ? Ui.Overcast100 : Ui.Asphalt500); float x = X((g.Start + g.End) / 2); if (x - last < .13f) continue; last = x;
                var l = Ui.Label(_track, Str.Get("look." + g.Target), 12, Ui.Overcast300, false, TextAnchor.UpperCenter); var r = l.rectTransform; r.anchorMin = r.anchorMax = new Vector2(Mathf.Clamp(x, .07f, .93f), 1); r.pivot = new Vector2(.5f, 1); r.anchoredPosition = new Vector2(0, -17); r.sizeDelta = new Vector2(110, 16);
            }
            double s0 = -1; foreach (var f in _clip) { bool on = f.Signal != Signal.Off; if (on && s0 < 0) s0 = f.T; if (!on && s0 >= 0) { Bar(s0, f.T, 38, 5, Ui.Fade(Ui.Yellow, .8f)); s0 = -1; } } if (s0 >= 0) Bar(s0, t1, 38, 5, Ui.Fade(Ui.Yellow, .8f));
            var fault = Ui.Box("Moment", _track, Tint(_fault.Def.Severity), Mark(_fault.Def.Severity)); var fr = fault.rectTransform; fr.anchorMin = fr.anchorMax = new Vector2(X(_fault.T), 1); fr.pivot = new Vector2(.5f, .5f); fr.anchoredPosition = new Vector2(0, -2); fr.sizeDelta = new Vector2(18, 18);
            _cursor = Ui.Box("Now", _track, Ui.Overcast100, null).rectTransform; _cursor.anchorMin = Vector2.zero; _cursor.anchorMax = new Vector2(0, 1); _cursor.sizeDelta = new Vector2(2, 0);
        }

        void Buttons(bool fixes)
        {
            RectTransform B(string s, System.Action a, bool main, float w, float ax, float x) => ((RectTransform)Ui.Button(_page, Str.Get(s), a, main, 17).transform).At(ax, 0, x, 0, w, 54);
            B(fixes ? "debrief.practise" : "debrief.again", () => _app.Drive(fixes ? Mode.Guided : Mode.Alone), true, 220, 0, 0); if (fixes && _fixes.Count > 1) B("debrief.next", () => { _i = (_i + 1) % _fixes.Count; Page(); }, false, 130, 0, 230);
            B("debrief.sheet", () => { _sheetOpen = true; Page(); }, false, 160, 1, -120); B("debrief.done", _app.Home, false, 110, 1, 0);
        }
        void Sheet()
        {
            _over.enabled = false; _clip = null; Ui.Label(_page, Str.Get("sheet.title"), 26, Ui.Overcast100, true).rectTransform.At(0, 1, 0, 0, 500, 34);
            Ui.Label(_page, Str.Get("sheet.counts").Replace("{c}", _sheet.Critical.ToString()).Replace("{m}", _sheet.Major.ToString()).Replace("{n}", _sheet.Minor.ToString()), 18, Ui.Overcast300).rectTransform.At(0, 1, 0, -38, 700, 26);
            float y = -72; foreach (var g in _sheet.Faults.GroupBy(f => (f.Code, f.Side)).OrderByDescending(g => g.First().Def.Severity).Take(6))
            {
                var f = g.First(); Ui.Box("Mark", _page, Tint(f.Def.Severity), Mark(f.Def.Severity)).rectTransform.At(0, 1, 0, y - 2, 20, 20); Ui.Label(_page, Str.Get("name." + f.Code).Replace("{side}", Str.Get(f.Side == Signal.Right ? "side.right" : "side.left")) + (g.Count() > 1 ? "  × " + g.Count() : ""), 17, Ui.Overcast100).rectTransform.At(0, 1, 30, y, 640, 24); y -= 28;
            }
            if (_sheet.Faults.Count == 0) Ui.Label(_page, Str.Get("sheet.none"), 18, Ui.Overcast100).rectTransform.At(0, 1, 0, y, 640, 24);
            Ui.Label(_page, Str.Get("score.own"), 16, Ui.Overcast300, false, TextAnchor.LowerLeft).rectTransform.At(0, 0, 0, 62, 700, 24); ((RectTransform)Ui.Button(_page, Str.Get("sheet.back"), () => { _sheetOpen = false; Page(); }, true).transform).At(0, 0, 0, 0, 180, 54);
        }

        void LateUpdate()
        {
            if (_clip == null || _clip.Count < 2) return; double t1 = _clip[_clip.Count - 1].T; bool near = System.Math.Abs(_t - _fault.T) < 1.2; _t += Time.deltaTime * (near ? .4 : 1);   // slow down where it matters
            if (_t > t1 + .8) _t = _clip[0].T; int i = 1; while (i < _clip.Count - 1 && _clip[i].T < _t) i++; var f = DriveScreen.Blend(_clip[i - 1], _clip[i], MathG.Clamp((_t - _clip[i - 1].T) / System.Math.Max(1e-3, _clip[i].T - _clip[i - 1].T), 0, 1)); f.Look = _clip[i - 1].Look;
            _app.Car.Show(f, Time.deltaTime, false); _app.Car.RefreshMirrors(f.Look); _app.Actors.Show(f.Actors); _cursor.anchorMin = new Vector2(X(_t), 0); _cursor.anchorMax = new Vector2(X(_t), 1);
            var c = _app.Car.transform.TransformPoint(0, 0, 1.35f); _over.transform.SetPositionAndRotation(c + Vector3.up * 40, Quaternion.Euler(90, _app.Car.transform.eulerAngles.y, 0));
            Aim(_gaze, f.Look, true); Aim(_want, _fault.Causes.Count > 0 ? _fault.Causes.Select(x => x.Want).FirstOrDefault(w => w != Look.Ahead) : _fault.Want, near && _fault.Want != Look.Ahead || near && _fault.Causes.Any(x => x.Want != Look.Ahead));
        }
        void Aim(LineRenderer l, Look look, bool on)
        {
            l.enabled = on; if (!on) return; var car = _app.Car.transform; var eye = car.TransformPoint(CarView.Eye); eye.y = 3; float yaw;
            switch (look) { case Look.LeftMirror: yaw = 190; break; case Look.CentreMirror: yaw = 180; break; case Look.RightMirror: yaw = 170; break; case Look.LeftSide: yaw = -65; break; case Look.RightSide: yaw = 65; break; case Look.LeftShoulder: yaw = -122; break; case Look.RightShoulder: yaw = 125; break; case Look.RearWindow: yaw = 178; break; default: yaw = 0; break; }
            l.SetPosition(0, eye); l.SetPosition(1, eye + Quaternion.Euler(0, car.eulerAngles.y + yaw, 0) * Vector3.forward * 11);
        }
    }
}
