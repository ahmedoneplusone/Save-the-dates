using System.Collections.Generic;
using Alhaq.Core;
using UnityEngine;

namespace Alhaq.Game
{
    /// <summary>
    /// Draws the date blocks and plays their hit reactions: white flash, a nudge away from the ball,
    /// a small wobble and the number popping (values from the 120 fps plan, "Ball and hit feel").
    /// </summary>
    public sealed class BoardView
    {
        readonly Transform _root;
        readonly Dictionary<int, BlockView> _views = new Dictionary<int, BlockView>();
        GameRules _rules;

        public BoardView(Transform parent)
        {
            _root = new GameObject("Board").transform;
            _root.SetParent(parent, false);
        }

        public void Build(Board board)
        {
            foreach (var v in _views.Values) Object.Destroy(v.Root);
            _views.Clear();
            _rules = board.Rules;
            foreach (var b in board.Blocks) _views[b.Id] = new BlockView(b, _root, _rules);
        }

        public void OnHit(int blockId, int hpAfter, Vec2 ballPos)
        {
            if (_views.TryGetValue(blockId, out var v)) v.OnHit(hpAfter, ballPos);
        }

        public void OnBreak(int blockId)
        {
            if (_views.TryGetValue(blockId, out var v)) v.OnBreak();
        }

        /// <summary>Rows came down: every block glides to its new row.</summary>
        public void OnRowsMoved()
        {
            foreach (var v in _views.Values) v.MoveToModel();
        }

        public void Tick(float dt)
        {
            foreach (var v in _views.Values) v.Tick(dt);
        }

        sealed class BlockView
        {
            public readonly GameObject Root;
            readonly Block _b;
            readonly GameRules _r;
            readonly Transform _body;
            readonly SpriteRenderer _flash;
            readonly TextMesh _label;
            readonly Transform _labelT;
            Vector3 _from, _to;
            float _moveT = 1f, _popT = 1f, _flashT = 1f, _nudgeT = 1f, _breakT = -1f;
            Vector2 _nudgeDir;
            bool _visible;

            static readonly Dictionary<BlockShape, Vector2> Badge = new Dictionary<BlockShape, Vector2>
            {
                { BlockShape.Square, new Vector2(23, 24) }, { BlockShape.Circle, new Vector2(23, 24) }, { BlockShape.Hex, new Vector2(23, 24) },
                { BlockShape.TriTL, new Vector2(15, 16) }, { BlockShape.TriTR, new Vector2(31, 16) },
                { BlockShape.TriBL, new Vector2(15, 31) }, { BlockShape.TriBR, new Vector2(31, 31) },
            };

            public BlockView(Block b, Transform parent, GameRules r)
            {
                _b = b;
                _r = r;
                Root = new GameObject("Block " + b.Id);
                Root.transform.SetParent(parent, false);
                _body = new GameObject("Body").transform;
                _body.SetParent(Root.transform, false);
                var (fill, dark) = Art.TierColors(b.Tier);
                Sprite shape = Art.BlockSprite(b.Shape);
                // flat look: a darker copy underneath, the fill nudged up 2 units
                var under = Art.SpriteObj("Shade", _body, shape, dark, 10);
                under.transform.localPosition = Vector3.zero;
                var top = Art.SpriteObj("Fill", _body, shape, fill, 11);
                top.transform.localPosition = new Vector3(0, 2 * BoardSpace.Scale, 0);
                top.transform.localScale = new Vector3(0.94f, 0.94f, 1);
                _flash = Art.SpriteObj("Flash", _body, shape, new Color(1, 1, 1, 0), 12);
                // badge and number
                Vector2 bp = Badge[b.Shape];
                float bs = b.Shape >= BlockShape.TriTL ? 0.86f : 1f;
                var badgeOffset = new Vector3((bp.x - 23) * BoardSpace.Scale, (23 - bp.y) * BoardSpace.Scale, 0);
                var badgeShadow = Art.SpriteObj("BadgeShadow", _body, Art.Pill(28, 17), dark, 13);
                badgeShadow.transform.localPosition = badgeOffset + new Vector3(0, -2 * BoardSpace.Scale, 0);
                badgeShadow.transform.localScale = new Vector3(bs, bs, 1);
                var badge = Art.SpriteObj("Badge", _body, Art.Pill(28, 17), Color.white, 14);
                badge.transform.localPosition = badgeOffset;
                badge.transform.localScale = new Vector3(bs, bs, 1);
                Color ink = b.Tier == Tier.Ajwa ? Art.Hex("#45293D") : dark;
                _label = Art.Label("Number", _body, b.Hp.ToString(), 11.5f * bs * BoardSpace.Scale, ink, 15);
                _labelT = _label.transform;
                _labelT.localPosition = badgeOffset;
                _to = _from = TargetPosition();
                Root.transform.localPosition = _to;
                SetVisible(_b.Row >= 0);
            }

            Vector3 TargetPosition() => BoardSpace.ToWorld(_r.ColX(_b.Col) + 23, _r.RowY(_b.Row) + 23);

            void SetVisible(bool v)
            {
                _visible = v;
                Root.SetActive(v);
            }

            public void MoveToModel()
            {
                if (!_b.Alive) return;
                _from = Root.transform.localPosition;
                if (!_visible && _b.Row >= 0)
                {
                    // a waiting row slides in from above the top bar
                    _from = BoardSpace.ToWorld(_r.ColX(_b.Col) + 23, _r.RowY(_b.Row - 1) + 23);
                    SetVisible(true);
                }
                _to = TargetPosition();
                _moveT = 0f;
            }

            public void OnHit(int hpAfter, Vec2 ballPos)
            {
                if (hpAfter > 0) _label.text = hpAfter.ToString();
                _popT = 0f;
                _flashT = 0f;
                _nudgeT = 0f;
                Vector2 away = (Vector2)(Root.transform.position - BoardSpace.ToWorld(ballPos));
                _nudgeDir = away.sqrMagnitude > 1e-8f ? away.normalized : Vector2.up;
            }

            public void OnBreak()
            {
                _breakT = 0f;
            }

            public void Tick(float dt)
            {
                if (!Root.activeSelf) return;
                // glide to the row
                if (_moveT < 1f)
                {
                    _moveT = Mathf.Min(1f, _moveT + dt / 0.35f);
                    Root.transform.localPosition = Vector3.LerpUnclamped(_from, _to, Ease.OutBack(_moveT, 1.4f));
                }
                // nudge and wobble: damped springs, 0.34 s
                Vector3 offset = Vector3.zero;
                float wob = 1f;
                if (_nudgeT < 1f)
                {
                    _nudgeT = Mathf.Min(1f, _nudgeT + dt / 0.34f);
                    float t = _nudgeT * 0.34f;
                    offset = (Vector3)(_nudgeDir * (3.2f * BoardSpace.Scale * Mathf.Exp(-16f * t) * Mathf.Cos(30f * t)));
                    wob = 1f + 0.07f * Mathf.Exp(-14f * t) * Mathf.Cos(28f * t);
                }
                _body.localPosition = offset;
                _body.localScale = new Vector3(wob, wob, 1);
                // white flash: 45% for 70 ms
                if (_flashT < 1f)
                {
                    _flashT = Mathf.Min(1f, _flashT + dt / 0.07f);
                    _flash.color = new Color(1, 1, 1, 0.45f * (1f - Ease.OutQuad(_flashT)));
                }
                // number pop: 1.45x back to 1 with a small overshoot in 0.2 s
                if (_popT < 1f)
                {
                    _popT = Mathf.Min(1f, _popT + dt / 0.2f);
                    float k = Mathf.LerpUnclamped(1.45f, 1f, Ease.OutBack(_popT));
                    _labelT.localScale = new Vector3(k, k, 1);
                }
                // break: swell then shrink away
                if (_breakT >= 0f)
                {
                    _breakT += dt;
                    float k = _breakT < 0.06f ? Mathf.Lerp(1f, 1.28f, _breakT / 0.06f) : Mathf.Lerp(1.28f, 0f, (_breakT - 0.06f) / 0.14f);
                    Root.transform.localScale = new Vector3(k, k, 1);
                    if (_breakT >= 0.2f) Root.SetActive(false);
                }
            }
        }
    }
}
