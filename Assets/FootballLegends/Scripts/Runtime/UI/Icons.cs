using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FootballLegends.UI
{
    public enum IconKind
    {
        Back, Pause, Play, Menu, Gear, Coin, Gem, Trophy, Ball, Shield, Career, Transfer,
        Star, Store, Target, Tactics, Chart, Check, Lock, Close, Bell, Fire, Whistle, Crown,
    }

    /// <summary>
    /// Koddan chiziladigan vektor ikon (24×24 koordinata tizimida, Painter2D bilan).
    /// Rang USS'dagi <c>color</c> dan olinadi — shrift va rasm fayllariga bog'liq emas,
    /// istalgan o'lchamda tiniq.
    /// </summary>
    public sealed class Icon : VisualElement
    {
        private IconKind _kind;
        private Color? _override;

        public Icon(IconKind kind, float size = 24, Color? color = null)
        {
            _kind = kind;
            _override = color;
            AddToClassList("icon");
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public IconKind Kind
        {
            get => _kind;
            set
            {
                _kind = value;
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext ctx)
        {
            var r = contentRect;
            if (r.width <= 0) return;
            var s = Mathf.Min(r.width, r.height) / 24f;
            var o = new Vector2((r.width - 24 * s) / 2, (r.height - 24 * s) / 2);
            var color = _override ?? resolvedStyle.color;
            var p = ctx.painter2D;
            p.strokeColor = color;
            p.fillColor = color;
            p.lineWidth = 2.2f * s;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            Vector2 V(float x, float y) => o + new Vector2(x * s, y * s);

            void Poly(bool fill, bool close, params float[] xy)
            {
                p.BeginPath();
                p.MoveTo(V(xy[0], xy[1]));
                for (var i = 2; i < xy.Length; i += 2) p.LineTo(V(xy[i], xy[i + 1]));
                if (close) p.ClosePath();
                if (fill) p.Fill();
                else p.Stroke();
            }
            void Circle(float cx, float cy, float rad, bool fill)
            {
                p.BeginPath();
                p.Arc(V(cx, cy), rad * s, 0, 360);
                p.ClosePath();
                if (fill) p.Fill();
                else p.Stroke();
            }
            void RoundRect(float x, float y, float w, float h, float rad, bool fill)
            {
                p.BeginPath();
                p.MoveTo(V(x + rad, y));
                p.LineTo(V(x + w - rad, y));
                p.ArcTo(V(x + w, y), V(x + w, y + rad), rad * s);
                p.LineTo(V(x + w, y + h - rad));
                p.ArcTo(V(x + w, y + h), V(x + w - rad, y + h), rad * s);
                p.LineTo(V(x + rad, y + h));
                p.ArcTo(V(x, y + h), V(x, y + h - rad), rad * s);
                p.LineTo(V(x, y + rad));
                p.ArcTo(V(x, y), V(x + rad, y), rad * s);
                p.ClosePath();
                if (fill) p.Fill();
                else p.Stroke();
            }

            switch (_kind)
            {
                case IconKind.Back: Poly(false, false, 15, 5, 8, 12, 15, 19); break;
                case IconKind.Pause: RoundRect(6, 5, 4, 14, 1, true); RoundRect(14, 5, 4, 14, 1, true); break;
                case IconKind.Play: Poly(true, true, 8, 5, 19, 12, 8, 19); break;
                case IconKind.Close: Poly(false, false, 6, 6, 18, 18); Poly(false, false, 18, 6, 6, 18); break;
                case IconKind.Check: Poly(false, false, 5, 12.5f, 10, 17, 19, 7); break;
                case IconKind.Menu:
                    for (var i = 0; i < 3; i++) Poly(false, false, 5, 7 + i * 5, 19, 7 + i * 5);
                    break;
                case IconKind.Gear:
                    for (var i = 0; i < 8; i++)
                    {
                        var a = i * Mathf.PI / 4;
                        Poly(false, false, 12 + Mathf.Cos(a) * 6.5f, 12 + Mathf.Sin(a) * 6.5f, 12 + Mathf.Cos(a) * 9.5f, 12 + Mathf.Sin(a) * 9.5f);
                    }
                    Circle(12, 12, 6, false);
                    Circle(12, 12, 2.4f, true);
                    break;
                case IconKind.Coin:
                    Circle(12, 12, 9, true);
                    p.strokeColor = new Color(1, 1, 1, 0.55f);
                    p.lineWidth = 1.6f * s;
                    Circle(12, 12, 6, false);
                    break;
                case IconKind.Gem: Poly(true, true, 12, 3, 20, 9, 12, 21, 4, 9); break;
                case IconKind.Trophy:
                    Poly(true, true, 7, 4, 17, 4, 16, 11, 12, 14, 8, 11);
                    Poly(false, false, 7, 6, 4, 6, 4.5f, 9, 7.5f, 10.5f);
                    Poly(false, false, 17, 6, 20, 6, 19.5f, 9, 16.5f, 10.5f);
                    Poly(false, false, 12, 14, 12, 18);
                    RoundRect(8, 18, 8, 3, 1, true);
                    break;
                case IconKind.Ball:
                    Circle(12, 12, 9, false);
                    Poly(true, true, 12, 8, 15.3f, 10.4f, 14, 14.3f, 10, 14.3f, 8.7f, 10.4f);
                    Poly(false, false, 12, 8, 12, 3);
                    Poly(false, false, 15.3f, 10.4f, 20.3f, 9);
                    Poly(false, false, 14, 14.3f, 17, 19);
                    Poly(false, false, 10, 14.3f, 7, 19);
                    Poly(false, false, 8.7f, 10.4f, 3.7f, 9);
                    break;
                case IconKind.Shield: Poly(true, true, 12, 3, 20, 6, 19, 14, 12, 21, 5, 14, 4, 6); break;
                case IconKind.Career:
                    Circle(12, 8, 4, true);
                    Poly(true, true, 4, 21, 5, 16, 9, 13.5f, 15, 13.5f, 19, 16, 20, 21);
                    break;
                case IconKind.Transfer:
                    Poly(false, false, 4, 8, 19, 8); Poly(false, false, 15, 4, 19, 8, 15, 12);
                    Poly(false, false, 20, 16, 5, 16); Poly(false, false, 9, 12, 5, 16, 9, 20);
                    break;
                case IconKind.Star:
                    {
                        var pts = new List<float>();
                        for (var i = 0; i < 10; i++)
                        {
                            var a = -Mathf.PI / 2 + i * Mathf.PI / 5;
                            var rad = i % 2 == 0 ? 9.5f : 4;
                            pts.Add(12 + Mathf.Cos(a) * rad);
                            pts.Add(12.5f + Mathf.Sin(a) * rad);
                        }
                        Poly(true, true, pts.ToArray());
                        break;
                    }
                case IconKind.Store:
                    RoundRect(4, 8, 16, 13, 2, true);
                    p.strokeColor = color;
                    Poly(false, false, 8.5f, 8, 8.5f, 6, 12, 3.5f, 15.5f, 6, 15.5f, 8);
                    break;
                case IconKind.Target:
                    Circle(12, 12, 9, false); Circle(12, 12, 5, false); Circle(12, 12, 1.8f, true); break;
                case IconKind.Tactics:
                    RoundRect(4, 3, 16, 18, 2, false);
                    Circle(9, 9, 1.6f, true); Circle(15, 15, 1.6f, true);
                    Poly(false, false, 9, 15, 14, 9); Poly(false, false, 11, 9, 14, 9, 14, 12);
                    break;
                case IconKind.Chart:
                    RoundRect(4, 13, 4, 7, 1, true); RoundRect(10, 8, 4, 12, 1, true); RoundRect(16, 4, 4, 16, 1, true); break;
                case IconKind.Lock:
                    RoundRect(5, 11, 14, 10, 2, true);
                    Poly(false, false, 8, 11, 8, 8, 12, 4.5f, 16, 8, 16, 11);
                    break;
                case IconKind.Bell:
                    Poly(true, true, 12, 3, 17, 6.5f, 17.5f, 13, 20, 17, 4, 17, 6.5f, 13, 7, 6.5f);
                    Circle(12, 19.5f, 2, true);
                    break;
                case IconKind.Fire: Poly(true, true, 12, 2, 18, 10, 17, 17, 12, 21, 7, 17, 6, 12, 9, 13, 10, 7); break;
                case IconKind.Whistle:
                    Circle(10, 14, 6, false);
                    Poly(false, false, 14, 9.5f, 20, 7, 21, 10, 15.5f, 12);
                    Circle(10, 14, 1.5f, true);
                    break;
                case IconKind.Crown: Poly(true, true, 3, 8, 8, 12, 12, 5, 16, 12, 21, 8, 19, 18, 5, 18); break;
            }
        }
    }

    /// <summary>
    /// Koddan yaratiladigan gradient fon teksturalari (UI Toolkit USS'da gradient yo'q).
    /// Bir xil ranglar uchun tekstura keshda qayta ishlatiladi.
    /// </summary>
    public static class Gfx
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        /// <summary>Chiziqli gradient. <paramref name="angle"/>: 0 — chapdan o'ngga, 90 — tepadan pastga.</summary>
        public static Texture2D Linear(Color from, Color to, float angle = 90)
        {
            var key = $"L{from}{to}{angle}";
            if (Cache.TryGetValue(key, out var tex) && tex != null) return tex;
            const int size = 64;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), -Mathf.Sin(angle * Mathf.Deg2Rad));
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var uv = new Vector2(x / (size - 1f) - 0.5f, y / (size - 1f) - 0.5f);
                var t = Mathf.Clamp01(Vector2.Dot(uv, dir) / (Mathf.Abs(dir.x) * 0.5f + Mathf.Abs(dir.y) * 0.5f) * 0.5f + 0.5f);
                tex.SetPixel(x, y, Color.Lerp(from, to, t));
            }
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>Radial yog'du: markazda <paramref name="inner"/>, chetda shaffof.</summary>
        public static Texture2D Glow(Color inner)
        {
            var key = $"G{inner}";
            if (Cache.TryGetValue(key, out var tex) && tex != null) return tex;
            const int size = 128;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var d = new Vector2(x - size / 2f, y - size / 2f).magnitude / (size / 2f);
                var c = inner;
                c.a *= Mathf.SmoothStep(1, 0, d);
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        public static T Gradient<T>(this T e, string from, string to, float angle = 90) where T : VisualElement
        {
            e.style.backgroundImage = new StyleBackground(Linear(Hex.Color(from), Hex.Color(to), angle));
            return e;
        }

        /// <summary>Elementning orqasiga yumshoq rangli yog'du qo'shadi.</summary>
        public static VisualElement GlowLayer(string color, float alpha = 0.35f)
        {
            var glow = new VisualElement { pickingMode = PickingMode.Ignore };
            glow.AddToClassList("glow");
            glow.style.backgroundImage = new StyleBackground(Glow(Hex.Color(color, alpha)));
            return glow;
        }
    }
}
