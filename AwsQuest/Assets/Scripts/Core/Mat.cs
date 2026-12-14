using System.Collections.Generic;
using UnityEngine;

/// <summary>Materiales compartidos (se reutilizan para que el celular pueda agrupar el dibujado).</summary>
public static class Mat
{
    static Shader toon, outline, fx, decal, water, sky;
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
    static Texture2D softDot, ring, solid;

    static Shader Find(ref Shader s, string name)
    {
        if (s == null) s = Shader.Find(name);
        return s;
    }

    static string Key(string kind, Color c, float a = 0, float b = 0)
    {
        return kind + ColorUtility.ToHtmlStringRGBA(c) + a.ToString("0.00") + b.ToString("0.00");
    }

    /// <summary>Material con cel shading. wind &gt; 0 hace que se balancee (vegetación).</summary>
    public static Material Toon(Color c, float wind = 0f, Color? emission = null)
    {
        Color e = emission ?? Color.clear;
        string k = Key("toon", c, wind) + ColorUtility.ToHtmlStringRGBA(e);
        Material m;
        if (cache.TryGetValue(k, out m)) return m;
        m = new Material(Find(ref toon, "AWSQuest/Toon"));
        m.SetColor("_Color", c);
        m.SetFloat("_Wind", wind);
        m.SetColor("_Emission", e);
        m.enableInstancing = true;
        cache[k] = m;
        return m;
    }

    /// <summary>Material de personaje con contorno. Cada personaje usa los suyos para poder parpadear al recibir daño.</summary>
    public static Material Character(Color c, float outlineWidth = 0.03f, Color? emission = null)
    {
        Color e = emission ?? Color.clear;
        string k = Key("char", c, outlineWidth) + ColorUtility.ToHtmlStringRGBA(e);
        Material m;
        if (cache.TryGetValue(k, out m)) return m;
        m = new Material(Find(ref outline, "AWSQuest/ToonOutline"));
        m.SetColor("_Color", c);
        m.SetFloat("_Outline", outlineWidth);
        m.SetColor("_Emission", e);
        m.SetColor("_RimColor", new Color(1f, 1f, 1f, 0.55f));
        m.enableInstancing = true;
        cache[k] = m;
        return m;
    }

    /// <summary>Material de personaje que usa el color de cada vértice (mallas orgánicas de Cody).</summary>
    public static Material CharacterVC(float outlineWidth = 0.025f)
    {
        string k = "charvc" + outlineWidth.ToString("0.000");
        Material m;
        if (cache.TryGetValue(k, out m)) return m;
        m = new Material(Find(ref outline, "AWSQuest/ToonOutline"));
        m.SetColor("_Color", Color.white);
        m.SetFloat("_UseVC", 1f);
        m.SetFloat("_Outline", outlineWidth);
        m.SetColor("_RimColor", new Color(1f, 1f, 1f, 0.5f));
        cache[k] = m;
        return m;
    }

    public static Material Terrain()
    {
        Material m;
        if (cache.TryGetValue("terrain", out m)) return m;
        m = new Material(Find(ref toon, "AWSQuest/Toon"));
        m.SetColor("_Color", Color.white);
        m.SetFloat("_UseVC", 1f);
        m.SetColor("_RimColor", new Color(1, 1, 1, 0f));
        m.SetColor("_ShadeColor", new Color(0.66f, 0.68f, 0.86f));
        m.SetColor("_Color", new Color(1.12f, 1.12f, 1.1f));
        m.mainTexture = DetailNoise();
        cache["terrain"] = m;
        return m;
    }

    /// <summary>Holograma de cartel de servicio (icono + cuadro del color de la categoría).</summary>
    public static Material Hologram(Texture icon, Color tile, Color glow)
    {
        var sh = Shader.Find("AWSQuest/Hologram");
        if (sh == null) return Toon(tile);
        var m = new Material(sh);
        m.mainTexture = icon;
        m.SetColor("_Color", tile);
        m.SetColor("_Glow", glow);
        return m;
    }

    public static Material FX(Color c)
    {
        string k = Key("fx", c);
        Material m;
        if (cache.TryGetValue(k, out m)) return m;
        m = new Material(Find(ref fx, "AWSQuest/FX"));
        m.SetColor("_Color", c);
        m.mainTexture = SoftDot;
        cache[k] = m;
        return m;
    }

    /// <summary>Material aditivo nuevo (no compartido) para efectos que cambian de color o se desvanecen.</summary>
    public static Material FXInstance(Color c, Texture tex = null)
    {
        var m = new Material(Find(ref fx, "AWSQuest/FX"));
        m.SetColor("_Color", c);
        m.mainTexture = tex != null ? tex : SoftDot;
        return m;
    }

    public static Material DecalInstance(Color c, Texture tex)
    {
        var m = new Material(Find(ref decal, "AWSQuest/Decal"));
        m.SetColor("_Color", c);
        m.mainTexture = tex;
        return m;
    }

    public static Material Water()
    {
        Material m;
        if (cache.TryGetValue("water", out m)) return m;
        m = new Material(Find(ref water, "AWSQuest/Water"));
        cache["water"] = m;
        return m;
    }

    public static Material Sky()
    {
        Material m;
        if (cache.TryGetValue("sky", out m)) return m;
        m = new Material(Find(ref sky, "AWSQuest/Sky"));
        cache["sky"] = m;
        return m;
    }

    static float Noise(float x, float y)
    {
        return Mathf.PerlinNoise(x * 0.09f + 50f, y * 0.09f + 50f) * 0.6f + Mathf.PerlinNoise(x * 0.31f + 97f, y * 0.31f + 83f) * 0.4f;
    }

    /// <summary>Ruido suave para dar textura a la hierba y la tierra.</summary>
    static Texture2D DetailNoise()
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGB24, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // Ruido sin costuras: mezcla de cuatro copias desplazadas
                float fx = (float)x / n, fy = (float)y / n;
                float v = Noise(x, y) * (1 - fx) * (1 - fy) + Noise(x - n, y) * fx * (1 - fy)
                        + Noise(x, y - n) * (1 - fx) * fy + Noise(x - n, y - n) * fx * fy;
                float g = 0.8f + v * 0.2f;
                tex.SetPixel(x, y, new Color(g * 0.98f, g, g * 0.95f));
            }
        tex.Apply();
        return tex;
    }

    /// <summary>Punto suave (degradado radial) para partículas y brillos.</summary>
    public static Texture2D SoftDot
    {
        get
        {
            if (softDot == null) softDot = Radial(64, (d) => Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f));
            return softDot;
        }
    }

    /// <summary>Anillo para ondas expansivas y círculos de ataque.</summary>
    public static Texture2D Ring
    {
        get
        {
            if (ring == null)
                ring = Radial(128, (d) =>
                {
                    float edge = Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.1f);
                    float fill = d < 0.9f ? 0.28f * d : 0f;
                    return Mathf.Max(edge, fill);
                });
            return ring;
        }
    }

    public static Texture2D Solid
    {
        get
        {
            if (solid == null)
            {
                solid = new Texture2D(4, 4);
                var px = new Color[16];
                for (int i = 0; i < px.Length; i++) px[i] = Color.white;
                solid.SetPixels(px);
                solid.Apply();
            }
            return solid;
        }
    }

    static Texture2D Radial(int size, System.Func<float, float> alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                tex.SetPixel(x, y, new Color(1, 1, 1, d > 1f ? 0f : alpha(d)));
            }
        tex.Apply();
        return tex;
    }

    /// <summary>Hace parpadear en blanco todos los renderers de un personaje (efecto de golpe).</summary>
    public static void SetFlash(Renderer[] renderers, MaterialPropertyBlock block, float amount)
    {
        block.SetFloat("_Flash", amount);
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].SetPropertyBlock(block);
    }
}
