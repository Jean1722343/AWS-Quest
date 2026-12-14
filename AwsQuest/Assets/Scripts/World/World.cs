using System.Collections.Generic;
using UnityEngine;

/// <summary>Genera el mundo abierto de Nubaria: terreno, agua, vegetación, pueblos, torres y arenas.</summary>
public static class World
{
    public const float Size = 400f;
    public const float Cell = 2f;
    public const int N = 201;               // vértices por lado
    public const float WaterLevel = 0f;

    static float[] heights;
    static Color[] mapColors;

    public static Transform Root, StaticRoot, FoliageRoot;
    public static readonly List<Vector3> ChestSpots = new List<Vector3>();
    public static Transform[] Towers;
    public static GameObject GateBarrier;
    /// <summary>Cristal, haz y rocas de corrupción sobre el castillo: desaparecen al caer Lord Downtime.</summary>
    public static GameObject KeepCrown;

    public static void Purify()
    {
        if (KeepCrown != null) KeepCrown.SetActive(false);
    }
    public static readonly List<Vector2> PathA = new List<Vector2>(), PathB = new List<Vector2>();

    struct Flat { public Vector2 c; public float r; public Flat(Vector2 c, float r) { this.c = c; this.r = r; } }
    static readonly List<Flat> flats = new List<Flat>();

    // ------------------------------------------------------------------ Altura

    static float S(float a, float b, float t)
    {
        t = Mathf.Clamp01((t - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    static float Raw(float x, float z)
    {
        float n1 = Mathf.PerlinNoise(x * 0.011f + 100f, z * 0.011f + 100f);
        float n2 = Mathf.PerlinNoise(x * 0.035f + 20f, z * 0.035f + 70f);
        float h = n1 * 12f + n2 * 3f;

        // Picos del Borde (noroeste)
        float dp = Vector2.Distance(new Vector2(x, z), new Vector2(-108, 118));
        float peak = Mathf.Pow(Mathf.Clamp01(1f - dp / 78f), 1.4f);
        float r1 = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.018f + 300f, z * 0.018f + 300f) * 2f - 1f);
        float r2 = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.047f + 500f, z * 0.047f + 500f) * 2f - 1f);
        float ridge = r1 * r1 * 0.7f + r2 * r2 * 0.3f;   // crestas afiladas (ruido "ridged")
        h += peak * (20f + 30f * ridge);
        h += Mathf.PerlinNoise(x * 0.11f + 900f, z * 0.11f + 900f) * 1.2f;

        // Lago de Datos
        float dl = Vector2.Distance(new Vector2(x, z), Story.LakeCenter);
        float lake = 1f - S(Story.LakeRadius - 10f, Story.LakeRadius + 12f, dl);
        h = Mathf.Lerp(h, -7f, lake);

        // Montañas que cierran el mundo
        float e = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
        h += S(150f, 196f, e) * (28f + 72f * ridge);
        return h;
    }

    static float Shape(float x, float z)
    {
        float h = Raw(x, z);
        var p = new Vector2(x, z);
        foreach (var f in flats)
        {
            float d = Vector2.Distance(p, f.c);
            float w = 1f - S(f.r, f.r + 14f, d);
            if (w > 0f) h = Mathf.Lerp(h, Mathf.Max(Raw(f.c.x, f.c.y), 0.8f), w);
        }
        return h;
    }

    /// <summary>Altura exacta del suelo (coincide con los triángulos del terreno).</summary>
    public static float Height(float x, float z)
    {
        if (heights == null) return 0f;
        float gx = Mathf.Clamp((x + Size / 2f) / Cell, 0f, N - 1.001f);
        float gz = Mathf.Clamp((z + Size / 2f) / Cell, 0f, N - 1.001f);
        int i = (int)gx, j = (int)gz;
        float fx = gx - i, fz = gz - j;
        float h00 = heights[i + j * N], h10 = heights[i + 1 + j * N];
        float h01 = heights[i + (j + 1) * N], h11 = heights[i + 1 + (j + 1) * N];
        if (fz >= fx) return h00 + (h11 - h01) * fx + (h01 - h00) * fz;
        return h00 + (h10 - h00) * fx + (h11 - h10) * fz;
    }

    /// <summary>Mapa del reino (para el minimapa) a partir de los colores del terreno.</summary>
    public static Texture2D BuildMapTexture()
    {
        // Mapa ilustrado: relieve sombreado (luz del noroeste), orillas claras, caminos y nieve; a doble resolución
        const int R = 2;
        int M = (N - 1) * R + 1;
        var tex = new Texture2D(M, M, TextureFormat.RGB24, true);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Trilinear;
        var px = new Color[M * M];
        Color water = new Color(0.34f, 0.66f, 0.9f), deep = new Color(0.14f, 0.36f, 0.7f), foam = new Color(0.9f, 0.97f, 1f);
        Vector3 light = new Vector3(-0.6f, 0.75f, 0.45f).normalized;
        for (int j = 0; j < M; j++)
            for (int i = 0; i < M; i++)
            {
                float x = -Size / 2f + i * Cell / R, z = -Size / 2f + j * Cell / R;
                float h = Height(x, z);
                int gi = Mathf.Clamp(Mathf.RoundToInt(i / (float)R), 0, N - 1), gj = Mathf.Clamp(Mathf.RoundToInt(j / (float)R), 0, N - 1);
                Color c = mapColors != null ? mapColors[gi + gj * N] : Color.gray;
                float hx = Height(x + 1.5f, z) - Height(x - 1.5f, z), hz = Height(x, z + 1.5f) - Height(x, z - 1.5f);
                Vector3 n = new Vector3(-hx, 3f, -hz).normalized;
                float shade = Mathf.Clamp(0.55f + Vector3.Dot(n, light) * 0.6f, 0.45f, 1.2f);
                c *= shade;
                if (h < WaterLevel - 0.3f) c = Color.Lerp(water, deep, Mathf.Clamp01(-h / 7f));
                else if (h < WaterLevel + 0.4f) c = Color.Lerp(foam, c, 0.4f);
                // Líneas de nivel suaves cada 8 m (aspecto de mapa ilustrado)
                if (h > 2f && Mathf.Repeat(h, 8f) < 0.35f) c *= 0.88f;
                px[i + j * M] = new Color(c.r, c.g, c.b);
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    public static Vector3 Ground(Vector2 p) { return new Vector3(p.x, Height(p.x, p.y), p.y); }
    public static Vector3 Ground(float x, float z) { return new Vector3(x, Height(x, z), z); }

    public static bool IsDeepWater(float x, float z) { return Height(x, z) < -0.9f; }

    public static float Slope(float x, float z)
    {
        float hx = Height(x + 1f, z) - Height(x - 1f, z);
        float hz = Height(x, z + 1f) - Height(x, z - 1f);
        return new Vector2(hx, hz).magnitude / 2f;
    }

    public static int RegionAt(Vector3 p)
    {
        int best = -1;
        float bestD = float.MaxValue;
        for (int i = 0; i < Story.Regions.Length; i++)
        {
            var r = Story.Regions[i];
            float d = Vector2.Distance(new Vector2(p.x, p.z), r.center);
            if (d < r.radius && d < bestD) { best = i; bestD = d; }
        }
        return best;
    }

    static float DistToPaths(Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i < PathA.Count; i++)
        {
            Vector2 a = PathA[i], b = PathB[i];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
        }
        return best;
    }

    static bool NearFlat(Vector2 p, float margin)
    {
        foreach (var f in flats) if (Vector2.Distance(p, f.c) < f.r + margin) return true;
        return false;
    }

    // ------------------------------------------------------------------ Construcción

    public static void Build()
    {
        Root = new GameObject("World").transform;
        StaticRoot = new GameObject("Static").transform;
        StaticRoot.SetParent(Root, false);
        FoliageRoot = new GameObject("Foliage").transform;
        FoliageRoot.SetParent(Root, false);

        DefineLayout();
        Houses.Clear();
        BuildTerrain();
        BuildSkyIslands();
        BuildWater();
        BuildVillages();
        BuildTowers();
        BuildArenas();
        BuildColiseum();
        BuildFortress();
        BuildDungeons();
        BuildNature();
        BuildGrass();
        PlaceChests();
        BuildServiceSigns();

        StaticBatchingUtility.Combine(StaticRoot.gameObject);
    }

    static void DefineLayout()
    {
        flats.Clear();
        PathA.Clear();
        PathB.Clear();
        flats.Add(new Flat(new Vector2(0, -100), 26));
        flats.Add(new Flat(new Vector2(-102, -42), 20));
        flats.Add(new Flat(new Vector2(54, -20), 15));
        flats.Add(new Flat(new Vector2(-80, 78), 15));
        flats.Add(new Flat(new Vector2(96, 102), 22));
        flats.Add(new Flat(new Vector2(0, 150), 32));
        flats.Add(new Flat(Story.GatePos, 9));
        foreach (var b in Story.Bosses) flats.Add(new Flat(b.arena, b.arenaRadius));
        foreach (var t in Story.Towers) flats.Add(new Flat(t, 5));
        foreach (var d in Story.Dungeons) flats.Add(new Flat(d.pos, 15));
        flats.Add(new Flat(Story.Coliseum, Story.ColiseumRadius + 8f));

        AddPath(new Vector2(0, -100), new Vector2(-100, -42));
        AddPath(new Vector2(0, -100), new Vector2(54, -20));
        AddPath(new Vector2(0, -100), new Vector2(60, -140));
        AddPath(new Vector2(0, -100), Story.Coliseum);
        AddPath(new Vector2(-100, -42), new Vector2(-150, 30));
        AddPath(new Vector2(-100, -42), new Vector2(-80, 78));
        AddPath(new Vector2(-80, 78), new Vector2(-122, 124));
        AddPath(new Vector2(54, -20), new Vector2(112, -52));
        AddPath(new Vector2(54, -20), new Vector2(96, 102));
        AddPath(new Vector2(96, 102), new Vector2(118, 136));
        AddPath(new Vector2(-80, 78), Story.GatePos);
        AddPath(new Vector2(96, 102), Story.GatePos);
        AddPath(Story.GatePos, new Vector2(0, 150));

        // Registros de la pescadora: en las orillas del lago.
        var side = Story.Sides[2];
        side.points = new Vector2[4];
        float[] angles = { -60f, 15f, 100f, 200f };
        for (int i = 0; i < 4; i++)
        {
            float a = angles[i] * Mathf.Deg2Rad;
            side.points[i] = Story.LakeCenter + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (Story.LakeRadius + 16f);
        }
    }

    static void AddPath(Vector2 a, Vector2 b)
    {
        PathA.Add(a);
        PathB.Add(b);
    }

    static void BuildTerrain()
    {
        heights = new float[N * N];
        var verts = new Vector3[N * N];
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                float x = -Size / 2f + i * Cell, z = -Size / 2f + j * Cell;
                float h = Shape(x, z);
                heights[i + j * N] = h;
                verts[i + j * N] = new Vector3(x, h, z);
            }

        var tris = new int[(N - 1) * (N - 1) * 6];
        int t = 0;
        for (int j = 0; j < N - 1; j++)
            for (int i = 0; i < N - 1; i++)
            {
                int v00 = i + j * N, v10 = v00 + 1, v01 = v00 + N, v11 = v01 + 1;
                tris[t++] = v00; tris[t++] = v01; tris[t++] = v11;
                tris[t++] = v00; tris[t++] = v11; tris[t++] = v10;
            }

        var mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        var normals = mesh.normals;

        var colors = new Color[verts.Length];
        Color grassA = new Color(0.40f, 0.72f, 0.30f), grassB = new Color(0.55f, 0.80f, 0.34f);
        Color forest = new Color(0.27f, 0.55f, 0.26f), sand = new Color(0.92f, 0.84f, 0.6f), bed = new Color(0.55f, 0.6f, 0.5f);
        Color rock = new Color(0.56f, 0.53f, 0.5f), snow = new Color(0.95f, 0.97f, 1f), dirt = new Color(0.82f, 0.68f, 0.45f);
        Color dark = new Color(0.3f, 0.27f, 0.34f), plaza = new Color(0.88f, 0.8f, 0.62f);
        for (int k = 0; k < verts.Length; k++)
        {
            Vector3 v = verts[k];
            var p = new Vector2(v.x, v.z);
            float n = Mathf.PerlinNoise(v.x * 0.08f, v.z * 0.08f);
            Color c = Color.Lerp(grassA, grassB, n);
            float forestW = 1f - S(40f, 80f, Vector2.Distance(p, Story.Regions[1].center));
            c = Color.Lerp(c, forest, forestW * 0.8f);
            if (v.y < 1.4f) c = Color.Lerp(sand, c, S(0.6f, 1.4f, v.y));
            if (v.y < -0.5f) c = bed;
            float slope = 1f - normals[k].y;
            if (slope > 0.22f || v.y > 18f) c = Color.Lerp(c, rock, Mathf.Max(S(0.22f, 0.32f, slope), S(18f, 22f, v.y)));
            if (v.y > 31f) c = Color.Lerp(c, snow, S(31f, 34f, v.y));
            float fortress = 1f - S(30f, 55f, Vector2.Distance(p, new Vector2(0, 150)));
            c = Color.Lerp(c, dark, fortress * 0.85f);
            if (Vector2.Distance(p, new Vector2(0, -100)) < 14f) c = Color.Lerp(c, plaza, 0.8f);
            float dp = DistToPaths(p);
            if (dp < 3.2f && v.y > 0.5f) c = Color.Lerp(c, fortress > 0.5f ? dark * 1.3f : dirt, S(3.2f, 1.8f, dp) * 0.85f);
            c *= 0.94f + n * 0.12f;
            colors[k] = c;
        }
        mesh.colors = colors;
        mapColors = colors;
        var uvs = new Vector2[verts.Length];
        for (int k = 0; k < verts.Length; k++) uvs[k] = new Vector2(verts[k].x, verts[k].z) * 0.12f;
        mesh.uv = uvs;
        mesh.RecalculateBounds();

        var go = new GameObject("Terrain");
        go.transform.SetParent(Root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = Mat.Terrain();
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.layer = 0;
    }

    // ------------------------------------------------------------------ Césped

    /// <summary>Matas de hierba por las praderas (se mecen con el viento).</summary>
    static void BuildGrass()
    {
        var rng = new System.Random(4321);
        string[] kinds = { "Grass", "Grass_2", "Grass_Short", "Grass_Short", "Grass" };
        int placed = 0, attempts = 0;
        while (placed < 1100 && attempts++ < 9000)
        {
            var p = new Vector2((float)rng.NextDouble() * 360f - 180f, (float)rng.NextDouble() * 360f - 180f);
            float h = Height(p.x, p.y);
            if (h < 1f || h > 20f || Slope(p.x, p.y) > 0.4f || DistToPaths(p) < 2.5f) continue;
            if (Vector2.Distance(p, new Vector2(0, 150)) < 45f) continue;
            if (NearFlat(p, -2f) && Vector2.Distance(p, new Vector2(0, -100)) < 16f) continue;
            if (Vector2.Distance(p, Story.Coliseum) < Story.ColiseumRadius + 8.5f) continue;
            // Matorrales agrupados: 3 a 5 matas juntas
            int n = 3 + rng.Next(3);
            for (int k = 0; k < n; k++)
            {
                var o = new Vector2((float)rng.NextDouble() * 3f - 1.5f, (float)rng.NextDouble() * 3f - 1.5f);
                Vector3 g = Ground(p + o);
                var go = Props.Spawn("Quaternius/Nature/" + kinds[rng.Next(kinds.Length)], StaticRoot, g - Vector3.up * 0.05f, (float)rng.NextDouble() * 360f, 1f);
                if (go == null) return;
                var b = Props.WorldBounds(go);
                go.transform.localScale *= (0.5f + (float)rng.NextDouble() * 0.5f) / Mathf.Max(0.01f, b.size.y);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.gameObject.layer = 8; }
                placed++;
            }
        }
    }

    // ------------------------------------------------------------------ Carteles holográficos de servicio

    /// <summary>Sobre cada pueblo o región flota el icono de su servicio de AWS, con el color de su categoría.</summary>
    static void BuildServiceSigns()
    {
        Sign(new Vector2(0, -100), 24f, "s3", "Amazon S3", new Color(0.48f, 0.63f, 0.09f));
        Sign(new Vector2(-102, -42), 20f, "ec2", "Amazon EC2", new Color(0.93f, 0.44f, 0f));
        Sign(new Vector2(-132, 2), 22f, "lambda", "AWS Lambda", new Color(0.93f, 0.44f, 0f));
        Sign(new Vector2(54, -20), 20f, "dynamo", "Amazon DynamoDB", new Color(0.79f, 0.15f, 0.82f));
        Sign(new Vector2(-80, 78), 20f, "cloudfront", "Amazon CloudFront", new Color(0.55f, 0.31f, 1f));
        Sign(new Vector2(96, 102), 26f, "iam", "AWS IAM", new Color(0.87f, 0.2f, 0.3f));
    }

    static void Sign(Vector2 p, float height, string icon, string name, Color color)
    {
        var root = new GameObject("Cartel " + name).transform;
        root.SetParent(Root, false);
        root.position = Ground(p) + Vector3.up * height;
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(quad.GetComponent<Collider>());
        quad.name = "Holograma";
        quad.transform.SetParent(root, false);
        quad.transform.localScale = Vector3.one * 7f;
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = Mat.Hologram(Icons.Get(icon).texture, new Color(color.r, color.g, color.b, 0.88f), Color.Lerp(color, Color.white, 0.6f));
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        VFX.Glow(root, new Color(color.r, color.g, color.b, 0.35f), 14f);
        var beam = Geo.Cyl(root, new Vector3(0, -height / 2f - 2f, 0), new Vector3(0.6f, height / 2f - 2.5f, 0.6f), Mat.FX(new Color(color.r, color.g, color.b, 0.35f)));
        beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var label = Geo.Label(root, name, new Vector3(0, -5f, 0), 0.12f, Color.Lerp(color, Color.white, 0.55f));
        label.fontStyle = FontStyle.Bold;
        root.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 22f, 0);
        var bob = root.gameObject.AddComponent<Bobber>();
        bob.amplitude = 0.8f;
        bob.frequency = 0.6f;
    }

    // ------------------------------------------------------------------ Reino flotante

    /// <summary>
    /// Nubaria flota en el cielo: bajo el terreno, una enorme raíz de roca invertida; alrededor, islotes que
    /// se mecen con árboles; y debajo, un mar de nubes.
    /// </summary>
    static void BuildSkyIslands()
    {
        // Contorno del terreno (en sentido antihorario visto desde arriba)
        var rim = new List<Vector3>();
        int per = N - 1;
        for (int k = 0; k < per; k++) rim.Add(V(N - 1, k));
        for (int k = 0; k < per; k++) rim.Add(V(N - 1 - k, N - 1));
        for (int k = 0; k < per; k++) rim.Add(V(0, N - 1 - k));
        for (int k = 0; k < per; k++) rim.Add(V(k, 0));
        int m = rim.Count;
        const int rings = 9;
        var verts = new List<Vector3>();
        var cols = new List<Color>();
        Color rockTop = new Color(0.55f, 0.47f, 0.4f), rockLow = new Color(0.3f, 0.27f, 0.32f), root = new Color(0.36f, 0.5f, 0.28f);
        for (int r = 0; r <= rings; r++)
        {
            float f = r / (float)rings;
            for (int i = 0; i < m; i++)
            {
                Vector3 p = rim[i];
                if (r == 0) { verts.Add(p); cols.Add(rockTop); continue; }
                float ang = Mathf.Atan2(p.z, p.x);
                var circle = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 205f;
                var flat = new Vector3(p.x, 0, p.z);
                float noise = Mathf.PerlinNoise(i * 0.05f, r * 0.7f);
                float shrink = (1f - 0.9f * Mathf.Pow(f, 1.25f)) * (0.92f + noise * 0.16f);
                Vector3 q = Vector3.Lerp(flat, circle, Mathf.Clamp01(f * 1.6f)) * shrink;
                q.y = -4f - 210f * Mathf.Pow(f, 1.15f) - noise * 14f * f;
                verts.Add(q);
                cols.Add(Color.Lerp(Color.Lerp(rockTop, rockLow, f), root, r == 1 ? 0.5f : 0f) * (0.85f + noise * 0.3f));
            }
        }
        verts.Add(new Vector3(0, -260f, 0));
        cols.Add(rockLow * 0.8f);
        var tris = new List<int>();
        for (int r = 0; r < rings; r++)
            for (int i = 0; i < m; i++)
            {
                int a = r * m + i, b = r * m + (i + 1) % m, c = (r + 1) * m + i, d = (r + 1) * m + (i + 1) % m;
                tris.Add(a); tris.Add(b); tris.Add(d);
                tris.Add(a); tris.Add(d); tris.Add(c);
            }
        int tip = verts.Count - 1;
        for (int i = 0; i < m; i++) { tris.Add(tip); tris.Add(rings * m + i); tris.Add(rings * m + (i + 1) % m); }
        var mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        var uv = new Vector2[verts.Count];
        for (int k = 0; k < uv.Length; k++) uv[k] = new Vector2(verts[k].x + verts[k].z, verts[k].y) * 0.08f;
        mesh.uv = uv;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var under = new GameObject("Raiz de la isla");
        under.transform.SetParent(Root, false);
        under.AddComponent<MeshFilter>().sharedMesh = mesh;
        under.AddComponent<MeshRenderer>().sharedMaterial = Mat.Terrain();

        // Islotes flotantes con árboles
        var rng = new System.Random(77);
        string[] trees = { "tree_oak", "tree_default", "tree_detailed", "tree_fat", "tree_cone" };
        for (int k = 0; k < 11; k++)
        {
            float a = (k / 11f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.3f;
            float dist = 255f + (float)rng.NextDouble() * 90f;
            float radius = 10f + (float)rng.NextDouble() * 16f;
            var islet = new GameObject("Islote").transform;
            islet.SetParent(Root, false);
            islet.position = new Vector3(Mathf.Cos(a) * dist, -10f + (float)rng.NextDouble() * 60f, Mathf.Sin(a) * dist);
            var im = IsletMesh(radius, rng.Next());
            var go = new GameObject("Roca");
            go.transform.SetParent(islet, false);
            go.AddComponent<MeshFilter>().sharedMesh = im;
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat.Terrain();
            int count = 1 + (int)(radius / 8f);
            for (int t = 0; t < count; t++)
            {
                var o = Random.insideUnitCircle * radius * 0.5f;
                Props.Spawn("Nature/" + trees[rng.Next(trees.Length)], islet, islet.position + new Vector3(o.x, 1.2f, o.y), (float)rng.NextDouble() * 360f, 5f + (float)rng.NextDouble() * 3f);
            }
            var bob = islet.gameObject.AddComponent<Bobber>();
            bob.amplitude = 1.6f;
            bob.frequency = 0.25f + (float)rng.NextDouble() * 0.2f;
        }

        // Mar de nubes bajo el reino
        Material cloud = Mat.Toon(new Color(0.9f, 0.93f, 1f), 0, new Color(0.12f, 0.14f, 0.2f));
        var clouds = new GameObject("Nubes").transform;
        clouds.SetParent(Root, false);
        for (int k = 0; k < 34; k++)
        {
            float a = (k / 34f) * Mathf.PI * 2f;
            float dist = 150f + (float)rng.NextDouble() * 230f;
            Vector3 c = new Vector3(Mathf.Cos(a) * dist, -70f - (float)rng.NextDouble() * 60f, Mathf.Sin(a) * dist);
            for (int b = 0; b < 3; b++)
            {
                var puff = Geo.Ball(clouds, c + new Vector3((float)rng.NextDouble() * 50f - 25f, (float)rng.NextDouble() * 10f, (float)rng.NextDouble() * 50f - 25f),
                                    new Vector3(60f, 22f, 50f) * (0.7f + (float)rng.NextDouble() * 0.6f), cloud);
                puff.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    static Vector3 V(int i, int j) { return new Vector3(-Size / 2f + i * Cell, heights[i + j * N], -Size / 2f + j * Cell); }

    /// <summary>Islote: cima de hierba ligeramente abombada y roca colgante en forma de cono irregular.</summary>
    static Mesh IsletMesh(float radius, int seed)
    {
        const int seg = 18, rings = 6;
        var verts = new List<Vector3>();
        var cols = new List<Color>();
        verts.Add(new Vector3(0, 1.5f, 0));
        cols.Add(new Color(0.45f, 0.78f, 0.32f));
        for (int r = 1; r <= rings; r++)
        {
            float f = r / (float)rings;
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                float n = Mathf.PerlinNoise(seed * 0.01f + i * 0.4f, r * 0.5f);
                float rr, y;
                if (r <= 2) { rr = radius * (r == 1 ? 0.6f : 1f) * (0.9f + n * 0.2f); y = r == 1 ? 1.2f : 0.2f; }
                else { float g = (r - 2) / (float)(rings - 2); rr = radius * (1f - g * 0.92f) * (0.85f + n * 0.3f); y = -radius * 1.9f * Mathf.Pow(g, 1.1f); }
                verts.Add(new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr));
                cols.Add(r <= 2 ? new Color(0.45f, 0.78f, 0.32f) * (0.9f + n * 0.2f) : Color.Lerp(new Color(0.58f, 0.48f, 0.4f), new Color(0.32f, 0.28f, 0.34f), (r - 2) / (float)(rings - 2)));
            }
        }
        verts.Add(new Vector3(0, -radius * 2.1f, 0));
        cols.Add(new Color(0.3f, 0.26f, 0.3f));
        var tris = new List<int>();
        for (int i = 0; i < seg; i++) { tris.Add(0); tris.Add(1 + (i + 1) % seg); tris.Add(1 + i); }
        for (int r = 1; r < rings; r++)
            for (int i = 0; i < seg; i++)
            {
                int a = 1 + (r - 1) * seg + i, b = 1 + (r - 1) * seg + (i + 1) % seg, c = 1 + r * seg + i, d = 1 + r * seg + (i + 1) % seg;
                tris.Add(a); tris.Add(b); tris.Add(d);
                tris.Add(a); tris.Add(d); tris.Add(c);
            }
        int tipIdx = verts.Count - 1;
        for (int i = 0; i < seg; i++) { tris.Add(tipIdx); tris.Add(1 + (rings - 1) * seg + i); tris.Add(1 + (rings - 1) * seg + (i + 1) % seg); }
        var mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetColors(cols);
        mesh.SetTriangles(tris, 0);
        mesh.uv = new Vector2[verts.Count];
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void BuildWater()
    {
        // Malla subdividida para que las olas se vean suaves.
        const int seg = 48;
        float size = (Story.LakeRadius + 20f) * 2f;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int j = 0; j <= seg; j++)
            for (int i = 0; i <= seg; i++)
                verts.Add(new Vector3(-size / 2f + size * i / seg, 0, -size / 2f + size * j / seg));
        for (int j = 0; j < seg; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = i + j * (seg + 1), b = a + 1, c = a + seg + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(d);
                tris.Add(a); tris.Add(d); tris.Add(b);
            }
        var m = new Mesh();
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        var go = Geo.Mesh(m, Root, "Lago", new Vector3(Story.LakeCenter.x, WaterLevel, Story.LakeCenter.y), Vector3.one, Mat.Water());
        go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------ Pueblos

    static Transform Place(string name, Vector2 p, float rotY = 0f, Transform parent = null)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent != null ? parent : StaticRoot, false);
        t.position = Ground(p);
        t.rotation = Quaternion.Euler(0, rotY, 0);
        return t;
    }

    static void Solid(GameObject go)
    {
        go.AddComponent<BoxCollider>();
    }

    public struct HouseInfo { public Vector3 door; public float yaw; public int seed; public Color roof; }
    /// <summary>Casas a las que se puede entrar (puerta en el mundo).</summary>
    public static readonly List<HouseInfo> Houses = new List<HouseInfo>();
    static readonly string[] HouseModels = { "House_1", "House_2", "Inn", "Blacksmith" };
    static readonly string[] Clutter = { "Barrel", "Crate", "Hay", "Bags", "Package_1", "Barrel" };

    static GameObject Village(string model, Vector3 pos, float yaw, float height)
    {
        var go = Props.Spawn("Quaternius/Village/" + model, StaticRoot, pos, yaw, 1f);
        if (go == null) return null;
        var b = Props.WorldBounds(go);
        go.transform.localScale *= height / Mathf.Max(0.01f, b.size.y);
        Props.Settle(go, pos);
        Props.Solid(go, 0.9f);
        return go;
    }

    public static void House(Vector2 p, float rot, Color roof, float scale = 1f)
    {
        // Casas medievales de Quaternius (CC0) con el tejado teñido del color de la región
        int seed = Mathf.Abs(Mathf.RoundToInt(p.x * 7.3f + p.y * 13.1f));
        Vector3 g = Ground(p);
        Props.Recolor = (n, c) => n.StartsWith("RoofTiles") ? Color.Lerp(c, roof, 0.55f) : c;
        var house = Props.Spawn("Quaternius/Village/" + HouseModels[seed % HouseModels.Length], StaticRoot, g, 0f, 1f);
        Props.Recolor = null;
        if (house != null)
        {
            var b = Props.WorldBounds(house);
            house.transform.localScale *= 13f * scale / Mathf.Max(b.size.x, b.size.z);
            Props.Settle(house, g - Vector3.up * 0.25f);
            b = Props.WorldBounds(house);
            Props.Solid(house, 0.92f);
            Quaternion r = Quaternion.Euler(0, rot, 0);
            house.transform.RotateAround(g, Vector3.up, rot);
            // La puerta de los modelos mira hacia +Z
            Vector3 door = g + r * new Vector3(b.center.x - g.x, 0, b.max.z - g.z + 1.4f);
            Houses.Add(new HouseInfo { door = Ground(door.x, door.z), yaw = rot, seed = seed, roof = roof });
            for (int k = 0; k < 2; k++)
            {
                Vector3 wp = g + r * new Vector3((k == 0 ? -1f : 1f) * b.extents.x * 0.8f, 0, b.max.z - g.z + 0.7f);
                Village(Clutter[(seed + k * 3) % Clutter.Length], Ground(wp.x, wp.z), rot + k * 35f, k == 0 ? 1.1f : 0.9f);
            }
            return;
        }
        bool wood = roof == Story.EC2Color || roof == Story.CloudFrontColor || roof == Story.DynamoColor;
        if (Props.Has("Town/wall"))
        {
            Props.House(StaticRoot, Ground(p) - Vector3.up * 0.15f, rot, 3, 3, wood, 2.5f * scale);
            return;
        }
        var t = Place("Casa", p, rot);
        t.localScale = Vector3.one * scale;
        Solid(Geo.Box(t, new Vector3(0, 2f, 0), new Vector3(6f, 4.2f, 5f), Mat.Toon(new Color(0.96f, 0.92f, 0.82f))));
        Geo.PyramidObj(t, new Vector3(0, 4.1f, 0), new Vector3(8.8f, 3.4f, 7.6f), Mat.Toon(roof));
    }

    static void Lantern(Vector2 p)
    {
        var lamp = Props.Spawn("Town/lantern", StaticRoot, Ground(p), 0, 2.4f);
        if (lamp == null) return;
        var glow = Geo.Ball(StaticRoot, Ground(p) + new Vector3(0, 3.35f, 0), Vector3.one * 0.45f, Mat.Toon(new Color(1f, 0.85f, 0.5f), 0, new Color(1f, 0.7f, 0.3f)));
        glow.name = "Luz";
        var cap = lamp.AddComponent<CapsuleCollider>();
        cap.radius = 0.12f;
        cap.height = 1.5f;
        cap.center = new Vector3(0, 0.75f, 0);
    }

    static void Banner(Vector2 p, Color c)
    {
        float yaw = Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg;
        var market = Props.Spawn("Quaternius/Village/MarketStand_" + (c == Story.S3Color || c == Story.DynamoColor ? "1" : "2"), StaticRoot, Ground(p), yaw, 1f);
        if (market != null)
        {
            var b = Props.WorldBounds(market);
            market.transform.localScale *= 4.4f / Mathf.Max(b.size.x, b.size.z);
            Props.Settle(market, Ground(p));
            Props.Solid(market, 0.85f);
            return;
        }
        string kind = c == Story.S3Color || c == Story.DynamoColor ? "Town/stall-green" : "Town/stall-red";
        var stall = Props.Spawn(kind, StaticRoot, Ground(p), yaw, 2.6f);
        if (stall != null) Props.Solid(stall);
        var stool = Props.Spawn("Town/stall-stool", StaticRoot, Ground(p + new Vector2(1.8f, 1.2f)), 0, 2.6f);
    }

    static void Fence(Vector2 a, Vector2 b)
    {
        int posts = Mathf.CeilToInt(Vector2.Distance(a, b) / 2.6f);
        float yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
        for (int i = 0; i < posts; i++)
        {
            var p = Vector2.Lerp(a, b, (i + 0.5f) / posts);
            var f = Props.Spawn("Town/fence", StaticRoot, Ground(p), yaw - 90f, 2.6f);
            if (f != null) Props.Solid(f, 1f);
            if (f == null)
            {
                var t = Place("Valla", p, yaw);
                Geo.Box(t, new Vector3(0, 0.6f, 0), new Vector3(0.25f, 1.2f, 2.5f), Mat.Toon(new Color(0.6f, 0.42f, 0.26f)));
            }
        }
    }

    static void BuildVillages()
    {
        // Villa Bucket
        Color s3 = Story.S3Color;
        var center = new Vector2(0, -100);
        float[] angles = { 20, 75, 130, 200, 250, 310 };
        foreach (float a in angles)
        {
            float r = a * Mathf.Deg2Rad;
            var p = center + new Vector2(Mathf.Sin(r), Mathf.Cos(r)) * 21f;
            House(p, a + 180f, a < 150 ? s3 : new Color(0.2f, 0.5f, 0.3f));
        }
        var fountain = Place("Fuente", center);
        if (Props.Spawn("Town/fountain-round-detail", StaticRoot, Ground(center), 0, 5.5f) == null)
            Geo.Cyl(fountain, new Vector3(0, 0.5f, 0), new Vector3(6f, 0.5f, 6f), Mat.Toon(new Color(0.75f, 0.73f, 0.7f)));
        Geo.Cyl(fountain, new Vector3(0, 2f, 0), new Vector3(0.8f, 1.5f, 0.8f), Mat.Toon(new Color(0.8f, 0.78f, 0.74f)));
        // "Bucket" gigante en la fuente
        Geo.Cyl(fountain, new Vector3(0, 4f, 0), new Vector3(2.4f, 0.9f, 2.4f), Mat.Toon(s3));
        Geo.Cyl(fountain, new Vector3(0, 4.95f, 0), new Vector3(2.6f, 0.08f, 2.6f), Mat.Toon(new Color(0.2f, 0.5f, 0.18f)));
        var basin = new GameObject("Colision fuente");
        basin.transform.SetParent(fountain, false);
        basin.transform.localPosition = new Vector3(0, 1f, 0);
        basin.AddComponent<BoxCollider>().size = new Vector3(10f, 2f, 10f);
        for (int i = 0; i < 6; i++)
        {
            // La del norte quedaba justo donde aparece Cody: en su lugar van dos flanqueando la entrada
            if (i == 0) { Lantern(center + new Vector2(-3.4f, 13f)); Lantern(center + new Vector2(3.4f, 13f)); continue; }
            float a = i * 60f * Mathf.Deg2Rad;
            Lantern(center + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 12f);
        }
        Village("Well", Ground(center + new Vector2(-7, -15)), 30f, 2.8f);
        Village("Cart", Ground(center + new Vector2(16, -12)), 120f, 1.8f);
        Village("Bench_1", Ground(center + new Vector2(8, -15)), 200f, 0.9f);
        Banner(center + new Vector2(-6, 10), s3);
        Banner(center + new Vector2(6, 10), s3);
        // Puesto de Don Billing
        var stall = Place("Puesto", new Vector2(-14, -107), 30f);
        Solid(Geo.Box(stall, new Vector3(0, 0.6f, 0), new Vector3(4f, 1.2f, 1.6f), Mat.Toon(new Color(0.6f, 0.42f, 0.26f))));
        Geo.Box(stall, new Vector3(0, 3f, 0.3f), new Vector3(4.6f, 0.2f, 2.6f), Mat.Toon(Story.AwsOrange), new Vector3(-12, 0, 0));
        for (int s = -1; s <= 1; s += 2) Geo.Box(stall, new Vector3(s * 2f, 1.5f, 0.8f), new Vector3(0.2f, 3f, 0.2f), Mat.Toon(new Color(0.5f, 0.35f, 0.2f)));
        for (int k = 0; k < 4; k++) Geo.Ball(stall, new Vector3(-1.4f + k * 0.9f, 1.45f, 0), Vector3.one * 0.5f, Mat.Toon(Color.HSVToRGB(k * 0.2f, 0.6f, 0.95f)));
        var mill = Props.Spawn("Town/windmill", StaticRoot, Ground(new Vector2(-40, -76)) + Vector3.up * 4.6f, 60f, 3f);
        if (mill != null) mill.AddComponent<Spinner>().speed = new Vector3(18f, 0, 0);
        var millBase = Place("Base molino", new Vector2(-40, -76), 60f);
        Solid(Geo.Cyl(millBase, new Vector3(0, 2.3f, 0), new Vector3(2.4f, 2.3f, 2.4f), Mat.Toon(new Color(0.85f, 0.8f, 0.7f))));
        Geo.ConeObj(millBase, new Vector3(0, 4.6f, 0), new Vector3(3f, 1.6f, 3f), Mat.Toon(new Color(0.75f, 0.3f, 0.25f)));
        var cart = Props.Spawn("Town/cart", StaticRoot, Ground(new Vector2(12, -84)), 40f, 2.6f);
        if (cart != null) Props.Solid(cart);
        Fence(new Vector2(-30, -85), new Vector2(-30, -116));
        Fence(new Vector2(30, -85), new Vector2(30, -110));

        // Aldea Instancia (Bosque de Cómputo)
        var aldea = new Vector2(-102, -42);
        for (int i = 0; i < 5; i++)
        {
            float a = (i * 72f + 15f) * Mathf.Deg2Rad;
            House(aldea + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 15f, i * 72f + 195f, Story.EC2Color, 0.9f);
        }
        var forge = Place("Forja", new Vector2(-112, -50), 20f);
        Solid(Geo.Box(forge, new Vector3(0, 1f, 0), new Vector3(3f, 2f, 3f), Mat.Toon(new Color(0.4f, 0.38f, 0.38f))));
        Geo.Box(forge, new Vector3(0, 2.1f, 0), new Vector3(2.4f, 0.3f, 2.4f), Mat.Toon(new Color(1f, 0.45f, 0.1f), 0, new Color(1f, 0.35f, 0f)));
        Geo.Box(forge, new Vector3(2.4f, 0.8f, 0), new Vector3(1.4f, 0.6f, 0.6f), Mat.Toon(new Color(0.25f, 0.25f, 0.28f)));
        Lantern(aldea + new Vector2(5, 5));
        Lantern(aldea + new Vector2(-5, -5));
        Banner(aldea + new Vector2(0, 6), Story.EC2Color);
        Banner(aldea + new Vector2(4, -6), Story.LambdaColor);

        // Puerto Partición (Lago de Datos)
        var port = new Vector2(54, -20);
        House(port + new Vector2(-8, -6), 70f, Story.DynamoColor, 0.85f);
        House(port + new Vector2(-6, 8), 120f, Story.DynamoColor, 0.85f);
        House(port + new Vector2(6, -11), 10f, new Color(0.3f, 0.55f, 0.8f), 0.85f);
        Banner(port + new Vector2(2, 2), Story.DynamoColor);
        Vector2 toLake = (Story.LakeCenter - port).normalized;
        var pier = new GameObject("Muelle").transform;
        pier.SetParent(StaticRoot, false);
        Vector2 pierStart = port + toLake * 10f;
        pier.position = new Vector3(pierStart.x, 0.6f, pierStart.y);
        pier.rotation = Quaternion.LookRotation(new Vector3(toLake.x, 0, toLake.y));
        Geo.Box(pier, new Vector3(0, 0, 10f), new Vector3(3.2f, 0.3f, 22f), Mat.Toon(new Color(0.6f, 0.44f, 0.28f)));
        for (int k = 0; k < 6; k++)
            for (int s = -1; s <= 1; s += 2)
                Geo.Cyl(pier, new Vector3(s * 1.5f, -2f, k * 4f), new Vector3(0.3f, 2.2f, 0.3f), Mat.Toon(new Color(0.45f, 0.32f, 0.2f)));
        var boat = new GameObject("Barca").transform;
        boat.SetParent(FoliageRoot, false);
        Vector2 bp = pierStart + toLake * 14f + new Vector2(-toLake.y, toLake.x) * 4f;
        boat.position = new Vector3(bp.x, 0.2f, bp.y);
        boat.rotation = pier.rotation;
        Geo.Box(boat, Vector3.zero, new Vector3(2.4f, 0.8f, 5f), Mat.Toon(new Color(0.55f, 0.35f, 0.2f)));
        Geo.Cyl(boat, new Vector3(0, 2.2f, 0), new Vector3(0.15f, 2.2f, 0.15f), Mat.Toon(new Color(0.4f, 0.3f, 0.2f)));
        Geo.Box(boat, new Vector3(0, 2.6f, 0.6f), new Vector3(0.05f, 2.6f, 1.8f), Mat.Toon(Color.white, 0.8f));
        boat.gameObject.AddComponent<Bobber>();
        var wm = Props.Spawn("Town/watermill", StaticRoot, Ground(port + new Vector2(-14, 6)) + Vector3.up * 2f, 30f, 3f);
        if (wm != null) wm.AddComponent<Spinner>().speed = new Vector3(25f, 0, 0);

        // Refugio del Borde (Picos)
        var refugio = new Vector2(-80, 78);
        House(refugio + new Vector2(-8, 4), 90f, Story.CloudFrontColor, 0.85f);
        House(refugio + new Vector2(6, 9), 200f, Story.CloudFrontColor, 0.85f);
        Banner(refugio + new Vector2(0, -6), Story.CloudFrontColor);
        Lantern(refugio + new Vector2(4, -4));

        // Ciudadela IAM: murallas y torres rojas
        var cit = new Vector2(96, 102);
        Material stone = Mat.Toon(new Color(0.78f, 0.74f, 0.72f));
        Material red = Mat.Toon(Story.IAMColor);
        for (int i = 0; i < 12; i++)
        {
            if (i == 6 || i == 1) continue; // entradas (sur y noreste hacia el patio)
            float a0 = i * 30f * Mathf.Deg2Rad, a1 = (i + 1) * 30f * Mathf.Deg2Rad;
            var p0 = cit + new Vector2(Mathf.Sin(a0), Mathf.Cos(a0)) * 21f;
            var p1 = cit + new Vector2(Mathf.Sin(a1), Mathf.Cos(a1)) * 21f;
            var mid = (p0 + p1) / 2f;
            var wall = Props.Span("Castle/wall", StaticRoot, Ground(p0), Ground(p1), 6f, 2.2f);
            if (wall != null) Props.Solid(wall);
            else
            {
                var w = Place("Muralla", mid, Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg);
                Solid(Geo.Box(w, new Vector3(0, 2.5f, 0), new Vector3(1.6f, 5f, Vector2.Distance(p0, p1) + 0.8f), stone));
            }
            Props.Tower(StaticRoot, Ground(p0), 4.5f, new[] { "Castle/tower-hexagon-base", "Castle/tower-hexagon-mid", "Castle/tower-hexagon-roof" });
            var flag = Props.Spawn("Castle/flag", StaticRoot, Ground(p0), 0, 1f);
            if (flag != null)
            {
                flag.transform.localScale = Vector3.one * 3f;
                Props.Settle(flag, Ground(p0) + Vector3.up * 13f);
            }
        }
        House(cit + new Vector2(-6, 4), 140f, Story.IAMColor, 0.8f);
        House(cit + new Vector2(8, -4), 260f, Story.IAMColor, 0.8f);
        Banner(cit + new Vector2(0, -10), Story.IAMColor);
        Banner(cit + new Vector2(-4, -10), Story.IAMColor);
    }

    // ------------------------------------------------------------------ Torres Route 53

    static void BuildTowers()
    {
        Towers = new Transform[Story.Towers.Length];
        for (int i = 0; i < Story.Towers.Length; i++)
        {
            var baseT = Place("Torre Route 53", Story.Towers[i]);
            Material stone = Mat.Toon(new Color(0.62f, 0.6f, 0.66f));
            Solid(Geo.Cyl(baseT, new Vector3(0, 0.4f, 0), new Vector3(4f, 0.4f, 4f), stone));
            Solid(Geo.Box(baseT, new Vector3(0, 3.4f, 0), new Vector3(1.2f, 6f, 1.2f), stone, new Vector3(0, 45, 0)));
            Geo.PyramidObj(baseT, new Vector3(0, 6.3f, 0), new Vector3(2f, 1f, 2f), Mat.Toon(new Color(0.55f, 0.3f, 0.75f)));

            var live = new GameObject("Orbe").transform;
            live.SetParent(Root, false);
            live.position = baseT.position + new Vector3(0, 8.2f, 0);
            Geo.Ball(live, Vector3.zero, Vector3.one * 1.4f, Mat.Toon(new Color(0.5f, 0.5f, 0.55f)));
            var ring = Geo.Cyl(live, Vector3.zero, new Vector3(2.6f, 0.04f, 2.6f), Mat.Toon(new Color(0.6f, 0.6f, 0.65f)), new Vector3(70, 0, 0));
            ring.AddComponent<Spinner>().speed = new Vector3(0, 0, 60);
            live.gameObject.AddComponent<Bobber>().amplitude = 0.3f;
            Towers[i] = live;
        }
    }

    public static void ActivateTower(int i)
    {
        var orb = Towers[i];
        var glow = new Color(0.65f, 0.4f, 1f);
        orb.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial = Mat.Toon(glow, 0, new Color(0.45f, 0.2f, 0.8f));
        orb.GetChild(1).GetComponent<MeshRenderer>().sharedMaterial = Mat.Toon(Story.AwsOrange, 0, new Color(0.6f, 0.3f, 0f));
        if (orb.Find("Halo") == null)
        {
            var halo = Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), orb, "Halo", Vector3.zero, Vector3.one * 5f, Mat.FX(new Color(0.7f, 0.45f, 1f, 0.6f)));
            halo.AddComponent<Billboard>();
        }
    }

    // ------------------------------------------------------------------ Arenas de jefes

    static void BuildArenas()
    {
        for (int b = 0; b < Story.Bosses.Length - 1; b++)
        {
            var def = Story.Bosses[b];
            var t = Place("Arena " + def.name, def.arena);
            Geo.Cyl(t, new Vector3(0, 0.05f, 0), new Vector3(def.arenaRadius * 2f, 0.1f, def.arenaRadius * 2f), Mat.Toon(new Color(0.7f, 0.68f, 0.64f)));
            Geo.Cyl(t, new Vector3(0, 0.08f, 0), new Vector3(def.arenaRadius * 1.6f, 0.1f, def.arenaRadius * 1.6f), Mat.Toon(new Color(0.62f, 0.6f, 0.58f)));
            var rune = Geo.Mesh(Geo.FlatQuad, t, "Runa", new Vector3(0, 0.2f, 0), Vector3.one * def.arenaRadius * 1.5f,
                                Mat.FXInstance(new Color(def.color.r + 0.3f, def.color.g + 0.2f, def.color.b + 0.3f, 0.35f), Mat.Ring));
            rune.transform.SetParent(FoliageRoot, true);
            rune.AddComponent<Spinner>().speed = new Vector3(0, 8, 0);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                var p = def.arena + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (def.arenaRadius + 1.5f);
                var st = Place("Monolito", p, k * 45f);
                Solid(Geo.Box(st, new Vector3(0, 2.2f, 0), new Vector3(1.4f, 4.4f, 0.9f), Mat.Toon(new Color(0.5f, 0.48f, 0.52f))));
                Geo.Box(st, new Vector3(0, 3f, -0.46f), new Vector3(0.5f, 0.5f, 0.05f), Mat.Toon(def.color, 0, def.color * 0.6f));
            }
        }
    }

    // ------------------------------------------------------------------ Coliseo (duelos entre jugadores)

    static void BuildColiseum()
    {
        Vector2 c = Story.Coliseum;
        float R = Story.ColiseumRadius;
        var t = Place("Coliseo", c);
        Material sand = Mat.Toon(new Color(0.88f, 0.78f, 0.54f)), sandDark = Mat.Toon(new Color(0.8f, 0.69f, 0.46f));
        Material stone = Mat.Toon(new Color(0.8f, 0.76f, 0.7f)), stoneDark = Mat.Toon(new Color(0.62f, 0.58f, 0.56f));
        Material cloth = Mat.Toon(Story.AwsOrange, 0, Story.AwsOrange * 0.35f), blue = Mat.Toon(new Color(0.2f, 0.35f, 0.75f));
        Geo.Cyl(t, new Vector3(0, 0.04f, 0), new Vector3((R + 7.5f) * 2f, 0.08f, (R + 7.5f) * 2f), stoneDark);
        Geo.Cyl(t, new Vector3(0, 0.08f, 0), new Vector3(R * 2f, 0.1f, R * 2f), sand);
        Geo.Cyl(t, new Vector3(0, 0.1f, 0), new Vector3(R * 1.1f, 0.1f, R * 1.1f), sandDark);
        Geo.Cyl(t, new Vector3(0, 0.12f, 0), new Vector3(R * 1.02f, 0.1f, R * 1.02f), sand);
        var rune = Geo.Mesh(Geo.FlatQuad, t, "Runa", new Vector3(0, 0.24f, 0), Vector3.one * R * 1.7f,
                            Mat.FXInstance(new Color(1f, 0.7f, 0.3f, 0.3f), Mat.Ring));
        rune.transform.SetParent(FoliageRoot, true);
        rune.AddComponent<Spinner>().speed = new Vector3(0, 6, 0);

        // Gradas en anillo, con una puerta al oeste (hacia la villa) y otra al este
        const int N = 24;
        for (int k = 0; k < N; k++)
        {
            float deg = k * 360f / N, a = deg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            bool gate = k == N / 4 || k == 3 * N / 4;
            var st = Place(gate ? "Puerta del Coliseo" : "Grada", c + dir * (R + 0.7f), deg);
            if (gate)
            {
                // Dos columnas, un dintel y el estandarte
                for (int s = -1; s <= 1; s += 2)
                {
                    Solid(Geo.Box(st, new Vector3(s * 2.6f, 3.2f, 2.6f), new Vector3(1.3f, 6.4f, 6f), stone));
                    Geo.PyramidObj(st, new Vector3(s * 2.6f, 7.2f, 2.6f), new Vector3(1.7f, 1.6f, 1.7f), cloth);
                }
                Geo.Box(st, new Vector3(0, 5.9f, 2.6f), new Vector3(4.4f, 1.1f, 6f), stoneDark);
                Geo.Box(st, new Vector3(0, 4.5f, 5.66f), new Vector3(2.6f, 1.7f, 0.08f), cloth);
                Geo.Box(st, new Vector3(0, 4.5f, 5.7f), new Vector3(1.2f, 0.8f, 0.08f), blue, new Vector3(0, 0, 45));
                continue;
            }
            // Muro bajo de la arena (no se salta) y tres gradas, cada una más alta
            Solid(Geo.Box(st, new Vector3(0, 1.3f, 0), new Vector3(4.1f, 2.6f, 0.8f), stone));
            Geo.Box(st, new Vector3(0, 1.5f, 1.3f), new Vector3(4.5f, 3f, 1.8f), stoneDark);
            Geo.Box(st, new Vector3(0, 2.1f, 3f), new Vector3(4.95f, 4.2f, 1.7f), stone);
            Solid(Geo.Box(st, new Vector3(0, 3.1f, 4.6f), new Vector3(5.4f, 6.2f, 1.5f), stoneDark));
            if (k % 2 == 0)
            {
                // Arco ciego y almena
                Geo.Box(st, new Vector3(0, 2.4f, 5.37f), new Vector3(2.2f, 3.4f, 0.08f), Mat.Toon(new Color(0.4f, 0.37f, 0.38f)));
                Geo.Box(st, new Vector3(0, 6.6f, 4.6f), new Vector3(1.6f, 0.9f, 1.5f), stone);
            }
            else if (k % 4 == 1)
            {
                // Estandarte colgando hacia la arena y mástil con banderín
                Geo.Box(st, new Vector3(0, 1.5f, -0.44f), new Vector3(1.5f, 1.9f, 0.06f), k % 8 == 1 ? cloth : blue);
                Geo.Box(st, new Vector3(0, 7.7f, 4.6f), new Vector3(0.16f, 3f, 0.16f), stoneDark);
                Geo.Box(st, new Vector3(0.75f, 8.7f, 4.6f), new Vector3(1.4f, 0.8f, 0.06f), k % 8 == 1 ? cloth : blue);
            }
        }

        // Altar de duelos (al norte de la arena, por dentro): aquí se reta a otro jugador
        var altar = Place("Altar de duelos", c + new Vector2(0, R - 2.2f), 180f);
        Solid(Geo.Cyl(altar, new Vector3(0, 0.45f, 0), new Vector3(2.4f, 0.45f, 2.4f), stoneDark));
        Geo.Cyl(altar, new Vector3(0, 1f, 0), new Vector3(1.5f, 0.12f, 1.5f), stone);
        Geo.Box(altar, new Vector3(0, 2.2f, 0), new Vector3(0.2f, 2.4f, 0.12f), Mat.Toon(new Color(0.85f, 0.88f, 0.95f)), new Vector3(0, 0, 35));
        Geo.Box(altar, new Vector3(0, 2.2f, 0), new Vector3(0.2f, 2.4f, 0.12f), Mat.Toon(new Color(0.85f, 0.88f, 0.95f)), new Vector3(0, 0, -35));
        Geo.Box(altar, new Vector3(0, 2.2f, 0.02f), new Vector3(0.7f, 0.7f, 0.1f), cloth, new Vector3(0, 0, 45));
        altar.gameObject.AddComponent<ColiseumPoint>().range = 12f;   // se puede retar desde casi cualquier punto de la arena

        Lantern(c + new Vector2(-(R + 9f), -3.6f));
        Lantern(c + new Vector2(-(R + 9f), 3.6f));
        Lantern(c + new Vector2(R + 9f, -3.6f));
        Lantern(c + new Vector2(R + 9f, 3.6f));
    }

    // ------------------------------------------------------------------ Portales de mazmorra

    public static Transform[] Portals;

    static void BuildDungeons()
    {
        Portals = new Transform[Story.Dungeons.Length];
        for (int i = 0; i < Story.Dungeons.Length; i++)
        {
            var d = Story.Dungeons[i];
            var t = Place("Mazmorra " + d.name, d.pos);
            Material stone = Mat.Toon(new Color(0.45f, 0.44f, 0.5f));
            Geo.Cyl(t, new Vector3(0, 0.05f, 0), new Vector3(26f, 0.1f, 26f), Mat.Toon(new Color(0.55f, 0.54f, 0.58f)));
            for (int s = -1; s <= 1; s += 2)
                Solid(Geo.Box(t, new Vector3(s * 2.6f, 3f, 0), new Vector3(1.2f, 6f, 1.2f), stone));
            Solid(Geo.Box(t, new Vector3(0, 6.4f, 0), new Vector3(6.6f, 1f, 1.4f), stone));
            Geo.Box(t, new Vector3(0, 6.4f, -0.72f), new Vector3(3f, 0.5f, 0.05f), Mat.Toon(d.color, 0, d.color * 0.6f));
            var swirl = new GameObject("Portal").transform;
            swirl.SetParent(Root, false);
            swirl.position = t.position + new Vector3(0, 3f, 0);
            Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), swirl, "Vortex", Vector3.zero, new Vector3(4f, 5.6f, 1f), Mat.FXInstance(new Color(d.color.r, d.color.g, d.color.b, 0.7f), Mat.Ring))
               .AddComponent<Spinner>().speed = new Vector3(0, 0, 120);
            Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), swirl, "Glow", Vector3.zero, new Vector3(4.4f, 6f, 1f), Mat.FXInstance(new Color(d.color.r, d.color.g, d.color.b, 0.35f)));
            Portals[i] = swirl;
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f * Mathf.Deg2Rad;
                var pillar = Place("Columna", d.pos + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 13.5f);
                Solid(Geo.Cyl(pillar, new Vector3(0, 1.5f, 0), new Vector3(0.9f, 1.5f, 0.9f), stone));
                Geo.Ball(pillar, new Vector3(0, 3.3f, 0), Vector3.one * 0.7f, Mat.Toon(d.color, 0, d.color * 0.5f));
            }
        }
    }

    // ------------------------------------------------------------------ Fortaleza de Lord Downtime

    /// <summary>Oscurece y tiñe de rojo las piezas de la fortaleza del villano.</summary>
    static void TintDark(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int k = 0; k < mats.Length; k++)
            {
                var m = new Material(mats[k]);
                m.SetColor("_Color", new Color(0.55f, 0.45f, 0.6f));
                mats[k] = m;
            }
            r.sharedMaterials = mats;
        }
    }

    static void BuildFortress()
    {
        // Máquinas de asedio destruidas en el camino: la batalla ya empezó
        string[] siege = { "Castle/siege-catapult-demolished", "Castle/siege-trebuchet-demolished", "Castle/siege-tower-demolished", "Castle/siege-ballista-demolished" };
        Vector2[] siegePos = { new Vector2(-18, 112), new Vector2(16, 108), new Vector2(-10, 96), new Vector2(24, 96) };
        for (int k = 0; k < siege.Length; k++)
        {
            var sg = Props.Spawn(siege[k], StaticRoot, Ground(siegePos[k]), k * 70f, 1f);
            if (sg == null) continue;
            var size = Props.WorldBounds(sg).size;
            sg.transform.localScale = Vector3.one * (7f / Mathf.Max(size.x, size.z, 0.1f));
            Props.Settle(sg, Ground(siegePos[k]));
            Props.Solid(sg, 0.8f);
        }
        var c = new Vector2(0, 155);
        Material dark = Mat.Toon(new Color(0.28f, 0.25f, 0.32f));
        Material trim = Mat.Toon(new Color(0.5f, 0.1f, 0.15f), 0, new Color(0.35f, 0.02f, 0.05f));
        const float R = 31f;
        for (int i = 0; i < 16; i++)
        {
            float a0 = (i * 22.5f + 191.25f) * Mathf.Deg2Rad;
            float a1 = ((i + 1) * 22.5f + 191.25f) * Mathf.Deg2Rad;
            var p0 = c + new Vector2(Mathf.Sin(a0), Mathf.Cos(a0)) * R;
            var p1 = c + new Vector2(Mathf.Sin(a1), Mathf.Cos(a1)) * R;
            if (i == 15) continue; // hueco de la puerta (sur)
            var mid = (p0 + p1) / 2f;
            var seg = Props.Span("Castle/wall", StaticRoot, Ground(p0), Ground(p1), 9f, 3f);
            if (seg != null) { Props.Solid(seg); TintDark(seg); }
            else
            {
                var w = Place("Muro", mid, Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg);
                Solid(Geo.Box(w, new Vector3(0, 4f, 0), new Vector3(2.2f, 8f, Vector2.Distance(p0, p1) + 1f), dark));
            }
            var tower = Props.Tower(StaticRoot, Ground(p0), 6.5f, new[] { "Castle/tower-square-base", "Castle/tower-square-mid-windows", "Castle/tower-square-mid", "Castle/tower-square-top-roof-high" });
            TintDark(tower.gameObject);
            Geo.Ball(StaticRoot, Ground(p0) + Vector3.up * 26f, Vector3.one * 0.9f, Mat.Toon(new Color(1f, 0.2f, 0.2f), 0, new Color(1f, 0.1f, 0.1f)));
            if (i % 3 == 0)
            {
                var flag = Props.Spawn("Castle/flag-banner-long", StaticRoot, Ground(mid), Mathf.Atan2(p1.x - p0.x, p1.y - p0.y) * Mathf.Rad2Deg, 5f);
                if (flag != null) Props.Settle(flag, Ground(mid) + Vector3.up * 2f);
            }
        }
        BuildKeep(c, dark, trim);
        // Trono
        var throne = Place("Trono", c + new Vector2(0, 22));
        Solid(Geo.Box(throne, new Vector3(0, 1f, 0), new Vector3(8f, 2f, 5f), dark));
        Geo.Box(throne, new Vector3(0, 6f, 1.5f), new Vector3(5f, 10f, 1.2f), dark);
        Geo.Box(throne, new Vector3(0, 9f, 0.85f), new Vector3(3f, 3f, 0.1f), trim);
        // Grietas de lava
        for (int k = 0; k < 14; k++)
        {
            float a = k * 137.5f * Mathf.Deg2Rad;
            float r = 6f + (k * 7.3f) % 20f;
            var p = c + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r;
            var crack = Place("Grieta", p, k * 53f);
            Geo.Box(crack, new Vector3(0, 0.05f, 0), new Vector3(0.5f, 0.1f, 4f + (k % 3) * 2f), Mat.Toon(new Color(1f, 0.35f, 0.1f), 0, new Color(1f, 0.3f, 0.05f)));
        }
        // Barrera de la puerta
        var gate = Ground(Story.GatePos + new Vector2(0, 2));
        GateBarrier = new GameObject("Barrera");
        GateBarrier.transform.SetParent(Root, false);
        GateBarrier.transform.position = gate + new Vector3(0, 5f, 0);
        var wall = Geo.Mesh(Geo.Primitive(PrimitiveType.Quad), GateBarrier.transform, "Velo", Vector3.zero, new Vector3(18f, 10f, 1f),
                            Mat.FXInstance(new Color(1f, 0.15f, 0.25f, 0.45f), Mat.Solid));
        wall.AddComponent<Pulse>();
        var col = GateBarrier.AddComponent<BoxCollider>();
        col.size = new Vector3(18f, 10f, 1.5f);
        for (int s = -1; s <= 1; s += 2)
        {
            var pillar = Place("Pilar", Story.GatePos + new Vector2(s * 9.5f, 2));
            Solid(Geo.Box(pillar, new Vector3(0, 5f, 0), new Vector3(2f, 10f, 2f), dark));
            Geo.Ball(pillar, new Vector3(0, 10.6f, 0), Vector3.one * 1.2f, Mat.Toon(new Color(1f, 0.2f, 0.2f), 0, new Color(1f, 0.1f, 0.1f)));
        }
    }

    /// <summary>
    /// El castillo de Lord Downtime: una torre del homenaje de 60 m con el símbolo de apagado al rojo vivo,
    /// torres con agujas, un cristal que lanza un haz al cielo, rocas en órbita y una gran puerta de entrada.
    /// </summary>
    static void BuildKeep(Vector2 c, Material dark, Material trim)
    {
        Material stone = Mat.Toon(new Color(0.2f, 0.18f, 0.25f));
        Material roof = Mat.Toon(new Color(0.34f, 0.07f, 0.12f));
        Material glow = Mat.Toon(new Color(1f, 0.22f, 0.18f), 0, new Color(1f, 0.16f, 0.1f));
        Material lava = Mat.Toon(new Color(1f, 0.45f, 0.12f), 0, new Color(1f, 0.35f, 0.05f));

        var k = Place("Castillo de Lord Downtime", c + new Vector2(0, 36));
        float baseY = -4f;   // el zócalo se hunde en el terreno para salvar el desnivel
        // Zócalo escalonado
        Solid(Geo.Box(k, new Vector3(0, baseY + 5f, 0), new Vector3(66f, 10f, 20f), stone));
        Geo.Box(k, new Vector3(0, baseY + 10.4f, -0.5f), new Vector3(68f, 0.9f, 21f), dark);
        // Alas
        for (int s = -1; s <= 1; s += 2)
        {
            Geo.Box(k, new Vector3(s * 17f, 16f, 1f), new Vector3(20f, 20f, 13f), dark);
            Geo.Box(k, new Vector3(s * 17f, 26.5f, 1f), new Vector3(21f, 1.2f, 14f), stone);
            for (int m = 0; m < 6; m++) Geo.Box(k, new Vector3(s * (8.5f + m * 3.4f), 28f, -5.4f), new Vector3(1.7f, 2f, 1.4f), stone);   // almenas
            for (int w = 0; w < 3; w++) Geo.Box(k, new Vector3(s * (11f + w * 5.5f), 17f, -5.6f), new Vector3(1.3f, 6f, 0.3f), glow);       // ventanales
            // Estandartes
            Geo.Box(k, new Vector3(s * 13.5f, 13f, -5.75f), new Vector3(3f, 12f, 0.2f), trim);
            Geo.Box(k, new Vector3(s * 13.5f, 6.4f, -5.75f), new Vector3(1.6f, 1.6f, 0.2f), trim, new Vector3(0, 0, 45f));
        }
        // Torre del homenaje
        Geo.Box(k, new Vector3(0, 24f, 0f), new Vector3(17f, 44f, 15f), dark);
        Geo.Box(k, new Vector3(0, 46.5f, 0f), new Vector3(19f, 1.5f, 17f), stone);
        for (int m = -3; m <= 3; m++)
        {
            Geo.Box(k, new Vector3(m * 2.9f, 48.4f, -8f), new Vector3(1.6f, 2.4f, 1.3f), stone);
            Geo.Box(k, new Vector3(m * 2.9f, 48.4f, 8f), new Vector3(1.6f, 2.4f, 1.3f), stone);
        }
        Geo.PyramidObj(k, new Vector3(0, 47.2f, 0f), new Vector3(15f, 17f, 13f), roof);
        Geo.Cyl(k, new Vector3(0, 66f, 0f), new Vector3(0.5f, 4f, 0.5f), stone);
        // Contrafuertes de la torre
        for (int s = -1; s <= 1; s += 2)
        {
            Geo.Box(k, new Vector3(s * 9.5f, 22f, -6.5f), new Vector3(2.4f, 40f, 2.4f), stone);
            Geo.PyramidObj(k, new Vector3(s * 9.5f, 42f, -6.5f), new Vector3(3.2f, 6f, 3.2f), roof);
            Geo.Ball(k, new Vector3(s * 9.5f, 49.2f, -6.5f), Vector3.one * 1.1f, glow);
        }
        // Símbolo de apagado gigante en la fachada: anillo abierto por arriba y barra vertical
        var sym = Geo.Pivot(k, "Símbolo", new Vector3(0, 31f, -7.7f));
        for (int i = 0; i < 20; i++)
        {
            float ang = i * 18f;
            if (ang < 28f || ang > 332f) continue;
            float rad = ang * Mathf.Deg2Rad;
            Geo.Box(sym, new Vector3(Mathf.Sin(rad) * 5f, Mathf.Cos(rad) * 5f, 0), new Vector3(1.75f, 1f, 0.35f), glow, new Vector3(0, 0, -ang));
        }
        Geo.Box(sym, new Vector3(0, 3.4f, 0), new Vector3(1.1f, 5.6f, 0.35f), glow);
        // Gran portón con arco
        Geo.Box(k, new Vector3(0, 8.5f, -7.7f), new Vector3(7f, 13f, 0.5f), Mat.Toon(new Color(0.07f, 0.05f, 0.08f)));
        Geo.Box(k, new Vector3(0, 15.6f, -7.9f), new Vector3(9f, 1.4f, 0.9f), stone);
        for (int s = -1; s <= 1; s += 2) Geo.Box(k, new Vector3(s * 4.2f, 8.6f, -7.9f), new Vector3(1.4f, 13.4f, 0.9f), stone);
        for (int b = -2; b <= 2; b++) Geo.Box(k, new Vector3(b * 1.3f, 8.5f, -8.0f), new Vector3(0.22f, 13f, 0.2f), lava);
        // Torres redondas con aguja
        float[] tx = { -16f, 16f, -30f, 30f };
        float[] th = { 36f, 36f, 26f, 26f };
        float[] tr = { 8.5f, 8.5f, 7f, 7f };
        for (int i = 0; i < 4; i++)
        {
            float z = i < 2 ? -3.5f : -1f;
            Solid(Geo.Cyl(k, new Vector3(tx[i], th[i] / 2f, z), new Vector3(tr[i], th[i] / 2f, tr[i]), dark));
            Geo.Cyl(k, new Vector3(tx[i], th[i] + 0.6f, z), new Vector3(tr[i] + 1.6f, 0.9f, tr[i] + 1.6f), stone);
            Geo.ConeObj(k, new Vector3(tx[i], th[i] + 1.4f, z), new Vector3(tr[i] + 1f, tr[i] * 1.9f, tr[i] + 1f), roof);
            Geo.Ball(k, new Vector3(tx[i], th[i] + 1.4f + tr[i] * 1.9f + 0.5f, z), Vector3.one * 1.2f, glow);
            for (int w = 0; w < 3; w++) Geo.Box(k, new Vector3(tx[i], th[i] * (0.35f + w * 0.22f), z - tr[i] / 2f - 0.05f), new Vector3(0.9f, 3f, 0.3f), glow);
            Geo.Box(k, new Vector3(tx[i], th[i] * 0.5f, z - tr[i] / 2f - 0.2f), new Vector3(0.01f, 0.01f, 0.01f), stone);
        }
        // Escalinata hasta el portón
        for (int st = 0; st < 6; st++)
            Solid(Geo.Box(k, new Vector3(0, baseY + 9.6f - st * 1.05f, -10.6f - st * 1.25f), new Vector3(12f - st * 0.2f, 1.1f, 1.4f), stone));

        // Piezas con movimiento: cristal, haz al cielo, anillos y rocas en órbita
        var live = Place("Corona del castillo", c + new Vector2(0, 36), 0f, Root);
        KeepCrown = live.gameObject;
        var crystal = Geo.Pivot(live, "Cristal", new Vector3(0, 74f, 0));
        Geo.PyramidObj(crystal, Vector3.zero, new Vector3(4f, 5.5f, 4f), glow);
        Geo.PyramidObj(crystal, Vector3.zero, new Vector3(4f, 5.5f, 4f), glow, new Vector3(180f, 0, 0));
        crystal.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 60f, 0);
        VFX.Glow(live, new Color(1f, 0.2f, 0.15f, 0.6f), 26f, new Vector3(0, 74f, 0));
        var beam = Geo.Cyl(live, new Vector3(0, 150f, 0), new Vector3(1.6f, 75f, 1.6f), Mat.FXInstance(new Color(1f, 0.2f, 0.2f, 0.4f), Mat.Solid));
        beam.AddComponent<Pulse>();
        for (int r = 0; r < 2; r++)
        {
            var ring = Geo.Pivot(live, "Anillo", new Vector3(0, 70f + r * 9f, 0));
            int n = 16;
            float rr = 9f + r * 5f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Geo.Box(ring, new Vector3(Mathf.Sin(a) * rr, 0, Mathf.Cos(a) * rr), new Vector3(rr * 0.3f, 0.5f, 0.5f), glow, new Vector3(0, a * Mathf.Rad2Deg, 0));
            }
            ring.localRotation = Quaternion.Euler(r == 0 ? 14f : -18f, 0, r == 0 ? 6f : -10f);
            ring.gameObject.AddComponent<Spinner>().speed = new Vector3(0, r == 0 ? 26f : -18f, 0);
        }
        var orbit = Geo.Pivot(live, "Rocas", new Vector3(0, 52f, 0));
        for (int i = 0; i < 9; i++)
        {
            float a = i * 40f * Mathf.Deg2Rad;
            float rr = 26f + (i % 3) * 7f;
            var rock = Geo.Pivot(orbit, "Roca", new Vector3(Mathf.Sin(a) * rr, (i % 4) * 5f - 6f, Mathf.Cos(a) * rr));
            Geo.PyramidObj(rock, Vector3.zero, new Vector3(3f, 2.4f + (i % 2), 3f), stone);
            Geo.PyramidObj(rock, Vector3.zero, new Vector3(3f, 4f + (i % 3), 3f), stone, new Vector3(180f, 0, 0));
            if (i % 3 == 0) Geo.Ball(rock, new Vector3(0, 0.2f, 0), Vector3.one * 1f, glow);
            rock.gameObject.AddComponent<Bobber>().amplitude = 1.2f;
        }
        orbit.gameObject.AddComponent<Spinner>().speed = new Vector3(0, 5f, 0);

        // Entrada monumental: dos torres con arco sobre la barrera y braseros hasta el patio
        for (int s = -1; s <= 1; s += 2)
        {
            var gt = Place("Torre de la puerta", Story.GatePos + new Vector2(s * 13.5f, 2));
            Solid(Geo.Box(gt, new Vector3(0, 11f, 0), new Vector3(6f, 22f, 6f), dark));
            Geo.Box(gt, new Vector3(0, 22.4f, 0), new Vector3(7.4f, 1.2f, 7.4f), stone);
            Geo.PyramidObj(gt, new Vector3(0, 23f, 0), new Vector3(7f, 9f, 7f), roof);
            Geo.Ball(gt, new Vector3(0, 32.6f, 0), Vector3.one * 1.3f, glow);
            Geo.Box(gt, new Vector3(0, 12f, -3.1f), new Vector3(2.4f, 11f, 0.2f), trim);
            Geo.Box(gt, new Vector3(0, 16f, -3.2f), new Vector3(0.9f, 3f, 0.2f), glow);
        }
        var arch = Place("Arco de la puerta", Story.GatePos + new Vector2(0, 2));
        Geo.Box(arch, new Vector3(0, 13.2f, 0), new Vector3(22f, 3.2f, 3.4f), dark);
        Geo.Box(arch, new Vector3(0, 15.2f, 0), new Vector3(24f, 1f, 4.2f), stone);
        for (int m = -4; m <= 4; m++) Geo.Box(arch, new Vector3(m * 2.6f, 16.6f, 0), new Vector3(1.5f, 1.8f, 1.5f), stone);
        for (int m = -3; m <= 3; m++) Geo.PyramidObj(arch, new Vector3(m * 2.8f, 11.6f, 0), new Vector3(0.9f, 2.2f, 0.9f), stone, new Vector3(180f, 0, 0));   // rastrillo
        Geo.Ball(arch, new Vector3(0, 14f, -1.9f), new Vector3(2.4f, 2.4f, 0.6f), glow);
        for (int i = 0; i < 4; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                var br = Place("Brasero", c + new Vector2(s * 24f, -16f + i * 11f));
                Geo.Box(br, new Vector3(0, 2.5f, 0), new Vector3(1.3f, 5f, 1.3f), stone);
                Geo.Box(br, new Vector3(0, 5.2f, 0), new Vector3(2f, 0.5f, 2f), dark);
                Geo.Ball(br, new Vector3(0, 6.1f, 0), Vector3.one * 1.5f, lava);
            }
    }

    // ------------------------------------------------------------------ Naturaleza

    static void BuildNature()
    {
        var rng = new System.Random(1234);
        Material trunk = Mat.Toon(new Color(0.48f, 0.33f, 0.2f));
        Material deadTrunk = Mat.Toon(new Color(0.25f, 0.2f, 0.22f));
        Material[] leaves =
        {
            Mat.Toon(new Color(0.3f, 0.65f, 0.28f), 1f), Mat.Toon(new Color(0.42f, 0.74f, 0.3f), 1f),
            Mat.Toon(new Color(0.95f, 0.62f, 0.7f), 1f), Mat.Toon(new Color(0.98f, 0.75f, 0.3f), 1f)
        };
        Material[] pine = { Mat.Toon(new Color(0.16f, 0.45f, 0.28f), 0.8f), Mat.Toon(new Color(0.2f, 0.52f, 0.3f), 0.8f) };
        Material[] rocks = { Mat.Toon(new Color(0.6f, 0.58f, 0.56f)), Mat.Toon(new Color(0.52f, 0.5f, 0.52f)) };
        Material[] flowers =
        {
            Mat.Toon(new Color(1f, 0.85f, 0.25f)), Mat.Toon(new Color(1f, 0.45f, 0.55f)), Mat.Toon(new Color(0.65f, 0.55f, 1f)), Mat.Toon(Color.white)
        };
        Material bush = Mat.Toon(new Color(0.28f, 0.6f, 0.3f), 0.6f);

        int trees = 0, attempts = 0;
        while (trees < 520 && attempts++ < 6000)
        {
            var p = new Vector2((float)rng.NextDouble() * 360f - 180f, (float)rng.NextDouble() * 360f - 180f);
            float h = Height(p.x, p.y);
            if (h < 1.2f || h > 30f || Slope(p.x, p.y) > 0.55f) continue;
            if (NearFlat(p, 4f) || DistToPaths(p) < 4f) continue;
            int region = RegionAt(Ground(p));
            float density = region == 1 ? 1f : region == 5 ? 0.35f : region == 3 ? 0.55f : 0.3f;
            if (rng.NextDouble() > density) continue;
            var t = new GameObject("Árbol").transform;
            t.SetParent(FoliageRoot, false);
            t.position = Ground(p) - Vector3.up * 0.2f;
            t.rotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            float s = 0.8f + (float)rng.NextDouble() * 0.7f;
            t.localScale = Vector3.one * s;
            string[] pool;
            float lakeDist = Vector2.Distance(p, Story.LakeCenter);
            bool kenney = region == 5;
            // Árboles frondosos de Quaternius por región (la fortaleza conserva sus árboles oscuros)
            if (region == 5) pool = new[] { "tree_oak_dark", "tree_default_dark", "tree_detailed_dark", "tree_cone_dark" };
            else if (lakeDist < Story.LakeRadius + 22f) pool = new[] { "PalmTree_1", "PalmTree_2", "Willow_1", "Willow_2", "Willow_3" };
            else if (region == 1) pool = new[] { "PineTree_1", "PineTree_2", "PineTree_3", "PineTree_4", "PineTree_5", "CommonTree_1", "CommonTree_2", "CommonTree_3" };
            else if (region == 3) pool = new[] { "PineTree_Snow_1", "PineTree_Snow_2", "PineTree_Snow_3", "PineTree_1", "PineTree_2" };
            else if (region == 4) pool = new[] { "CommonTree_Autumn_1", "CommonTree_Autumn_2", "CommonTree_Autumn_3", "BirchTree_1", "BirchTree_2", "BirchTree_3" };
            else pool = new[] { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "BirchTree_1", "BirchTree_2", "Willow_1", "CommonTree_Autumn_1" };
            string pick = pool[rng.Next(pool.Length)];
            var model = kenney ? Props.Spawn("Nature/" + pick, t, t.position, (float)rng.NextDouble() * 360f, 4.4f)
                               : Props.Spawn("Quaternius/Nature/" + pick, t, t.position, (float)rng.NextDouble() * 360f, 1f);
            if (model != null && !kenney)
            {
                float target = pick.StartsWith("Pine") ? 11f : pick.StartsWith("Willow") ? 8.5f : pick.StartsWith("Palm") ? 10f : 10f;
                var tb = Props.WorldBounds(model);
                model.transform.localScale *= target * (0.85f + (float)rng.NextDouble() * 0.35f) / Mathf.Max(0.01f, tb.size.y);
                Props.Settle(model, t.position);
                foreach (var tr in model.GetComponentsInChildren<Renderer>()) tr.gameObject.layer = 9;
                // Arbusto o flores al pie de algunos árboles
                if (rng.NextDouble() < 0.4)
                {
                    string[] under = { "Bush_1", "Bush_2", "BushBerries_1", "Flowers", "Plant_1", "Plant_2", "Plant_3" };
                    var o = new Vector2((float)rng.NextDouble() * 4f - 2f, (float)rng.NextDouble() * 4f - 2f) + new Vector2(2.2f, 0);
                    var bp = Ground(p + o);
                    var b = Props.Spawn("Quaternius/Nature/" + under[rng.Next(under.Length)], t, bp, (float)rng.NextDouble() * 360f, 1f);
                    if (b != null)
                    {
                        var bb = Props.WorldBounds(b);
                        b.transform.localScale *= (1f + (float)rng.NextDouble() * 0.8f) / Mathf.Max(0.01f, bb.size.y);
                        Props.Settle(b, bp);
                        foreach (var br in b.GetComponentsInChildren<Renderer>()) { br.gameObject.layer = 8; br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                    }
                }
            }
            if (model == null)
            {
                var m = leaves[rng.Next(2)];
                Geo.Cyl(t, new Vector3(0, 1.4f, 0), new Vector3(0.5f, 1.4f, 0.5f), trunk);
                Geo.Ball(t, new Vector3(0, 3.6f, 0), new Vector3(3.6f, 3f, 3.6f), m);
            }
            else if (kenney) model.transform.localScale = Vector3.one * 4.4f;
            var cap = t.gameObject.AddComponent<CapsuleCollider>();
            cap.radius = 0.5f;
            cap.height = 4f;
            cap.center = new Vector3(0, 2f, 0);
            // Copa: solo la detecta la cámara (para no quedar tapada por los árboles)
            var crown = t.gameObject.AddComponent<SphereCollider>();
            crown.isTrigger = true;
            crown.radius = 2.4f;
            crown.center = new Vector3(0, 3.6f, 0);
            trees++;
        }

        int placed = 0;
        attempts = 0;
        while (placed < 160 && attempts++ < 3000)
        {
            var p = new Vector2((float)rng.NextDouble() * 370f - 185f, (float)rng.NextDouble() * 370f - 185f);
            if (NearFlat(p, 2f) || DistToPaths(p) < 3f || Height(p.x, p.y) < -0.5f) continue;
            var t = new GameObject("Roca").transform;
            t.SetParent(StaticRoot, false);
            t.position = Ground(p);
            float s = 0.6f + (float)rng.NextDouble() * 2.2f;
            string[] rockPool = Height(p.x, p.y) > 16f
                ? new[] { "Rock_1", "Rock_2", "Rock_3", "Rock_Moss_1" }
                : new[] { "Rock_Moss_1", "Rock_Moss_2", "Rock_Moss_3", "Rock_Moss_4", "Rock_1", "Rock_2", "TreeStump_Moss" };
            var rock = Props.Spawn("Quaternius/Nature/" + rockPool[rng.Next(rockPool.Length)], t, t.position - Vector3.up * 0.1f, (float)rng.NextDouble() * 360f, 1f);
            if (rock != null)
            {
                var rb = Props.WorldBounds(rock);
                rock.transform.localScale *= (0.8f + s * 1.3f) / Mathf.Max(0.01f, rb.size.y);
                Props.Settle(rock, t.position - Vector3.up * 0.15f);
            }
            if (rock == null) rock = Geo.Ball(t, Vector3.zero, new Vector3(s * 1.4f, s, s * 1.1f), rocks[rng.Next(2)]);
            if (s > 1.2f) Props.Solid(rock, 0.8f);
            placed++;
        }

        placed = 0;
        attempts = 0;
        while (placed < 340 && attempts++ < 5000)
        {
            var p = new Vector2((float)rng.NextDouble() * 340f - 170f, (float)rng.NextDouble() * 340f - 170f);
            float h = Height(p.x, p.y);
            if (h < 1.2f || h > 24f || DistToPaths(p) < 2.5f || Vector2.Distance(p, new Vector2(0, 150)) < 40f) continue;
            if (Vector2.Distance(p, Story.Coliseum) < Story.ColiseumRadius + 9f) continue;   // la arena del coliseo, despejada
            var t = new GameObject("Flores").transform;
            t.SetParent(StaticRoot, false);
            t.position = Ground(p);
            string[] plants = { "plant_bush", "plant_bushLarge", "plant_bushDetailed", "plant_bushSmall", "grass_large", "grass_leafsLarge",
                                "flower_redA", "flower_yellowA", "flower_purpleA", "flower_redB", "flower_yellowB", "mushroom_redGroup", "mushroom_tanGroup",
                                "grass_large", "flower_yellowA", "log", "stump_round" };
            int count = 1 + rng.Next(3);
            for (int k = 0; k < count; k++)
            {
                var o = new Vector3((float)rng.NextDouble() * 2.4f - 1.2f, 0, (float)rng.NextDouble() * 2.4f - 1.2f);
                var plant = Props.Spawn("Nature/" + plants[rng.Next(plants.Length)], t, t.position + o, (float)rng.NextDouble() * 360f, 4f);
                if (plant == null) { Geo.Ball(t, new Vector3(0, 0.4f, 0), new Vector3(1.8f, 1.2f, 1.8f), bush); break; }
                plant.transform.localScale = Vector3.one * (3.5f + (float)rng.NextDouble() * 1.5f);
            }
            placed++;
        }

        // Cristales de datos en la Ciudadela y la Fortaleza
        Material crystalBlue = Mat.Toon(new Color(0.55f, 0.75f, 1f), 0, new Color(0.2f, 0.35f, 0.7f));
        Material crystalRed = Mat.Toon(new Color(1f, 0.4f, 0.45f), 0, new Color(0.6f, 0.05f, 0.1f));
        for (int k = 0; k < 40; k++)
        {
            bool fortress = k % 2 == 0;
            Vector2 c = fortress ? new Vector2(0, 150) : new Vector2(110, 120);
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = (fortress ? 36f : 28f) + (float)rng.NextDouble() * 18f;
            var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            if (NearFlat(p, 1f) || DistToPaths(p) < 3f) continue;
            var t = Place("Cristal", p, (float)rng.NextDouble() * 360f);
            float s = 1f + (float)rng.NextDouble() * 1.5f;
            Geo.PyramidObj(t, Vector3.zero, new Vector3(s, s * 3f, s), fortress ? crystalRed : crystalBlue, new Vector3(8, 0, 6));
            Geo.PyramidObj(t, new Vector3(s * 0.7f, 0, 0), new Vector3(s * 0.6f, s * 1.8f, s * 0.6f), fortress ? crystalRed : crystalBlue, new Vector3(0, 0, -20));
        }
    }

    // ------------------------------------------------------------------ Cofres

    /// <summary>¿Hay algún obstáculo (que no sea el terreno) en esa zona?</summary>
    public static bool Blocked(Vector3 center, float radius)
    {
        foreach (var c in Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Collide))
            if (!(c is MeshCollider)) return true;
        return false;
    }

    static void PlaceChests()
    {
        Physics.SyncTransforms();
        ChestSpots.Clear();
        ChestSpots.Add(Ground(Story.TutorialChest));
        var rng = new System.Random(77);
        Vector2[] centers =
        {
            new Vector2(30, -80), new Vector2(-40, -90), new Vector2(-90, -10), new Vector2(-130, -40), new Vector2(-60, 30),
            new Vector2(-150, 60), new Vector2(40, 30), new Vector2(150, -40), new Vector2(160, 40), new Vector2(80, 70),
            new Vector2(-40, 90), new Vector2(-140, 140), new Vector2(-100, 60), new Vector2(130, 150), new Vector2(60, 140),
            new Vector2(-30, 130), new Vector2(30, 128), new Vector2(0, -150), new Vector2(-70, -150), new Vector2(100, -100),
            new Vector2(-160, -100), new Vector2(160, -140), new Vector2(0, 20), new Vector2(-20, 60), new Vector2(150, 100),
            new Vector2(0, 170), new Vector2(-14, 162),
        };
        foreach (var c in centers)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                var p = c + new Vector2((float)rng.NextDouble() * 16f - 8f, (float)rng.NextDouble() * 16f - 8f);
                float h = Height(p.x, p.y);
                if (h < 1f || Slope(p.x, p.y) > 0.5f) continue;
                if (Blocked(Ground(p) + Vector3.up * 1.2f, 1.3f)) continue;
                ChestSpots.Add(Ground(p));
                break;
            }
        }
    }
}

// ---------------------------------------------------------------------- Pequeñas animaciones

public class Spinner : MonoBehaviour
{
    public Vector3 speed = new Vector3(0, 90, 0);
    void Update() { transform.Rotate(speed * Time.deltaTime, Space.Self); }
}

/// <summary>Balanceo suave de un lado a otro (vista previa del personaje).</summary>
public class Sway : MonoBehaviour
{
    public float angle = 35f, speed = 0.6f;
    void Update() { transform.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.unscaledTime * speed) * angle, 0); }
}

public class Bobber : MonoBehaviour
{
    public float amplitude = 0.15f, frequency = 1.2f;
    Vector3 start;
    float phase;
    void Start() { start = transform.localPosition; phase = Random.value * 10f; }
    void Update()
    {
        transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * frequency + phase) * amplitude;
    }
}

public class Pulse : MonoBehaviour
{
    Material m;
    Color baseColor;
    void Start()
    {
        m = GetComponent<Renderer>().material;
        baseColor = m.GetColor("_Color");
    }
    void Update()
    {
        var c = baseColor;
        c.a = baseColor.a * (0.6f + 0.4f * Mathf.Sin(Time.time * 3f));
        m.SetColor("_Color", c);
    }
}
