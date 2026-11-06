using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    public enum BlockShape { Square, Circle, Hex, TriTL, TriTR, TriBL, TriBR }

    /// <summary>Colour band by strength (Port Plan: honey 1-9, apricot 10-19, red 20-29, رطب 30-39, Ajwa 40+, gold = bonus).</summary>
    public enum Tier { Honey, Apricot, Ruby, Cocoa, Ajwa, Gold }

    /// <summary>
    /// One date block in a 46 x 46 cell. Its outline is kept as collision primitives already grown by
    /// the ball radius, so a ball is treated as a point and every contact is an exact ray hit.
    /// </summary>
    public sealed class Block
    {
        public int Id;
        public int Row;
        public int Col;
        public BlockShape Shape;
        public int Hp;
        public int StartHp;
        public bool Gold;
        public bool Alive = true;

        public Tier Tier
        {
            get
            {
                if (Gold) return Tier.Gold;
                int hp = StartHp;
                if (hp >= 40) return Tier.Ajwa;
                if (hp >= 30) return Tier.Cocoa;
                if (hp >= 20) return Tier.Ruby;
                if (hp >= 10) return Tier.Apricot;
                return Tier.Honey;
            }
        }

        // ---- geometry (board units, cell-local outline from the concept art)
        public const double CornerRadius = 7;     // rounded square: inner rect [10, 36] + radius 7
        public const double CircleRadius = 21;    // circle block, centred in the cell
        public const double BoundRadius = 30;     // covers every shape from the cell centre

        static readonly Vec2[] HexPts = { new Vec2(23, 1.5), new Vec2(42, 12.5), new Vec2(42, 33.5), new Vec2(23, 44.5), new Vec2(4, 33.5), new Vec2(4, 12.5) };
        static readonly Vec2[] TriTL = { new Vec2(3, 3), new Vec2(43, 3), new Vec2(3, 43) };
        static readonly Vec2[] TriTR = { new Vec2(3, 3), new Vec2(43, 3), new Vec2(43, 43) };
        static readonly Vec2[] TriBL = { new Vec2(3, 3), new Vec2(3, 43), new Vec2(43, 43) };
        static readonly Vec2[] TriBR = { new Vec2(43, 3), new Vec2(43, 43), new Vec2(3, 43) };

        public static Vec2[] PolygonOf(BlockShape s)
        {
            switch (s)
            {
                case BlockShape.Hex: return HexPts;
                case BlockShape.TriTL: return TriTL;
                case BlockShape.TriTR: return TriTR;
                case BlockShape.TriBL: return TriBL;
                case BlockShape.TriBR: return TriBR;
                default: return null;
            }
        }

        internal struct Seg { public Vec2 A, B, N; }      // already offset by the inflation
        internal struct Circ { public Vec2 C; public double R; }

        internal readonly List<Seg> Segs = new List<Seg>(8);
        internal readonly List<Circ> Circs = new List<Circ>(8);
        public Vec2 Origin;     // top-left of the cell
        public Vec2 Centre;     // centre of the cell

        /// <summary>Rebuild the inflated outline after the block moves (rows come down) or the ball radius changes.</summary>
        public void Rebuild(GameRules r)
        {
            Origin = new Vec2(r.ColX(Col), r.RowY(Row));
            Centre = Origin + new Vec2(23, 23);
            Segs.Clear();
            Circs.Clear();
            double br = r.BallRadius;
            switch (Shape)
            {
                case BlockShape.Circle:
                    Circs.Add(new Circ { C = Centre, R = CircleRadius + br });
                    break;
                case BlockShape.Square:
                {
                    double g = CornerRadius + br;
                    Vec2 a = Origin + new Vec2(10, 10), b = Origin + new Vec2(36, 10), c = Origin + new Vec2(36, 36), d = Origin + new Vec2(10, 36);
                    AddEdge(a, b, new Vec2(0, -1), g);
                    AddEdge(b, c, new Vec2(1, 0), g);
                    AddEdge(c, d, new Vec2(0, 1), g);
                    AddEdge(d, a, new Vec2(-1, 0), g);
                    Circs.Add(new Circ { C = a, R = g });
                    Circs.Add(new Circ { C = b, R = g });
                    Circs.Add(new Circ { C = c, R = g });
                    Circs.Add(new Circ { C = d, R = g });
                    break;
                }
                default:
                {
                    Vec2[] p = PolygonOf(Shape);
                    Vec2 centroid = Vec2.Zero;
                    for (int i = 0; i < p.Length; i++) centroid += p[i];
                    centroid = Origin + centroid * (1.0 / p.Length);
                    for (int i = 0; i < p.Length; i++)
                    {
                        Vec2 a = Origin + p[i], b = Origin + p[(i + 1) % p.Length];
                        Vec2 n = (b - a).Perp().Normalized;
                        if (n.Dot((a + b) * 0.5 - centroid) < 0) n = -n;
                        AddEdge(a, b, n, br);
                        Circs.Add(new Circ { C = a, R = br });
                    }
                    break;
                }
            }
        }

        void AddEdge(Vec2 a, Vec2 b, Vec2 n, double offset)
        {
            Segs.Add(new Seg { A = a + n * offset, B = b + n * offset, N = n });
        }

        /// <summary>
        /// First contact of a point moving from p along unit direction d for at most maxS units.
        /// Returns the distance s and the outward normal, or false. Only approaching contacts count.
        /// </summary>
        public bool Raycast(Vec2 p, Vec2 d, double maxS, out double s, out Vec2 normal)
        {
            s = double.MaxValue;
            normal = Vec2.Zero;
            bool hit = false;
            for (int i = 0; i < Segs.Count; i++)
            {
                if (Geo.RaySegment(p, d, Segs[i].A, Segs[i].B, Segs[i].N, out double t) && t <= maxS && t < s)
                {
                    s = t; normal = Segs[i].N; hit = true;
                }
            }
            for (int i = 0; i < Circs.Count; i++)
            {
                if (Geo.RayCircle(p, d, Circs[i].C, Circs[i].R, out double t, out Vec2 n) && t <= maxS && t < s)
                {
                    s = t; normal = n; hit = true;
                }
            }
            return hit;
        }

        /// <summary>True when the point lies inside the inflated outline (used by tests to prove there is no tunnelling).</summary>
        public bool ContainsInflated(Vec2 p, double tolerance)
        {
            switch (Shape)
            {
                case BlockShape.Circle:
                    return (p - Centre).Length < Circs[0].R - tolerance;
                case BlockShape.Square:
                {
                    Vec2 lo = Origin + new Vec2(10, 10), hi = Origin + new Vec2(36, 36);
                    double qx = Math.Max(lo.X, Math.Min(p.X, hi.X)), qy = Math.Max(lo.Y, Math.Min(p.Y, hi.Y));
                    return (p - new Vec2(qx, qy)).Length < Circs[0].R - tolerance;
                }
                default:
                {
                    Vec2[] poly = PolygonOf(Shape);
                    double dist = Geo.DistanceToPolygon(p, Origin, poly, out bool inside);
                    if (inside) return true;
                    return dist < Circs[0].R - tolerance;
                }
            }
        }
    }

    internal static class Geo
    {
        public static Vec2 Perp(this Vec2 v) => new Vec2(-v.Y, v.X);

        /// <summary>Ray (point p, unit dir d) against the line through a-b with outward normal n; hits only from outside.</summary>
        public static bool RaySegment(Vec2 p, Vec2 d, Vec2 a, Vec2 b, Vec2 n, out double s)
        {
            s = 0;
            double denom = d.Dot(n);
            if (denom >= -1e-12) return false;                 // moving away or parallel
            double dist = (p - a).Dot(n);                       // signed distance, positive outside
            if (dist < -1e-7) return false;                     // already behind this face
            s = Math.Max(0, dist) / -denom;
            Vec2 x = p + d * s, ab = b - a;
            double u = (x - a).Dot(ab) / ab.LengthSq;
            return u >= -1e-9 && u <= 1 + 1e-9;
        }

        /// <summary>Ray against a circle; returns the entry distance and the outward normal at the hit.</summary>
        public static bool RayCircle(Vec2 p, Vec2 d, Vec2 c, double r, out double s, out Vec2 normal)
        {
            s = 0; normal = Vec2.Zero;
            Vec2 m = p - c;
            double b = m.Dot(d);
            double cc = m.LengthSq - r * r;
            if (cc <= 0)
            {
                // touching or slightly inside (rounding): count it only while moving inward
                if (b < 0 && cc > -1e-6 * r * r) { s = 0; normal = m.Normalized; return true; }
                return false;
            }
            if (b > 0) return false;                            // outside and moving away
            double disc = b * b - cc;
            if (disc < 0) return false;
            s = -b - Math.Sqrt(disc);
            if (s < 0) s = 0;
            normal = (p + d * s - c).Normalized;
            return true;
        }

        public static double DistanceToPolygon(Vec2 p, Vec2 origin, Vec2[] poly, out bool inside)
        {
            double best = double.MaxValue;
            inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vec2 a = origin + poly[j], b = origin + poly[i];
                if ((b.Y > p.Y) != (a.Y > p.Y) && p.X < (a.X - b.X) * (p.Y - b.Y) / (a.Y - b.Y) + b.X) inside = !inside;
                Vec2 ab = b - a;
                double u = Math.Max(0, Math.Min(1, (p - a).Dot(ab) / ab.LengthSq));
                best = Math.Min(best, (p - (a + ab * u)).Length);
            }
            return best;
        }
    }
}
