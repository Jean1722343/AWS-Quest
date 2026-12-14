using UnityEngine;

/// <summary>Efectos visuales creados por código: partículas, ondas, rayos, números de daño...</summary>
public static class VFX
{
    public static void Burst(Vector3 pos, Color color, int count = 18, float speed = 6f, float size = 0.5f, float life = 0.6f, float gravity = 0f)
    {
        var go = new GameObject("Burst");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = life;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.1f));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat.FX(Color.white);
        ps.Emit(count);
        Object.Destroy(go, life + 0.3f);
    }

    /// <summary>Polvo al correr o aterrizar.</summary>
    public static void Dust(Vector3 pos, int count = 6)
    {
        Burst(pos + Vector3.up * 0.2f, new Color(0.95f, 0.92f, 0.85f, 0.6f), count, 1.5f, 0.6f, 0.5f, -0.05f);
    }

    static Mesh arc;

    /// <summary>Media luna para las estelas de los golpes.</summary>
    static Mesh Arc
    {
        get
        {
            if (arc != null) return arc;
            const int seg = 24;
            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var cols = new System.Collections.Generic.List<Color>();
            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float t = (float)i / seg;
                float a = Mathf.Lerp(-100f, 100f, t) * Mathf.Deg2Rad;
                float w = Mathf.Sin(t * Mathf.PI);
                Vector3 dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                verts.Add(dir * (1f - 0.35f * w));
                verts.Add(dir * 1.05f);
                uvs.Add(new Vector2(t, 0)); uvs.Add(new Vector2(t, 1));
                var c = new Color(1, 1, 1, w * t);
                cols.Add(c); cols.Add(c);
                if (i < seg)
                {
                    int b = i * 2;
                    tris.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 });
                }
            }
            arc = new Mesh();
            arc.SetVertices(verts);
            arc.SetUVs(0, uvs);
            arc.SetColors(cols);
            arc.SetTriangles(tris, 0);
            arc.RecalculateBounds();
            return arc;
        }
    }

    /// <summary>Estela de corte (media luna brillante).</summary>
    public static void Slash(Vector3 pos, Quaternion rot, float size, Color color)
    {
        var go = Geo.Mesh(Arc, null, "Slash", pos, Vector3.one * size, Mat.FXInstance(color, Mat.Solid));
        go.transform.rotation = rot;
        var f = go.AddComponent<FadeScale>();
        f.from = size * 0.85f;
        f.to = size * 1.15f;
        f.duration = 0.28f;
    }

    /// <summary>Onda que se expande sobre el suelo.</summary>
    public static void Ring(Vector3 pos, Color color, float radius, float duration = 0.45f)
    {
        var go = Geo.Mesh(Geo.FlatQuad, null, "Ring", pos + Vector3.up * 0.15f, Vector3.one * 0.5f, Mat.FXInstance(color, Mat.Ring));
        var f = go.AddComponent<FadeScale>();
        f.from = 0.5f;
        f.to = radius * 2f;
        f.duration = duration;
    }

    /// <summary>Destello esférico que crece y se desvanece.</summary>
    public static void Flash(Vector3 pos, Color color, float size, float duration = 0.25f)
    {
        var go = Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), null, "Flash", pos, Vector3.one, Mat.FXInstance(color));
        go.AddComponent<Billboard>();
        var f = go.AddComponent<FadeScale>();
        f.from = size * 0.3f;
        f.to = size;
        f.duration = duration;
    }

    /// <summary>Columna de luz (subir de nivel, curarse, viajar).</summary>
    public static void Pillar(Vector3 pos, Color color, float height = 8f)
    {
        var go = Geo.Mesh(Geo.Primitive(PrimitiveType.Cylinder), null, "Pillar", pos + Vector3.up * height / 2f,
                          new Vector3(1.6f, height / 2f, 1.6f), Mat.FXInstance(color));
        var f = go.AddComponent<FadeScale>();
        f.from = 1f;
        f.to = 0.1f;
        f.duration = 0.8f;
        f.horizontalOnly = true;
        Burst(pos + Vector3.up, color, 30, 4f, 0.5f, 1f, -0.4f);
    }

    /// <summary>Rayo quebrado entre dos puntos (Lambda).</summary>
    public static void Lightning(Vector3 from, Vector3 to, Color color, float width = 0.35f)
    {
        var go = new GameObject("Lightning");
        var lr = go.AddComponent<LineRenderer>();
        const int segments = 10;
        lr.positionCount = segments + 1;
        Vector3 dir = to - from;
        Vector3 side = Vector3.Cross(dir.normalized, Vector3.up).normalized;
        if (side == Vector3.zero) side = Vector3.right;
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            Vector3 p = from + dir * t;
            if (i > 0 && i < segments) p += (side * (Random.value - 0.5f) + Vector3.up * (Random.value - 0.5f)) * 1.1f;
            lr.SetPosition(i, p);
        }
        lr.startWidth = width;
        lr.endWidth = width * 0.6f;
        lr.material = Mat.FXInstance(color, Mat.Solid);
        lr.startColor = lr.endColor = Color.white;
        go.AddComponent<FadeLine>();
        Flash(to, color, 3f);
    }

    /// <summary>Círculo de peligro que se llena antes de un ataque enemigo.</summary>
    public static GameObject Telegraph(Vector3 pos, float radius, float duration, Color color)
    {
        var go = new GameObject("Telegraph");
        go.transform.position = World.Ground(pos.x, pos.z) + Vector3.up * 0.2f;
        Geo.Mesh(Geo.FlatQuad, go.transform, "Edge", Vector3.zero, Vector3.one * radius * 2f, Mat.DecalInstance(new Color(color.r, color.g, color.b, 0.55f), Mat.Ring));
        var fill = Geo.Mesh(Geo.FlatQuad, go.transform, "Fill", Vector3.up * 0.02f, Vector3.one * 0.1f, Mat.DecalInstance(new Color(color.r, color.g, color.b, 0.35f), Mat.SoftDot));
        var g = go.AddComponent<GrowFill>();
        g.fill = fill.transform;
        g.target = radius * 2.2f;
        g.duration = duration;
        Object.Destroy(go, duration + 0.05f);
        return go;
    }

    /// <summary>Número de daño flotante.</summary>
    public static void Number(Vector3 pos, string text, Color color, float size = 0.12f)
    {
        var holder = new GameObject("Number");
        holder.transform.position = pos + new Vector3(Random.Range(-0.4f, 0.4f), 0, Random.Range(-0.4f, 0.4f));
        var tm = Geo.Label(holder.transform, text, Vector3.zero, size, color);
        tm.fontStyle = FontStyle.Bold;
        var shadow = Geo.Label(holder.transform, text, new Vector3(0.04f, -0.04f, 0.02f), size, new Color(0, 0, 0, 0.7f));
        shadow.fontStyle = FontStyle.Bold;
        holder.AddComponent<FloatUp>();
    }

    /// <summary>Estela brillante para proyectiles y saltos.</summary>
    public static TrailRenderer Trail(GameObject go, Color color, float width = 0.5f, float time = 0.3f)
    {
        var tr = go.AddComponent<TrailRenderer>();
        tr.time = time;
        tr.startWidth = width;
        tr.endWidth = 0f;
        tr.material = Mat.FXInstance(color, Mat.Solid);
        tr.startColor = Color.white;
        tr.endColor = new Color(1, 1, 1, 0);
        tr.minVertexDistance = 0.2f;
        return tr;
    }

    /// <summary>Halo brillante que sigue a un objeto.</summary>
    public static GameObject Glow(Transform parent, Color color, float size, Vector3 offset = default(Vector3))
    {
        var go = Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), parent, "Glow", offset, Vector3.one * size, Mat.FX(color));
        go.AddComponent<Billboard>();
        return go;
    }
}

// ---------------------------------------------------------------------- Componentes de efectos

public class FadeScale : MonoBehaviour
{
    public float from = 1f, to = 2f, duration = 0.4f;
    public bool horizontalOnly;
    float t;
    Material m;
    Color c;
    Vector3 baseScale;

    void Start()
    {
        var r = GetComponent<Renderer>();
        m = r.material;
        c = m.GetColor("_Color");
        baseScale = transform.localScale;
    }

    void Update()
    {
        t += Time.deltaTime / duration;
        float s = Mathf.Lerp(from, to, 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 2f));
        transform.localScale = horizontalOnly ? new Vector3(baseScale.x * s, baseScale.y, baseScale.z * s) : Vector3.one * s;
        var col = c;
        col.a = c.a * (1f - Mathf.Clamp01(t));
        m.SetColor("_Color", col);
        if (t >= 1f) Destroy(gameObject);
    }
}

public class FadeLine : MonoBehaviour
{
    float t;
    LineRenderer lr;
    void Start() { lr = GetComponent<LineRenderer>(); }
    void Update()
    {
        t += Time.deltaTime / 0.25f;
        var c = new Color(1, 1, 1, 1f - t);
        lr.startColor = lr.endColor = c;
        if (t >= 1f) Destroy(gameObject);
    }
}

public class GrowFill : MonoBehaviour
{
    public Transform fill;
    public float target, duration;
    float t;
    void Update()
    {
        t += Time.deltaTime / duration;
        fill.localScale = Vector3.one * Mathf.Lerp(0.1f, target, Mathf.Clamp01(t));
    }
}

public class FloatUp : MonoBehaviour
{
    float t;
    Vector3 start;
    TextMesh[] texts;
    void Start()
    {
        start = transform.position;
        texts = GetComponentsInChildren<TextMesh>();
    }
    void Update()
    {
        t += Time.deltaTime;
        transform.position = start + Vector3.up * (1.5f + t * 1.6f);
        float pop = t < 0.12f ? 1f + (0.12f - t) * 5f : 1f;
        transform.localScale = Vector3.one * pop;
        float a = Mathf.Clamp01(1.6f - t * 1.6f);
        foreach (var tm in texts)
        {
            var c = tm.color;
            c.a = Mathf.Min(c.a, a);
            tm.color = c;
        }
        if (t > 1f) Destroy(gameObject);
    }
}
