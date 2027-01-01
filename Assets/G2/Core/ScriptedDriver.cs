using System;
using System.Collections.Generic;
using System.Linq;

namespace G2.Core
{
    /// <summary>One deliberate mistake each. All off is the perfect driver, which also drives the "See it" demonstrations.</summary>
    [Flags]
    public enum Flaw
    {
        None = 0, RollsStop = 1, RunsStop = 2, StopsPastLine = 4, SkipsShoulderOnLaneChange = 8, SkipsShoulderOnTurn = 16, LateSignalOnTurn = 32,
        LateSignalOnLaneChange = 64, NoSignalOnLaneChange = 128, SpeedsInSchoolZone = 256, TurnsIntoWrongLane = 512, TouchesCurb = 1024, MountsCurb = 2048,
        Hesitates = 4096, LeavesSignalOn = 8192, IgnoresMirrors = 16384, SkipsMirrorBeforeSlowing = 32768, SkipsLookLeft = 65536, QuickTapShoulder = 131072, SpeedsDangerously = 262144
    }

    public sealed class ScriptedDriver
    {
        enum Phase { Approach, Stopped, Turning, Cruise, Prepare, Shift, Settle, Finish }
        readonly DriveSession _s; readonly Flaw _f; readonly Lane _in, _out, _path; readonly StopControl _stop; readonly RouteTask _change;
        readonly Queue<(Look look, double secs)> _eyes = new Queue<(Look, double)>();
        Phase _phase; double _lookUntil = -1, _phaseAt, _nextMirror = 5, _shiftFrom, _signalAt = -1; Look _look; Signal _signal; bool _scanned, _signalled, _checked;

        public ScriptedDriver(DriveSession s, Flaw flaw)
        {
            _s = s; _f = flaw; var turn = s.Map.Route.First(t => t.Kind == TaskKind.Turn);
            _change = s.Map.Route.First(t => t.Kind == TaskKind.LaneChange);
            _stop = s.Map.Stop(turn.Stop); _in = s.Map.Lane(_stop.Lane);
            _out = Has(Flaw.TurnsIntoWrongLane) ? s.Map.Lane(_change.Lane) : s.Map.Lane(turn.Lane);
            _path = BuildPath(_in, _out, 7.75);
        }

        bool Has(Flaw f) => (_f & f) != 0;

        public static Lane BuildPath(Lane a, Lane b, double radius)
        {
            Vec2 a0 = a.Points[a.Points.Length - 2], da = Vec2.FromAngle((a.Points[a.Points.Length - 1] - a0).Angle), db = Vec2.FromAngle((b.Points[1] - b.Points[0]).Angle);
            var corner = a0 + da * ((b.Points[0] - a0).Cross(db) / da.Cross(db));
            double turn = MathG.WrapAngle(db.Angle - da.Angle), tan = radius * Math.Tan(Math.Abs(turn) / 2);
            var pts = a.Points.Take(a.Points.Length - 1).ToList(); Vec2 start = corner - da * tan, centre = start + da.Left * (Math.Sign(turn) * radius);
            for (int i = 0; i <= 16; i++) pts.Add(centre + Vec2.FromAngle(da.Angle - Math.Sign(turn) * Math.PI / 2 + turn * i / 16) * radius);
            pts.Add(b.Points[b.Points.Length - 1]);
            var path = new Lane { Id = "path", Road = "path", Width = 3.5, Points = pts.ToArray() }; path.Build(); return path;
        }

        void Eyes(params (Look, double)[] plan) { foreach (var p in plan) _eyes.Enqueue(p); }
        void Go(Phase p) { _phase = p; _phaseAt = _s.T; }

        public DriverInput Drive()
        {
            double t = _s.T; var car = _s.Car; double front = _in.Project(car.Front).s, d = _stop.LineS - front, outS = _out.Project(car.Centre).s;
            if (t >= _lookUntil && _eyes.Count > 0) { var e = _eyes.Dequeue(); _look = e.look; _lookUntil = t + e.secs; }
            else if (t >= _lookUntil) _look = Look.Ahead;
            bool idle = _eyes.Count == 0 && t >= _lookUntil;
            double left = 0, target = 0, limitA = double.MaxValue;

            switch (_phase)
            {
                case Phase.Approach:
                    target = Limit(_in, front);
                    if (d < 75 && !_scanned)
                    {
                        _scanned = true; _eyes.Clear();
                        if (!Has(Flaw.SkipsMirrorBeforeSlowing)) Eyes((Look.CentreMirror, 0.6));
                        Eyes((Look.RightShoulder, 0.85));
                    }
                    else if (d >= 75) Rhythm(t);
                    double stopAt = Has(Flaw.StopsPastLine) ? -2.5 : 0.8, a = 1.8;
                    double end = Has(Flaw.RunsStop) ? 5.0 : Has(Flaw.RollsStop) ? 2.0 : 0;
                    double v = Math.Sqrt(end * end + 2 * a * Math.Max(0, d - stopAt));
                    if (v < target) { target = v; limitA = -a; }
                    if (_scanned && _eyes.Count == 0 && t >= _lookUntil && !_signalled && (!Has(Flaw.LateSignalOnTurn) || d < 22)) { _signal = _s.Map.Route[0].Direction; _signalled = true; }
                    if (end > 0)
                    {
                        if (d < 14 && !_checked) { _checked = true; Eyes((Look.LeftSide, 0.7), (Look.RightSide, 0.7), (Look.RightShoulder, 0.85)); }
                        if (d < stopAt + 0.2) Go(Phase.Turning);
                    }
                    else if (car.Speed < 0.05 && d < stopAt + 1.5)
                    {
                        Go(Phase.Stopped); _eyes.Clear(); Eyes((Look.Ahead, 0.3));
                        if (!Has(Flaw.SkipsLookLeft)) Eyes((Look.LeftSide, 0.75));
                        Eyes((Look.Ahead, 0.2), (Look.RightSide, 0.75));
                        if (!Has(Flaw.SkipsLookLeft)) Eyes((Look.LeftSide, 0.7));
                        if (!Has(Flaw.SkipsShoulderOnTurn)) Eyes((Look.RightShoulder, 0.85));
                    }
                    break;

                case Phase.Stopped:
                    target = 0;
                    if (!idle) break;
                    if (!_s.Traffic.GapSafe(_stop, _s.Rules.Num("gap.safe_s") + 1)) { Eyes((Look.LeftSide, 0.75), (Look.RightShoulder, 0.85)); break; }
                    if (Has(Flaw.Hesitates) && t - _phaseAt < 9) { if (t - _phaseAt > 7) Eyes((Look.LeftSide, 0.75), (Look.RightSide, 0.75), (Look.RightShoulder, 0.85)); break; }
                    Go(Phase.Turning);
                    break;

                case Phase.Turning:
                    target = Has(Flaw.RunsStop) ? 5.0 : 4.2;
                    if (Math.Abs(MathG.WrapAngle(car.Heading - _out.Project(car.Centre).heading)) < 0.08) { Go(Phase.Cruise); _nextMirror = t + 3; }
                    break;

                case Phase.Cruise:
                    target = Limit(_out, outS); Rhythm(t);
                    if (Has(Flaw.TouchesCurb) || Has(Flaw.MountsCurb)) left = -(Has(Flaw.MountsCurb) ? 1.25 : 0.97) * Math.Sin(Math.PI * MathG.Clamp((t - _phaseAt - 4) / 5, 0, 1));
                    if (_out.Id != _change.Lane && outS > _change.AtS)
                    {
                        Go(Phase.Prepare); _eyes.Clear(); _signalled = false; _checked = false;
                        if (!Has(Flaw.IgnoresMirrors)) Eyes((Look.CentreMirror, 0.6), (Look.LeftMirror, 0.65)); else Eyes((Look.LeftMirror, 0.6));
                    }
                    break;

                case Phase.Prepare:
                    target = Limit(_out, outS);
                    if (!idle) break;
                    if (!_signalled) { _signalled = true; _signalAt = t; if (!Has(Flaw.LateSignalOnLaneChange) && !Has(Flaw.NoSignalOnLaneChange)) _signal = _change.Direction; }
                    if (t - _signalAt < 1.5) break;
                    bool blind = Has(Flaw.SkipsShoulderOnLaneChange) || Has(Flaw.QuickTapShoulder);
                    if (!_checked)
                    {
                        _checked = true;
                        Eyes(blind ? (Has(Flaw.QuickTapShoulder) ? Look.LeftShoulder : Look.Ahead, Has(Flaw.QuickTapShoulder) ? 0.45 : 0.85) : (Look.LeftShoulder, 0.85)); break;
                    }
                    if (!blind && !Clear()) { _checked = false; _signalAt = t; Eyes((Look.CentreMirror, 0.6), (Look.Ahead, 0.6)); break; }
                    if (Has(Flaw.LateSignalOnLaneChange)) _signal = _change.Direction;
                    Go(Phase.Shift); _shiftFrom = t;
                    break;

                case Phase.Shift:
                    target = Limit(_out, outS); left = Side() * MathG.SmoothStep((t - _shiftFrom) / 4);
                    if (t - _shiftFrom > 5) { if (!Has(Flaw.LeavesSignalOn)) _signal = Signal.Off; Go(Phase.Finish); _nextMirror = t + 2; }
                    break;

                case Phase.Finish:
                    target = Limit(_out, outS); left = Side(); Rhythm(t); break;
            }
            return Pedals(car, target, limitA, Steer(car, left));
        }

        double Side() => _s.Map.Lane(_change.Lane).Project(_out.At(300)).left * -1;

        void Rhythm(double t)
        {
            if (t < _nextMirror) return;
            _nextMirror = t + 7; if (!Has(Flaw.IgnoresMirrors)) Eyes((Look.CentreMirror, 0.6));
        }

        bool Clear()
        {
            var lane = _s.Map.Lane(_change.Lane); double me = lane.Project(_s.Car.Centre).s;
            return !_s.Traffic.Actors.Any(a => a.Lane == lane && a.S > me - 24 - Math.Max(0, a.Speed - _s.Car.Speed) * 4 && a.S < me + 14);
        }

        /// <summary>Speed for here, already slowed for a lower limit ahead.</summary>
        double Limit(Lane lane, double s)
        {
            double under = Has(Flaw.SpeedsDangerously) && lane == _out ? -26 : 2, v = double.MaxValue;
            for (int i = 0; i < lane.Limits.Length; i++)
            {
                var z = lane.Limits[i]; if (Has(Flaw.SpeedsInSchoolZone) && z.School) z.Kmh = lane.Limits[0].Kmh;
                double zv = (z.Kmh - under) * MathG.Kmh; bool past = i + 1 < lane.Limits.Length && lane.Limits[i + 1].FromS < s; if (past) continue;
                v = Math.Min(v, z.FromS <= s ? zv : Math.Sqrt(zv * zv + 2 * 1.0 * Math.Max(0, z.FromS - s - 4)));
            }
            var ahead = _s.Traffic.Actors.Where(a => a.Lane == _s.Map.Locate(_s.Car.Centre, _s.Car.Heading, 0.5) && a.S > a.Lane.Project(_s.Car.Centre).s).OrderBy(a => a.S).FirstOrDefault();
            if (ahead != null) v = Math.Min(v, Math.Max(0, (ahead.S - ahead.Lane.Project(_s.Car.Centre).s - 8) / 2.5));
            return v;
        }

        double Steer(Vehicle car, double left) => SteerAlong(_path, car, left);
        /// <summary>Wheel position that follows a path, a given distance to its left.</summary>
        public static double SteerAlong(Lane path, Vehicle car, double left)
        {
            double reach = MathG.Clamp(0.9 * car.Speed, 3.0, 14); var p = path.At(path.Project(car.Rear).s + reach, left) - car.Rear;
            double angle = MathG.WrapAngle(p.Angle - car.Heading);
            return MathG.Clamp(-Math.Atan(2 * Vehicle.Wheelbase * Math.Sin(angle) / p.Length) / 0.61, -1, 1);
        }

        DriverInput Pedals(Vehicle car, double target, double feed, double steer)
        {
            double want = MathG.Clamp((feed < 0 ? feed : 0) + 1.5 * (target - car.Speed), -4, 2.2);
            var u = new DriverInput { Steer = steer, Gear = Gear.D, Signal = _signal, Look = _look };
            if (target < 0.05 || target < 0.6 && car.Speed < 0.6) u.Brake = 0.35;
            else if (want < -0.55 || feed < 0 && want < 0) u.Brake = MathG.Clamp((-want + (car.Speed < 1.9 ? 0.9 * (1 - car.Speed / 1.9) : 0)) / 8, 0, 1);
            else if (want > 0) u.Gas = MathG.Clamp((want + 0.4) / 3.2, 0, 1);
            return u;
        }

        public static ScoreSheet Run(DriveSession s, Flaw flaw, double maxSeconds = 240)
        {
            var d = new ScriptedDriver(s, flaw);
            while (!s.Done && s.T < maxSeconds) s.Step(d.Drive());
            if (!s.Done) throw new TimeoutException("The scripted driver never finished the route.");
            return s.Score();
        }
    }
}
