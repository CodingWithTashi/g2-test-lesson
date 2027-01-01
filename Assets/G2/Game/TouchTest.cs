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
            Time.captureDeltaTime = 1 / 30f; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; _t = InputSystem.AddDevice<Touchscreen>(); yield return null; Application.targetFrameRate = -1;
            foreach (var c in new[] { _a.Car.Head, _a.Car.Mirrors[0], _a.Car.Mirrors[1], _a.Car.Mirrors[2] }) c.cullingMask = 0;      // only the controls matter here, so skip drawing the street
            foreach (var (manual, b) in new[] { (false, false), (false, true), (true, false), (true, true) })
            {
                Settings.SeenNotice = true; Settings.Manual = manual; Settings.LayoutB = b; Settings.View = 0; _d = _a.Drive(Mode.Alone, 2, Flaw.None, false); var c = _d.Pads; var car = _d.Session.Car; yield return Wait(.5f); Debug.Log("G2 touch " + (manual ? "manual steering, " : "easy driving, ") + (b ? "looks on the right" : "looks on both sides"));
                // The wheel checks let the car wander, so nothing is solid while they run. Crashes have their own test.
                var solid = new System.Collections.Generic.List<Box>(_a.Map.Obstacles); if (manual) _a.Map.Obstacles.Clear();
                if (manual)
                {
                    Check("nothing pressed", _d.Last.Gas == 0 && _d.Last.Brake == 0 && _d.Last.Look == Look.Ahead);
                    Down(1, c.Where("Gas", depth: .7f)); yield return Wait(3); Check("gas follows depth and the car speeds up", _d.Last.Gas > .6 && _d.Last.Gas < .8 && car.SpeedKmh > 15);
                    Down(2, c.Where("Wheel")); yield return Wait(.1f); Move(2, c.Where("Wheel") + Vector2.right * 40 * _a.Scale); yield return Wait(.2f); double s = _d.Last.Steer; Check("thumb right steers right, gas stays", s > .05 && _d.Last.Gas > .6);
                    Move(2, c.Where("Wheel")); yield return Wait(.2f); Check("thumb back to the middle straightens", System.Math.Abs(_d.Last.Steer) < .02);
                    Move(2, c.Where("Wheel") + Vector2.left * 30 * _a.Scale); yield return Wait(.2f); s = _d.Last.Steer; Up(2); yield return Wait(.6f); Check("wheel holds after letting go", s < -.02 && _d.Last.Steer < s * .7); yield return Wait(1.8f); Check("then centres", System.Math.Abs(_d.Last.Steer) < .02);
                    Up(1); yield return Wait(.1f); Check("letting go of gas coasts at once", _d.Last.Gas == 0); Down(1, c.Where("Look", Look.LeftSide)); yield return Wait(.15f); Check("a look brings the gas back", _d.Last.Gas > .6 && _d.Last.Look == Look.LeftSide);
                    yield return Wait(.4f); Check("holding becomes a shoulder check", _d.Last.Look == Look.LeftShoulder); yield return Wait(.8f); Check("gas lets go after one second", _d.Last.Gas == 0); Up(1); yield return Wait(.1f); Check("release looks ahead", _d.Last.Look == Look.Ahead);
                }
                else
                {
                    yield return Wait(1); Check("nothing pressed: the car waits", car.SpeedKmh < .1 && _d.Last.Look == Look.Ahead);
                    Down(1, c.Where("Gas")); yield return Wait(4); Check("holding gas speeds up", car.SpeedKmh > 15); Up(1); yield return Wait(.5f); double v = car.SpeedKmh; yield return Wait(3); Check("letting go holds the speed", System.Math.Abs(car.SpeedKmh - v) < 1.5 && v > 15);
                    Check("the car keeps its own lane", System.Math.Abs(_a.Map.Lane("maple_nb").Project(car.Centre).left) < .2);
                    Down(1, c.Where("Look", Look.LeftSide)); yield return Wait(.15f); Check("a tap looks to the side", _d.Last.Look == Look.LeftSide); yield return Wait(.4f); Check("holding becomes a shoulder check", _d.Last.Look == Look.LeftShoulder); Up(1); yield return Wait(.1f); Check("release looks ahead", _d.Last.Look == Look.Ahead);
                    Down(1, c.Where("MoveLeft")); yield return Wait(.08f); Up(1); yield return Wait(2); Check("no lane change where there is no lane", System.Math.Abs(_a.Map.Lane("maple_nb").Project(car.Centre).left) < .2);
                }
                foreach (var m in new[] { Look.LeftMirror, Look.CentreMirror, Look.RightMirror, Look.RightSide }) { Down(1, c.Where("Look", m)); yield return Wait(.08f); Up(1); yield return Wait(.45f); bool seen = _d.Last.Look == m; yield return Wait(.4f); var g = _d.Session.Looks.All[_d.Session.Looks.All.Count - 1]; Check("tap " + m + " is a counted glance", seen && _d.Last.Look == Look.Ahead && g.Target == m && g.Seen >= _a.Rules.Num("obs.glance_min_s")); }
                Down(1, c.Where("SignalLeft")); yield return Wait(.08f); Up(1); yield return Wait(.2f); Check("signal on", car.Signal == Signal.Left); Down(1, c.Where("SignalLeft")); yield return Wait(.08f); Up(1); yield return Wait(.2f); Check("signal off", car.Signal == Signal.Off);
                Down(1, c.Where("Brake", depth: .8f)); yield return Wait(5); Check("brake stops the car", _d.Last.Brake > .3 && car.SpeedKmh < .2); Up(1); yield return Wait(2);
                if (manual) Check("letting go of the brake creeps", car.SpeedKmh > 2); else Check("and it stays stopped until gas", car.SpeedKmh < .1);
                if (manual) _a.Map.Obstacles.AddRange(solid);
                if (manual || b) continue;

                // One whole easy drive by touch: stop at the line, turn, change lane.
                Time.captureDeltaTime = 1 / 12f; var stop = _a.Map.Stops[0]; var maple = _a.Map.Lane("maple_nb"); double Ahead() => stop.LineS - maple.Project(car.Front).s;
                Down(1, c.Where("Gas")); while (car.SpeedKmh < 36) yield return null; Up(1); while (Ahead() > 60) yield return null;
                Down(2, c.Where("SignalRight")); yield return Wait(.08f); Up(2); Down(1, c.Where("Brake")); float limit = 40; while (car.Speed > .01 && (limit -= Time.deltaTime) > 0) yield return null; Up(1); yield return Wait(.5f);
                Check("holding the brake stops just behind the line (" + Ahead().ToString("F2") + " m)", car.Speed < .01 && Ahead() > .3 && Ahead() < 1.6);
                Down(1, c.Where("Gas")); yield return Wait(12); Up(1); var right = _a.Map.Lane("orchard_eb0"); Check("gas takes the car round the corner into the right lane", System.Math.Abs(right.Project(car.Centre).left) < .3 && right.Project(car.Centre).s > 300);
                Down(2, c.Where("SignalLeft")); yield return Wait(.08f); Up(2); yield return Wait(.5f); Down(2, c.Where("MoveLeft")); yield return Wait(.08f); Up(2); yield return Wait(6); Check("one press of Lane left moves one lane left", System.Math.Abs(_a.Map.Lane("orchard_eb1").Project(car.Centre).left) < .3); Time.captureDeltaTime = 1 / 30f;
            }
            Debug.Log("G2 touch finished, failures: " + _bad); Application.Quit();
        }
    }
}
