using UnityEngine;
using UnityEngine.Rendering;

namespace FootballLegends.View
{
    public sealed class Kit
    {
        public string Shirt, Shorts, Socks, Trim, Boots, Skin, Hair;
        public bool Keeper;

        public static Kit Home(bool keeper) => keeper
            ? new Kit { Shirt = "#B8EE2F", Shorts = "#1D2B12", Socks = "#B8EE2F", Trim = "#1D2B12", Boots = "#14161F", Keeper = true }
            : new Kit { Shirt = "#F2F4FB", Shorts = "#F2F4FB", Socks = "#F2F4FB", Trim = "#D4AF37", Boots = "#F5C518" };

        public static Kit Away(bool keeper) => keeper
            ? new Kit { Shirt = "#FF9F12", Shorts = "#20170A", Socks = "#FF9F12", Trim = "#20170A", Boots = "#14161F", Keeper = true }
            : new Kit { Shirt = "#A50044", Shorts = "#0F3D8C", Socks = "#0F3D8C", Trim = "#F5C518", Boots = "#FF5A36" };
    }

    public struct Pose
    {
        /// <summary>Yugurish fazasi.</summary>
        public float Stride;
        /// <summary>0..1 — qadam kengligi (tezlikdan).</summary>
        public float Run;
        /// <summary>0..1 — zarba harakati qoldig'i.</summary>
        public float Kick;
        /// <summary>0..1 — sirpanib tackle.</summary>
        public float Tackle;
        /// <summary>-1..1 — darvozabon sakrashi (o'ziga nisbatan yon).</summary>
        public float Dive;
        /// <summary>0..1 — gol bayrami.</summary>
        public float Cheer;
    }

    /// <summary>
    /// Primitivlardan yig'ilgan futbolchi: bo'g'imli oyoq-qo'llar, protsedural yugurish,
    /// zarba, tackle, sakrash va bayram animatsiyalari.
    /// </summary>
    public sealed class PlayerRig : MonoBehaviour
    {
        private const float HipHeight = 0.9f;
        private static readonly string[] Skins = { "#EEBF9A", "#D39A6E", "#A46C47", "#6B432E" };
        private static readonly string[] Hairs = { "#171009", "#3B2615", "#0B0B0D", "#8A5A2B", "#C79A55" };
        private static Material _shadowMaterial;

        private Transform _body;
        private Transform _shadow;
        private Transform[] _hips, _knees, _shoulders, _elbows;

        public static PlayerRig Create(Transform parent, Kit kit, int variant, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var rig = root.AddComponent<PlayerRig>();
            kit.Skin ??= Skins[variant % Skins.Length];
            kit.Hair ??= Hairs[variant * 3 % Hairs.Length];
            rig.Build(kit);
            return rig;
        }

        private void Build(Kit kit)
        {
            var shirt = MaterialKit.Lit(kit.Shirt, 0.25f);
            var shorts = MaterialKit.Lit(kit.Shorts, 0.25f);
            var socks = MaterialKit.Lit(kit.Socks, 0.2f);
            var trim = MaterialKit.Lit(kit.Trim, 0.4f);
            var skin = MaterialKit.Lit(kit.Skin, 0.35f);
            var hair = MaterialKit.Lit(kit.Hair, 0.15f);
            var boots = MaterialKit.Lit(kit.Boots, 0.6f);

            _body = Joint(transform, "Body", new Vector3(0, HipHeight, 0));
            Part(_body, PrimitiveType.Capsule, shorts, new Vector3(0, 0, 0), new Vector3(0.38f, 0.16f, 0.26f));
            Part(_body, PrimitiveType.Capsule, shirt, new Vector3(0, 0.32f, 0), new Vector3(0.44f, 0.3f, 0.28f));
            Part(_body, PrimitiveType.Cylinder, trim, new Vector3(0, 0.55f, 0), new Vector3(0.14f, 0.02f, 0.14f));
            Part(_body, PrimitiveType.Cylinder, skin, new Vector3(0, 0.6f, 0), new Vector3(0.1f, 0.05f, 0.1f));
            Part(_body, PrimitiveType.Sphere, skin, new Vector3(0, 0.76f, 0), new Vector3(0.24f, 0.27f, 0.25f));
            Part(_body, PrimitiveType.Sphere, hair, new Vector3(0, 0.81f, -0.02f), new Vector3(0.255f, 0.21f, 0.25f));

            _hips = new Transform[2];
            _knees = new Transform[2];
            _shoulders = new Transform[2];
            _elbows = new Transform[2];
            for (var i = 0; i < 2; i++)
            {
                var side = i == 0 ? -1 : 1;
                _hips[i] = Joint(_body, "Hip", new Vector3(side * 0.1f, -0.04f, 0));
                Part(_hips[i], PrimitiveType.Capsule, shorts, new Vector3(0, -0.12f, 0), new Vector3(0.17f, 0.14f, 0.17f));
                Part(_hips[i], PrimitiveType.Capsule, skin, new Vector3(0, -0.3f, 0), new Vector3(0.13f, 0.12f, 0.13f));
                _knees[i] = Joint(_hips[i], "Knee", new Vector3(0, -0.42f, 0));
                Part(_knees[i], PrimitiveType.Capsule, socks, new Vector3(0, -0.2f, 0), new Vector3(0.12f, 0.2f, 0.12f));
                Part(_knees[i], PrimitiveType.Cube, boots, new Vector3(0, -0.43f, 0.05f), new Vector3(0.12f, 0.08f, 0.26f));

                _shoulders[i] = Joint(_body, "Shoulder", new Vector3(side * 0.26f, 0.48f, 0));
                Part(_shoulders[i], PrimitiveType.Capsule, shirt, new Vector3(0, -0.1f, 0), new Vector3(0.13f, 0.12f, 0.13f));
                Part(_shoulders[i], PrimitiveType.Capsule, kit.Keeper ? shirt : skin, new Vector3(0, -0.24f, 0), new Vector3(0.09f, 0.08f, 0.09f));
                _elbows[i] = Joint(_shoulders[i], "Elbow", new Vector3(0, -0.3f, 0));
                Part(_elbows[i], PrimitiveType.Capsule, kit.Keeper ? shirt : skin, new Vector3(0, -0.12f, 0), new Vector3(0.08f, 0.12f, 0.08f));
                if (kit.Keeper) Part(_elbows[i], PrimitiveType.Sphere, MaterialKit.Lit("#F4F6FF"), new Vector3(0, -0.27f, 0), new Vector3(0.12f, 0.14f, 0.08f));
            }

            // Yumshoq kontakt soyasi: soyalar o'chiq bo'lsa ham o'yinchi yerga "tegadi".
            if (_shadowMaterial == null)
            {
                _shadowMaterial = MaterialKit.UnlitColor(Color.white);
                _shadowMaterial.mainTexture = Textures.Radial(new Color(0, 0, 0, 0.55f));
            }
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(shadow.GetComponent<Collider>());
            shadow.name = "Contact Shadow";
            _shadow = shadow.transform;
            _shadow.SetParent(transform, false);
            _shadow.localPosition = new Vector3(0, 0.015f, 0);
            _shadow.localRotation = Quaternion.Euler(90, 0, 0);
            _shadow.localScale = Vector3.one * 1.1f;
            var r = shadow.GetComponent<Renderer>();
            r.sharedMaterial = _shadowMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        private static void Part(Transform parent, PrimitiveType type, Material m, Vector3 position, Vector3 scale)
        {
            var go = MaterialKit.Primitive(type, parent, m);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
        }

        public void Apply(Pose p)
        {
            var swing = Mathf.Sin(p.Stride) * 55f * p.Run;
            for (var i = 0; i < 2; i++)
            {
                var s = i == 0 ? swing : -swing;
                _hips[i].localRotation = Quaternion.Euler(-s, 0, 0);
                var knee = Mathf.Max(0, -Mathf.Cos(p.Stride + i * Mathf.PI)) * 80f * p.Run + 3;
                _knees[i].localRotation = Quaternion.Euler(knee, 0, 0);
                var arm = (i == 0 ? swing : -swing) * 0.9f;
                var side = i == 0 ? -1 : 1;
                _shoulders[i].localRotation = Quaternion.Euler(arm, 0, side * (7 + p.Cheer * 150));
                _elbows[i].localRotation = Quaternion.Euler(-(15 + p.Run * 60) * (1 - p.Cheer), 0, 0);
            }
            if (p.Kick > 0)
            {
                // O'ng oyoq bilan zarba: orqaga tortish, keyin oldinga silkitish.
                var t = 1 - p.Kick;
                var hip = t < 0.35f ? 50 * (t / 0.35f) : 50 - 130 * ((t - 0.35f) / 0.65f);
                _hips[1].localRotation = Quaternion.Euler(hip, 0, 0);
                _knees[1].localRotation = Quaternion.Euler(25 * p.Kick, 0, 0);
            }
            var bob = Mathf.Abs(Mathf.Cos(p.Stride)) * 0.055f * p.Run;
            _body.localRotation = Quaternion.Euler(p.Run * 11 - p.Tackle * 65, Mathf.Sin(p.Stride) * 5 * p.Run, 0);
            _body.localPosition = new Vector3(0, HipHeight - p.Tackle * 0.5f + bob, 0);
            _shadow.localPosition = new Vector3(0, 0.015f, 0);

            if (Mathf.Abs(p.Dive) > 0.001f)
            {
                var amount = Mathf.Abs(p.Dive);
                var side = Mathf.Sign(p.Dive);
                _body.localRotation = Quaternion.Euler(0, 0, -side * amount * 78);
                _body.localPosition = new Vector3(side * amount * 0.35f, HipHeight - amount * 0.15f, 0);
                _shadow.localPosition = new Vector3(side * amount * 0.7f, 0.015f, 0);
                for (var i = 0; i < 2; i++)
                {
                    _shoulders[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? -1 : 1) * (7 + amount * 155));
                    _elbows[i].localRotation = Quaternion.identity;
                }
            }
        }
    }
}
