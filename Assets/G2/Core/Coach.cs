namespace G2.Core
{
    public enum Cue { None, SlowDown, CentreMirror, SideMirror, Shoulder, Signal, StopAtLine, LookLeft, LookRight, Wait, Go, MoveOver, SignalOff }

    /// <summary>The next thing a good driver would do. Used for prompts while a skill is new, never for scoring.</summary>
    public sealed class Coach
    {
        readonly DriveSession _s; readonly double _min; double _planFrom = -1; int _task = -1; bool _stopped, _moving; double _stoppedAt; Signal _last;
        public Signal Side { get; private set; }
        public Coach(DriveSession s) { _s = s; _min = s.Rules.Num("obs.glance_min_s"); }

        bool Seen(double from, params Look[] at) => _s.Looks.Find(from, _s.T, _min, at) != null;

        public Cue Next()
        {
            var car = _s.Car; var task = _s.Task; double t = _s.T;
            if (_task != _s.Eval.NextTask) { if (_task >= 0) _last = _s.Map.Route[_task].Direction; _task = _s.Eval.NextTask; _planFrom = -1; _stopped = _moving = false; }
            Side = task.Direction;

            var lane = _s.Map.Locate(car.Centre, car.Heading, 0.5);
            if (lane != null && TooFast(lane, car)) return Cue.SlowDown;
            // Only a lane change leaves the signal on. After a turn it cancels itself.
            if (_last != Signal.Off && car.Signal == _last && task.Kind == TaskKind.End) { Side = _last; return Cue.SignalOff; }

            var mirror = Side == Signal.Left ? Look.LeftMirror : Look.RightMirror; var shoulder = Side == Signal.Left ? Look.LeftShoulder : Look.RightShoulder;
            if (task.Kind == TaskKind.Turn)
            {
                var stop = _s.Map.Stop(task.Stop); var approach = _s.Map.Lane(stop.Lane); double d = stop.LineS - approach.Project(car.Front).s;
                if (d > 75 || lane != approach && !_stopped) return Cue.None;
                if (_planFrom < 0) _planFrom = t - 1;
                if (!_stopped)
                {
                    if (d < 6 && car.SpeedKmh < 0.5) { _stopped = true; _stoppedAt = t; }
                    else if (!Seen(_planFrom, Look.CentreMirror, mirror)) return Cue.CentreMirror;
                    else if (!Seen(_planFrom, shoulder)) return Cue.Shoulder;
                    else if (car.Signal != Side) return Cue.Signal;
                    else return Cue.StopAtLine;
                }
                // Looks go stale. After a long wait, look again before moving.
                double fresh = System.Math.Max(_stoppedAt, t - _s.Rules.Num("obs.window_s") + 1);
                if (car.Speed > 1) return Cue.None;
                if (!Seen(fresh, Look.LeftSide, Look.LeftShoulder)) return Cue.LookLeft;
                if (!Seen(fresh, Look.RightSide, Look.RightShoulder)) return Cue.LookRight;
                if (!Seen(fresh, shoulder)) return Cue.Shoulder;
                return _s.Traffic.GapSafe(stop, _s.Rules.Num("gap.safe_s")) ? Cue.Go : Cue.Wait;
            }
            if (task.Kind == TaskKind.LaneChange)
            {
                var to = _s.Map.Lane(task.Lane); double me = to.Project(car.Centre).s;
                if (lane == null || lane.Road != to.Road || me < task.AtS) return Cue.None;
                if (_planFrom < 0) _planFrom = t - 1;
                if (_moving && System.Math.Abs(MathG.WrapAngle(car.Heading - to.Project(car.Centre).heading)) > 0.01) return Cue.MoveOver;
                double fresh = System.Math.Max(_planFrom, t - _s.Rules.Num("obs.window_s") - 1);
                if (!Seen(fresh, mirror, Look.CentreMirror)) return Cue.SideMirror;
                if (car.Signal != Side) return Cue.Signal;
                if (!Seen(System.Math.Max(_planFrom, t - 2.5), shoulder)) return Cue.Shoulder;
                foreach (var a in _s.Traffic.Actors)
                    if (a.Lane == to && a.S > me - 24 - System.Math.Max(0, a.Speed - car.Speed) * 4 && a.S < me + 14) return Cue.Wait;
                _moving = true; return Cue.MoveOver;
            }
            return Cue.None;
        }

        bool TooFast(Lane lane, Vehicle car)
        {
            double s = lane.Project(car.Centre).s, v = car.Speed;
            if (car.SpeedKmh > lane.LimitAt(s).Kmh + 1) return true;
            foreach (var z in lane.Limits)
            {
                double zv = z.Kmh * MathG.Kmh; if (z.FromS <= s || v <= zv) continue;
                if (z.FromS - s < v * 1.5 + (v * v - zv * zv) / (2 * 1.2)) return true;
            }
            return false;
        }
    }
}
