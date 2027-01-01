using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace G2.Core
{
    public struct LimitZone { public double FromS, Kmh; public bool School; }

    /// <summary>One lane, in its driving direction. Index 0 is the curb lane; higher numbers are further left.</summary>
    public sealed class Lane
    {
        public string Id = "", Road = ""; public int Index; public double Width;
        public Vec2[] Points = new Vec2[0]; public LimitZone[] Limits = new LimitZone[0];
        double[] _s = new double[0];
        public double Length => _s[_s.Length - 1];

        public void Build()
        {
            _s = new double[Points.Length];
            for (int i = 1; i < Points.Length; i++) _s[i] = _s[i - 1] + (Points[i] - Points[i - 1]).Length;
        }

        /// <summary>Distance along the lane, metres left of its centre, and its direction there.</summary>
        public (double s, double left, double heading) Project(Vec2 p)
        {
            double best = double.MaxValue; var r = (0.0, 0.0, 0.0);
            for (int i = 1; i < Points.Length; i++)
            {
                Vec2 a = Points[i - 1], d = Points[i] - a; double len = d.Length; d *= 1 / len;
                double raw = (p - a).Dot(d);
                double lo = i == 1 ? double.MinValue : 0, hi = i == Points.Length - 1 ? double.MaxValue : len;
                double along = MathG.Clamp(raw, lo, hi), dist = (p - (a + d * along)).Length;
                if (dist < best) { best = dist; r = (_s[i - 1] + along, d.Cross(p - a), d.Angle); }
            }
            return r;
        }

        public Vec2 At(double s, double left = 0)
        {
            int i = 1; while (i < Points.Length - 1 && s > _s[i]) i++;
            var d = (Points[i] - Points[i - 1]) * (1 / (_s[i] - _s[i - 1]));
            return Points[i - 1] + d * (s - _s[i - 1]) + d.Left * left;
        }

        public LimitZone LimitAt(double s) => Limits.Last(z => z.FromS <= s || z.FromS == Limits[0].FromS);
    }

    /// <summary>A raised area with rounded corners: sidewalk, island or lawn.</summary>
    public struct CurbBlock
    {
        public double X0, Y0, X1, Y1, Radius;
        /// <summary>Metres from the curb face. Negative means past it.</summary>
        public double Clearance(Vec2 p)
        {
            double qx = Math.Abs(p.X - (X0 + X1) / 2) - ((X1 - X0) / 2 - Radius), qy = Math.Abs(p.Y - (Y0 + Y1) / 2) - ((Y1 - Y0) / 2 - Radius);
            double ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
            return Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - Radius;
        }
    }

    public sealed class StopControl
    {
        public string Id = "", Lane = ""; public double LineS, EnterS;
        /// <summary>Lanes whose traffic the driver must wait for, and where the car will join or cross them.</summary>
        public string[] ConflictLanes = new string[0]; public Vec2 ConflictPoint;
    }

    public enum TaskKind { Turn, LaneChange, End }

    public sealed class RouteTask
    {
        public TaskKind Kind; public Signal Direction; public string Stop = "", Lane = "", Say = ""; public double AtS;
    }

    public sealed class RoadMap
    {
        public readonly List<Lane> Lanes = new List<Lane>();
        public readonly List<CurbBlock> Curbs = new List<CurbBlock>();
        public readonly List<StopControl> Stops = new List<StopControl>();
        /// <summary>Solid things beside the road: houses, trees, poles and parked cars. Touching one ends the drive.</summary>
        public readonly List<Box> Obstacles = new List<Box>();
        public readonly List<RouteTask> Route = new List<RouteTask>();
        public string StartLane = ""; public double StartS;

        public Lane Lane(string id) => Lanes.First(l => l.Id == id);
        public StopControl Stop(string id) => Stops.First(s => s.Id == id);
        public double CurbClearance(Vec2 p) { double best = double.MaxValue; for (int i = 0; i < Curbs.Count; i++) best = Math.Min(best, Curbs[i].Clearance(p)); return best; }

        /// <summary>The lane under a point whose direction is within <paramref name="maxAngle"/> of the heading.</summary>
        public Lane Locate(Vec2 p, double heading, double maxAngle)
        {
            Lane best = null; double off = double.MaxValue;
            foreach (var l in Lanes)
            {
                var (s, left, h) = l.Project(p);
                if (s < 0 || s > l.Length || Math.Abs(left) > l.Width / 2 || Math.Abs(MathG.WrapAngle(heading - h)) > maxAngle) continue;
                if (Math.Abs(left) < off) { off = Math.Abs(left); best = l; }
            }
            return best;
        }

        public static RoadMap Parse(string json)
        {
            var o = JObject.Parse(json); var m = new RoadMap();
            Vec2 P(JToken t) => new Vec2((double)t[0], (double)t[1]);
            foreach (var l in o["lanes"])
            {
                var lane = new Lane
                {
                    Id = (string)l["id"], Road = (string)l["road"], Index = (int)l["index"], Width = (double)l["width"],
                    Points = l["points"].Select(P).ToArray(),
                    Limits = l["limits"].Select(z => new LimitZone { FromS = (double)z["from_s"], Kmh = (double)z["kmh"], School = (bool?)z["school"] ?? false }).ToArray()
                };
                lane.Build(); m.Lanes.Add(lane);
            }
            foreach (var c in o["curbs"])
                m.Curbs.Add(new CurbBlock { X0 = (double)c["box"][0], Y0 = (double)c["box"][1], X1 = (double)c["box"][2], Y1 = (double)c["box"][3], Radius = (double)c["radius"] });
            foreach (var s in o["stops"])
                m.Stops.Add(new StopControl { Id = (string)s["id"], Lane = (string)s["lane"], LineS = (double)s["line_s"], EnterS = (double)s["enter_s"], ConflictLanes = s["conflict_lanes"].Select(x => (string)x).ToArray(), ConflictPoint = P(s["conflict_point"]) });
            foreach (var t in o["route"])
                m.Route.Add(new RouteTask
                {
                    Kind = (TaskKind)Enum.Parse(typeof(TaskKind), (string)t["kind"], true),
                    Direction = (string)t["direction"] == "left" ? Signal.Left : (string)t["direction"] == "right" ? Signal.Right : Signal.Off,
                    Stop = (string)t["stop"] ?? "", Lane = (string)t["lane"] ?? "", Say = (string)t["say"] ?? "", AtS = (double?)t["at_s"] ?? 0
                });
            if (o["obstacles"] != null) foreach (var b in o["obstacles"]) m.Obstacles.Add(new Box(P(b["at"]), (double?)b["heading"] ?? 0, (double)b["length"], (double)b["width"]));
            m.StartLane = (string)o["start"]["lane"]; m.StartS = (double)o["start"]["s"];
            return m;
        }
    }
}
