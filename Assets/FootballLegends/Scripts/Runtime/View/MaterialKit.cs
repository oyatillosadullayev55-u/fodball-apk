using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FootballLegends.View
{
    /// <summary>
    /// Materiallar koddan yaratiladi va Built-in hamda URP'da bir xil ishlaydi:
    /// lit material standart primitiv materialidan nusxa olinadi (u har doim build'ga kiradi),
    /// rang va tekstura [MainColor]/[MainTexture] orqali beriladi.
    /// </summary>
    public static class MaterialKit
    {
        private static Material _lit;
        private static Material _unlit;
        private static readonly Dictionary<(Color, float, float), Material> Cache = new Dictionary<(Color, float, float), Material>();

        public static bool IsUrp => GraphicsSettings.currentRenderPipeline != null;

        private static Material LitBase
        {
            get
            {
                if (_lit != null) return _lit;
                // Build'da shader Resources'dagi material orqali kafolatlanadi.
                var asset = Resources.Load<Material>("Materials/Lit");
                if (asset != null)
                {
                    _lit = new Material(asset) { name = "FL Lit" };
                    return _lit;
                }
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _lit = new Material(probe.GetComponent<Renderer>().sharedMaterial) { name = "FL Lit" };
                Object.Destroy(probe);
                return _lit;
            }
        }

        /// <summary>Yoritishsiz, vertex rangli material (to'r, chiziqlar, belgilar).</summary>
        public static Material Unlit
        {
            get
            {
                if (_unlit != null) return _unlit;
                var asset = Resources.Load<Material>("Materials/Unlit");
                _unlit = asset != null
                    ? new Material(asset) { name = "FL Unlit" }
                    : new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Hidden/Internal-Colored")) { name = "FL Unlit" };
                return _unlit;
            }
        }

        public static Material Lit(Color color, float smoothness = 0.3f, float metallic = 0f)
        {
            var key = (color, smoothness, metallic);
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var m = new Material(LitBase) { color = color, enableInstancing = true };
            m.SetFloat(IsUrp ? "_Smoothness" : "_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            Cache[key] = m;
            return m;
        }

        public static Material Lit(string hex, float smoothness = 0.3f, float metallic = 0f) => Lit(Hex.Color(hex), smoothness, metallic);

        public static Material Textured(Texture texture, float smoothness = 0.1f)
        {
            var m = new Material(LitBase) { mainTexture = texture, color = Color.white };
            m.SetFloat(IsUrp ? "_Smoothness" : "_Glossiness", smoothness);
            return m;
        }

        public static Material Emissive(Color color, float intensity)
        {
            var m = new Material(LitBase) { color = color };
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }

        public static Material UnlitColor(Color color)
        {
            var m = new Material(Unlit) { color = color };
            return m;
        }

        /// <summary>Kollayderisiz primitiv.</summary>
        public static GameObject Primitive(PrimitiveType type, Transform parent, Material material, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        public static GameObject Box(Transform parent, Material m, Vector3 position, Vector3 size, string name = null)
        {
            var go = Primitive(PrimitiveType.Cube, parent, m, name);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            return go;
        }
    }
}
