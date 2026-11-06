using System;

namespace Alhaq.Core
{
    /// <summary>
    /// Double-precision 2D vector in board units. The board is 390 units wide with y pointing down,
    /// the same space the concept art and the Python prototype use.
    /// </summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly double X;
        public readonly double Y;

        public Vec2(double x, double y) { X = x; Y = y; }

        public static readonly Vec2 Zero = new Vec2(0, 0);

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator -(Vec2 a) => new Vec2(-a.X, -a.Y);
        public static Vec2 operator *(Vec2 a, double k) => new Vec2(a.X * k, a.Y * k);
        public static Vec2 operator *(double k, Vec2 a) => new Vec2(a.X * k, a.Y * k);

        public double Dot(Vec2 b) => X * b.X + Y * b.Y;
        public double Cross(Vec2 b) => X * b.Y - Y * b.X;
        public double LengthSq => X * X + Y * Y;
        public double Length => Math.Sqrt(X * X + Y * Y);

        public Vec2 Normalized
        {
            get
            {
                double l = Length;
                return l > 1e-12 ? new Vec2(X / l, Y / l) : Zero;
            }
        }

        /// <summary>Angle in degrees; 0 = right, -90 = up (y points down).</summary>
        public double AngleDeg => Math.Atan2(Y, X) * 180.0 / Math.PI;

        public static Vec2 FromAngleDeg(double deg)
        {
            double a = deg * Math.PI / 180.0;
            return new Vec2(Math.Cos(a), Math.Sin(a));
        }

        public Vec2 Rotated(double deg)
        {
            double a = deg * Math.PI / 180.0, c = Math.Cos(a), s = Math.Sin(a);
            return new Vec2(X * c - Y * s, X * s + Y * c);
        }

        /// <summary>Mirror reflection of a direction off a surface with unit normal n.</summary>
        public Vec2 Reflect(Vec2 n)
        {
            double d = Dot(n);
            return new Vec2(X - 2 * d * n.X, Y - 2 * d * n.Y);
        }

        public bool Equals(Vec2 o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is Vec2 v && Equals(v);
        public override int GetHashCode() => (X.GetHashCode() * 397) ^ Y.GetHashCode();
        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }
}
