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
    /// Thumb controls. Every finger belongs to the control it first touched until it lifts, so two thumbs never interfere.
    /// In easy driving the car steers itself: the pedals are simply held or not, and a lane change is one press.
    /// In manual driving there is a thumb wheel, and the pedals follow how far down the thumb is.
    /// </summary>
    public sealed class Controls : MonoBehaviour
    {
        enum Kind { Wheel, Gas, Brake, Look, SignalLeft, SignalRight, MoveLeft, MoveRight }
        sealed class Pad { public Kind Kind; public Look Tap, Hold; public RectTransform Rect; public Image Face, Ring, Icon; public Text Word; public int Finger = -1; public Vector2 Start; public double Since; public float Raw0; }

        const double TapGlance = .75, HoldAfter = .28, PedalHold = 1.0, Handover = .3;
        readonly List<Pad> _pads = new List<Pad>(); readonly ThumbWheel _wheel = new ThumbWheel(); readonly HashSet<int> _mine = new HashSet<int>(); readonly Dictionary<int, Touch> _live = new Dictionary<int, Touch>();
        RectTransform _wheelArt; Image _gasFill, _brakeFill; Vehicle _car; double _now, _pedalFree = 99, _gas, _brake, _lookUntil, _moveLit; Look _look; Signal _stalk; Pad _lookPad, _wheelPad, _gasPad, _brakePad; bool _pedalsHeld, _applied; float _scale; int _move, _moved;

        /// <summary>True when the car steers itself.</summary>
        public bool Easy { get; private set; }
        /// <summary>A lane change the player has asked for and the car has not yet been told: -1 left, 1 right.</summary>
        public int TakeMove() { int m = _move; _move = 0; return m; }

        public static Controls Create(RectTransform parent, Vehicle car, float scale)
        {
            var r = Ui.Node("Controls", parent).Fill(); var c = r.gameObject.AddComponent<Controls>(); c._car = car; c._scale = scale; c.Easy = !Settings.Manual; c.Layout(r, Settings.LayoutB); return c;
        }
        void OnEnable() { EnhancedTouchSupport.Enable(); if (!Application.isMobilePlatform) TouchSimulation.Enable(); }
        void OnDisable() { if (!Application.isMobilePlatform) TouchSimulation.Disable(); EnhancedTouchSupport.Disable(); }

        Pad Add(Transform root, Kind k, string text, float ax, float ay, float x, float y, float w, float h, Look tap = Look.Ahead, Look hold = Look.Ahead)
        {
            var ring = Ui.Box("Edge", root, Ui.Yellow); ring.rectTransform.At(ax, ay, x + (ax > .5f ? 4 : -4), y - 4, w + 8, h + 8); ring.enabled = false; ring.pixelsPerUnitMultiplier = 2.4f;
            var f = Ui.Box(k + " " + tap, root, Ui.Fade(Ui.Asphalt900, .5f)); f.rectTransform.At(ax, ay, x, y, w, h); f.pixelsPerUnitMultiplier = 2.6f;
            var t = Ui.Label(f.transform, text, 12, Ui.Overcast100, true, TextAnchor.LowerCenter); t.rectTransform.Fill(1, 4, 1, 2); t.fontSize = 12; t.lineSpacing = .9f;
            var p = new Pad { Kind = k, Tap = tap, Hold = hold == Look.Ahead ? tap : hold, Rect = f.rectTransform, Face = f, Ring = ring, Word = t }; _pads.Add(p); return p;
        }
        Pad See(Transform root, string icon, bool mirrored, string text, float ax, float x, float y, float w, float h, Look tap, Look hold = Look.Ahead)
        {
            var p = Add(root, Kind.Look, Str.Get(text), ax, 0, x, y, w, h, tap, hold); p.Icon = Ui.Icon(p.Rect, icon, Ui.Overcast100, mirrored); p.Icon.rectTransform.Fill(4, 17, 4, 4); return p;
        }

        void Layout(RectTransform r, bool b)
        {
            float signal = 144, looks = 206;
            if (Easy)
            {
                // No wheel. One button for each lane change sits where the left thumb rests, with the signals just above.
                foreach (var (k, x) in new[] { (Kind.MoveLeft, 8f), (Kind.MoveRight, 96f) }) { var p = Add(r, k, Str.Get(k == Kind.MoveLeft ? "pad.laneleft" : "pad.laneright"), 0, 0, x, 6, 84, 70); p.Icon = Ui.Icon(p.Rect, "lane", Ui.Overcast100, k == Kind.MoveRight); p.Icon.rectTransform.Fill(8, 18, 8, 4); }
                signal = 82; looks = 150;
            }
            else
            {
                _wheelPad = Add(r, Kind.Wheel, "", 0, 0, 8, 6, 172, 132); _wheelPad.Face.color = Ui.Fade(Ui.Asphalt900, .22f);
                _wheelArt = Ui.Icon(_wheelPad.Rect, "wheel", Ui.Fade(Ui.Overcast100, .92f)).rectTransform; _wheelArt.At(.5f, .5f, 0, 0, 124, 124); Ui.Box("Top", _wheelArt, Ui.Yellow, "round").rectTransform.At(.5f, 1, 0, -4, 10, 12);
            }
            foreach (var (k, x) in new[] { (Kind.SignalLeft, 8f), (Kind.SignalRight, 96f) }) { var p = Add(r, k, Str.Get("pad.signal"), 0, 0, x, signal, 84, 62); p.Icon = Ui.Box("Arrow", p.Rect, Ui.Overcast100, "arrow"); p.Icon.rectTransform.At(.5f, .5f, 0, 7, 32, 32); p.Icon.rectTransform.localScale = new Vector3(k == Kind.SignalLeft ? 1 : -1, 1, 1); }
            // Pedals, bottom right. The brake is larger and nearer the middle, as in a car.
            _brakePad = Add(r, Kind.Brake, Str.Get("pad.brake"), 1, 0, -80, 6, 104, 138); _brakeFill = Level(_brakePad, Mat.Hex(0xE2574C)); _brakePad.Icon = Ui.Icon(_brakePad.Rect, "brake", Ui.Overcast100); _brakePad.Icon.rectTransform.Fill(12, 24, 12, 8);
            _gasPad = Add(r, Kind.Gas, Str.Get("pad.gas"), 1, 0, -8, 6, 66, 138); _gasFill = Level(_gasPad, Mat.Hex(0x4FB477)); _gasPad.Icon = Ui.Icon(_gasPad.Rect, "gas", Ui.Overcast100); _gasPad.Icon.rectTransform.Fill(0, 24, 0, 8);

            if (!b)
            {
                See(r, "shoulder", false, "pad.lshoulder", 0, 8, looks, 84, 76, Look.LeftSide, Look.LeftShoulder); See(r, "mirror", false, "pad.mirror", 0, 96, looks, 84, 76, Look.LeftMirror);
                See(r, "shoulder", true, "pad.rshoulder", 1, -8, 150, 84, 76, Look.RightSide, Look.RightShoulder); See(r, "mirror", true, "pad.mirror", 1, -96, 150, 84, 76, Look.RightMirror); See(r, "centre", false, "pad.centre", 1, -8, 232, 172, 58, Look.CentreMirror);
            }
            else
            {
                See(r, "shoulder", false, "pad.lshoulder", 1, -96, 150, 84, 68, Look.LeftSide, Look.LeftShoulder); See(r, "shoulder", true, "pad.rshoulder", 1, -8, 150, 84, 68, Look.RightSide, Look.RightShoulder);
                See(r, "mirror", false, "pad.lmirror", 1, -144, 224, 64, 64, Look.LeftMirror); See(r, "centre", false, "pad.cmirror", 1, -76, 224, 64, 64, Look.CentreMirror); See(r, "mirror", true, "pad.rmirror", 1, -8, 224, 64, 64, Look.RightMirror);
            }
        }
        static Image Level(Pad p, Color c)
        {
            var i = Ui.Box("Level", p.Rect, Ui.Fade(c, .75f)); i.pixelsPerUnitMultiplier = 2.6f; i.transform.SetAsFirstSibling(); i.rectTransform.anchorMin = Vector2.zero; i.rectTransform.anchorMax = new Vector2(1, 0); i.rectTransform.offsetMin = i.rectTransform.offsetMax = Vector2.zero; return i;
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
                    case Cue.MoveOver: on = p.Kind == (side == Signal.Left ? Kind.MoveLeft : Kind.MoveRight); break;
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
            _now += dt; _pedalFree += dt; _live.Clear(); foreach (var t in Touch.activeTouches) _live[t.touchId] = t;
            foreach (var p in _pads) if (p.Finger >= 0 && (!_live.TryGetValue(p.Finger, out var t) || t.phase == UnityEngine.InputSystem.TouchPhase.Ended || t.phase == UnityEngine.InputSystem.TouchPhase.Canceled)) Release(p);
            _mine.RemoveWhere(Gone);
            foreach (var kv in _live)
            {
                if (kv.Value.phase == UnityEngine.InputSystem.TouchPhase.Ended || kv.Value.phase == UnityEngine.InputSystem.TouchPhase.Canceled || !_mine.Add(kv.Key)) continue;
                var p = Hit(kv.Value.screenPosition); if (p != null && p.Finger < 0) Press(p, kv.Key, kv.Value.screenPosition);
            }

            var pad = Gamepad.current; var key = Keyboard.current; bool gasDown = _gasPad.Finger >= 0, brakeDown = _brakePad.Finger >= 0; double steer = 0, outGas, outBrake;
            if (Easy)
            {
                if (key != null) { gasDown |= key.wKey.isPressed; brakeDown |= key.sKey.isPressed; if (key.aKey.wasPressedThisFrame) Ask(-1); if (key.dKey.wasPressedThisFrame) Ask(1); }
                if (pad != null) { gasDown |= pad.rightTrigger.ReadValue() > .3f; brakeDown |= pad.leftTrigger.ReadValue() > .3f; if (pad.dpad.left.wasPressedThisFrame) Ask(-1); if (pad.dpad.right.wasPressedThisFrame) Ask(1); }
                outGas = gasDown && !brakeDown ? 1 : 0; outBrake = brakeDown ? 1 : 0;
            }
            else
            {
                bool turning = _wheelPad.Finger >= 0; double raw = 0;
                if (turning) raw = _wheelPad.Raw0 + (_live[_wheelPad.Finger].screenPosition.x - _wheelPad.Start.x) / _scale / 92 * Settings.Sensitivity;
                float stick = pad != null ? pad.leftStick.x.ReadValue() : 0; if (key != null) stick += (key.dKey.isPressed ? .5f : 0) - (key.aKey.isPressed ? .5f : 0); if (!turning && Mathf.Abs(stick) > .06f) { turning = true; raw = stick; }
                // At speed the same thumb movement turns the wheel less, so lane keeping stays calm.
                steer = _wheel.Update(turning, raw, dt) / (1 + 1.4 * System.Math.Pow(_car.Speed / 14, 2));
                if (gasDown || brakeDown)
                {
                    _gas = gasDown ? Depth(_gasPad, _live[_gasPad.Finger].screenPosition) : 0; _brake = brakeDown ? Mathf.Pow(Depth(_brakePad, _live[_brakePad.Finger].screenPosition), 1.5f) : 0; _pedalFree = 0; _pedalsHeld = false;
                }
                // Coasting starts at once. Only a look that follows straight away brings the last pedal back, for up to a second.
                else if (_pedalFree < Handover && _lookPad != null) _pedalsHeld = true;
                bool hold = _pedalsHeld && _lookPad != null && _pedalFree < PedalHold; if (!hold && _pedalFree >= Handover) _pedalsHeld = false; bool pressed = gasDown || brakeDown || hold;
                outGas = pressed ? _gas : 0; outBrake = pressed ? _brake : 0;
                if (pad != null) { outGas = System.Math.Max(outGas, pad.rightTrigger.ReadValue()); outBrake = System.Math.Max(outBrake, pad.leftTrigger.ReadValue()); }
                if (key != null) { if (key.wKey.isPressed) outGas = .5; if (key.sKey.isPressed) outBrake = .45; }
            }
            if (pad != null) { if (pad.leftShoulder.wasPressedThisFrame) Stalk(Signal.Left); if (pad.rightShoulder.wasPressedThisFrame) Stalk(Signal.Right); }
            if (key != null) { if (key.qKey.wasPressedThisFrame) Stalk(Signal.Left); if (key.eKey.wasPressedThisFrame) Stalk(Signal.Right); }

            var look = _lookPad != null ? (_now - _lookPad.Since > HoldAfter ? _lookPad.Hold : _lookPad.Tap) : _now < _lookUntil ? _look : Look.Ahead; if (look == Look.Ahead) look = OtherLook(pad, key);
            if (_stalk != Signal.Off && _car.Signal == Signal.Off && _applied) { _stalk = Signal.Off; _applied = false; }
            Paint(Easy ? 0 : _wheel.Value, outGas, outBrake);
            return new DriverInput { Steer = steer, Gas = outGas, Brake = outBrake, Signal = _stalk, Gear = Gear.D, Look = look };
        }
        bool Gone(int id) => !_live.ContainsKey(id);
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
        void Stalk(Signal s) { _stalk = _stalk == s ? Signal.Off : s; _applied = false; Platform.Tap(); }
        void Ask(int move) { _move = _moved = move; _moveLit = _now + 1.2; Platform.Tap(); }

        void Press(Pad p, int finger, Vector2 at)
        {
            p.Finger = finger; p.Start = at; p.Since = _now;
            if (p.Kind == Kind.Wheel) p.Raw0 = (float)(System.Math.Sign(_wheel.Value) * System.Math.Pow(System.Math.Abs(_wheel.Value), 1 / _wheel.Curve));
            else if (p.Kind == Kind.Look) { _lookPad = p; _lookUntil = 0; }
            else if (p.Kind == Kind.SignalLeft) Stalk(Signal.Left); else if (p.Kind == Kind.SignalRight) Stalk(Signal.Right);
            else if (p.Kind == Kind.MoveLeft) Ask(-1); else if (p.Kind == Kind.MoveRight) Ask(1);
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
            if (_wheelArt) _wheelArt.localRotation = Quaternion.Euler(0, 0, -(float)steer * 150); _gasFill.rectTransform.anchorMax = new Vector2(1, (float)gas); _brakeFill.rectTransform.anchorMax = new Vector2(1, (float)brake);
            foreach (var p in _pads)
            {
                if (p.Kind == Kind.Wheel) continue; bool on = p.Finger >= 0 || p.Kind == Kind.SignalLeft && _stalk == Signal.Left || p.Kind == Kind.SignalRight && _stalk == Signal.Right || _now < _moveLit && p.Kind == (_moved < 0 ? Kind.MoveLeft : Kind.MoveRight);
                bool lit = on && p.Kind >= Kind.Look; p.Face.color = lit ? Ui.Fade(Ui.Yellow, .92f) : p.Ring.enabled ? Ui.Asphalt900 : Ui.Fade(Ui.Asphalt900, .5f); p.Word.color = lit ? Ui.Asphalt900 : Ui.Overcast100; if (p.Icon) p.Icon.color = p.Word.color;
            }
        }
        /// <summary>For the demonstration, show what the driver is doing on the same controls.</summary>
        public void Mimic(in DriverInput u, int move = 0)
        {
            _now += Time.deltaTime; if (move != 0) { _moved = move; _moveLit = _now + 1.5; }
            _stalk = _car.Signal; double e = 1 + 1.4 * System.Math.Pow(_car.Speed / 14, 2); foreach (var p in _pads) if (p.Kind == Kind.Look) p.Finger = u.Look != Look.Ahead && (p.Tap == u.Look || p.Hold == u.Look) ? 0 : -1; Paint(MathG.Clamp(u.Steer * e, -1, 1), u.Gas, u.Brake); foreach (var p in _pads) p.Finger = -1;
        }
    }
}
