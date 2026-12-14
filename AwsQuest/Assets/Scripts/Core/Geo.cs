using System.Collections.Generic;
using UnityEngine;

/// <summary>Construcción de piezas 3D: primitivas de Unity y algunas mallas procedurales.</summary>
public static class Geo
{
    static readonly Dictionary<PrimitiveType, Mesh> primitives = new Dictionary<PrimitiveType, Mesh>();
    static Mesh cone, pyramid, quad;

    public static Mesh Primitive(PrimitiveType type)
    {
        Mesh m;
        if (primitives.TryGetValue(type, out m) && m != null) return m;
        var go = GameObject.CreatePrimitive(type);
        m = go.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(go);
        primitives[type] = m;
        return m;
    }

    public static GameObject Mesh(Mesh mesh, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat,
                                  Vector3 euler = default(Vector3))
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        return go;
    }

    public static GameObject Part(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material mat,
                                  Vector3 euler = default(Vector3))
    {
        return Mesh(Primitive(type), parent, name, pos, scale, mat, euler);
    }

    public static GameObject Box(Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
    {
        return Part(PrimitiveType.Cube, p, "Box", pos, scale, m, euler);
    }

    public static GameObject Ball(Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
    {
        return Part(PrimitiveType.Sphere, p, "Ball", pos, scale, m, euler);
    }

    public static GameObject Cyl(Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
    {
        return Part(PrimitiveType.Cylinder, p, "Cyl", pos, scale, m, euler);
    }

    public static GameObject Caps(Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
    {
        return Part(PrimitiveType.Capsule, p, "Caps", pos, scale, m, euler);
    }

    public static GameObject ConeObj(Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
    {
        return Mesh(Cone, p, "Cone", pos, scale, m, euler);
    }

    public static GameObject PyramidObj(Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default(Vector3))
    {
        return Mesh(Pyramid, p, "Roof", pos, scale, m, euler);
    }

    /// <summary>Pivote vacío (para articular brazos, piernas, cola...).</summary>
    public static Transform Pivot(Transform parent, string name, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    /// <summary>Cono de base 1 x 1 y altura 1, con la base en y = 0.</summary>
    public static Mesh Cone
    {
        get
        {
            if (cone == null) cone = MakeCone(10);
            return cone;
        }
    }

    /// <summary>Pirámide de 4 lados (tejados).</summary>
    public static Mesh Pyramid
    {
        get
        {
            if (pyramid == null) pyramid = MakeCone(4);
            return pyramid;
        }
    }

    /// <summary>Plano horizontal de 1 x 1 centrado (círculos en el suelo).</summary>
    public static Mesh FlatQuad
    {
        get
        {
            if (quad == null)
            {
                quad = new Mesh();
                quad.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) };
                quad.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
                quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                quad.RecalculateNormals();
                quad.RecalculateBounds();
            }
            return quad;
        }
    }

    static Mesh MakeCone(int sides)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        float offset = sides == 4 ? Mathf.PI / 4f : 0f;
        for (int i = 0; i < sides; i++)
        {
            float a0 = offset + i * Mathf.PI * 2f / sides;
            float a1 = offset + (i + 1) * Mathf.PI * 2f / sides;
            var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f);
            var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
            int b = verts.Count;
            verts.Add(p0); verts.Add(Vector3.up); verts.Add(p1);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            b = verts.Count;
            verts.Add(p0); verts.Add(p1); verts.Add(Vector3.zero);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
        }
        var m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    /// <summary>Texto 3D que siempre mira a la cámara.</summary>
    public static TextMesh Label(Transform parent, string text, Vector3 localPos, float size, Color color)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var tm = go.AddComponent<TextMesh>();
        tm.font = UIFactory.Font;
        go.GetComponent<MeshRenderer>().sharedMaterial = UIFactory.Font.material;
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        go.AddComponent<Billboard>();
        return tm;
    }
}

/// <summary>Orienta el objeto hacia la cámara.</summary>
public class Billboard : MonoBehaviour
{
    Renderer r;
    bool isText, init;
    Vector3 baseScale;

    void LateUpdate()
    {
        var cam = CameraRig.Cam;
        if (cam == null) return;
        transform.rotation = cam.transform.rotation;
        if (!init) { init = true; r = GetComponent<Renderer>(); isText = GetComponent<TextMesh>() != null; baseScale = transform.localScale; }
        if (r != null && isText)
        {
            // Los textos flotantes se ocultan si la cámara está pegada o muy lejos, y de cerca no crecen:
            // a menos de 11 m se encogen con la distancia para ocupar siempre lo mismo en pantalla.
            float d = Vector3.Distance(cam.transform.position, transform.position);
            r.enabled = d > 3.2f && d < 75f && (Game.I == null || Game.I.cam == null || (!Game.I.cam.titleMode && !Game.I.CinematicActive));
            transform.localScale = baseScale * Mathf.Clamp(d / 11f, 0.25f, 1f);
        }
    }
}
