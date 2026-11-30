using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FootballLegends.View
{
    /// <summary>
    /// Minglab tomoshabin GPU instancing bilan chiziladi: GameObject yo'q, har rang guruhi
    /// bir necha draw call. Gol paytida tribuna sakraydi.
    /// </summary>
    public sealed class Crowd : MonoBehaviour
    {
        private static readonly string[] Shirts = { "#F4F6FF", "#F4F6FF", "#E23E57", "#2F6BFF", "#A50044", "#F5C518", "#8794B4", "#26345C" };
        private const int Batch = 1023;

        public float Excitement { get; set; }
        /// <summary>0..1 — sekin qurilmalarda tomoshabinlar kamaytiriladi.</summary>
        public float Density { get; set; } = 1f;

        private Mesh _body, _head;
        private Material _skin;
        private readonly List<(Material material, List<Matrix4x4> seats, List<float> phases)> _groups =
            new List<(Material, List<Matrix4x4>, List<float>)>();
        private readonly Matrix4x4[] _buffer = new Matrix4x4[Batch];
        private readonly Matrix4x4[] _headBuffer = new Matrix4x4[Batch];

        public void Init(List<Matrix4x4> seats)
        {
            _body = BuildMesh("Fan Body", PrimitiveType.Capsule, new Vector3(0.42f, 0.32f, 0.36f), new Vector3(0, 0.3f, 0));
            _head = BuildMesh("Fan Head", PrimitiveType.Sphere, new Vector3(0.26f, 0.28f, 0.26f), Vector3.zero);
            _skin = MaterialKit.Lit("#B98563", 0.1f);

            var rnd = new System.Random(42);
            var materials = new List<Material>();
            foreach (var hex in Shirts)
            {
                var c = Hex.Color(hex) * 0.62f;
                c.a = 1;
                materials.Add(MaterialKit.Lit(c, 0.05f));
            }
            foreach (var m in materials) _groups.Add((m, new List<Matrix4x4>(), new List<float>()));
            foreach (var seat in seats)
            {
                if (rnd.NextDouble() < 0.06) continue;
                var g = _groups[rnd.Next(_groups.Count)];
                var scale = 0.92f + (float)rnd.NextDouble() * 0.2f;
                g.seats.Add(seat * Matrix4x4.Scale(Vector3.one * scale));
                g.phases.Add((float)rnd.NextDouble() * Mathf.PI * 2);
            }
        }

        private static Mesh BuildMesh(string name, PrimitiveType type, Vector3 scale, Vector3 offset)
        {
            var probe = GameObject.CreatePrimitive(type);
            var source = probe.GetComponent<MeshFilter>().sharedMesh;
            Destroy(probe);
            var mesh = Instantiate(source);
            mesh.name = name;
            var vertices = mesh.vertices;
            for (var i = 0; i < vertices.Length; i++) vertices[i] = Vector3.Scale(vertices[i], scale) + offset;
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void LateUpdate()
        {
            if (_body == null) return;
            var time = Time.time;
            var bounds = new Bounds(Vector3.zero, Vector3.one * 400);
            foreach (var (material, seats, phases) in _groups)
            {
                var count = Mathf.RoundToInt(seats.Count * Density);
                var bodyParams = new RenderParams(material) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
                var headParams = new RenderParams(_skin) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
                for (var start = 0; start < count; start += Batch)
                {
                    var n = Mathf.Min(Batch, count - start);
                    for (var i = 0; i < n; i++)
                    {
                        var seat = seats[start + i];
                        var jump = Excitement > 0.01f
                            ? Mathf.Max(0, Mathf.Sin(time * 10 + phases[start + i])) * 0.55f * Excitement
                            : Mathf.Sin(time * 1.6f + phases[start + i]) * 0.02f;
                        var lift = Matrix4x4.Translate(new Vector3(0, jump, 0));
                        _buffer[i] = lift * seat;
                        _headBuffer[i] = lift * seat * Matrix4x4.Translate(new Vector3(0, 0.78f, 0));
                    }
                    Graphics.RenderMeshInstanced(bodyParams, _body, 0, _buffer, n);
                    Graphics.RenderMeshInstanced(headParams, _head, 0, _headBuffer, n);
                }
            }
        }
    }
}
