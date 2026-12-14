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
        h += peak * (24f + 12f * Mathf.PerlinNoise(x * 0.05f, z * 0.05f));

        // Lago de Datos
        float dl = Vector2.Distance(new Vector2(x, z), Story.LakeCenter);
        float lake = 1f - S(Story.LakeRadius - 10f, Story.LakeRadius + 12f, dl);
        h = Mathf.Lerp(h, -7f, lake);

        // Montañas que cierran el mundo
        float e = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
        h += S(162f, 196f, e) * 55f * (0.7f + 0.6f * n2);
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
        var tex = new Texture2D(N, N, TextureFormat.RGB24, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[N * N];
        Color water = new Color(0.25f, 0.55f, 0.85f);
        for (int k = 0; k < px.Length; k++)
        {
            Color c = mapColors != null ? mapColors[k] : Color.gray;
            if (heights[k] < WaterLevel - 0.3f) c = Color.Lerp(water, new Color(0.1f, 0.3f, 0.6f), Mathf.Clamp01(-heights[k] / 7f));
            float shade = 0.85f + Mathf.Clamp01(heights[k] / 40f) * 0.3f;
            px[k] = new Color(c.r * shade, c.g * shade, c.b * shade);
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
        BuildTerrain();
        BuildWater();
        BuildVillages();
        BuildTowers();
        BuildArenas();
        BuildFortress();
        BuildDungeons();
        BuildNature();
        PlaceChests();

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

        AddPath(new Vector2(0, -100), new Vector2(-100, -42));
        AddPath(new Vector2(0, -100), new Vector2(54, -20));
        AddPath(new Vector2(0, -100), new Vector2(60, -140));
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

    public static void House(Vector2 p, float rot, Color roof, float scale = 1f)
    {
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
        string kind = c == Story.S3Color || c == Story.DynamoColor ? "Town/stall-green" : "Town/stall-red";
        float yaw = Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg;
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
            float a = i * 60f * Mathf.Deg2Rad;
            Lantern(center + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 12f);
        }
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
            if (region == 5) pool = new[] { "tree_oak_dark", "tree_default_dark", "tree_detailed_dark", "tree_cone_dark" };
            else if (lakeDist < Story.LakeRadius + 22f) pool = new[] { "tree_palmTall", "tree_palmBend", "tree_palmDetailedTall", "tree_oak" };
            else if (region == 1) pool = new[] { "tree_pineDefaultA", "tree_pineDefaultB", "tree_pineRoundA", "tree_cone", "tree_default", "tree_detailed" };
            else if (region == 3) pool = new[] { "tree_pineDefaultA", "tree_pineRoundA", "tree_pineGroundA", "tree_cone_dark" };
            else if (region == 4) pool = new[] { "tree_oak_fall", "tree_detailed_fall", "tree_fat_fall", "tree_oak" };
            else pool = new[] { "tree_oak", "tree_default", "tree_detailed", "tree_fat", "tree_oak_fall", "tree_cone" };
            var model = Props.Spawn("Nature/" + pool[rng.Next(pool.Length)], t, t.position, (float)rng.NextDouble() * 360f, 4.4f);
            if (model == null)
            {
                var m = leaves[rng.Next(2)];
                Geo.Cyl(t, new Vector3(0, 1.4f, 0), new Vector3(0.5f, 1.4f, 0.5f), trunk);
                Geo.Ball(t, new Vector3(0, 3.6f, 0), new Vector3(3.6f, 3f, 3.6f), m);
            }
            else model.transform.localScale = Vector3.one * 4.4f;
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
                ? new[] { "stone_tallA", "stone_tallB", "stone_largeA", "stone_largeB", "stone_largeC" }
                : new[] { "rock_largeA", "rock_largeB", "rock_largeC", "rock_largeD", "rock_largeE", "rock_tallA", "rock_tallB", "rock_tallC", "rock_tallD", "rock_smallA", "rock_smallB" };
            var rock = Props.Spawn("Nature/" + rockPool[rng.Next(rockPool.Length)], t, t.position - Vector3.up * 0.1f, (float)rng.NextDouble() * 360f, 2.2f + s * 2f);
            if (rock == null) rock = Geo.Ball(t, Vector3.zero, new Vector3(s * 1.4f, s, s * 1.1f), rocks[rng.Next(2)]);
            else rock.transform.localScale = Vector3.one * (2.2f + s * 2f);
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
