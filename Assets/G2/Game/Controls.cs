using System.Collections.Generic;
using G2.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace G2.Game
{
    /// <summary>
    /// Thumb controls. Every finger belongs to the control it first touched until it lifts, so two thumbs never
    /// interfere. When a thumb leaves the pedals to look, the pedals hold for up to a second, as the wheel does.
    /// </summary>
    public sealed class Controls : MonoBehaviour
    {
        enum Kind { Wheel, Gas, Brake, Look, SignalLeft, SignalRight }
        sealed class Pad { public Kind Kind; public Look Tap, Hold; public RectTransform Rect; public Image Face, Ring; public Text Word; public int Finger = -1; public Vector2 Start; public double Since; public float Raw0; }

        const double TapGlance = .75, HoldAfter = .28, PedalHold = 1.0, Handover = .3;
        readonly List<Pad> _pads = new List<Pad>(); readonly ThumbWheel _wheel = new ThumbWheel(); readonly HashSet<int> _mine = new HashSet<int>();
        RectTransform _wheelArt; Image _gasFill, _brakeFill; Vehicle _car; double _now, _pedalFree = 99, _gas, _brake, _lookUntil; Look _look; Signal _stalk; Pad _lookPad; bool _pedalsHeld; float _scale;

        public static Controls Create(RectTransform parent, Vehicle car, float scale)
        {
            var r = Ui.Node("Controls", parent).Fill(); var c = r.gameObject.AddComponent<Controls>(); c._car = car; c._scale = scale; c.Layout(r, Settings.LayoutB); return c;
        }
        void OnEnable() { EnhancedTouchSupport.Enable(); if (!Application.isMobilePlatform) TouchSimulation.Enable(); }
        void OnDisable() { if (!Application.isMobilePlatform) TouchSimulation.Disable(); EnhancedTouchSupport.Disable(); }

        Pad Add(Transform root, Kind k, string text, float ax, float ay, float x, float y, float w, float h, Look tap = Look.Ahead, Look hold = Look.Ahead)
        {
            var ring = Ui.Box("Edge", root, Ui.Yellow); ring.rectTransform.At(ax, ay, x + (ax > .5f ? 4 : -4), y - 4, w + 8, h + 8); ring.enabled = false;
            var f = Ui.Box(k + " " + tap, root, Ui.Fade(Ui.Asphalt900, .58f)); f.rectTransform.At(ax, ay, x, y, w, h);
            var t = Ui.Label(f.transform, text, 14, Ui.Overcast100, true, TextAnchor.MiddleCenter); t.rectTransform.Fill(2, 2, 2, 2); t.fontSize = 14; t.supportRichText = true; t.lineSpacing = .9f;
            var p = new Pad { Kind = k, Tap = tap, Hold = hold == Look.Ahead ? tap : hold, Rect = f.rectTransform, Face = f, Ring = ring, Word = t }; _pads.Add(p); return p;
        }

        void Layout(RectTransform r, bool b)
        {
            // Wheel, bottom left, with the signal stalk directly above it.
            var w = Add(r, Kind.Wheel, "", 0, 0, 8, 6, 172, 132); w.Face.color = Ui.Fade(Ui.Asphalt900, .28f);
            _wheelArt = Ui.Box("Rim", w.Rect, Ui.Overcast100, "ring").rectTransform; _wheelArt.At(.5f, .5f, 0, 0, 118, 118); Ui.Box("Hub", _wheelArt, Ui.Overcast100, "round").rectTransform.At(.5f, .5f, 0, 0, 104, 10); Ui.Box("Top", _wheelArt, Ui.Yellow, "round").rectTransform.At(.5f, 1, 0, -2, 12, 14);
            Add(r, Kind.SignalLeft, "", 0, 0, 8, 144, 84, 64); Add(r, Kind.SignalRight, "", 0, 0, 96, 144, 84, 64);
            foreach (var p in _pads) if (p.Kind >= Kind.SignalLeft) { var a = Ui.Box("Arrow", p.Rect, Ui.Overcast100, "arrow"); a.rectTransform.At(.5f, .5f, 0, 0, 34, 34); if (p.Kind == Kind.SignalLeft) a.rectTransform.localScale = new Vector3(1, 1, 1); else a.rectTransform.localScale = new Vector3(-1, 1, 1); }
            // Pedals, bottom right. The brake is larger and nearer the middle, as in a car.
            var br = Add(r, Kind.Brake, "Brake", 1, 0, -80, 6, 100, 138); _brakeFill = Level(br, Ui.Overcast300);
            var g = Add(r, Kind.Gas, "Gas", 1, 0, -8, 6, 66, 138); _gasFill = Level(g, Ui.Overcast300);

            string mi = Str.Get("pad.mirror");
            if (!b)
            {
                Add(r, Kind.Look, Str.Get("pad.lshoulder"), 0, 0, 8, 214, 84, 72, Look.LeftSide, Look.LeftShoulder); Add(r, Kind.Look, mi, 0, 0, 96, 214, 84, 72, Look.LeftMirror);
                Add(r, Kind.Look, Str.Get("pad.rshoulder"), 1, 0, -8, 150, 84, 72, Look.RightSide, Look.RightShoulder); Add(r, Kind.Look, mi, 1, 0, -96, 150, 84, 72, Look.RightMirror); Add(r, Kind.Look, Str.Get("pad.centre"), 1, 0, -8, 228, 172, 56, Look.CentreMirror);
            }
            else
            {
                Add(r, Kind.Look, Str.Get("pad.lshoulder"), 1, 0, -96, 150, 84, 64, Look.LeftSide, Look.LeftShoulder); Add(r, Kind.Look, Str.Get("pad.rshoulder"), 1, 0, -8, 150, 84, 64, Look.RightSide, Look.RightShoulder);
                Add(r, Kind.Look, Str.Get("pad.lmirror"), 1, 0, -144, 222, 64, 64, Look.LeftMirror); Add(r, Kind.Look, Str.Get("pad.centre"), 1, 0, -76, 222, 64, 64, Look.CentreMirror); Add(r, Kind.Look, Str.Get("pad.rmirror"), 1, 0, -8, 222, 64, 64, Look.RightMirror);
            }
        }
        static Image Level(Pad p, Color c)
        {
            var i = Ui.Box("Level", p.Rect, Ui.Fade(c, .55f)); i.transform.SetAsFirstSibling(); i.rectTransform.anchorMin = Vector2.zero; i.rectTransform.anchorMax = new Vector2(1, 0); i.rectTransform.offsetMin = i.rectTransform.offsetMax = Vector2.zero; return i;
        }

        /// <summary>Lights up the next control while a skill is new.</summary>
        public void Hint(Cue cue, Signal side)
        {
            foreach (var p in _pads)
            {
                bool on = false;
                switch (cue)
                {
                    case Cue.CentreMirror: on = p.Tap == Look.CentreMirror; break;
                    case Cue.SideMirror: on = p.Tap == (side == Signal.Left ? Look.LeftMirror : Look.RightMirror); break;
                    case Cue.Shoulder: on = p.Hold == (side == Signal.Left ? Look.LeftShoulder : Look.RightShoulder); break;
                    case Cue.LookLeft: on = p.Tap == Look.LeftSide; break;
                    case Cue.LookRight: on = p.Tap == Look.RightSide; break;
                    case Cue.Signal: case Cue.SignalOff: on = p.Kind == (side == Signal.Left ? Kind.SignalLeft : Kind.SignalRight); break;
                    case Cue.SlowDown: case Cue.StopAtLine: on = p.Kind == Kind.Brake; break;
                    case Cue.Go: on = p.Kind == Kind.Gas; break;
                }
                p.Ring.enabled = on && Mathf.Repeat(Time.unscaledTime, 1) < .75f;
            }
        }

        Pad Hit(Vector2 at)
        {
            Pad best = null; float score = 0;                                   // forgive a miss of up to 8 dp
            foreach (var p in _pads)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(p.Rect, at, null, out var l); var q = p.Rect.rect; float dx = Mathf.Max(q.xMin - l.x, l.x - q.xMax, 0), dy = Mathf.Max(q.yMin - l.y, l.y - q.yMax, 0), d = Mathf.Max(dx, dy);
                if (d <= 8 && (best == null || d < score)) { best = p; score = d; }
            }
            return best;
        }
        static float Depth(Pad p, Vector2 at) { RectTransformUtility.ScreenPointToLocalPointInRectangle(p.Rect, at, null, out var l); return Mathf.Clamp01((p.Rect.rect.yMax - l.y) / p.Rect.rect.height); }

        public DriverInput Sample(float dt)
        {
            _now += dt; _pedalFree += dt; var live = new Dictionary<int, Touch>(); foreach (var t in Touch.activeTouches) live[t.touchId] = t;
            foreach (var p in _pads) if (p.Finger >= 0 && (!live.TryGetValue(p.Finger, out var t) || t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled)) Release(p);
            _mine.RemoveWhere(id => !live.ContainsKey(id));
            foreach (var kv in live)
            {
                if (kv.Value.phase == UnityEngine.InputSystem.TouchPhase.Ended || kv.Value.phase == UnityEngine.InputSystem.TouchPhase.Canceled || !_mine.Add(kv.Key)) continue;
                var p = Hit(kv.Value.screenPosition); if (p != null && p.Finger < 0) Press(p, kv.Key, kv.Value.screenPosition);
            }

            var pad = Gamepad.current; var key = Keyboard.current; Pad wheel = Find(Kind.Wheel), gas = Find(Kind.Gas), brake = Find(Kind.Brake); bool turning = wheel.Finger >= 0; double raw = 0;
            if (turning) raw = wheel.Raw0 + (live[wheel.Finger].screenPosition.x - wheel.Start.x) / _scale / 92 * Settings.Sensitivity;
            float stick = pad != null ? pad.leftStick.x.ReadValue() : 0; if (key != null) stick += (key.dKey.isPressed ? .5f : 0) - (key.aKey.isPressed ? .5f : 0); if (!turning && Mathf.Abs(stick) > .06f) { turning = true; raw = stick; }
            double steer = _wheel.Update(turning, raw, dt);

            if (gas.Finger >= 0 || brake.Finger >= 0)
            {
                _gas = gas.Finger >= 0 ? Depth(gas, live[gas.Finger].screenPosition) : 0; _brake = brake.Finger >= 0 ? Mathf.Pow(Depth(brake, live[brake.Finger].screenPosition), 1.5f) : 0; _pedalFree = 0; _pedalsHeld = false;
            }
            // Coasting starts at once. Only a look that follows straight away brings the last pedal back, for up to a second.
            else if (_pedalFree < Handover && _lookPad != null) _pedalsHeld = true;
            bool hold = _pedalsHeld && _lookPad != null && _pedalFree < PedalHold; if (!hold && _pedalFree >= Handover) _pedalsHeld = false; bool pressed = gas.Finger >= 0 || brake.Finger >= 0 || hold;
            double outGas = pressed ? _gas : 0, outBrake = pressed ? _brake : 0;
            if (pad != null) { outGas = System.Math.Max(outGas, pad.rightTrigger.ReadValue()); outBrake = System.Math.Max(outBrake, pad.leftTrigger.ReadValue()); if (pad.leftShoulder.wasPressedThisFrame) Stalk(Signal.Left); if (pad.rightShoulder.wasPressedThisFrame) Stalk(Signal.Right); }
            if (key != null) { if (key.wKey.isPressed) outGas = .5; if (key.sKey.isPressed) outBrake = .45; if (key.qKey.wasPressedThisFrame) Stalk(Signal.Left); if (key.eKey.wasPressedThisFrame) Stalk(Signal.Right); }

            var look = _lookPad != null ? (_now - _lookPad.Since > HoldAfter ? _lookPad.Hold : _lookPad.Tap) : _now < _lookUntil ? _look : Look.Ahead; if (look == Look.Ahead) look = OtherLook(pad, key);
            if (_stalk != Signal.Off && _car.Signal == Signal.Off && _applied) { _stalk = Signal.Off; _applied = false; }
            Paint(steer, outGas, outBrake);
            // At speed the same thumb movement turns the wheel less, so lane keeping stays calm.
            double ease = 1 / (1 + 1.4 * System.Math.Pow(_car.Speed / 14, 2));
            return new DriverInput { Steer = steer * ease, Gas = outGas, Brake = outBrake, Signal = _stalk, Gear = Gear.D, Look = look };
        }
        bool _applied;
        /// <summary>Call after the simulation has used the input, so a self-cancelled signal can be told apart from a new one.</summary>
        public void Applied() => _applied = _stalk != Signal.Off && _car.Signal == _stalk || _applied && _stalk != Signal.Off;

        static Look OtherLook(Gamepad pad, Keyboard key)
        {
            if (pad != null) { var s = pad.rightStick.ReadValue(); if (s.x < -.85f) return pad.rightStickButton.isPressed ? Look.LeftSide : Look.LeftShoulder; if (s.x > .85f) return pad.rightStickButton.isPressed ? Look.RightSide : Look.RightShoulder; if (s.x < -.4f) return Look.LeftMirror; if (s.x > .4f) return Look.RightMirror; if (s.y > .5f) return Look.CentreMirror; }
            if (key == null) return Look.Ahead;
            return key.digit1Key.isPressed ? Look.LeftShoulder : key.digit2Key.isPressed ? Look.LeftSide : key.digit3Key.isPressed ? Look.LeftMirror : key.digit4Key.isPressed ? Look.CentreMirror : key.digit5Key.isPressed ? Look.RightMirror : key.digit6Key.isPressed ? Look.RightSide : key.digit7Key.isPressed ? Look.RightShoulder : Look.Ahead;
        }
        /// <summary>Screen position of a control, for the touch test. depth runs from 0 at the top to 1 at the bottom.</summary>
        public Vector2 Where(string kind, Look tap = Look.Ahead, float depth = .5f) { foreach (var p in _pads) if (p.Kind.ToString() == kind && p.Tap == tap) { var r = p.Rect.rect; return p.Rect.TransformPoint(new Vector3(r.center.x, r.yMax - r.height * depth)); } return Vector2.zero; }
        Pad Find(Kind k) { foreach (var p in _pads) if (p.Kind == k) return p; return null; }
        void Stalk(Signal s) { _stalk = _stalk == s ? Signal.Off : s; _applied = false; Platform.Tap(); }

        void Press(Pad p, int finger, Vector2 at)
        {
            p.Finger = finger; p.Start = at; p.Since = _now;
            if (p.Kind == Kind.Wheel) p.Raw0 = (float)(System.Math.Sign(_wheel.Value) * System.Math.Pow(System.Math.Abs(_wheel.Value), 1 / _wheel.Curve));
            else if (p.Kind == Kind.Look) { _lookPad = p; _lookUntil = 0; }
            else if (p.Kind == Kind.SignalLeft) Stalk(Signal.Left); else if (p.Kind == Kind.SignalRight) Stalk(Signal.Right);
        }
        void Release(Pad p)
        {
            p.Finger = -1; if (_lookPad != p) return;
            // A quick tap still gives a real glance. Letting go after a hold brings the eyes straight back.
            if (_now - p.Since < HoldAfter) { _look = p.Tap; _lookUntil = p.Since + TapGlance; }
            _lookPad = null;
        }

        void Paint(double steer, double gas, double brake)
        {
            _wheelArt.localRotation = Quaternion.Euler(0, 0, -(float)steer * 150); _gasFill.rectTransform.anchorMax = new Vector2(1, (float)gas); _brakeFill.rectTransform.anchorMax = new Vector2(1, (float)brake);
            foreach (var p in _pads)
            {
                if (p.Kind == Kind.Wheel) continue; bool on = p.Finger >= 0 || p.Kind == Kind.SignalLeft && _stalk == Signal.Left || p.Kind == Kind.SignalRight && _stalk == Signal.Right;
                bool lit = on && p.Kind >= Kind.Look; p.Face.color = lit ? Ui.Fade(Ui.Yellow, .92f) : p.Ring.enabled ? Ui.Asphalt900 : Ui.Fade(Ui.Asphalt900, .58f); p.Word.color = lit ? Ui.Asphalt900 : Ui.Overcast100;
            }
        }
        /// <summary>For the demonstration, show what the driver is doing on the same controls.</summary>
        public void Mimic(in DriverInput u) { _stalk = _car.Signal; double e = 1 + 1.4 * System.Math.Pow(_car.Speed / 14, 2); foreach (var p in _pads) if (p.Kind == Kind.Look) p.Finger = u.Look != Look.Ahead && (p.Tap == u.Look || p.Hold == u.Look) ? 0 : -1; Paint(MathG.Clamp(u.Steer * e, -1, 1), u.Gas, u.Brake); foreach (var p in _pads) p.Finger = -1; }
    }
}
