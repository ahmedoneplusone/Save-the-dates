using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// A soft colour wash that fades from clear to a colour toward one edge, drawn as one gradient quad
    /// (the red glow at the bottom of the board when the dates are one row above the goat).
    /// </summary>
    public sealed class EdgeGlow : VisualElement
    {
        Color _color;
        readonly bool _towardBottom;

        public EdgeGlow(Color color, bool towardBottom = true)
        {
            _color = color;
            _towardBottom = towardBottom;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void SetColor(Color c) { _color = c; MarkDirtyRepaint(); }

        void Draw(MeshGenerationContext ctx)
        {
            var r = contentRect;
            if (r.width <= 0 || r.height <= 0) return;
            var clear = new Color(_color.r, _color.g, _color.b, 0f);
            Color top = _towardBottom ? clear : _color, bottom = _towardBottom ? _color : clear;
            var mesh = ctx.Allocate(4, 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMin, Vertex.nearZ), tint = top });
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMin, Vertex.nearZ), tint = top });
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMax, r.yMax, Vertex.nearZ), tint = bottom });
            mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMin, r.yMax, Vertex.nearZ), tint = bottom });
            mesh.SetNextIndex(0); mesh.SetNextIndex(1); mesh.SetNextIndex(2);
            mesh.SetNextIndex(0); mesh.SetNextIndex(2); mesh.SetNextIndex(3);
        }
    }
}
