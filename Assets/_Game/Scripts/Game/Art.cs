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

        public static Font Font
        {
            get
            {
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
                    // round the sharp corners a little for the flat look
                    return (inside ? -best : best) - 0f;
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
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;
            tm.text = text;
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
