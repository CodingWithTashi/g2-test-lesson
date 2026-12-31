using System;

namespace G2.Core
{
    /// <summary>Metres. X east, Y north. Angles are radians, counter-clockwise from +X.</summary>
    public readonly struct Vec2
    {
        public readonly double X, Y;
        public Vec2(double x, double y) { X = x; Y = y; }
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, double k) => new Vec2(a.X * k, a.Y * k);
        public double Dot(Vec2 b) => X * b.X + Y * b.Y;
        public double Cross(Vec2 b) => X * b.Y - Y * b.X;
        public double Length => Math.Sqrt(X * X + Y * Y);
        public double Angle => Math.Atan2(Y, X);
        public Vec2 Left => new Vec2(-Y, X);
        public static Vec2 FromAngle(double a) => new Vec2(Math.Cos(a), Math.Sin(a));
    }

    public static class MathG
    {
        public const double Kmh = 1 / 3.6;
        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;
        public static double Toward(double v, double target, double step) =>
            Math.Abs(target - v) <= step ? target : v + Math.Sign(target - v) * step;
        public static double WrapAngle(double a)
        {
            while (a > Math.PI) a -= 2 * Math.PI;
            while (a < -Math.PI) a += 2 * Math.PI;
            return a;
        }
        public static double SmoothStep(double t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    }

    /// <summary>A rectangle on the ground: a car, a bike or a person.</summary>
    public readonly struct Box
    {
        public readonly Vec2 Centre; public readonly double Heading, HalfLength, HalfWidth;
        public Box(Vec2 c, double heading, double length, double width) { Centre = c; Heading = heading; HalfLength = length / 2; HalfWidth = width / 2; }

        public bool Overlaps(in Box o)
        {
            var d = o.Centre - Centre;
            Vec2 a = Vec2.FromAngle(Heading), b = Vec2.FromAngle(o.Heading);
            return !Separated(a, d, this, o) && !Separated(a.Left, d, this, o) && !Separated(b, d, this, o) && !Separated(b.Left, d, this, o);
        }
        static bool Separated(Vec2 axis, Vec2 d, in Box p, in Box q) => Math.Abs(d.Dot(axis)) > p.Reach(axis) + q.Reach(axis);
        double Reach(Vec2 axis)
        {
            var f = Vec2.FromAngle(Heading);
            return HalfLength * Math.Abs(f.Dot(axis)) + HalfWidth * Math.Abs(f.Left.Dot(axis));
        }
    }
}
