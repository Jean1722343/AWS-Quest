using System.Collections.Generic;
using UnityEngine;

/// <summary>Iconos dibujados por código (servicios de AWS, acciones, corazones...). Blancos, para teñirlos con Image.color.</summary>
public static class Icons
{
    const int S = 128;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    static Sprite rounded, roundedSmall;

    public static Sprite Get(string id)
    {
        Sprite s;
        if (cache.TryGetValue(id, out s)) return s;
        var a = new float[S * S];
        switch (id)
        {
            case "s3": Bucket(a); break;
            case "ec2": Chip(a); break;
            case "dynamo": Database(a); break;
            case "cloudfront": Globe(a); break;
            case "iam": Key(a); break;
            case "lambda": Lambda(a); break;
            case "attack": Sword(a); break;
            case "dodge": Dash(a); break;
            case "potion": Potion(a); break;
            case "menu": Menu(a); break;
            case "map": MapIcon(a); break;
            case "emote": Smile(a); break;
            case "ranking": Trophy(a); break;
            case "heart": Heart(a, 1f); break;
            case "heart_bg": Heart(a, 1.0f); Hollow(a, Heart(new float[S * S], 0.7f)); break;
            case "orb": Disc(a, 64, 64, 46); break;
            case "mic":
                Ring(a, 64, 66, 27, 8);
                Erase(a, (x, y) => 66f - y);                       // del aro solo queda la mitad de abajo: el soporte
                Box(a, 51, 62, 77, 98); Disc(a, 64, 98, 13); Disc(a, 64, 62, 13);   // la cápsula
                Line(a, 64, 39, 64, 22, 8); Line(a, 44, 20, 84, 20, 8);            // el pie
                break;
            case "ring": Ring(a, 64, 64, 59, 7); break;
            case "burst": Poly(a, Star()); break;
            case "arrow": Poly(a, new[] { new Vector2(64, 120), new Vector2(110, 62), new Vector2(80, 62), new Vector2(80, 10), new Vector2(48, 10), new Vector2(48, 62), new Vector2(18, 62) }); break;
            case "diamond": Diamond(a); break;
            case "user": Disc(a, 64, 88, 20); Plot(a, (x, y) => { float dx = (x - 64) / 40f, dy = (y - 22) / 38f; return y > 60 ? 1f : (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * 30f; }); break;
            case "api": Line(a, 44, 24, 24, 64, 9); Line(a, 24, 64, 44, 104, 9); Line(a, 84, 24, 104, 64, 9); Line(a, 104, 64, 84, 104, 9); Line(a, 72, 100, 56, 28, 8); break;
            case "lb": Ring(a, 64, 64, 46, 8); Line(a, 34, 64, 94, 64, 8); Line(a, 64, 64, 90, 90, 8); Line(a, 64, 64, 90, 38, 8); Disc(a, 34, 64, 10); break;
            case "logs": Box(a, 30, 14, 98, 114); Erase(a, (x, y) => Mathf.Max(Mathf.Max(38 - x, x - 90), Mathf.Max(22 - y, y - 106))); for (int k = 0; k < 4; k++) Box(a, 46, 34 + k * 18, 82, 42 + k * 18); break;
            case "shield": Poly(a, new[] { new Vector2(64, 118), new Vector2(108, 100), new Vector2(102, 46), new Vector2(64, 10), new Vector2(26, 46), new Vector2(20, 100) }); Erase(a, (x, y) => { float d = Mathf.Abs(x - 64) + Mathf.Abs(y - 68) - 26; return d; }); break;
            case "stream": for (int k = 0; k < 3; k++) Plot(a, (x, y) => Mathf.Abs(y - (36 + k * 28) - Mathf.Sin(x * 0.09f) * 9f) - 5f); break;
            case "disk": Ellipse(a, 64, 98, 40, 13, 8); Ellipse(a, 64, 30, 40, 13, 8); Line(a, 24, 30, 24, 98, 8); Line(a, 104, 30, 104, 98, 8); break;
            case "jump": Poly(a, new[] { new Vector2(64, 118), new Vector2(108, 70), new Vector2(80, 70), new Vector2(80, 36), new Vector2(48, 36), new Vector2(48, 70), new Vector2(20, 70) }); Box(a, 30, 12, 98, 24); break;
            case "bolt": Poly(a, new[] { new Vector2(74, 120), new Vector2(30, 58), new Vector2(60, 58), new Vector2(50, 8), new Vector2(98, 72), new Vector2(68, 72) }); break;
            case "kick":   // bota con líneas de velocidad
                Poly(a, new[] { new Vector2(44, 120), new Vector2(82, 120), new Vector2(84, 66), new Vector2(104, 56), new Vector2(120, 40), new Vector2(120, 22), new Vector2(44, 22) });
                Box(a, 44, 8, 120, 16);
                Line(a, 8, 96, 30, 96, 7); Line(a, 4, 72, 30, 72, 7); Line(a, 10, 48, 30, 48, 7);
                break;
            case "cloud": Disc(a, 46, 58, 24); Disc(a, 72, 70, 30); Disc(a, 94, 56, 20); Box(a, 26, 36, 108, 60); break;
            default: Disc(a, 64, 64, 40); break;
        }
        s = ToSprite(a);
        cache[id] = s;
        return s;
    }

    /// <summary>Rectángulo redondeado (9-slice) para paneles y botones.</summary>
    public static Sprite Rounded
    {
        get
        {
            if (rounded == null) rounded = MakeRounded(96, 30);
            return rounded;
        }
    }

    public static Sprite RoundedSmall
    {
        get
        {
            if (roundedSmall == null) roundedSmall = MakeRounded(48, 14);
            return roundedSmall;
        }
    }

    static Sprite MakeRounded(int size, float r)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float dx = Mathf.Max(r - px, 0f, px - (size - r));
                float dy = Mathf.Max(r - py, 0f, py - (size - r));
                float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(0.5f - d)));
            }
        tex.Apply();
        float b = r + 2;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    static Sprite ToSprite(float[] a)
    {
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[S * S];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(1, 1, 1, Mathf.Clamp01(a[i]));
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
    }

    // ------------------------------------------------------------------ Primitivas con antialias

    static void Plot(float[] a, System.Func<float, float, float> sdf)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float v = Mathf.Clamp01(0.5f - sdf(x + 0.5f, y + 0.5f));
                if (v > a[x + y * S]) a[x + y * S] = v;
            }
    }

    static void Erase(float[] a, System.Func<float, float, float> sdf)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float v = Mathf.Clamp01(0.5f - sdf(x + 0.5f, y + 0.5f));
                a[x + y * S] *= 1f - v;
            }
    }

    static void Hollow(float[] a, float[] inner)
    {
        for (int i = 0; i < a.Length; i++) a[i] = Mathf.Clamp01(a[i] - inner[i]) + inner[i] * 0.25f;
    }

    static void Disc(float[] a, float cx, float cy, float r) { Plot(a, (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r); }

    static void Ring(float[] a, float cx, float cy, float r, float w)
    {
        Plot(a, (x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - w / 2f);
    }

    static void Ellipse(float[] a, float cx, float cy, float rx, float ry, float w)
    {
        Plot(a, (x, y) =>
        {
            float nx = (x - cx) / rx, ny = (y - cy) / ry;
            float k = Mathf.Sqrt(nx * nx + ny * ny);
            return Mathf.Abs(k - 1f) * Mathf.Min(rx, ry) - w / 2f;
        });
    }

    static void Box(float[] a, float x0, float y0, float x1, float y1)
    {
        Plot(a, (x, y) => Mathf.Max(Mathf.Max(x0 - x, x - x1), Mathf.Max(y0 - y, y - y1)));
    }

    static void Line(float[] a, float x0, float y0, float x1, float y1, float w)
    {
        Plot(a, (x, y) =>
        {
            var p = new Vector2(x, y);
            var p0 = new Vector2(x0, y0);
            var d = new Vector2(x1 - x0, y1 - y0);
            float t = Mathf.Clamp01(Vector2.Dot(p - p0, d) / d.sqrMagnitude);
            return Vector2.Distance(p, p0 + d * t) - w / 2f;
        });
    }

    static void Poly(float[] a, Vector2[] pts)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                bool inside = false;
                float minD = float.MaxValue;
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                {
                    if ((pts[i].y > p.y) != (pts[j].y > p.y) &&
                        p.x < (pts[j].x - pts[i].x) * (p.y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x) inside = !inside;
                    var d = pts[i] - pts[j];
                    float t = Mathf.Clamp01(Vector2.Dot(p - pts[j], d) / d.sqrMagnitude);
                    minD = Mathf.Min(minD, Vector2.Distance(p, pts[j] + d * t));
                }
                float sd = inside ? -minD : minD;
                float v = Mathf.Clamp01(0.5f - sd);
                if (v > a[x + y * S]) a[x + y * S] = v;
            }
    }

    // ------------------------------------------------------------------ Iconos

    static Vector2[] Star()
    {
        var pts = new Vector2[16];
        for (int i = 0; i < 16; i++)
        {
            float ang = i * Mathf.PI * 2f / 16f + Mathf.PI / 2f;
            float r = i % 2 == 0 ? 56f : 24f;
            pts[i] = new Vector2(64 + Mathf.Cos(ang) * r, 64 + Mathf.Sin(ang) * r);
        }
        return pts;
    }

    static void Bucket(float[] a)
    {
        Poly(a, new[] { new Vector2(30, 92), new Vector2(98, 92), new Vector2(86, 26), new Vector2(42, 26) });
        Erase(a, (x, y) => Mathf.Max(Mathf.Abs(x - 64) - 30, Mathf.Abs(y - 70) - 4));
        Ellipse(a, 64, 94, 36, 10, 7);
    }

    static void Chip(float[] a)
    {
        Box(a, 36, 36, 92, 92);
        Erase(a, (x, y) => Mathf.Max(Mathf.Abs(x - 64) - 18, Mathf.Abs(y - 64) - 18));
        Box(a, 52, 52, 76, 76);
        for (int i = 0; i < 4; i++)
        {
            float o = 44 + i * 13;
            Box(a, o - 3, 18, o + 3, 36); Box(a, o - 3, 92, o + 3, 110);
            Box(a, 18, o - 3, 36, o + 3); Box(a, 92, o - 3, 110, o + 3);
        }
    }

    static void Database(float[] a)
    {
        Box(a, 30, 30, 98, 96);
        Erase(a, (x, y) => Mathf.Max(Mathf.Abs(x - 64) - 28, Mathf.Abs(y - 63) - 30));
        Disc(a, 64, 96, 0);
        for (int i = 0; i < 3; i++) Ellipse(a, 64, 96 - i * 32, 34, 11, 7);
        Erase(a, (x, y) => (x - 64) * (x - 64) / (30f * 30f) + (y - 96) * (y - 96) / (8f * 8f) - 1f);
        Ellipse(a, 64, 96, 34, 11, 7);
    }

    static void Globe(float[] a)
    {
        Ring(a, 64, 64, 42, 8);
        Ellipse(a, 64, 64, 18, 42, 7);
        Line(a, 22, 64, 106, 64, 7);
        Line(a, 30, 84, 98, 84, 6);
        Line(a, 30, 44, 98, 44, 6);
    }

    static void Key(float[] a)
    {
        Ring(a, 42, 64, 20, 11);
        Box(a, 58, 59, 108, 69);
        Box(a, 88, 69, 96, 84);
        Box(a, 100, 69, 108, 80);
    }

    static void Lambda(float[] a)
    {
        // λ (la textura crece hacia arriba)
        Line(a, 34, 104, 56, 104, 10);
        Line(a, 54, 104, 94, 26, 12);
        Line(a, 92, 26, 106, 26, 10);
        Line(a, 70, 74, 34, 26, 12);
    }

    static void Sword(float[] a)
    {
        Line(a, 34, 34, 92, 92, 13);
        Poly(a, new[] { new Vector2(86, 86), new Vector2(108, 108), new Vector2(96, 82) });
        Line(a, 28, 50, 50, 28, 10);
        Line(a, 22, 22, 36, 36, 9);
    }

    static void Dash(float[] a)
    {
        Line(a, 30, 34, 58, 64, 11); Line(a, 58, 64, 30, 94, 11);
        Line(a, 62, 34, 90, 64, 11); Line(a, 90, 64, 62, 94, 11);
    }

    static void Potion(float[] a)
    {
        Disc(a, 64, 52, 32);
        Box(a, 54, 78, 74, 100);
        Box(a, 48, 98, 80, 108);
        Erase(a, (x, y) => Mathf.Min(Mathf.Max(Mathf.Abs(x - 64) - 4, Mathf.Abs(y - 52) - 16), Mathf.Max(Mathf.Abs(x - 64) - 16, Mathf.Abs(y - 52) - 4)));
    }

    static void Menu(float[] a)
    {
        for (int i = 0; i < 3; i++) Line(a, 32, 40 + i * 24, 96, 40 + i * 24, 11);
    }

    static void MapIcon(float[] a)
    {
        Ring(a, 64, 64, 42, 8);
        Poly(a, new[] { new Vector2(64, 100), new Vector2(76, 64), new Vector2(64, 70), new Vector2(52, 64) });
        Poly(a, new[] { new Vector2(64, 28), new Vector2(72, 60), new Vector2(64, 56), new Vector2(56, 60) });
    }

    static void Smile(float[] a)
    {
        Ring(a, 64, 64, 42, 8);
        Disc(a, 50, 76, 6); Disc(a, 78, 76, 6);
        Plot(a, (x, y) =>
        {
            float d = Mathf.Abs(Mathf.Sqrt((x - 64) * (x - 64) + (y - 66) * (y - 66)) - 24) - 4;
            return y > 60 ? Mathf.Max(d, 60 - y + 6) : d;
        });
    }

    static void Trophy(float[] a)
    {
        Poly(a, new[] { new Vector2(38, 104), new Vector2(90, 104), new Vector2(84, 70), new Vector2(72, 60), new Vector2(56, 60), new Vector2(44, 70) });
        Box(a, 58, 34, 70, 62);
        Box(a, 44, 24, 84, 34);
        Ring(a, 34, 86, 12, 6); Ring(a, 94, 86, 12, 6);
    }

    static float[] Heart(float[] a, float scale)
    {
        System.Func<float, float, float> sdf = (x, y) =>
        {
            float px = (x - 64) / (40f * scale), py = (y - 58) / (40f * scale);
            float l = Mathf.Sqrt(px * px + py * py);
            // corazón implícito clásico: (x²+y²-1)³ - x²y³ ≤ 0
            float q = Mathf.Pow(px * px + py * py - 1f, 3f) - px * px * py * py * py;
            return q * 18f * scale + (l > 1.6f ? 5f : 0f);
        };
        Plot(a, sdf);
        return a;
    }

    static void Diamond(float[] a)
    {
        Poly(a, new[] { new Vector2(64, 112), new Vector2(104, 64), new Vector2(64, 16), new Vector2(24, 64) });
    }
}
