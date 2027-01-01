using System;

namespace G2.Core
{
    /// <summary>What the player asks for in easy driving. A pedal is held or not, and a lane change is one press: -1 left, 1 right.</summary>
    public struct EasyInput { public bool Gas, Brake; public int Move; public Signal Signal; public Look Look; }

    /// <summary>
    /// Easy driving. The car follows the route, holds its speed, slows for bends and for the car ahead, and stops at the
    /// line when the brake is held. The player still decides everything a test marks: when to look, signal, stop, go and
    /// change lanes. The result goes through the same car and the same scoring as manual driving.
    /// </summary>
    public sealed class Assist
    {
        const double Comfort = 1.8, Gentle = 1.0, Crawl = 2.5, StopShort = 0.8, ShiftSeconds = 4, SideGrip = 2.2, Pull = 1.7;
        readonly DriveSession _s; readonly Lane _path;
        double _hold, _brakeFor, _from, _to, _shiftAt = -99;

        /// <summary>The last lane change was asked for where there is no lane to move into.</summary>
        public bool Refused { get; private set; }
        public bool Shifting => _s.T - _shiftAt < ShiftSeconds;

        public Assist(DriveSession s)
        {
            _s = s; RouteTask turn = null; foreach (var t in s.Map.Route) if (t.Kind == TaskKind.Turn) { turn = t; break; }
            _path = turn == null ? s.Map.Lane(s.Map.StartLane) : ScriptedDriver.BuildPath(s.Map.Lane(s.Map.Stop(turn.Stop).Lane), s.Map.Lane(turn.Lane), 7.75);
            _hold = s.Car.Speed;
        }

        public DriverInput Drive(in EasyInput e)
        {
            var car = _s.Car; double t = _s.T, v = car.Speed;
            if (e.Move != 0) Refused = !Shift(e.Move);
            double left = _from + (_to - _from) * MathG.SmoothStep((t - _shiftAt) / ShiftSeconds);
            var u = new DriverInput { Steer = ScriptedDriver.SteerAlong(_path, car, left), Gear = Gear.D, Signal = e.Signal, Look = e.Look };

            double want;                                                    // acceleration asked for, m/s²
            if (e.Brake) { _brakeFor += DriveSession.Dt; want = -Braking(car); _hold = Math.Max(0, v); }
            else
            {
                _brakeFor = 0;
                if (e.Gas) { want = Pull; _hold = v; }
                else if (_hold < 0.3) { u.Brake = 0.35; return u; }          // stopped stays stopped until the player says go
                else want = 1.5 * (_hold - v);
            }
            double cap = Math.Min(CurveCap(car), FollowCap(car));
            if (v > cap - 0.3) want = Math.Min(want, MathG.Clamp(2 * (cap - v), -3.5, Pull));
            if (cap < 0.2 && v < 0.2) { u.Brake = 0.35; return u; }

            // Turn the wanted acceleration into pedals, allowing for what the car does by itself.
            double resist = v > 1.9 ? 0.4 + 0.0008 * v * v : 0, creep = v < 1.9 ? 0.9 * (1 - v / 1.9) : 0, need = want + resist - creep;
            if (need > 0) u.Gas = MathG.Clamp(need / (3.2 * MathG.Clamp(1.2 - v / 40, 0.2, 1)), 0, 1); else u.Brake = MathG.Clamp(-need / 8, 0, 1);
            return u;
        }

        /// <summary>How hard to brake. Near a stop line, holding the brake means "stop at the line": slow gently, roll up, stop just behind it.</summary>
        double Braking(Vehicle car)
        {
            double v = car.Speed, room = LineAhead(car) - StopShort, ramp = 1.6 + 2.6 * Math.Min(1, _brakeFor / 1.2);
            if (room > 80) return ramp;
            if (room <= 0.05) return v > 0.05 ? 6 : 1;
            if (v > Math.Sqrt(2 * Comfort * room)) return MathG.Clamp(v * v / (2 * room), Comfort, 7);
            return v > Crawl ? Gentle : 0;
        }

        double LineAhead(Vehicle car)
        {
            double best = double.MaxValue;
            foreach (var stop in _s.Map.Stops)
            {
                var lane = _s.Map.Lane(stop.Lane); var (s, left, h) = lane.Project(car.Front);
                if (Math.Abs(left) > lane.Width / 2 + 0.5 || Math.Abs(MathG.WrapAngle(car.Heading - h)) > 0.6 || s > stop.LineS + 0.3) continue;
                best = Math.Min(best, stop.LineS - s);
            }
            return best;
        }

        double Heading(double s) => (_path.At(s + 0.25) - _path.At(s - 0.25)).Angle;

        /// <summary>The speed that still lets the car take the bends ahead, slowing in good time.</summary>
        double CurveCap(Vehicle car)
        {
            double s = _path.Project(car.Rear).s + Vehicle.Wheelbase, best = double.MaxValue;
            for (double ahead = 0; ahead <= 40; ahead += 2)
            {
                double bend = Math.Abs(MathG.WrapAngle(Heading(s + ahead + 1.5) - Heading(s + ahead - 1.5))) / 3; if (bend < 1e-3) continue;
                best = Math.Min(best, Math.Sqrt(SideGrip / bend + 2 * 1.5 * ahead));
            }
            return best;
        }

        /// <summary>Keeps a gap behind the car ahead in the same lane.</summary>
        double FollowCap(Vehicle car)
        {
            var lane = _s.Map.Locate(car.Centre, car.Heading, 0.5); if (lane == null) return double.MaxValue;
            double me = lane.Project(car.Centre).s, best = double.MaxValue;
            foreach (var a in _s.Traffic.Actors) if (a.Lane == lane && a.S > me) best = Math.Min(best, Math.Max(0, (a.S - me - 8) / 2.5) + a.Speed * 0.5);
            return best;
        }

        bool Shift(int move)
        {
            if (Shifting) return true;
            var car = _s.Car; var lane = _s.Map.Locate(car.Centre, car.Heading, 0.5); if (lane == null) return false;
            Lane to = null; foreach (var l in _s.Map.Lanes) if (l.Road == lane.Road && l.Index == lane.Index - move) to = l;      // lanes count up to the left
            if (to == null) return false;
            _from = _to; _to = _path.Project(to.At(to.Project(car.Centre).s)).left; _shiftAt = _s.T; return true;
        }
    }
}
