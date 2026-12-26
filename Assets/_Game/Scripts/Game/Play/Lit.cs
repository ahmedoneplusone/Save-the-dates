using UnityEngine;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// The hour's light on the kid and the goat (December 2026): their pictures are drawn for noon, so at عصر, at night and on
    /// a winter morning they looked pasted on. The shader (Resources/Shaders/AlhaqLit) multiplies them by the hour's colour
    /// and draws a thin bright edge on the side the sun or the moon stands. Two materials: Edge for the outer shapes, Plain
    /// (no edge) for what lies inside them, like the face. Without the shader both are the ordinary unlit material.
    /// </summary>
    public static class Lit
    {
        static readonly int Tint = Shader.PropertyToID("_Light"), Rim = Shader.PropertyToID("_Rim"), Dir = Shader.PropertyToID("_RimDir");
        static Material _edge, _plain;

        public static Material Edge => _edge != null ? _edge : _edge = Make("edge");
        public static Material Plain => _plain != null ? _plain : _plain = Make("plain");

        static Material Make(string name)
        {
            var s = Resources.Load<Shader>("Shaders/AlhaqLit");
            var m = s != null && s.isSupported ? new Material(s) : new Material(Art.Unlit);
            m.name = "Alhaq Lit " + name + " (runtime)";
            return m;
        }

        /// <summary>The hour's colour, for what is drawn without these materials: the sleeves (lines) and the HUD's cheering kid.</summary>
        public static Color Now { get; private set; } = Color.white;

        /// <summary>The colour over them, the edge's colour (its alpha: how strong) and where the light comes from (up is +y).</summary>
        public static void Set(Theme t)
        {
            Color light, rim;
            Vector2 from;
            switch (t)
            {
                case Theme.Asr: light = new Color(1f, 0.93f, 0.85f); rim = new Color(1f, 0.8f, 0.42f, 0.85f); from = new Vector2(-1f, 0.55f); break;
                case Theme.Night: light = new Color(0.74f, 0.79f, 0.95f); rim = new Color(0.72f, 0.86f, 1f, 0.85f); from = new Vector2(1f, 0.6f); break;
                case Theme.Winter: light = new Color(0.94f, 0.96f, 1f); rim = new Color(0.92f, 0.97f, 1f, 0.4f); from = new Vector2(0.3f, 1f); break;
                case Theme.Summer: light = Color.white; rim = new Color(1f, 0.98f, 0.82f, 0.6f); from = new Vector2(0.7f, 1f); break;
                default: light = Color.white; rim = new Color(1f, 0.97f, 0.85f, 0.35f); from = new Vector2(-0.6f, 1f); break;
            }
            from = from.normalized;
            Now = light;
            foreach (var m in new[] { Edge, Plain })
            {
                m.SetColor(Tint, light);
                m.SetColor(Rim, m == _edge ? rim : new Color(0f, 0f, 0f, 0f));
                m.SetVector(Dir, new Vector4(from.x, from.y, 0f, 0f));
            }
        }
    }
}
