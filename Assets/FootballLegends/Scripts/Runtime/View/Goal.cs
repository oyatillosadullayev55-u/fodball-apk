using System.Collections.Generic;
using FootballLegends.Core;
using UnityEngine;

namespace FootballLegends.View
{
    /// <summary>Darvoza: ustunlar, to'sin va to'lqinlanadigan to'r (chiziqli mesh).</summary>
    public sealed class Goal : MonoBehaviour
    {
        private Mesh _net;
        private Vector3[] _base;
        private Vector3[] _current;
        private float _strength;
        private float _age;
        private Vector2 _hit;

        /// <param name="side">+1 — o'ng (+x) darvoza, -1 — chap.</param>
        public static Goal Create(Transform parent, int side)
        {
            var go = new GameObject(side > 0 ? "Goal East" : "Goal West");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(side * (float)Pitch.HalfLength, 0, 0);
            // Lokal +x — to'r chuqurligi (maydondan tashqariga).
            go.transform.localRotation = Quaternion.Euler(0, side > 0 ? 0 : 180, 0);
            var goal = go.AddComponent<Goal>();
            goal.Build();
            return goal;
        }

        private void Build()
        {
            float hw = (float)Pitch.GoalHalfWidth, h = (float)Pitch.GoalHeight, depth = (float)Pitch.GoalDepth;
            var white = MaterialKit.Emissive(Color.white, 0.35f);
            const float r = 0.06f;

            void Bar(Vector3 a, Vector3 b, float radius)
            {
                var bar = MaterialKit.Primitive(PrimitiveType.Cylinder, transform, white, "Bar");
                var dir = b - a;
                bar.transform.localPosition = (a + b) / 2;
                bar.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                bar.transform.localScale = new Vector3(radius * 2, dir.magnitude / 2, radius * 2);
            }
            foreach (var z in new[] { -hw, hw })
            {
                Bar(new Vector3(0, 0, z), new Vector3(0, h, z), r);
                Bar(new Vector3(0, h, z), new Vector3(depth * 0.6f, h, z), r * 0.5f);
                Bar(new Vector3(depth * 0.6f, h, z), new Vector3(depth, 0, z), r * 0.5f);
            }
            Bar(new Vector3(0, h, -hw), new Vector3(0, h, hw), r);

            // To'r: tom, orqa va yonlar.
            var points = new List<Vector3>();
            const float cell = 0.26f;
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var nu = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / cell));
                var nv = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, d) / cell));
                Vector3 At(int i, int j) => Vector3.Lerp(Vector3.Lerp(a, b, i / (float)nu), Vector3.Lerp(d, c, i / (float)nu), j / (float)nv);
                for (var i = 0; i <= nu; i++)
                for (var j = 0; j <= nv; j++)
                {
                    if (i < nu) { points.Add(At(i, j)); points.Add(At(i + 1, j)); }
                    if (j < nv) { points.Add(At(i, j)); points.Add(At(i, j + 1)); }
                }
            }
            Vector3 BackTop(float z) => new Vector3(depth * 0.6f, h, z);
            Vector3 BackBottom(float z) => new Vector3(depth, 0, z);
            Quad(new Vector3(0, h, -hw), new Vector3(0, h, hw), BackTop(hw), BackTop(-hw));
            Quad(BackTop(-hw), BackTop(hw), BackBottom(hw), BackBottom(-hw));
            foreach (var z in new[] { -hw, hw }) Quad(new Vector3(0, h, z), BackTop(z), BackBottom(z), new Vector3(0, 0, z));

            _base = points.ToArray();
            _current = (Vector3[])_base.Clone();
            _net = new Mesh { name = "Net", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            _net.vertices = _current;
            var colors = new Color[_base.Length];
            for (var i = 0; i < colors.Length; i++) colors[i] = new Color(0.92f, 0.95f, 1f, 0.6f);
            _net.colors = colors;
            var indices = new int[_base.Length];
            for (var i = 0; i < indices.Length; i++) indices[i] = i;
            _net.SetIndices(indices, MeshTopology.Lines, 0);
            _net.RecalculateBounds();

            var netGo = new GameObject("Net");
            netGo.transform.SetParent(transform, false);
            netGo.AddComponent<MeshFilter>().sharedMesh = _net;
            netGo.AddComponent<MeshRenderer>().sharedMaterial = MaterialKit.Unlit;
        }

        /// <summary>To'pga tekkan nuqtada to'rni tebratadi (dunyo koordinatasi).</summary>
        public void Ripple(Vector3 worldPoint)
        {
            var local = transform.InverseTransformPoint(worldPoint);
            _hit = new Vector2(local.z, local.y);
            _strength = 1;
            _age = 0;
        }

        private void Update()
        {
            if (_strength <= 0) return;
            _age += Time.deltaTime;
            _strength = Mathf.Max(0, _strength - Time.deltaTime * 0.7f);
            var depth = (float)Pitch.GoalDepth;
            for (var i = 0; i < _base.Length; i++)
            {
                var p = _base[i];
                var d = Vector2.Distance(new Vector2(p.z, p.y), _hit);
                // Old ramka qimirlamaydi, orqa qism to'lqinlanadi.
                var push = p.x / depth * Mathf.Exp(-d * 0.9f) * Mathf.Cos(_age * 18 - d * 3) * _strength * 0.55f;
                _current[i] = new Vector3(p.x + push, p.y, p.z);
            }
            _net.vertices = _current;
        }
    }
}
