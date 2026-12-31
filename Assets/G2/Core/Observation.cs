using System;
using System.Collections.Generic;

namespace G2.Core
{
    public enum Look { Ahead, LeftMirror, CentreMirror, RightMirror, LeftSide, RightSide, LeftShoulder, RightShoulder, RearWindow }

    public sealed class Glance
    {
        public Look Target; public double Start, End;
        /// <summary>Time the eyes were settled on the target. Turning the head does not count.</summary>
        public double Seen;
    }

    /// <summary>Turns head movement into glances: what was looked at, when, and for how long it could be seen.</summary>
    public sealed class GlanceLog
    {
        public static double TravelSeconds(Look t) =>
            t == Look.Ahead ? 0 : t <= Look.RightMirror ? 0.12 : t <= Look.RightSide ? 0.25 : 0.35;

        public readonly List<Glance> All = new List<Glance>();
        Glance _now;

        public Look Current => _now?.Target ?? Look.Ahead;
        public bool Settled(double t) => _now == null || t - _now.Start >= TravelSeconds(_now.Target);

        public void Step(Look target, double t)
        {
            if (target != Current)
            {
                _now = target == Look.Ahead ? null : new Glance { Target = target, Start = t, End = t };
                if (_now != null) All.Add(_now);
            }
            if (_now == null) return;
            _now.End = t;
            _now.Seen = Math.Max(0, t - _now.Start - TravelSeconds(_now.Target));
        }

        /// <summary>Latest glance at one of the targets, seen for at least <paramref name="min"/> seconds inside the window.</summary>
        public Glance Find(double from, double to, double min, params Look[] targets)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var g = All[i];
                if (g.End < from) break;
                if (Array.IndexOf(targets, g.Target) < 0) continue;
                double a = Math.Max(from, g.Start + TravelSeconds(g.Target)), b = Math.Min(to, g.End);
                if (b - a >= min - 1e-6) return g;
            }
            return null;
        }
    }
}
