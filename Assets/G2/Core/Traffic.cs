using System;
using System.Collections.Generic;
using System.Linq;

namespace G2.Core
{
    /// <summary>A car or cyclist that follows one lane.</summary>
    public sealed class Actor
    {
        public string Id = "", Kind = "car"; public Lane Lane; public double S, Left, Speed, Desired, Length = 4.6, Width = 1.8;
        /// <summary>Stay this far ahead (+) or behind (-) of the player for PaceSeconds. Puts something real in the blind spot.</summary>
        public double? PaceOffset; public double PaceSeconds, PaceFromS, SpeedAfterPace = 15;
        public double Accel; public bool BrakingForPlayer;
        public Box Body => new Box(Lane.At(S, Left), Lane.Project(Lane.At(S)).heading, Length, Width);
    }

    /// <summary>Traffic that keeps a gap (intelligent driver model). Fixed step and no random numbers, so every run is identical.</summary>
    public sealed class Traffic
    {
        public readonly List<Actor> Actors = new List<Actor>();
        const double A = 1.5, B = 2.0, Headway = 1.5, MinGap = 2, HardBrake = 8;

        public void Step(Vehicle car, double dt)
        {
            foreach (var a in Actors)
            {
                var (cs, left, h) = a.Lane.Project(car.Centre);
                bool aligned = Math.Abs(MathG.WrapAngle(car.Heading - h)) < 1.2, inLane = Math.Abs(left - a.Left) < (Vehicle.Width + a.Width) / 2 + 0.2;
                double gap = double.MaxValue, lead = a.Desired; bool player = false;
                foreach (var o in Actors)
                    if (o != a && o.Lane == a.Lane && o.S > a.S && o.S - a.S - (o.Length + a.Length) / 2 < gap) { gap = o.S - a.S - (o.Length + a.Length) / 2; lead = o.Speed; }
                double pg = cs - a.S - (Vehicle.Length + a.Length) / 2;
                if (aligned && inLane && cs > a.S && pg < gap) { gap = pg; lead = car.Speed; player = true; }

                double want = a.Desired; bool pacing = false;
                if (a.PaceOffset is double off && a.PaceSeconds > 0 && cs > a.PaceFromS && aligned)
                {
                    double err = cs + off - a.S;
                    want = MathG.Clamp(car.Speed + 0.5 * err, 0, a.SpeedAfterPace + 3);
                    pacing = true; if (Math.Abs(err) < 3 && (a.PaceSeconds -= dt) <= 0) a.Desired = a.SpeedAfterPace;
                }
                double free = pacing ? MathG.Clamp(1.5 * (want - a.Speed), -3, 3) : want > 0.1 ? A * (1 - Math.Pow(a.Speed / want, 4)) : -B;
                if (gap < 200)
                {
                    double s = MinGap + Math.Max(0, a.Speed * Headway + a.Speed * (a.Speed - lead) / (2 * Math.Sqrt(A * B)));
                    free -= A * Math.Pow(s / Math.Max(gap, 0.3), 2);
                }
                a.Accel = MathG.Clamp(free, -HardBrake, A * 2);
                a.BrakingForPlayer = player;
                double next = Math.Max(0, a.Speed + a.Accel * dt);
                a.S += (a.Speed + next) / 2 * dt; a.Speed = next;
            }
        }

        /// <summary>True when nobody reaches the conflict point within the given number of seconds.</summary>
        public bool GapSafe(StopControl stop, double seconds) => Actors.All(a =>
        {
            if (!stop.ConflictLanes.Contains(a.Lane.Id)) return true;
            double d = a.Lane.Project(stop.ConflictPoint).s - a.S;
            return d < -a.Length || d > seconds * Math.Max(a.Speed, 0.1) + a.Length / 2 && d > a.Length;
        });
    }
}
