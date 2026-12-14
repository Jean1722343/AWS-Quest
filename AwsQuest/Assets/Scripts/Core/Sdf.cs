using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mallas orgánicas a partir de funciones de distancia (SDF) con "surface nets":
/// formas suaves de una sola pieza para los personajes, con color por vértice.
/// </summary>
public static class Sdf
{
    public static float Ellipsoid(Vector3 p, Vector3 c, Vector3 r)
    {
        Vector3 q = new Vector3((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z);
        return (q.magnitude - 1f) * Mathf.Min(r.x, Mathf.Min(r.y, r.z));
    }

    public static float Sphere(Vector3 p, Vector3 c, float r) { return Vector3.Distance(p, c) - r; }

    /// <summary>Unión suave (los volúmenes se funden como arcilla).</summary>
    public static float SMin(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
        return Mathf.Lerp(b, a, h) - k * h * (1f - h);
    }

    public static Mesh Build(Func<Vector3, float> f, Func<Vector3, Color> color, Vector3 min, Vector3 max, float step)
    {
        int nx = Mathf.CeilToInt((max.x - min.x) / step) + 1;
        int ny = Mathf.CeilToInt((max.y - min.y) / step) + 1;
        int nz = Mathf.CeilToInt((max.z - min.z) / step) + 1;
        var v = new float[nx * ny * nz];
        Func<int, int, int, int> I = (x, y, z) => x + nx * (y + ny * z);
        for (int z = 0; z < nz; z++)
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                    v[I(x, y, z)] = f(min + new Vector3(x, y, z) * step);

        var cellVert = new Dictionary<int, int>();
        var verts = new List<Vector3>();
        var cols = new List<Color>();
        var norms = new List<Vector3>();
        int[,] edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
        var corner = new Vector3[8];
        var cv = new float[8];
        for (int z = 0; z < nz - 1; z++)
            for (int y = 0; y < ny - 1; y++)
                for (int x = 0; x < nx - 1; x++)
                {
                    int inside = 0;
                    for (int c = 0; c < 8; c++)
                    {
                        int dx = c & 1, dy = (c >> 1) & 1, dz = (c >> 2) & 1;
                        cv[c] = v[I(x + dx, y + dy, z + dz)];
                        corner[c] = new Vector3(x + dx, y + dy, z + dz);
                        if (cv[c] < 0f) inside++;
                    }
                    if (inside == 0 || inside == 8) continue;
                    Vector3 sum = Vector3.zero;
                    int n = 0;
                    for (int e = 0; e < 12; e++)
                    {
                        float a = cv[edges[e, 0]], b = cv[edges[e, 1]];
                        if ((a < 0f) == (b < 0f)) continue;
                        float t = a / (a - b);
                        sum += Vector3.Lerp(corner[edges[e, 0]], corner[edges[e, 1]], t);
                        n++;
                    }
                    Vector3 p = min + (sum / n) * step;
                    cellVert[I(x, y, z)] = verts.Count;
                    verts.Add(p);
                    cols.Add(color(p));
                    const float h = 0.01f;
                    var g = new Vector3(f(p + Vector3.right * h) - f(p - Vector3.right * h),
                                        f(p + Vector3.up * h) - f(p - Vector3.up * h),
                                        f(p + Vector3.forward * h) - f(p - Vector3.forward * h));
                    norms.Add(g.normalized);
                }

        var tris = new List<int>();
        for (int z = 1; z < nz - 1; z++)
            for (int y = 1; y < ny - 1; y++)
                for (int x = 1; x < nx - 1; x++)
                {
                    float a = v[I(x, y, z)];
                    for (int axis = 0; axis < 3; axis++)
                    {
                        int bx = x + (axis == 0 ? 1 : 0), by = y + (axis == 1 ? 1 : 0), bz = z + (axis == 2 ? 1 : 0);
                        if (bx >= nx || by >= ny || bz >= nz) continue;
                        float b = v[I(bx, by, bz)];
                        if ((a < 0f) == (b < 0f)) continue;
                        int c0, c1, c2, c3;
                        if (axis == 0) { c0 = I(x, y - 1, z - 1); c1 = I(x, y, z - 1); c2 = I(x, y, z); c3 = I(x, y - 1, z); }
                        else if (axis == 1) { c0 = I(x - 1, y, z - 1); c1 = I(x, y, z - 1); c2 = I(x, y, z); c3 = I(x - 1, y, z); }
                        else { c0 = I(x - 1, y - 1, z); c1 = I(x, y - 1, z); c2 = I(x, y, z); c3 = I(x - 1, y, z); }
                        int i0, i1, i2, i3;
                        if (!cellVert.TryGetValue(c0, out i0) || !cellVert.TryGetValue(c1, out i1) ||
                            !cellVert.TryGetValue(c2, out i2) || !cellVert.TryGetValue(c3, out i3)) continue;
                        AddTri(tris, verts, norms, i0, i1, i2);
                        AddTri(tris, verts, norms, i0, i2, i3);
                    }
                }

        var mesh = new Mesh();
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddTri(List<int> tris, List<Vector3> v, List<Vector3> n, int a, int b, int c)
    {
        // Orienta el triángulo según el gradiente (normal hacia fuera)
        Vector3 face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
        Vector3 avg = n[a] + n[b] + n[c];
        if (Vector3.Dot(face, avg) < 0f) { tris.Add(a); tris.Add(c); tris.Add(b); }
        else { tris.Add(a); tris.Add(b); tris.Add(c); }
    }
}
