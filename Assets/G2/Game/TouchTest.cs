using System.Collections;
using G2.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace G2.Game
{
    /// <summary>Plays the real drive screen with synthetic fingers, through the same input path a phone uses. Run the desktop copy with -g2touch.</summary>
    public sealed class TouchTest
    {
        readonly App _a; Touchscreen _t; int _bad; DriveScreen _d; readonly Vector2[] _at = new Vector2[4];
        public TouchTest(App a) => _a = a;
        void Send(int finger, Vector2 p, UnityEngine.InputSystem.TouchPhase phase) { InputSystem.QueueStateEvent(_t, new TouchState { touchId = finger, position = p, delta = p - _at[finger], phase = phase, pressure = 1 }); _at[finger] = p; }
        void Down(int f, Vector2 p) { _at[f] = p; Send(f, p, UnityEngine.InputSystem.TouchPhase.Began); }
        void Move(int f, Vector2 p) => Send(f, p, UnityEngine.InputSystem.TouchPhase.Moved);
        void Up(int f) => Send(f, _at[f], UnityEngine.InputSystem.TouchPhase.Ended);
        static WaitForSeconds Wait(float s) => new WaitForSeconds(s);
        void Check(string what, bool ok) { if (!ok) _bad++; Debug.Log($"G2 touch {(ok ? "ok  " : "FAIL")} {what} | steer {_d.Last.Steer:F2} gas {_d.Last.Gas:F2} brake {_d.Last.Brake:F2} look {_d.Last.Look} signal {_d.Last.Signal} speed {_d.Session.Car.SpeedKmh:F0}"); }

        public IEnumerator Run()
        {
            Time.captureDeltaTime = 1 / 30f; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; _t = InputSystem.AddDevice<Touchscreen>(); foreach (var c in new[] { _a.Car.Head, _a.Car.Mirrors[0], _a.Car.Mirrors[1], _a.Car.Mirrors[2] }) c.cullingMask = 0;      // only the controls matter here, so skip drawing the street
            foreach (bool b in new[] { false, true })
            {
                Settings.SeenNotice = true; Settings.LayoutB = b; _d = _a.Drive(Mode.Alone, 2, Flaw.None, false); var c = _d.Pads; yield return Wait(.5f); Debug.Log("G2 touch layout " + (b ? "B" : "A"));
                Check("nothing pressed", _d.Last.Gas == 0 && _d.Last.Brake == 0 && _d.Last.Look == Look.Ahead);
                Down(1, c.Where("Gas", depth: .7f)); yield return Wait(3); Check("gas follows depth and the car speeds up", _d.Last.Gas > .6 && _d.Last.Gas < .8 && _d.Session.Car.SpeedKmh > 15);
                Down(2, c.Where("Wheel")); yield return Wait(.1f); Move(2, c.Where("Wheel") + Vector2.right * 40 * _a.Scale); yield return Wait(.2f); double s = _d.Last.Steer; Check("thumb right steers right, gas stays", s > .05 && _d.Last.Gas > .6);
                Move(2, c.Where("Wheel")); yield return Wait(.2f); Check("thumb back to the middle straightens", System.Math.Abs(_d.Last.Steer) < .02);
                Move(2, c.Where("Wheel") + Vector2.left * 30 * _a.Scale); yield return Wait(.2f); s = _d.Last.Steer; Up(2); yield return Wait(.6f); Check("wheel holds after letting go", s < -.02 && _d.Last.Steer < s * .7); yield return Wait(1.8f); Check("then centres", System.Math.Abs(_d.Last.Steer) < .02);
                Up(1); yield return Wait(.1f); Check("letting go of gas coasts at once", _d.Last.Gas == 0); Down(1, c.Where("Look", Look.LeftSide)); yield return Wait(.15f); Check("a look brings the gas back", _d.Last.Gas > .6 && _d.Last.Look == Look.LeftSide);
                yield return Wait(.4f); Check("holding becomes a shoulder check", _d.Last.Look == Look.LeftShoulder); yield return Wait(.8f); Check("gas lets go after one second", _d.Last.Gas == 0); Up(1); yield return Wait(.1f); Check("release looks ahead", _d.Last.Look == Look.Ahead);
                foreach (var m in new[] { Look.LeftMirror, Look.CentreMirror, Look.RightMirror, Look.RightSide }) { Down(1, c.Where("Look", m)); yield return Wait(.08f); Up(1); yield return Wait(.45f); bool seen = _d.Last.Look == m; yield return Wait(.4f); var g = _d.Session.Looks.All[_d.Session.Looks.All.Count - 1]; Check("tap " + m + " is a counted glance", seen && _d.Last.Look == Look.Ahead && g.Target == m && g.Seen >= _a.Rules.Num("obs.glance_min_s")); }
                Down(1, c.Where("SignalLeft")); yield return Wait(.08f); Up(1); yield return Wait(.2f); Check("signal on", _d.Session.Car.Signal == Signal.Left); Down(1, c.Where("SignalLeft")); yield return Wait(.08f); Up(1); yield return Wait(.2f); Check("signal off", _d.Session.Car.Signal == Signal.Off);
                Down(1, c.Where("Brake", depth: .8f)); yield return Wait(4); Check("brake stops the car", _d.Last.Brake > .5 && _d.Session.Car.SpeedKmh < .2); Up(1); yield return Wait(2); Check("letting go of the brake creeps", _d.Session.Car.SpeedKmh > 2);
            }
            Debug.Log("G2 touch finished, failures: " + _bad); Application.Quit();
        }
    }
}
