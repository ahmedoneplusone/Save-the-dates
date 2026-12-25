using System;
using System.Collections.Generic;
using Alhaq.Core;
using UnityEngine;

namespace Alhaq.Game
{
    /// <summary>Board units (390 wide, y down) to world units (y up). 1 board unit = 0.01 world units.</summary>
    public static class BoardSpace
    {
        public const float Scale = 0.01f;
        public const float CenterX = 195f;
        public const float CenterY = 422f;

        public static Vector3 ToWorld(Vec2 p, float z = 0f) => new Vector3(((float)p.X - CenterX) * Scale, (CenterY - (float)p.Y) * Scale, z);
        public static Vector3 ToWorld(double x, double y, float z = 0f) => new Vector3(((float)x - CenterX) * Scale, (CenterY - (float)y) * Scale, z);
        public static Vec2 ToBoard(Vector3 w) => new Vec2(w.x / Scale + CenterX, CenterY - w.y / Scale);
        public static Vector2 DirToWorld(Vec2 d) => new Vector2((float)d.X, -(float)d.Y);
    }

    /// <summary>Placeholder art drawn at runtime from signed distance fields, so the prototype needs no imported assets.</summary>
    public static class Art
    {
        const int PxPerUnit = 4;                                   // texture pixels per board unit
        const float SpritePpu = PxPerUnit / BoardSpace.Scale;      // pixels per world unit
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static Material _unlit;
        static Font _font;

        public static Material Unlit
        {
            get
            {
                if (_unlit == null)
                {
                    Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (s == null) s = Shader.Find("Sprites/Default");
                    _unlit = new Material(s) { name = "Alhaq Unlit (runtime)" };
                }
                return _unlit;
            }
        }

        static Material _line, _lineSoft;

        /// <summary>
        /// The unlit material for LineRenderers, with a texture that shapes the line across its width (V): crisp is solid
        /// with smooth edges, soft is a glow that fades out from the middle. So lines are never hard-edged flat bands.
        /// </summary>
        public static Material LineMat(bool soft)
        {
            var m = soft ? _lineSoft : _line;
            if (m != null) return m;
            const int w = 4, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = soft ? "line-soft" : "line-crisp", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                float v = Mathf.Abs((j + 0.5f) / h * 2f - 1f);              // 0 in the middle of the line, 1 at its edges
                float a = soft ? Mathf.Pow(1f - v, 2.2f) : Mathf.Clamp01((1f - v) / 0.24f);
                if (!soft) a = a * a * (3f - 2f * a);
                for (int i = 0; i < w; i++) px[j * w + i] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            m = new Material(Unlit) { name = "Alhaq Line " + (soft ? "soft" : "crisp") + " (runtime)", mainTexture = tex };
            if (soft) _lineSoft = m; else _line = m;
            return m;
        }

        public static Font Font
        {
            get
            {
                // Baloo Bhaijaan 2 has the Eastern Arabic digits the concepts use; digits need no shaping, so TextMesh can draw them
                if (_font == null) _font = Resources.Load<Font>("Fonts/BalooBhaijaan2-ExtraBold");
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }

        public static (Color fill, Color dark) TierColors(Tier t)
        {
            switch (t)
            {
                case Tier.Honey: return (Hex("#FFC93C"), Hex("#E8A317"));
                case Tier.Apricot: return (Hex("#FF9B45"), Hex("#E2741F"));
                case Tier.Ruby: return (Hex("#F1525A"), Hex("#C33845"));
                case Tier.Cocoa: return (Hex("#A7663D"), Hex("#7A4425"));
                case Tier.Ajwa: return (Hex("#4E3047"), Hex("#2A1626"));
                default: return (Hex("#FFD84A"), Hex("#F0A800"));
            }
        }

        /// <summary>Fill and shade for a solid piece: special pieces have their own colours, date blocks follow their strength.</summary>
        public static (Color fill, Color dark) PieceColors(Block b)
        {
            switch (b.Kind)
            {
                case PieceKind.Firecracker: return (Hex("#EF4B4B"), Hex("#B92F3A"));
                case PieceKind.Basket: return (Hex("#D9A35F"), Hex("#A8723A"));
                case PieceKind.Offshoot: return (Hex("#7CC46A"), Hex("#4E9A44"));
                case PieceKind.Rock: return (Hex("#A3A9B0"), Hex("#6E747B"));
                case PieceKind.Lizard: return (Hex("#C9B458"), Hex("#9A8634"));
                case PieceKind.Honeycomb: return (Hex("#FFC21A"), Hex("#D99A00"));
                default: return TierColors(b.Tier);
            }
        }

        /// <summary>Each pair of Najdi doors shares a colour so players can see which door leads where.</summary>
        public static Color DoorColor(int pairIndex)
        {
            switch (((pairIndex % 4) + 4) % 4)
            {
                case 0: return Hex("#2A9D8F");
                case 1: return Hex("#E76F51");
                case 2: return Hex("#8E7DBE");
                default: return Hex("#4C8DF6");
            }
        }

        // ---------------------------------------------------------------- sprites
        public static Sprite BlockSprite(BlockShape shape)
        {
            return Get("block-" + shape, 46, 46, (x, y) => BlockSdf(shape, x, y));
        }

        public static Sprite Disc() => Get("disc", 32, 32, (x, y) => Len(x - 16, y - 16) - 15.5f);

        public static Sprite Pill(float w, float h)
        {
            return Get("pill-" + w + "x" + h, Mathf.CeilToInt(w) + 2, Mathf.CeilToInt(h) + 2,
                (x, y) => RoundRect(x - (w + 2) / 2f, y - (h + 2) / 2f, w / 2f, h / 2f, Mathf.Min(w, h) / 2f));
        }

        public static Sprite Rect() => Get("rect", 8, 8, (x, y) => -10f);

        /// <summary>A ring of the given outer radius and thickness, in board units.</summary>
        public static Sprite Ring(float radius, float thickness)
        {
            int size = Mathf.CeilToInt(radius * 2) + 2;
            float c = size / 2f;
            return Get("ring-" + radius + "-" + thickness, size, size, (x, y) => Mathf.Abs(Len(x - c, y - c) - (radius - thickness / 2f)) - thickness / 2f);
        }

        /// <summary>A Najdi door: an upright arch, 26 x 34 units.</summary>
        public static Sprite Arch() => Get("arch", 30, 38, (x, y) =>
        {
            float px = x - 15;
            float body = RoundRect(px, y - 26.5f, 13, 9.5f, 1.5f);   // y 17..36
            float dome = Len(px, y - 17f) - 13f;                      // top at y 4
            return Mathf.Min(body, dome);
        });

        /// <summary>The panel inside the arch (a darker inset).</summary>
        public static Sprite ArchInset() => Get("arch-inset", 30, 38, (x, y) =>
        {
            float px = x - 15;
            float body = RoundRect(px, y - 27f, 8, 7, 1f);           // y 20..34
            float dome = Len(px, y - 20f) - 8f;                       // top at y 12
            return Mathf.Min(body, dome);
        });

        /// <summary>A فنجال: a small handleless Arabic coffee cup, wider at the rim.</summary>
        public static Sprite Cup() => Get("cup", 26, 22, (x, y) =>
        {
            float px = x - 13, py = y - 11;
            float halfW = Mathf.Lerp(11f, 7f, Mathf.Clamp01((py + 9f) / 18f));   // 11 at the rim, 7 at the foot
            float side = Mathf.Abs(px) - halfW;
            float vert = Mathf.Abs(py) - 9f;
            return Mathf.Max(side, vert) - 0.5f;
        });

        /// <summary>The coffee inside the cup's rim.</summary>
        public static Sprite CupCoffee() => Get("cup-coffee", 26, 22, (x, y) => Len((x - 13) / 1.0f, (y - 3.5f) * 3.2f) - 9f);

        /// <summary>
        /// One blade of a فرّارة (pinwheel), hub at the sprite centre: it sweeps 70° and widens
        /// from the hub to a 15-unit tip, like a folded paper blade. Four of these, turned 90° apart, make the pinwheel.
        /// </summary>
        public static Sprite Blade() => Get("blade", 32, 32, (x, y) =>
        {
            float px = x - 16, py = y - 16;
            float rho = Len(px, py);
            float th = Mathf.Atan2(py, px) * Mathf.Rad2Deg;
            if (th < 0) th += 360f;
            if (th <= 70f) return rho - (4f + 11f * th / 70f);
            float a = Mathf.Min(th - 70f, 360f - th) * Mathf.Deg2Rad;
            return Mathf.Max(rho * Mathf.Sin(Mathf.Min(a, 1.5707f)), 0.01f);
        });

        /// <summary>A rope net clipped to a block shape, grown a little past it.</summary>
        public static Sprite Net(BlockShape shape)
        {
            return Get("net-" + shape, 54, 54, (x, y) =>
            {
                float bx = x - 4, by = y - 4;                      // the block's cell inside the bigger sprite
                float outline = BlockSdf(shape, bx, by) - 3.5f;
                float u = (x + y) * 0.7071f, v = (x - y) * 0.7071f;
                float du = Mathf.Abs(Mathf.Repeat(u, 7f) - 3.5f), dv = Mathf.Abs(Mathf.Repeat(v, 7f) - 3.5f);
                float lines = 3.5f - Mathf.Max(du, dv) - 0.9f;     // positive inside the net cords
                float cord = -lines;
                float rim = Mathf.Abs(outline) - 1.1f;            // the rope around the edge
                return Mathf.Max(outline, Mathf.Min(cord, rim));
            });
        }

        /// <summary>A small pebble (حصى).</summary>
        public static Sprite Pebble() => Get("pebble", 24, 24, (x, y) => Len((x - 12) / 1.12f, (y - 12) / 0.92f) - 10.6f, (x, y) =>
            (Len(x - 11f, y - 10.5f) > 9.4f) ? 1f : 0f, new Color(0.78f, 0.78f, 0.8f));     // a shaded lower-right edge

        /// <summary>A vertical gradient, top colour to bottom colour.</summary>
        public static Sprite Gradient(Color top, Color bottom)
        {
            string key = "grad-" + ColorUtility.ToHtmlStringRGBA(top) + "-" + ColorUtility.ToHtmlStringRGBA(bottom);
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = key, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
            {
                Color32 c = Color.Lerp(bottom, top, j / (n - 1f));
                for (int i = 0; i < n; i++) px[j * n + i] = c;
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            // 8 x 8 board units, like Rect(), so Backdrop.Box can scale it the same way
            s = Sprite.Create(tex, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / (8f * BoardSpace.Scale), 0, SpriteMeshType.FullRect);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        /// <summary>A soft round glow, full in the middle and fading to nothing at the rim (32 x 32 board units).</summary>
        public static Sprite SoftDisc()
        {
            const string key = "softdisc";
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = key, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float dx = (i + 0.5f) / n * 2f - 1f, dy = (j + 0.5f) / n * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a * (3f - 2f * a);
                    px[j * n + i] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / (32f * BoardSpace.Scale), 0, SpriteMeshType.FullRect);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        /// <summary>A flat football: white, a dark centre pentagon and five dark patches at the rim.</summary>
        public static Sprite Ball()
        {
            return Get("ball", 24, 24, (x, y) => Len(x - 12, y - 12) - 11.6f, (x, y) =>
            {
                float px = x - 12, py = y - 12;
                if (Pentagon(px, py, 4.6f) < 0) return 1f;
                for (int k = 0; k < 5; k++)
                {
                    float a = (-90 + k * 72) * Mathf.Deg2Rad;
                    float cx = Mathf.Cos(a) * 11.8f, cy = Mathf.Sin(a) * 11.8f;
                    if (Len(px - cx, py - cy) < 4.2f) return 1f;
                }
                return 0f;
            }, new Color(0.235f, 0.239f, 0.333f));
        }

        static Sprite Get(string key, int w, int h, Func<float, float, float> sdf, Func<float, float, float> darkMask = null, Color dark = default)
        {
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            int tw = w * PxPerUnit, th = h * PxPerUnit;
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { name = key, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            {
                for (int i = 0; i < tw; i++)
                {
                    // texture rows go up; board y goes down
                    float x = (i + 0.5f) / PxPerUnit, y = h - (j + 0.5f) / PxPerUnit;
                    float d = sdf(x, y);
                    float a = Mathf.Clamp01(0.5f - d * PxPerUnit);
                    Color c = Color.white;
                    if (darkMask != null && darkMask(x, y) > 0.5f) c = dark;
                    c.a = a;
                    px[j * tw + i] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            s = Sprite.Create(tex, new UnityEngine.Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), SpritePpu, 0, SpriteMeshType.FullRect);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);

        static float RoundRect(float px, float py, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(px) - hx + r, qy = Mathf.Abs(py) - hy + r;
            return Len(Mathf.Max(qx, 0), Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static float Pentagon(float px, float py, float r)
        {
            float best = -1e9f;
            for (int k = 0; k < 5; k++)
            {
                float a = (-90 + 36 + k * 72) * Mathf.Deg2Rad;     // edge normals
                float nx = Mathf.Cos(a), ny = Mathf.Sin(a);
                best = Mathf.Max(best, px * nx + py * ny - r * 0.81f);
            }
            return best;
        }

        static float BlockSdf(BlockShape shape, float x, float y)
        {
            switch (shape)
            {
                case BlockShape.Circle: return Len(x - 23, y - 23) - (float)Block.CircleRadius;
                case BlockShape.Square: return RoundRect(x - 23, y - 23, 20, 20, 7);
                default:
                {
                    Vec2[] poly = Block.PolygonOf(shape);
                    bool inside = false;
                    float best = 1e9f;
                    for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                    {
                        float ax = (float)poly[j].X, ay = (float)poly[j].Y, bx = (float)poly[i].X, by = (float)poly[i].Y;
                        if ((by > y) != (ay > y) && x < (ax - bx) * (y - by) / (ay - by) + bx) inside = !inside;
                        float abx = bx - ax, aby = by - ay;
                        float u = Mathf.Clamp01(((x - ax) * abx + (y - ay) * aby) / (abx * abx + aby * aby));
                        best = Mathf.Min(best, Len(x - (ax + abx * u), y - (ay + aby * u)));
                    }
                    return inside ? -best : best;
                }
            }
        }

        // ---------------------------------------------------------------- objects
        public static SpriteRenderer SpriteObj(string name, Transform parent, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            sr.sharedMaterial = Unlit;
            return sr;
        }

        /// <summary>
        /// A world-space label whose digits are about heightWorld tall. TextMesh line height is
        /// characterSize x fontSize / 10 world units; digits are about 72% of the line.
        /// </summary>
        public static TextMesh Label(string name, Transform parent, string text, float heightWorld, Color color, int order, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            const int fontSize = 96;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.fontSize = fontSize;
            tm.characterSize = (heightWorld / 0.72f) * 10f / fontSize;
            tm.anchor = anchor;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Normal;
            tm.color = color;
            tm.text = Alhaq.Core.Loc.T(text);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Font.material;
            mr.sortingOrder = order;
            return tm;
        }
    }

    /// <summary>Small easing helpers (Penner).</summary>
    public static class Ease
    {
        public static float OutQuad(float u) => 1 - (1 - u) * (1 - u);
        public static float InOutQuad(float u) => u < 0.5f ? 2 * u * u : 1 - Mathf.Pow(-2 * u + 2, 2) / 2;
        public static float OutBack(float u, float s = 1.70158f) { u -= 1; return u * u * ((s + 1) * u + s) + 1; }
        public static float OutCubic(float u) => 1 - Mathf.Pow(1 - u, 3);
    }
}
