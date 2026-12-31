using System.Collections.Generic;
using System.Linq;

namespace G2.Core
{
    /// <summary>The game's own scoring. DriveTest does not publish its pass mark.</summary>
    public sealed class ScoreSheet
    {
        public readonly IReadOnlyList<Fault> Faults; public readonly bool Passed;
        public int Critical => Count(Severity.Critical); public int Major => Count(Severity.Major); public int Minor => Count(Severity.Minor);
        int Count(Severity s) => Faults.Count(f => f.Def.Severity == s);

        public ScoreSheet(IReadOnlyList<Fault> faults, RuleSet rules)
        {
            Faults = faults;
            Passed = Critical == 0 && Major <= rules.Num("mock.max_major") && Minor <= rules.Num("mock.max_minor");
        }

        /// <summary>The most serious mistakes, one entry per kind, the earliest first within a level.</summary>
        public List<Fault> TopFixes(int n = 3) => Faults
            .GroupBy(f => (f.Code, f.Side)).Select(g => (f: g.First(), n: g.Count()))
            .OrderByDescending(x => x.f.Def.Severity).ThenByDescending(x => x.n).ThenBy(x => x.f.T).Take(n).Select(x => x.f).ToList();
    }

    public struct ReplayFrame
    {
        public double T, X, Y, Heading, Speed, Steer; public Look Look; public bool LookSettled; public Signal Signal; public bool BrakeLights;
        public (double x, double y, double heading)[] Actors;
    }

    /// <summary>Everything that happens in one drive. The Unity scene and the tests both run this.</summary>
    public sealed class DriveSession
    {
        public const double Dt = 0.02;
        const int ReplayEvery = 2;
        public readonly RoadMap Map; public readonly RuleSet Rules; public readonly Vehicle Car;
        public readonly Traffic Traffic = new Traffic(); public readonly GlanceLog Looks = new GlanceLog(); public readonly Evaluator Eval;
        public readonly List<ReplayFrame> Replay = new List<ReplayFrame>();
        int _tick;

        public DriveSession(RoadMap map, RuleSet rules)
        {
            Map = map; Rules = rules; var lane = map.Lane(map.StartLane);
            Car = new Vehicle(lane.At(map.StartS), lane.Project(lane.At(map.StartS)).heading); Eval = new Evaluator(map, rules);
        }

        public double T => _tick * Dt;
        public RouteTask Task => Map.Route[System.Math.Min(Eval.NextTask, Map.Route.Count - 1)];
        public bool Done
        {
            get
            {
                if (Eval.Ended) return true;
                var end = Map.Route[Map.Route.Count - 1]; var lane = Map.Lane(end.Lane);
                return Map.Locate(Car.Centre, Car.Heading, 0.5)?.Road == lane.Road && lane.Project(Car.Centre).s >= end.AtS;
            }
        }

        public void Step(in DriverInput u)
        {
            Car.Step(u, Dt); Traffic.Step(Car, Dt); _tick++;
            Looks.Step(u.Look, T); Eval.Step(T, Dt, Car, u, Looks, Traffic);
            if (_tick % ReplayEvery != 0) return;
            Replay.Add(new ReplayFrame
            {
                T = T, X = Car.Rear.X, Y = Car.Rear.Y, Heading = Car.Heading, Speed = Car.Speed, Steer = Car.Steer, Look = u.Look, LookSettled = Looks.Settled(T),
                Signal = Car.Signal, BrakeLights = Car.BrakeLights, Actors = Traffic.Actors.Select(a => { var b = a.Body; return (b.Centre.X, b.Centre.Y, b.Heading); }).ToArray()
            });
        }

        /// <summary>The seconds around a mistake, for the debrief.</summary>
        public List<ReplayFrame> Clip(Fault f, double seconds = 10) => Replay.Where(r => r.T >= f.T - seconds * 0.7 && r.T <= f.T + seconds * 0.3).ToList();
        public ScoreSheet Score() => new ScoreSheet(Eval.Finish(), Rules);
    }
}
