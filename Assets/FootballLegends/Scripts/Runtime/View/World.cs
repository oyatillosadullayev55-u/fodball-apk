using System.Collections.Generic;
using FootballLegends.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace FootballLegends.View
{
    /// <summary>
    /// Butun 3D dunyo: maydon, stadion, tomoshabinlar, projektorlar, darvozalar, yorug'lik va kamera.
    /// Bir marta quriladi; match va penalti rejimlari uni qayta ishlatadi.
    /// </summary>
    public sealed class World : MonoBehaviour
    {
        public Camera Camera { get; private set; }
        public Goal[] Goals { get; private set; }
        public Crowd Crowd { get; private set; }
        public Transform Root { get; private set; }

        private Light _sun;
        private readonly List<Material> _scrolling = new List<Material>();

        public static World Create(Transform parent, int quality)
        {
            var go = new GameObject("World");
            go.transform.SetParent(parent, false);
            var world = go.AddComponent<World>();
            world.Build(quality);
            world.SetVisible(false);
            return world;
        }

        public void SetVisible(bool visible)
        {
            Root.gameObject.SetActive(visible);
            Camera.enabled = visible;
        }

        public void SetQuality(int level)
        {
            if (_sun == null) return;
            _sun.shadows = level == 0 ? LightShadows.None : level == 1 ? LightShadows.Hard : LightShadows.Soft;
            Crowd.Density = level == 0 ? 0.45f : level == 1 ? 0.75f : 1f;
            // Soya faqat kamera atrofida: uzoq tribunalar soyasi sezilmaydi, lekin qimmat.
            QualitySettings.shadowDistance = level >= 2 ? 85 : 60;
            QualitySettings.shadowCascades = level >= 2 ? 2 : 1;
        }

        private void Build(int quality)
        {
            Root = new GameObject("Scene").transform;
            Root.SetParent(transform, false);

            // Tungi atmosfera.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex.Color("#2E4570");
            RenderSettings.ambientEquatorColor = Hex.Color("#18253F");
            RenderSettings.ambientGroundColor = Hex.Color("#10200F");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex.Color("#0B1A3A");
            RenderSettings.fogStartDistance = 140;
            RenderSettings.fogEndDistance = 380;

            var camGo = new GameObject("Broadcast Camera");
            camGo.transform.SetParent(transform, false);
            Camera = camGo.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = Hex.Color("#060D20");
            Camera.fieldOfView = 40;
            Camera.nearClipPlane = 0.1f;
            Camera.farClipPlane = 600;
            camGo.AddComponent<AudioListener>();
            camGo.tag = "MainCamera";
            // Sahnada boshqa kamera bo'lsa (SampleScene), u bizniki bilan to'qnashmasin.
            foreach (var other in FindObjectsByType<Camera>())
            {
                if (other == Camera) continue;
                other.gameObject.SetActive(false);
            }

            BuildLights(quality);
            BuildPitch(quality);
            BuildStands();
            BuildFloodlights();
            BuildCornerFlags();
            // Yuzlab statik bloklar (tribuna, projektor, bayroq) bir necha draw call'ga birlashtiriladi.
            // Darvozalar keyin qo'shiladi: to'r mesh'i animatsiya qilinadi.
            StaticBatchingUtility.Combine(Root.gameObject);

            Goals = new[] { Goal.Create(Root, 1), Goal.Create(Root, -1) };
            SetQuality(quality);
        }

        private void BuildLights(int quality)
        {
            var sunGo = new GameObject("Floodlight Key");
            sunGo.transform.SetParent(Root, false);
            sunGo.transform.rotation = Quaternion.Euler(52, -35, 0);
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = Hex.Color("#FFF6E8");
            _sun.intensity = 0.95f;
            _sun.shadowStrength = 0.75f;
            _sun.shadowBias = 0.03f;

            var fill = new GameObject("Floodlight Fill").AddComponent<Light>();
            fill.transform.SetParent(Root, false);
            fill.transform.rotation = Quaternion.Euler(40, 150, 0);
            fill.type = LightType.Directional;
            fill.color = Hex.Color("#A9C4FF");
            fill.intensity = 0.25f;
            fill.shadows = LightShadows.None;
        }

        private void BuildPitch(int quality)
        {
            var lengthM = (float)(Pitch.HalfLength + Textures.Margin);
            var widthM = (float)(Pitch.HalfWidth + Textures.Margin);
            var mesh = new Mesh { name = "Pitch" };
            mesh.vertices = new[]
            {
                new Vector3(-lengthM, 0, -widthM), new Vector3(lengthM, 0, -widthM),
                new Vector3(-lengthM, 0, widthM), new Vector3(lengthM, 0, widthM),
            };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var pitch = new GameObject("Pitch");
            pitch.transform.SetParent(Root, false);
            pitch.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = pitch.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialKit.Textured(Textures.Pitch(quality >= 2 ? 20 : 12), 0.12f);
            renderer.receiveShadows = true;

            MaterialKit.Box(Root, MaterialKit.Lit("#12301F", 0), new Vector3(0, -0.06f, 0), new Vector3(600, 0.1f, 600), "Ground");
        }

        private void BuildStands()
        {
            var concrete = MaterialKit.Lit("#1B2A4D", 0.05f);
            var roof = MaterialKit.Lit("#0D1730", 0.5f, 0.5f);
            var strip = MaterialKit.Emissive(Hex.Color("#DCE8FF"), 2.2f);
            var adsTexture = Textures.Advert();
            var seats = new List<Matrix4x4>();
            var innerX = (float)(Pitch.HalfLength + Textures.Margin + 1);
            var innerZ = (float)(Pitch.HalfWidth + Textures.Margin + 1);

            // (markaz, yo'nalish, uzunlik): to'rt tomon. Kamera -z tomonda — u yer pastroq.
            var sides = new[]
            {
                (new Vector3(0, 0, -innerZ), 0f, innerX * 2, 0.35f),
                (new Vector3(0, 0, innerZ), 180f, innerX * 2, 1f),
                (new Vector3(-innerX, 0, 0), 90f, innerZ * 2, 1f),
                (new Vector3(innerX, 0, 0), -90f, innerZ * 2, 1f),
            };
            foreach (var (centre, yaw, length, scale) in sides)
            {
                var stand = new GameObject("Stand").transform;
                stand.SetParent(Root, false);
                stand.localPosition = centre;
                stand.localRotation = Quaternion.Euler(0, yaw, 0);
                var rows = Mathf.RoundToInt(20 * scale);
                for (var row = 0; row < rows; row++)
                {
                    var outward = row * 1.2f;
                    var top = 1.3f + row * 0.8f;
                    // Lokal: x — tribuna bo'ylab, -z — maydondan uzoqlashish.
                    MaterialKit.Box(stand, concrete, new Vector3(0, top / 2, -outward - 0.6f),
                        new Vector3(length + outward * 0.8f, top, 1.2f));
                    for (var t = -length / 2 + 0.6f; t < length / 2 - 0.4f; t += 0.75f)
                    {
                        if (Mathf.Abs(Mathf.Repeat(t + 400, 11) - 5.5f) < 0.6f) continue; // zinapoya
                        var local = new Vector3(t, top + 0.42f, -outward - 0.6f);
                        seats.Add(Matrix4x4.TRS(stand.TransformPoint(local), stand.rotation, Vector3.one));
                    }
                }
                var backTop = 1.3f + rows * 0.8f;
                if (scale >= 1)
                {
                    var back = rows * 1.2f;
                    MaterialKit.Box(stand, roof, new Vector3(0, backTop + 5, -back * 0.55f), new Vector3(length + back, 0.5f, back * 0.75f));
                    MaterialKit.Box(stand, strip, new Vector3(0, backTop + 4.7f, -back * 0.18f), new Vector3(length + back * 0.4f, 0.2f, 0.25f));
                }

                // Maydon chetidagi LED reklama.
                var ads = MaterialKit.Textured(adsTexture, 0.4f);
                ads.EnableKeyword("_EMISSION");
                ads.SetTexture("_EmissionMap", adsTexture);
                ads.SetColor("_EmissionColor", Color.white * 0.9f);
                ads.mainTextureScale = new Vector2(length / 36f, 1);
                _scrolling.Add(ads);
                var board = MaterialKit.Box(stand, ads, new Vector3(0, 0.55f, 2.4f), new Vector3(length - 8, 1.1f, 0.2f), "LED Board");
                board.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            var crowdGo = new GameObject("Crowd");
            crowdGo.transform.SetParent(Root, false);
            Crowd = crowdGo.AddComponent<Crowd>();
            Crowd.Init(seats);
        }

        private void BuildFloodlights()
        {
            var steel = MaterialKit.Lit("#34476E", 0.4f, 0.6f);
            var bulb = MaterialKit.Emissive(Color.white, 4f);
            foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -1f, 1f })
            {
                var pos = new Vector3(x * (float)(Pitch.HalfLength + 30), 42, z * (float)(Pitch.HalfWidth + 28));
                var mast = MaterialKit.Primitive(PrimitiveType.Cylinder, Root, steel, "Mast");
                mast.transform.localPosition = new Vector3(pos.x, pos.y / 2, pos.z);
                mast.transform.localScale = new Vector3(1.1f, pos.y / 2, 1.1f);
                var head = new GameObject("Floodlight").transform;
                head.SetParent(Root, false);
                head.localPosition = pos;
                head.LookAt(new Vector3(pos.x * 0.2f, 0, pos.z * 0.2f));
                MaterialKit.Box(head, steel, Vector3.zero, new Vector3(9, 5, 0.6f));
                for (var i = 0; i < 18; i++)
                {
                    var b = MaterialKit.Box(head, bulb, new Vector3((i % 6 - 2.5f) * 1.4f, (i / 6 - 1) * 1.4f, 0.35f), new Vector3(1, 1, 0.1f));
                    b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        private void BuildCornerFlags()
        {
            var white = MaterialKit.Lit("#F4F6FF");
            var flag = MaterialKit.Lit("#F5C518");
            foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -1f, 1f })
            {
                var basePos = new Vector3(x * (float)Pitch.HalfLength, 0, z * (float)Pitch.HalfWidth);
                var pole = MaterialKit.Primitive(PrimitiveType.Cylinder, Root, white, "Corner Flag");
                pole.transform.localPosition = basePos + Vector3.up * 0.8f;
                pole.transform.localScale = new Vector3(0.05f, 0.8f, 0.05f);
                MaterialKit.Box(Root, flag, basePos + new Vector3(0, 1.45f, 0.25f), new Vector3(0.02f, 0.32f, 0.5f));
            }
        }

        public void Animate(float time, float excitement)
        {
            foreach (var m in _scrolling) m.mainTextureOffset = new Vector2(time * 0.03f % 1f, 0);
            Crowd.Excitement = excitement;
        }
    }
}
