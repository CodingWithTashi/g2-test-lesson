using System;
using System.Collections.Generic;
using System.Linq;

namespace G2.Core
{
    public sealed class Fault
    {
        public FaultDef Def; public double T; public string Event = "";
        public Signal Side; public Look Want = Look.Ahead; public double SpeedKmh, LimitKmh; public bool School;
        /// <summary>Smaller mistakes that led to this one. They are explained, not counted again.</summary>
        public readonly List<Fault> Causes = new List<Fault>();
        public string Code => Def.Code;
        public override string ToString() => Code + (Side == Signal.Off ? "" : ":" + Side.ToString().ToLowerInvariant()) + (Causes.Count > 0 ? "<-" + string.Join("+", Causes.Select(c => c.Code)) : "");
    }

    /// <summary>
    /// Watches a drive and records mistakes. It reads only the car, the eyes and the traffic, so a person and a
    /// scripted driver are judged by exactly the same code.
    /// </summary>
    public sealed class Evaluator
    {
        sealed class Span { public string Id; public double Start, End; }
        sealed class StopWatch { public StopControl Stop; public double MinSpeed = 99, Waited, SlowAt = -1, GoAt = -1; public bool Good, Past, Still, Hesitated, Entered; }

        readonly RoadMap _map; readonly RuleSet _r;
        readonly double _min, _window, _grace;
        readonly List<Fault> _faults = new List<Fault>(); readonly List<Span> _spans = new List<Span>();
        readonly Dictionary<string, StopWatch> _stops = new Dictionary<string, StopWatch>();
        readonly Queue<(double t, double left)> _drift = new Queue<(double, double)>();
        Signal _signal; double _signalSince;
        Lane _lane; int _changes; double _handledOnset = -99;
        RouteTask _turn; double _turnAligned = -1; string _turnEvent = "";
        Signal _cancelSide; double _cancelFrom = -1; string _cancelEvent = "";
        double _overFor, _mirrorFor, _wrongFor, _curbDepth; Fault _speeding; bool _curbOpen; double _curbT; bool _collided;
        readonly HashSet<string> _forced = new HashSet<string>();

        public bool Ended => _collided;
        public int NextTask { get; private set; }

        public Evaluator(RoadMap map, RuleSet rules)
        {
            _map = map; _r = rules;
            _min = rules.Num("obs.glance_min_s"); _window = rules.Num("obs.window_s"); _grace = rules.Num("obs.after_start_grace_s");
            foreach (var s in map.Stops) _stops[s.Id] = new StopWatch { Stop = s };
        }

        Fault Add(string code, double t, string ev, Signal side = Signal.Off, Look want = Look.Ahead)
        {
            var f = new Fault { Def = _r.Fault(code), T = t, Event = ev, Side = side, Want = want };
            _faults.Add(f); return f;
        }

        static Look Mirror(Signal s) => s == Signal.Left ? Look.LeftMirror : Look.RightMirror;
        static Look Shoulder(Signal s) => s == Signal.Left ? Look.LeftShoulder : Look.RightShoulder;

        public void Step(double t, double dt, Vehicle car, in DriverInput u, GlanceLog looks, Traffic traffic)
        {
            if (_collided) return;
            if (car.Signal != _signal) { _signal = car.Signal; _signalSince = t; }
            var lane = _map.Locate(car.Centre, car.Heading, 0.44);
            foreach (var w in _stops.Values) StepStop(w, t, dt, car, u, looks, traffic);
            StepTurn(t, car, lane);
            StepLaneChange(t, car, lane, looks);
            StepSignalCancel(t, car);
            StepSpeed(t, dt, car);
            StepMirrors(t, dt, car, looks);
            StepCurb(t, car);
            StepWrongSide(t, dt, car);
            StepSafety(t, car, looks, traffic);
        }

        void StepStop(StopWatch w, double t, double dt, Vehicle car, in DriverInput u, GlanceLog looks, Traffic traffic)
        {
            if (w.Entered) return;
            var lane = _map.Lane(w.Stop.Lane);
            var (s, left, h) = lane.Project(car.Front);
            if (Math.Abs(left) > lane.Width || Math.Abs(MathG.WrapAngle(car.Heading - h)) > 1.0) return;
            double d = w.Stop.LineS - s; if (d > 90) return;
            bool braking = u.Brake > 0.05 || car.Accel < -0.6;
            if (w.SlowAt < 0 && braking && car.Speed > 2) w.SlowAt = t;

            bool still = car.SpeedKmh < _r.Num("stop.full_speed_kmh");
            if (d < _r.Num("stop.early_max_m"))
            {
                w.MinSpeed = Math.Min(w.MinSpeed, car.SpeedKmh);
                if (still) { if (d >= -0.1) w.Good = true; else w.Past = true; }
                if (w.Still && !still) w.GoAt = t;
                w.Still = still;
                w.Waited = still && w.Good && traffic.GapSafe(w.Stop, _r.Num("gap.safe_s")) ? w.Waited + dt : 0;
                if (w.Waited > _r.Num("start.go_within_s") && !w.Hesitated) { w.Hesitated = true; Add("hesitation", t, "stop:" + w.Stop.Id); }
            }
            if (s < w.Stop.EnterS) return;

            w.Entered = true;
            string ev = "stop:" + w.Stop.Id;
            if (!w.Good)
            {
                if (w.Past) Add("stop_past_line", t, ev);
                else Add(w.MinSpeed > _r.Num("stop.run_speed_kmh") ? "ran_stop" : "rolling_stop", t, ev).SpeedKmh = w.MinSpeed;
            }
            var task = NextTask < _map.Route.Count ? _map.Route[NextTask] : null;
            if (task == null || task.Kind != TaskKind.Turn || task.Stop != w.Stop.Id) return;

            _turn = task; _turnAligned = -1; _turnEvent = "turn:" + w.Stop.Id;
            _spans.Add(new Span { Id = _turnEvent, Start = t, End = double.MaxValue });
            var side = task.Direction; double slow = w.SlowAt < 0 ? t : w.SlowAt, go = w.GoAt < 0 ? t : w.GoAt;
            if (_signal != side) Add("no_signal", t, _turnEvent, side);
            else if (_signalSince > slow + _grace) Add("late_signal", _signalSince, _turnEvent, side);
            if (looks.Find(slow - _window, slow + _grace, _min, Look.CentreMirror, Mirror(side)) == null) Add("missed_mirror", slow, _turnEvent, side, Look.CentreMirror);
            if (looks.Find(go - _window, t + _grace, _min, Shoulder(side)) == null) Add("missed_shoulder", go, _turnEvent, side, Shoulder(side));
            if (looks.Find(go - _window, t, _min, Look.LeftSide, Look.LeftShoulder) == null) Add("missed_look", go, _turnEvent, Signal.Left, Look.LeftSide);
            else if (looks.Find(go - _window, t, _min, Look.RightSide, Look.RightShoulder) == null) Add("missed_look", go, _turnEvent, Signal.Right, Look.RightSide);
        }

        void StepTurn(double t, Vehicle car, Lane lane)
        {
            if (_turn == null) return;
            var target = _map.Lane(_turn.Lane);
            var on = _map.Locate(car.Centre, car.Heading, 0.17);
            if (on == null || on.Road != target.Road) { _turnAligned = -1; return; }
            if (_turnAligned < 0) _turnAligned = t;
            if (t - _turnAligned < 1) return;
            if (on.Index != target.Index) Add("wrong_lane", t, _turnEvent, _turn.Direction);
            _spans.Last(s => s.Id == _turnEvent).End = t;
            WatchSignal(_turn.Direction, t, _turnEvent);
            _turn = null; _lane = lane; NextTask++;
        }

        void StepLaneChange(double t, Vehicle car, Lane lane, GlanceLog looks)
        {
            if (_turn != null || lane == null) { _lane = _turn != null ? null : _lane; _drift.Clear(); return; }
            double left = car.Speed * Math.Sin(MathG.WrapAngle(car.Heading - lane.Project(car.Centre).heading));
            _drift.Enqueue((t, left)); while (t - _drift.Peek().t > 12) _drift.Dequeue();
            if (_lane != null && _lane != lane && _lane.Road == lane.Road)
            {
                var side = lane.Index > _lane.Index ? Signal.Left : Signal.Right;
                string ev = JudgeLaneChange(t, side, looks);
                WatchSignal(side, t, ev);
                var task = NextTask < _map.Route.Count ? _map.Route[NextTask] : null;
                if (task != null && task.Kind == TaskKind.LaneChange && task.Lane == lane.Id) NextTask++;
            }
            _lane = lane;
        }

        string JudgeLaneChange(double t, Signal side, GlanceLog looks)
        {
            double limit = _r.Num("lane.drift_start_mps"), onset = t;
            foreach (var (time, left) in _drift.Reverse()) { if (-left * (int)side < limit) break; onset = time; }
            if (Math.Abs(onset - _handledOnset) < 0.5) { _spans[_spans.Count - 1].End = t; return _spans[_spans.Count - 1].Id; }
            _handledOnset = onset;
            string ev = "lane_change:" + ++_changes;
            _spans.Add(new Span { Id = ev, Start = onset, End = t });
            double lead = _r.Num("lane.signal_lead_s");
            if (_signal != side) Add("no_signal", onset, ev, side);
            else if (_signalSince > onset - lead) Add("late_signal", _signalSince, ev, side);
            if (looks.Find(onset - _window - lead, onset, _min, Look.CentreMirror, Mirror(side)) == null) Add("missed_mirror", onset, ev, side, Mirror(side));
            if (looks.Find(onset - _window, onset + _grace, _min, Shoulder(side)) == null) Add("missed_shoulder", onset, ev, side, Shoulder(side));
            return ev;
        }

        void WatchSignal(Signal side, double t, string ev) { _cancelSide = side; _cancelFrom = t; _cancelEvent = ev; }

        void StepSignalCancel(double t, Vehicle car)
        {
            if (_cancelFrom < 0) return;
            if (car.Signal != _cancelSide) { _cancelFrom = -1; return; }
            if (t - _cancelFrom < _r.Num("lane.signal_cancel_s")) return;
            Add("signal_left_on", t, _cancelEvent, _cancelSide); _cancelFrom = -1;
        }

        void StepSpeed(double t, double dt, Vehicle car)
        {
            var lane = _map.Locate(car.Centre, car.Heading, 1.05); if (lane == null) return;
            var zone = lane.LimitAt(lane.Project(car.Centre).s); double over = car.SpeedKmh - zone.Kmh;
            if (over <= 0) { _overFor = 0; _speeding = null; return; }
            _overFor = over > _r.Num("speed.over_kmh") ? _overFor + dt : 0;
            if (_speeding == null && _overFor > _r.Num("speed.over_hold_s"))
            {
                _speeding = Add("over_limit", t, "speed:" + t.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
                _speeding.LimitKmh = zone.Kmh; _speeding.School = zone.School;
            }
            if (_speeding == null) return;
            if (car.SpeedKmh > _speeding.SpeedKmh) _speeding.SpeedKmh = car.SpeedKmh;
            if (over > _r.Num("speed.dangerous_over_kmh")) _speeding.Def = _r.Fault("dangerous_speed");
        }

        void StepMirrors(double t, double dt, Vehicle car, GlanceLog looks)
        {
            if (car.SpeedKmh < 20 || looks.Find(t - dt, t, 0, Look.LeftMirror, Look.CentreMirror, Look.RightMirror) is Glance g && g.Seen >= _min) { _mirrorFor = 0; return; }
            if ((_mirrorFor += dt) < _r.High("scan.mirror_interval_s") + _r.Num("scan.mirror_tolerance_s")) return;
            Add("mirror_rhythm", t, "mirrors", Signal.Off, Look.CentreMirror); _mirrorFor = 0;
        }

        void StepCurb(double t, Vehicle car)
        {
            double c = double.MaxValue; for (int i = 0; i < 4; i++) c = Math.Min(c, _map.CurbClearance(car.Wheel(i)));
            if (c < 0) { if (!_curbOpen) { _curbOpen = true; _curbT = t; _curbDepth = 0; } _curbDepth = Math.Max(_curbDepth, -c); }
            else if (_curbOpen && c > 0.05) CloseCurb();
        }
        void CloseCurb()
        {
            if (!_curbOpen) return; _curbOpen = false;
            Add(_curbDepth > _r.Num("curb.mount_depth_m") ? "curb_mount" : "curb_touch", _curbT, "curb");
        }

        void StepWrongSide(double t, double dt, Vehicle car)
        {
            bool wrong = car.Speed > 1 && _turn == null && _map.Locate(car.Centre, car.Heading, 1.05) == null && _map.Locate(car.Centre, car.Heading + Math.PI, 0.5) != null;
            double before = _wrongFor; _wrongFor = wrong ? _wrongFor + dt : 0;
            if (before < 0.7 && _wrongFor >= 0.7) Add("wrong_side", t, "wrong_side");
        }

        void StepSafety(double t, Vehicle car, GlanceLog looks, Traffic traffic)
        {
            var body = car.Body;
            foreach (var o in _map.Obstacles)
            {
                var d = o.Centre - body.Centre; double reach = o.HalfLength + o.HalfWidth + 3.5; if (d.X * d.X + d.Y * d.Y > reach * reach || !o.Overlaps(body)) continue;
                Add("hit_object", t, "crash"); _collided = true; return;
            }
            foreach (var a in traffic.Actors)
            {
                if (a.Body.Overlaps(car.Body)) { JudgeDrift(t, looks); Add("collision", t, "safety"); _collided = true; return; }
                if (!a.BrakingForPlayer || a.Accel > -_r.Num("traffic.forced_brake_mps2")) continue;
                // Only the player's own move into the lane counts, not a normal stop ahead of someone.
                JudgeDrift(t, looks);
                var span = _spans.LastOrDefault(s => t >= s.Start && t <= s.End + 4);
                if (span != null && _forced.Add(span.Id)) Add("forced_brake", t, "safety");
            }
        }
        void JudgeDrift(double t, GlanceLog looks)
        {
            if (_turn != null || _drift.Count == 0) return;
            double left = _drift.Last().left;
            if (Math.Abs(left) > _r.Num("lane.drift_start_mps")) JudgeLaneChange(t, left > 0 ? Signal.Left : Signal.Right, looks);
        }

        static void AddCause(Fault f, Fault c) { if (!f.Causes.Any(x => x.Code == c.Code && x.Side == c.Side)) f.Causes.Add(c); }

        /// <summary>
        /// The final list. A smaller mistake that led to a crash or a forced brake becomes its cause, and one
        /// moment produces one critical mistake at most, so nothing is counted twice.
        /// </summary>
        public List<Fault> Finish()
        {
            CloseCurb();
            var list = _faults.OrderBy(f => f.T).ToList(); var used = new Dictionary<string, Fault>();
            foreach (var f in list.Where(f => f.Event == "safety").ToList())
            {
                var span = _spans.LastOrDefault(s => f.T >= s.Start && f.T <= s.End + 4); if (span == null) continue;
                if (used.TryGetValue(span.Id, out var first))
                {
                    if (f.Code != "collision") { list.Remove(f); continue; }
                    list.Remove(first); foreach (var c in first.Causes) AddCause(f, c); f.Side = first.Side;
                }
                used[span.Id] = f;
                foreach (var c in list.Where(x => x.Event == span.Id).ToList()) { AddCause(f, c); list.Remove(c); if (f.Side == Signal.Off) f.Side = c.Side; }
            }
            return list;
        }
    }
}
