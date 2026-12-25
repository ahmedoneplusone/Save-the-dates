using System.Collections.Generic;
using UnityEngine;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// The particles the حصى and arrows shed as they fly (WeaponLooks: dust, leaves, petals, flames, sparks, bubbles,
    /// stars, snowflakes, smoke): one shared pool of sprites, so a long stream never makes more than Max of them.
    /// Positions are in board units (y down); everything here is looks only.
    /// </summary>
    public sealed class TrailFx
    {
        const int Max = 320;
        const int Order = 54;                  // behind the shots (56) and their streaks (55)
        const float SpriteAcross = 12f;        // the trail pictures are 12 board units across

        struct Bit
        {
            public SpriteRenderer sr;
            public Vector2 pos, vel;           // board units, board units a second
            public float age, life, size, rot, spin;
            public Color c;
            public bool grow;
        }

        readonly Transform _root;
        readonly List<Bit> _bits = new List<Bit>();
        readonly Stack<SpriteRenderer> _free = new Stack<SpriteRenderer>();

        public TrailFx(Transform parent)
        {
            _root = new GameObject("Trail particles").transform;
            _root.SetParent(parent, false);
        }

        /// <summary>One particle at a board point, for a shot moving along dir (board units, y down).</summary>
        public void Emit(in WeaponLooks.Particles p, Vector2 at, Vector2 dir)
        {
            if (p.kind == WeaponLooks.Emit.None || _bits.Count >= Max) return;
            var sprite = UI.Sprites.Get(WeaponLooks.ParticleSprite(p.kind));
            if (sprite == null) return;
            var sr = _free.Count > 0 ? _free.Pop() : Art.SpriteObj("Bit", _root, null, Color.white, Order);
            sr.gameObject.SetActive(true);
            sr.sprite = sprite;
            Vector2 side = new Vector2(-dir.y, dir.x) * (Random.value < 0.5f ? -1f : 1f);
            var b = new Bit
            {
                sr = sr,
                pos = at + side * Random.Range(0f, 3.5f),
                vel = side * p.drift * Random.Range(0.4f, 1f) - dir * p.drift * 0.35f + new Vector2(0f, -p.rise),
                life = p.life * Random.Range(0.75f, 1.2f),
                size = p.size * Random.Range(0.7f, 1.3f),
                rot = p.kind == WeaponLooks.Emit.Bolt || p.kind == WeaponLooks.Emit.Flame
                    ? Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg + 180f + Random.Range(-25f, 25f)       // they point back along the path
                    : Random.Range(0f, 360f),
                spin = Random.Range(-p.spin, p.spin),
                c = Color.Lerp(p.a, p.b, Random.value),
                grow = p.grow,
            };
            Place(ref b, 0f);
            _bits.Add(b);
        }

        public void Tick(float dt)
        {
            for (int i = _bits.Count - 1; i >= 0; i--)
            {
                var b = _bits[i];
                b.age += dt;
                if (b.age >= b.life)
                {
                    b.sr.gameObject.SetActive(false);
                    _free.Push(b.sr);
                    _bits.RemoveAt(i);
                    continue;
                }
                b.pos += b.vel * dt;
                b.vel *= 1f - Mathf.Min(1f, dt * 1.6f);       // they slow down in the air
                b.rot += b.spin * dt;
                Place(ref b, b.age / b.life);
                _bits[i] = b;
            }
        }

        void Place(ref Bit b, float k)
        {
            b.sr.transform.localPosition = BoardSpace.ToWorld(b.pos.x, b.pos.y, -0.12f);
            b.sr.transform.localRotation = Quaternion.Euler(0, 0, b.rot);
            float s = b.size / SpriteAcross * (b.grow ? 0.7f + 0.8f * k : 1f - 0.35f * k * k);
            b.sr.transform.localScale = new Vector3(s, s, 1);
            var c = b.c;
            c.a *= k < 0.15f ? k / 0.15f : 1f - Mathf.Pow((k - 0.15f) / 0.85f, 1.6f);
            b.sr.color = c;
        }

        public void Clear()
        {
            foreach (var b in _bits) { b.sr.gameObject.SetActive(false); _free.Push(b.sr); }
            _bits.Clear();
        }
    }
}
