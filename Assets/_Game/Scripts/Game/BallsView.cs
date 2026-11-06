using System.Collections.Generic;
using Alhaq.Core;
using UnityEngine;

namespace Alhaq.Game
{
    /// <summary>
    /// Ball rendering: positions interpolated between 240 Hz steps, squash along the contact normal,
    /// follow-through stretch along the new path, cruise stretch, spin and a short trail.
    /// </summary>
    public sealed class BallsView
    {
        readonly Transform _root;
        readonly List<BallView> _balls = new List<BallView>();

        public BallsView(Transform parent)
        {
            _root = new GameObject("Balls").transform;
            _root.SetParent(parent, false);
        }

        public void Prepare(int count)
        {
            while (_balls.Count < count) _balls.Add(new BallView(_root, _balls.Count));
            for (int i = 0; i < _balls.Count; i++) _balls[i].Reset(i < count);
        }

        public void OnBounce(in SimEvent e)
        {
            if (e.Ball < _balls.Count) _balls[e.Ball].OnContact(e.Time, e.Normal, e.Dir);
        }

        public void OnLaunch(in SimEvent e)
        {
            if (e.Ball < _balls.Count) _balls[e.Ball].OnLaunch(e.Time, e.Dir);
        }

        public void OnLand(in SimEvent e)
        {
            if (e.Ball < _balls.Count) _balls[e.Ball].OnLand(e.Time);
        }

        /// <summary>Draw every ball; alpha = fraction of the current 240 Hz step already elapsed.</summary>
        public void Render(BallSim sim, float alpha, float dt)
        {
            double renderTime = sim.Time - sim.R.Dt + alpha * sim.R.Dt;
            for (int i = 0; i < sim.Count && i < _balls.Count; i++) _balls[i].Render(sim.Ball(i), alpha, renderTime, dt);
        }

        /// <summary>Between turns: landed balls roll together to where the next shot starts.</summary>
        public void Gather(double launchX, int count)
        {
            for (int i = 0; i < count && i < _balls.Count; i++) _balls[i].Gather((float)(launchX + (i - (count - 1) / 2.0) * 4.0));
        }

        public void TickIdle(float dt)
        {
            foreach (var b in _balls) b.TickIdle(dt);
        }

        sealed class BallView
        {
            const float Window = 0.11f;                // follow-through after a contact
            const float SpinDegPerSecond = 720f;
            readonly GameObject _go;
            readonly Transform _squash, _spin;
            readonly TrailRenderer _trail;
            double _contactTime = -10, _launchTime = -10, _landTime = -10;
            float _normalAngle;      // world degrees
            float _spinDeg;
            bool _landed;
            Vector3 _gatherFrom, _gatherTo;
            float _gatherT = 1f;

            public BallView(Transform parent, int index)
            {
                _go = new GameObject("Ball " + index);
                _go.transform.SetParent(parent, false);
                _squash = new GameObject("Squash").transform;
                _squash.SetParent(_go.transform, false);
                _spin = new GameObject("Spin").transform;
                _spin.SetParent(_squash, false);
                var sr = Art.SpriteObj("Sprite", _spin, Art.Ball(), Color.white, 30);
                sr.transform.localScale = new Vector3(7.5f / 12f, 7.5f / 12f, 1);       // 24-unit sprite drawn at radius 7.5
                _trail = _go.AddComponent<TrailRenderer>();
                _trail.time = 0.06f;
                _trail.minVertexDistance = 0.01f;
                _trail.widthCurve = new AnimationCurve(new Keyframe(0, 0.12f), new Keyframe(1, 0f));
                _trail.startColor = new Color(1, 1, 1, 0.45f);
                _trail.endColor = new Color(1, 1, 1, 0f);
                _trail.sharedMaterial = Art.Unlit;
                _trail.sortingOrder = 29;
                _trail.emitting = false;
            }

            public void Reset(bool used)
            {
                _go.SetActive(false);
                _contactTime = _launchTime = _landTime = -10;
                _landed = false;
                _gatherT = 1f;
                _trail.Clear();
                _trail.emitting = false;
                _used = used;
            }

            bool _used;

            public void OnLaunch(double t, Vec2 dir)
            {
                _launchTime = t;
                _normalAngle = Mathf.Atan2(BoardSpace.DirToWorld(dir).y, BoardSpace.DirToWorld(dir).x) * Mathf.Rad2Deg;
            }

            public void OnContact(double t, Vec2 normal, Vec2 newDir)
            {
                _contactTime = t;
                Vector2 n = BoardSpace.DirToWorld(normal);
                _normalAngle = Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg;
            }

            public void OnLand(double t)
            {
                _landTime = t;
                _landed = true;
                _normalAngle = 90f;
            }

            public void Render(BallState s, float alpha, double now, float dt)
            {
                if (!_used || !s.Launched)
                {
                    _go.SetActive(false);
                    return;
                }
                if (!_go.activeSelf)
                {
                    _go.SetActive(true);
                    _trail.Clear();
                }
                Vec2 p = s.Landed && _landed ? s.Pos : new Vec2(s.PrevPos.X + (s.Pos.X - s.PrevPos.X) * alpha, s.PrevPos.Y + (s.Pos.Y - s.PrevPos.Y) * alpha);
                _go.transform.localPosition = BoardSpace.ToWorld(p, -0.1f);
                _trail.emitting = !s.Landed;
                Vector2 v = BoardSpace.DirToWorld(s.Dir);
                float velAngle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
                float axis, along, across;
                double since = now - _contactTime;
                double sinceLand = now - _landTime;
                double sinceKick = now - _launchTime;
                if (s.Landed)
                {
                    float u = Mathf.Clamp01((float)(sinceLand / 0.13));
                    axis = 90f;
                    along = u < 0.45f ? Mathf.Lerp(0.6f, 1.14f, Ease.OutQuad(u / 0.45f)) : Mathf.Lerp(1.14f, 1f, Ease.InOutQuad((u - 0.45f) / 0.55f));
                    across = u < 0.45f ? Mathf.Lerp(1.42f, 0.9f, Ease.OutQuad(u / 0.45f)) : Mathf.Lerp(0.9f, 1f, Ease.InOutQuad((u - 0.45f) / 0.55f));
                }
                else if (since >= 0 && since < Window)
                {
                    float u = (float)(since / Window);
                    if (u < 0.4f)
                    {
                        float k = Ease.OutQuad(u / 0.4f);
                        axis = _normalAngle;
                        along = Mathf.Lerp(0.66f, 1.18f, k);
                        across = Mathf.Lerp(1.3f, 0.86f, k);
                    }
                    else
                    {
                        float k = Ease.InOutQuad((u - 0.4f) / 0.6f);
                        axis = Mathf.LerpAngle(_normalAngle, NearestHalfTurn(_normalAngle, velAngle), k);
                        along = Mathf.Lerp(1.18f, 1.08f, k);
                        across = Mathf.Lerp(0.86f, 0.93f, k);
                    }
                }
                else if (sinceKick >= 0 && sinceKick < 0.13)
                {
                    // pressed against the foot, then shot out stretched
                    float u = (float)(sinceKick / 0.13);
                    axis = velAngle;
                    if (u < 0.35f) { float k = Ease.OutQuad(u / 0.35f); along = Mathf.Lerp(0.78f, 1.34f, k); across = Mathf.Lerp(1.22f, 0.78f, k); }
                    else { float k = Ease.InOutQuad((u - 0.35f) / 0.65f); along = Mathf.Lerp(1.34f, 1.08f, k); across = Mathf.Lerp(0.78f, 0.93f, k); }
                }
                else
                {
                    axis = velAngle;
                    along = 1.08f;
                    across = 0.93f;
                }
                _squash.localRotation = Quaternion.Euler(0, 0, axis);
                _squash.localScale = new Vector3(along, across, 1);
                if (!s.Landed) _spinDeg -= SpinDegPerSecond * dt * Mathf.Sign(v.x == 0 ? 1 : v.x);
                _spin.localRotation = Quaternion.Euler(0, 0, _spinDeg - axis);
            }

            public void Gather(float targetX)
            {
                if (!_go.activeSelf) return;
                _gatherFrom = _go.transform.localPosition;
                _gatherTo = BoardSpace.ToWorld(targetX, 706, -0.1f);
                _gatherT = 0f;
            }

            public void TickIdle(float dt)
            {
                if (_gatherT >= 1f || !_go.activeSelf) return;
                _gatherT = Mathf.Min(1f, _gatherT + dt / 0.45f);
                float k = Ease.OutCubic(_gatherT);
                Vector3 p = Vector3.Lerp(_gatherFrom, _gatherTo, k);
                p.y += Mathf.Sin(Mathf.PI * Mathf.Min(1f, _gatherT * 1.6f)) * 8f * BoardSpace.Scale * (1f - _gatherT);
                float roll = (_gatherTo.x - _gatherFrom.x) / (7.5f * BoardSpace.Scale) * Mathf.Rad2Deg;
                _spin.localRotation = Quaternion.Euler(0, 0, _spinDeg - roll * k - 90f);
                _go.transform.localPosition = p;
                _squash.localRotation = Quaternion.Euler(0, 0, 90f);
                _squash.localScale = Vector3.one;
            }

            static float NearestHalfTurn(float from, float to)
            {
                // an ellipse looks the same after 180 degrees: take the closest equivalent axis
                float d = Mathf.DeltaAngle(from, to);
                if (d > 90f) d -= 180f;
                if (d < -90f) d += 180f;
                return from + d;
            }
        }
    }
}
