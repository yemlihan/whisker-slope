// Whisker Slope - procedural UI sprites with optional Resources/UI/<name>.png overrides.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhiskerSlope.UI
{
    public enum BtnColor { Green, Blue, Orange, Purple, Red, Gray, Gold }

    public static class UIC
    {
        static Color H(string hex)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString("#" + hex, out c)) c = Color.magenta;
            return c;
        }
        public static readonly Color Orange = H("FF8A2B");
        public static readonly Color Navy = H("1B365D");
        public static readonly Color Green = H("38C948");
        public static readonly Color Cream = H("FFF9F0");
        public static readonly Color Gold = H("FFC21A");
        public static readonly Color Blue = H("2E9BF0");
        public static readonly Color Purple = H("9B5DE5");
        public static readonly Color Red = H("EF4B4B");
        public static readonly Color Gray = H("9AA6B5");
        public static readonly Color White = Color.white;
        public static readonly Color Dark = H("2C4F80");

        public static Color Shade(Color c, float k)
        {
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);
        }
        public static Color Lighten(Color c, float t)
        {
            return new Color(Mathf.Lerp(c.r, 1f, t), Mathf.Lerp(c.g, 1f, t), Mathf.Lerp(c.b, 1f, t), c.a);
        }
        public static Color Base(BtnColor b)
        {
            switch (b)
            {
                case BtnColor.Green: return Green;
                case BtnColor.Blue: return Blue;
                case BtnColor.Orange: return Orange;
                case BtnColor.Purple: return Purple;
                case BtnColor.Red: return Red;
                case BtnColor.Gold: return Gold;
                default: return Gray;
            }
        }
    }

    public static class UISprites
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    font = Resources.Load<Font>("UI/Font");
                    if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return font;
            }
        }

        static string Key(string art, string kind, Color a, Color b, Color c)
        {
            return (art ?? "") + "|" + kind + "|" + ColorUtility.ToHtmlStringRGBA(a) + ColorUtility.ToHtmlStringRGBA(b) + ColorUtility.ToHtmlStringRGBA(c);
        }

        static bool TryCache(string key, string art, out Sprite s)
        {
            if (cache.TryGetValue(key, out s) && s != null) return true;
            s = null;
            if (!string.IsNullOrEmpty(art))
            {
                s = Resources.Load<Sprite>("UI/" + art);
                if (s != null) { cache[key] = s; return true; }
            }
            return false;
        }

        // ---------- public API ----------
        public static Sprite Rounded(string art, Color top, Color bottom, Color outline)
        {
            string key = Key(art, "r", top, bottom, outline);
            Sprite s;
            if (TryCache(key, art, out s)) return s;
            s = GenRounded(128, 40, 7, top, bottom, outline, true);
            cache[key] = s;
            return s;
        }

        public static Sprite Pill(string art, Color top, Color bottom, Color outline)
        {
            string key = Key(art, "p", top, bottom, outline);
            Sprite s;
            if (TryCache(key, art, out s)) return s;
            s = GenRounded(128, 63, 7, top, bottom, outline, true);
            cache[key] = s;
            return s;
        }

        public static Sprite Circle(string art, Color top, Color bottom, Color outline)
        {
            string key = Key(art, "c", top, bottom, outline);
            Sprite s;
            if (TryCache(key, art, out s)) return s;
            s = GenRounded(128, 64, 7, top, bottom, outline, true);
            cache[key] = s;
            return s;
        }

        public static Sprite Button(BtnColor c)
        {
            Color b = UIC.Base(c);
            return Rounded("btn_" + c.ToString().ToLowerInvariant(), UIC.Lighten(b, 0.30f), UIC.Shade(b, 0.88f), UIC.Navy);
        }

        public static Sprite RoundButton(BtnColor c)
        {
            Color b = UIC.Base(c);
            return Circle("btn_round_" + c.ToString().ToLowerInvariant(), UIC.Lighten(b, 0.30f), UIC.Shade(b, 0.88f), UIC.Navy);
        }

        public static Sprite Panel(Color baseColor)
        {
            return Rounded("panel_" + ColorUtility.ToHtmlStringRGB(baseColor), UIC.Lighten(baseColor, 0.25f), baseColor, UIC.Navy);
        }

        public static Sprite CreamPanel() { return Rounded("panel_cream", UIC.Cream, UIC.Shade(UIC.Cream, 0.93f), UIC.Navy); }

        // white-based sprites meant to be tinted through Image.color
        public static Sprite WhitePill() { return Pill("white_pill", Color.white, new Color(0.86f, 0.86f, 0.86f, 1f), UIC.Navy); }
        public static Sprite WhiteCircle() { return Circle("white_circle", Color.white, new Color(0.86f, 0.86f, 0.86f, 1f), UIC.Navy); }
        public static Sprite Flat(Color c) { return Rounded(null, UIC.Lighten(c, 0.18f), UIC.Shade(c, 0.9f), UIC.Navy); }
        public static Sprite FlatCircle(Color c) { return Circle(null, UIC.Lighten(c, 0.18f), UIC.Shade(c, 0.9f), UIC.Navy); }

        public static Sprite Solid()
        {
            Sprite s;
            if (cache.TryGetValue("solid", out s) && s != null) return s;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
            cache["solid"] = s;
            return s;
        }

        public static Sprite Gradient(Color top, Color bottom)
        {
            string key = Key(null, "g", top, bottom, Color.clear);
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            int h = 64;
            var tex = new Texture2D(2, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[2 * h];
            for (int y = 0; y < h; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (float)(h - 1));
                px[y * 2] = c;
                px[y * 2 + 1] = c;
            }
            tex.SetPixels(px);
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 100f);
            cache[key] = s;
            return s;
        }

        public static Sprite Star(bool filled)
        {
            string key = filled ? "star_on" : "star_off";
            Sprite s;
            if (TryCache(key, key, out s)) return s;
            float[][] outer = StarPoly(1f);
            float[][] inner = StarPoly(0.72f);
            Color fill = filled ? UIC.Gold : new Color(0.55f, 0.6f, 0.68f, 1f);
            Color line = filled ? UIC.Navy : UIC.Shade(UIC.Navy, 1.1f);
            s = GenShape(96,
                (u, v) => InPoly(outer[0], outer[1], u, v),
                (u, v) => InPoly(inner[0], inner[1], u, v),
                fill, line);
            cache[key] = s;
            return s;
        }

        public static Sprite Triangle(Color fill)
        {
            string key = Key(null, "t", fill, fill, fill);
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            float[] xs = { 0.5f, 0.06f, 0.94f };
            float[] ys = { 0.94f, 0.1f, 0.1f };
            float[] xi = new float[3];
            float[] yi = new float[3];
            for (int i = 0; i < 3; i++)
            {
                xi[i] = 0.5f + (xs[i] - 0.5f) * 0.68f;
                yi[i] = 0.38f + (ys[i] - 0.38f) * 0.68f;
            }
            s = GenShape(96, (u, v) => InPoly(xs, ys, u, v), (u, v) => InPoly(xi, yi, u, v), fill, UIC.Navy);
            cache[key] = s;
            return s;
        }

        public static Sprite Ring(Color fill)
        {
            string key = Key(null, "ring", fill, fill, fill);
            Sprite s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            s = GenShape(128,
                (u, v) => { float dx = u - 0.5f, dy = v - 0.5f; float d = Mathf.Sqrt(dx * dx + dy * dy); return d <= 0.49f && d >= 0.33f; },
                null, fill, fill);
            cache[key] = s;
            return s;
        }

        // ---------- generators ----------
        static Sprite GenRounded(int size, int radius, int ol, Color top, Color bottom, Color outline, bool gloss)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            float half = size * 0.5f;
            float rr = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - rr);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - rr);
                    float mx = Mathf.Max(qx, 0f), my = Mathf.Max(qy, 0f);
                    float d = Mathf.Sqrt(mx * mx + my * my) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rr;
                    float cov = Mathf.Clamp01(0.5f - d);
                    if (cov <= 0f) { px[y * size + x] = new Color(0, 0, 0, 0); continue; }
                    float t = (y + 0.5f) / size;
                    Color fill = Color.Lerp(bottom, top, t);
                    if (gloss && t > 0.52f && d < -(ol + 2))
                    {
                        float k = Mathf.InverseLerp(0.52f, 0.9f, t);
                        fill = Color.Lerp(fill, Color.white, 0.20f * Mathf.Clamp01(k + 0.2f));
                    }
                    float inside = Mathf.Clamp01(-d - ol + 0.5f);
                    Color col = Color.Lerp(outline, fill, inside);
                    col.a = cov;
                    px[y * size + x] = col;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            float b = Mathf.Min(radius, size / 2 - 1);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite GenShape(int size, Func<float, float, bool> outer, Func<float, float, bool> inner, Color fill, Color outline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int o = 0, n = 0;
                    for (int sy = 0; sy < 3; sy++)
                    {
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float u = (x + (sx + 0.5f) / 3f) / size;
                            float v = (y + (sy + 0.5f) / 3f) / size;
                            if (outer(u, v))
                            {
                                o++;
                                if (inner == null || inner(u, v)) n++;
                            }
                        }
                    }
                    if (o == 0) { px[y * size + x] = new Color(0, 0, 0, 0); continue; }
                    float f = (float)n / o;
                    Color c = Color.Lerp(outline, fill, f);
                    c.a = o / 9f;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static float[][] StarPoly(float scale)
        {
            float[] xs = new float[10];
            float[] ys = new float[10];
            for (int k = 0; k < 10; k++)
            {
                float ang = Mathf.PI / 2f + k * Mathf.PI / 5f;
                float r = (k % 2 == 0 ? 0.48f : 0.21f) * scale;
                xs[k] = 0.5f + Mathf.Cos(ang) * r;
                ys[k] = 0.53f + Mathf.Sin(ang) * r;
            }
            return new float[][] { xs, ys };
        }

        static bool InPoly(float[] xs, float[] ys, float x, float y)
        {
            bool inside = false;
            int n = xs.Length;
            int j = n - 1;
            for (int i = 0; i < n; i++)
            {
                if (((ys[i] > y) != (ys[j] > y)) && (x < (xs[j] - xs[i]) * (y - ys[i]) / (ys[j] - ys[i]) + xs[i]))
                    inside = !inside;
                j = i;
            }
            return inside;
        }
    }
}
