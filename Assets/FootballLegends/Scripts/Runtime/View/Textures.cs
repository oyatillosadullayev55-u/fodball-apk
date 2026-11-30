using FootballLegends.Core;
using UnityEngine;

namespace FootballLegends.View
{
    /// <summary>Teksturalar kodda chiziladi — tashqi asset kerak emas.</summary>
    public static class Textures
    {
        /// <summary>Maysa atrofidagi hoshiya (metr).</summary>
        public const float Margin = 6f;

        /// <summary>
        /// O'rilgan maysa va chiziqlar. Tekstura x (uzunlik) va z (en) bo'yicha maydonni
        /// hoshiya bilan qoplaydi; <paramref name="ppm"/> — metrga piksel.
        /// </summary>
        public static Texture2D Pitch(int ppm)
        {
            var lengthM = (float)(Core.Pitch.HalfLength + Margin) * 2;
            var widthM = (float)(Core.Pitch.HalfWidth + Margin) * 2;
            int w = Mathf.RoundToInt(lengthM * ppm), h = Mathf.RoundToInt(widthM * ppm);
            var pixels = new Color32[w * h];
            var dark = new Color(0.12f, 0.33f, 0.13f);
            var light = new Color(0.15f, 0.39f, 0.16f);
            var stripe = (float)(Core.Pitch.HalfLength * 2 / 18);
            var rnd = new System.Random(7);

            for (var y = 0; y < h; y++)
            {
                var zM = y / (float)ppm - widthM / 2;
                for (var x = 0; x < w; x++)
                {
                    var xM = x / (float)ppm - lengthM / 2;
                    var band = Mathf.FloorToInt((xM + 200) / stripe) % 2 == 0;
                    var c = band ? dark : light;
                    // Ko'ndalang xira yo'llar va mayda donadorlik.
                    if (Mathf.FloorToInt((zM + 200) / 6.8f) % 2 == 0) c *= 1.035f;
                    c *= 0.93f + (float)rnd.NextDouble() * 0.12f;
                    // Ko'p o'ynaladigan joylarning yeyilishi.
                    var wear = Mathf.Exp(-Sq(Mathf.Abs(xM) - (float)Core.Pitch.HalfLength + 2) / 18f - zM * zM / 30f);
                    c = Color.Lerp(c, new Color(0.42f, 0.38f, 0.22f), wear * 0.35f);
                    c.a = 1;
                    pixels[y * w + x] = c;
                }
            }

            var line = new Color32(240, 245, 238, 255);
            void Dot(float xm, float zm)
            {
                var px = Mathf.RoundToInt((xm + lengthM / 2) * ppm);
                var py = Mathf.RoundToInt((zm + widthM / 2) * ppm);
                var r = Mathf.Max(1, Mathf.RoundToInt(0.07f * ppm));
                for (var dy = -r; dy <= r; dy++)
                for (var dx = -r; dx <= r; dx++)
                {
                    int ix = px + dx, iy = py + dy;
                    if (ix >= 0 && iy >= 0 && ix < w && iy < h && dx * dx + dy * dy <= r * r) pixels[iy * w + ix] = line;
                }
            }
            void Segment(float x1, float z1, float x2, float z2)
            {
                var steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x2 - x1), Mathf.Abs(z2 - z1)) * ppm * 2);
                for (var i = 0; i <= steps; i++)
                {
                    var t = i / (float)steps;
                    Dot(Mathf.Lerp(x1, x2, t), Mathf.Lerp(z1, z2, t));
                }
            }
            void Arc(float cx, float cz, float r, float from, float to)
            {
                var steps = Mathf.CeilToInt(r * Mathf.Abs(to - from) * ppm * 2);
                for (var i = 0; i <= steps; i++)
                {
                    var a = Mathf.Lerp(from, to, i / (float)steps);
                    Dot(cx + Mathf.Cos(a) * r, cz + Mathf.Sin(a) * r);
                }
            }
            void Rect(float x1, float z1, float x2, float z2)
            {
                Segment(x1, z1, x2, z1);
                Segment(x2, z1, x2, z2);
                Segment(x2, z2, x1, z2);
                Segment(x1, z2, x1, z1);
            }

            float L = (float)Core.Pitch.HalfLength, W = (float)Core.Pitch.HalfWidth;
            Rect(-L, -W, L, W);
            Segment(0, -W, 0, W);
            Arc(0, 0, (float)Core.Pitch.CentreRadius, 0, Mathf.PI * 2);
            Disc(0, 0);
            var bend = Mathf.Acos((float)((Core.Pitch.BoxDepth - Core.Pitch.PenaltySpot) / Core.Pitch.CentreRadius));
            foreach (var s in new[] { -1f, 1f })
            {
                Rect(s * L, -(float)Core.Pitch.BoxHalfWidth, s * (L - (float)Core.Pitch.BoxDepth), (float)Core.Pitch.BoxHalfWidth);
                Rect(s * L, -(float)Core.Pitch.SmallBoxHalfWidth, s * (L - (float)Core.Pitch.SmallBoxDepth), (float)Core.Pitch.SmallBoxHalfWidth);
                var spot = s * (L - (float)Core.Pitch.PenaltySpot);
                Disc(spot, 0);
                var centre = s < 0 ? 0 : Mathf.PI;
                Arc(spot, 0, (float)Core.Pitch.CentreRadius, centre - bend, centre + bend);
                foreach (var t in new[] { -1f, 1f })
                {
                    var start = Mathf.Atan2(-t, -s) - Mathf.PI / 4;
                    Arc(s * L, t * W, 1, start, start + Mathf.PI / 2);
                }
            }

            void Disc(float x, float z)
            {
                for (var r = 0.05f; r < 0.22f; r += 0.04f) Arc(x, z, r, 0, Mathf.PI * 2);
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Pitch", anisoLevel = 8, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        private static float Sq(float v) => v * v;

        /// <summary>Klassik oq-qora to'p (beshburchak yamoqlar).</summary>
        public static Texture2D Ball()
        {
            const int w = 256, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Ball", wrapMode = TextureWrapMode.Repeat };
            var phi = (1 + Mathf.Sqrt(5)) / 2;
            var centres = new System.Collections.Generic.List<Vector3>();
            foreach (var a in new[] { -1f, 1f })
            foreach (var b in new[] { -1f, 1f })
            {
                centres.Add(new Vector3(0, a, b * phi).normalized);
                centres.Add(new Vector3(a, b * phi, 0).normalized);
                centres.Add(new Vector3(b * phi, 0, a).normalized);
            }
            for (var y = 0; y < h; y++)
            {
                var theta = (y + 0.5f) / h * Mathf.PI;
                for (var x = 0; x < w; x++)
                {
                    var ang = (x + 0.5f) / w * Mathf.PI * 2;
                    var d = new Vector3(Mathf.Cos(ang) * Mathf.Sin(theta), -Mathf.Cos(theta), Mathf.Sin(ang) * Mathf.Sin(theta));
                    var best = 0f;
                    foreach (var c in centres) best = Mathf.Max(best, Vector3.Dot(d, c));
                    var black = best > 0.93f;
                    var seam = Mathf.Abs(best - 0.93f) < 0.006f || (best > 0.8f && best < 0.806f);
                    tex.SetPixel(x, y, black ? new Color(0.08f, 0.09f, 0.14f) : seam ? new Color(0.55f, 0.57f, 0.62f) : new Color(0.97f, 0.97f, 0.99f));
                }
            }
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>LED reklama lentasi: navbatma-navbat yozuvlar.</summary>
        public static Texture2D Advert()
        {
            const int w = 1024, h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Ads", wrapMode = TextureWrapMode.Repeat };
            var colors = new[] { Hex.Color("#F5C518"), Hex.Color("#0E2A66"), Hex.Color("#2F80ED"), Hex.Color("#27C281") };
            for (var x = 0; x < w; x++)
            {
                var block = x / 256;
                for (var y = 0; y < h; y++)
                {
                    var c = colors[block % colors.Length];
                    // Matnni eslatuvchi chiziqchalar va LED katakchalari.
                    var inText = y > 10 && y < 22 && (x % 256) > 40 && (x % 256) < 216 && ((x / 7) % 3 != 0);
                    if (inText) c = block % 2 == 0 ? new Color(0.05f, 0.08f, 0.18f) : Color.white;
                    if (x % 4 == 0 || y % 4 == 0) c *= 0.75f;
                    c.a = 1;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Yumshoq doiraviy dog' (kontakt soyasi).</summary>
        public static Texture2D Radial(Color inner)
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < s; y++)
            for (var x = 0; x < s; x++)
            {
                var d = new Vector2(x - s / 2f + 0.5f, y - s / 2f + 0.5f).magnitude / (s / 2f);
                var c = inner;
                c.a *= Mathf.Clamp01(1 - d) * Mathf.Clamp01(1 - d);
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
        }
    }
}
