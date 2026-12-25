using System;
using System.Collections.Generic;

namespace Alhaq.Core
{
    public enum BlockShape { Square, Circle, Hex, TriTL, TriTR, TriBL, TriBR }

    /// <summary>Colour band by strength (Port Plan: honey 1-9, apricot 10-19, red 20-29, رطب 30-39, Ajwa 40+, gold = bonus).</summary>
    public enum Tier { Honey, Apricot, Ruby, Cocoa, Ajwa, Gold }

    /// <summary>
    /// What a piece on the board is (Port Plan "Board pieces"). The solid kinds have a number and
    /// bounce the ball; the pass-through kinds after <see cref="Football"/> have no number and the ball flies through them.
    /// </summary>
    public enum PieceKind
    {
        Date,        // a plain date block; Gold marks a golden date (تمرة ذهبية)
        Firecracker, // علبة فرقيع: when broken it bursts and takes FirecrackerBlast off each neighbour
        Basket,      // زنبيل معلّق: swings one column a turn, two from BasketFastRow down
        Offshoot,    // فسيلة: grows a SproutHp date block next to it every turn until broken
        Rock,        // صخرة: falls two rows a turn when the cell below is free
        Lizard,      // ضب: ignores the first hit each turn
        Honeycomb,   // شهد: holds a ball for HoneyHold seconds, then drops it straight down
        Football,    // كورة: +1 ball for the rest of the level (a pile of حصى in levels 1–3)
        Coffee,      // فنجال قهوة: balls passing through do double damage until they land
        Door,        // باب نجدي: one of a pair; a ball entering one leaves the other in the same direction
        Pinwheel,    // فرّارة: sends a ball off in a seeded random direction
    }

    /// <summary>
    /// One piece in a 46 x 46 cell. A solid piece keeps its outline as collision primitives already grown
    /// by the ball radius, so a ball is treated as a point and every contact is an exact ray hit.
    /// A pass-through piece is a circle the ball centre enters.
    /// </summary>
    public sealed class Block
    {
        public int Id;
        public int Row;
        public int Col;
        public PieceKind Kind;
        public BlockShape Shape;
        public int Hp;
        public int StartHp;
        public int Scale = 1;          // from level 4 the numbers were halved (Board.HpScale): a date's kind is picked from StartHp × Scale
        public bool Gold;
        public bool Alive = true;

        public int Link = -1;          // Door: the id of the other door of the pair
        public int NetHp;              // شبكة on boss levels: hits take from the net first
        public int NetStartHp;
        public bool ShieldUp;          // Lizard: the next hit this turn is ignored
        public bool Guarded;           // نجد's boss: in the column the towers guard this turn (ShieldUp like a lizard)
        public int SwingDir = 1;       // Basket: +1 right, -1 left
        public bool Used;              // Coffee, Pinwheel: touched this turn, so it goes at the end of the turn

        public bool Solid => Kind < PieceKind.Football;
        public bool PassThrough => !Solid;
        public bool Netted => NetHp > 0;

        /// <summary>An independent copy with its outline rebuilt (the bot plans on copies of the board).</summary>
        public Block Clone(GameRules r)
        {
            var c = new Block
            {
                Id = Id, Row = Row, Col = Col, Kind = Kind, Shape = Shape, Hp = Hp, StartHp = StartHp, Scale = Scale, Gold = Gold, Alive = Alive,
                Link = Link, NetHp = NetHp, NetStartHp = NetStartHp, ShieldUp = ShieldUp, Guarded = Guarded, SwingDir = SwingDir, Used = Used,
            };
            c.Rebuild(r);
            return c;
        }

        public Tier Tier
        {
            get
            {
                if (Gold) return Tier.Gold;
                int hp = StartHp * Scale;          // the same kind (and dates) as before the numbers were halved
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
        public const double BoundRadius = 30;     // covers every shape from the cell centre (+ the net pad below)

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
        public double TriggerRadius;   // pass-through pieces: how close the ball centre must come
        public double Pad;             // extra outline while a net is on

        /// <summary>Rebuild the outline after the piece moves (rows come down, a basket swings) or a net comes or goes.</summary>
        public void Rebuild(GameRules r)
        {
            Origin = new Vec2(r.ColX(Col), r.RowY(Row));
            Centre = Origin + new Vec2(23, 23);
            Segs.Clear();
            Circs.Clear();
            if (PassThrough)
            {
                TriggerRadius = Kind == PieceKind.Door ? r.DoorRadius : Kind == PieceKind.Football ? r.FootballRadius : r.PickupRadius;
                Pad = 0;
                return;
            }
            Pad = Netted ? r.NetPad : 0;
            double br = r.BallRadius + Pad;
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

        /// <summary>Pass-through pieces: distance along d at which the ball centre enters the trigger circle.</summary>
        public bool TriggerEntry(Vec2 p, Vec2 d, double maxS, out double s)
        {
            s = 0;
            Vec2 m = p - Centre;
            double b = m.Dot(d);
            double cc = m.LengthSq - TriggerRadius * TriggerRadius;
            if (cc < -1e-9) return false;                    // already inside (it was just used): leave first
            if (b >= 0) return false;                        // moving away
            double disc = b * b - cc;
            if (disc < 0) return false;
            s = Math.Max(0, -b - Math.Sqrt(disc));
            return s <= maxS;
        }

        public bool InsideTrigger(Vec2 p) => (p - Centre).LengthSq < TriggerRadius * TriggerRadius - 1e-9;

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
